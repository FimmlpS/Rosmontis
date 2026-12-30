using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Audio;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.addons.mega_text;

namespace Rosmontisa.Scripts.Order;

/// <summary>
/// 手牌「前置 / 后置 N 张」的自定义选牌会话（挂在 <see cref="NPlayerHand"/> 下的浮层 Control）。
///
/// <list type="bullet">
///   <item>在手牌一侧预留 N 个虚线空位框（前置在左 / 后置在右），手牌与空位按原版手牌扇形
///     （<see cref="HandPosHelper"/>，超过 10 个时自行外推）排布；</item>
///   <item>鼠标悬浮可选的牌会出现金色弧形箭头指向下一个待填槽位；点击卡牌或按对应数字键（1-9/0）
///     即把该牌放入下一个槽位（选择顺序 = 槽位 1、2、…；后置同理，第一张占最左的 1 号槽位）；</item>
///   <item>选满 N 张后结束会话，由 <see cref="CardOrderCmd"/> 统一改动手牌堆顺序；前置 / 后置不可人为取消，右键与 Esc 只被吞掉、界面保留；</item>
///   <item>会话期间临时把 <see cref="NPlayerHand.CurrentMode"/> 设为 SimpleSelect、显示原版
///     SelectModeBackstop 与 SelectionHeader，从而复用原版的禁用出牌 / 结束回合 / 提示条样式。</item>
/// </list>
/// </summary>
internal sealed partial class HandOrderSelectSession : Control
{
    private static readonly StringName[] Shortcuts =
    [
        MegaInput.selectCard1, MegaInput.selectCard2, MegaInput.selectCard3, MegaInput.selectCard4,
        MegaInput.selectCard5, MegaInput.selectCard6, MegaInput.selectCard7, MegaInput.selectCard8,
        MegaInput.selectCard9, MegaInput.selectCard10,
    ];

    private static readonly PropertyInfo? CurrentModeProperty =
        typeof(NPlayerHand).GetProperty(nameof(NPlayerHand.CurrentMode), BindingFlags.Public | BindingFlags.Instance);

    /// <summary>当前激活的会话（同一时间只允许一个）。</summary>
    public static HandOrderSelectSession? Active { get; private set; }

    public NPlayerHand Hand => _hand;

    private NPlayerHand _hand = null!;
    private OrderKind _kind;
    private int _targetCount;
    private List<CardModel> _eligible = [];
    private HashSet<CardModel> _eligibleSet = [];
    private List<NHandCardHolder> _holders = [];
    private List<CardModel> _selected = [];
    private List<HandOrderSlot> _slotNodes = [];
    private LocString _prompt = null!;
    private MegaRichTextLabel? _header;
    private Control? _backstop;
    private Tween? _backstopTween;
    private TaskCompletionSource<IReadOnlyList<CardModel>> _tcs = new();
    private bool _repeatUntilSame;
    private CardModel? _lastChosen;
    private readonly List<CardModel> _moved = [];

    private bool _finished;
    private bool _modeEntered;
    private float _time;
    private float _arrowAlpha;
    private NHandCardHolder? _hoveredHolder;
    private CardModel? _hoveredCard;

    /// <summary>会话结果：选中的牌（按槽位 1..N 的顺序）；取消时为空列表。</summary>
    public Task<IReadOnlyList<CardModel>> Result => _tcs.Task;

    public static HandOrderSelectSession? Start(
        NPlayerHand hand, Player player, OrderKind kind, int targetCount,
        List<CardModel> eligible, LocString prompt, bool repeatUntilSame = false)
    {
        if (Active != null || !GodotObject.IsInstanceValid(hand))
        {
            return null;
        }
        HandOrderSelectSession session = new()
        {
            Name = "RosmontisHandOrderSession",
            _hand = hand,
            _kind = kind,
            _targetCount = targetCount,
            _eligible = eligible,
            _prompt = prompt,
            _repeatUntilSame = repeatUntilSame,
        };
        Active = session;
        hand.AddChild(session);
        return session;
    }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        SetProcess(true);
        SetProcessInput(true);
        try
        {
            Begin();
        }
        catch (Exception e)
        {
            GD.PushWarning($"[RosmontisOrder] 初始化前置/后置选牌界面失败：{e}");
            Finish(Array.Empty<CardModel>(), completed: false);
        }
    }

    public override void _ExitTree()
    {
        if (!_finished && ReferenceEquals(Active, this))
        {
            _finished = true;
            Active = null;
            _tcs.TrySetResult(Array.Empty<CardModel>());
        }
    }

    private void Begin()
    {
        int missing = 0;
        foreach (CardModel card in _eligible)
        {
            if (_hand.GetCardHolder(card) is NHandCardHolder holder)
            {
                _holders.Add(holder);
            }
            else
            {
                missing++;
            }
        }
        if (missing > 0 || _holders.Count == 0 || _targetCount <= 0)
        {
            throw new InvalidOperationException($"找不到候选手牌节点（missing={missing}, holders={_holders.Count}）");
        }
        _eligibleSet = [.. _eligible];

        _hand.CancelAllCardPlay();
        ShowBackstop();
        SetHandMode(_hand, NPlayerHand.Mode.SimpleSelect);
        _modeEntered = true;
        NCombatRoom? room = NCombatRoom.Instance;
        room?.RestrictControllerNavigation(Array.Empty<Control>());
        room?.Ui.OnHandSelectModeEntered();
        _hand.PeekButton?.Disable();

        _header = _hand.FindChild("SelectionHeader", recursive: true, owned: false) as MegaRichTextLabel;
        if (_header != null)
        {
            string promptText;
            try
            {
                _prompt.Add("Amount", _targetCount);
                promptText = _prompt.GetFormattedText();
            }
            catch (Exception)
            {
                promptText = _kind == OrderKind.Front ? $"前置 {_targetCount} 张手牌" : $"后置 {_targetCount} 张手牌";
            }
            _header.Text = "[center]" + promptText + "[/center]";
            _header.Visible = true;
        }

        Control container = _hand.CardHolderContainer;
        for (int i = 1; i <= _targetCount; i++)
        {
            HandOrderSlot slot = new()
            {
                Name = $"HandOrderSlot{i}",
                SlotNumber = i,
            };
            container.AddChild(slot);
            container.MoveChild(slot, i - 1);
            _slotNodes.Add(slot);
        }

        ApplyLayout();
    }

    // ============ 输入 ============

    public override void _Input(InputEvent @event)
    {
        if (_finished)
        {
            return;
        }
        if (@event is InputEventKey { Echo: true })
        {
            return;
        }

        // 前置 / 后置是强制选择：ESC 与右键都不取消，只吞掉事件，保持界面停留等待玩家选牌。
        if (@event.IsActionPressed(MegaInput.cancel)
            || (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }))
        {
            GetViewport()?.SetInputAsHandled();
            return;
        }

        for (int i = 0; i < Shortcuts.Length; i++)
        {
            if (!@event.IsActionPressed(Shortcuts[i]))
            {
                continue;
            }
            CardModel? card = SelectableAt(i);
            if (card != null)
            {
                SfxCmd.Play(FmodSfx.uiClick);
                TrySelectCard(card);
            }
            // 无论有没有对应卡牌都吞掉，防止数字键穿透去出牌。
            GetViewport()?.SetInputAsHandled();
            return;
        }
    }

    /// <summary>点击手牌（由 OnHolderPressed 的 Harmony 前缀调用）；返回 false 表示始终吞掉原版点击。</summary>
    public bool HandleCardClicked(NCardHolder holder)
    {
        if (_finished)
        {
            return false;
        }
        if (holder is NHandCardHolder && holder.CardModel is { } card && _eligibleSet.Contains(card))
        {
            TrySelectCard(card);
        }
        return false;
    }

    private void TrySelectCard(CardModel card)
    {
        if (_finished || !_eligibleSet.Contains(card))
        {
            return;
        }
        int selectedIndex = _selected.IndexOf(card);
        if (selectedIndex >= 0)
        {
            // 再点一次已选中的牌 = 取消该张（其余已选牌保持顺序、重新压紧到前面的槽位）
            _selected.RemoveAt(selectedIndex);
            OnSelectionChanged();
            return;
        }
        if (_selected.Count >= _targetCount)
        {
            return;
        }
        _selected.Add(card);
        if (_selected.Count >= _targetCount)
        {
            if (_repeatUntilSame)
            {
                HandleRepeatSelection();
            }
            else
            {
                Finish(_selected.ToList(), completed: true);
            }
        }
        else
        {
            OnSelectionChanged();
        }
    }

    // 连续后置/前置模式：立即把选中的牌移到目标位置并重置槽位，直到再次选到与上一次相同的牌
    private void HandleRepeatSelection()
    {
        List<CardModel> picked = _selected.ToList();
        bool sameAsLast = _lastChosen != null && picked.Count == 1 && ReferenceEquals(picked[0], _lastChosen);
        CardPile? pile = picked[0].Pile;
        if (pile == null || picked.Any(c => c.Pile != pile))
        {
            Finish(Array.Empty<CardModel>(), completed: false);
            return;
        }

        // 先按预期的新牌堆顺序更新候选列表，保证 MoveWithinPile 触发的布局刷新用的是新顺序
        List<CardModel> reordered = _eligible.Where(c => !picked.Contains(c)).ToList();
        if (_kind == OrderKind.Front)
        {
            reordered.InsertRange(0, picked);
        }
        else
        {
            reordered.AddRange(picked);
        }
        _eligible = reordered;
        _eligibleSet = [.. _eligible];
        _holders = [];
        foreach (CardModel c in _eligible)
        {
            if (_hand.GetCardHolder(c) is NHandCardHolder h)
            {
                _holders.Add(h);
            }
        }

        CardOrder.MoveWithinPile(pile, picked, _kind);
        _moved.AddRange(picked);
        _lastChosen = picked[^1];
        _selected.Clear();

        if (sameAsLast)
        {
            Finish(_moved.ToList(), completed: true);
            return;
        }
        OnSelectionChanged();
    }

    private CardModel? SelectableAt(int orderIndex)
    {
        if (orderIndex < 0)
        {
            return null;
        }
        int seen = 0;
        foreach (CardModel card in _eligible)
        {
            if (_selected.Contains(card))
            {
                continue;
            }
            if (seen == orderIndex)
            {
                // 玩家可能正悬停在别的牌上；键盘选牌也按同一张走。
                return card;
            }
            seen++;
        }
        return null;
    }

    private void OnSelectionChanged()
    {
        ApplyLayout();
        QueueRedraw();
    }

    private void Cancel()
    {
        if (_finished)
        {
            return;
        }
        Finish(Array.Empty<CardModel>(), completed: false);
    }

    // ============ 生命周期 ============

    private void Finish(IReadOnlyList<CardModel> result, bool completed)
    {
        if (_finished)
        {
            return;
        }
        _finished = true;
        if (ReferenceEquals(Active, this))
        {
            Active = null;
        }
        Visible = false;
        try
        {
            Cleanup(completed);
        }
        catch (Exception e)
        {
            GD.PushWarning($"[RosmontisOrder] 关闭前置/后置选牌界面时出错：{e}");
        }
        _tcs.TrySetResult(result);
        QueueFree();
    }

    private void Cleanup(bool completed)
    {
        // 1) 空位框全部移除
        foreach (HandOrderSlot slot in _slotNodes)
        {
            if (GodotObject.IsInstanceValid(slot))
            {
                slot.Visible = false;
                slot.SetActive(false);
                slot.QueueFree();
            }
        }
        _slotNodes.Clear();

        // 2) 恢复所有手牌可见 + 快捷键序号让原版布局/同步重设
        if (GodotObject.IsInstanceValid(_hand))
        {
            foreach (NHandCardHolder holder in _hand.CardHolderContainer.GetChildren().OfType<NHandCardHolder>())
            {
                if (GodotObject.IsInstanceValid(holder))
                {
                    holder.Visible = true;
                }
            }
        }

        // 3) 提示条 / 暗幕
        if (_header != null && GodotObject.IsInstanceValid(_header))
        {
            _header.Visible = false;
        }
        _backstopTween?.Kill();
        if (_backstop != null && GodotObject.IsInstanceValid(_backstop))
        {
            _backstop.Visible = false;
            _backstop.MouseFilter = MouseFilterEnum.Ignore;
            Color modulate = _backstop.SelfModulate;
            modulate.A = 0f;
            _backstop.SelfModulate = modulate;
        }

        // 4) 还原手牌模式与控制器导航
        if (_modeEntered)
        {
            _modeEntered = false;
            if (GodotObject.IsInstanceValid(_hand))
            {
                SetHandMode(_hand, NPlayerHand.Mode.Play);
            }
            NCombatRoom? room = NCombatRoom.Instance;
            room?.Ui.OnHandSelectModeExited();
            room?.EnableControllerNavigation();
        }

        // 5) 取消：立刻恢复原版手牌布局；完成：由 CardOrderCmd 改堆后调用 HandVisualSync.SyncNow 刷最终布局
        if (!completed && GodotObject.IsInstanceValid(_hand))
        {
            _hand.ForceRefreshCardIndices();
        }
    }

    private void ShowBackstop()
    {
        _backstop = _hand.FindChild("SelectModeBackstop", recursive: true, owned: false) as Control;
        if (_backstop == null)
        {
            return;
        }
        _backstop.Visible = true;
        _backstop.MouseFilter = MouseFilterEnum.Stop;
        Color modulate = _backstop.SelfModulate;
        modulate.A = 0f;
        _backstop.SelfModulate = modulate;
        _backstopTween?.Kill();
        _backstopTween = CreateTween();
        _backstopTween.TweenProperty(_backstop, "self_modulate:a", 1f, 0.2);
    }

    private static void SetHandMode(NPlayerHand hand, NPlayerHand.Mode mode)
    {
        try
        {
            CurrentModeProperty?.SetValue(hand, mode);
        }
        catch (Exception e)
        {
            GD.PushWarning($"[RosmontisOrder] 切换手牌模式失败：{e.Message}");
        }
    }

    public override void _Process(double delta)
    {
        if (_finished)
        {
            return;
        }
        if (!GodotObject.IsInstanceValid(_hand) || !_hand.IsInsideTree() || !ReferenceEquals(_hand, NPlayerHand.Instance))
        {
            Cancel();
            return;
        }
        if (CombatManager.Instance.IsOverOrEnding)
        {
            Cancel();
            return;
        }
        foreach (NHandCardHolder holder in _holders)
        {
            if (!GodotObject.IsInstanceValid(holder) || !holder.IsInsideTree())
            {
                Cancel();
                return;
            }
        }

        _time += (float)delta;
        NHandCardHolder? focused = _hand.FocusedHolder;
        CardModel? hoverCard = focused?.CardModel;
        bool hoverSelectable = focused != null && hoverCard != null
            && _eligibleSet.Contains(hoverCard) && !_selected.Contains(hoverCard)
            && _selected.Count < _targetCount;
        _hoveredHolder = hoverSelectable ? focused : null;
        _hoveredCard = hoverSelectable ? hoverCard : null;

        float targetAlpha = _hoveredCard != null ? 1f : 0f;
        _arrowAlpha = Mathf.MoveToward(_arrowAlpha, targetAlpha, (float)delta * 9f);
        if (_arrowAlpha > 0.001f || targetAlpha > 0f)
        {
            QueueRedraw();
        }
    }

    // ============ 布局 ============

    /// <summary>
    /// 按当前选择状态排布手牌与空位框（由 NPlayerHand.RefreshLayout 的 Harmony 前缀调用）。
    /// 前置：[已选槽位 0..K-1][空槽位 K..N-1][未选手牌]；后置：[未选手牌][已选槽位][空槽位]。
    /// </summary>
    public void ApplyLayout()
    {
        if (_finished || _holders.Count != _eligible.Count)
        {
            return;
        }

        // 保持过滤器：不在候选集里的牌隐藏（与手牌选择器一致）
        foreach (NHandCardHolder holder in _hand.CardHolderContainer.GetChildren().OfType<NHandCardHolder>())
        {
            if (!GodotObject.IsInstanceValid(holder))
            {
                continue;
            }
            CardModel? model = holder.CardModel;
            bool eligible = model != null && _eligibleSet.Contains(model);
            if (holder.Visible != eligible)
            {
                holder.Visible = eligible;
            }
            if (eligible)
            {
                // 打出的牌仍在播放动画时（HasDraggedHolder），原版 RefreshLayout 会把所有 Hitbox 设为 Ignore；
                // 选牌期间必须强制恢复可点击，否则 0 前置等待直接弹出界面的卡（如 Dying）鼠标点不动。
                if (!holder.Hitbox.IsEnabled)
                {
                    holder.Hitbox.Enable();
                }
                if (holder.Hitbox.MouseFilter != MouseFilterEnum.Stop)
                {
                    holder.Hitbox.MouseFilter = MouseFilterEnum.Stop;
                }
            }
        }

        int n = _targetCount;
        int k = _selected.Count;
        int u = _eligible.Count - k;
        int total = Mathf.Max(1, n + u);
        NHandCardHolder? focused = _hand.FocusedHolder;

        int[] visualIndices = new int[_eligible.Count];
        int[] selPositions = new int[_eligible.Count];
        int focusVisualIndex = -1;

        int unselectedRank = 0;
        for (int j = 0; j < _eligible.Count; j++)
        {
            CardModel card = _eligible[j];
            int selPos = -1;
            for (int i = 0; i < _selected.Count; i++)
            {
                if (ReferenceEquals(_selected[i], card))
                {
                    selPos = i;
                    break;
                }
            }
            selPositions[j] = selPos;
            int visualIndex = _kind == OrderKind.Front
                ? (selPos >= 0 ? selPos : n + unselectedRank)
                : (selPos >= 0 ? u + selPos : unselectedRank);
            visualIndices[j] = visualIndex;
            if (selPos < 0)
            {
                unselectedRank++;
            }
            if (ReferenceEquals(_holders[j], focused))
            {
                focusVisualIndex = visualIndex;
            }
        }

        unselectedRank = 0;
        for (int j = 0; j < _eligible.Count; j++)
        {
            NHandCardHolder holder = _holders[j];
            if (!GodotObject.IsInstanceValid(holder))
            {
                continue;
            }
            int visualIndex = visualIndices[j];
            int selPos = selPositions[j];
            (Vector2 pos, float angle, Vector2 scale) = LayoutAt(total, visualIndex);
            bool isFocused = visualIndex == focusVisualIndex;
            if (focusVisualIndex >= 0 && !isFocused)
            {
                pos = ApplyFocusShift(pos, focusVisualIndex, visualIndex);
            }

            if (isFocused)
            {
                // 照抄原版 RefreshLayout 的悬停表现：角度归零、放大到 1、抬高到对应位置
                float y = -holder.Hitbox.Size.Y * 0.5f + 2f;
                holder.SetAngleInstantly(0f);
                holder.SetScaleInstantly(Vector2.One);
                pos.Y = y;
                holder.Position = new Vector2(holder.Position.X, y);
                holder.SetTargetPosition(pos);
            }
            else
            {
                holder.SetTargetPosition(pos);
                holder.SetTargetAngle(angle);
                holder.SetTargetScale(scale);
            }

            if (selPos >= 0)
            {
                holder.SetIndexLabel(0);
            }
            else
            {
                holder.SetIndexLabel(unselectedRank + 1);
                unselectedRank++;
            }
        }

        for (int s = 1; s <= n; s++)
        {
            HandOrderSlot slot = _slotNodes[s - 1];
            if (!GodotObject.IsInstanceValid(slot))
            {
                continue;
            }
            if (s <= k)
            {
                slot.Visible = false;
                slot.SetActive(false);
                continue;
            }
            int slotVisualIndex = _kind == OrderKind.Front ? s - 1 : u + s - 1;
            (Vector2 pos, float angle, Vector2 scale) = LayoutAt(total, slotVisualIndex);
            if (focusVisualIndex >= 0 && focusVisualIndex != slotVisualIndex)
            {
                pos = ApplyFocusShift(pos, focusVisualIndex, slotVisualIndex);
            }
            slot.Visible = true;
            slot.Position = pos;
            slot.RotationDegrees = angle;
            slot.Scale = scale;
            slot.SetActive(s == k + 1);
        }
    }

    private static Vector2 ApplyFocusShift(Vector2 pos, int focusIndex, int index)
    {
        int delta = focusIndex - index;
        if (Mathf.Abs(delta) < 4 && delta != 0)
        {
            float shift = Mathf.Lerp(100f, 0f, Mathf.Min(1f, Mathf.Abs((float)delta) / 4f));
            pos += Vector2.Left * Mathf.Sign(delta) * shift;
        }
        return pos;
    }

    /// <summary>与原版 HandPosHelper 相同；总项数 &gt; 10（手牌 + 预留槽位）时按相同弧度外推。</summary>
    private static (Vector2 pos, float angle, Vector2 scale) LayoutAt(int total, int index)
    {
        if (total <= 10)
        {
            return (HandPosHelper.GetPosition(total, index), HandPosHelper.GetAngle(total, index), HandPosHelper.GetScale(total));
        }
        float span = Mathf.Min(790f, 610f + (total - 10) * 26f);
        float step = total > 1 ? (2f * span) / (total - 1) : 0f;
        float x = -span + step * index;
        float t = Mathf.Clamp(Mathf.Abs(x) / span, 0f, 1f);
        float y = -50f + 88f * t * t;
        float angle = 15f * t * Mathf.Sign(x);
        float scale = Mathf.Max(0.45f, 0.68f * 10f / total);
        return (new Vector2(x, y), angle, Vector2.One * scale);
    }

    // ============ 箭头绘制 ============

    public override void _Draw()
    {
        if (_finished || _arrowAlpha <= 0.001f || _hoveredCard == null || _hoveredHolder == null)
        {
            return;
        }
        if (!GodotObject.IsInstanceValid(_hoveredHolder))
        {
            return;
        }
        int k = _selected.Count;
        if (k >= _targetCount || k >= _slotNodes.Count || _selected.Contains(_hoveredCard))
        {
            return;
        }
        HandOrderSlot slot = _slotNodes[k];
        if (!GodotObject.IsInstanceValid(slot) || !slot.Visible)
        {
            return;
        }

        Transform2D inverse = GetGlobalTransformWithCanvas().AffineInverse();
        Vector2 holderCenter = inverse * _hoveredHolder.GetGlobalTransformWithCanvas().Origin;
        Vector2 slotCenter = inverse * slot.GetGlobalTransformWithCanvas().Origin;
        Vector2 start = holderCenter + new Vector2(0f, -150f * _hoveredHolder.Scale.Y);
        Vector2 end = slotCenter + new Vector2(0f, -70f * slot.Scale.Y);
        float midX = Mathf.Lerp(start.X, end.X, 0.5f);
        float lift = 120f + Mathf.Abs(end.X - start.X) * 0.18f;
        Vector2 control = new(midX, Mathf.Min(start.Y, end.Y) - lift);

        const int steps = 28;
        Vector2[] points = new Vector2[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            float t = (float)i / steps;
            float inv = 1f - t;
            points[i] = inv * inv * start + 2f * inv * t * control + t * t * end;
        }

        float pulse = 0.82f + 0.18f * Mathf.Sin(_time * 6f);
        float alpha = _arrowAlpha * pulse;
        Color gold = StsColors.gold;
        DrawPolyline(points, new Color(gold, 0.16f * alpha), 16f, true);
        DrawPolyline(points, new Color(0f, 0f, 0f, 0.45f * alpha), 9f, true);
        DrawPolyline(points, new Color(gold, 0.95f * alpha), 4.5f, true);

        Vector2 dir = (points[steps] - points[steps - 2]).Normalized();
        if (dir == Vector2.Zero)
        {
            return;
        }
        Vector2 perp = dir.Orthogonal();
        Vector2 tip = end + dir * 8f;
        Vector2 baseCenter = end - dir * 20f;
        Vector2[] head = [tip, baseCenter + perp * 13f, baseCenter - perp * 13f];
        DrawColoredPolygon(head, new Color(gold, 0.97f * alpha));
        DrawPolyline([head[0], head[1], head[2], head[0]], new Color(0f, 0f, 0f, 0.45f * alpha), 2.5f, true);
    }
}

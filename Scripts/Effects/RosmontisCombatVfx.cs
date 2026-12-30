using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using Rosmontisa.Scripts.Cards.Attack;
using Rosmontisa.Scripts.Characters;

namespace Rosmontisa.Scripts.Effects;

/// <summary>
/// 迷迭香战斗特效：普通攻击命中（战术装备落地）、余震瞄准锁定圈（循环）与二技能圆环展开。
/// 地面圈类特效按俯视压扁 Y 轴，挂在 BackCombatVfxContainer（角色身后、背景之上）。
/// </summary>
internal static class RosmontisCombatVfx
{
    private const string EffectDir = "res://Rosmontisa/scenes/Effects/stronghold/";
    private const string AttackHitScene = EffectDir + "rosmon_attack_a_hit_01_stronghold.tscn";
    private const string AttackSfxPath = "res://Rosmontisa/audio/sfx/rosmon_attack_hit.mp3";
    private const string RingExpandScene = EffectDir + "rosmon_skill_02_range_02_stronghold.tscn";
    internal const string LockScene = EffectDir + "rosmon_skill_02_range_stronghold.tscn";

    /// <summary>二技能圆形特效的俯视压扁比例（Arknights 战场相机约 30° 俯角 → sin30°）。</summary>
    internal const float GroundSquash = 0.5f;
    /// <summary>命中特效整体下移量：让石块/装备落点对齐敌人脚底（特效自身的冲击中心在根节点上方）。</summary>
    private const float AttackHitOffsetY = 40f;
    /// <summary>敌人血条顶边再上移一点 = 脚底命中线。</summary>
    private const float FeetAboveHealthBar = 12f;

    private static readonly Dictionary<string, PackedScene?> Cache = new();
    private static AudioStream? _attackSfx;
    private static ulong _lastSfxFrame = ulong.MaxValue;

    internal static PackedScene? LoadScene(string path)
    {
        if (Cache.TryGetValue(path, out PackedScene? cached))
        {
            return cached;
        }
        PackedScene? scene = GD.Load<PackedScene>(path);
        if (scene == null)
        {
            Log.Warn($"[RosmontisVfx] missing scene {path}");
        }
        Cache[path] = scene;
        return scene;
    }

    /// <summary>构造特效节点（未入树）。交给原版 AttackCommand 自定义命中特效回调使用。</summary>
    /// <summary>攻击命中音效（卫戍协议 Rosmontis 普攻音效），音量按本体 master²×sfx² 映射。</summary>
    internal static void PlayAttackHitSfx(Node host)
    {
        if (!GodotObject.IsInstanceValid(host))
        {
            return;
        }
        ulong frame = Engine.GetProcessFrames();
        if (_lastSfxFrame == frame)
        {
            return;
        }
        _lastSfxFrame = frame;
        _attackSfx ??= GD.Load<AudioStream>(AttackSfxPath);
        if (_attackSfx == null)
        {
            return;
        }
        float master = 1f;
        float sfx = 1f;
        try
        {
            SettingsSave? settings = SaveManager.Instance?.SettingsSave;
            if (settings != null)
            {
                master = settings.VolumeMaster;
                sfx = settings.VolumeSfx;
            }
        }
        catch (Exception)
        {
        }
        float gain = Mathf.Clamp(master * master * sfx * sfx, 0f, 1f);
        AudioStreamPlayer player = new()
        {
            Stream = _attackSfx,
            Bus = "Master",
            VolumeDb = gain > 0.0001f ? Mathf.LinearToDb(gain) : -80f,
        };
        host.AddChild(player);
        player.Finished += () =>
        {
            if (GodotObject.IsInstanceValid(player))
            {
                player.QueueFree();
            }
        };
        player.Play();
    }

    internal static Node2D? BuildEffect(string scenePath, float squashY, Action<Node2D>? configure = null)
    {
        PackedScene? packed = LoadScene(scenePath);
        if (packed == null)
        {
            return null;
        }
        if (packed.Instantiate() is not Node2D node)
        {
            return null;
        }
        // 压平特效内部 z：避免 order 顶到 UI(0)，也避免负 order 掉到背景之下。
        node.Set("z_scale", 0.0);
        node.Set("z_max_relative", 8);
        configure?.Invoke(node);
        node.Scale = new Vector2(1f, squashY);
        if (node.HasMethod("is_finished"))
        {
            RosmontisEffectLife life = new() { Effect = node };
            node.AddChild(life);
        }
        return node;
    }

    internal static Node2D? SpawnEffect(string scenePath, Node host, Vector2 globalPos, float squashY,
        Action<Node2D>? configure = null)
    {
        Node2D? node = BuildEffect(scenePath, squashY, configure);
        if (node == null)
        {
            return null;
        }
        host.AddChild(node);
        node.GlobalPosition = globalPos;
        return node;
    }

    /// <summary>淡出目标：根节点 + 不继承父 modulate 的 top_level 画布项（全局粒子网格）。</summary>
    internal static List<CanvasItem> FadeTargets(Node root)
    {
        List<CanvasItem> list = new();
        if (root is CanvasItem rootItem)
        {
            list.Add(rootItem);
        }
        foreach (Node child in root.FindChildren("*", "", true, false))
        {
            if (child is CanvasItem item && item.TopLevel)
            {
                list.Add(item);
            }
        }
        return list;
    }

    internal static void FadeAndFree(Node2D root, float time)
    {
        if (!GodotObject.IsInstanceValid(root))
        {
            return;
        }
        time = Mathf.Max(time, 0.05f);
        Tween tween = root.CreateTween();
        tween.SetParallel(true);
        foreach (CanvasItem item in FadeTargets(root))
        {
            if (GodotObject.IsInstanceValid(item))
            {
                tween.TweenProperty(item, "modulate:a", 0f, time);
            }
        }
        tween.Chain().TweenCallback(Callable.From(() =>
        {
            if (GodotObject.IsInstanceValid(root))
            {
                root.QueueFree();
            }
        }));
    }

    internal static bool IsRosmontis(Player? player) => player?.Character is Rosmontis;

    internal static bool IsRosmontis(Creature? creature) => IsRosmontis(creature?.Player);

    private static Control? GroundHost(NCombatRoom room)
    {
        if (GodotObject.IsInstanceValid(room.BackCombatVfxContainer))
        {
            return room.BackCombatVfxContainer;
        }
        if (GodotObject.IsInstanceValid(room.CombatVfxContainer))
        {
            return room.CombatVfxContainer;
        }
        return null;
    }

    private static Control? FrontHost(NCombatRoom room)
    {
        if (GodotObject.IsInstanceValid(room.CombatVfxContainer))
        {
            return room.CombatVfxContainer;
        }
        return GroundHost(room);
    }

    /// <summary>敌人脚底命中点：优先取血条（HpBarContainer）顶部再上移一点，没有血条时退回生物节点坐标。</summary>
    internal static Vector2 FeetOfNode(NCreature node)
    {
        Vector2 pos = node.GlobalPosition;
        Control? bar = FindHealthBar(node);
        if (bar != null && GodotObject.IsInstanceValid(bar))
        {
            pos.Y = bar.GlobalPosition.Y - FeetAboveHealthBar;
        }
        return pos;
    }

    private static Control? FindHealthBar(Node creatureNode)
    {
        Node? state = creatureNode.GetNodeOrNull("%HealthBar");
        if (state == null)
        {
            return null;
        }
        if (state is NCreatureStateDisplay display)
        {
            Node? hp = display.GetNodeOrNull("%HealthBar");
            if (hp is Control bar)
            {
                Node? container = bar.FindChild("HpBarContainer", true, false);
                if (container is Control c)
                {
                    return c;
                }
                return bar;
            }
        }
        Node? fallback = state.FindChild("HpBarContainer", true, false);
        return fallback as Control ?? state as Control;
    }

    internal static Vector2? FeetOf(Creature? target)
    {
        NCombatRoom? room = NCombatRoom.Instance;
        if (target == null || room == null || !GodotObject.IsInstanceValid(room))
        {
            return null;
        }
        NCreature? node = room.GetCreatureNodeIncludingDying(target);
        if (node == null || !GodotObject.IsInstanceValid(node))
        {
            return null;
        }
        return FeetOfNode(node);
    }

    // 原版命中特效动作：AttackCommand 在每一段攻击命中前遍历 _customHitVfxNodes，
    // 对单体/每个目标调用并把返回节点 AddChildSafely 到目标 GetVfxContainer()。
    private static readonly FieldInfo? CustomHitVfxField = AccessTools.Field(typeof(AttackCommand), "_customHitVfxNodes");
    private static readonly Func<Creature, Node2D?> HitVfxFactory = CreateHitVfxNode;

    internal static void EnsureAttackHitVfx(AttackCommand command)
    {
        if (command == null || !IsRosmontis(command.Attacker) || CustomHitVfxField == null)
        {
            return;
        }
        if (CustomHitVfxField.GetValue(command) is not List<Func<Creature, Node2D?>> list)
        {
            return;
        }
        if (!list.Contains(HitVfxFactory))
        {
            list.Add(HitVfxFactory);
        }
    }

    private static Node2D? CreateHitVfxNode(Creature target)
    {
        if (target == null)
        {
            return null;
        }
        Control? host = target.GetVfxContainer();
        NCreature? node = target.GetCreatureNode();
        if (host == null || node == null || !GodotObject.IsInstanceValid(host) || !GodotObject.IsInstanceValid(node))
        {
            return null;
        }
        PlayAttackHitSfx(host);
        Node2D? fx = BuildEffect(AttackHitScene, 1f, n =>
        {
            // 落下的长条光迹（glowg 拉伸粒子）在 2D 里会越过命中点，按敌人脚底地平线裁剪。
            n.Set("clip_ground_nodes", "glowg");
            n.Set("clip_ground_offset", -AttackHitOffsetY);
        });
        if (fx == null)
        {
            return null;
        }
        Vector2 global = FeetOfNode(node) + new Vector2(0f, AttackHitOffsetY);
        fx.Position = host.GetGlobalTransform().AffineInverse() * global;
        return fx;
    }

    /// <summary>余震打出：在目标脚下播放完整的二技能圆环展开；命中特效由 AttackCommand 命中回调统一触发。</summary>
    internal static void PlayRingExpand(Creature? target)
    {
        NCombatRoom? room = NCombatRoom.Instance;
        if (room == null || !GodotObject.IsInstanceValid(room))
        {
            return;
        }
        Control? host = GroundHost(room);
        Vector2? pos = FeetOf(target);
        if (host == null || pos == null)
        {
            return;
        }
        SpawnEffect(RingExpandScene, host, pos.Value, GroundSquash);
    }

    // ---- 余震瞄准锁定圈 ----

    private static bool _armed;
    private static bool _signalsConnected;
    private static NTargetManager? _targetManager;
    private static RosmontisLockLoop? _lockLoop;
    private static readonly Callable HoverCallable = Callable.From<NCreature>(OnCreatureHovered);
    private static readonly Callable UnhoverCallable = Callable.From<NCreature>(OnCreatureUnhovered);
    private static readonly Callable EndedCallable = Callable.From(OnTargetingEnded);

    private static void EnsureSignals(NTargetManager manager)
    {
        if (_signalsConnected && GodotObject.IsInstanceValid(_targetManager) && ReferenceEquals(_targetManager, manager))
        {
            return;
        }
        _signalsConnected = false;
        _targetManager = manager;
        if (!manager.IsConnected(NTargetManager.SignalName.CreatureHovered, HoverCallable))
        {
            manager.Connect(NTargetManager.SignalName.CreatureHovered, HoverCallable);
        }
        if (!manager.IsConnected(NTargetManager.SignalName.CreatureUnhovered, UnhoverCallable))
        {
            manager.Connect(NTargetManager.SignalName.CreatureUnhovered, UnhoverCallable);
        }
        if (!manager.IsConnected(NTargetManager.SignalName.TargetingEnded, EndedCallable))
        {
            manager.Connect(NTargetManager.SignalName.TargetingEnded, EndedCallable);
        }
        _signalsConnected = true;
    }

    /// <summary>从 StartTargeting 的 Control 参数（NCard）识别是否正在瞄准余震。</summary>
    internal static void OnStartTargeting(Node? control)
    {
        if (control is not NCard node)
        {
            _armed = false;
            DismissLock();
            return;
        }
        NTargetManager? manager = NTargetManager.Instance;
        if (manager == null || !GodotObject.IsInstanceValid(manager))
        {
            return;
        }
        EnsureSignals(manager);
        CardModel? model = node.Model;
        bool match = model is Aftershock card && IsRosmontis(card.Owner);
        _armed = match;
        if (!match)
        {
            DismissLock();
        }
    }

    private static void OnCreatureHovered(NCreature creature)
    {
        if (!_armed || creature == null || !GodotObject.IsInstanceValid(creature))
        {
            return;
        }
        if (_lockLoop != null && GodotObject.IsInstanceValid(_lockLoop) && _lockLoop.Target == creature)
        {
            return;
        }
        DismissLock();
        NCombatRoom? room = NCombatRoom.Instance;
        if (room == null || !GodotObject.IsInstanceValid(room))
        {
            return;
        }
        Control? host = GroundHost(room);
        if (host == null)
        {
            return;
        }
        RosmontisLockLoop loop = new();
        loop.Init(creature);
        host.AddChild(loop);
        loop.GlobalPosition = FeetOfNode(creature);
        _lockLoop = loop;
    }

    private static void OnCreatureUnhovered(NCreature creature)
    {
        if (_lockLoop != null && GodotObject.IsInstanceValid(_lockLoop) && _lockLoop.Target == creature)
        {
            DismissLock();
        }
    }

    private static void OnTargetingEnded()
    {
        _armed = false;
        DismissLock();
    }

    private static void DismissLock()
    {
        if (_lockLoop != null && GodotObject.IsInstanceValid(_lockLoop))
        {
            _lockLoop.Dismiss();
        }
        _lockLoop = null;
    }
}

/// <summary>
/// 官方一次性生命周期：等播放器 <c>is_finished()</c>（粒子与动画都结束）后，
/// 再按根部 <c>_delayToFinish</c> 渐隐释放；渐隐同时覆盖 top_level 粒子。
/// </summary>
internal sealed partial class RosmontisEffectLife : Node
{
    internal Node2D Effect = null!;

    private bool _finishing;

    public override void _Process(double delta)
    {
        if (!GodotObject.IsInstanceValid(Effect))
        {
            QueueFree();
            return;
        }
        if (_finishing)
        {
            return;
        }
        bool done = Effect.HasMethod("is_finished") && (bool)Effect.Call("is_finished");
        if (!done)
        {
            return;
        }
        _finishing = true;
        float linger = 0f;
        if (Effect.HasMethod("get_delay_to_finish"))
        {
            linger = (float)Effect.Call("get_delay_to_finish");
        }
        RosmontisCombatVfx.FadeAndFree(Effect, linger > 0.05f ? linger : 0.25f);
    }
}

/// <summary>
/// 敌人脚下的余震锁定圈：只取 <c>rosmon_skill_02_range</c> 的旋转圆环/横向光条节点，
/// 每 0.8s 重播并交叉淡出，模拟循环锁定。
/// </summary>
internal sealed partial class RosmontisLockLoop : Node2D
{
    private const float CycleSeconds = 0.8f;
    private const float CycleFadeIn = 0.12f;
    private const float CycleFadeOut = 0.18f;
    private const string LockOnlyNodes = "kuohuan_02,xian,xian_02,andi,andi_02";

    private NCreature _target = null!;
    private Node2D? _current;
    private float _cycleTime;
    private bool _dismissed;

    internal NCreature Target => _target;

    internal void Init(NCreature target)
    {
        _target = target;
    }

    public override void _Ready()
    {
        if (GodotObject.IsInstanceValid(_target))
        {
            GlobalPosition = RosmontisCombatVfx.FeetOfNode(_target);
        }
        SpawnCycle();
    }

    public override void _Process(double delta)
    {
        if (_dismissed)
        {
            return;
        }
        if (!GodotObject.IsInstanceValid(_target) || _target.Entity == null || !_target.Entity.IsAlive)
        {
            QueueFree();
            return;
        }
        GlobalPosition = RosmontisCombatVfx.FeetOfNode(_target);
        _cycleTime += (float)delta;
        if (_cycleTime >= CycleSeconds)
        {
            _cycleTime = 0f;
            SpawnCycle();
        }
    }

    private void SpawnCycle()
    {
        Node2D? old = _current;
        if (old != null && GodotObject.IsInstanceValid(old))
        {
            List<CanvasItem> oldItems = RosmontisCombatVfx.FadeTargets(old);
            Tween fadeOut = old.CreateTween();
            fadeOut.SetParallel(true);
            foreach (CanvasItem item in oldItems)
            {
                if (GodotObject.IsInstanceValid(item))
                {
                    fadeOut.TweenProperty(item, "modulate:a", 0f, CycleFadeOut);
                }
            }
            fadeOut.Chain().TweenCallback(Callable.From(() =>
            {
                if (GodotObject.IsInstanceValid(old))
                {
                    old.QueueFree();
                }
            }));
        }
        Node2D? node = RosmontisCombatVfx.SpawnEffect(
            RosmontisCombatVfx.LockScene,
            this,
            GlobalPosition,
            RosmontisCombatVfx.GroundSquash,
            n =>
            {
                n.Set("only_nodes", LockOnlyNodes);
                // 锁定圈每 0.8s 重播，不走 prefab 根部的 0.4s FxDelay。
                n.Set("honor_fx_delay", false);
            });
        if (node == null)
        {
            _current = null;
            return;
        }
        List<CanvasItem> items = RosmontisCombatVfx.FadeTargets(node);
        foreach (CanvasItem item in items)
        {
            item.Modulate = new Color(1f, 1f, 1f, 0f);
        }
        Tween fadeIn = node.CreateTween();
        fadeIn.SetParallel(true);
        foreach (CanvasItem item in items)
        {
            fadeIn.TweenProperty(item, "modulate:a", 1f, CycleFadeIn);
        }
        _current = node;
    }

    internal void Dismiss()
    {
        if (_dismissed)
        {
            return;
        }
        _dismissed = true;
        List<CanvasItem> items = RosmontisCombatVfx.FadeTargets(this);
        Tween tween = CreateTween();
        tween.SetParallel(true);
        foreach (CanvasItem item in items)
        {
            if (GodotObject.IsInstanceValid(item))
            {
                tween.TweenProperty(item, "modulate:a", 0f, 0.12f);
            }
        }
        tween.Chain().TweenCallback(Callable.From(() =>
        {
            if (GodotObject.IsInstanceValid(this))
            {
                QueueFree();
            }
        }));
    }
}

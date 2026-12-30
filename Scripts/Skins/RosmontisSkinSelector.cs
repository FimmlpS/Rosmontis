using System.Reflection;
using BaseLib.Utils;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Audio;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using RosmontisCharacter = Rosmontisa.Scripts.Characters.Rosmontis;

namespace Rosmontisa.Scripts.Skins;

/// <summary>
/// 角色选择界面右侧的皮肤选择器（交互与布局沿用 Reed / Typhon）：
/// 左右箭头切换、中间显示当前皮肤名、右侧淡色显示下一个皮肤名，背后是当前皮肤的待机模型。
/// 切换结果写进 mod 配置，重启 / SL 都不会丢。
///
/// <para>只在当前选中的角色是迷迭香时才构建预览：Reed 的版本在 <c>_Ready</c> 里无条件
/// <c>Refresh() → BuildPreview()</c>，选其他职业读档进入角色选择界面时会去加载已保存皮肤的
/// <c>.tres</c>，触发 invalid UID / Asset not cached 警告与后续报错。这里把预览推迟到
/// <c>_Process</c> 检测到选中迷迭香之后。</para>
/// </summary>
public sealed partial class RosmontisSkinSelector : Control
{
    public static RosmontisSkinSelector? Instance { get; private set; }

    private const float ArrowSize = 64f;

    /// <summary>整套 UI（含预览模型）的缩放：以面板中心为轴缩到这里。</summary>
    private const float UiScale = 0.8f;

    private const string LeftArrowPath = "res://images/atlases/ui_atlas.sprites/settings_tiny_left_arrow.tres";
    private const string RightArrowPath = "res://images/atlases/ui_atlas.sprites/settings_tiny_right_arrow.tres";

    private static readonly FieldInfo? SelectedButtonField =
        AccessTools.Field(typeof(NCharacterSelectScreen), "_selectedButton");
    private static readonly FieldInfo? NameLabelField =
        AccessTools.Field(typeof(NCharacterSelectScreen), "_name");

    private static readonly Color GoldColor = new("ffd75e");
    private static readonly Color TitleColor = new("f2d8a0");
    private static readonly Color NextColor = new(1f, 1f, 1f, 0.45f);

    private Control _scaled = null!;
    private Node2D _previewHolder = null!;
    private NCreatureVisuals? _preview;
    private TextureButton _left = null!;
    private TextureButton _right = null!;
    private Label _title = null!;
    private Label _current = null!;
    private Label _next = null!;

    private Vector2 _lastViewport;
    private int _previewSkin = -1;

    public static RosmontisSkinSelector Attach(NCharacterSelectScreen screen)
    {
        if (Instance != null && GodotObject.IsInstanceValid(Instance))
        {
            return Instance;
        }
        RosmontisSkinSelector selector = new() { Name = "RosmontisSkinSelector" };
        screen.AddChild(selector);
        return selector;
    }

    public override void _Ready()
    {
        Instance = this;
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Visible = false; // 只有选中迷迭香后才显示

        // 所有内容放进一个可整体缩放的子容器：以面板中心为轴 0.8 倍，锚点仍按屏幕坐标计算。
        _scaled = new Control { Name = "Scaled", MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_scaled);
        _scaled.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        _previewHolder = new Node2D { Name = "SkinPreview" };
        _scaled.AddChild(_previewHolder);

        Font? font = (NameLabelField?.GetValue(GetParent()) as Label)?.GetThemeFont("font");
        _title = MakeLabel(font, 34, TitleColor);
        _current = MakeLabel(font, 44, GoldColor);
        _next = MakeLabel(font, 28, NextColor);
        _scaled.AddChild(_title);
        _scaled.AddChild(_current);
        _scaled.AddChild(_next);

        _left = MakeArrow(LeftArrowPath, -1);
        _right = MakeArrow(RightArrowPath, 1);
        _scaled.AddChild(_left);
        _scaled.AddChild(_right);

        Layout();
        // 注意：这里不调用 Refresh()。进入角色选择界面的可能是任何职业，
        // 等 _Process 检测到当前选中迷迭香后再构建皮肤预览。
        SetProcess(true);
    }

    public override void _ExitTree()
    {
        if (ReferenceEquals(Instance, this))
        {
            Instance = null;
        }
    }

    public override void _Process(double delta)
    {
        if (GetViewportRect().Size != _lastViewport)
        {
            Layout();
        }
        bool shouldShow = IsRosmontisSelected();
        if (Visible != shouldShow)
        {
            Visible = shouldShow;
            if (shouldShow)
            {
                Refresh();
            }
            else
            {
                ClearPreview();
            }
        }
    }

    private bool IsRosmontisSelected()
    {
        if (GetParent() is not NCharacterSelectScreen screen)
        {
            return false;
        }
        if (SelectedButtonField?.GetValue(screen) is not NCharacterSelectButton button)
        {
            return false;
        }
        return !button.IsRandom && !button.IsLocked && button.Character is RosmontisCharacter;
    }

    private void Cycle(int direction)
    {
        int count = RosmontisSkins.All.Count;
        RosmontisSkins.Index = (RosmontisSkins.Index + direction + count) % count;
        Refresh();
    }

    private void Refresh()
    {
        try
        {
            int index = RosmontisSkins.Index;
            _title.Text = new LocString("static_hover_tips", "ROSMONTISA-SKIN.title").GetFormattedText();
            _current.Text = RosmontisSkins.NameOf(index);
            _next.Text = RosmontisSkins.NameOf((index + 1) % RosmontisSkins.All.Count);
            BuildPreview(index);
        }
        catch (Exception e)
        {
            GD.PushWarning($"[RosmontisSkin] 刷新皮肤选择器失败：{e.Message}");
        }
    }

    private void ClearPreview()
    {
        foreach (Node child in _previewHolder.GetChildren())
        {
            child.QueueFree();
        }
        _preview = null;
        _previewSkin = -1;
    }

    private void BuildPreview(int index)
    {
        // 只有当前确实选中迷迭香、且选择器可见时才加载预览场景。
        if (!Visible || !IsRosmontisSelected())
        {
            return;
        }
        if (_previewSkin == index && _preview != null && GodotObject.IsInstanceValid(_preview))
        {
            return;
        }
        ClearPreview();
        _previewSkin = index;

        try
        {
            string modelPath = RosmontisSkins.At(index).ModelPath;
            // 直接走 ResourceLoader 而不是 PreloadManager.Cache：mod 场景不在预加载缓存里，
            // 走 Cache 会额外刷 "Asset not cached" 警告。
            PackedScene? scene = ResourceLoader.Load<PackedScene>(modelPath, null, ResourceLoader.CacheMode.Reuse);
            if (scene == null)
            {
                GD.PushWarning($"[RosmontisSkin] 皮肤预览场景加载失败：{modelPath}");
                return;
            }
            Node root = scene.Instantiate();
            if (root is not Node2D node)
            {
                root.QueueFree();
                return;
            }
            node.Scale = Vector2.One * 1.35f;
            _previewHolder.AddChild(node);

            if (root is NCreatureVisuals visuals)
            {
                _preview = visuals;
                MegaSprite? spine = visuals.SpineBody;
                if (spine != null)
                {
                    // 骨架异步建好后再播待机；期间骨架加载失败也不会卡住 UI。
                    this.RunWhenSpineReady(spine, state =>
                    {
                        try
                        {
                            state.SetAnimation("Idle", loop: true);
                        }
                        catch (Exception e)
                        {
                            GD.PushWarning($"[RosmontisSkin] 皮肤预览动画失败：{e.Message}");
                        }
                    });
                }
            }
        }
        catch (Exception e)
        {
            GD.PushWarning($"[RosmontisSkin] 皮肤预览加载失败（{RosmontisSkins.At(index).ModelPath}）：{e.Message}");
        }
    }

    private Label MakeLabel(Font? font, int size, Color color)
    {
        Label label = new()
        {
            MouseFilter = MouseFilterEnum.Ignore,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        if (font != null)
        {
            label.AddThemeFontOverride("font", font);
        }
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeColorOverride("font_outline_color", new Color(0f, 0f, 0f, 0.65f));
        label.AddThemeConstantOverride("outline_size", 6);
        return label;
    }

    private TextureButton MakeArrow(string texturePath, int direction)
    {
        TextureButton button = new()
        {
            Name = direction < 0 ? "LeftArrow" : "RightArrow",
            TextureNormal = PreloadManager.Cache.GetTexture2D(texturePath),
            IgnoreTextureSize = true,
            StretchMode = TextureButton.StretchModeEnum.KeepAspectCentered,
            CustomMinimumSize = new Vector2(ArrowSize, ArrowSize),
            Size = new Vector2(ArrowSize, ArrowSize),
            MouseFilter = MouseFilterEnum.Stop,
            FocusMode = FocusModeEnum.None,
        };
        button.Pressed += () =>
        {
            SfxCmd.Play(FmodSfx.uiClick);
            Cycle(direction);
        };
        button.MouseEntered += () =>
        {
            button.SelfModulate = new Color(1.25f, 1.25f, 1.25f);
            SfxCmd.Play(FmodSfx.uiHover);
        };
        button.MouseExited += () => button.SelfModulate = Colors.White;
        return button;
    }

    /// <summary>与 Reed / Typhon 同一套布局：右侧 80% 宽度处居中，标题在上、当前名在脚下、下一个名在右下、箭头分列两侧。</summary>
    private void Layout()
    {
        Vector2 viewport = GetViewportRect().Size;
        _lastViewport = viewport;
        float cx = viewport.X * 0.8f;
        float cy = viewport.Y * 0.5f;

        _scaled.PivotOffset = new Vector2(cx, cy);
        _scaled.Scale = Vector2.One * UiScale;

        _previewHolder.Position = new Vector2(cx, cy + 120f);
        SetCentered(_title, cx, cy - 250f, 460f, 50f);
        SetCentered(_current, cx, cy + 190f, 460f, 60f);
        SetCentered(_next, cx + 150f, cy + 232f, 320f, 42f);
        CenterOn(_left, new Vector2(cx - 210f, cy - 40f));
        CenterOn(_right, new Vector2(cx + 210f, cy - 40f));
    }

    private static void SetCentered(Control control, float cx, float cy, float width, float height)
    {
        control.Size = new Vector2(width, height);
        control.Position = new Vector2(cx - width * 0.5f, cy - height * 0.5f);
    }

    private static void CenterOn(Control control, Vector2 center)
    {
        control.Size = new Vector2(ArrowSize, ArrowSize);
        control.Position = center - control.Size * 0.5f;
    }
}

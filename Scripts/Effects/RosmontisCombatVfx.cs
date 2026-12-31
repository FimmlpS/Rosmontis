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
using Rosmontisa.Scripts.Skins;

namespace Rosmontisa.Scripts.Effects;

/// <summary>
/// 迷迭香战斗特效：普通攻击命中（战术装备落地）、余震瞄准锁定圈（循环）与二技能圆环展开。
/// 地面圈类特效按俯视压扁 Y 轴，挂在 BackCombatVfxContainer（角色身后、背景之上）。
/// </summary>
internal static class RosmontisCombatVfx
{
    internal const string EffectDir = "res://Rosmontisa/scenes/Effects/stronghold/";
    private const string AttackHitScene = EffectDir + "rosmon_attack_a_hit_01_stronghold.tscn";
    private const string AttackSfxPath = "res://Rosmontisa/audio/sfx/rosmon_attack_hit.mp3";
    private const string S3AttackSfxPath = "res://Rosmontisa/audio/sfx/rosmon_attack_s3_hit.mp3";
    private const string RingExpandScene = EffectDir + "rosmon_skill_02_range_02_stronghold.tscn";
    internal const string LockScene = EffectDir + "rosmon_skill_02_range_stronghold.tscn";

    /// <summary>二技能圆形特效的俯视压扁比例（Arknights 战场相机约 30° 俯角 → sin30°）。</summary>
    internal const float GroundSquash = 0.5f;
    /// <summary>命中特效整体下移量：让石块/装备落点对齐敌人脚底（特效自身的冲击中心在根节点上方）。</summary>
    private const float AttackHitOffsetY = 40f;
    /// <summary>敌人血条顶边再上移一点 = 脚底命中线。</summary>
    private const float FeetAboveHealthBar = 12f;

    private static readonly Dictionary<string, PackedScene?> Cache = new();
    private static readonly Dictionary<string, AudioStream?> SfxCache = new();
    private static ulong _lastSfxFrame = ulong.MaxValue;

    internal const string PoolAttackHit = "attack_hit";
    internal const string PoolS3HitPrefix = "s3_hit_";
    internal const string PoolS3Stone = "s3_stone";
    internal const string PoolS3Range = "s3_range";
    internal const string PoolS3Cast = "s3_cast";
    internal const string PoolRingExpand = "ring_expand";
    internal const string PoolLock = "lock";
    internal const string PoolRosBuffBehind = "ros_buff_behind";
    internal const string PoolRosBuffFront = "ros_buff_front";
    internal const string PoolRosStart = "ros_start";
    internal const string PoolGearStart = "gear_start";
    internal const string PoolGearRange = "gear_range";
    internal const string PoolGearBuff = "gear_buff";

    private sealed record VfxSpec(string Key, string Scene, float Squash, Action<Node2D>? Configure, int Target, bool AutoFree);

    private static List<VfxSpec>? _specList;
    private static Dictionary<string, VfxSpec>? _specMap;
    private static List<VfxSpec> SpecList => _specList ??= BuildSpecs();
    private static Dictionary<string, VfxSpec> SpecMap => _specMap ??= SpecList.ToDictionary(s => s.Key);

    private static readonly Dictionary<string, List<Node2D>> PreparedSpares = new();
    private static Node2D? _poolRoot;
    private static NCombatRoom? _poolRoom;
    private static RosmontisVfxPoolDriver? _poolDriver;

    private static List<VfxSpec> BuildSpecs() =>
    [
        new(PoolAttackHit, AttackHitScene, 1f, ConfigureHitClip, 1, true),
        new(PoolS3HitPrefix + "0", S3HitScenes[0], 1f, ConfigureHitClip, 1, true),
        new(PoolS3HitPrefix + "1", S3HitScenes[1], 1f, ConfigureHitClip, 1, true),
        new(PoolS3HitPrefix + "2", S3HitScenes[2], 1f, ConfigureHitClip, 1, true),
        new(PoolS3HitPrefix + "3", S3HitScenes[3], 1f, ConfigureHitClip, 1, true),
        new(PoolS3Stone, S3HitStoneScene, 1f, null, 2, true),
        new(PoolS3Range, S3RangeScene, GroundSquash, null, 2, true),
        new(PoolS3Cast, S3AttackCastScene, 1f, null, 1, true),
        new(PoolRingExpand, RingExpandScene, GroundSquash, null, 2, true),
        new(PoolLock, LockScene, GroundSquash, ConfigureLock, 1, true),
        new(PoolRosBuffBehind, RosmontisS3Vfx.RosBuffScene, 1f, ConfigureRosBuffBehind, 1, false),
        new(PoolRosBuffFront, RosmontisS3Vfx.RosBuffScene, 1f, ConfigureRosBuffFront, 1, false),
        new(PoolRosStart, RosmontisS3Vfx.RosStartScene, 1f, ConfigureRosStartClip, 1, true),
        new(PoolGearStart, RosmontisS3Vfx.GearStartScene, 1f, ConfigureGearStartClip, 2, true),
        new(PoolGearRange, RosmontisS3Vfx.GearRangeScene, 1f, null, 2, true),
        new(PoolGearBuff, RosmontisS3Vfx.GearBuffScene, 1f, null, 2, false),
    ];

    internal static void ConfigureHitClip(Node2D n)
    {
        n.Set("clip_ground_nodes", "glowg");
        n.Set("clip_ground_offset", -AttackHitOffsetY);
    }

    private static void ConfigureRosStartClip(Node2D n)
    {
        n.Set("clip_ground_nodes", "glowg");
        n.Set("clip_ground_offset", 0.0);
    }

    private static void ConfigureGearStartClip(Node2D n)
    {
        n.Set("clip_ground_nodes", "trail");
        n.Set("clip_ground_offset", 0.0);
    }

    private static void ConfigureRosBuffBehind(Node2D n) => n.Set("only_nodes", RosmontisS3Vfx.PurpleNodes);

    private static void ConfigureRosBuffFront(Node2D n) => n.Set("skip_nodes", RosmontisS3Vfx.PurpleNodes);

    private static void ConfigureLock(Node2D n)
    {
        n.Set("only_nodes", RosmontisLockLoop.LockOnlyNodes);
        n.Set("honor_fx_delay", false);
    }

    private static readonly string[] RuntimeShaders =
    [
        "effect_fx_mix", "effect_fx_add",
        "effect_fx_disturb_mix", "effect_fx_disturb_add",
        "effect_fx_disturb_particle", "effect_fx_disturb_particle_add",
        "effect_fx_disturb_anchor_mix", "effect_fx_disturb_anchor_add",
        "effect_fx_disturb_origin_mix", "effect_fx_disturb_origin_add",
        "effect_fx_ram_mix", "effect_fx_ram_add",
    ];

    /// <summary>Mod 初始化时预载着色器、粒子脚本、特效场景/音效与当前皮肤战术装备模型，摊掉开局首次载入。</summary>
    internal static void PreloadStatic()
    {
        try
        {
            foreach (string name in RuntimeShaders)
            {
                GD.Load<Shader>("res://addons/stronghold_fx/" + name + ".gdshader");
            }
            GD.Load<Script>("res://addons/stronghold_fx/StrongholdParticleSystem.gd");
            foreach (VfxSpec spec in SpecList)
            {
                LoadScene(spec.Scene);
            }
            LoadSfx(AttackSfxPath);
            LoadSfx(S3AttackSfxPath);
            LoadSfx(RosmontisS3Vfx.S3ActivateSfx);
            LoadSfx(RosmontisS3Vfx.GearDeploySfx);
            LoadScene(RosmontisSkins.Current.TokenPath);
        }
        catch (Exception e)
        {
            Log.Warn($"[RosmontisVfx] static preload failed: {e.Message}");
        }
    }

    /// <summary>战斗开始后逐帧预建各特效的常驻备用实例，避免首次打出卡牌时集中构建/编译卡顿。</summary>
    internal static void PrewarmForCombat(NCombatRoom room)
    {
        if (room == null || !GodotObject.IsInstanceValid(room))
        {
            return;
        }
        if (ReferenceEquals(_poolRoom, room) && _poolRoot != null && GodotObject.IsInstanceValid(_poolRoot))
        {
            return;
        }
        ResetPool();
        if (!GodotObject.IsInstanceValid(room))
        {
            return;
        }
        Node2D root = new()
        {
            Name = "RosmontisVfxPool",
            Visible = false,
            ProcessMode = Node.ProcessModeEnum.Disabled,
        };
        room.AddChild(root);
        _poolRoot = root;
        _poolRoom = room;
        RosmontisVfxPoolDriver driver = new()
        {
            Name = "RosmontisVfxPoolDriver",
            Initial = true,
        };
        room.AddChild(driver);
        _poolDriver = driver;
        PreloadTokenAssets(root);
        LoadSfx(AttackSfxPath);
        LoadSfx(S3AttackSfxPath);
        LoadSfx(RosmontisS3Vfx.S3ActivateSfx);
        LoadSfx(RosmontisS3Vfx.GearDeploySfx);
    }

    private static void PreloadTokenAssets(Node2D poolRoot)
    {
        try
        {
            string tokenPath = RosmontisSkins.Current.TokenPath;
            PackedScene? tokenScene = LoadScene(tokenPath);
            if (tokenScene != null)
            {
                Node? warm = tokenScene.Instantiate();
                if (warm != null)
                {
                    poolRoot.AddChild(warm);
                }
            }
        }
        catch (Exception e)
        {
            Log.Warn($"[RosmontisVfx] token preload failed: {e.Message}");
        }
    }

    private static void ResetPool()
    {
        PreparedSpares.Clear();
        if (_poolDriver != null && GodotObject.IsInstanceValid(_poolDriver))
        {
            _poolDriver.QueueFree();
        }
        if (_poolRoot != null && GodotObject.IsInstanceValid(_poolRoot))
        {
            _poolRoot.QueueFree();
        }
        _poolDriver = null;
        _poolRoot = null;
        _poolRoom = null;
    }

    private static bool IsPoolReady()
    {
        if (_poolRoot == null || !GodotObject.IsInstanceValid(_poolRoot) || !_poolRoot.IsInsideTree())
        {
            return false;
        }
        NCombatRoom? current = NCombatRoom.Instance;
        return _poolRoom != null && GodotObject.IsInstanceValid(_poolRoom) && ReferenceEquals(_poolRoom, current);
    }

    private static List<Node2D> Bucket(string key)
    {
        if (!PreparedSpares.TryGetValue(key, out List<Node2D>? list))
        {
            list = new List<Node2D>();
            PreparedSpares[key] = list;
        }
        return list;
    }

    internal static bool PoolTick()
    {
        if (_poolRoot == null || !GodotObject.IsInstanceValid(_poolRoot))
        {
            return false;
        }
        foreach (VfxSpec spec in SpecList)
        {
            List<Node2D> bucket = Bucket(spec.Key);
            for (int i = bucket.Count - 1; i >= 0; i--)
            {
                if (bucket[i] == null || !GodotObject.IsInstanceValid(bucket[i]))
                {
                    bucket.RemoveAt(i);
                }
            }
            if (bucket.Count >= spec.Target)
            {
                continue;
            }
            Node2D? spare = CreatePrepared(spec);
            if (spare != null)
            {
                bucket.Add(spare);
                return true;
            }
        }
        return false;
    }

    private static Node2D? CreatePrepared(VfxSpec spec)
    {
        if (_poolRoot == null || !GodotObject.IsInstanceValid(_poolRoot))
        {
            return null;
        }
        PackedScene? packed = LoadScene(spec.Scene);
        if (packed == null || packed.Instantiate() is not Node2D node)
        {
            return null;
        }
        node.SetMeta("rosmon_pool_key", spec.Key);
        node.Set("prepared", true);
        node.Set("z_scale", 0.0);
        node.Set("z_max_relative", 8);
        spec.Configure?.Invoke(node);
        node.Scale = new Vector2(1f, spec.Squash);
        if (spec.AutoFree && node.HasMethod("is_finished"))
        {
            node.AddChild(new RosmontisEffectLife { Effect = node });
        }
        _poolRoot.AddChild(node);
        return node;
    }

    private static bool TryTakeSpare(string key, out Node2D? node)
    {
        node = null;
        if (!IsPoolReady())
        {
            return false;
        }
        List<Node2D> bucket = Bucket(key);
        while (bucket.Count > 0)
        {
            Node2D candidate = bucket[^1];
            bucket.RemoveAt(bucket.Count - 1);
            if (candidate != null && GodotObject.IsInstanceValid(candidate) && candidate.IsInsideTree())
            {
                node = candidate;
                return true;
            }
        }
        return false;
    }

    private static void RefreshGroundClip(Node2D node)
    {
        if (node.HasMethod("refresh_ground_clip"))
        {
            node.Call("refresh_ground_clip");
        }
    }

    /// <summary>取出预热备用实例（未入树），供 AttackCommand 等外部调用方 AddChild；无备用时现建。</summary>
    internal static Node2D? BuildPooled(string key)
    {
        if (!SpecMap.TryGetValue(key, out VfxSpec? spec))
        {
            return null;
        }
        if (TryTakeSpare(key, out Node2D? spare) && spare != null)
        {
            if (_poolRoot != null && GodotObject.IsInstanceValid(_poolRoot))
            {
                _poolRoot.RemoveChild(spare);
            }
            spare.Set("start_on_enter", true);
            spare.Set("prepared", false);
            spare.Visible = true;
            spare.Modulate = Colors.White;
            spare.ProcessMode = Node.ProcessModeEnum.Disabled;
            return spare;
        }
        Node2D? fresh = BuildEffect(spec.Scene, spec.Squash, spec.Configure, spec.AutoFree);
        if (fresh != null)
        {
            fresh.SetMeta("rosmon_pool_key", key);
        }
        return fresh;
    }

    /// <summary>取出预热备用实例并挂到 host 上开始播放；无备用时现建。</summary>
    internal static Node2D? SpawnPooled(string key, Node host, Vector2 globalPos)
    {
        if (!SpecMap.TryGetValue(key, out VfxSpec? spec))
        {
            return null;
        }
        if (TryTakeSpare(key, out Node2D? spare) && spare != null)
        {
            spare.Reparent(host, false);
            spare.Scale = new Vector2(1f, spec.Squash);
            spare.GlobalPosition = globalPos;
            spare.Modulate = Colors.White;
            if (spare.HasMethod("begin"))
            {
                spare.Call("begin");
            }
            else
            {
                spare.ProcessMode = Node.ProcessModeEnum.Inherit;
                spare.Visible = true;
            }
            RefreshGroundClip(spare);
            return spare;
        }
        Node2D? node = BuildEffect(spec.Scene, spec.Squash, spec.Configure, spec.AutoFree);
        if (node == null)
        {
            return null;
        }
        node.SetMeta("rosmon_pool_key", key);
        host.AddChild(node);
        node.GlobalPosition = globalPos;
        RefreshGroundClip(node);
        return node;
    }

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

    internal static AudioStream? LoadSfx(string resPath)
    {
        if (SfxCache.TryGetValue(resPath, out AudioStream? stream))
        {
            return stream;
        }
        stream = GD.Load<AudioStream>(resPath);
        if (stream == null)
        {
            Log.Warn($"[RosmontisVfx] missing sfx {resPath}");
        }
        SfxCache[resPath] = stream;
        return stream;
    }

    /// <summary>播放音效：音量按本体 master²×sfx² 实时映射（跟随设置里的主音量/音效音量）。</summary>
    internal static void PlaySfx(Node host, string resPath, bool dedupeFrame = false, float volumeScale = 1f)
    {
        if (!GodotObject.IsInstanceValid(host))
        {
            return;
        }
        if (dedupeFrame)
        {
            ulong frame = Engine.GetProcessFrames();
            if (_lastSfxFrame == frame)
            {
                return;
            }
            _lastSfxFrame = frame;
        }
        AudioStream? stream = LoadSfx(resPath);
        if (stream == null)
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
        float gain = Mathf.Clamp(master * master * sfx * sfx * volumeScale, 0f, 1f);
        AudioStreamPlayer player = new()
        {
            Stream = stream,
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

    /// <summary>攻击命中音效（卫戍协议 Rosmontis 普攻音效，同一帧多目标只播一次）。</summary>
    internal static void PlayAttackHitSfx(Node host)
        => PlaySfx(host, AttackSfxPath, dedupeFrame: true);

    /// <summary>构造特效节点（未入树）。交给原版 AttackCommand 自定义命中特效回调使用。</summary>
    internal static Node2D? BuildEffect(string scenePath, float squashY, Action<Node2D>? configure = null, bool autoFree = true)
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
        if (autoFree && node.HasMethod("is_finished"))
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
        tween.Chain().TweenCallback(Callable.From(() => ReleaseEffect(root)));
    }

    /// <summary>回收已淡出的特效回预热池；池不可用时直接释放。</summary>
    internal static void ReleaseEffect(Node2D? node)
    {
        if (node == null || !GodotObject.IsInstanceValid(node))
        {
            return;
        }
        string key = node.HasMeta("rosmon_pool_key") ? node.GetMeta("rosmon_pool_key").AsString() : "";
        if (key != "" && _poolRoot != null && GodotObject.IsInstanceValid(_poolRoot) && IsPoolReady()
            && SpecMap.TryGetValue(key, out VfxSpec? spec))
        {
            List<Node2D> bucket = Bucket(key);
            int count = 0;
            for (int i = bucket.Count - 1; i >= 0; i--)
            {
                if (bucket[i] == null || !GodotObject.IsInstanceValid(bucket[i]))
                {
                    bucket.RemoveAt(i);
                }
                else
                {
                    count++;
                }
            }
            if (count < spec.Target && ReferenceEquals(node.GetParent(), _poolRoot) == false)
            {
                foreach (Node child in node.GetChildren())
                {
                    if (child is RosmontisEffectOpacity)
                    {
                        node.RemoveChild(child);
                        child.QueueFree();
                    }
                }
                if (node.HasMethod("reset_for_pool"))
                {
                    node.Call("reset_for_pool");
                }
                foreach (Node child in node.GetChildren())
                {
                    if (child is RosmontisEffectLife life)
                    {
                        life.ResetForPool();
                    }
                }
                node.Set("start_on_enter", false);
                if (node.IsInsideTree() && _poolRoot.IsInsideTree())
                {
                    node.Reparent(_poolRoot, false);
                }
                else if (_poolRoot.IsInsideTree())
                {
                    _poolRoot.AddChild(node);
                }
                bucket.Add(node);
                return;
            }
        }
        node.QueueFree();
    }

    /// <summary>把一组淡出目标（根 + top_level 粒子）渐变到指定 alpha。</summary>
    internal static void FadeGroup(Node2D root, float targetAlpha, float time, Action? onDone = null)
    {
        if (!GodotObject.IsInstanceValid(root))
        {
            return;
        }
        Tween tween = root.CreateTween();
        tween.SetParallel(true);
        foreach (CanvasItem item in FadeTargets(root))
        {
            if (GodotObject.IsInstanceValid(item))
            {
                tween.TweenProperty(item, "modulate:a", targetAlpha, Mathf.Max(time, 0.01f));
            }
        }
        if (onDone != null)
        {
            tween.Chain().TweenCallback(Callable.From(onDone));
        }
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
    private const float RingOpacity = 0.75f;
    private static readonly Func<Creature, Node2D?> HitVfxFactory = CreateHitVfxNode;
    private static readonly Func<Creature, Node2D?> S3HitVfxFactory = CreateS3HitVfxNode;
    private static readonly string[] S3HitScenes =
    [
        EffectDir + "rosmon_skill_03_b_hit_01_stronghold.tscn",
        EffectDir + "rosmon_skill_03_b_hit_02_stronghold.tscn",
        EffectDir + "rosmon_skill_03_b_hit_03_stronghold.tscn",
        EffectDir + "rosmon_skill_03_b_hit_04_stronghold.tscn",
    ];
    private const string S3HitStoneScene = EffectDir + "rosmon_skill_03_b_hit_01_stone_stronghold.tscn";
    private const string S3RangeScene = EffectDir + "rosmon_skill_03_range_stronghold.tscn";
    private const string S3AttackCastScene = EffectDir + "rosmon_skill_03_start_02_stronghold.tscn";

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
        if (RosmontisAnimationMode.IsSpecial(command.Attacker))
        {
            PlayS3AttackCast(command.Attacker!);
            if (!list.Contains(S3HitVfxFactory))
            {
                list.Add(S3HitVfxFactory);
            }
        }
        else if (!list.Contains(HitVfxFactory))
        {
            list.Add(HitVfxFactory);
        }
    }

    private static void PlayS3AttackCast(Creature attacker)
    {
        NCombatRoom? room = NCombatRoom.Instance;
        if (room == null || !GodotObject.IsInstanceValid(room))
        {
            return;
        }
        NCreature? node = room.GetCreatureNode(attacker);
        Control? host = FrontHost(room);
        if (node == null || host == null || !GodotObject.IsInstanceValid(node))
        {
            return;
        }
        SpawnPooled(PoolS3Cast, host, node.GlobalPosition);
    }

    private static Node2D? CreateS3HitVfxNode(Creature target)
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
        PlaySfx(host, S3AttackSfxPath, dedupeFrame: true);
        int variant = Random.Shared.Next(S3HitScenes.Length);
        Node2D? fx = BuildPooled(PoolS3HitPrefix + variant);
        if (fx == null)
        {
            return null;
        }
        Vector2 feet = FeetOfNode(node);
        Vector2 global = feet + new Vector2(0f, AttackHitOffsetY);
        fx.Position = host.GetGlobalTransform().AffineInverse() * global;
        SpawnPooled(PoolS3Stone, host, global);
        NCombatRoom? room = NCombatRoom.Instance;
        if (room != null && GodotObject.IsInstanceValid(room))
        {
            Control? ground = GroundHost(room);
            if (ground != null)
            {
                SpawnPooled(PoolS3Range, ground, feet);
            }
        }
        return fx;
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
        Node2D? fx = BuildPooled(PoolAttackHit);
        if (fx == null)
        {
            return null;
        }
        Vector2 global = FeetOfNode(node) + new Vector2(0f, AttackHitOffsetY);
        fx.Position = host.GetGlobalTransform().AffineInverse() * global;
        return fx;
    }

    private static void ApplyOpacityScale(Node2D fx, float scale)
    {
        if (scale >= 0.999f)
        {
            return;
        }
        fx.Modulate = new Color(1f, 1f, 1f, scale);
        RosmontisEffectOpacity opacity = new() { Effect = fx, Alpha = scale };
        fx.AddChild(opacity);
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
        Node2D? fx = SpawnPooled(PoolRingExpand, host, pos.Value);
        if (fx != null)
        {
            ApplyOpacityScale(fx, RingOpacity);
        }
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

/// <summary>逐帧补齐预热池缺口；预热完成后降频到每两帧补一个，避免持续占用帧预算。</summary>
internal sealed partial class RosmontisVfxPoolDriver : Node
{
    internal bool Initial = true;
    private int _tick;

    public override void _Process(double delta)
    {
        if (!Initial)
        {
            _tick++;
            if ((_tick & 1) != 0)
            {
                return;
            }
        }
        if (!RosmontisCombatVfx.PoolTick())
        {
            Initial = false;
            SetProcess(false);
        }
    }
}

/// <summary>对不继承父 modulate 的 top_level 画布项单独乘透明度。</summary>
internal sealed partial class RosmontisEffectOpacity : Node
{
    internal Node2D Effect = null!;
    internal float Alpha = 1f;
    private bool _applied;

    public override void _Process(double delta)
    {
        if (_applied)
        {
            return;
        }
        if (!GodotObject.IsInstanceValid(Effect))
        {
            QueueFree();
            return;
        }
        foreach (CanvasItem item in RosmontisCombatVfx.FadeTargets(Effect))
        {
            if (ReferenceEquals(item, Effect) || !GodotObject.IsInstanceValid(item))
            {
                continue;
            }
            Color color = item.Modulate;
            item.Modulate = new Color(color.R, color.G, color.B, color.A * Alpha);
        }
        _applied = true;
        SetProcess(false);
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

    internal void ResetForPool()
    {
        _finishing = false;
    }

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
    internal const string LockOnlyNodes = "kuohuan_02,xian,xian_02,andi,andi_02";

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
            if (_current != null && GodotObject.IsInstanceValid(_current))
            {
                RosmontisCombatVfx.ReleaseEffect(_current);
            }
            _current = null;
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
            fadeOut.Chain().TweenCallback(Callable.From(() => RosmontisCombatVfx.ReleaseEffect(old)));
        }
        Node2D? node = RosmontisCombatVfx.SpawnPooled(
            RosmontisCombatVfx.PoolLock,
            this,
            GlobalPosition);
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
        Node2D? current = _current;
        _current = null;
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
            if (current != null && GodotObject.IsInstanceValid(current))
            {
                RosmontisCombatVfx.ReleaseEffect(current);
            }
            if (GodotObject.IsInstanceValid(this))
            {
                QueueFree();
            }
        }));
    }
}

using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Rosmontisa.Scripts.Effects;

/// <summary>
/// 迷迭香三技能（如你所愿）：自身持续光环、战术装备出现/持续/范围特效与部署音效。
/// 暂用默认皮肤对应的特效与音效。
/// </summary>
internal static class RosmontisS3Vfx
{
    internal const string RosBuffScene = RosmontisCombatVfx.EffectDir + "rosmon_skill_03_buff_stronghold.tscn";
    internal const string RosStartScene = RosmontisCombatVfx.EffectDir + "rosmon_skill_03_start_stronghold.tscn";
    internal const string GearStartScene = RosmontisCombatVfx.EffectDir + "token_rosmon_skill_03_start_stronghold.tscn";
    internal const string GearBuffScene = RosmontisCombatVfx.EffectDir + "token_rosmon_skill_03_buff_stronghold.tscn";
    internal const string GearRangeScene = RosmontisCombatVfx.EffectDir + "token_rosmon_skill_03_range_stronghold.tscn";

    internal const string S3ActivateSfx = "res://Rosmontisa/audio/sfx/rosmon_s3_activate.mp3";
    internal const string GearDeploySfx = "res://Rosmontisa/audio/sfx/rosmon_gear_deploy.mp3";

    private const float FadeIn = 0.35f;
    private const float FadeOut = 0.3f;

    private static readonly Dictionary<Creature, List<Node2D>> RosAuras = new();
    internal const string PurpleNodes = "liudong,liudong_02,andi";

    /// <summary>三技能开关：进入时挂上迷迭香自身持续光环并播放技能开启特效/音效，退出时淡出。</summary>
    internal static void OnRosmontisSpecial(Creature owner, bool active)
    {
        if (owner == null)
        {
            return;
        }
        if (active)
        {
            if (RosAuras.TryGetValue(owner, out List<Node2D>? existing) && existing.Exists(GodotObject.IsInstanceValid))
            {
                return;
            }
            RosAuras.Remove(owner);
            NCombatRoom? room = NCombatRoom.Instance;
            if (room == null || !GodotObject.IsInstanceValid(room))
            {
                return;
            }
            NCreature? node = room.GetCreatureNode(owner);
            if (node == null || !GodotObject.IsInstanceValid(node))
            {
                return;
            }
            AttachRosmontisAura(node);
            PlayRosmontisStart(room, node);
            if (GodotObject.IsInstanceValid(room.CombatVfxContainer))
            {
                RosmontisCombatVfx.PlaySfx(room.CombatVfxContainer, S3ActivateSfx);
            }
        }
        else if (RosAuras.Remove(owner, out List<Node2D>? auras))
        {
            foreach (Node2D aura in auras)
            {
                if (!GodotObject.IsInstanceValid(aura))
                {
                    continue;
                }
                Node2D captured = aura;
                RosmontisCombatVfx.FadeGroup(captured, 0f, FadeOut, () =>
                {
                    RosmontisCombatVfx.ReleaseEffect(captured);
                });
            }
        }
    }

    private static void AttachRosmontisAura(NCreature node)
    {
        NCreatureVisuals? visuals = node.Visuals;
        if (visuals == null || !GodotObject.IsInstanceValid(visuals))
        {
            return;
        }
        Node? body = visuals.GetNodeOrNull("Visuals");
        List<Node2D> auras = new();
        // 紫色流光层放到角色身后，其余（环绕小环/电光）留在身前。
        Node2D? behind = RosmontisCombatVfx.BuildPooled(RosmontisCombatVfx.PoolRosBuffBehind);
        Node2D? front = RosmontisCombatVfx.BuildPooled(RosmontisCombatVfx.PoolRosBuffFront);
        if (behind != null)
        {
            visuals.AddChild(behind);
            if (body != null)
            {
                visuals.MoveChild(behind, body.GetIndex());
            }
            behind.Position = Vector2.Zero;
            FadeInFromZero(behind);
            auras.Add(behind);
        }
        if (front != null)
        {
            visuals.AddChild(front);
            if (body != null)
            {
                visuals.MoveChild(front, body.GetIndex() + 1);
            }
            front.Position = Vector2.Zero;
            FadeInFromZero(front);
            auras.Add(front);
        }
        if (auras.Count > 0)
        {
            RosAuras[node.Entity] = auras;
        }
    }

    private static void PlayRosmontisStart(NCombatRoom room, NCreature node)
    {
        if (!GodotObject.IsInstanceValid(room.CombatVfxContainer))
        {
            return;
        }
        RosmontisCombatVfx.SpawnPooled(RosmontisCombatVfx.PoolRosStart, room.CombatVfxContainer, node.GlobalPosition);
    }

    /// <summary>新战术装备部署：Start 出现特效、范围圈、持续特效与部署音效（回复已有装备时不调用）。</summary>
    internal static void OnGearDeployed(Creature gear)
    {
        if (gear == null)
        {
            return;
        }
        NCombatRoom? room = NCombatRoom.Instance;
        if (room == null || !GodotObject.IsInstanceValid(room))
        {
            return;
        }
        NCreature? node = room.GetCreatureNode(gear);
        if (node == null || !GodotObject.IsInstanceValid(node))
        {
            return;
        }
        Vector2 pos = node.GlobalPosition;
        if (GodotObject.IsInstanceValid(room.CombatVfxContainer))
        {
            Control host = room.CombatVfxContainer;
            RosmontisCombatVfx.SpawnPooled(RosmontisCombatVfx.PoolGearStart, host, pos);
            RosmontisCombatVfx.PlaySfx(host, GearDeploySfx);
        }
        if (GodotObject.IsInstanceValid(room.BackCombatVfxContainer))
        {
            RosmontisCombatVfx.SpawnPooled(RosmontisCombatVfx.PoolGearRange, room.BackCombatVfxContainer, pos);
        }
        AttachGearBuff(gear, node);
    }

    private static void AttachGearBuff(Creature gear, NCreature node)
    {
        NCreatureVisuals? visuals = node.Visuals;
        if (visuals == null || !GodotObject.IsInstanceValid(visuals))
        {
            return;
        }
        Node2D? buff = RosmontisCombatVfx.BuildPooled(RosmontisCombatVfx.PoolGearBuff);
        if (buff == null)
        {
            return;
        }
        visuals.AddChild(buff);
        Node? body = visuals.GetNodeOrNull("Visuals");
        if (body != null)
        {
            visuals.MoveChild(buff, body.GetIndex() + 1);
        }
        buff.Position = Vector2.Zero;
        FadeInFromZero(buff);
        buff.AddChild(new RosmontisGearBuffWatcher { Gear = gear, Buff = buff });
    }

    private static void FadeInFromZero(Node2D node)
    {
        foreach (CanvasItem item in RosmontisCombatVfx.FadeTargets(node))
        {
            if (GodotObject.IsInstanceValid(item))
            {
                item.Modulate = new Color(1f, 1f, 1f, 0f);
            }
        }
        RosmontisCombatVfx.FadeGroup(node, 1f, FadeIn);
    }
}

/// <summary>战术装备死亡/退场后淡出装备持续特效。</summary>
internal sealed partial class RosmontisGearBuffWatcher : Node
{
    internal Creature Gear = null!;
    internal Node2D Buff = null!;

    private bool _fading;

    public override void _Process(double delta)
    {
        if (!GodotObject.IsInstanceValid(Buff))
        {
            QueueFree();
            return;
        }
        if (_fading)
        {
            return;
        }
        bool alive = Gear != null && Gear.IsAlive && Gear.CombatState != null;
        if (alive)
        {
            return;
        }
        _fading = true;
        Node2D captured = Buff;
        RosmontisCombatVfx.FadeGroup(captured, 0f, 0.25f, () =>
        {
            if (GodotObject.IsInstanceValid(captured))
            {
                Node? parent = GetParent();
                if (parent != null)
                {
                    parent.RemoveChild(this);
                }
                QueueFree();
                RosmontisCombatVfx.ReleaseEffect(captured);
            }
            else
            {
                QueueFree();
            }
        });
    }
}

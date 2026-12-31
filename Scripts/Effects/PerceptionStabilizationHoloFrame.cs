using BaseLib.Extensions;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using Rosmontisa.Scripts.Modifiers;

namespace Rosmontisa.Scripts.Effects;

public sealed partial class PerceptionStabilizationHoloFrame : ColorRect
{
    private const string ShaderPath = "res://Rosmontisa/shaders/perception_stabilization_frame.gdshader";
    private const string HighlightShaderPath = "res://Rosmontisa/shaders/perception_stabilization_highlight_dim.gdshader";
    private const float FrameWidth = 380f;
    private const float FrameHeight = 500f;

    private static readonly Dictionary<CardModel, PerceptionStabilizationHoloFrame> Frames = [];
    private static readonly HashSet<CardModel> Pending = [];
    private static Shader? _shader;
    private static Shader? _highlightShader;

    private CardModel? _card;
    private NCard? _host;
    private ShaderMaterial? _material;
    private float _introTime;
    private NCardHighlight? _highlight;
    private ShaderMaterial? _originalHighlightMaterial;
    private ShaderMaterial? _dimHighlightMaterial;

    public static void Attach(CardModel card)
    {
        if (TestMode.IsOn || card.Pile?.Type != PileType.Hand || card.GetModifier<PerceptionStabilizationModifier>() == null)
        {
            return;
        }
        if (TryAttachNow(card))
        {
            return;
        }
        if (!Pending.Add(card))
        {
            return;
        }
        TaskHelper.RunSafely(AttachWhenReady(card));
    }

    public static void Detach(CardModel card)
    {
        Pending.Remove(card);
        if (Frames.Remove(card, out PerceptionStabilizationHoloFrame? frame) && IsLive(frame))
        {
            frame.RestoreHighlight();
            frame.Visible = false;
            frame.QueueFree();
        }
    }

    internal static void NotifyRemoved(CardModel card, PerceptionStabilizationHoloFrame frame)
    {
        if (Frames.TryGetValue(card, out PerceptionStabilizationHoloFrame? current) && ReferenceEquals(current, frame))
        {
            Frames.Remove(card);
        }
    }

    private static async Task AttachWhenReady(CardModel card)
    {
        try
        {
            for (int i = 0; i < 30; i++)
            {
                if (card.Pile?.Type != PileType.Hand || card.GetModifier<PerceptionStabilizationModifier>() == null)
                {
                    return;
                }
                if (TryAttachNow(card))
                {
                    return;
                }
                NCombatRoom? room = NCombatRoom.Instance;
                if (room == null || !IsLive(room))
                {
                    return;
                }
                await room.AwaitProcessFrame();
            }
        }
        finally
        {
            Pending.Remove(card);
        }
    }

    private static bool TryAttachNow(CardModel card)
    {
        if (Frames.TryGetValue(card, out PerceptionStabilizationHoloFrame? existing))
        {
            if (IsLive(existing) && IsLive(existing._host) && existing._host!.Model == card)
            {
                return true;
            }
            if (IsLive(existing))
            {
                existing.RestoreHighlight();
                existing.Visible = false;
                existing.QueueFree();
            }
            Frames.Remove(card);
        }
        NCard? host = NCard.FindOnTable(card);
        if (!IsLive(host) || host!.Model != card)
        {
            return false;
        }
        PerceptionStabilizationHoloFrame frame = new();
        frame.Init(card, host);
        host.AddChild(frame);
        Frames[card] = frame;
        return true;
    }

    private static bool IsLive(Node? node)
    {
        return node != null && GodotObject.IsInstanceValid(node) && !node.IsQueuedForDeletion();
    }

    private void Init(CardModel card, NCard host)
    {
        _card = card;
        _host = host;
        Name = "PerceptionStabilizationHoloFrame";
        Position = new Vector2(-FrameWidth * 0.5f, -FrameHeight * 0.5f);
        Size = new Vector2(FrameWidth, FrameHeight);
        MouseFilter = MouseFilterEnum.Ignore;
        Color = Colors.White;
        ZIndex = 1;
        _shader ??= GD.Load<Shader>(ShaderPath);
        _material = new ShaderMaterial { Shader = _shader };
        _material.SetShaderParameter("intro_time", 0.0f);
        Material = _material;
        DimHighlight(host);
    }

    private void DimHighlight(NCard host)
    {
        NCardHighlight? highlight = host.CardHighlight;
        if (!IsLive(highlight) || highlight.Material is not ShaderMaterial original)
        {
            return;
        }
        _highlightShader ??= GD.Load<Shader>(HighlightShaderPath);
        _highlight = highlight;
        _originalHighlightMaterial = original;
        _dimHighlightMaterial = new ShaderMaterial { Shader = _highlightShader };
        CopyHighlightParams(original, _dimHighlightMaterial);
        highlight.Material = _dimHighlightMaterial;
    }

    private static void CopyHighlightParams(ShaderMaterial from, ShaderMaterial to)
    {
        foreach (string param in new[] { "ease", "modulo_width", "width", "ripple_speed" })
        {
            to.SetShaderParameter(param, from.GetShaderParameter(param));
        }
    }

    private void RestoreHighlight()
    {
        if (_highlight != null && IsLive(_highlight) && _originalHighlightMaterial != null && ReferenceEquals(_highlight.Material, _dimHighlightMaterial))
        {
            _highlight.Material = _originalHighlightMaterial;
        }
        _highlight = null;
        _originalHighlightMaterial = null;
        _dimHighlightMaterial = null;
    }

    public override void _Process(double delta)
    {
        if (_card == null || !IsLive(_host) || _host!.Model != _card || _card.Pile?.Type != PileType.Hand || _card.GetModifier<PerceptionStabilizationModifier>() == null)
        {
            if (_card != null)
            {
                NotifyRemoved(_card, this);
            }
            RestoreHighlight();
            Visible = false;
            QueueFree();
            return;
        }
        if (_highlight != null && IsLive(_highlight) && _originalHighlightMaterial != null && _dimHighlightMaterial != null)
        {
            _dimHighlightMaterial.SetShaderParameter("width", _originalHighlightMaterial.GetShaderParameter("width"));
        }
        if (_introTime < 0.5f)
        {
            _introTime += (float)delta;
            _material?.SetShaderParameter("intro_time", _introTime);
        }
    }

    public override void _ExitTree()
    {
        RestoreHighlight();
        if (_card != null)
        {
            NotifyRemoved(_card, this);
        }
    }
}

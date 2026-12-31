using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.TestSupport;
using Rosmontisa.Scripts.Cards.Skill;
using Rosmontisa.Scripts.Hand;

namespace Rosmontisa.Scripts.Effects;

public sealed partial class FadedMemoryLinkVfx : Node2D
{
    private const float FadeInTime = 0.22f;
    private const float FadeOutTime = 0.16f;

    private const float CardTopEdgeY = -211f;
    private const float AnchorLift = 15f;
    private const float SoloCornerLift = 9f;
    private const float SoloCornerX = 112f;
    private const float LineSpacing = 3.4f;
    private const float WaveReferenceLength = 1484f;
    private const int SamplesPerSegment = 18;

    private readonly struct Anchor
    {
        public readonly Vector2 Pos;
        public readonly Vector2 Top;

        public Anchor(Vector2 pos, Vector2 top)
        {
            Pos = pos;
            Top = top;
        }
    }

    private readonly List<Anchor> _anchors = [];
    private readonly List<Vector2> _path = [];
    private readonly List<float> _arc = [];
    private readonly Vector2[] _soloPoints = new Vector2[2];

    private Player? _player;
    private float _time;
    private float _fade;
    private bool _present;
    private int _sourceIndex = -1;

    public static void Ensure(Player? player)
    {
        if (TestMode.IsOn || player is null)
        {
            return;
        }
        NPlayerHand? hand = NPlayerHand.Instance;
        if (hand == null || !GodotObject.IsInstanceValid(hand))
        {
            return;
        }
        Control container = hand.CardHolderContainer;
        if (!GodotObject.IsInstanceValid(container))
        {
            return;
        }
        foreach (Node child in container.GetChildren())
        {
            if (child is FadedMemoryLinkVfx existing
                && !existing.IsQueuedForDeletion()
                && ReferenceEquals(existing._player, player))
            {
                return;
            }
        }
        FadedMemoryLinkVfx vfx = new()
        {
            Name = "FadedMemoryLinkVfx",
            _player = player,
            ZIndex = 5,
            ZAsRelative = true,
        };
        container.AddChild(vfx);
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        _present = FindSourceIndex();
        float step = (float)delta / (_present ? FadeInTime : FadeOutTime);
        _fade = _present ? Mathf.Min(1f, _fade + step) : Mathf.Max(0f, _fade - step);
        if (!_present && _fade <= 0f)
        {
            QueueFree();
            return;
        }
        if (_present && CollectAnchors())
        {
            BuildPath();
        }
        QueueRedraw();
    }

    private bool FindSourceIndex()
    {
        _sourceIndex = -1;
        if (_player is not { } player)
        {
            return false;
        }
        IReadOnlyList<CardModel>? handCards = HandGeometry.GetHand(player);
        if (handCards == null)
        {
            return false;
        }
        for (int i = 0; i < handCards.Count; i++)
        {
            if (handCards[i] is FadedMemory)
            {
                _sourceIndex = i;
            }
        }
        return _sourceIndex >= 0;
    }

    private static float Smooth01(float t)
    {
        t = Mathf.Clamp(t, 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    private bool CollectAnchors()
    {
        _anchors.Clear();
        if (_player is not { } player || _sourceIndex < 0)
        {
            return false;
        }
        IReadOnlyList<CardModel>? handCards = HandGeometry.GetHand(player);
        if (handCards == null || _sourceIndex >= handCards.Count)
        {
            return false;
        }
        NPlayerHand? hand = NPlayerHand.Instance;
        if (hand == null || !GodotObject.IsInstanceValid(hand))
        {
            return false;
        }
        Transform2D inverse = GetGlobalTransformWithCanvas().AffineInverse();
        for (int i = 0; i <= _sourceIndex; i++)
        {
            CardModel card = handCards[i];
            if (hand.GetCardHolder(card) is not NCardHolder holder || !GodotObject.IsInstanceValid(holder))
            {
                continue;
            }
            Transform2D xf = holder.GetGlobalTransformWithCanvas();
            Vector2 anchor = inverse * (xf * new Vector2(0f, CardTopEdgeY - AnchorLift));
            Vector2 top = inverse * (xf * new Vector2(0f, CardTopEdgeY));
            _anchors.Add(new Anchor(anchor, top));
            if (_anchors.Count == 1)
            {
                _soloPoints[0] = inverse * (xf * new Vector2(-SoloCornerX, CardTopEdgeY - SoloCornerLift));
                _soloPoints[1] = inverse * (xf * new Vector2(SoloCornerX, CardTopEdgeY - SoloCornerLift));
            }
        }
        return _anchors.Count > 0;
    }

    private void BuildPath()
    {
        _path.Clear();
        _arc.Clear();
        int count = _anchors.Count;
        if (count == 1)
        {
            Vector2[] control = [_soloPoints[0], _anchors[0].Pos, _soloPoints[1]];
            AppendCatmullRomPath(control);
        }
        else
        {
            Vector2[] control = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                control[i] = _anchors[i].Pos;
            }
            AppendCatmullRomPath(control);
        }
        if (_path.Count < 2)
        {
            return;
        }
        float total = 0f;
        _arc.Add(0f);
        for (int i = 1; i < _path.Count; i++)
        {
            total += _path[i].DistanceTo(_path[i - 1]);
            _arc.Add(total);
        }
    }

    private void AppendCatmullRomPath(Vector2[] control)
    {
        if (control.Length == 0)
        {
            return;
        }
        if (control.Length == 1)
        {
            _path.Add(control[0]);
            return;
        }
        for (int seg = 0; seg < control.Length - 1; seg++)
        {
            Vector2 p0 = control[Math.Max(seg - 1, 0)];
            Vector2 p1 = control[seg];
            Vector2 p2 = control[seg + 1];
            Vector2 p3 = control[Math.Min(seg + 2, control.Length - 1)];
            for (int j = 0; j < SamplesPerSegment; j++)
            {
                float t = (float)j / SamplesPerSegment;
                _path.Add(CatmullRom(p0, p1, p2, p3, t));
            }
        }
        _path.Add(control[^1]);
    }

    private static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;
        return 0.5f * (
            2f * p1
            + (-p0 + p2) * t
            + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2
            + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }

    public override void _Draw()
    {
        float alpha = Smooth01(_fade);
        if (_path.Count < 2 || alpha <= 0.001f)
        {
            return;
        }
        Color inner = new(0.76f, 1.0f, 0.58f);
        Color mid = new(0.94f, 1.0f, 0.66f);
        Color outer = new(1.0f, 0.92f, 0.58f);
        DrawStrand(0, inner, 0.74f, 0.22f, alpha);
        DrawStrand(1, mid, 0.68f, 0.18f, alpha);
        DrawStrand(2, outer, 0.60f, 0.15f, alpha);
        DrawAnchors(mid, outer, alpha);
    }

    private void DrawStrand(int strand, Color color, float coreAlpha, float glowAlpha, float alpha)
    {
        int count = _path.Count;
        float totalArc = _arc.Count > 0 ? _arc[^1] : 0f;
        float taperLength = Mathf.Min(48f, Mathf.Max(10f, totalArc * 0.25f));
        Vector2[] points = new Vector2[count];
        Color[] colorsWide = new Color[count];
        Color[] colorsMid = new Color[count];
        Color[] colorsCore = new Color[count];
        float pulse = 0.94f + 0.06f * Mathf.Sin(_time * 4.6f + strand * 1.7f);
        for (int i = 0; i < count; i++)
        {
            Vector2 tangent;
            if (i == 0)
            {
                tangent = _path[1] - _path[0];
            }
            else if (i == count - 1)
            {
                tangent = _path[count - 1] - _path[count - 2];
            }
            else
            {
                tangent = _path[i + 1] - _path[i - 1];
            }
            tangent = tangent.LengthSquared() > 0.0001f ? tangent.Normalized() : Vector2.Right;
            Vector2 up = new(tangent.Y, -tangent.X);
            float u = _arc[i] * (Mathf.Tau / WaveReferenceLength);
            float wave = WaveAt(strand, u, _time);
            float offset = strand * LineSpacing + wave;
            points[i] = _path[i] + up * offset;
            float taper = Smooth01(_arc[i] / taperLength) * Smooth01((totalArc - _arc[i]) / taperLength);
            float a = alpha * taper;
            colorsWide[i] = new Color(color, glowAlpha * a);
            colorsMid[i] = new Color(color, glowAlpha * 1.5f * a);
            colorsCore[i] = new Color(color, coreAlpha * pulse * a);
        }
        DrawPolylineColors(points, colorsWide, 6.8f, true);
        DrawPolylineColors(points, colorsMid, 3.3f, true);
        DrawPolylineColors(points, colorsCore, 1.0f, true);
    }

    private static float WaveAt(int strand, float u, float t)
    {
        float amp = strand switch
        {
            0 => 0.55f + 0.45f * Mathf.Sin(u * 2f - t * 0.55f + 0.4f),
            1 => 0.55f + 0.45f * Mathf.Sin(u * 3f + t * 0.45f + 2.1f),
            _ => 0.55f + 0.45f * Mathf.Sin(u * 2f + t * 0.50f + 4.0f),
        };
        float result = strand switch
        {
            0 => amp * (1.5f * Mathf.Sin(u * 8f - t * 1.25f) + 0.6f * Mathf.Cos(u * 5f + t * 0.70f)),
            1 => amp * (1.3f * Mathf.Sin(u * 11f + t * 1.05f + 1.4f) + 0.7f * Mathf.Cos(u * 4f - t * 0.85f + 0.5f)),
            _ => amp * (1.6f * Mathf.Sin(u * 7f - t * 0.90f + 2.6f) + 0.5f * Mathf.Sin(u * 13f + t * 1.20f + 0.8f)),
        };
        return 1.45f * result;
    }

    private void DrawAnchors(Color mid, Color outer, float alpha)
    {
        foreach (Anchor anchor in _anchors)
        {
            DrawLine(anchor.Top, anchor.Pos, new Color(mid, 0.42f * alpha), 1.4f, true);
            DrawCircle(anchor.Pos, 7.5f, new Color(mid, 0.12f * alpha));
            DrawCircle(anchor.Pos, 4.4f, new Color(mid, 0.28f * alpha));
            DrawCircle(anchor.Pos, 2.1f, new Color(outer, 0.95f * alpha));
            DrawArc(anchor.Pos, 4.8f, 0f, Mathf.Tau, 20, new Color(mid, 0.78f * alpha), 1.2f, true);
        }
    }
}

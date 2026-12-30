using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Helpers;

namespace Rosmontisa.Scripts.Order;

/// <summary>
/// 手牌前置/后置选择时预留在手牌一侧的空位框（虚线圆角卡框 + 槽位序号）。
/// 坐标与 <see cref="MegaCrit.Sts2.Core.Nodes.Cards.Holders.NHandCardHolder"/> 一致：原点在卡牌中心。
/// </summary>
internal sealed partial class HandOrderSlot : Node2D
{
    private const string KreonBoldPath = "res://themes/kreon_bold_shared.tres";

    /// <summary>手牌卡面半尺寸（hand_card_holder.tscn 的 Hitbox = 300×422）。</summary>
    private static readonly Vector2 HalfSize = new(150f, 211f);

    private const float InsetX = 14f;
    private const float InsetY = 16f;
    private const float CornerRadius = 24f;
    private const int CornerSteps = 7;

    public int SlotNumber { get; set; }

    public bool IsActive { get; private set; }

    private float _pulseTime;

    public HandOrderSlot()
    {
        ZIndex = 0;
        ZAsRelative = true;
        SetProcess(false);
    }

    public void SetActive(bool active)
    {
        if (IsActive == active)
        {
            return;
        }
        IsActive = active;
        if (!active)
        {
            _pulseTime = 0f;
        }
        SetProcess(active);
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        _pulseTime += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        float pulse = 0.82f + 0.18f * Mathf.Sin(_pulseTime * 5.5f);
        Color outline = IsActive
            ? new Color(StsColors.gold, 0.75f + 0.25f * pulse)
            : new Color(StsColors.cream, 0.5f);
        Color fill = IsActive
            ? new Color(StsColors.gold, 0.08f + 0.05f * pulse)
            : new Color(0f, 0f, 0f, 0.28f);
        float outlineWidth = IsActive ? 4.5f : 3f;

        Rect2 rect = new(-HalfSize.X + InsetX, -HalfSize.Y + InsetY,
            (HalfSize.X - InsetX) * 2f, (HalfSize.Y - InsetY) * 2f);
        Vector2[] rounded = BuildRoundedRect(rect, CornerRadius, CornerSteps);
        DrawColoredPolygon(rounded, fill);
        DrawDashedRoundedRect(rounded, outline, outlineWidth, IsActive ? 16f : 14f, IsActive ? 10f : 9f);

        Font? font = PreloadManager.Cache.GetAsset<Font>(KreonBoldPath);
        if (font == null || !GodotObject.IsInstanceValid(font))
        {
            return;
        }
        string text = SlotNumber.ToString();
        const int fontSize = 64;
        Vector2 size = font.GetStringSize(text, HorizontalAlignment.Left, -1, fontSize);
        Vector2 baseline = new(-size.X * 0.5f, size.Y * 0.5f - 12f);
        Color textColor = IsActive ? new Color(StsColors.gold, 0.95f) : new Color(StsColors.cream, 0.45f);
        DrawStringOutline(font, baseline, text, HorizontalAlignment.Left, -1, fontSize, 10, new Color(0f, 0f, 0f, 0.45f));
        DrawString(font, baseline, text, HorizontalAlignment.Left, -1, fontSize, textColor);
    }

    private static Vector2[] BuildRoundedRect(Rect2 rect, float radius, int steps)
    {
        List<Vector2> points = [];
        float x0 = rect.Position.X;
        float y0 = rect.Position.Y;
        float x1 = rect.End.X;
        float y1 = rect.End.Y;

        void Arc(Vector2 center, float startDeg, float endDeg)
        {
            for (int i = 0; i <= steps; i++)
            {
                float angle = Mathf.DegToRad(Mathf.Lerp(startDeg, endDeg, (float)i / steps));
                points.Add(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
            }
        }

        Arc(new Vector2(x0 + radius, y0 + radius), 180f, 270f);
        Arc(new Vector2(x1 - radius, y0 + radius), 270f, 360f);
        Arc(new Vector2(x1 - radius, y1 - radius), 0f, 90f);
        Arc(new Vector2(x0 + radius, y1 - radius), 90f, 180f);
        List<Vector2> unique = [];
        foreach (Vector2 point in points)
        {
            if (unique.Count == 0 || unique[^1].DistanceSquaredTo(point) > 0.0001f)
            {
                unique.Add(point);
            }
        }
        if (unique.Count > 1 && unique[0].DistanceSquaredTo(unique[^1]) <= 0.0001f)
        {
            unique.RemoveAt(unique.Count - 1);
        }
        return unique.ToArray();
    }

    private void DrawDashedRoundedRect(Vector2[] path, Color color, float width, float dash, float gap)
    {
        bool drawing = true;
        float remain = dash;
        for (int i = 0; i < path.Length; i++)
        {
            Vector2 a = path[i];
            Vector2 b = path[(i + 1) % path.Length];
            float segLen = a.DistanceTo(b);
            if (segLen <= 0.001f)
            {
                continue;
            }
            Vector2 dir = (b - a) / segLen;
            float traveled = 0f;
            while (traveled < segLen)
            {
                float step = Mathf.Min(remain, segLen - traveled);
                if (drawing)
                {
                    DrawLine(a + dir * traveled, a + dir * (traveled + step), color, width, true);
                }
                traveled += step;
                remain -= step;
                if (remain <= 0.001f)
                {
                    drawing = !drawing;
                    remain = drawing ? dash : gap;
                }
            }
        }
    }
}

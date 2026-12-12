using UnityEngine;

internal sealed class GroundCrosshair
{
    const float KickDuration = .19f;
    static readonly Color Cyan = new(.30f, .95f, 1f);
    static readonly Color Red = new(1f, .28f, .33f);
    static readonly Color Amber = new(1f, .72f, .24f);
    static readonly Color Blocked = new(.75f, .86f, .93f);
    static readonly Color Outline = new(.025f, .045f, .07f, .96f);
    static readonly RectInt[] Corner =
    {
        new(8, 12, 6, 2), new(12, 8, 2, 4), new(4, 12, 2, 1), new(12, 4, 1, 2)
    };
    static readonly RectInt[] Hit = { new(3, 3, 2, 2), new(5, 5, 2, 2), new(7, 7, 2, 2) };
    static readonly RectInt[] Stun =
    {
        new(0, 9, 3, 2), new(3, 7, 2, 2), new(5, 5, 2, 2), new(7, 3, 2, 2), new(9, 0, 2, 3)
    };
    static readonly RectInt[] Lock = { new(-4, -2, 2, 5), new(-2, 0, 5, 1), new(3, -2, 2, 5) };

    float kickUntil, markerUntil;
    bool stunMarker;

    internal void Fire() => kickUntil = Time.unscaledTime + KickDuration;

    internal void ConfirmImpact(bool stunned)
    {
        float now = Time.unscaledTime;
        if (!stunned && stunMarker && now < markerUntil) return;
        stunMarker = stunned;
        markerUntil = now + (stunned ? .26f : .15f);
    }

    internal void Reset() => kickUntil = markerUntil = 0;

    internal void Draw(Vector2 cursor, GroundWeapon.AimFeedback feedback)
    {
        var previous = GUI.color;
        int x = Mathf.RoundToInt(cursor.x), y = Mathf.RoundToInt(Screen.height - cursor.y);
        float now = Time.unscaledTime;
        float kick = Mathf.Clamp01((kickUntil - now) / KickDuration);
        int spread = Mathf.RoundToInt(4 * kick * kick);
        Color color = feedback switch
        {
            GroundWeapon.AimFeedback.Enemy => Red,
            GroundWeapon.AimFeedback.Blocked => Blocked,
            _ => Cyan
        };

        var glow = color;
        glow.a = .17f;
        DrawQuadrants(Corner, spread, glow, 2);
        DrawQuadrants(Corner, spread, Outline, 1);
        DrawQuadrants(Corner, spread, color, 0);
        if (feedback == GroundWeapon.AimFeedback.Blocked)
        {
            foreach (var segment in Lock) DrawPixel(segment, Outline, 1);
            foreach (var segment in Lock) DrawPixel(segment, color, 0);
        }
        else
        {
            var dot = new RectInt(-1, -1, 3, 3);
            DrawPixel(dot, Outline, 1);
            DrawPixel(dot, color, 0);
        }

        if (now < markerUntil)
        {
            var pattern = stunMarker ? Stun : Hit;
            var marker = stunMarker ? Amber : Color.white;
            marker.a = Mathf.Clamp01((markerUntil - now) / .07f);
            var shadow = Outline;
            shadow.a *= marker.a;
            DrawQuadrants(pattern, 0, shadow, 1);
            DrawQuadrants(pattern, 0, marker, 0);
        }
        GUI.color = previous;

        void DrawQuadrants(RectInt[] pattern, int offset, Color tint, int border)
        {
            foreach (var segment in pattern)
            {
                for (int sideX = -1; sideX <= 1; sideX += 2)
                for (int sideY = -1; sideY <= 1; sideY += 2)
                {
                    int left = sideX > 0 ? segment.xMin + offset : 1 - segment.xMax - offset;
                    int top = sideY > 0 ? segment.yMin + offset : 1 - segment.yMax - offset;
                    DrawPixel(new RectInt(left, top, segment.width, segment.height), tint, border);
                }
            }
        }

        void DrawPixel(RectInt rect, Color tint, int border)
        {
            GUI.color = tint;
            GUI.DrawTexture(new Rect(x + rect.x - border, y + rect.y - border,
                rect.width + border * 2, rect.height + border * 2), Texture2D.whiteTexture);
        }
    }
}

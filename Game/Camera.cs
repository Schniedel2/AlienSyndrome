using Microsoft.Xna.Framework;

namespace VoidRelay;

internal sealed class Camera
{
    public const int Width = 1440;
    public const int Height = 810;
    public const float MinZoom = .75f;
    public const float MaxZoom = 1.28f;
    public const int HudBottom = 118;
    public const int FooterTop = 769;
    public static readonly Vector2 ScreenCenter = new(Width / 2f, Height / 2f);
    public static readonly Vector2 Margin = new(226, 135);
    private static readonly Vector2 CoopFocus = new(Width / 2f, (HudBottom + FooterTop) / 2f);
    // Keep the reserve inside the visible playfield, clear of the HUD and footer.
    private static readonly Vector2 PlayHalf = new Vector2(Width / 2f, (FooterTop - HudBottom) / 2f) - Margin;
    private static readonly Vector2 MaxSpan = PlayHalf * (2 / MinZoom);

    public Vector2 Center { get; private set; }
    public float Zoom { get; private set; } = MaxZoom;
    public bool AtLimit { get; set; }
    private float requestedZoom = MaxZoom;
    private Vector2 focusOnScreen;

    public Matrix Transform => Matrix.CreateTranslation(-Center.X, -Center.Y, 0) *
        Matrix.CreateScale(Zoom, Zoom, 1) * Matrix.CreateTranslation(focusOnScreen.X, focusOnScreen.Y, 0);

    public Vector2 ToWorld(Vector2 screen) => (screen - focusOnScreen) / Zoom + Center;
    public Vector2 ToScreen(Vector2 world) => (world - Center) * Zoom + focusOnScreen;

    public void Reset(IReadOnlyList<Fighter> players, bool arena)
    {
        var (min, max) = Bounds(players);
        focusOnScreen = arena ? ScreenCenter : CoopFocus;
        Center = arena ? ScreenCenter : (min + max) / 2;
        Zoom = arena ? 1 : MaxZoom;
        requestedZoom = MaxZoom;
        AtLimit = false;
    }

    public void Follow(IReadOnlyList<Fighter> players, float manual, float dt)
    {
        var active = players.Where(player => player.Alive).ToArray();
        if (active.Length == 0)
            return;

        requestedZoom = Math.Clamp(requestedZoom - manual * dt * .68f, MinZoom, MaxZoom);
        var (min, max) = Bounds(active);
        Vector2 span = max - min;
        float fit = Math.Min(2 * PlayHalf.X / Math.Max(1, span.X), 2 * PlayHalf.Y / Math.Max(1, span.Y));
        float target = Math.Min(requestedZoom, fit);
        Zoom = Math.Clamp(Math.Min(fit, MathHelper.Lerp(Zoom, target, 1 - MathF.Exp(-6 * dt))), MinZoom, MaxZoom);

        var focus = (min + max) / 2;
        var comfortableHalf = PlayHalf / Zoom;
        var eased = Vector2.Lerp(Center, focus, 1 - MathF.Exp(-6.5f * dt));
        Center = Vector2.Clamp(eased, Vector2.Min(max - comfortableHalf, focus),
            Vector2.Max(min + comfortableHalf, focus));
    }

    public Vector2 Constrain(Fighter fighter, Vector2 candidate, IReadOnlyList<Fighter> players)
    {
        var others = players.Where(other => other != fighter && other.Alive).ToArray();
        if (others.Length == 0)
            return candidate;

        Vector2 min = new(float.MaxValue);
        Vector2 max = new(float.MinValue);
        foreach (var other in others)
        {
            min = Vector2.Min(min, other.Position);
            max = Vector2.Max(max, other.Position);
        }

        var confined = Vector2.Clamp(candidate, max - MaxSpan, min + MaxSpan);
        AtLimit |= Vector2.DistanceSquared(candidate, confined) > .01f;
        return confined;
    }

    private static (Vector2 Min, Vector2 Max) Bounds(IReadOnlyList<Fighter> players)
    {
        Vector2 min = new(float.MaxValue);
        Vector2 max = new(float.MinValue);
        foreach (var player in players)
        {
            min = Vector2.Min(min, player.Position);
            max = Vector2.Max(max, player.Position);
        }
        return (min, max);
    }
}

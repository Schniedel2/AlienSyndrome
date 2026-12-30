using Microsoft.Xna.Framework;

namespace VoidRelay;

internal sealed class Camera
{
    public const int Width = 1440;
    public const int Height = 810;
    public const float MinZoom = .42f;
    public const float MaxZoom = 1.28f;
    public const int HudBottom = 118;
    public const int FooterTop = 769;
    private const float ViewDistance = 2400;
    private static float GroundDepthScale => 1 / MathF.Cos(WeaponRig.CameraTilt);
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
    private bool cacheValid;
    private Matrix cachedView, cachedProjection, cachedInverseViewProjection, cachedTransform;
    private Rectangle cachedWorldBounds;

    private Vector2 ViewTarget => Center + (ScreenCenter - focusOnScreen) / Zoom;
    private Vector3 Target3D => new(ViewTarget.X, 0, ViewTarget.Y * GroundDepthScale);
    public Matrix View { get { RefreshCache(); return cachedView; } }
    public Matrix Projection { get { RefreshCache(); return cachedProjection; } }
    public Matrix Transform { get { RefreshCache(); return cachedTransform; } }

    public Vector2 ToWorld(Vector2 screen)
    {
        RefreshCache();
        float x = 2 * screen.X / Width - 1;
        float y = 1 - 2 * screen.Y / Height;
        Vector3 near = Unproject(new Vector4(x, y, 0, 1), cachedInverseViewProjection);
        Vector3 far = Unproject(new Vector4(x, y, 1, 1), cachedInverseViewProjection);
        float distance = -near.Y / (far.Y - near.Y);
        Vector3 ground = Vector3.Lerp(near, far, distance);
        return new Vector2(ground.X, ground.Z * MathF.Cos(WeaponRig.CameraTilt));
    }

    public Vector2 ToScreen(Vector2 world)
    {
        RefreshCache();
        return ToScreen3D(new Vector3(world.X, 0, world.Y * GroundDepthScale));
    }

    public Vector2 ToScreen3D(Vector3 world)
    {
        RefreshCache();
        Vector4 clip = Vector4.Transform(new Vector4(world, 1), cachedView * cachedProjection);
        float inverseW = 1 / clip.W;
        return new Vector2((clip.X * inverseW + 1) * Width * .5f,
            (1 - clip.Y * inverseW) * Height * .5f);
    }

    public Vector2 ProjectToGround(Vector2 position, float height = 0) =>
        ToWorld(ToScreen3D(new Vector3(position.X, height, position.Y * GroundDepthScale)));
    public Vector2 ProjectToGround(Vector3 world) => ToWorld(ToScreen3D(world));

    public Rectangle WorldBounds(float padding = 0)
    {
        RefreshCache();
        int extra = (int)MathF.Ceiling(padding);
        return new Rectangle(cachedWorldBounds.X - extra, cachedWorldBounds.Y - extra,
            cachedWorldBounds.Width + extra * 2, cachedWorldBounds.Height + extra * 2);
    }

    // SpriteBatch appends its pixel-to-clip orthographic matrix. Cancel it so 2D world art
    // is projected through the same perspective view as the Blockbench models.
    private void RefreshCache()
    {
        GroundDepthScaleCheck();
        if (cacheValid)
            return;
        Vector3 target = Target3D;
        Vector3 eye = target + new Vector3(0, ViewDistance * MathF.Cos(WeaponRig.CameraTilt),
            ViewDistance * MathF.Sin(WeaponRig.CameraTilt));
        Vector3 up = new(0, MathF.Sin(WeaponRig.CameraTilt), -MathF.Cos(WeaponRig.CameraTilt));
        cachedView = Matrix.CreateLookAt(eye, target, up);
        cachedProjection = Matrix.CreatePerspectiveFieldOfView(
            2 * MathF.Atan(Height / (2 * ViewDistance * Zoom)), Width / (float)Height, 1, ViewDistance * 2);
        Matrix viewProjection = cachedView * cachedProjection;
        cachedInverseViewProjection = Matrix.Invert(viewProjection);
        Matrix plane = Matrix.CreateRotationX(MathHelper.PiOver2) * Matrix.CreateScale(1, 1, GroundDepthScale);
        // SpriteEffect uses a negative far plane for its pixel projection. Match that
        // depth convention here so the inverse cancels SpriteBatch's projection fully.
        Matrix screenProjection = Matrix.CreateOrthographicOffCenter(0, Width, Height, 0, 0, -1);
        cachedTransform = plane * viewProjection * Matrix.Invert(screenProjection);
        Vector2 topLeft = UnprojectScreen(0, 0);
        Vector2 topRight = UnprojectScreen(Width, 0);
        Vector2 bottomLeft = UnprojectScreen(0, Height);
        Vector2 bottomRight = UnprojectScreen(Width, Height);
        Vector2 min = Vector2.Min(Vector2.Min(topLeft, topRight), Vector2.Min(bottomLeft, bottomRight));
        Vector2 max = Vector2.Max(Vector2.Max(topLeft, topRight), Vector2.Max(bottomLeft, bottomRight));
        cachedWorldBounds = new Rectangle((int)MathF.Floor(min.X), (int)MathF.Floor(min.Y),
            Math.Max(1, (int)MathF.Ceiling(max.X - min.X)), Math.Max(1, (int)MathF.Ceiling(max.Y - min.Y)));
        cacheValid = true;
    }

    private void GroundDepthScaleCheck()
    {
        if (cachedCameraTilt == WeaponRig.CameraTilt)
            return;
        cachedCameraTilt = WeaponRig.CameraTilt;
        cacheValid = false;
    }

    private float cachedCameraTilt = float.NaN;

    private Vector2 UnprojectScreen(float screenX, float screenY)
    {
        float x = 2 * screenX / Width - 1;
        float y = 1 - 2 * screenY / Height;
        Vector3 near = Unproject(new Vector4(x, y, 0, 1), cachedInverseViewProjection);
        Vector3 far = Unproject(new Vector4(x, y, 1, 1), cachedInverseViewProjection);
        float distance = -near.Y / (far.Y - near.Y);
        Vector3 ground = Vector3.Lerp(near, far, distance);
        return new Vector2(ground.X, ground.Z * MathF.Cos(WeaponRig.CameraTilt));
    }

    private static Vector3 Unproject(Vector4 clip, Matrix inverse)
    {
        Vector4 world = Vector4.Transform(clip, inverse);
        return new Vector3(world.X, world.Y, world.Z) / world.W;
    }

    public void Reset(IReadOnlyList<Fighter> players, bool arena, Rectangle? arenaBounds = null)
    {
        var (min, max) = Bounds(players);
        focusOnScreen = arena ? new Vector2(Width / 2f, (HudBottom + FooterTop) / 2f) : CoopFocus;
        Center = arena && arenaBounds is Rectangle bounds ? bounds.Center.ToVector2() :
            arena ? ScreenCenter : (min + max) / 2;
        Zoom = arena && arenaBounds is Rectangle arenaRect
            ? Math.Clamp(Math.Min((Width - 80f) / arenaRect.Width,
                (FooterTop - HudBottom - 36f) / arenaRect.Height) * .94f, MinZoom, MaxZoom)
            : arena ? 1 : MaxZoom;
        cacheValid = false;
        if (arena && arenaBounds is Rectangle floor)
            FitArenaToPlayfield(floor);
        requestedZoom = arena ? Zoom : MaxZoom;
        AtLimit = false;
    }

    private void FitArenaToPlayfield(Rectangle floor)
    {
        Vector2[] corners =
        [
            new(floor.Left, floor.Top), new(floor.Right, floor.Top),
            new(floor.Left, floor.Bottom), new(floor.Right, floor.Bottom)
        ];
        bool Fits() => corners.All(corner =>
        {
            Vector2 at = ToScreen(corner);
            return at.X >= 28 && at.X <= Width - 28 && at.Y >= HudBottom + 10 && at.Y <= FooterTop - 10;
        });

        if (Fits()) return;

        // The near edge of a perspective floor projects larger than the far edge.
        // Use the projected corners to keep even the near edge above the HUD footer.
        float low = MinZoom, high = Zoom;
        for (int step = 0; step < 10; step++)
        {
            Zoom = (low + high) / 2;
            cacheValid = false;
            if (Fits())
                low = Zoom;
            else
                high = Zoom;
        }
        Zoom = low;
        cacheValid = false;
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
        cacheValid = false;
    }

    public void LimitRequestedZoom(float zoom) => requestedZoom = Math.Min(requestedZoom, zoom);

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

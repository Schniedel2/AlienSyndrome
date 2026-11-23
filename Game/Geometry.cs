using Microsoft.Xna.Framework;

namespace VoidRelay;

internal static class Geometry
{
    public static Vector2 Unit(Vector2 vector) =>
        vector.LengthSquared() > .00001f ? Vector2.Normalize(vector) : Vector2.Zero;

    public static Vector2 Limit(Vector2 vector) =>
        vector.LengthSquared() > 1 ? Vector2.Normalize(vector) : vector;

    public static Vector2 Direction(float angle) => new(MathF.Cos(angle), MathF.Sin(angle));
    public static float Angle(Vector2 vector) => MathF.Atan2(vector.Y, vector.X);

    public static bool CircleIntersects(Vector2 center, float radius, Rectangle box)
    {
        var nearest = Vector2.Clamp(center, new Vector2(box.Left, box.Top), new Vector2(box.Right, box.Bottom));
        return Vector2.DistanceSquared(center, nearest) < radius * radius;
    }
}

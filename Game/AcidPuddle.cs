using Microsoft.Xna.Framework;

namespace VoidRelay;

internal sealed class AcidPuddle(int variant, float rotation, float radius)
{
    public const int VariantCount = 4;
    public const float Duration = 6;
    public const float TextureExtent = 1.08f;
    private const float SpreadTime = .36f;
    public int Variant { get; } = variant;
    public float Rotation { get; } = rotation;
    public float Radius { get; } = radius;
    public float EmissionTimer;

    public float SurfaceRadius(float remainingLife)
    {
        float progress = Math.Clamp((Duration - remainingLife) / SpreadTime, 0, 1);
        float remaining = 1 - progress;
        return Radius * (1 - .5f * remaining * remaining);
    }

    // Both the floor texture and contact damage use this contour in local coordinates.
    public static float Edge(int variant, float angle)
    {
        float phase = variant * 1.13f;
        return .62f + .17f * MathF.Cos(2 * angle + phase) +
            .115f * MathF.Sin(3 * angle - phase) + .073f * MathF.Cos(5 * angle + 1.7f * phase) +
            .044f * MathF.Sin(8 * angle - .6f * phase) + .022f * MathF.Cos(13 * angle + phase);
    }

    public bool Contains(Vector2 offset, float surfaceRadius)
    {
        float distanceSquared = offset.LengthSquared();
        float maxReach = surfaceRadius * TextureExtent;
        if (distanceSquared > maxReach * maxReach)
            return false;
        float reach = surfaceRadius * Edge(Variant, Geometry.Angle(offset) - Rotation);
        return distanceSquared <= reach * reach;
    }

    public Vector2 SampleOffset(Random random, float surfaceRadius)
    {
        float angle = random.NextSingle() * MathHelper.TwoPi;
        float distance = surfaceRadius * Edge(Variant, angle) * MathF.Sqrt(random.NextSingle()) * .95f;
        return Geometry.Direction(angle + Rotation) * distance;
    }
}

internal sealed class AcidSplash(Vector2 origin, Vector2 landing, float flightTime, float arcHeight,
    float size, AcidPuddle puddle)
{
    public Vector2 Landing { get; } = landing;
    public float FlightTime { get; } = flightTime;
    public float Size { get; } = size;
    public AcidPuddle Puddle { get; } = puddle;
    public float Elapsed;
    public float Progress => Math.Clamp(Elapsed / FlightTime, 0, 1);

    public Vector2 PositionAt(float progress) => Vector2.Lerp(origin, Landing, progress);

    public float HeightAt(float progress) => HazardBarrel.Height * .72f * (1 - progress) +
        arcHeight * 4 * progress * (1 - progress);
}

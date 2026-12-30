using Microsoft.Xna.Framework;

namespace VoidRelay;

internal sealed class VentParticle
{
    private readonly float duration;
    private readonly float startSize;
    private readonly float endSize;
    private readonly float outletHeight;
    private readonly float driftSpeed;
    private readonly float spin;
    private readonly Vector2 outletDirection;
    private Vector2 velocity;
    private float age;

    public VentKind Kind { get; }
    public Vector2 Position { get; private set; }
    public float Rotation { get; private set; }
    public int Variant { get; }
    public float Aspect { get; }
    private float Progress => Math.Clamp(age / duration, 0, 1);
    public float Size => MathHelper.Lerp(startSize, endSize, Progress);
    public float Opacity => MathHelper.SmoothStep(0, 1, Math.Clamp(age / .18f, 0, 1)) *
        (1 - MathHelper.SmoothStep(0, 1, Math.Clamp((Progress - .40f) / .60f, 0, 1)));
    public float Height => Kind == VentKind.Toxic
        ? MathHelper.SmoothStep(outletHeight, 35, Progress)
        : outletHeight + Progress * 22;
    public bool Expired => age >= duration;

    public VentParticle(EnvironmentVent vent, Random random)
    {
        Kind = vent.Kind;
        outletDirection = Geometry.Direction(Geometry.Angle(vent.Direction));
        Vector2 direction = Geometry.Direction(Geometry.Angle(outletDirection) + (random.NextSingle() - .5f) * .55f);
        Position = vent.Position + Geometry.Direction(random.NextSingle() * MathHelper.TwoPi) * (random.NextSingle() * 8);
        driftSpeed = vent.Length * (.25f + random.NextSingle() * .05f);
        velocity = direction * (driftSpeed + 36 + random.NextSingle() * 27);
        duration = 2.8f + random.NextSingle() * 1.05f;
        outletHeight = vent.Height;
        startSize = vent.Width * (.30f + random.NextSingle() * .18f);
        endSize = vent.Width * (1.45f + random.NextSingle() * .55f);
        Aspect = .73f + random.NextSingle() * .24f;
        Rotation = random.NextSingle() * MathHelper.TwoPi;
        spin = (.32f + random.NextSingle() * .54f) * (random.Next(2) == 0 ? -1 : 1);
        Variant = random.Next(8);
    }

    public void Update(Vector2 windDirection, float dt)
    {
        age += dt;
        Vector2 flow = Kind == VentKind.Toxic ? windDirection : Vector2.Lerp(outletDirection, windDirection, .25f);
        Vector2 crosswind = new(-flow.Y, flow.X);
        float eddy = MathF.Sin(age * 2.8f + Variant * 1.7f) * 16;
        Vector2 target = flow * driftSpeed + crosswind * eddy;
        velocity = Vector2.Lerp(velocity, target, 1 - MathF.Exp(-1.9f * dt));
        Position += velocity * dt;
        Rotation += spin * dt;
    }

    public bool Exposes(Vector2 position)
    {
        if (Kind != VentKind.Toxic || Opacity < .30f)
            return false;
        Vector2 offset = position - Position;
        float c = MathF.Cos(Rotation);
        float s = MathF.Sin(Rotation);
        Vector2 local = new(offset.X * c + offset.Y * s, (-offset.X * s + offset.Y * c) / Aspect);
        float radius = Size * .33f;
        return local.LengthSquared() <= radius * radius;
    }
}

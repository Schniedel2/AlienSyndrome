using Microsoft.Xna.Framework;

namespace VoidRelay;

internal enum Cue { Pulse, Scatter, Rail, Flame, Flamethrower, Impact, Blast, Pickup, Gate, Alarm }
internal enum ParticleKind { Spark, Ember, Flame, Smoke, Glitter }

internal sealed class Particle(Vector2 position, Vector2 velocity, Color color, float life, float size,
    ParticleKind kind, int variant)
{
    public Vector2 Position = position;
    public Vector2 Velocity = velocity;
    public readonly Color Color = color;
    public readonly float Duration = life;
    public readonly float Size = size;
    public readonly ParticleKind Kind = kind;
    public readonly int Variant = variant;
    public float Opacity = 1;
    public float Rotation;
    public float Spin;
    public float Life = life;
}

internal sealed class Flash(Vector2 position, Color color, float size, float life, bool ring, int variant)
{
    public readonly Vector2 Position = position;
    public readonly Color Color = color;
    public readonly float Size = size;
    public readonly float Duration = life;
    public readonly bool Ring = ring;
    public readonly int Variant = variant;
    public float Life = life;
}

internal sealed class Arc(Vector2 from, Vector2 to, Color color)
{
    public readonly Vector2 From = from;
    public readonly Vector2 To = to;
    public readonly Color Color = color;
    public float Life = .17f;
}

internal sealed class Effects(Random random)
{
    public readonly List<Particle> Particles = [];
    public readonly List<Flash> Flashes = [];
    public readonly List<Arc> Arcs = [];
    public readonly List<Cue> Sounds = [];

    public void Spray(Vector2 at, Color color, int count, float speed, ParticleKind kind = ParticleKind.Spark,
        Vector2 bias = default)
    {
        for (int i = 0; i < count && Particles.Count < 1150; i++)
        {
            Vector2 velocity = Geometry.Direction(random.NextSingle() * MathHelper.TwoPi) *
                (random.NextSingle() * .8f + .2f) * speed + bias;
            float lifetime = kind switch
            {
                ParticleKind.Spark => (random.NextSingle() * .25f + .2f),
                ParticleKind.Ember => (random.NextSingle() * .16f + .22f),
                ParticleKind.Flame => (random.NextSingle() * .2f + .23f),
                _ => (random.NextSingle() * .65f + .35f) * .84f
            };
            float size = kind switch
            {
                ParticleKind.Spark => 2 + random.NextSingle() * 4,
                ParticleKind.Glitter => 5 + random.NextSingle() * 8,
                ParticleKind.Ember => 3 + random.NextSingle() * 5,
                ParticleKind.Flame => 2.2f + random.NextSingle() * 3.8f,
                _ => 8 + random.NextSingle() * 12
            };
            var particle = new Particle(at, velocity, color, lifetime, size, kind, random.Next(8))
            {
                Rotation = random.NextSingle() * MathHelper.TwoPi,
                Spin = (random.NextSingle() - .5f) * 1.1f,
                Opacity = kind == ParticleKind.Flame
                    ? .28f + random.NextSingle() * .62f
                    : .65f + random.NextSingle() * .35f
            };
            Particles.Add(particle);
        }
    }

    public void Light(Vector2 at, Color color, float size, float time = .13f, bool ring = false)
    {
        if (Flashes.Count < 160)
            Flashes.Add(new Flash(at, color, size, time, ring, random.Next(8)));
    }

    public void Update(float dt)
    {
        foreach (var p in Particles)
        {
            p.Life -= dt;
            p.Position += p.Velocity * dt;
            p.Velocity *= 1 - dt * 2.5f;
            p.Rotation += p.Spin * dt;
        }
        foreach (var flash in Flashes) flash.Life -= dt;
        foreach (var arc in Arcs) arc.Life -= dt;
        Particles.RemoveAll(p => p.Life <= 0);
        Flashes.RemoveAll(p => p.Life <= 0);
        Arcs.RemoveAll(p => p.Life <= 0);
    }
}

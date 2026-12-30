using Microsoft.Xna.Framework;

namespace VoidRelay;

internal readonly record struct BarrierLayout(Rectangle Bounds, float Height, EnvironmentProp Model,
    float Phase = 0, float Health = 0, int BossGroup = -1);

internal sealed class ArenaBarrier(BarrierLayout layout)
{
    private const float Period = 10;
    private const float WarningAt = 2.4f;
    private const float RaiseAt = 3.4f;
    private const float LowerAt = 7.3f;
    private const float TravelTime = 1;
    private float travel;
    private float health = layout.Health;
    private bool commandedUp;
    private bool commandedWarning;

    public BarrierLayout Layout { get; } = layout;
    public bool Lifts => Layout.Model is EnvironmentProp.LiftWall or EnvironmentProp.LiftCover;
    public bool Destructible => Layout.Health > 0;
    public bool Destroyed => Destructible && health <= 0;
    public float Integrity => Destructible ? Math.Clamp(health / Layout.Health, 0, 1) : 1;
    public float Elevation => Lifts ? MathHelper.SmoothStep(0, 1, travel) : 1;
    public float Height => Layout.Height * Elevation;
    public float HitFlash { get; private set; }
    public bool Warning { get; private set; }
    public bool BlocksMovement => !Destroyed && Height >= 6;

    public bool BlocksShot(float altitude) => !Destroyed &&
        Layout.Model != EnvironmentProp.LiftCover && Height > Math.Max(altitude, 20);

    public void Command(bool raise, bool warn)
    {
        commandedUp = raise;
        commandedWarning = warn;
    }

    public void Update(float time, float dt, List<Fighter> players, List<Alien> aliens)
    {
        HitFlash = Math.Max(0, HitFlash - dt);
        if (!Lifts)
            return;

        float phase = (time + Layout.Phase) % Period;
        bool controlled = Layout.BossGroup >= 0;
        bool raise = controlled ? commandedUp : phase >= RaiseAt && phase < LowerAt;
        bool warn = controlled ? commandedWarning || commandedUp : phase >= WarningAt && phase < LowerAt;
        // A retracted panel waits while a fighter is on its path.
        if (raise && !BlocksMovement && (Occupied(players) || Occupied(aliens)))
            raise = false;
        Warning = warn && !BlocksMovement;
        float step = dt / TravelTime;
        travel = raise ? Math.Min(1, travel + step) : Math.Max(0, travel - step);
    }

    public void Hit(float damage)
    {
        if (!Destructible || Destroyed)
            return;
        health = Math.Max(0, health - damage);
        HitFlash = .14f;
    }

    private bool Occupied<T>(List<T> actors) where T : Target
    {
        foreach (var actor in actors)
            if (actor.Alive && Geometry.CircleIntersects(actor.Position, actor.Radius + 2, Layout.Bounds))
                return true;
        return false;
    }
}

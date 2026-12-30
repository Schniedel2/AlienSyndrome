using Microsoft.Xna.Framework;

namespace VoidRelay;

internal readonly record struct CoreStrike(Vector2 Position, float Remaining, float BlastRadius = 73, float Damage = 37)
{
    public const float Radius = 73;
    public const float WarningSeconds = 1.18f;
}

internal sealed partial class Session
{
    private bool coreFightStarted;
    private float armorySwitchTime;
    private float armoryReleaseTime;
    public float ArmoryTimeLeft { get; private set; }
    public bool ArmoryOpen { get; private set; }
    public bool IsDoppelCore { get; }
    public readonly List<CoreStrike> CoreStrikes = [];
    public bool CoreFightWon => coreFightStarted && Arrivals.Count == 0 && Aliens.Count == 0;
    public float ArmoryProgress => Math.Min(1, armorySwitchTime / DoppelCoreLayout.SwitchHold);
    public float ArmoryReleaseProgress => Math.Min(1, armoryReleaseTime / DoppelCoreLayout.ReleaseHold);
    public string DoppelCoreObjective => CoreFightWon ? "BEIDE BOSSE BESIEGT" :
        coreFightStarted ? "BASTION UND PRISMA BESIEGEN" : "AUSRUESTEN UND GEMEINSAM VORRUECKEN";

    private void UpdateDoppelCore(float dt)
    {
        UpdateCoreArmory(dt);
        if (!coreFightStarted)
        {
            if (Players.Any(player => player.Alive) &&
                Players.All(player => !player.Alive || player.Position.X >= DoppelCoreLayout.CombatLine))
            {
                coreFightStarted = true;
                Camera.LimitRequestedZoom(.83f);
                Arrivals.Add(new Arrival(DoppelCoreLayout.Bastion, AlienKind.Bastion, 1));
                Arrivals.Add(new Arrival(DoppelCoreLayout.Prism, AlienKind.Prism, 1.65f));
                Notify("BASTION UND PRISMA ERWACHEN", 3);
                Fx.Sound(Cue.Alarm);
            }
            return;
        }

        if (CoreFightWon)
        {
            CoreStrikes.Clear();
            if (bossDefeatTime <= 0)
                Result = Result.Cleared;
            return;
        }

        UpdateCoreStrikes(dt);
    }

    private void UpdateCoreStrikes(float dt)
    {
        for (int i = CoreStrikes.Count - 1; i >= 0; i--)
        {
            CoreStrike strike = CoreStrikes[i];
            if (strike.Remaining > dt)
            {
                CoreStrikes[i] = strike with { Remaining = strike.Remaining - dt };
                continue;
            }
            CoreStrikes.RemoveAt(i);
            bool heavy = strike.BlastRadius > CoreStrike.Radius;
            Color spark = heavy ? new Color(255, 161, 67) : new Color(217, 115, 255);
            Color ember = heavy ? new Color(255, 224, 161) : new Color(230, 188, 255);
            Fx.Spray(strike.Position, spark, 27, 180, ParticleKind.Spark);
            Fx.Spray(strike.Position, ember, 16, 105, ParticleKind.Ember);
            Fx.Light(strike.Position, spark, heavy ? 260 : 180, .36f, true);
            Fx.Sound(Cue.Blast, strike.Position);
            foreach (var player in Players)
                if (Vector2.DistanceSquared(strike.Position, player.Position) <= strike.BlastRadius * strike.BlastRadius)
                    Damage(player, strike.Damage, null);
        }
    }

    private void UpdateCoreArmory(float dt)
    {
        bool Held(Vector2 at) => Players.Any(player => player.Alive && Vector2.DistanceSquared(player.Position, at) <
            DoppelCoreLayout.SwitchRadius * DoppelCoreLayout.SwitchRadius);
        armorySwitchTime = Held(DoppelCoreLayout.ArmorySwitch)
            ? Math.Min(DoppelCoreLayout.SwitchHold, armorySwitchTime + dt) : 0;
        armoryReleaseTime = Held(DoppelCoreLayout.ArmoryRelease)
            ? Math.Min(DoppelCoreLayout.ReleaseHold, armoryReleaseTime + dt) : 0;
        var door = DoppelCoreLayout.ArmoryDoor;
        bool held = ArmoryProgress >= 1 || ArmoryReleaseProgress >= 1;
        if (held)
            ArmoryTimeLeft = DoppelCoreLayout.DoorHold;
        else
            ArmoryTimeLeft = Math.Max(0, ArmoryTimeLeft - dt);

        bool occupied = Level.GateTravel(0) > 0 && (Players.Any(player => player.Alive &&
            Geometry.CircleIntersects(player.Position, player.Radius + 10, door)) ||
            Aliens.Any(alien => Geometry.CircleIntersects(alien.Position, alien.Radius + 10, door)));
        bool shouldOpen = ArmoryTimeLeft > 0 || occupied;
        if (shouldOpen == ArmoryOpen)
            return;
        ArmoryOpen = shouldOpen;
        Level.SetGateTarget(0, shouldOpen);
        if (shouldOpen)
        {
            Notify("WAFFENLAGER OFFEN");
            Fx.Light(door.Center.ToVector2(), new Color(120, 250, 174), 156, .42f, true);
        }
        Fx.Sound(Cue.Gate, door.Center.ToVector2());
    }

    private void UpdateCoreBoss(Alien boss, Fighter target, float distance, float dt)
    {
        bool enraged = boss.Health <= boss.MaxHealth * .35f ||
            Arrivals.Count == 0 && !Aliens.Any(other => other != boss && other.IsBoss && other.Alive);
        if (boss.Kind == AlienKind.Prism)
        {
            UpdatePrism(boss, target, distance, dt, enraged);
            return;
        }

        bool ring = boss.Pattern % 2 == 0;
        if (boss.Telegraph > 0)
        {
            boss.Telegraph -= dt;
            if (boss.Telegraph > 0)
                return;

            float heading = Geometry.Angle(boss.AttackDirection);
            if (ring)
            {
                int count = enraged ? 24 : 20;
                for (int i = 0; i < count; i++)
                {
                    BossShot(boss, heading + i * MathHelper.TwoPi / count, 1.10f);
                    if (enraged)
                        BossShot(boss, heading + (i + .5f) * MathHelper.TwoPi / count, .76f);
                }
            }
            else
            {
                for (int i = -5; i <= 5; i++)
                    BossShot(boss, heading + i * .108f, 1.48f);
            }
            boss.Pattern++;
            boss.AttackMotion = 1;
            boss.Cooldown = enraged ? .95f : 1.48f;
            Fx.Light(boss.Position, boss.Color, 227, .43f, true);
            Fx.Sound(Cue.Scatter, boss.Position);
        }
        else if (distance < 675 && boss.Cooldown <= 0)
        {
            boss.Telegraph = ring ? .94f : .76f;
            boss.AttackDirection = boss.Aim;
            Fx.Sound(Cue.Alarm, boss.Position);
        }
        else if (distance > 110)
        {
            Vector2 direction = navigation.Toward(boss.Position, target.Position, target.Slot);
            boss.Position = Level.Move(boss.Position, direction * ((enraged ? 142 : 112) * dt), boss.Radius);
        }

        if (distance < boss.Radius + target.Radius + 5)
            Damage(target, 33, null);
    }

    private void UpdatePrism(Alien boss, Fighter target, float distance, float dt, bool enraged)
    {
        boss.Telegraph = Math.Max(0, boss.Telegraph - dt);
        if (boss.Cooldown <= 0)
        {
            float warning = CoreStrike.WarningSeconds;
            foreach (var player in Players.Where(player => player.Alive))
                CoreStrikes.Add(new CoreStrike(player.Position, warning));

            // Stagger the extra strike so a quick sidestep remains possible.
            Vector2 lead = target.Position + Geometry.Unit(target.Position - boss.Position) * 114;
            Rectangle bounds = Level.Floor;
            lead = Vector2.Clamp(lead, new Vector2(bounds.Left + CoreStrike.Radius, bounds.Top + CoreStrike.Radius),
                new Vector2(bounds.Right - CoreStrike.Radius, bounds.Bottom - CoreStrike.Radius));
            CoreStrikes.Add(new CoreStrike(lead, warning + .25f));
            boss.Telegraph = warning;
            boss.AttackMotion = 1;
            boss.Cooldown = enraged ? 1.86f : 2.65f;
            Fx.Sound(Cue.Alarm, target.Position);
        }
        else if (boss.Telegraph <= 0 && distance > 340)
        {
            Vector2 direction = navigation.Toward(boss.Position, target.Position, target.Slot);
            boss.Position = Level.Move(boss.Position, direction * (96 * dt), boss.Radius);
        }

        if (distance < boss.Radius + target.Radius + 4)
            Damage(target, 24, null);
    }
}

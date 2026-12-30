using Microsoft.Xna.Framework;

namespace VoidRelay;

internal sealed partial class Session
{
    private int relaysOnline;
    private float relayCharge;
    private bool guardianCalled;

    public bool IsDunkelzone { get; }
    public bool DunkelzoneUnderAttack => Aliens.Count != 0 || Arrivals.Count != 0;
    public ScoreCue MusicForDunkelzone => guardianCalled ? ScoreCue.Boss :
        DunkelzoneUnderAttack ? ScoreCue.Combat : ScoreCue.Exploration;
    public string DunkelzoneObjective => Boss is { Alive: false } ? "BOSS BESIEGT" :
        guardianCalled ? "RELAISWAECHTER BESIEGEN" :
        DunkelzoneUnderAttack ? "RELAIS VERTEIDIGEN" :
        relaysOnline == DunkelzoneLayout.Relays.Length ? "ZUSAMMEN IN DEN SENDEKERN" :
        relaysOnline == 0 ? "ERSTES RELAISFELD HALTEN" : "NAECHSTES RELAISFELD HALTEN";

    public float RelayProgress(int index) => index < relaysOnline ? 1 :
        index == relaysOnline ? relayCharge / DunkelzoneLayout.RelayHold : 0;

    public bool RelayReady(int index) => index == relaysOnline && !DunkelzoneUnderAttack;

    private void UpdateDunkelzone(float dt)
    {
        if (guardianCalled)
        {
            if (Boss is { Alive: false } && bossDefeatTime <= 0)
                Result = Result.Cleared;
            return;
        }

        if (DunkelzoneUnderAttack)
            return;

        if (relaysOnline == DunkelzoneLayout.Relays.Length)
        {
            if (Level.OpenGates < DunkelzoneLayout.Gates.Length)
            {
                Level.OpenNextGate();
                Pickups.Add(new Pickup(new Vector2(1895, 395), null));
                Pickups.Add(new Pickup(new Vector2(1995, 440), null));
                Notify("SENDEKERN OFFEN");
                Fx.Sound(Cue.Gate);
            }
            if (Players.Any(player => player.Alive) &&
                Players.All(player => !player.Alive || player.Position.X >= DunkelzoneLayout.GuardianEntry))
            {
                guardianCalled = true;
                Arrivals.Add(new Arrival(DunkelzoneLayout.GuardianSpawn, AlienKind.Titan, 1.25f));
                Notify("RELAISWAECHTER EMPFAENGT DAS SIGNAL", 2.8f);
                Fx.Sound(Cue.Alarm, DunkelzoneLayout.GuardianSpawn);
            }
            return;
        }

        Vector2 relay = DunkelzoneLayout.Relays[relaysOnline];
        bool held = Players.Any(player => player.Alive && Vector2.DistanceSquared(player.Position, relay) <=
            DunkelzoneLayout.RelayRadius * DunkelzoneLayout.RelayRadius);
        relayCharge = held ? relayCharge + dt : 0;
        if (relayCharge < DunkelzoneLayout.RelayHold)
            return;

        relayCharge = 0;
        relaysOnline++;
        Fx.Light(relay, DunkelzoneLayout.Accent, 180, .55f, true);
        Fx.Sound(Cue.Pickup, relay);
        if (relaysOnline == 1)
        {
            Level.OpenNextGate();
            Notify("ERSTES RELAIS ONLINE");
            Fx.Sound(Cue.Gate);
            return;
        }

        bool finalWave = relaysOnline == DunkelzoneLayout.Relays.Length;
        var firstLane = finalWave ? DunkelzoneLayout.NorthEntries : DunkelzoneLayout.SouthEntries;
        var secondLane = finalWave ? DunkelzoneLayout.SouthEntries : DunkelzoneLayout.NorthEntries;
        int count = (finalWave ? 7 : 4) + (Players.Count - 1) * 2;
        for (int i = 0; i < count; i++)
        {
            var lane = i % 2 == 0 ? firstLane : secondLane;
            Vector2 origin = lane[(i / 2) % lane.Length];
            // Spread repeated entries while keeping them in the same approach lane.
            Vector2 entry = FindFreeNear(origin + new Vector2(i / 6 * 34, 0));
            AlienKind kind = finalWave && i % 4 == 2 ? AlienKind.Spitter :
                i % 3 == 1 ? AlienKind.Skitter : AlienKind.Drone;
            Arrivals.Add(new Arrival(entry, kind, 1.1f + i * .30f));
        }
        Notify("ALIENS FANGEN DAS SIGNAL AB");
        Fx.Sound(Cue.Alarm, relay);
    }

    private void UpdateRelayGuardian(Alien guardian, Fighter target, float distance, float dt)
    {
        bool fan = guardian.Pattern % 2 == 0;
        bool enraged = guardian.Health <= guardian.MaxHealth * .45f;
        if (guardian.Telegraph > 0)
        {
            guardian.Telegraph -= dt;
            if (guardian.Telegraph > 0)
                return;

            float heading = Geometry.Angle(guardian.AttackDirection);
            if (fan)
            {
                for (int i = -3; i <= 3; i++)
                    BossShot(guardian, heading + i * .13f, 1.36f);
            }
            else
            {
                // One opening centered on the announced escape direction.
                for (int i = 2; i <= 14; i++)
                    BossShot(guardian, heading + i * MathHelper.TwoPi / 16, 1.06f);
            }
            guardian.Pattern++;
            guardian.AttackMotion = 1;
            guardian.Cooldown = enraged ? .95f : 1.5f;
            Fx.Light(guardian.Position, DunkelzoneLayout.Accent, 185, .36f, true);
            Fx.Sound(Cue.Scatter, guardian.Position);
        }
        else if (target.Position.X >= DunkelzoneLayout.GuardianEntry && guardian.Cooldown <= 0 && distance < 590)
        {
            guardian.Telegraph = fan ? .8f : 1.1f;
            guardian.AttackDirection = guardian.Aim;
            Fx.Sound(Cue.Alarm, guardian.Position);
        }
        else if (distance > 215)
        {
            Vector2 goal = Vector2.Clamp(target.Position, new Vector2(2355, 125), new Vector2(2570, 695));
            guardian.Position = Level.Move(guardian.Position, Geometry.Unit(goal - guardian.Position) *
                ((enraged ? 98 : 77) * dt), guardian.Radius);
        }

        if (distance < guardian.Radius + target.Radius + 5)
            Damage(target, 25, null);
    }
}

using Microsoft.Xna.Framework;

namespace VoidRelay;

internal sealed partial class Session
{
    private bool leviathanWaveActive;
    private int leviathanDeck;
    public bool IsLeviathan { get; }
    public bool LeviathanFinished => leviathanDeck >= LeviathanLayout.Decks.Length;
    public bool LeviathanWaveActive => leviathanWaveActive;
    public int LeviathanDeckIndex => Math.Min(leviathanDeck, LeviathanLayout.Decks.Length - 1);
    public string LeviathanObjective => LeviathanFinished ? "LEVIATHAN GESICHERT" :
        Aliens.Any(boss => boss.ColossusExposed) ? "KERN FREI / FEUER!" :
        Aliens.Any(boss => boss.Kind == AlienKind.Colossus) ? "AUF DIE PANZERLUECKE WARTEN" :
        leviathanWaveActive ? "BOSSE BESIEGEN" :
        leviathanDeck == 0 ? "AUSRUESTEN UND VORRUECKEN" : "VERSORGEN UND ZUM NAECHSTEN DECK";

    private void UpdateLeviathan(float dt)
    {
        if (LeviathanFinished)
        {
            if (bossDefeatTime <= 0)
                Result = Result.Cleared;
            return;
        }

        var deck = LeviathanLayout.Decks[leviathanDeck];
        if (!leviathanWaveActive)
        {
            if (!Players.Any(player => player.Alive) ||
                Players.Any(player => player.Alive && player.Position.X < deck.Threshold))
                return;

            leviathanWaveActive = true;
            Level.SetGateTarget(leviathanDeck, false);
            // A downed player behind the shutter remains available for a teammate to revive.
            foreach (var player in Players)
                if (!player.Alive && player.Position.X < deck.Threshold)
                {
                    player.Position = new Vector2(deck.Threshold + 38, Level.Floor.Center.Y + (player.Slot - 1.5f) * 55);
                    player.Revive = 0;
                }

            Camera.LimitRequestedZoom(leviathanDeck == LeviathanLayout.Decks.Length - 1 ? .75f : .91f);
            for (int i = 0; i < deck.Bosses.Length; i++)
                Arrivals.Add(new Arrival(deck.Bosses[i].Position, deck.Bosses[i].Kind, 1.35f + .83f * i));
            Notify(deck.Name, 3.5f);
            Fx.Sound(Cue.Alarm, Level.Gates[leviathanDeck].Center.ToVector2());
            return;
        }

        if (Arrivals.Count > 0 || Aliens.Count > 0)
        {
            UpdateCoreStrikes(dt);
            return;
        }

        Shots.RemoveAll(shot => shot.Owner is null);
        CoreStrikes.Clear();
        if (bossDefeatTime > 0)
            return;

        leviathanWaveActive = false;
        leviathanDeck++;
        if (LeviathanFinished)
        {
            Result = Result.Cleared;
            return;
        }

        Rectangle nextGate = Level.Gates[leviathanDeck];
        Level.SetGateTarget(leviathanDeck, true);
        for (int i = 0; i < Players.Count; i++)
        {
            float y = nextGate.Center.Y + (i - (Players.Count - 1) / 2f) * 80;
            Pickups.Add(new Pickup(new Vector2(nextGate.Left - 252, y), null));
            Pickups.Add(new Pickup(new Vector2(nextGate.Left - 176, y), null) { UpgradeOnly = true });
        }
        Notify("DECK GESICHERT / NACHSCHUB AM SCHOTT", 3.6f);
        Fx.Sound(Cue.Gate, nextGate.Center.ToVector2());
    }

    internal static float ColossusWarning(Alien boss) => boss.Pattern % 3 == 2 ? 1.29f : 1.10f;

    internal static IEnumerable<float> ColossusShotAngles(Alien boss)
    {
        float heading = Geometry.Angle(boss.AttackDirection);
        if (boss.Pattern % 3 == 0)
        {
            // Six groups of five leave conspicuous gaps in the ring.
            for (int group = 0; group < 6; group++)
            for (int offset = -2; offset <= 2; offset++)
                yield return heading + group * MathHelper.TwoPi / 6 + offset * .105f;
        }
        else if (boss.Pattern % 3 == 1)
            for (int spread = -7; spread <= 7; spread++)
                yield return heading + spread * .096f;
    }

    private void UpdateColossus(Alien boss, Fighter target, float distance, float dt)
    {
        bool enraged = boss.Health < boss.MaxHealth * .4f;
        if (boss.Telegraph > 0)
        {
            boss.Aim = boss.AttackDirection;
            boss.Telegraph = Math.Max(0, boss.Telegraph - dt);
            if (boss.Telegraph <= 0)
            {
                bool fan = boss.Pattern % 3 == 1;
                foreach (float angle in ColossusShotAngles(boss))
                {
                    var direction = Geometry.Direction(angle);
                    float speed = fan ? 1.48f : 1.16f;
                    AddShot(null, WeaponKind.Spore, boss.Position + direction * (boss.Radius + 5),
                        direction, speed, 1.95f);
                }
                boss.Pattern++;
                boss.AttackMotion = 1;
                boss.Cooldown = enraged ? 1.96f : 2.4f;
                Fx.Light(boss.Position, boss.Color, 470, .58f, true);
                Fx.Spray(boss.Position, boss.Color, 40, 260, ParticleKind.Ember);
                Fx.Sound(Cue.Blast, boss.Position);
            }
        }
        else if (boss.Cooldown <= 0 && distance < 1120)
        {
            boss.Telegraph = ColossusWarning(boss);
            boss.AttackDirection = boss.Aim;
            if (boss.Pattern % 3 == 2)
            {
                var room = Level.Floor;
                foreach (var player in Players.Where(player => player.Alive))
                {
                    CoreStrikes.Add(new CoreStrike(player.Position, boss.Telegraph, 104, 51));
                    Vector2 flank = player.Position + Geometry.Unit(player.Position - boss.Position) * 139;
                    flank = Vector2.Clamp(flank, new Vector2(Level.Gates[^1].Right + 104, room.Top + 104),
                        new Vector2(room.Right - 104, room.Bottom - 104));
                    CoreStrikes.Add(new CoreStrike(flank, boss.Telegraph + .26f, 104, 51));
                }
            }
            Fx.Sound(Cue.Alarm, boss.Position);
        }
        else if (distance > 285)
        {
            // The broad center aisle stays clear for the full body of the Colossus.
            var goal = Vector2.Clamp(target.Position, new Vector2(4570, 690), new Vector2(6040, 1150));
            var step = Geometry.Limit((goal - boss.Position) / 30) * ((enraged ? 103 : 77) * dt);
            boss.Position = Level.Move(boss.Position, step, boss.Radius);
        }

        foreach (var player in Players)
        {
            float contact = boss.Radius + player.Radius;
            if (Vector2.DistanceSquared(player.Position, boss.Position) < contact * contact)
                Damage(player, 47, null);
        }
    }
}

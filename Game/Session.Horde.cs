using Microsoft.Xna.Framework;

namespace VoidRelay;

internal sealed partial class Session
{
    private static readonly AlienKind[] HordeBosses =
        [AlienKind.Sentinel, AlienKind.Riftweaver, AlienKind.Nebelrochen, AlienKind.Bastion];
    private readonly Queue<AlienKind> hordeQueue = new();
    private float hordeSpawnDelay;
    private int hordeEntryIndex;
    public HordeFront HordeFront { get; private set; }
    public float HordeBreak { get; private set; }
    public int HordeWavesCleared { get; private set; }
    public int HordeEnemiesLeft => Aliens.Count + Arrivals.Count + hordeQueue.Count;

    private void SetupHorde(int bots, HordeFront front)
    {
        HordeFront = front;
        int total = Players.Count + HordeLayout.BotCount(bots, Players.Count);
        while (Players.Count < total)
        {
            int slot = Players.Count;
            Players.Add(new Fighter(slot, bot: true, Level.Spawns[slot]) { Team = 0 });
        }
        HordeBreak = 7;
        AddHordeSupplies();
    }

    private void UpdateHorde(float dt)
    {
        if (HordeBreak > 0)
        {
            HordeBreak = Math.Max(0, HordeBreak - dt);
            if (HordeBreak == 0)
                StartHordeWave();
            return;
        }

        if (HordeEnemiesLeft == 0)
        {
            // Let the same boss destruction effects finish before kicking off resupply.
            if (bossDefeatTime > 0)
                return;
            HordeWavesCleared = Wave;
            HordeBreak = 11;
            Shots.Clear();
            HazardFields.Clear();
            AcidSplashes.Clear();
            foreach (var fighter in Players.Where(fighter => !fighter.Alive))
            {
                fighter.Position = Level.Spawns[fighter.Slot];
                Restore(fighter, 55);
            }
            Pickups.Clear();
            AddHordeSupplies();
            Notify("WELLE GESCHAFFT / NACHSCHUB", 3);
            Fx.Sound(Cue.Pickup);
            return;
        }

        hordeSpawnDelay -= dt;
        if (hordeSpawnDelay <= 0 && Aliens.Count + Arrivals.Count < 8 + Players.Count * 3 &&
            hordeQueue.TryDequeue(out var kind))
        {
            int side = HordeFront == HordeFront.East ? 0 : (Wave + hordeEntryIndex) % HordeLayout.Entrances.Length;
            int lane = Alien.BossKind(kind) ? 0 : (hordeEntryIndex / (HordeFront == HordeFront.East ? 1 : 4)) % 3 - 1;
            Arrivals.Add(new Arrival(HordeLayout.Entry(side, lane), kind, .85f));
            hordeEntryIndex++;
            hordeSpawnDelay = Math.Max(.28f, .8f - .035f * Wave);
        }
    }

    private void StartHordeWave()
    {
        Wave++;
        hordeEntryIndex = 0;
        hordeSpawnDelay = 0;
        if (Wave % 3 == 0)
            hordeQueue.Enqueue(HordeBosses[(Wave / 3 - 1) % HordeBosses.Length]);

        int enemies = Math.Min(48, 4 + 2 * Players.Count + 2 * Math.Min(Wave, 22));
        for (int i = 0; i < enemies; i++)
        {
            AlienKind kind = Wave >= 2 && i % 5 == 4 ? AlienKind.Spitter : (i % 4) switch
            {
                1 => AlienKind.Skitter,
                2 => AlienKind.Oculith,
                _ => AlienKind.Drone
            };
            hordeQueue.Enqueue(kind);
        }
        Notify(Wave % 3 == 0 ? $"BOSSWELLE {Wave}" : $"WELLE {Wave}", 2.4f);
        Fx.Sound(Cue.Alarm);
    }

    private void AddHordeSupplies()
    {
        foreach (var weapon in HordeLayout.WeaponsFor(Wave))
            Pickups.Add(new Pickup(weapon.Position, weapon.Weapon));
        if (Wave == 0)
            return;

        foreach (var fighter in Players)
        {
            float x = 96 * (fighter.Slot - (Players.Count - 1) * .5f);
            Pickups.Add(new Pickup(HordeLayout.Supply + new Vector2(x, -70), null)
                { UpgradeOnly = true, ReservedSlot = fighter.Slot });
            Pickups.Add(new Pickup(HordeLayout.Supply + new Vector2(x, 45), null));
        }
        if (Wave % 2 == 0)
            Pickups.Add(new Pickup(HordeLayout.Supply, null) { Shield = Shields.All[(Wave / 2 - 1) % Shields.All.Count] });
    }

    private Controls ThinkHorde(Fighter fighter)
    {
        if (!fighter.Alive)
            return default;

        var weapon = Weapons.Get(fighter.Weapon, fighter.UpgradeLevel(fighter.Weapon));
        Alien? threat = Aliens.MinBy(alien => Vector2.DistanceSquared(fighter.Position, alien.Position));
        Alien? visible = Aliens.Where(alien => Level.Visible(fighter.Position, alien.Position, weapon.Radius))
            .MinBy(alien => Vector2.DistanceSquared(fighter.Position, alien.Position));
        Vector2 aim = visible is null ? fighter.Aim : Geometry.Unit(visible.Position - fighter.Position);
        bool fire = visible is not null && Vector2.DistanceSquared(fighter.Position, visible.Position) <
            MathF.Pow(Math.Min(690, weapon.Speed * weapon.Life * .85f), 2);
        float danger = threat is null ? float.PositiveInfinity : Vector2.Distance(fighter.Position, threat.Position);

        var down = Players.Where(partner => !partner.Alive)
            .MinBy(partner => Vector2.DistanceSquared(fighter.Position, partner.Position));
        if (down is not null && danger > 105)
        {
            bool inReach = Vector2.DistanceSquared(fighter.Position, down.Position) < 70 * 70 &&
                Level.Visible(fighter.Position, down.Position);
            Vector2 move = inReach ? Vector2.Zero : navigation.Toward(fighter.Position, down.Position, 50 + down.Slot);
            return new Controls(move, aim, fire, 0, false);
        }

        if (danger > 145)
        {
            var pickup = Pickups.Where(item => item.Wait <= 0 && CanTakePickup(fighter, item) &&
                    (item.UpgradeOnly ? fighter.UpgradeLevel(fighter.Weapon) < Weapons.MaxUpgradeLevel || fighter.Health < 75 :
                    item.Weapon.HasValue ? fighter.Weapon == WeaponKind.Pulse :
                    item.Shield != ShieldKind.None ? fighter.ShieldTime <= 0 && HordeBreak < 3 : fighter.Health < 72))
                .MinBy(item => Vector2.DistanceSquared(fighter.Position, item.Position));
            if (pickup is not null)
                return new Controls(navigation.Toward(fighter.Position, pickup.Position, 55 + fighter.Slot), aim, fire, 0, false);
        }

        if (threat is not null && danger < 142)
        {
            Vector2 retreat = Geometry.Unit(fighter.Position - threat.Position);
            Vector2 flank = new(-retreat.Y, retreat.X);
            Vector2 move = retreat + flank * (.48f * (fighter.Slot % 2 == 0 ? 1 : -1));
            if (!Level.MovementPathClear(fighter.Position, fighter.Position + move * 44, fighter.Radius))
                move = Level.MovementPathClear(fighter.Position, fighter.Position + flank * 44, fighter.Radius) ? flank : -flank;
            return new Controls(move, aim, fire, 0, false);
        }

        Vector2 rally = HordeLayout.Supply + new Vector2((fighter.Slot - 1.5f) * 80, 31);
        Vector2 toRally = Vector2.DistanceSquared(fighter.Position, rally) < 32 * 32
            ? Vector2.Zero : navigation.Toward(fighter.Position, rally, 60 + fighter.Slot);
        return new Controls(toRally, aim, fire, 0, false);
    }
}

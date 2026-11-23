using Microsoft.Xna.Framework;

namespace VoidRelay;

internal enum Result { Playing, Cleared, Lost, ArenaWinner, ArenaTie }
internal readonly record struct Arrival(Vector2 Position, AlienKind Kind, float Time);

internal sealed class Session
{
    public const int ScoreToWin = 10;
    public const float ReviveTime = 1.35f;
    public readonly Level Level;
    public DeathmatchMode ArenaMode { get; }
    public readonly Camera Camera = new();
    public readonly List<Fighter> Players = [];
    public readonly List<Alien> Aliens = [];
    public readonly List<Shot> Shots = [];
    public readonly List<Pickup> Pickups = [];
    public readonly List<Arrival> Arrivals = [];
    public readonly Effects Fx = new(new Random());
    public Result Result { get; private set; }
    public Fighter? Winner { get; private set; }
    public int WinningTeam { get; private set; } = -1;
    public int Sector { get; private set; }
    public int Wave { get; private set; }
    public int Eliminations { get; private set; }
    public float Time { get; private set; }
    public bool Started { get; private set; }
    public bool SectorCleared { get; private set; }
    public Alien? Boss { get; private set; }
    public string Message { get; private set; } = "";
    public float MessageTime { get; private set; }
    public Func<Fighter, float, Vector2>? MuzzleLocator { get; set; }
    public int WaveCount => Sector == 3 ? 1 : 2;
    public float RoundTimeRemaining { get; private set; } = DeathmatchRules.TimeLimit;

    private readonly Random random = new();
    private readonly Navigation navigation;
    private float waveDelay = .9f;

    public Session(Mode mode, IReadOnlyList<int> devices, DeathmatchMode arenaMode = DeathmatchMode.FragLimit,
        int arenaPlayers = 4)
    {
        Level = new Level(mode);
        ArenaMode = arenaMode;
        navigation = new Navigation(Level);
        for (int i = 0; i < devices.Count; i++)
            Players.Add(new Fighter(i, devices[i], Level.Spawns[i]));

        if (mode == Mode.Arena)
        {
            int count = Math.Max(devices.Count, DeathmatchRules.NormalizePlayers(arenaMode, arenaPlayers));
            while (Players.Count < count)
                Players.Add(new Fighter(Players.Count, null, Level.Spawns[Players.Count]));
        }

        foreach (var loot in Level.Loot)
            Pickups.Add(new Pickup(loot.Position, loot.Weapon) { Permanent = mode == Mode.Arena });
        if (mode == Mode.Coop)
        {
            Pickups.Add(new Pickup(new Vector2(1948, 630), null));
            Pickups.Add(new Pickup(new Vector2(3150, 630), null));
            Pickups.Add(new Pickup(new Vector2(4728, 630), null));
        }

        Camera.Reset(Players, mode == Mode.Arena);
        Notify(mode == Mode.Coop ? "ANDOCKRING  /  KONTAKT" : DeathmatchRules.Name(arenaMode), 2.6f);
    }

    public void Update(float dt, ReadOnlySpan<Controls> controls)
    {
        Fx.Update(dt);
        if (Result != Result.Playing)
            return;

        Time += dt;
        if (Level.Mode == Mode.Arena && ArenaMode == DeathmatchMode.TimeLimit)
            RoundTimeRemaining = Math.Max(0, RoundTimeRemaining - dt);
        MessageTime = Math.Max(0, MessageTime - dt);
        Camera.AtLimit = false;
        float zoom = 0;
        foreach (var player in Players)
        {
            var input = player.Bot ? Think(player) : controls[player.Slot];
            if (Math.Abs(input.Zoom) > Math.Abs(zoom))
                zoom = input.Zoom;
            UpdateFighter(player, input, dt);
        }
        if (Level.Mode == Mode.Coop)
        {
            Camera.Follow(Players, zoom, dt);
            UpdateSector(dt);
            foreach (var alien in Aliens)
                UpdateAlien(alien, dt);
            UpdateRevives(dt);
        }

        UpdateShots(dt);
        UpdatePickups(dt);
        if (Level.Mode == Mode.Arena)
            CheckDeathmatchEnd();
        if (Level.Mode == Mode.Coop && Players.All(player => !player.Alive))
            Result = Result.Lost;
    }

    private void UpdateFighter(Fighter fighter, Controls input, float dt)
    {
        fighter.HitFlash = Math.Max(0, fighter.HitFlash - dt);
        fighter.Invulnerable = Math.Max(0, fighter.Invulnerable - dt);
        fighter.Cooldown = Math.Max(0, fighter.Cooldown - dt);
        fighter.Recoil = Math.Max(0, fighter.Recoil - dt * 7.5f);
        fighter.PingTime = Math.Max(0, fighter.PingTime - dt);
        if (!fighter.Alive)
        {
            if (Level.Mode == Mode.Arena && ArenaMode != DeathmatchMode.Elimination &&
                (fighter.Respawn -= dt) <= 0)
            {
                fighter.Position = Level.Spawns.MaxBy(spawn => Players.Where(rival => rival.Alive)
                    .Select(rival => Vector2.DistanceSquared(spawn, rival.Position)).DefaultIfEmpty(float.MaxValue).Min());
                Restore(fighter, 100);
            }
            return;
        }
        if (input.Ping)
        {
            fighter.PingTime = 1.15f;
            Fx.Spray(fighter.Position, fighter.Color, 9, 72, ParticleKind.Glitter);
            Fx.Light(fighter.Position, fighter.Color, 82, .2f);
        }
        if (input.Aim.LengthSquared() > .04f)
            fighter.Aim = Vector2.Normalize(input.Aim);
        else if (input.Move.LengthSquared() > .1f && fighter.Device != Input.KeyboardDevice && !input.Fire)
            fighter.Aim = Vector2.Normalize(input.Move);
        float speed = fighter.Bot ? 218 : 256;
        Vector2 step = Geometry.Limit(input.Move) * (speed * dt);
        var desired = fighter.Position + step;
        if (Level.Mode == Mode.Coop)
            desired = Camera.Constrain(fighter, desired, Players);
        Vector2 old = fighter.Position;
        fighter.Position = Level.Move(old, desired - old, fighter.Radius);
        fighter.Walk += Vector2.Distance(old, fighter.Position) * .13f;
        if (input.Fire && fighter.Cooldown <= 0)
            Fire(fighter, fighter.Weapon, fighter.Position, fighter.Aim);
    }

    private Controls Think(Fighter fighter)
    {
        if (!fighter.Alive)
            return default;
        var rival = Players.Where(other => IsOpponent(fighter, other) && other.Alive)
            .MinBy(other => Vector2.DistanceSquared(fighter.Position, other.Position));
        if (rival is null)
            return default;
        Vector2 offset = rival.Position - fighter.Position;
        float distance = offset.Length();
        Vector2 facing = Geometry.Unit(offset);
        var weapon = Weapons.Get(fighter.Weapon);
        bool sees = distance < 630 && Level.Visible(fighter.Position, rival.Position, weapon.Radius);
        Vector2 move = navigation.Toward(fighter.Position, rival.Position, rival.Slot);
        if (sees)
        {
            float standOff = fighter.Weapon is WeaponKind.Flame or WeaponKind.Scatter ? 145 : 290;
            Vector2 strafe = new(-facing.Y, facing.X);
            move = facing * Math.Clamp((distance - standOff) / 150, -.8f, 1) +
                strafe * MathF.Sin(Time * 1.61f + fighter.Slot * 2) * .8f;
        }

        if (fighter.Weapon == WeaponKind.Pulse || fighter.Health < 55)
        {
            var pickup = Pickups.Where(item => item.Wait <= 0 &&
                    (item.Weapon.HasValue ? fighter.Weapon == WeaponKind.Pulse : fighter.Health < 55))
                .MinBy(item => Vector2.DistanceSquared(fighter.Position, item.Position));
            if (pickup is not null && Vector2.DistanceSquared(fighter.Position, pickup.Position) < 300 * 300)
                move = navigation.Toward(fighter.Position, pickup.Position, 10 + Pickups.IndexOf(pickup));
        }

        var aim = Geometry.Direction(Geometry.Angle(facing) + MathF.Sin(Time * 4.8f + fighter.Slot) * .09f);
        bool fire = sees && distance < weapon.Speed * weapon.Life * .94f;
        return new Controls(move, aim, fire, 0, false);
    }

    private void UpdateRevives(float dt)
    {
        foreach (var down in Players)
        {
            if (down.Alive)
                continue;
            bool helper = Players.Any(other => other.Alive &&
                Vector2.DistanceSquared(other.Position, down.Position) <= 74 * 74 &&
                Level.Visible(other.Position, down.Position));
            down.Revive = helper ? down.Revive + dt : Math.Max(0, down.Revive - dt);
            if (down.Revive >= ReviveTime)
                Restore(down, 60);
        }
    }

    private void Restore(Fighter fighter, float health)
    {
        fighter.Health = health;
        fighter.Revive = 0;
        fighter.Invulnerable = 1.45f;
        Fx.Light(fighter.Position, fighter.Color, 116, .38f, true);
        Fx.Spray(fighter.Position, fighter.Color, 12, 126, ParticleKind.Glitter);
        Fx.Sounds.Add(Cue.Pickup);
    }

    private void UpdateSector(float dt)
    {
        for (int i = Arrivals.Count - 1; i >= 0; i--)
        {
            var arrival = Arrivals[i];
            if (arrival.Time > dt)
                Arrivals[i] = arrival with { Time = arrival.Time - dt };
            else
            {
                Spawn(arrival.Kind, arrival.Position);
                Arrivals.RemoveAt(i);
            }
        }

        if (SectorCleared)
        {
            if (Sector < Level.Zones.Length - 1 &&
                Players.Any(player => player.Alive && player.Position.X > Level.Zones[Sector + 1].Start + 150))
            {
                Sector++;
                Wave = 0;
                waveDelay = .65f;
                SectorCleared = false;
                Started = false;
                Notify(Level.Zones[Sector].Name);
            }
            return;
        }

        if (Aliens.Count > 0 || Arrivals.Count > 0)
            return;
        if (Wave >= WaveCount)
        {
            SectorCleared = true;
            if (Sector == Level.Zones.Length - 1)
            {
                Result = Result.Cleared;
                return;
            }

            Level.OpenNextGate();
            foreach (var fighter in Players.Where(player => player.Alive))
                fighter.Health = Math.Min(fighter.MaxHealth, fighter.Health + 17);
            Notify("SCHLEUSE OFFEN  /  NACH RECHTS", 3);
            Fx.Sounds.Add(Cue.Gate);
            return;
        }

        if ((waveDelay -= dt) > 0)
            return;
        Wave++;
        Started = true;
        waveDelay = 1.6f;
        var zone = Level.Zones[Sector];
        if (Sector == 3)
        {
            Arrivals.Add(new Arrival(zone.Rally + new Vector2(260, 0), AlienKind.Warden, 1.4f));
            Notify("WARDEN  /  PANZERKONTAKT", 3.3f);
            Fx.Sounds.Add(Cue.Alarm);
            return;
        }

        int count = 5 + Sector * 2 + (Wave - 1) * 3 + (Players.Count - 1) * 2;
        for (int i = 0; i < count; i++)
        {
            AlienKind kind = i % 5 == 4 && (Wave > 1 || Sector > 0) ? AlienKind.Spitter :
                i % 3 == 1 ? AlienKind.Skitter : AlienKind.Drone;
            Schedule(zone, kind, .65f + i * .13f);
        }
        if (Sector == 2 && Wave == WaveCount)
        {
            Arrivals.Add(new Arrival(zone.Rally + new Vector2(230, 0), AlienKind.Sentinel, 1.55f));
            Notify("SENTINEL  /  REAKTORWACHE", 3);
            Fx.Sounds.Add(Cue.Alarm);
            return;
        }
        Notify($"WELLE {Wave}  /  {zone.Name}", 2.1f);
        Fx.Sounds.Add(Cue.Alarm);
    }

    private void Schedule(Zone zone, AlienKind kind, float delay)
    {
        for (int i = 0; i < 80; i++)
        {
            var at = new Vector2(random.Next(zone.Start + 65, zone.End - 65),
                i % 2 == 0 ? random.Next(183, 420) : random.Next(833, 1090));
            if (!Level.Free(at, 24) || (i < 65 && Players.Any(player =>
                    Vector2.DistanceSquared(player.Position, at) < 285 * 285)))
                continue;
            Arrivals.Add(new Arrival(at, kind, delay));
            return;
        }
        Arrivals.Add(new Arrival(zone.Rally, kind, delay));
    }

    private void Spawn(AlienKind kind, Vector2 at)
    {
        float health = kind switch
        {
            AlienKind.Skitter => 30, AlienKind.Drone => 48, AlienKind.Spitter => 64,
            AlienKind.Sentinel => 345 + (Players.Count - 1) * 135,
            _ => 840 + (Players.Count - 1) * 310
        };
        var alien = new Alien(kind, at, health);
        alien.Cooldown = alien.IsBoss ? 2.1f : 1f;
        Aliens.Add(alien);
        if (alien.IsBoss)
            Boss = alien;
        Fx.Light(at, alien.Color, 96, .36f, true);
        Fx.Spray(at, alien.Color, 12, 100);
    }

    private void UpdateAlien(Alien alien, float dt)
    {
        alien.HitFlash = Math.Max(0, alien.HitFlash - dt);
        alien.Cooldown -= dt;
        alien.Animation += dt;
        alien.AttackMotion = Math.Max(0, alien.AttackMotion - dt * 3.2f);
        Vector2 previousPosition = alien.Position;
        var target = Players.Where(player => player.Alive)
            .MinBy(player => Vector2.DistanceSquared(alien.Position, player.Position));
        if (target is null)
        {
            UpdateAlienMotion(alien, previousPosition, dt);
            return;
        }
        Vector2 offset = target.Position - alien.Position;
        float distance = offset.Length();
        alien.Aim = Geometry.Unit(offset);
        if (alien.Kind == AlienKind.Warden)
        {
            UpdateBoss(alien, target, distance, dt);
            UpdateAlienMotion(alien, previousPosition, dt);
            return;
        }
        if (alien.Kind == AlienKind.Sentinel)
        {
            UpdateSentinel(alien, target, distance, dt);
            UpdateAlienMotion(alien, previousPosition, dt);
            return;
        }

        bool ranged = alien.Kind == AlienKind.Spitter;
        bool sees = ranged && distance < 485 &&
            Level.Visible(alien.Position, target.Position, Weapons.Get(WeaponKind.Spore).Radius);
        if (sees && alien.Cooldown <= 0)
        {
            AddShot(null, WeaponKind.Spore, alien.Position + alien.Aim * 20, alien.Aim, 1, 1);
            Fx.Light(alien.Position, alien.Color, 74);
            alien.AttackMotion = 1;
            alien.Cooldown = 1.45f + random.NextSingle() * .5f;
        }

        var direction = navigation.Toward(alien.Position, target.Position, target.Slot);
        float speed = alien.Kind == AlienKind.Skitter ? 164 : ranged ? 96 : 111;
        if (sees && distance < 295)
            direction = distance < 180 ? -alien.Aim : Vector2.Zero;
        if (!ranged && distance < alien.Radius + target.Radius + 3)
            direction = -alien.Aim;
        foreach (var other in Aliens)
        {
            if (other == alien)
                continue;
            Vector2 separation = alien.Position - other.Position;
            if (separation.LengthSquared() < 34 * 34)
                direction += Geometry.Unit(separation) * .38f;
        }
        alien.Position = Level.Move(alien.Position, Geometry.Limit(direction) * (speed * dt), alien.Radius);
        UpdateAlienMotion(alien, previousPosition, dt);
        if (distance < alien.Radius + target.Radius + 9 && !ranged && alien.Cooldown <= 0)
        {
            alien.AttackMotion = 1;
            Damage(target, alien.Kind == AlienKind.Drone ? 19 : 14, null);
            alien.Cooldown = .86f;
        }
    }

    private static void UpdateAlienMotion(Alien alien, Vector2 previousPosition, float dt)
    {
        float speed = dt > 0 ? Vector2.Distance(previousPosition, alien.Position) / dt : 0;
        float cruiseSpeed = alien.Kind switch
        {
            AlienKind.Skitter => 164,
            AlienKind.Spitter => 96,
            AlienKind.Sentinel => 106,
            AlienKind.Warden => 122,
            _ => 111
        };
        float moving = Math.Clamp(speed / cruiseSpeed, 0, 1);
        alien.MoveBlend = MathHelper.Lerp(alien.MoveBlend, moving, Math.Clamp(dt * 9, 0, 1));
    }

    private void UpdateBoss(Alien boss, Fighter target, float distance, float dt)
    {
        bool enraged = boss.Health <= boss.MaxHealth * .45f;
        if (boss.Telegraph > 0)
        {
            boss.Telegraph -= dt;
            if (boss.Telegraph <= 0)
            {
                if (boss.Pattern % 2 == 0)
                {
                    int count = enraged ? 26 : 18;
                    for (int i = 0; i < count; i++)
                        BossShot(boss, Geometry.Angle(boss.AttackDirection) + i * MathHelper.TwoPi / count, 1);
                }
                else
                {
                    for (int i = -3; i <= 3; i++)
                        BossShot(boss, Geometry.Angle(boss.AttackDirection) + i * .14f, 1.38f);
                    if (enraged && Aliens.Count + Arrivals.Count < 9)
                        Schedule(Level.Zones[3], AlienKind.Skitter, .6f);
                }
                boss.Pattern++;
                boss.Cooldown = enraged ? 1.08f : 1.7f;
                boss.AttackMotion = 1;
                Fx.Light(boss.Position, boss.Color, 200, .42f, true);
                Fx.Sounds.Add(Cue.Blast);
            }
        }
        else if (boss.Cooldown <= 0)
        {
            boss.Telegraph = enraged ? .54f : .78f;
            boss.AttackDirection = boss.Aim;
            boss.AttackMotion = .65f;
            Fx.Sounds.Add(Cue.Alarm);
        }
        else if (target.Position.X > Level.Zones[3].Start && distance > 100)
        {
            var direction = navigation.Toward(boss.Position, target.Position, target.Slot);
            var at = Level.Move(boss.Position, direction * ((enraged ? 122 : 82) * dt), boss.Radius);
            if (at.X - boss.Radius >= Level.Zones[3].Start)
                boss.Position = at;
        }

        if (distance < boss.Radius + target.Radius + 5)
            Damage(target, 25, null);
    }

    private void UpdateSentinel(Alien sentinel, Fighter target, float distance, float dt)
    {
        if (sentinel.Telegraph > 0)
        {
            sentinel.Telegraph -= dt;
            if (sentinel.Telegraph <= 0)
            {
                float heading = Geometry.Angle(sentinel.AttackDirection);
                for (int i = -2; i <= 2; i++)
                    BossShot(sentinel, heading + i * .10f, 1.43f - Math.Abs(i) * .12f);
                sentinel.Cooldown = .86f;
                sentinel.AttackMotion = 1;
                Fx.Light(sentinel.Position, sentinel.Color, 146, .3f, true);
                Fx.Sounds.Add(Cue.Scatter);
            }
        }
        else if (distance < 510 && sentinel.Cooldown <= 0 && Level.Visible(sentinel.Position, target.Position, 8))
        {
            sentinel.Telegraph = .69f;
            sentinel.AttackDirection = sentinel.Aim;
            sentinel.AttackMotion = .65f;
            Fx.Sounds.Add(Cue.Alarm);
        }
        else if (distance > 105)
        {
            var goal = Vector2.Clamp(target.Position, new Vector2(3554, 548), new Vector2(4045, 710));
            sentinel.Position = Level.Move(sentinel.Position, Geometry.Unit(goal - sentinel.Position) * (106 * dt),
                sentinel.Radius);
        }

        if (distance < sentinel.Radius + target.Radius + 6)
            Damage(target, 21, null);
    }

    private void BossShot(Alien boss, float angle, float speed)
    {
        var direction = Geometry.Direction(angle);
        AddShot(null, WeaponKind.Spore, boss.Position + direction * (boss.Radius - 5), direction, speed, 1.48f);
    }

    private void Fire(Fighter fighter, WeaponKind kind, Vector2 from, Vector2 aim)
    {
        int upgradeLevel = fighter.UpgradeLevel(kind);
        var weapon = Weapons.Get(kind, upgradeLevel);
        fighter.Cooldown = weapon.Cadence * (fighter.Bot ? 1.35f : 1);
        fighter.Recoil = 1;
        var muzzle = MuzzleLocator?.Invoke(fighter, Time) ?? from + WeaponRig.MuzzleScreenOffset(aim);
        for (int i = 0; i < weapon.Pellets; i++)
        {
            float spread = kind == WeaponKind.Flame || weapon.Pellets == 1
                ? random.NextSingle() - .5f
                : i / (weapon.Pellets - 1f) - .5f;
            var direction = Geometry.Direction(Geometry.Angle(aim) + spread * weapon.Spread);
            float speed = kind == WeaponKind.Flame ? .67f + random.NextSingle() * .43f : 1;
            AddShot(fighter, kind, muzzle, direction, speed, fighter.Bot ? .8f : 1, upgradeLevel);
        }
        Fx.Spray(muzzle, weapon.Color, kind == WeaponKind.Flame ? 1 : 5,
            kind == WeaponKind.Flame ? 34 : 104,
            kind == WeaponKind.Flame ? ParticleKind.Flame : ParticleKind.Spark, bias: aim * 65);
        if (kind != WeaponKind.Flame)
            Fx.Light(muzzle, weapon.Color, kind == WeaponKind.Rail ? 130 : 83);
        Fx.Sounds.Add(kind switch
        {
            WeaponKind.Scatter or WeaponKind.Rocket => Cue.Scatter,
            WeaponKind.Rail or WeaponKind.Arc => Cue.Rail,
            WeaponKind.Flame => Cue.Flamethrower,
            _ => Cue.Pulse
        });
    }

    private void AddShot(Fighter? owner, WeaponKind kind, Vector2 at, Vector2 direction, float speed,
        float damage, int upgradeLevel = 0)
    {
        Shots.Add(new Shot(owner, kind, at, direction, speed, damage, random.Next(8), upgradeLevel));
    }

    private void UpdateShots(float dt)
    {
        for (int i = Shots.Count - 1; i >= 0 && Result == Result.Playing; i--)
        {
            var shot = Shots[i];
            if (shot.Fresh)
            {
                shot.Fresh = false;
                continue;
            }
            shot.Life -= dt;
            bool spent = shot.Life <= 0;
            var step = shot.Velocity * dt;
            int passes = Math.Max(1, (int)MathF.Ceiling(step.Length() / 9));
            for (int pass = 0; pass < passes && !spent; pass++)
            {
                var next = shot.Position + step / passes;
                float wallRadius = shot.Kind == WeaponKind.Flame ? 3 : shot.Radius;
                if (!Level.ProjectileFree(next, wallRadius))
                {
                    spent = true;
                    break;
                }
                shot.Position = next;

                var current = shot.Owner is not null && Level.Mode == Mode.Coop
                    ? FindHit(shot, Aliens) : FindHit(shot, Players);
                if (current is null)
                    continue;
                if (shot.Kind == WeaponKind.Rocket)
                {
                    spent = true;
                    break;
                }
                Damage(current, shot.Damage, shot.Owner);
                if (shot.Kind == WeaponKind.Arc)
                    Chain(shot, current);
                spent = shot.Pierces-- <= 0;
                if (!spent)
                    (shot.Hits ??= []).Add(current);
            }

            var color = Weapons.Get(shot.Kind).Color;
            if (shot.Kind == WeaponKind.Flame)
            {
                shot.TrailTimer -= dt;
                if (shot.TrailTimer <= 0)
                {
                    shot.TrailTimer = .018f;
                    Fx.Spray(shot.Position, color, 3, 8, ParticleKind.Flame, shot.Velocity * .12f);
                }
            }
            else if (shot.Kind == WeaponKind.Rocket)
            {
                shot.TrailTimer -= dt;
                if (shot.TrailTimer <= 0)
                {
                    shot.TrailTimer = .07f;
                    Fx.Spray(shot.Position, color, 1, 15, ParticleKind.Smoke);
                    Fx.Spray(shot.Position, new Color(255, 139, 74), 1, 9, ParticleKind.Ember);
                }
            }
            if (!spent)
                continue;
            Shots.RemoveAt(i);
            if (shot.Kind == WeaponKind.Rocket)
                Explode(shot, color);
            else if (shot.Kind != WeaponKind.Flame)
            {
                Fx.Spray(shot.Position, color, 4, 110);
                Fx.Light(shot.Position, color, 46);
            }
        }
    }

    private Target? FindHit<T>(Shot shot, List<T> targets) where T : Target
    {
        foreach (var target in targets)
        {
            if (target == shot.Owner || !target.Alive || shot.Hits?.Contains(target) == true ||
                target is Fighter { Invulnerable: > 0 })
                continue;
            if (shot.Owner is Fighter owner && target is Fighter fighter && !IsOpponent(owner, fighter))
                continue;
            float radius = shot.Radius + target.Radius;
            if (Vector2.DistanceSquared(shot.Position, target.Position) <= radius * radius)
                return target;
        }
        return null;
    }

    private IEnumerable<Target> Targets(Shot shot) => Level.Mode == Mode.Coop
        ? Aliens : Players.Where(player => shot.Owner is not Fighter owner || IsOpponent(owner, player));

    private bool IsOpponent(Fighter first, Fighter second) => first != second &&
        (ArenaMode != DeathmatchMode.Team || first.Team != second.Team);

    private void CheckDeathmatchEnd()
    {
        switch (ArenaMode)
        {
            case DeathmatchMode.FragLimit:
                if (Players.Any(player => player.Points >= DeathmatchRules.ScoreLimit(ArenaMode)))
                    FinishByPoints(teamMode: false);
                break;
            case DeathmatchMode.TimeLimit:
                if (RoundTimeRemaining <= 0)
                    FinishByPoints(teamMode: false);
                break;
            case DeathmatchMode.Elimination:
                int alive = Players.Count(player => player.Alive);
                if (alive <= 1)
                {
                    if (alive == 1) Finish(Players.First(player => player.Alive));
                    else Result = Result.ArenaTie;
                }
                break;
            case DeathmatchMode.Team:
                int scoreLimit = DeathmatchRules.ScoreLimit(ArenaMode);
                if (Players.GroupBy(player => player.Team).Any(team => team.Sum(player => player.Points) >= scoreLimit))
                    FinishByPoints(teamMode: true);
                break;
        }
    }

    private void FinishByPoints(bool teamMode)
    {
        if (teamMode)
        {
            var scores = Players.GroupBy(player => player.Team)
                .Select(team => (Team: team.Key, Score: team.Sum(player => player.Points))).ToArray();
            int best = scores.Max(entry => entry.Score);
            var leaders = scores.Where(entry => entry.Score == best).ToArray();
            if (leaders.Length != 1) { Result = Result.ArenaTie; return; }
            WinningTeam = leaders[0].Team;
            Winner = Players.Where(player => player.Team == WinningTeam).MaxBy(player => player.Points);
            Result = Result.ArenaWinner;
            return;
        }

        int highScore = Players.Max(player => player.Points);
        var topPlayers = Players.Where(player => player.Points == highScore).ToArray();
        if (topPlayers.Length != 1) { Result = Result.ArenaTie; return; }
        Finish(topPlayers[0]);
    }

    private void Finish(Fighter winner)
    {
        Winner = winner;
        Result = Result.ArenaWinner;
    }

    private void Chain(Shot shot, Target first)
    {
        var hit = new HashSet<Target> { first };
        Target current = first;
        for (int i = 0; i < shot.ChainTargets; i++)
        {
            var next = Targets(shot).Where(target => target.Alive && !hit.Contains(target) &&
                    Vector2.DistanceSquared(current.Position, target.Position) < 158 * 158 &&
                    Level.Visible(current.Position, target.Position))
                .MinBy(target => Vector2.DistanceSquared(current.Position, target.Position));
            if (next is null)
                return;
            Fx.Arcs.Add(new Arc(current.Position, next.Position, Weapons.Get(shot.Kind).Color));
            Damage(next, shot.Damage * .63f, shot.Owner);
            hit.Add(next);
            current = next;
        }
    }

    private void Explode(Shot shot, Color color)
    {
        foreach (var target in Targets(shot).ToArray())
        {
            float distance = Math.Max(0, Vector2.Distance(shot.Position, target.Position) - target.Radius);
            if (target.Alive && distance <= shot.BlastRadius && Level.Visible(shot.Position, target.Position))
                Damage(target, shot.Damage * (1 - distance / (shot.BlastRadius * 1.64f)), shot.Owner);
        }
        Fx.Spray(shot.Position, new Color(255, 219, 132), 34, 315);
        Fx.Spray(shot.Position, new Color(255, 120, 51), 23, 205, ParticleKind.Ember);
        Fx.Spray(shot.Position, new Color(255, 177, 103), 12, 125, ParticleKind.Ember);
        Fx.Spray(shot.Position, new Color(105, 119, 132), 18, 78, ParticleKind.Smoke);
        Fx.Light(shot.Position, color, shot.BlastRadius, .38f, true);
        Fx.Sounds.Add(Cue.Blast);
    }

    private void Damage(Target target, float damage, Fighter? owner)
    {
        if (!target.Alive || Result != Result.Playing || target is Fighter { Invulnerable: > 0 })
            return;
        target.Health = Math.Max(0, target.Health - damage);
        target.HitFlash = .10f;
        var color = target is Fighter player ? player.Color : ((Alien)target).Color;
        Fx.Spray(target.Position, color, 5, 105);
        Fx.Light(target.Position, color, 62);
        if (target.Alive)
        {
            if (target is Fighter hit)
                hit.Invulnerable = Level.Mode == Mode.Arena ? .09f : .53f;
            Fx.Sounds.Add(Cue.Impact);
            return;
        }

        Fx.Spray(target.Position, color, 24, 202);
        Fx.Light(target.Position, color, target == Boss ? 380 : 132, .45f, true);
        Fx.Sounds.Add(Cue.Blast);
        if (target is Alien alien)
        {
            Aliens.Remove(alien);
            Eliminations++;
            if (Eliminations % 5 == 0 && Level.Free(alien.Position, 14))
                Pickups.Add(new Pickup(alien.Position, null, .35f) { UpgradeOnly = true });
            return;
        }

        var defeated = (Fighter)target;
        if (Level.Mode == Mode.Coop)
        {
            Notify($"{defeated.Name}  /  WIEDERBELEBUNG NOETIG", 2.4f);
            return;
        }
        if (ArenaMode != DeathmatchMode.Elimination)
            defeated.Respawn = 1.8f;
        defeated.Weapon = WeaponKind.Pulse;
        if (owner is not null && IsOpponent(owner, defeated))
            owner.Points++;
    }

    private void UpdatePickups(float dt)
    {
        for (int i = Pickups.Count - 1; i >= 0; i--)
        {
            var pickup = Pickups[i];
            pickup.Wait -= dt;
            if (pickup.Wait > 0)
                continue;
            var player = Players.FirstOrDefault(candidate => candidate.Alive &&
                (pickup.UpgradeOnly ? candidate.UpgradeLevel(candidate.Weapon) < Weapons.MaxUpgradeLevel :
                    pickup.Weapon.HasValue ? candidate.Weapon != pickup.Weapon ||
                        candidate.UpgradeLevel(pickup.Weapon.Value) < Weapons.MaxUpgradeLevel : candidate.Health <= 94) &&
                Vector2.DistanceSquared(pickup.Position, candidate.Position) < 33 * 33);
            if (player is null)
                continue;
            if (pickup.UpgradeOnly)
            {
                var upgradedWeapon = player.Weapon;
                if (player.TryUpgrade(upgradedWeapon, out int level))
                    Notify($"{player.Name} / {Weapons.Get(upgradedWeapon).Name} {Weapons.Tier(level)}  {Weapons.UpgradeEffect(upgradedWeapon)}");
            }
            else if (pickup.Weapon is WeaponKind kind)
            {
                if (player.Weapon == kind && player.TryUpgrade(kind, out int level))
                    Notify($"{player.Name} / {Weapons.Get(kind).Name} {Weapons.Tier(level)}  {Weapons.UpgradeEffect(kind)}");
                player.Weapon = kind;
            }
            else
                player.Health = Math.Min(player.MaxHealth, player.Health + 38);

            Fx.Light(pickup.Position, player.Color, 112, .35f, true);
            Fx.Spray(pickup.Position, player.Color, 15, 152, ParticleKind.Glitter);
            Fx.Sounds.Add(Cue.Pickup);
            if (pickup.Permanent)
                pickup.Wait = 9;
            else
                Pickups.RemoveAt(i);
        }
    }

    private void Notify(string message, float time = 2.4f)
    {
        Message = message;
        MessageTime = time;
    }
}

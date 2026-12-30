using Microsoft.Xna.Framework;

namespace VoidRelay;

internal enum Result { Playing, Cleared, Lost, ArenaWinner, ArenaTie }
internal readonly record struct Arrival(Vector2 Position, AlienKind Kind, float Time);

internal sealed partial class Session
{
    public const int ScoreToWin = 10;
    public const float ReviveTime = 1.35f;
    public const float HillControlRadius = 84;
    private const float HillCaptureDuration = 2.5f;
    public readonly Level Level;
    public DeathmatchMode ArenaMode { get; }
    public MatchStart Setup { get; }
    public readonly Camera Camera = new();
    public readonly List<Fighter> Players = [];
    public readonly List<Alien> Aliens = [];
    public readonly List<Shot> Shots = [];
    public readonly List<Pickup> Pickups = [];
    public readonly List<HazardField> HazardFields = [];
    public readonly List<AcidSplash> AcidSplashes = [];
    public readonly List<Arrival> Arrivals = [];
    public readonly List<VentParticle> VentParticles = [];
    public readonly Effects Fx = new(new Random());
    public Result Result { get; private set; }
    public Fighter? Winner { get; private set; }
    public int WinningTeam { get; private set; } = -1;
    public int Sector { get; private set; }
    private readonly int finalCoopSector;
    public int Wave { get; private set; }
    public int Eliminations { get; private set; }
    public float Time { get; private set; }
    public bool Started { get; private set; }
    public bool SectorCleared { get; private set; }
    public bool IsShadowProtocol { get; }
    public int CoopMission { get; }
    public ScoreCue? GameplayScoreCue => !Level.FightsAliens ? null :
        Level.Mode == Mode.Horde && HordeBreak > 0 ? ScoreCue.Exploration :
        IsHubwerk ? MusicForHubwerk : IsDunkelzone ? MusicForDunkelzone :
        bossDefeatTime > 0 || Aliens.Any(alien => alien.IsBoss) ||
            Arrivals.Any(arrival => Alien.BossKind(arrival.Kind)) ? ScoreCue.Boss :
        Aliens.Count > 0 || Arrivals.Count > 0 ? ScoreCue.Combat : ScoreCue.Exploration;
    public string CurrentSectorName => IsShadowProtocol ? ShadowProtocolLayout.ZoneNames[Sector] : Level.Zones[Sector].Name;
    public Alien? Boss { get; private set; }
    public string Message { get; private set; } = "";
    public float MessageTime { get; private set; }
    public Func<Fighter, float, Camera, Vector2>? MuzzleLocator { get; set; }
    public int WaveCount => IsShadowProtocol && (Sector is 1 or 3) || Sector == 3 ? 1 : 2;
    public float RoundTimeRemaining { get; private set; } = DeathmatchRules.TimeLimit;
    public Vector2 HillPosition { get; private set; }
    public int HillOwner { get; private set; } = -1;
    public int HillCapturingTeam { get; private set; } = -1;
    public float HillCaptureProgress { get; private set; }
    public bool HillHeld { get; private set; }
    public bool HillContested { get; private set; }
    public const float RaidSwitchRadius = 58;
    public const float RaidSwitchReset = 5;
    public Vector2 RaidSwitchPosition { get; private set; }
    public float RaidSwitchCooldown { get; private set; }

    private readonly Random random = new();
    private readonly Navigation navigation;
    private float waveDelay = .9f;
    private float bossDefeatTime;
    private readonly List<BossBlast> bossBlasts = [];
    private readonly record struct BossBlast(Vector2 Position, Color Color, float NextBurst, int Bursts, float Scale);
    private float hillPointTimer;
    private int hillIndex = -1;
    private float juggernautPointTimer;
    private readonly Random ventRandom = new();
    private readonly float[] ventHitCooldowns = new float[DeathmatchRules.MaxPlayers];
    private readonly float[] ventParticleTimers;
    private readonly int[] ventSoundCycles;
    private readonly ReactorCycle[] reactorCycles;

    public Session(MatchStart setup)
    {
        if (setup.HumanCount is < 1 or > Input.PadCount)
            throw new ArgumentOutOfRangeException(nameof(setup));
        Setup = setup;
        Mode mode = setup switch { MatchStart.Arena => Mode.Arena, MatchStart.Horde => Mode.Horde, _ => Mode.Coop };
        var arenaSetup = setup as MatchStart.Arena;
        var arena = arenaSetup?.Map ?? ArenaKind.DockingBay;
        var arenaMode = arenaSetup?.Rules ?? DeathmatchMode.FragLimit;
        int coopMission = (setup as MatchStart.Campaign)?.Mission ?? 0;
        CoopMission = coopMission;
        IsHubwerk = mode == Mode.Coop && coopMission == CoopCampaigns.Hubwerk;
        IsShadowProtocol = mode == Mode.Coop && coopMission == CoopCampaigns.ShadowProtocol;
        IsDunkelzone = mode == Mode.Coop && coopMission == CoopCampaigns.Dunkelzone;
        IsDoppelCore = mode == Mode.Coop && coopMission == CoopCampaigns.Doppelkern;
        IsLeviathan = mode == Mode.Coop && coopMission == CoopCampaigns.Leviathan;
        Level = new Level(mode, arena, IsHubwerk, IsShadowProtocol, IsDunkelzone, IsDoppelCore, IsLeviathan);
        ventParticleTimers = new float[Level.Vents.Length];
        ventSoundCycles = new int[Level.Vents.Length];
        reactorCycles = Level.ReactorPulses.Select(reactor => new ReactorCycle(reactor)).ToArray();
        Array.Fill(ventSoundCycles, -1);
        ArenaMode = mode == Mode.Arena ? arenaMode : DeathmatchMode.FragLimit;
        Sector = 0;
        finalCoopSector = mode == Mode.Coop ? Level.Zones.Length - 1 : 0;
        if (mode == Mode.Coop)
            Level.OpenThrough(IsLeviathan ? 1 : Sector);
        navigation = new Navigation(Level);
        int count = arenaSetup?.FighterCount ?? setup.HumanCount;
        for (int slot = 0; slot < count; slot++)
        {
            int team = arenaSetup?.TeamFor(slot) ?? 0;
            Players.Add(new Fighter(slot, slot >= setup.HumanCount, InitialSpawn(slot, team)) { Team = team });
        }

        if (setup is MatchStart.Horde horde)
            SetupHorde(horde.Bots, horde.Front);

        if (Level.ArenaMap is { } map)
        {
            HillPosition = map.ControlPoints[0];
            if (arenaMode is DeathmatchMode.Juggernaut or DeathmatchMode.JuggernautDrop)
                Pickups.Add(new Pickup(map.ControlPoints[0], WeaponKind.LaserMinigun));
            if (arenaMode == DeathmatchMode.SwitchRaid)
            {
                RaidSwitchPosition = ArenaLayout.RaidSwitch(arena)!.Value;
                for (int i = 1; i <= 2; i++)
                    Pickups.Add(new Pickup(map.LeftStarts[i] - new Vector2(60, 0), WeaponKind.LaserMinigun)
                    {
                        Team = DeathmatchRules.Defenders,
                        Permanent = true
                    });
            }

            foreach (Vector2 at in map.Upgrades)
                Pickups.Add(new Pickup(at, null) { UpgradeOnly = true, Permanent = true });
            for (int i = 0; i < Shields.All.Count; i++)
                Pickups.Add(new Pickup(map.Shields[i], null) { Shield = Shields.All[i], Permanent = true });
        }

        foreach (var loot in Level.Loot)
            Pickups.Add(new Pickup(loot.Position, loot.Weapon) { Permanent = mode == Mode.Arena });
        if (IsHubwerk)
        {
            Pickups.Add(new Pickup(new Vector2(1060, 380), null));
            Pickups.Add(new Pickup(new Vector2(1735, 380), null));
        }
        else if (IsDoppelCore)
        {
            foreach (Vector2 at in DoppelCoreLayout.Medkits)
                Pickups.Add(new Pickup(at, null));
            Pickups.Add(new Pickup(new Vector2(473, 221), null) { UpgradeOnly = true });
            Pickups.Add(new Pickup(new Vector2(545, 221), null));
        }
        else if (mode == Mode.Coop && !IsDunkelzone && !IsLeviathan)
        {
            Pickups.Add(new Pickup(new Vector2(1948, 630), null));
            Pickups.Add(new Pickup(new Vector2(3150, 630), null));
            Pickups.Add(new Pickup(new Vector2(4728, 630), null));
        }

        bool fixedCamera = mode != Mode.Coop;
        Camera.Reset(Players, fixedCamera, fixedCamera ? Level.Floor : null);
        Notify(mode switch
        {
            Mode.Coop => CoopCampaigns.Title(coopMission),
            Mode.Horde => HordeLayout.Title,
            _ => DeathmatchRules.Name(arenaMode)
        }, 2.6f);
    }

    public void Update(float dt, ReadOnlySpan<Controls> controls)
    {
        Fx.Update(dt);
        if (Result != Result.Playing)
            return;

        Time += dt;
        UpdateBossDefeatSequence(dt);
        Level.UpdateGates(dt);
        Level.UpdateBarriers(Time, dt, Players, Aliens);
        UpdateEnvironment(dt);
        if (Level.Mode == Mode.Arena && ArenaMode is DeathmatchMode.TimeLimit or DeathmatchMode.TeamDeathmatch)
            RoundTimeRemaining = Math.Max(0, RoundTimeRemaining - dt);
        if (Level.Mode == Mode.Arena && ArenaMode == DeathmatchMode.SwitchRaid)
        {
            RoundTimeRemaining = Math.Max(0, RoundTimeRemaining - dt);
            if (RoundTimeRemaining == 0)
            {
                CheckDeathmatchEnd();
                return;
            }
            RaidSwitchCooldown = Math.Max(0, RaidSwitchCooldown - dt);
        }
        if (Level.Mode == Mode.Arena && ArenaMode is DeathmatchMode.KingOfHill or DeathmatchMode.Juggernaut or
            DeathmatchMode.JuggernautDrop)
            RoundTimeRemaining = Math.Max(0, RoundTimeRemaining - dt);
        MessageTime = Math.Max(0, MessageTime - dt);
        Camera.AtLimit = false;
        float zoom = 0;
        foreach (var player in Players)
        {
            var input = player.Bot ? (Level.Mode == Mode.Horde ? ThinkHorde(player) : Think(player)) : controls[player.Slot];
            if (Math.Abs(input.Zoom) > Math.Abs(zoom))
                zoom = input.Zoom;
            UpdateFighter(player, input, dt);
        }
        if (Level.Mode == Mode.Coop)
        {
            Camera.Follow(Players, zoom, dt);
            UpdateArrivals(dt);
            if (IsHubwerk)
                UpdateHubwerk(dt);
            else if (IsDunkelzone)
                UpdateDunkelzone(dt);
            else if (IsDoppelCore)
                UpdateDoppelCore(dt);
            else if (IsLeviathan)
                UpdateLeviathan(dt);
            else
                UpdateSector(dt);
        }
        else if (Level.Mode == Mode.Horde)
            UpdateArrivals(dt);
        if (Level.FightsAliens)
        {
            foreach (var alien in Aliens)
                UpdateAlien(alien, dt);
            UpdateRevives(dt);
        }
        if (Level.Mode == Mode.Arena)
            UpdateArenaObjectives(dt);

        UpdateShots(dt);
        UpdateHazards(dt);
        UpdateAcidSplashes(dt);
        UpdatePickups(dt);
        if (Result == Result.Playing && Level.Mode == Mode.Arena)
            CheckDeathmatchEnd();
        if (Level.FightsAliens && Players.All(player => !player.Alive))
            Result = Result.Lost;
        else if (Level.Mode == Mode.Horde && Result == Result.Playing)
            UpdateHorde(dt);
    }

    private void UpdateEnvironment(float dt)
    {
        Level.UpdateWind(Time);
        if (Level.Vents.Length != 0)
            UpdateVents(dt);

        for (int i = 0; i < reactorCycles.Length; i++)
            UpdateReactor(Level.ReactorPulses[i], reactorCycles[i]);
    }

    private void UpdateVents(float dt)
    {
        foreach (var particle in VentParticles)
            particle.Update(Level.WindDirection, dt);
        VentParticles.RemoveAll(particle => particle.Expired);

        for (int i = 0; i < Level.Vents.Length; i++)
        {
            EnvironmentVent vent = Level.Vents[i];
            float phase = vent.PhaseAt(Time);
            bool venting = vent.Venting(phase);
            int cycle = (int)((Time + vent.Phase) / vent.Period);
            if (venting)
            {
                ventParticleTimers[i] -= dt;
                if (ventParticleTimers[i] <= 0)
                {
                    VentParticles.Add(new VentParticle(vent, ventRandom));
                    ventParticleTimers[i] = Math.Max(0, ventParticleTimers[i] + .075f);
                }
            }
            else
                ventParticleTimers[i] = 0;

            if (venting && ventSoundCycles[i] != cycle)
            {
                ventSoundCycles[i] = cycle;
                Fx.Sound(vent.Kind == VentKind.Steam ? Cue.SteamVent : Cue.ToxicVent, vent.Position);
            }
            if (vent.Warning(phase) && (int)((phase - vent.WarningStart) * 3) !=
                (int)((phase - vent.WarningStart - dt) * 3))
                Fx.Light(vent.Position, vent.Kind == VentKind.Steam ? new Color(113, 204, 255) : new Color(121, 255, 101), 64, .18f);
        }

        foreach (var player in Players)
        {
            ref float cooldown = ref ventHitCooldowns[player.Slot];
            cooldown = Math.Max(0, cooldown - dt);
            if (cooldown > 0 || !player.Alive || player.SpawnSafeTime > 0 || player.Invulnerable > 0)
                continue;

            foreach (var particle in VentParticles)
            {
                if (!particle.Exposes(player.Position))
                    continue;

                cooldown = .72f;
                Damage(player, 7, null);
                Fx.Light(player.Position, new Color(137, 239, 112), 54, .12f);
                break;
            }
        }
    }

    public (ReactorStage Stage, float Progress) ReactorVisual(int index) => reactorCycles[index].Visual(Time);

    private void UpdateReactor(ReactorPulse reactor, ReactorCycle cycle)
    {
        cycle.Advance(Time);
        var (stage, _) = cycle.Visual(Time);
        if (stage == ReactorStage.Charging && !cycle.ChargeAnnounced)
        {
            cycle.ChargeAnnounced = true;
            Fx.Sound(Cue.ReactorCharge, reactor.Position);
        }
        if (stage != ReactorStage.Armed)
            return;

        if (cycle.TimedOut(Time))
        {
            cycle.Discharge(Time);
            Fx.Sound(Cue.ReactorDischarge, reactor.Position);
            Fx.Arcs.Add(new Arc(reactor.Position, reactor.Position, new Color(142, 194, 255),
                ReactorPulse.EmitterHeight, 475, .48f, ArcStyle.SkyDischarge));
            return;
        }

        if (cycle.CanStrike(Time))
        {
            float reach = reactor.Radius * 1.08f;
            Fighter? target = Players.Where(player => player.Alive && player.Invulnerable <= 0 &&
                    player.SpawnSafeTime <= 0 && Vector2.DistanceSquared(player.Position, reactor.Position) < reach * reach)
                .MinBy(player => Vector2.DistanceSquared(player.Position, reactor.Position));
            if (target is not null)
            {
                cycle.Discharge(Time);
                Damage(target, 24, null);
                Fx.Sound(Cue.ReactorZap, reactor.Position);
                Fx.Arcs.Add(new Arc(reactor.Position, target.Position, new Color(143, 198, 255),
                    ReactorPulse.EmitterHeight, 44, .20f, ArcStyle.TeslaStrike));
                Fx.Spray(target.Position, new Color(154, 209, 255), 12, 132, ParticleKind.Spark);
                return;
            }
        }

        if (cycle.EmitLocalArc(Time))
        {
            Vector2 first = Geometry.Direction(random.NextSingle() * MathHelper.TwoPi) * (12 + random.NextSingle() * 15);
            Vector2 second = Geometry.Direction(random.NextSingle() * MathHelper.TwoPi) * (22 + random.NextSingle() * 23);
            Fx.Arcs.Add(new Arc(reactor.Position + first, reactor.Position + second,
                new Color(153, 183, 255), 64, ReactorPulse.EmitterHeight, .13f));
        }
    }

    private void UpdateFighter(Fighter fighter, Controls input, float dt)
    {
        fighter.HitFlash = Math.Max(0, fighter.HitFlash - dt);
        fighter.Invulnerable = Math.Max(0, fighter.Invulnerable - dt);
        fighter.SpawnSafeTime = Math.Max(0, fighter.SpawnSafeTime - dt);
        fighter.Cooldown = Math.Max(0, fighter.Cooldown - dt);
        fighter.Recoil = Math.Max(0, fighter.Recoil - dt * 7.5f);
        fighter.PingTime = Math.Max(0, fighter.PingTime - dt);
        fighter.ShieldTime = Math.Max(0, fighter.ShieldTime - dt);
        fighter.ShieldFlash = Math.Max(0, fighter.ShieldFlash - dt);
        if (fighter.ShieldTime <= 0)
            ClearShield(fighter);
        if (!fighter.Alive)
        {
            bool canRespawn = ArenaMode != DeathmatchMode.Elimination;
            if (Level.Mode == Mode.Arena && canRespawn &&
                (fighter.Respawn -= dt) <= 0)
            {
                fighter.Position = DeathmatchRules.IsTeamMode(ArenaMode)
                    ? TeamSpawn(fighter.Team, Players.Count(player => player.Team == fighter.Team && player.Slot < fighter.Slot))
                    : Level.Spawns.MaxBy(spawn => Players.Where(rival => rival.Alive)
                        .Select(rival => Vector2.DistanceSquared(spawn, rival.Position)).DefaultIfEmpty(float.MaxValue).Min());
                Restore(fighter, 100, invulnerability: 1, spawnSafeTime: 1);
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
        else if (input.Move.LengthSquared() > .1f && !input.MouseAim && !input.Fire)
            fighter.Aim = Vector2.Normalize(input.Move);
        float speed = fighter.Bot ? 218 * fighter.BotProfile!.SpeedMultiplier : 256;
        if (fighter.Juggernaut)
            speed *= .78f;
        Vector2 step = Geometry.Limit(input.Move) * (speed * dt);
        var desired = fighter.Position + step;
        if (Level.Mode == Mode.Coop)
            desired = Camera.Constrain(fighter, desired, Players);
        Vector2 old = fighter.Position;
        fighter.Position = Level.Move(old, desired - old, fighter.Radius);
        fighter.Walk += Vector2.Distance(old, fighter.Position) * .13f;
        if (input.Interact && RaidSwitchReadyFor(fighter))
        {
            fighter.Points++;
            RaidSwitchCooldown = RaidSwitchReset;
            Color signal = Fighter.TeamColorFor(DeathmatchRules.Raiders);
            Fx.Light(RaidSwitchPosition, signal, 155, .52f, true);
            Fx.Spray(RaidSwitchPosition, signal, 18, 123, ParticleKind.Spark);
            Fx.Sound(Cue.Pickup, RaidSwitchPosition);
        }
        if (input.Fire && fighter.Cooldown <= 0 && fighter.SpawnSafeTime <= 0)
            Fire(fighter, fighter.Weapon, fighter.Position, fighter.Aim);
    }

    public bool AtRaidSwitch(Fighter fighter) => fighter.Alive && fighter.Team == DeathmatchRules.Raiders &&
        Vector2.DistanceSquared(fighter.Position, RaidSwitchPosition) <= RaidSwitchRadius * RaidSwitchRadius &&
        Level.Visible(fighter.Position, RaidSwitchPosition);

    private bool RaidSwitchReadyFor(Fighter fighter) => Level.Mode == Mode.Arena &&
        ArenaMode == DeathmatchMode.SwitchRaid && RoundTimeRemaining > 0 && RaidSwitchCooldown <= 0 &&
        fighter.SpawnSafeTime <= 0 && AtRaidSwitch(fighter);

    private Vector2 TeamSpawn(int team, int ordinal) => Level.TeamSpawn(team,
        ArenaMode == DeathmatchMode.SwitchRaid && team == DeathmatchRules.Defenders ? ordinal + 1 : ordinal);

    private Vector2 InitialSpawn(int slot, int team)
    {
        if (Level.Mode == Mode.Horde)
            return Level.Spawns[slot];
        if (IsHubwerk || IsDunkelzone || IsDoppelCore || IsLeviathan)
            return Level.Spawns[slot];
        if (Level.Mode == Mode.Coop)
        {
            Vector2 start = Level.Zones[Sector].Rally + new Vector2(-142, (slot % 4 - 1.5f) * 58);
            return FindFreeNear(start);
        }
        return DeathmatchRules.IsTeamMode(ArenaMode)
            ? TeamSpawn(team, Players.Count(player => player.Team == team))
            : Level.Spawns[Math.Min(slot, Level.Spawns.Length - 1)];
    }

    private Vector2 FindFreeNear(Vector2 origin)
    {
        if (Level.Free(origin, 22))
            return origin;
        for (int ring = 1; ring <= 10; ring++)
        {
            float radius = ring * 24;
            for (int i = 0; i < 16; i++)
            {
                Vector2 candidate = origin + Geometry.Direction(i * MathHelper.TwoPi / 16) * radius;
                if (Level.Free(candidate, 22))
                    return candidate;
            }
        }
        return Vector2.Clamp(origin, new Vector2(Level.Floor.Left + 32, Level.Floor.Top + 32),
            new Vector2(Level.Floor.Right - 32, Level.Floor.Bottom - 32));
    }

    private void UpdateArenaObjectives(float dt)
    {
        if (ArenaMode == DeathmatchMode.KingOfHill)
        {
            var points = Level.ArenaMap!.ControlPoints;
            int pointIndex = (int)(Time / 36) % points.Length;
            if (pointIndex != hillIndex)
            {
                hillIndex = pointIndex;
                HillOwner = -1;
                HillCapturingTeam = -1;
                HillCaptureProgress = 0;
                HillHeld = false;
                HillContested = false;
                hillPointTimer = 0;
            }
            HillPosition = points[pointIndex];
            var occupants = Players.Where(player => player.Alive &&
                Vector2.DistanceSquared(player.Position, HillPosition) <= HillControlRadius * HillControlRadius).ToArray();
            bool team0 = occupants.Any(player => player.Team == 0);
            bool team1 = occupants.Any(player => player.Team == 1);
            HillContested = team0 && team1;
            HillHeld = !HillContested && (team0 || team1);
            if (!HillHeld)
            {
                hillPointTimer = 0;
                if (!HillContested && HillOwner < 0)
                {
                    HillCapturingTeam = -1;
                    HillCaptureProgress = 0;
                }
            }
            else
            {
                int presentTeam = team0 ? 0 : 1;
                if (HillOwner != presentTeam)
                {
                    hillPointTimer = 0;
                    if (HillCapturingTeam != presentTeam)
                    {
                        HillCapturingTeam = presentTeam;
                        HillCaptureProgress = 0;
                    }
                    HillCaptureProgress = Math.Min(1, HillCaptureProgress + dt / HillCaptureDuration);
                    if (HillCaptureProgress >= 1)
                    {
                        HillOwner = presentTeam;
                        HillCapturingTeam = -1;
                    }
                }
                else
                {
                    HillCapturingTeam = -1;
                    HillCaptureProgress = 1;
                hillPointTimer += dt;
                while (hillPointTimer >= 1)
                {
                    hillPointTimer -= 1;
                    occupants.Where(player => player.Team == HillOwner)
                        .MinBy(player => Vector2.DistanceSquared(player.Position, HillPosition))!.Points++;
                }
                }
            }
        }

        if (ArenaMode is DeathmatchMode.Juggernaut or DeathmatchMode.JuggernautDrop)
        {
            var juggernaut = Players.FirstOrDefault(player => player.Juggernaut && player.Alive);
            if (juggernaut is not null)
            {
                juggernautPointTimer += dt;
                while (juggernautPointTimer >= 5)
                {
                    juggernautPointTimer -= 5;
                    juggernaut.Points++;
                }
            }
        }

    }

    private void SetJuggernaut(Fighter fighter)
    {
        foreach (var player in Players)
            player.Juggernaut = false;
        fighter.Juggernaut = true;
        fighter.MaxHealth = 300;
        fighter.Health = fighter.MaxHealth;
        fighter.Weapon = WeaponKind.LaserMinigun;
        fighter.Invulnerable = 1;
        ClearShield(fighter);
        fighter.Shield = ShieldKind.Buffer;
        fighter.ShieldTime = 1.65f;
        fighter.ShieldHealth = 58;
        fighter.ShieldFlash = .32f;
        Notify($"{fighter.Name} IST JUGGERNAUT", 2.4f);
        Fx.Light(fighter.Position, new Color(255, 190, 74), 220, .46f, true);
    }

    private Controls Think(Fighter fighter)
    {
        if (!fighter.Alive)
            return default;
        bool switchRaid = ArenaMode == DeathmatchMode.SwitchRaid;
        bool raider = switchRaid && fighter.Team == DeathmatchRules.Raiders;
        bool needsMinigun = switchRaid && !raider && fighter.Weapon != WeaponKind.LaserMinigun ||
            ArenaMode == DeathmatchMode.JuggernautDrop && !fighter.Juggernaut;
        Pickup? looseMinigun = needsMinigun
            ? Pickups.Where(item => item.Wait <= 0 && item.Weapon == WeaponKind.LaserMinigun && CanTakePickup(fighter, item))
                .MinBy(item => Vector2.DistanceSquared(fighter.Position, item.Position))
            : null;
        var rival = Players.Where(other => IsOpponent(fighter, other) && other.Alive)
            .MinBy(other => Vector2.DistanceSquared(fighter.Position, other.Position));
        if (rival is null)
        {
            if (raider)
                return new Controls(navigation.Toward(fighter.Position, RaidSwitchPosition, 30), fighter.Aim,
                    false, 0, false, Interact: true);
            if (looseMinigun is null)
                return default;
            Vector2 pickupMove = navigation.Toward(fighter.Position, looseMinigun.Position,
                100 + Pickups.IndexOf(looseMinigun));
            return new Controls(pickupMove, fighter.Aim, false, 0, false);
        }
        var profile = fighter.BotProfile!;
        Vector2 offset = rival.Position - fighter.Position;
        float distance = offset.Length();
        Vector2 facing = Geometry.Unit(offset);
        var weapon = Weapons.Get(fighter.Weapon);
        bool sees = distance < (fighter.Juggernaut ? 1500 : 630) &&
            Level.Visible(fighter.Position, rival.Position, weapon.Radius);
        Vector2 move = navigation.Toward(fighter.Position, rival.Position, rival.Slot);
        Vector2 movementTarget = rival.Position;
        int movementTargetId = rival.Slot;
        if (sees)
        {
            float weaponRange = fighter.Weapon is WeaponKind.Flame or WeaponKind.Scatter ? .68f : 1;
            float standOff = profile.PreferredDistance * weaponRange;
            Vector2 strafe = new(-facing.Y, facing.X);
            float approach = Math.Clamp((distance - standOff) / 150, -profile.RetreatStrength, 1);
            if (fighter.Health < profile.RetreatHealth && distance < standOff * 1.2f)
                approach = -profile.RetreatStrength;
            move = facing * approach +
                strafe * MathF.Sin(Time * profile.StrafeRate + fighter.Slot * 2) * profile.StrafeAmplitude;
        }

        if (ArenaMode == DeathmatchMode.KingOfHill &&
            Vector2.DistanceSquared(fighter.Position, HillPosition) > HillControlRadius * HillControlRadius)
        {
            move = navigation.Toward(fighter.Position, HillPosition, 20 + hillIndex);
            movementTarget = HillPosition;
            movementTargetId = 20 + hillIndex;
        }
        if (profile.PickupBias > 0 || fighter.Health < profile.PickupHealthThreshold)
        {
            var pickup = Pickups.Where(item => item.Wait <= 0 && CanTakePickup(fighter, item) &&
                    (item.Shield != ShieldKind.None ? fighter.ShieldTime <= 0 :
                    item.Weapon.HasValue ? profile.PickupBias > 0 && !(switchRaid && fighter.Weapon == WeaponKind.LaserMinigun) &&
                        (fighter.Weapon == WeaponKind.Pulse || profile.PickupBias >= 1) :
                        fighter.Health < profile.PickupHealthThreshold))
                .MinBy(item => Vector2.DistanceSquared(fighter.Position, item.Position) /
                    (item.Weapon.HasValue ? profile.PickupBias : 1));
            if (pickup is not null && Vector2.DistanceSquared(fighter.Position, pickup.Position) <
                profile.PickupRadius * profile.PickupRadius)
            {
                move = navigation.Toward(fighter.Position, pickup.Position, 10 + Pickups.IndexOf(pickup));
                movementTarget = pickup.Position;
                movementTargetId = 10 + Pickups.IndexOf(pickup);
            }
        }

        if (raider || switchRaid && Vector2.DistanceSquared(fighter.Position, RaidSwitchPosition) > 250 * 250)
        {
            movementTarget = RaidSwitchPosition;
            movementTargetId = 30;
            move = navigation.Toward(fighter.Position, movementTarget, movementTargetId);
        }

        // Defenders prioritize their supply and Juggernaut Drop bots race for the loose minigun.
        if (looseMinigun is not null)
        {
            move = navigation.Toward(fighter.Position, looseMinigun.Position,
                100 + Pickups.IndexOf(looseMinigun));
            movementTarget = looseMinigun.Position;
            movementTargetId = 100 + Pickups.IndexOf(looseMinigun);
        }

        if (move.LengthSquared() > .01f)
        {
            Vector2 lookAhead = Geometry.Unit(move) * 44;
            if (!Level.MovementPathClear(fighter.Position, fighter.Position + lookAhead, fighter.Radius))
                move = navigation.Toward(fighter.Position, movementTarget, movementTargetId);
        }

        float aimOffset = MathF.Sin(Time * 4.8f + fighter.Slot) * profile.AimError +
            MathF.Sin(Time * (2.1f + profile.StrafeRate) + fighter.Slot * 1.7f) * profile.AimError * .35f;
        var aim = Geometry.Direction(Geometry.Angle(facing) + aimOffset);
        bool fire = sees && distance < weapon.Speed * weapon.Life * .94f;
        return new Controls(move, aim, fire, 0, false, Interact: raider);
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

    private void Restore(Fighter fighter, float health, float invulnerability = 1.45f, float spawnSafeTime = 0)
    {
        fighter.Health = health;
        fighter.Revive = 0;
        fighter.Invulnerable = invulnerability;
        fighter.SpawnSafeTime = spawnSafeTime;
        Fx.Light(fighter.Position, fighter.Color, 116, .38f, true);
        Fx.Spray(fighter.Position, fighter.Color, 12, 126, ParticleKind.Glitter);
        Fx.Sound(Cue.Pickup, fighter.Position);
    }

    private void UpdateArrivals(float dt)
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
    }

    private void UpdateSector(float dt)
    {
        if (bossDefeatTime > 0)
            return;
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
                Notify(CurrentSectorName);
            }
            return;
        }

        if (Aliens.Count > 0 || Arrivals.Count > 0)
            return;
        if (Wave >= WaveCount)
        {
            SectorCleared = true;
            if (Sector >= finalCoopSector)
            {
                Result = Result.Cleared;
                return;
            }

            Level.OpenNextGate();
            foreach (var fighter in Players.Where(player => player.Alive))
                fighter.Health = Math.Min(fighter.MaxHealth, fighter.Health + 17);
            Notify("SCHLEUSE OFFEN  /  NACH RECHTS", 3);
            Fx.Sound(Cue.Gate);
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
            AlienKind finalBoss = IsShadowProtocol ? AlienKind.Titan : AlienKind.Warden;
            Arrivals.Add(new Arrival(zone.Rally + new Vector2(260, 0), finalBoss, 1.4f));
            Notify(IsShadowProtocol ? "TITAN  /  KERNWAECHTER" : "WARDEN  /  PANZERKONTAKT", 3.3f);
            Fx.Sound(Cue.Alarm);
            return;
        }

        int count = 5 + Sector * 2 + (Wave - 1) * 3 + (Players.Count - 1) * 2;
        for (int i = 0; i < count; i++)
        {
            AlienKind kind = i % 6 == 4 && (Wave > 1 || Sector > 0) ? AlienKind.Spitter :
                i % 5 == 2 ? AlienKind.Oculith : i % 3 == 1 ? AlienKind.Skitter : AlienKind.Drone;
            Schedule(zone, kind, .65f + i * .13f);
        }
        if (IsShadowProtocol && Sector == 1 && Wave == WaveCount)
        {
            Arrivals.Add(new Arrival(zone.Rally + new Vector2(230, 0), AlienKind.Sentinel, 1.55f));
            Notify("SENTINEL  /  QUARANTAE-OBERST", 3);
            Fx.Sound(Cue.Alarm);
            return;
        }
        if (Sector == 2 && Wave == WaveCount)
        {
            Arrivals.Add(new Arrival(zone.Rally + new Vector2(230, 0), AlienKind.Sentinel, 1.55f));
            Notify("SENTINEL  /  REAKTORWACHE", 3);
            Fx.Sound(Cue.Alarm);
            return;
        }
        Notify($"WELLE {Wave}  /  {CurrentSectorName}", 2.1f);
        Fx.Sound(Cue.Alarm);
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
            AlienKind.Oculith => 42,
            AlienKind.Sentinel => 345 + (Players.Count - 1) * 135,
            AlienKind.Titan => 465 + (Players.Count - 1) * 150,
            AlienKind.Riftweaver => 700 + (Players.Count - 1) * 205,
            AlienKind.Nebelrochen => 780 + (Players.Count - 1) * 225,
            AlienKind.Bastion => 1080 + (Players.Count - 1) * 270,
            AlienKind.Prism => 810 + (Players.Count - 1) * 220,
            AlienKind.Colossus => 2050 + (Players.Count - 1) * 875,
            _ => 840 + (Players.Count - 1) * 310
        };
        if (IsLeviathan && kind != AlienKind.Colossus)
            health *= 1.12f + leviathanDeck * .1f;
        if (Level.Mode == Mode.Horde)
            health *= 1 + .055f * Math.Clamp(Wave - 1, 0, 25);
        var alien = new Alien(kind, at, health);
        alien.Cooldown = alien.IsBoss ? 2.1f : 1f;
        if (kind == AlienKind.Prism)
            alien.Cooldown = 1.22f;
        if (kind == AlienKind.Colossus)
            alien.Cooldown = 1.15f;
        if (kind is AlienKind.Riftweaver or AlienKind.Nebelrochen)
            alien.Cooldown = 2.45f;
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
        if (alien.Kind == AlienKind.Colossus)
        {
            UpdateColossus(alien, target, distance, dt);
            UpdateAlienMotion(alien, previousPosition, dt);
            return;
        }
        if (alien.Kind is AlienKind.Bastion or AlienKind.Prism)
        {
            UpdateCoreBoss(alien, target, distance, dt);
            UpdateAlienMotion(alien, previousPosition, dt);
            return;
        }
        if (alien.Kind == AlienKind.Titan)
        {
            if (IsDunkelzone)
                UpdateRelayGuardian(alien, target, distance, dt);
            else
                UpdateTitan(alien, target, distance, dt);
            UpdateAlienMotion(alien, previousPosition, dt);
            return;
        }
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
        if (alien.Kind is AlienKind.Riftweaver or AlienKind.Nebelrochen)
        {
            UpdateNewBoss(alien, target, distance, dt);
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
        float speed = alien.Kind == AlienKind.Skitter ? 164 : alien.Kind == AlienKind.Oculith ? 138 : ranged ? 96 : 111;
        if (Level.Mode == Mode.Horde)
            speed *= 1 + .018f * Math.Clamp(Wave - 1, 0, 18);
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
            Damage(target, alien.Kind == AlienKind.Drone ? 19 : alien.Kind == AlienKind.Oculith ? 17 : 14, null);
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
            AlienKind.Titan => 115,
            AlienKind.Bastion => 112,
            AlienKind.Prism => 96,
            AlienKind.Colossus => 77,
            AlienKind.Oculith => 138,
            AlienKind.Riftweaver => 106,
            AlienKind.Nebelrochen => 96,
            _ => 111
        };
        float moving = Math.Clamp(speed / cruiseSpeed, 0, 1);
        alien.MoveBlend = MathHelper.Lerp(alien.MoveBlend, moving, Math.Clamp(dt * 9, 0, 1));
    }

    private void UpdateNewBoss(Alien boss, Fighter target, float distance, float dt)
    {
        bool ray = boss.Kind == AlienKind.Nebelrochen;
        bool enraged = boss.Health < boss.MaxHealth * (ray ? .4f : .45f);
        if (boss.Telegraph > 0)
        {
            boss.Telegraph = Math.Max(0, boss.Telegraph - dt);
            if (boss.Telegraph <= 0)
            {
                bool radial = ray ? boss.Pattern % 2 == 0 : boss.Pattern % 2 != 0;
                if (radial)
                {
                    int count = ray ? (enraged ? 18 : 14) : (enraged ? 16 : 12);
                    float offset = Geometry.Angle(boss.AttackDirection);
                    for (int i = 0; i < count; i++)
                        BossShot(boss, offset + i * MathHelper.TwoPi / count, ray ? 1.02f : .9f);
                }
                else
                {
                    int half = ray ? (enraged ? 7 : 5) : (enraged ? 5 : 4);
                    float spread = ray ? .092f : .12f;
                    for (int i = -half; i <= half; i++)
                        BossShot(boss, Geometry.Angle(boss.AttackDirection) + i * spread,
                            ray ? 1.25f : 1.42f);
                }
                boss.Pattern++;
                boss.AttackMotion = 1;
                boss.Cooldown = enraged ? (ray ? 1.05f : .9f) : (ray ? 1.55f : 1.35f);
                Fx.Light(boss.Position, boss.Color, ray ? 210 : 176, .4f, true);
                Fx.Sound(ray ? Cue.Blast : Cue.Scatter, boss.Position);
            }
        }
        else if (boss.Cooldown <= 0 && distance < (ray ? 740 : 560) &&
            Level.Visible(boss.Position, target.Position, Weapons.Get(WeaponKind.Spore).Radius))
        {
            boss.AttackDirection = boss.Aim;
            boss.Telegraph = ray ? (enraged ? .82f : 1.02f) : (enraged ? .5f : .68f);
            boss.AttackMotion = .7f;
            Fx.Sound(Cue.Alarm, boss.Position);
        }
        else if (distance > (ray ? 190 : 155))
        {
            Vector2 direction = navigation.Toward(boss.Position, target.Position, target.Slot);
            float speed = ray ? (enraged ? 125 : 94) : (enraged ? 136 : 104);
            boss.Position = Level.Move(boss.Position, direction * (speed * dt), boss.Radius);
        }

        if (distance < boss.Radius + target.Radius + 7)
            Damage(target, ray ? 26 : 23, null);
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
                Fx.Sound(Cue.Blast, boss.Position);
            }
        }
        else if (boss.Cooldown <= 0)
        {
            boss.Telegraph = enraged ? .54f : .78f;
            boss.AttackDirection = boss.Aim;
            boss.AttackMotion = .65f;
            Fx.Sound(Cue.Alarm, boss.Position);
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
                Fx.Sound(Cue.Scatter, sentinel.Position);
            }
        }
        else if (distance < 510 && sentinel.Cooldown <= 0 && Level.Visible(sentinel.Position, target.Position, 8))
        {
            sentinel.Telegraph = .69f;
            sentinel.AttackDirection = sentinel.Aim;
            sentinel.AttackMotion = .65f;
            Fx.Sound(Cue.Alarm, sentinel.Position);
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
        var muzzle = MuzzleLocator?.Invoke(fighter, Time, Camera) ?? from + WeaponRig.MuzzleScreenOffset(aim);
        for (int i = 0; i < weapon.Pellets; i++)
        {
            float spread = kind == WeaponKind.Flame || weapon.Pellets == 1
                ? random.NextSingle() - .5f
                : i / (weapon.Pellets - 1f) - .5f;
            var direction = Geometry.Direction(Geometry.Angle(aim) + spread * weapon.Spread);
            float speed = kind == WeaponKind.Flame ? .67f + random.NextSingle() * .43f : 1;
            AddShot(fighter, kind, muzzle, direction, speed, fighter.Bot ? .8f : 1, upgradeLevel);
        }
        Fx.Spray(muzzle, weapon.Color, kind == WeaponKind.Flame ? 1 : kind == WeaponKind.LaserMinigun ? 2 : 5,
            kind == WeaponKind.Flame ? 34 : 104,
            kind == WeaponKind.Flame ? ParticleKind.Flame : ParticleKind.Spark, bias: aim * 65);
        if (kind != WeaponKind.Flame)
            Fx.Light(muzzle, weapon.Color, kind is WeaponKind.Rail or WeaponKind.LaserMinigun ? 130 : 83);
        Fx.Sound(kind switch
        {
            WeaponKind.Burst => Cue.Burst,
            WeaponKind.Grenade => Cue.Grenade,
            WeaponKind.Scatter => Cue.Scatter,
            WeaponKind.Rocket => Cue.Rocket,
            WeaponKind.Rail => Cue.Rail,
            WeaponKind.Arc => Cue.Arc,
            WeaponKind.Flame => Cue.Flamethrower,
            WeaponKind.Spore => Cue.Spore,
            WeaponKind.LaserMinigun => Cue.LaserMinigun,
            _ => Cue.Pulse
        }, muzzle);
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
            if (shot.Owner is null && (IsDunkelzone && Boss is { Alive: false } || IsDoppelCore && CoreFightWon))
            {
                Shots.RemoveAt(i);
                continue;
            }
            if (shot.Fresh)
            {
                shot.Fresh = false;
                continue;
            }
            shot.Life -= dt;
            bool spent = shot.Life <= 0;
            bool grenade = shot.Kind == WeaponKind.Grenade;
            bool groundedAtEnd = false;
            bool blocked = false;
            float flightTime = dt;
            float startAltitude = shot.Altitude;
            float startVerticalVelocity = shot.VerticalVelocity;
            const float gravity = 720;
            if (grenade && !shot.Grounded)
            {
                float landingTime = (startVerticalVelocity + MathF.Sqrt(startVerticalVelocity * startVerticalVelocity +
                    2 * gravity * startAltitude)) / gravity;
                if (landingTime <= dt)
                {
                    flightTime = Math.Max(0, landingTime);
                    groundedAtEnd = true;
                }
            }
            var step = shot.Velocity * (grenade && !shot.Grounded ? flightTime : dt);
            int passes = Math.Max(1, (int)MathF.Ceiling(step.Length() / 9));
            for (int pass = 0; pass < passes && !spent; pass++)
            {
                var next = shot.Position + step / passes;
                float wallRadius = shot.Kind == WeaponKind.Flame ? 3 : shot.Radius;
                float sampleTime = flightTime * (pass + 1f) / passes;
                float altitude = grenade && !shot.Grounded
                    ? Math.Max(0, startAltitude + startVerticalVelocity * sampleTime - .5f * gravity * sampleTime * sampleTime)
                    : 0;
                if (!Level.ProjectileFree(next, wallRadius, altitude))
                {
                    if (grenade)
                    {
                        shot.Grounded = true;
                        shot.Altitude = shot.VerticalVelocity = 0;
                        shot.Velocity *= .28f;
                        blocked = true;
                    }
                    else
                    {
                        if (shot.Kind != WeaponKind.Rocket &&
                            Level.BarrierAt(next, wallRadius, altitude) is { Destructible: true } barrier)
                            DamageBarrier(barrier, next, shot.Damage);
                        spent = true;
                    }
                    break;
                }
                if (Level.BarrelAt(next, wallRadius, altitude) is HazardBarrel barrel)
                {
                    shot.Position = next;
                    if (grenade)
                    {
                        shot.Grounded = true;
                        shot.Altitude = shot.VerticalVelocity = 0;
                        shot.Velocity *= .24f;
                        blocked = true;
                    }
                    else
                    {
                        DamageBarrel(barrel, shot.Damage, shot.Kind, shot.Owner);
                        spent = true;
                    }
                    break;
                }
                if ((Level.Mode == Mode.Arena || shot.Owner is null && Level.FightsAliens) &&
                    TryShieldProjectile(shot, shot.Position, next, altitude))
                {
                    spent = shot.Life <= 0;
                    if (grenade && !shot.Grounded)
                    {
                        shot.Altitude = altitude;
                        shot.VerticalVelocity = startVerticalVelocity - gravity * sampleTime;
                    }
                    blocked = true;
                    break;
                }
                shot.Position = next;
                if (shot.Kind is WeaponKind.Flame or WeaponKind.Rocket)
                    IgniteGasAt(shot.Position);

                if (grenade)
                    continue;
                var current = shot.Owner is not null && Level.FightsAliens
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

            if (grenade && !blocked && !shot.Grounded)
            {
                shot.Altitude = Math.Max(0, startAltitude + startVerticalVelocity * flightTime -
                    .5f * gravity * flightTime * flightTime);
                shot.VerticalVelocity = startVerticalVelocity - gravity * flightTime;
                if (groundedAtEnd)
                {
                    shot.Grounded = true;
                    shot.Altitude = 0;
                    shot.VerticalVelocity = 0;
                    shot.Velocity *= .32f;
                }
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
            else if (shot.Kind == WeaponKind.Grenade)
            {
                shot.TrailTimer -= dt;
                if (shot.TrailTimer <= 0 && !shot.Grounded)
                {
                    shot.TrailTimer = .11f;
                    Fx.Spray(Camera.ProjectToGround(shot.Position, shot.Altitude),
                        new Color(125, 139, 143), 2, 15, ParticleKind.Smoke);
                }
            }
            if (!spent)
                continue;
            Shots.RemoveAt(i);
            if (shot.Kind is WeaponKind.Rocket or WeaponKind.Grenade)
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
            if (target is Fighter fighter && !CanDamageFighter(shot.Owner, fighter))
                continue;
            float radius = shot.Radius + target.Radius;
            if (Vector2.DistanceSquared(shot.Position, target.Position) <= radius * radius)
                return target;
        }
        return null;
    }

    private bool CanDamageFighter(Fighter? owner, Fighter fighter) =>
        owner is null || (!Level.FightsAliens && IsOpponent(owner, fighter));

    private IEnumerable<Target> AttackTargets(Fighter? owner) => Level.FightsAliens && owner is not null
        ? Aliens : Players.Where(player => CanDamageFighter(owner, player));

    private bool IsOpponent(Fighter first, Fighter second)
    {
        if (first == second)
            return false;
        if (ArenaMode is DeathmatchMode.Juggernaut or DeathmatchMode.JuggernautDrop)
        {
            if (!Players.Any(player => player.Juggernaut))
                return true;
            return first.Juggernaut ? !second.Juggernaut : second.Juggernaut;
        }
        return !DeathmatchRules.IsTeamMode(ArenaMode) || first.Team != second.Team;
    }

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
            case DeathmatchMode.TeamDeathmatch:
            case DeathmatchMode.KingOfHill:
            case DeathmatchMode.SwitchRaid:
                if (RoundTimeRemaining <= 0)
                    FinishByPoints(teamMode: true);
                break;
            case DeathmatchMode.Juggernaut:
            case DeathmatchMode.JuggernautDrop:
                if (RoundTimeRemaining <= 0)
                    FinishByPoints(teamMode: false);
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
            var next = AttackTargets(shot.Owner).Where(target => target.Alive && !hit.Contains(target) &&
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
        DamageBarriersNear(shot.Position, shot.BlastRadius, shot.Damage);
        foreach (var barrel in Level.Barrels.ToArray())
        {
            float distance = Vector2.Distance(shot.Position, barrel.Position);
            if (barrel.Active && distance <= shot.BlastRadius + HazardBarrel.Radius &&
                Level.Visible(shot.Position, barrel.Position))
                DamageBarrel(barrel, shot.Damage * .8f, shot.Kind, shot.Owner);
        }
        IgniteGasAt(shot.Position, shot.BlastRadius);
        foreach (var target in AttackTargets(shot.Owner).ToArray())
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
        Fx.Sound(Cue.Blast, shot.Position);
    }

    private void DamageBarrel(HazardBarrel barrel, float damage, WeaponKind weapon, Fighter? owner)
    {
        if (!barrel.Active)
            return;
        barrel.Health = Math.Max(0, barrel.Health - damage);
        barrel.HitFlash = .12f;
        Fx.Spray(barrel.Position, BarrelColor(barrel.Kind), 5, 78, ParticleKind.Spark);
        Fx.Light(barrel.Position, BarrelColor(barrel.Kind), 48, .08f);
        if (barrel.Health > 0)
            return;

        Level.RemoveBarrel(barrel);
        switch (barrel.Kind)
        {
            case BarrelKind.Explosive:
                BarrelBlast(barrel.Position, 160, 72, new Color(255, 137, 61), owner);
                break;
            case BarrelKind.Acid:
                LaunchAcidSplashes(barrel.Position);
                Fx.Spray(barrel.Position, new Color(184, 255, 132), 18, 110, ParticleKind.Spark);
                Fx.Sound(Cue.Impact, barrel.Position);
                break;
            case BarrelKind.Gas:
                var gas = new HazardField(HazardFieldKind.Gas, barrel.Position, 136, 6.5f);
                HazardFields.Add(gas);
                Fx.Spray(barrel.Position, new Color(180, 219, 124), 48, 92, ParticleKind.Smoke);
                Fx.Light(barrel.Position, new Color(187, 232, 111), 116, .35f, true);
                Fx.Sound(Cue.Alarm, barrel.Position);
                if (weapon is WeaponKind.Flame or WeaponKind.Rocket)
                    IgniteGas(gas);
                break;
        }
    }

    private void LaunchAcidSplashes(Vector2 origin)
    {
        const int count = 6;
        float rotation = random.NextSingle() * MathHelper.TwoPi;
        for (int i = 0; i < count; i++)
        {
            bool mainSplash = i == 0;
            float angle = rotation + i * 2.39996f + (random.NextSingle() - .5f) * .55f;
            float distance = mainSplash ? 6 + random.NextSingle() * 12 : 40 + random.NextSingle() * 48;
            Vector2 direction = Geometry.Direction(angle);
            Vector2 landing = origin;
            int steps = (int)MathF.Ceiling(distance / 6);
            for (int step = 1; step <= steps; step++)
            {
                Vector2 next = origin + direction * (distance * step / steps);
                if (!Level.Free(next, 4))
                    break;
                landing = next;
            }

            var puddle = new AcidPuddle(random.Next(AcidPuddle.VariantCount), angle,
                mainSplash ? 104 : 46 + random.NextSingle() * 22);
            float flightTime = mainSplash ? .25f : .31f + random.NextSingle() * .18f;
            float arcHeight = mainSplash ? 36 : 35 + random.NextSingle() * 38;
            float size = mainSplash ? 23 : 13 + random.NextSingle() * 7;
            AcidSplashes.Add(new AcidSplash(origin, landing, flightTime, arcHeight, size, puddle));
        }
    }

    private void UpdateAcidSplashes(float dt)
    {
        for (int i = AcidSplashes.Count - 1; i >= 0; i--)
        {
            AcidSplash splash = AcidSplashes[i];
            splash.Elapsed += dt;
            if (splash.Elapsed < splash.FlightTime)
                continue;

            AcidSplashes.RemoveAt(i);
            if (!Level.Free(splash.Landing, 4))
                continue;

            AcidPuddle puddle = splash.Puddle;
            HazardFields.Add(new HazardField(HazardFieldKind.Acid, splash.Landing,
                puddle.Radius * AcidPuddle.TextureExtent, AcidPuddle.Duration, puddle));
            Fx.Spray(splash.Landing, new Color(168, 249, 102), 3, 32, ParticleKind.AcidBubble);
        }
    }

    private void BarrelBlast(Vector2 at, float radius, float damage, Color color, Fighter? owner)
    {
        DamageBarriersNear(at, radius, damage);
        DamageHazardTargets(at, radius, damage, owner);
        foreach (var barrel in Level.Barrels.ToArray())
        {
            float distance = Vector2.Distance(at, barrel.Position);
            if (barrel.Active && distance <= radius && Level.Visible(at, barrel.Position))
                DamageBarrel(barrel, damage * .8f * (1 - distance / (radius * 1.5f)),
                    WeaponKind.Rocket, owner);
        }
        IgniteGasAt(at, radius);
        Fx.Spray(at, new Color(255, 225, 157), 37, 300);
        Fx.Spray(at, color, 29, 215, ParticleKind.Ember);
        Fx.Spray(at, new Color(93, 110, 119), 24, 84, ParticleKind.Smoke);
        Fx.Light(at, color, radius * 1.18f, .4f, true);
        Fx.Sound(Cue.Blast, at);
    }

    private void DamageBarriersNear(Vector2 origin, float radius, float damage)
    {
        foreach (var barrier in Level.Barriers)
        {
            if (!barrier.Destructible || barrier.Destroyed)
                continue;
            Rectangle bounds = barrier.Layout.Bounds;
            Vector2 nearest = Vector2.Clamp(origin, new Vector2(bounds.Left, bounds.Top),
                new Vector2(bounds.Right, bounds.Bottom));
            float distance = Vector2.Distance(nearest, origin);
            Vector2 beforeWall = nearest + Geometry.Unit(origin - nearest) * Math.Min(4, distance);
            if (distance < radius && Level.Visible(origin, beforeWall))
                DamageBarrier(barrier, nearest, damage * (1 - distance / (radius * 1.55f)));
        }
    }

    private void DamageBarrier(ArenaBarrier barrier, Vector2 impact, float damage)
    {
        Level.HitBarrier(barrier, damage);
        if (barrier.Destroyed)
        {
            Vector2 center = barrier.Layout.Bounds.Center.ToVector2();
            Fx.Spray(impact, new Color(255, 190, 105), 22, 185);
            Rectangle bounds = barrier.Layout.Bounds;
            for (int i = 0; i < 5; i++)
            {
                var at = new Vector2(MathHelper.Lerp(bounds.Left, bounds.Right, (i + .5f) / 5), center.Y);
                Fx.Spray(at, new Color(139, 102, 71), 7, 95, ParticleKind.Smoke);
            }
            Fx.Light(impact, new Color(255, 171, 83), 118, .24f, true);
            Fx.Sound(Cue.Blast, center);
        }
        else
        {
            Fx.Spray(impact, new Color(254, 192, 106), 5, 105);
            Fx.Sound(Cue.Impact, impact);
        }
    }

    private void DamageHazardTargets(Vector2 at, float radius, float damage, Fighter? owner)
    {
        // A triggered explosive barrel credits its attacker. Lingering fields are neutral.
        IEnumerable<Target> targets = owner is null && Level.FightsAliens
            ? Players.Cast<Target>().Concat(Aliens) : AttackTargets(owner);
        foreach (var target in targets.ToArray())
        {
            float distance = Math.Max(0, Vector2.Distance(at, target.Position) - target.Radius);
            if (target.Alive && distance <= radius && Level.Visible(at, target.Position))
                Damage(target, damage * (1 - distance / (radius * 1.55f)), owner);
        }
    }

    private void IgniteGasAt(Vector2 at, float extraRadius = 0)
    {
        foreach (var field in HazardFields)
            if (field.Kind == HazardFieldKind.Gas && !field.Ignited &&
                Vector2.DistanceSquared(at, field.Position) <= MathF.Pow(field.Radius + extraRadius, 2))
                IgniteGas(field);
    }

    private void IgniteGas(HazardField field)
    {
        if (field.Ignited)
            return;
        field.Ignited = true;
        field.Life = 2.8f;
        field.DamageTimer = 0;
        DamageHazardTargets(field.Position, field.Radius, 24, null);
        Fx.Spray(field.Position, new Color(255, 199, 81), 42, 230, ParticleKind.Ember);
        Fx.Spray(field.Position, new Color(255, 112, 51), 34, 155, ParticleKind.Flame);
        Fx.Light(field.Position, new Color(255, 127, 52), field.Radius * 1.3f, .45f, true);
        Fx.Sound(Cue.Blast, field.Position);
    }

    private void UpdateHazards(float dt)
    {
        foreach (var barrel in Level.Barrels)
            barrel.HitFlash = Math.Max(0, barrel.HitFlash - dt);
        for (int i = HazardFields.Count - 1; i >= 0; i--)
        {
            var field = HazardFields[i];
            field.Life -= dt;
            if (field.Life <= 0)
            {
                HazardFields.RemoveAt(i);
                continue;
            }
            if (field.Puddle is { } puddle)
            {
                UpdateAcidPuddle(field, puddle, dt);
                continue;
            }
            field.DamageTimer -= dt;
            if (!field.Ignited || field.DamageTimer > 0)
                continue;

            field.DamageTimer = .38f;
            DamageHazardTargets(field.Position, field.Radius, 13, null);
        }
    }

    private void UpdateAcidPuddle(HazardField field, AcidPuddle puddle, float dt)
    {
        float surfaceRadius = puddle.SurfaceRadius(field.Life);
        puddle.EmissionTimer -= dt;
        if (puddle.EmissionTimer <= 0)
        {
            puddle.EmissionTimer = .08f + random.NextSingle() * .05f;
            Fx.Spray(field.Position + puddle.SampleOffset(random, surfaceRadius), new Color(162, 245, 93),
                1, 13, ParticleKind.AcidBubble);

            if (field.Life > AcidPuddle.Duration - 2.1f && random.NextSingle() < .32f)
                Fx.Spray(field.Position + puddle.SampleOffset(random, surfaceRadius) * .8f, new Color(137, 220, 81),
                    1, 24, ParticleKind.AcidMist);
        }

        foreach (var player in Players)
            ApplyAcidContact(player, field.Position, puddle, surfaceRadius);
        // Damage can remove aliens from the list.
        for (int i = Aliens.Count - 1; i >= 0; i--)
            ApplyAcidContact(Aliens[i], field.Position, puddle, surfaceRadius);
    }

    private void ApplyAcidContact(Target target, Vector2 center, AcidPuddle puddle, float surfaceRadius)
    {
        if (!target.Alive || Time < target.NextAcidHit ||
            target is Fighter fighter && (fighter.SpawnSafeTime > 0 || fighter.Invulnerable > 0) ||
            !puddle.Contains(target.Position - center, surfaceRadius) || !Level.Visible(center, target.Position))
            return;

        target.NextAcidHit = Time + .25f;
        Fx.Spray(target.Position, new Color(183, 255, 111), 5, 37, ParticleKind.AcidBubble);
        Damage(target, 26, null, grantInvulnerability: false);
    }

    private static Color BarrelColor(BarrelKind kind) => kind switch
    {
        BarrelKind.Acid => new Color(139, 255, 77),
        BarrelKind.Gas => new Color(238, 208, 91),
        _ => new Color(255, 139, 61)
    };

    private void BeginBossDefeat(Alien boss)
    {
        float scale = boss.Kind == AlienKind.Colossus ? 2.5f : 1;
        bossDefeatTime = Math.Max(bossDefeatTime, scale > 1 ? 5.2f : 3.8f);
        bossBlasts.Add(new BossBlast(boss.Position, boss.Color, .42f, 0, scale));
        bool otherBossAlive = IsDoppelCore && (Aliens.Any(alien => alien.IsBoss && alien.Alive) || Arrivals.Count > 0);
        Notify(boss.Kind == AlienKind.Colossus ? "KOLOSS ZERSTOERT" :
            otherBossAlive ? "EIN BOSS BESIEGT / DER ANDERE DREHT AUF" :
            IsDoppelCore ? "BEIDE BOSSE BESIEGT" : "BOSS BESIEGT", bossDefeatTime);
        Fx.Spray(boss.Position, new Color(255, 246, 191), 68, 340 * scale);
        Fx.Spray(boss.Position, boss.Color, 50, 245 * scale, ParticleKind.Ember);
        Fx.Spray(boss.Position, new Color(104, 119, 133), 30, 94 * scale, ParticleKind.Smoke);
        Fx.Light(boss.Position, boss.Color, 520 * scale, .82f, true);
        Fx.Sound(Cue.Blast, boss.Position);
    }

    private void UpdateBossDefeatSequence(float dt)
    {
        bossDefeatTime = Math.Max(0, bossDefeatTime - dt);
        for (int i = bossBlasts.Count - 1; i >= 0; i--)
        {
            BossBlast blast = bossBlasts[i];
            if (blast.NextBurst > dt)
            {
                bossBlasts[i] = blast with { NextBurst = blast.NextBurst - dt };
                continue;
            }
            float angle = random.NextSingle() * MathHelper.TwoPi;
            Vector2 burst = blast.Position + Geometry.Direction(angle) * ((24 + random.NextSingle() * 62) * blast.Scale);
            Color flare = blast.Bursts % 2 == 0 ? blast.Color : new Color(255, 177, 82);
            Fx.Spray(burst, new Color(255, 239, 191), 23, 205);
            Fx.Spray(burst, flare, 20, 148, ParticleKind.Ember);
            Fx.Spray(burst, new Color(101, 114, 125), 12, 72, ParticleKind.Smoke);
            Fx.Light(burst, flare, 178 * blast.Scale, .2f, true);
            Fx.Sound(Cue.Impact, burst);
            if (blast.Bursts == (blast.Scale > 1 ? 8 : 4))
                bossBlasts.RemoveAt(i);
            else
                bossBlasts[i] = blast with { NextBurst = .48f, Bursts = blast.Bursts + 1 };
        }
    }

    private void Damage(Target target, float damage, Fighter? owner, bool grantInvulnerability = true)
    {
        if (!target.Alive || Result != Result.Playing || target is Fighter { Invulnerable: > 0 })
            return;
        if (target is Alien { Kind: AlienKind.Colossus, ColossusExposed: false })
            damage *= .58f;
        if (target is Fighter shielded && shielded.ShieldTime > 0)
        {
            if (shielded.Shield == ShieldKind.Buffer)
            {
                float absorbed = Math.Min(shielded.ShieldHealth, damage);
                DamageShield(shielded, absorbed);
                damage -= absorbed;
            }
            else if (shielded.Shield != ShieldKind.RotatingRing)
                DamageShield(shielded, damage);
        }
        if (damage <= 0)
        {
            Fx.Light(target.Position, target is Fighter protectedPlayer ? Shields.Color(protectedPlayer.Shield) : Color.White,
                40, .12f);
            return;
        }
        target.Health = Math.Max(0, target.Health - damage);
        target.HitFlash = .10f;
        var color = target is Fighter player ? player.Color : ((Alien)target).Color;
        Fx.Spray(target.Position, color, 5, 105);
        Fx.Light(target.Position, color, 62);
        if (target.Alive)
        {
            if (grantInvulnerability && target is Fighter hit)
                hit.Invulnerable = Level.Mode == Mode.Arena ? .09f : .53f;
            Fx.Sound(Cue.Impact, target.Position);
            return;
        }

        if (target is Alien alien)
        {
            if (alien.IsBoss)
                BeginBossDefeat(alien);
            else
            {
                Fx.Spray(target.Position, color, 24, 202);
                Fx.Light(target.Position, color, 132, .45f, true);
                Fx.Sound(Cue.Blast, target.Position);
            }
            Aliens.Remove(alien);
            Eliminations++;
            if (Level.Mode == Mode.Coop && Eliminations % 5 == 0 && Level.Free(alien.Position, 14))
            {
                bool shieldDrop = Level.Mode == Mode.Coop && random.NextSingle() < .35f &&
                    !Pickups.Any(pickup => pickup.Shield != ShieldKind.None);
                if (shieldDrop)
                {
                    ShieldKind shield = Shields.All[random.Next(Shields.All.Count)];
                    Pickups.Add(new Pickup(alien.Position, null, .35f) { Shield = shield });
                    Fx.Light(alien.Position, Shields.Color(shield), 112, .4f, true);
                }
                else
                    Pickups.Add(new Pickup(alien.Position, null, .35f) { UpgradeOnly = true });
            }
            return;
        }

        var defeated = (Fighter)target;
        defeated.SpawnSafeTime = 0;
        if (Level.FightsAliens)
        {
            Notify($"{defeated.Name}  /  WIEDERBELEBUNG NOETIG", 2.4f);
            return;
        }
        if (ArenaMode != DeathmatchMode.Elimination)
            defeated.Respawn = 1.8f;
        defeated.Weapon = WeaponKind.Pulse;
        if (owner is not null && IsOpponent(owner, defeated) && ArenaMode != DeathmatchMode.KingOfHill &&
            (ArenaMode != DeathmatchMode.SwitchRaid || owner.Team == DeathmatchRules.Defenders))
            owner.Points++;
        if (ArenaMode is DeathmatchMode.Juggernaut or DeathmatchMode.JuggernautDrop && defeated.Juggernaut)
        {
            if (ArenaMode == DeathmatchMode.JuggernautDrop)
                Pickups.Add(new Pickup(FindFreeNear(defeated.Position), WeaponKind.LaserMinigun));
            defeated.Juggernaut = false;
            defeated.MaxHealth = 100;
            if (ArenaMode == DeathmatchMode.Juggernaut)
            {
                Fighter? promoted = owner is { Alive: true } && owner != defeated ? owner :
                    Players.Where(player => player.Alive && player != defeated).MinBy(player => player.Points);
                if (promoted is not null)
                    SetJuggernaut(promoted);
            }
        }
    }

    private bool CanTakePickup(Fighter fighter, Pickup pickup)
    {
        if (pickup.ReservedSlot is int slot && fighter.Slot != slot)
            return false;
        if (pickup.Team is int team && fighter.Team != team)
            return false;
        return pickup.Team is null || pickup.Weapon != WeaponKind.LaserMinigun || fighter.Weapon != WeaponKind.LaserMinigun;
    }

    private void UpdatePickups(float dt)
    {
        for (int i = Pickups.Count - 1; i >= 0; i--)
        {
            var pickup = Pickups[i];
            pickup.Wait -= dt;
            if (pickup.Wait > 0)
                continue;
            var player = Players.FirstOrDefault(candidate => candidate.Alive && CanTakePickup(candidate, pickup) &&
                (pickup.Shield != ShieldKind.None ? candidate.ShieldTime <= 0 :
                    candidate.Juggernaut ? false :
                    pickup.UpgradeOnly ? candidate.UpgradeLevel(candidate.Weapon) < Weapons.MaxUpgradeLevel ||
                        pickup.ReservedSlot.HasValue && candidate.Health <= 94 :
                    pickup.Weapon.HasValue ? candidate.Weapon != pickup.Weapon ||
                        candidate.UpgradeLevel(pickup.Weapon.Value) < Weapons.MaxUpgradeLevel : candidate.Health <= 94) &&
                Vector2.DistanceSquared(pickup.Position, candidate.Position) < 33 * 33);
            if (player is null)
                continue;
            if (pickup.Shield != ShieldKind.None)
            {
                player.Shield = pickup.Shield;
                player.ShieldTime = Shields.Duration(pickup.Shield);
                player.ShieldHealth = Shields.MaxHealth(pickup.Shield);
                player.ShieldGaps.Clear();
                player.ShieldFlash = .2f;
                Fx.Light(player.Position, Shields.Color(pickup.Shield), 108, .32f);
                Notify($"{player.Name} / {Shields.Name(player.Shield)} AKTIV");
            }
            else if (pickup.UpgradeOnly)
            {
                var upgradedWeapon = player.Weapon;
                if (player.TryUpgrade(upgradedWeapon, out int level))
                    Notify($"{player.Name} / {Weapons.Get(upgradedWeapon).Name} {Weapons.Tier(level)}  {Weapons.UpgradeEffect(upgradedWeapon)}");
                else if (pickup.ReservedSlot.HasValue)
                    player.Health = Math.Min(player.MaxHealth, player.Health + 38);
            }
            else if (pickup.Weapon is WeaponKind kind)
            {
                if (kind == WeaponKind.LaserMinigun && ArenaMode is (DeathmatchMode.Juggernaut or DeathmatchMode.JuggernautDrop))
                    SetJuggernaut(player);
                else
                {
                    if (player.Weapon == kind && player.TryUpgrade(kind, out int level))
                        Notify($"{player.Name} / {Weapons.Get(kind).Name} {Weapons.Tier(level)}  {Weapons.UpgradeEffect(kind)}");
                    player.Weapon = kind;
                }
            }
            else
                player.Health = Math.Min(player.MaxHealth, player.Health + 38);

            Fx.Light(pickup.Position, player.Color, 112, .35f, true);
            Fx.Spray(pickup.Position, player.Color, 15, 152, ParticleKind.Glitter);
            Fx.Sound(Cue.Pickup, pickup.Position);
            if (pickup.Permanent)
                pickup.Wait = 9;
            else
                Pickups.RemoveAt(i);
        }
    }

    private bool TryShieldProjectile(Shot shot, Vector2 previous, Vector2 next, float altitude)
    {
        if (shot.Owner is null && !Level.FightsAliens)
            return false;
        foreach (var defender in Players)
        {
            if (!defender.Alive || defender.ShieldTime <= 0 || !CanDamageFighter(shot.Owner, defender))
                continue;
            Vector2 offset = next - defender.Position;
            float distanceSquared = offset.LengthSquared();
            if (shot.Kind == WeaponKind.Grenade && altitude > Shields.CenterHeight)
            {
                float heightAboveCenter = altitude - Shields.CenterHeight;
                float reach = Shields.Radius(defender.Shield) + shot.Radius;
                if (distanceSquared + heightAboveCenter * heightAboveCenter > reach * reach)
                    continue;
            }
            Vector2 normal = Geometry.Unit(offset);
            if (normal == Vector2.Zero) normal = -Geometry.Unit(shot.Velocity);
            switch (defender.Shield)
            {
                case ShieldKind.Reflector:
                    if (distanceSquared > 35 * 35 || Vector2.Dot(-Geometry.Unit(shot.Velocity), defender.Aim) < .35f)
                        continue;
                    shot.Velocity = Vector2.Reflect(shot.Velocity, normal) * 1.08f;
                    shot.Position = defender.Position + normal * 39;
                    shot.Owner = defender;
                    shot.Hits = null;
                    defender.ShieldFlash = .2f;
                    Fx.Spray(next, Shields.Color(defender.Shield), 5, 96, ParticleKind.Spark);
                    Fx.Light(next, Shields.Color(defender.Shield), 65, .18f);
                    DamageShield(defender, shot.Damage);
                    return true;
                case ShieldKind.RotatingRing:
                    if (MathF.Abs(MathF.Sqrt(distanceSquared) - 39) > 10) continue;
                    float angle = Geometry.Angle(normal);
                    float rotation = ShieldRotation(defender);
                    bool inGap = defender.ShieldGaps.Any(gap =>
                        MathF.Abs(MathHelper.WrapAngle(angle - rotation - gap)) < MathHelper.ToRadians(15));
                    if (inGap) continue;
                    defender.ShieldGaps.Add(MathHelper.WrapAngle(angle - rotation));
                    StopAtShield(shot);
                    defender.ShieldFlash = .2f;
                    Fx.Spray(next, Shields.Color(defender.Shield), 7, 100, ParticleKind.Spark);
                    Fx.Light(next, Shields.Color(defender.Shield), 82, .18f);
                    return true;
                case ShieldKind.Directional:
                    Vector2 forward = Geometry.Unit(defender.Aim);
                    float previousDepth = Vector2.Dot(previous - defender.Position, forward);
                    float nextDepth = Vector2.Dot(next - defender.Position, forward);
                    float lateral = MathF.Abs(Vector2.Dot(next - defender.Position, new Vector2(-forward.Y, forward.X)));
                    if (previousDepth <= 24 || nextDepth > 24 || lateral > 58) continue;
                    StopAtShield(shot);
                    defender.ShieldFlash = .2f;
                    Fx.Spray(next, Shields.Color(defender.Shield), 5, 86, ParticleKind.Spark);
                    Fx.Light(next, Shields.Color(defender.Shield), 74, .2f);
                    DamageShield(defender, shot.Damage);
                    return true;
            }
        }
        return false;
    }

    private static void StopAtShield(Shot shot)
    {
        if (shot.Kind == WeaponKind.Grenade)
        {
            shot.Grounded = true;
            shot.Altitude = shot.VerticalVelocity = 0;
            shot.Velocity = Vector2.Zero;
        }
        else
            shot.Life = -1;
    }

    private float ShieldRotation(Fighter fighter) => Time * 3.125f + fighter.Slot * .73f;

    private void DamageShield(Fighter fighter, float damage)
    {
        if (fighter.ShieldTime <= 0 || fighter.Shield == ShieldKind.None ||
            !Shields.HasHealth(fighter.Shield) || damage <= 0)
            return;

        fighter.ShieldFlash = .2f;
        fighter.ShieldHealth = Math.Max(0, fighter.ShieldHealth - damage);
        Color color = Shields.Color(fighter.Shield);
        if (fighter.ShieldHealth > 0)
        {
            Fx.Light(fighter.Position, color, 48, .12f);
            return;
        }

        string shieldName = Shields.Name(fighter.Shield);
        ClearShield(fighter);
        Fx.Spray(fighter.Position, color, 12, 118, ParticleKind.Spark);
        Fx.Light(fighter.Position, color, 124, .3f);
        Fx.Sound(Cue.Impact, fighter.Position);
        Notify($"{fighter.Name} / {shieldName} ZERSTOERT", 1.1f);
    }

    private static void ClearShield(Fighter fighter)
    {
        fighter.Shield = ShieldKind.None;
        fighter.ShieldTime = 0;
        fighter.ShieldHealth = 0;
        fighter.ShieldGaps.Clear();
        fighter.ShieldFlash = 0;
    }

    private void Notify(string message, float time = 2.4f)
    {
        Message = message;
        MessageTime = time;
    }
}

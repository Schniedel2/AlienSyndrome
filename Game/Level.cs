using Microsoft.Xna.Framework;

namespace VoidRelay;

internal enum Mode { Coop, Arena, Horde }
internal enum DeathmatchMode { FragLimit, TimeLimit, Elimination, Team, TeamDeathmatch, KingOfHill, Juggernaut, JuggernautDrop, SwitchRaid }
internal enum ArenaKind { DockingBay, ReactorRing, CargoMaze, Foundry, LiftWorks }
internal enum AlienKind
{
    Drone, Skitter, Spitter, Sentinel, Warden, Titan, Bastion, Prism, Colossus,
    Oculith, Riftweaver, Nebelrochen
}
internal enum BarrelKind { Explosive, Acid, Gas }
internal enum HazardFieldKind { Acid, Gas }
internal enum ObstacleKind { Bulkhead, CargoContainer, ReinforcedWall, RelayStructure }
internal enum EnvironmentProp
{
    Generator, Console, Fan, Thruster, Wall, Airlock, Reactor, Core, Server, HeatExchanger, BaseWall, FortifiedWall,
    LiftWall, LiftCover, BreakawayWall
}
internal enum VentKind { Steam, Toxic }
internal readonly record struct EnvironmentVent(Vector2 Position, Vector2 Direction, VentKind Kind,
    float Period, float Phase, float Length, float Width, float Height)
{
    public float WarningStart => Period - 5.4f;
    public float PhaseAt(float time) => (time + Phase) % Period;
    public bool Venting(float phase) => phase >= Period - 3.4f && phase < Period - .15f;
    public bool Warning(float phase) => phase >= WarningStart && phase < Period - 3.4f;
}
internal readonly record struct VentSettings(Vector2 Direction, VentKind Kind, float Period, float Phase,
    float Length, float Width, float Height);
internal readonly record struct ReactorPulse(Vector2 Position, float Period, float Phase, float Radius)
{
    public const float EmitterHeight = 82;
}
internal readonly record struct ReactorPulseSettings(float Period, float Phase, float Radius);
internal readonly record struct PipeRoute(Vector2 FloorStart, Vector2 Direction, float Span, float Height);
internal readonly record struct Zone(string Name, int Start, int End, Color Accent, Vector2 Rally);
internal readonly record struct WeaponSpawn(Vector2 Position, WeaponKind Weapon);
internal readonly record struct SolidCube(Rectangle Bounds, float Height, bool BlocksProjectiles,
    ObstacleKind Kind = ObstacleKind.Bulkhead, EnvironmentProp? Model = null, bool PreserveModelRatio = false,
    ReactorPulseSettings? ReactorPulse = null, VentSettings? Vent = null);

internal sealed class HazardBarrel(BarrelKind kind, Vector2 position)
{
    public BarrelKind Kind { get; } = kind;
    public Vector2 Position { get; } = position;
    public const float Radius = 23;
    public const float Height = 46;
    public float Health = 55;
    public float HitFlash;
    public bool Active = true;
    public Rectangle Bounds => new((int)(Position.X - Radius * .78f), (int)(Position.Y - Radius * .78f),
        (int)(Radius * 1.56f), (int)(Radius * 1.56f));
}

internal sealed class HazardField(HazardFieldKind kind, Vector2 position, float radius, float life,
    AcidPuddle? puddle = null)
{
    public HazardFieldKind Kind { get; } = kind;
    public Vector2 Position { get; } = position;
    public float Radius { get; } = radius;
    public AcidPuddle? Puddle { get; } = puddle;
    public float Life = life;
    public float DamageTimer;
    public bool Ignited;
}

internal static class DeathmatchRules
{
    public const int MaxPlayers = 8;
    public const int Defenders = 0;
    public const int Raiders = 1;
    public static string Name(DeathmatchMode mode) => mode switch
    {
        DeathmatchMode.TimeLimit => "ZEITLIMIT",
        DeathmatchMode.Elimination => "LETZTER UEBERLEBT",
        DeathmatchMode.Team => "TEAMKAMPF",
        DeathmatchMode.TeamDeathmatch => "TEAM-DEATHMATCH",
        DeathmatchMode.KingOfHill => "KING OF THE HILL",
        DeathmatchMode.Juggernaut => "JUGGERNAUT",
        DeathmatchMode.JuggernautDrop => "JUGGERNAUT / WAFFENABWURF",
        DeathmatchMode.SwitchRaid => "SCHALTERSTURM",
        _ => "FRAG-LIMIT"
    };
    public static int MinPlayers(DeathmatchMode mode) => mode == DeathmatchMode.SwitchRaid ? 6 : IsTeamMode(mode) ? 4 : 2;
    public static int NormalizePlayers(DeathmatchMode mode, int count)
    {
        int normalized = Math.Clamp(count, MinPlayers(mode), MaxPlayers);
        return IsTeamMode(mode) && normalized % 2 != 0
            ? Math.Min(MaxPlayers, normalized + 1) : normalized;
    }
    public static int FighterCount(DeathmatchMode mode, int requested, int humans) =>
        NormalizePlayers(mode, Math.Max(requested, humans));

    public static int ScoreLimit(DeathmatchMode mode) => mode == DeathmatchMode.Team ? 20 : 10;
    public static int BlueTeamSize(DeathmatchMode mode, int total) => mode == DeathmatchMode.SwitchRaid ? 2 : total / 2;
    public static float TimeLimit => 180;
    public static bool IsTeamMode(DeathmatchMode mode) => mode is DeathmatchMode.Team or DeathmatchMode.TeamDeathmatch or
        DeathmatchMode.KingOfHill or DeathmatchMode.SwitchRaid;
}

internal static class ArenaRules
{
    private static readonly ArenaKind[] All = Enum.GetValues<ArenaKind>();
    private static readonly ArenaKind[] SwitchRaidArenas = All.Where(arena => ArenaLayout.RaidSwitch(arena).HasValue).ToArray();

    public static string Name(ArenaKind arena) => arena switch
    {
        ArenaKind.ReactorRing => "REAKTORRING",
        ArenaKind.CargoMaze => "FRACHTMAZE",
        ArenaKind.Foundry => "GIESSEREI",
        ArenaKind.LiftWorks => "HUBWERK",
        _ => "ANDOCKRING"
    };
    private static ArenaKind[] ForMode(DeathmatchMode mode) => mode == DeathmatchMode.SwitchRaid ? SwitchRaidArenas : All;

    public static ArenaKind Normalize(ArenaKind arena, DeathmatchMode mode)
    {
        var choices = ForMode(mode);
        return choices.Contains(arena) ? arena : choices[0];
    }

    public static ArenaKind Cycle(ArenaKind arena, int direction, DeathmatchMode mode)
    {
        var choices = ForMode(mode);
        int index = Array.IndexOf(choices, Normalize(arena, mode));
        return choices[(index + direction + choices.Length) % choices.Length];
    }
}

internal sealed class Level
{
    public static readonly Zone[] Zones =
    [
        new("ANDOCKRING", 64, 1450, new Color(44, 218, 238), new Vector2(780, 630)),
        new("KUEHLLABOR", 1486, 2940, new Color(156, 102, 255), new Vector2(2230, 630)),
        new("REAKTORRING", 2976, 4420, new Color(255, 113, 57), new Vector2(3700, 630)),
        new("BRUTKERN", 4456, 5592, new Color(255, 68, 138), new Vector2(4970, 630))
    ];

    public Mode Mode { get; }
    public bool FightsAliens => Mode is Mode.Coop or Mode.Horde;
    public ArenaKind Arena { get; }
    public ArenaLayout? ArenaMap { get; }
    public string ArenaName => ArenaRules.Name(Arena);
    public Rectangle Floor { get; private set; }
    public SolidCube[] Obstacles { get; private set; } = [];
    public SolidCube[] Decorations { get; private set; } = [];
    public EnvironmentVent[] Vents { get; private set; } = [];
    public Vector2 WindDirection { get; private set; } = Vector2.UnitX;
    public ReactorPulse[] ReactorPulses { get; private set; } = [];
    public PipeRoute[] PipeRoutes { get; private set; } = [];
    public HazardBarrel[] Barrels { get; private set; } = [];
    public ArenaBarrier[] Barriers { get; } = [];
    public Rectangle[] Gates { get; private set; } = [];
    public WeaponSpawn[] Loot { get; private set; } = [];
    public Vector2[] Spawns { get; private set; } = [];
    public int OpenGates { get; private set; }
    public int Version { get; private set; }
    private readonly float[] gateTravel;
    private readonly float[] gateTargets;
    private readonly float[] gateCycle;
    private readonly float prevailingWindAngle;
    public const float GateHeight = 75;
    public const float GatePanelHalfSpan = .35f;

    public Vector2 TeamSpawn(int team, int memberIndex) => ArenaMap!.TeamSpawn(team, memberIndex);

    public Level(Mode mode, ArenaKind arena = ArenaKind.DockingBay, bool hubwerk = false,
        bool shadowProtocol = false, bool dunkelzone = false, bool doppelCore = false, bool leviathan = false)
    {
        Mode = mode;
        Arena = arena;
        if (mode == Mode.Horde)
        {
            Floor = HordeLayout.Floor;
            Obstacles = HordeLayout.Obstacles();
            Decorations = HordeLayout.Decorations();
            Barrels = HordeLayout.Barrels();
            Spawns = HordeLayout.Starts;
            gateTravel = gateTargets = gateCycle = [];
            return;
        }
        if (mode == Mode.Arena)
        {
            ArenaMap = ArenaLayout.Create(arena);
            Floor = ArenaMap.Floor;
            Obstacles = ArenaMap.Obstacles;
            Decorations = ArenaMap.Decorations;
            Vents = VentEmitters(Obstacles, Decorations);
            Vector2 inward = Vents.FirstOrDefault(vent => vent.Kind == VentKind.Toxic).Direction;
            prevailingWindAngle = Geometry.Angle(inward);
            WindDirection = Geometry.Direction(prevailingWindAngle);
            ReactorPulses = ReactorEmitters(Obstacles, Decorations);
            PipeRoutes = ArenaMap.PipeRoutes;
            Gates = ArenaMap.Doors;
            gateTravel = new float[Gates.Length];
            gateTargets = new float[Gates.Length];
            gateCycle = new float[Gates.Length];
            Barrels = ArenaMap.Barrels;
            Barriers = ArenaMap.Barriers.Select(layout => new ArenaBarrier(layout)).ToArray();
            Loot = ArenaMap.Weapons;
            Spawns = ArenaMap.CreateFreeForAllSpawns();
            return;
        }

        Floor = leviathan ? LeviathanLayout.Floor : doppelCore ? DoppelCoreLayout.Floor :
            dunkelzone ? DunkelzoneLayout.Floor : hubwerk ? HubwerkLayout.Floor : new Rectangle(64, 110, 5528, 1040);
        Gates = leviathan ? LeviathanLayout.Gates : doppelCore ? [DoppelCoreLayout.ArmoryDoor] :
            dunkelzone ? DunkelzoneLayout.Gates : hubwerk ? HubwerkLayout.Gates() :
            [new(1450, 450, 36, 360), new(2940, 450, 36, 360), new(4420, 450, 36, 360)];
        gateTravel = new float[Gates.Length];
        gateTargets = new float[Gates.Length];
        gateCycle = new float[Gates.Length];
        if (leviathan)
        {
            Obstacles = [.. LeviathanLayout.Obstacles(), .. Gates.SelectMany(GateWallWings)];
            Decorations = LeviathanLayout.Decorations();
            Loot = LeviathanLayout.Loot();
            Spawns = LeviathanLayout.Starts;
            return;
        }
        if (doppelCore)
        {
            Obstacles = DoppelCoreLayout.Obstacles();
            Loot = DoppelCoreLayout.Loot();
            Spawns = DoppelCoreLayout.Starts;
            return;
        }
        if (dunkelzone)
        {
            Obstacles = [.. DunkelzoneLayout.Obstacles(), .. Gates.SelectMany(GateWallWings)];
            Loot = DunkelzoneLayout.Loot();
            Spawns = DunkelzoneLayout.Starts;
            return;
        }
        if (hubwerk)
        {
            Obstacles = [.. HubwerkLayout.Obstacles(), .. Gates.SelectMany(GateWallWings)];
            Barriers = HubwerkLayout.Barriers().Select(layout => new ArenaBarrier(layout)).ToArray();
            Loot = HubwerkLayout.Loot();
            Spawns = [new(140, 320), new(140, 440), new(200, 320), new(200, 440)];
            return;
        }
        if (shadowProtocol)
        {
            Obstacles = [.. ShadowProtocolLayout.Obstacles(), .. Gates.SelectMany(GateWallWings)];
            Decorations = ShadowProtocolLayout.Decorations();
            Vents = VentEmitters(Decorations);
            ReactorPulses = ReactorEmitters(Obstacles, Decorations);
            Barrels = ShadowProtocolLayout.Barrels();
            Loot = ShadowProtocolLayout.Loot();
            Spawns = [new(248, 592), new(248, 668), new(305, 556), new(305, 704)];
            Vector2 inward = Vents[0].Direction;
            prevailingWindAngle = Geometry.Angle(inward);
            WindDirection = inward;
            return;
        }
        Obstacles =
        [
            Tile(EnvironmentProp.HeatExchanger, 520, 325, 78),
            Tile(EnvironmentProp.Thruster, 355, 930, 92),
            Tile(EnvironmentProp.Server, 1218, 382, 86),
            Tile(EnvironmentProp.Server, 1218, 872, 86),
            Tile(EnvironmentProp.FortifiedWall, 925, 338, 78, vertical: true),
            Tile(EnvironmentProp.BaseWall, 626, 910, 82),
            Tile(EnvironmentProp.HeatExchanger, 2025, 245, 76),
            Tile(EnvironmentProp.HeatExchanger, 2025, 1005, 76),
            Tile(EnvironmentProp.Console, 2144, 392, 78),
            Tile(EnvironmentProp.Generator, 2222, 874, 96),
            Tile(EnvironmentProp.FortifiedWall, 3210, 312, 82),
            Tile(EnvironmentProp.FortifiedWall, 3210, 945, 82),
            Tile(EnvironmentProp.Server, 3440, 437, 82),
            Tile(EnvironmentProp.Server, 3440, 757, 82),
            Tile(EnvironmentProp.Reactor, 3800, 368, 102),
            Tile(EnvironmentProp.Core, 3800, 868, 102),
            Tile(EnvironmentProp.HeatExchanger, 4125, 254, 78),
            Tile(EnvironmentProp.HeatExchanger, 4125, 1005, 78),
            Tile(EnvironmentProp.Core, 5260, 315, 108),
            Tile(EnvironmentProp.Reactor, 5260, 925, 108)
        ];
        // The wall wings close the rest of each sector boundary. Only the center airlock slides.
        Obstacles = [.. Obstacles, .. Gates.SelectMany(GateWallWings)];
        Decorations =
        [
            Tile(EnvironmentProp.Fan, 686, 185, 42),
            Tile(EnvironmentProp.Fan, 2370, 1080, 42),
            Tile(EnvironmentProp.Fan, 3620, 185, 42),
            Tile(EnvironmentProp.Fan, 2560, 332, 44),
            Tile(EnvironmentProp.Fan, 2560, 756, 44),
            Tile(EnvironmentProp.Fan, 4610, 221, 42),
            Tile(EnvironmentProp.Fan, 4610, 855, 42)
        ];
        ReactorPulses = ReactorEmitters(Obstacles, Decorations);
        Barrels =
        [
            new(BarrelKind.Explosive, new(850, 630)), new(BarrelKind.Acid, new(1900, 630)),
            new(BarrelKind.Gas, new(2780, 630)), new(BarrelKind.Explosive, new(3590, 630)),
            new(BarrelKind.Acid, new(4880, 630))
        ];
        Spawns = [new(248, 592), new(248, 668), new(305, 556), new(305, 704)];
        Loot =
        [
            new(new(450, 560), WeaponKind.Burst), new(new(450, 700), WeaponKind.Scatter),
            new(new(1544, 516), WeaponKind.Rail), new(new(1544, 744), WeaponKind.Flame),
            new(new(2370, 628), WeaponKind.Arc), new(new(3040, 514), WeaponKind.Rocket),
            new(new(3040, 738), WeaponKind.Scatter), new(new(3990, 627), WeaponKind.Burst),
            new(new(4660, 501), WeaponKind.Rail), new(new(4660, 750), WeaponKind.Rocket),
            new(new(4090, 630), WeaponKind.Grenade)
        ];
    }

    private IEnumerable<SolidCube> GateWallWings(Rectangle gate)
    {
        yield return new(new Rectangle(gate.X, Floor.Top, gate.Width, gate.Top - Floor.Top),
            GateHeight, true, ObstacleKind.ReinforcedWall);
        yield return new(new Rectangle(gate.X, gate.Bottom, gate.Width, Floor.Bottom - gate.Bottom),
            GateHeight, true, ObstacleKind.ReinforcedWall);
    }

    internal static SolidCube Tile(EnvironmentProp prop, int centerX, int centerY, int scale,
        bool vertical = false)
    {
        int span = prop switch
        {
            EnvironmentProp.BaseWall => 3,
            EnvironmentProp.FortifiedWall => 4,
            _ => 1
        };
        int width = vertical ? scale : scale * span;
        int depth = vertical ? scale * span : scale;
        var bounds = new Rectangle(centerX - width / 2, centerY - depth / 2, width, depth);
        ReactorPulseSettings? pulse = prop == EnvironmentProp.Reactor ? CreateReactorPulseSettings(bounds) : null;
        return new(bounds, scale, true, Model: prop, PreserveModelRatio: true, ReactorPulse: pulse);
    }

    private static ReactorPulse[] ReactorEmitters(params SolidCube[][] groups) => groups
        .SelectMany(group => group)
        .Where(cube => cube.ReactorPulse.HasValue)
        .Select(cube => new ReactorPulse(cube.Bounds.Center.ToVector2(), cube.ReactorPulse!.Value.Period,
            cube.ReactorPulse.Value.Phase, cube.ReactorPulse.Value.Radius))
        .ToArray();

    private static EnvironmentVent[] VentEmitters(params SolidCube[][] groups) => groups
        .SelectMany(group => group)
        .Where(cube => cube.Vent.HasValue)
        .Select(cube =>
        {
            if (cube.Model != EnvironmentProp.Fan)
                throw new InvalidDataException("A steam or gas vent must be attached to a placed fan model.");
            VentSettings settings = cube.Vent!.Value;
            return new EnvironmentVent(cube.Bounds.Center.ToVector2(), settings.Direction, settings.Kind,
                settings.Period, settings.Phase, settings.Length, settings.Width, settings.Height);
        })
        .ToArray();

    internal static ReactorPulseSettings CreateReactorPulseSettings(Rectangle bounds, float? period = null,
        float? phase = null, float? radius = null)
    {
        long seed = Math.Abs(bounds.X * 31L + bounds.Y * 17L);
        float pulsePeriod = period ?? 15 + seed % 5;
        float pulsePhase = phase ?? (seed % 1200) / 100f;
        float pulseRadius = radius ?? Math.Clamp(Math.Max(bounds.Width, bounds.Height) * 1.8f, 180, 215);
        return new ReactorPulseSettings(pulsePeriod, pulsePhase, pulseRadius);
    }

    public void UpdateGates(float dt)
    {
        if (Mode == Mode.Arena && ArenaMap is { } map)
        {
            for (int i = 0; i < Gates.Length; i++)
            {
                gateCycle[i] += dt;
                float phase = (gateCycle[i] + map.DoorPhases[i]) % map.DoorPeriod;
                float target = phase < 9.5f ? 1 : 0;
                if (gateTargets[i] != target) Version++;
                gateTargets[i] = target;
            }
        }
        for (int i = 0; i < gateTravel.Length; i++)
        {
            float previous = gateTravel[i];
            float step = dt / .85f;
            gateTravel[i] = gateTargets[i] > previous
                ? Math.Min(gateTargets[i], previous + step)
                : Math.Max(gateTargets[i], previous - step);
            if ((previous < .98f && gateTravel[i] >= .98f) || (previous > .02f && gateTravel[i] <= .02f))
                Version++;
        }
    }

    public float GateTravel(int index) => MathHelper.SmoothStep(0, 1, gateTravel[index]);

    public void SetGateTarget(int index, bool open)
    {
        float target = open ? 1 : 0;
        if (gateTargets[index] == target)
            return;
        gateTargets[index] = target;
        Version++;
    }

    public bool GateWarning(int index)
    {
        if (Mode != Mode.Arena || ArenaMap is not { } map) return false;
        float phase = (gateCycle[index] + map.DoorPhases[index]) % map.DoorPeriod;
        return phase >= 7.5f && phase < 9.5f;
    }

    private bool BlocksAtGate(Vector2 at, float radius)
    {
        for (int i = 0; i < Gates.Length; i++)
        {
            Rectangle gate = Gates[i];
            if (!Geometry.CircleIntersects(at, radius, gate))
                continue;
            float opening = GateTravel(i);
            if (opening <= 0)
                return true;
            int panelHeight = (int)MathF.Ceiling(gate.Height * (.5f - GatePanelHalfSpan * opening));
            if (Geometry.CircleIntersects(at, radius, new Rectangle(gate.X, gate.Top, gate.Width, panelHeight)) ||
                Geometry.CircleIntersects(at, radius, new Rectangle(gate.X, gate.Bottom - panelHeight, gate.Width, panelHeight)))
                return true;
        }
        return false;
    }

    public void OpenNextGate()
    {
        if (OpenGates < Gates.Length)
        {
            OpenGates++;
            SetGateTarget(OpenGates - 1, true);
        }
    }

    public void OpenThrough(int sector)
    {
        int gatesToOpen = Math.Clamp(sector, 0, Gates.Length);
        if (OpenGates == gatesToOpen)
            return;
        OpenGates = gatesToOpen;
        for (int i = 0; i < gateTravel.Length; i++)
            gateTargets[i] = gateTravel[i] = i < gatesToOpen ? 1 : 0;
        Version++;
    }

    public void UpdateWind(float time)
    {
        const float interval = 8;
        const float turnDuration = 5;
        int step = (int)(time / interval);
        float elapsed = time - step * interval;
        float turn = Math.Clamp((elapsed - (interval - turnDuration)) / turnDuration, 0, 1);
        // Keep the prevailing flow inland, with smooth turns between successive headings.
        float from = MathF.Sin(step * 1.63f) * 1.24f;
        float to = MathF.Sin((step + 1) * 1.63f) * 1.24f;
        WindDirection = Geometry.Direction(prevailingWindAngle + MathHelper.SmoothStep(from, to, turn));
    }

    public bool Free(Vector2 at, float radius)
    {
        if (at.X - radius < Floor.Left || at.X + radius > Floor.Right ||
            at.Y - radius < Floor.Top || at.Y + radius > Floor.Bottom)
            return false;

        foreach (var obstacle in Obstacles)
            if (Geometry.CircleIntersects(at, radius, obstacle.Bounds))
                return false;
        foreach (var barrel in Barrels)
            if (barrel.Active && Geometry.CircleIntersects(at, radius, barrel.Bounds))
                return false;
        foreach (var barrier in Barriers)
            if (barrier.BlocksMovement && Geometry.CircleIntersects(at, radius, barrier.Layout.Bounds))
                return false;
        return !BlocksAtGate(at, radius);
    }

    public Vector2 Move(Vector2 current, Vector2 step, float radius)
    {
        var horizontal = current + new Vector2(step.X, 0);
        if (Free(horizontal, radius))
            current = horizontal;
        var vertical = current + new Vector2(0, step.Y);
        return Free(vertical, radius) ? vertical : current;
    }

    public bool Visible(Vector2 origin, Vector2 destination, float radius = 2)
    {
        int steps = Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(origin, destination) / 12));
        for (int i = 1; i < steps; i++)
            if (!ProjectileFree(Vector2.Lerp(origin, destination, i / (float)steps), radius))
                return false;
        return true;
    }

    public bool MovementPathClear(Vector2 origin, Vector2 destination, float radius = 2)
    {
        int steps = Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(origin, destination) / 12));
        for (int i = 1; i < steps; i++)
            if (!Free(Vector2.Lerp(origin, destination, i / (float)steps), radius))
                return false;
        return true;
    }

    public bool ProjectileFree(Vector2 at, float radius, float altitude = 0)
    {
        if (at.X - radius < Floor.Left || at.X + radius > Floor.Right ||
            at.Y - radius < Floor.Top || at.Y + radius > Floor.Bottom)
            return false;
        foreach (var obstacle in Obstacles)
            if (obstacle.BlocksProjectiles && obstacle.Height > altitude &&
                Geometry.CircleIntersects(at, radius, obstacle.Bounds))
                return false;
        if (BarrierAt(at, radius, altitude) is not null)
            return false;
        return altitude >= GateHeight || !BlocksAtGate(at, radius);
    }

    public ArenaBarrier? BarrierAt(Vector2 at, float radius, float altitude)
    {
        foreach (var barrier in Barriers)
            if (barrier.BlocksShot(altitude) && Geometry.CircleIntersects(at, radius, barrier.Layout.Bounds))
                return barrier;
        return null;
    }

    public void UpdateBarriers(float time, float dt, List<Fighter> players, List<Alien> aliens)
    {
        foreach (var barrier in Barriers)
        {
            bool blocked = barrier.BlocksMovement;
            barrier.Update(time, dt, players, aliens);
            if (blocked != barrier.BlocksMovement)
                Version++;
        }
    }

    public void HitBarrier(ArenaBarrier barrier, float damage)
    {
        bool blocked = barrier.BlocksMovement;
        barrier.Hit(damage);
        if (blocked != barrier.BlocksMovement)
            Version++;
    }

    public HazardBarrel? BarrelAt(Vector2 at, float radius, float altitude = 0) =>
        Barrels.FirstOrDefault(barrel => barrel.Active && altitude < HazardBarrel.Height &&
            Geometry.CircleIntersects(at, radius, barrel.Bounds));

    public void RemoveBarrel(HazardBarrel barrel)
    {
        if (!barrel.Active)
            return;
        barrel.Active = false;
        Version++;
    }
}

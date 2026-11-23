using Microsoft.Xna.Framework;

namespace VoidRelay;

internal enum Mode { Coop, Arena }
internal enum DeathmatchMode { FragLimit, TimeLimit, Elimination, Team }
internal enum AlienKind { Drone, Skitter, Spitter, Sentinel, Warden }
internal readonly record struct Zone(string Name, int Start, int End, Color Accent, Vector2 Rally);
internal readonly record struct WeaponSpawn(Vector2 Position, WeaponKind Weapon);
internal readonly record struct SolidCube(Rectangle Bounds, float Height, bool BlocksProjectiles);

internal static class DeathmatchRules
{
    public const int MaxPlayers = 8;
    public static string Name(DeathmatchMode mode) => mode switch
    {
        DeathmatchMode.TimeLimit => "ZEITLIMIT",
        DeathmatchMode.Elimination => "LETZTER UEBERLEBT",
        DeathmatchMode.Team => "TEAMKAMPF",
        _ => "FRAG-LIMIT"
    };
    public static int MinPlayers(DeathmatchMode mode) => mode == DeathmatchMode.Team ? 4 : 2;
    public static int NormalizePlayers(DeathmatchMode mode, int count)
    {
        int normalized = Math.Clamp(count, MinPlayers(mode), MaxPlayers);
        return mode == DeathmatchMode.Team && normalized % 2 != 0
            ? Math.Min(MaxPlayers, normalized + 1) : normalized;
    }
    public static int ScoreLimit(DeathmatchMode mode) => mode == DeathmatchMode.Team ? 20 : 10;
    public static float TimeLimit => 180;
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
    public Rectangle Floor { get; }
    public SolidCube[] Obstacles { get; }
    public Rectangle[] Gates { get; }
    public WeaponSpawn[] Loot { get; }
    public Vector2[] Spawns { get; }
    public int OpenGates { get; private set; }
    public int Version { get; private set; }

    public Level(Mode mode)
    {
        Mode = mode;
        if (mode == Mode.Arena)
        {
            Floor = new Rectangle(52, 145, 1336, 604);
            Obstacles =
            [
                new(new(290, 301, 126, 52), 30, true), new(new(1024, 301, 126, 52), 30, true),
                new(new(290, 541, 126, 52), 30, true), new(new(1024, 541, 126, 52), 30, true),
                new(new(615, 402, 210, 90), 11, false), new(new(683, 218, 74, 38), 9, false),
                new(new(683, 638, 74, 38), 9, false)
            ];
            Gates = [];
            Spawns =
            [
                new(184, 245), new(1256, 245), new(184, 645), new(1256, 645),
                new(110, 350), new(1330, 350), new(110, 545), new(1330, 545)
            ];
            Loot =
            [
                new(new(460, 224), WeaponKind.Scatter), new(new(980, 224), WeaponKind.Rail),
                new(new(180, 445), WeaponKind.Burst), new(new(1260, 445), WeaponKind.Flame),
                new(new(460, 665), WeaponKind.Arc), new(new(980, 665), WeaponKind.Rocket)
            ];
            return;
        }

        Floor = new Rectangle(64, 110, 5528, 1040);
        Gates = [new(1450, 110, 36, 1040), new(2940, 110, 36, 1040), new(4420, 110, 36, 1040)];
        Obstacles =
        [
            new(new(378, 220, 398, 94), 34, true), new(new(342, 923, 378, 102), 34, true),
            new(new(976, 312, 136, 218), 12, false), new(new(976, 737, 136, 209), 12, false),
            new(new(1222, 518, 76, 222), 36, true),
            new(new(1702, 292, 108, 246), 30, true), new(new(1702, 724, 108, 246), 30, true),
            new(new(2030, 196, 321, 102), 12, false), new(new(2030, 959, 321, 102), 12, false),
            new(new(2154, 470, 154, 94), 32, true), new(new(2154, 706, 154, 94), 32, true),
            new(new(2560, 332, 134, 168), 15, false), new(new(2560, 756, 134, 168), 15, false),
            new(new(3220, 208, 452, 99), 36, true), new(new(3220, 952, 452, 99), 36, true),
            new(new(3390, 452, 117, 100), 11, false), new(new(3390, 706, 117, 100), 11, false),
            new(new(3774, 383, 154, 119), 32, true), new(new(3774, 758, 154, 119), 32, true),
            new(new(4102, 200, 122, 288), 38, true), new(new(4102, 766, 122, 288), 38, true),
            new(new(4610, 221, 112, 176), 13, false), new(new(4610, 855, 112, 176), 13, false),
            new(new(5260, 203, 187, 122), 30, true), new(new(5260, 933, 187, 122), 30, true)
        ];
        Spawns = [new(248, 592), new(248, 668), new(305, 556), new(305, 704)];
        Loot =
        [
            new(new(450, 560), WeaponKind.Burst), new(new(450, 700), WeaponKind.Scatter),
            new(new(1544, 516), WeaponKind.Rail), new(new(1544, 744), WeaponKind.Flame),
            new(new(2370, 628), WeaponKind.Arc), new(new(3040, 514), WeaponKind.Rocket),
            new(new(3040, 738), WeaponKind.Scatter), new(new(3990, 627), WeaponKind.Burst),
            new(new(4660, 501), WeaponKind.Rail), new(new(4660, 750), WeaponKind.Rocket)
        ];
    }

    public void OpenNextGate()
    {
        if (OpenGates < Gates.Length)
        {
            OpenGates++;
            Version++;
        }
    }

    public bool Free(Vector2 at, float radius)
    {
        if (at.X - radius < Floor.Left || at.X + radius > Floor.Right ||
            at.Y - radius < Floor.Top || at.Y + radius > Floor.Bottom)
            return false;

        foreach (var obstacle in Obstacles)
            if (Geometry.CircleIntersects(at, radius, obstacle.Bounds))
                return false;
        for (int i = OpenGates; i < Gates.Length; i++)
            if (Geometry.CircleIntersects(at, radius, Gates[i]))
                return false;
        return true;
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

    public bool ProjectileFree(Vector2 at, float radius)
    {
        if (at.X - radius < Floor.Left || at.X + radius > Floor.Right ||
            at.Y - radius < Floor.Top || at.Y + radius > Floor.Bottom)
            return false;
        foreach (var obstacle in Obstacles)
            if (obstacle.BlocksProjectiles && Geometry.CircleIntersects(at, radius, obstacle.Bounds))
                return false;
        for (int i = OpenGates; i < Gates.Length; i++)
            if (Geometry.CircleIntersects(at, radius, Gates[i]))
                return false;
        return true;
    }
}

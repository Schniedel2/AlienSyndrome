using Microsoft.Xna.Framework;

namespace VoidRelay;

internal readonly record struct BossEntry(AlienKind Kind, Vector2 Position);
internal sealed record LeviathanDeck(string Name, int Threshold, BossEntry[] Bosses);

internal static class LeviathanLayout
{
    public const string Title = "LEVIATHAN";
    public const int ColossusRadius = 152;
    public const float ColossusScale = 8.4f;
    public static readonly Color Accent = new(255, 164, 94);
    public static readonly Rectangle Floor = new(0, 0, 6280, 1840);
    public static readonly Rectangle[] Gates = [new(778, 526, 36, 788), new(2478, 526, 36, 788), new(4278, 526, 36, 788)];
    public static readonly Vector2[] Starts = [new(278, 815), new(278, 1025), new(355, 884), new(355, 956)];

    public static readonly LeviathanDeck[] Decks =
    [
        new("ABFANGDECK", 915,
            [new(AlienKind.Bastion, new(1425, 720)), new(AlienKind.Riftweaver, new(1510, 1130))]),
        new("REAKTORDECK", 2615,
            [new(AlienKind.Bastion, new(3050, 690)), new(AlienKind.Sentinel, new(3260, 930)),
             new(AlienKind.Nebelrochen, new(3125, 1210))]),
        new("LEVIATHAN-KAMMER", 4415,
            [new(AlienKind.Colossus, new(5060, 920)), new(AlienKind.Bastion, new(4860, 535)),
             new(AlienKind.Prism, new(4900, 1295))])
    ];

    public static readonly int BossCount = Decks.Sum(deck => deck.Bosses.Length);

    public static SolidCube[] Obstacles() =>
    [
        Level.Tile(EnvironmentProp.Console, 620, 740, 78), Level.Tile(EnvironmentProp.Console, 620, 1100, 78),
        Level.Tile(EnvironmentProp.Thruster, 400, 490, 138), Level.Tile(EnvironmentProp.Thruster, 400, 1350, 138),
        Level.Tile(EnvironmentProp.FortifiedWall, 1280, 525, 72),
        Level.Tile(EnvironmentProp.FortifiedWall, 1280, 1315, 72),
        Level.Tile(EnvironmentProp.HeatExchanger, 1990, 510, 124),
        Level.Tile(EnvironmentProp.HeatExchanger, 1990, 1330, 124),
        Level.Tile(EnvironmentProp.FortifiedWall, 2050, 610, 86, vertical: true),
        Level.Tile(EnvironmentProp.FortifiedWall, 2050, 1230, 86, vertical: true),
        Level.Tile(EnvironmentProp.Reactor, 3460, 350, 134),
        Level.Tile(EnvironmentProp.Core, 3460, 1490, 134),
        Level.Tile(EnvironmentProp.BaseWall, 2980, 480, 86),
        Level.Tile(EnvironmentProp.BaseWall, 2980, 1360, 86),
        Level.Tile(EnvironmentProp.FortifiedWall, 3740, 700, 92),
        Level.Tile(EnvironmentProp.FortifiedWall, 3740, 1140, 92),
        Level.Tile(EnvironmentProp.Server, 3960, 520, 108),
        Level.Tile(EnvironmentProp.Server, 3960, 1320, 108),
        Level.Tile(EnvironmentProp.BaseWall, 4700, 330, 105),
        Level.Tile(EnvironmentProp.BaseWall, 4700, 1510, 105),
        Level.Tile(EnvironmentProp.Thruster, 5680, 210, 160),
        Level.Tile(EnvironmentProp.Thruster, 5680, 1630, 160),
        Level.Tile(EnvironmentProp.Generator, 6020, 460, 128),
        Level.Tile(EnvironmentProp.Generator, 6020, 1380, 128)
    ];

    public static SolidCube[] Decorations() =>
    [
        Level.Tile(EnvironmentProp.Fan, 1040, 620, 48), Level.Tile(EnvironmentProp.Fan, 1040, 1220, 48),
        Level.Tile(EnvironmentProp.Fan, 2770, 620, 48), Level.Tile(EnvironmentProp.Fan, 2770, 1220, 48),
        Level.Tile(EnvironmentProp.Fan, 4530, 620, 48), Level.Tile(EnvironmentProp.Fan, 4530, 1220, 48),
        Level.Tile(EnvironmentProp.Fan, 5950, 665, 58), Level.Tile(EnvironmentProp.Fan, 5950, 1175, 58)
    ];

    public static WeaponSpawn[] Loot() =>
    [
        new(new(445, 830), WeaponKind.Scatter), new(new(445, 1010), WeaponKind.Rail),
        new(new(560, 830), WeaponKind.Rocket), new(new(560, 1010), WeaponKind.Arc),
        new(new(685, 830), WeaponKind.Burst), new(new(685, 1010), WeaponKind.Grenade)
    ];
}

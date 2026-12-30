using Microsoft.Xna.Framework;

namespace VoidRelay;

internal static class DoppelCoreLayout
{
    public const string Title = "DOPPELKERN";
    public static readonly Color Accent = new(239, 124, 191);
    public static readonly Rectangle Floor = new(0, 0, 2800, 1540);
    public const int CombatLine = 1025;
    public static readonly Vector2[] Starts = [new(350, 665), new(350, 755), new(350, 845), new(350, 935)];
    public static readonly Vector2 Bastion = new(1460, 480);
    public static readonly Vector2 Prism = new(1620, 1040);
    public static readonly Vector2[] Medkits = [new(2340, 260), new(2330, 1260), new(1130, 760), new(2490, 770)];
    public static readonly Rectangle ArmoryDoor = new(835, 132, 32, 180);
    public static readonly Vector2 ArmorySwitch = new(960, 222);
    public static readonly Vector2 ArmoryRelease = new(743, 222);
    public const float SwitchHold = 1.65f;
    public const float ReleaseHold = 2.45f;
    public const float DoorHold = 6;
    public const float SwitchRadius = 45;

    public static SolidCube[] Obstacles() =>
    [
        Level.Tile(EnvironmentProp.Console, 640, 590, 86),
        Level.Tile(EnvironmentProp.Console, 640, 950, 86),
        new(new(0, 402, 867, 29), 75, true, ObstacleKind.ReinforcedWall),
        new(new(835, 0, 32, 132), 75, true, ObstacleKind.ReinforcedWall),
        new(new(835, 312, 32, 91), 75, true, ObstacleKind.ReinforcedWall),
        Level.Tile(EnvironmentProp.Console, 966, 137, 67),
        Level.Tile(EnvironmentProp.Server, 330, 205, 96),
        Level.Tile(EnvironmentProp.Thruster, 290, 1180, 135),
        Level.Tile(EnvironmentProp.FortifiedWall, 1100, 440, 63, vertical: true),
        Level.Tile(EnvironmentProp.FortifiedWall, 1100, 1100, 63, vertical: true),
        Level.Tile(EnvironmentProp.BaseWall, 1600, 765, 68),
        Level.Tile(EnvironmentProp.BaseWall, 2040, 470, 72),
        Level.Tile(EnvironmentProp.BaseWall, 2040, 1085, 72),
        Level.Tile(EnvironmentProp.HeatExchanger, 2570, 430, 112),
        Level.Tile(EnvironmentProp.HeatExchanger, 2570, 1110, 112),
        new(new(1880, 226, 100, 54), 25, false, ObstacleKind.ReinforcedWall),
        new(new(1880, 1260, 100, 54), 25, false, ObstacleKind.ReinforcedWall),
        new(new(2240, 715, 78, 110), 28, false, ObstacleKind.ReinforcedWall)
    ];

    public static WeaponSpawn[] Loot() =>
    [
        new(new(570, 670), WeaponKind.Scatter), new(new(570, 740), WeaponKind.Rail),
        new(new(570, 810), WeaponKind.Rocket), new(new(570, 880), WeaponKind.Arc),
        new(new(2450, 540), WeaponKind.Rail), new(new(2450, 990), WeaponKind.Rocket),
        new(new(630, 163), WeaponKind.Rail), new(new(630, 280), WeaponKind.Grenade)
    ];
}

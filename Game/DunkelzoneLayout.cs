using Microsoft.Xna.Framework;

namespace VoidRelay;

internal static class DunkelzoneLayout
{
    public const string Title = "RUF AUS DER DUNKELZONE";
    public static readonly Color Accent = new(144, 136, 255);
    public static readonly Rectangle Floor = new(0, 0, 2820, 820);
    public static readonly Rectangle[] Gates = [new(706, 248, 36, 324), new(1755, 245, 36, 330)];
    public static readonly Vector2[] Starts = [new(148, 370), new(148, 450), new(224, 370), new(224, 450)];
    public static readonly Vector2[] Relays = [new(496, 410), new(1165, 265), new(1405, 555)];
    public static readonly Vector2[] NorthEntries = [new(990, 124), new(1215, 146), new(1510, 175)];
    public static readonly Vector2[] SouthEntries = [new(920, 680), new(1250, 704), new(1595, 650)];
    public static readonly Vector2 GuardianSpawn = new(2470, 410);
    public const int GuardianEntry = 2150;
    public const float RelayRadius = 53;
    public const float RelayHold = 1.4f;

    public static SolidCube[] Obstacles() =>
    [
        Level.Tile(EnvironmentProp.Console, 496, 319, 70),
        Level.Tile(EnvironmentProp.Server, 535, 548, 72),
        Level.Tile(EnvironmentProp.Generator, 310, 185, 90),
        Level.Tile(EnvironmentProp.HeatExchanger, 365, 656, 82),
        Level.Tile(EnvironmentProp.Console, 1165, 195, 72),
        Level.Tile(EnvironmentProp.Console, 1405, 626, 72),
        new(new(1030, 376, 193, 53), 28, false, ObstacleKind.ReinforcedWall),
        new(new(1392, 376, 180, 53), 65, true, ObstacleKind.ReinforcedWall),
        Level.Tile(EnvironmentProp.Server, 1630, 224, 80),
        Level.Tile(EnvironmentProp.Generator, 1635, 546, 77),
        Level.Tile(EnvironmentProp.HeatExchanger, 1920, 191, 76),
        Level.Tile(EnvironmentProp.Server, 1910, 640, 80),
        new(new(2248, 177, 64, 128), 72, true, ObstacleKind.ReinforcedWall),
        new(new(2248, 515, 64, 128), 72, true, ObstacleKind.ReinforcedWall),
        Level.Tile(EnvironmentProp.Core, 2650, 238, 98),
        Level.Tile(EnvironmentProp.Core, 2650, 582, 98)
    ];

    public static WeaponSpawn[] Loot() =>
    [
        new(new(340, 338), WeaponKind.Burst),
        new(new(340, 481), WeaponKind.Scatter),
        new(new(1500, 466), WeaponKind.Arc),
        new(new(1948, 346), WeaponKind.Rail),
        new(new(1948, 474), WeaponKind.Rocket)
    ];
}

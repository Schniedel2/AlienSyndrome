using Microsoft.Xna.Framework;

namespace VoidRelay;

internal enum HordeFront { Surround, East }

internal static class HordeLayout
{
    public const string Title = "QUARANTAENEDECK";
    public const int MaxFighters = 4;
    public static readonly Rectangle Floor = new(0, 0, 1440, 800);
    public static readonly Vector2 Supply = new(720, 400);
    public static readonly Vector2[] Starts = [new(620, 438), new(687, 438), new(753, 438), new(820, 438)];
    public static readonly Vector2[] Entrances = [new(1350, 400), new(720, 710), new(90, 400), new(720, 90)];
    private static readonly WeaponKind[] SupplyWeapons =
        [WeaponKind.Burst, WeaponKind.Scatter, WeaponKind.Arc, WeaponKind.Rail, WeaponKind.Flame, WeaponKind.Grenade, WeaponKind.Rocket];

    public static int BotCount(int requested, int humans) => Math.Clamp(requested, 0, MaxFighters - Math.Max(1, humans));

    public static Vector2 Entry(int side, int lane)
    {
        Vector2 tangent = side % 2 == 0 ? Vector2.UnitY : Vector2.UnitX;
        return Entrances[side] + tangent * (lane * 118);
    }

    public static WeaponSpawn[] WeaponsFor(int wave) =>
    [
        new(Supply + new Vector2(-150, 76), SupplyWeapons[wave % SupplyWeapons.Length]),
        new(Supply + new Vector2(150, 76), SupplyWeapons[(wave + 1) % SupplyWeapons.Length])
    ];

    public static SolidCube[] Obstacles() =>
    [
        Level.Tile(EnvironmentProp.Server, 408, 227, 70), Level.Tile(EnvironmentProp.Server, 1032, 573, 70),
        Level.Tile(EnvironmentProp.HeatExchanger, 408, 573, 80), Level.Tile(EnvironmentProp.HeatExchanger, 1032, 227, 80),
        new(new Rectangle(501, 250, 139, 38), 15, false, ObstacleKind.CargoContainer),
        new(new Rectangle(800, 512, 139, 38), 15, false, ObstacleKind.CargoContainer)
    ];

    public static SolidCube[] Decorations() =>
    [
        Level.Tile(EnvironmentProp.Fan, 522, 148, 48), Level.Tile(EnvironmentProp.Fan, 918, 652, 48)
    ];

    public static HazardBarrel[] Barrels() =>
    [
        new(BarrelKind.Explosive, new(1100, 300)), new(BarrelKind.Explosive, new(340, 500)),
        new(BarrelKind.Acid, new(880, 205)), new(BarrelKind.Gas, new(560, 595))
    ];
}

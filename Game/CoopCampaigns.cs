using Microsoft.Xna.Framework;

namespace VoidRelay;

internal static class CoopCampaigns
{
    public const int DockingRing = 0;
    public const int Hubwerk = 1;
    public const int ShadowProtocol = 2;
    public const int Dunkelzone = 3;
    public const int Doppelkern = 4;
    public const int Leviathan = 5;
    public const int Count = 6;

    public static int? Next(int mission) => mission >= 0 && mission < Count - 1 ? mission + 1 : null;

    public static string Title(int mission) => mission switch
    {
        Hubwerk => HubwerkLayout.Title,
        ShadowProtocol => ShadowProtocolLayout.Title,
        Dunkelzone => DunkelzoneLayout.Title,
        Doppelkern => DoppelCoreLayout.Title,
        Leviathan => LeviathanLayout.Title,
        _ => "ANDOCKRING-KAMPAGNE"
    };

    public static bool UsesSynthScore(int mission) => mission is ShadowProtocol or Dunkelzone or Doppelkern or Leviathan;
}

internal static class ShadowProtocolLayout
{
    public const string Title = "SCHATTENPROTOKOLL";
    public static readonly Color Accent = new(115, 199, 255);
    public static readonly string[] ZoneNames = ["QUARANTAENE", "KUEHLMANIFOLD", "SCHATTENREAKTOR", "KERNKAMMER"];

    public static SolidCube[] Obstacles() =>
    [
        // A broken quarantine spine leaves two crossable gaps in every bulkhead.
        new(new(605, 110, 40, 260), 82, true, Model: EnvironmentProp.BaseWall),
        new(new(605, 790, 40, 260), 82, true, Model: EnvironmentProp.BaseWall),
        new(new(1915, 110, 40, 236), 82, true, Model: EnvironmentProp.FortifiedWall),
        new(new(1915, 814, 40, 236), 82, true, Model: EnvironmentProp.FortifiedWall),
        new(new(3420, 110, 40, 296), 82, true, Model: EnvironmentProp.BaseWall),
        new(new(3420, 754, 40, 296), 82, true, Model: EnvironmentProp.BaseWall),
        new(new(4705, 110, 40, 230), 82, true, Model: EnvironmentProp.FortifiedWall),
        new(new(4705, 820, 40, 230), 82, true, Model: EnvironmentProp.FortifiedWall),

        // Quarantine checkpoints, coolant manifolds and reactor equipment form distinct rooms.
        Level.Tile(EnvironmentProp.Airlock, 1100, 420, 122),
        Tile(EnvironmentProp.Console, 880, 270, 82), Tile(EnvironmentProp.Console, 880, 850, 82),
        Tile(EnvironmentProp.HeatExchanger, 1390, 260, 104), Tile(EnvironmentProp.HeatExchanger, 1390, 860, 104),
        Tile(EnvironmentProp.Server, 1710, 340, 96), Tile(EnvironmentProp.Server, 1710, 780, 96),
        Tile(EnvironmentProp.Reactor, 2520, 290, 118), Tile(EnvironmentProp.Core, 2520, 810, 118),
        Tile(EnvironmentProp.Generator, 2760, 360, 105), Tile(EnvironmentProp.Generator, 2760, 740, 105),
        Tile(EnvironmentProp.Fan, 3080, 290, 86), Tile(EnvironmentProp.Fan, 3080, 810, 86),
        Tile(EnvironmentProp.Thruster, 4020, 245, 112), Tile(EnvironmentProp.Thruster, 4020, 855, 112),
        Tile(EnvironmentProp.Server, 4300, 370, 94), Tile(EnvironmentProp.Server, 4300, 730, 94),
        Tile(EnvironmentProp.Reactor, 5235, 310, 120), Tile(EnvironmentProp.Core, 5235, 830, 120),
        Tile(EnvironmentProp.FortifiedWall, 4930, 350, 94, vertical: true),
        Tile(EnvironmentProp.FortifiedWall, 4930, 790, 94, vertical: true)
    ];

    public static SolidCube[] Decorations() =>
    [
        Tile(EnvironmentProp.Fan, 790, 630, 42,
            vent: new(Vector2.UnitX, VentKind.Toxic, 15, 2, 205, 62, 48)),
        Tile(EnvironmentProp.Fan, 2260, 630, 42,
            vent: new(-Vector2.UnitX, VentKind.Steam, 12, 4, 225, 58, 46)),
        Tile(EnvironmentProp.Fan, 3710, 630, 42,
            vent: new(Vector2.UnitX, VentKind.Toxic, 17, 7, 210, 65, 50)),
        Tile(EnvironmentProp.Fan, 4530, 630, 42,
            vent: new(-Vector2.UnitX, VentKind.Steam, 14, 1, 200, 55, 45)),
        Tile(EnvironmentProp.Fan, 730, 180, 42), Tile(EnvironmentProp.Fan, 730, 980, 42),
        Tile(EnvironmentProp.Fan, 2250, 180, 42), Tile(EnvironmentProp.Fan, 2250, 980, 42),
        Tile(EnvironmentProp.Fan, 3650, 180, 42), Tile(EnvironmentProp.Fan, 3650, 980, 42),
        Tile(EnvironmentProp.Fan, 4490, 180, 42), Tile(EnvironmentProp.Fan, 4490, 980, 42)
    ];

    public static HazardBarrel[] Barrels() =>
    [
        new(BarrelKind.Gas, new(930, 610)), new(BarrelKind.Acid, new(1540, 650)),
        new(BarrelKind.Explosive, new(2380, 630)), new(BarrelKind.Gas, new(2910, 640)),
        new(BarrelKind.Acid, new(3900, 625)), new(BarrelKind.Explosive, new(4820, 640))
    ];

    public static WeaponSpawn[] Loot() =>
    [
        new(new(420, 520), WeaponKind.Scatter), new(new(1240, 730), WeaponKind.Flame),
        new(new(2070, 520), WeaponKind.Rocket), new(new(3210, 720), WeaponKind.Arc),
        new(new(4120, 520), WeaponKind.Rail), new(new(5050, 700), WeaponKind.Grenade)
    ];

    private static SolidCube Tile(EnvironmentProp prop, int x, int y, int size, bool vertical = false,
        VentSettings? vent = null)
    {
        int width = vertical ? size : size * 2;
        int height = vertical ? size * 2 : size;
        int scaledWidth = (int)(width * .67f);
        int scaledHeight = (int)(height * .67f);
        return new(new(x - scaledWidth / 2, y - scaledHeight / 2, scaledWidth, scaledHeight), size,
            true, Model: prop, PreserveModelRatio: true, Vent: vent);
    }
}

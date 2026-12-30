using Microsoft.Xna.Framework;

namespace VoidRelay;

internal readonly record struct DeckMarking(Rectangle Area, bool Hazard = false);

internal sealed record ArenaLayout(
    Rectangle Floor, Color Accent, SolidCube[] Obstacles, SolidCube[] Decorations, HazardBarrel[] Barrels,
    Vector2[] LeftStarts, WeaponSpawn[] Weapons, Vector2[] Upgrades, Vector2[] Shields,
    Vector2[] ControlPoints, DeckMarking[] Decks)
{
    public BarrierLayout[] Barriers { get; init; } = [];
    public PipeRoute[] PipeRoutes { get; init; } = [];
    public Rectangle[] Doors { get; init; } = [];
    public float[] DoorPhases { get; init; } = [];
    public float DoorPeriod { get; init; } = 13.5f;
    public Vector2 TeamSpawn(int team, int ordinal)
    {
        Vector2 start = ordinal switch
        {
            4 => LeftStarts[0] + new Vector2(-65, 55),
            5 => LeftStarts[3] + new Vector2(-65, -55),
            _ => LeftStarts[ordinal]
        };
        return team == 0 ? start : 2 * Floor.Center.ToVector2() - start;
    }

    public Vector2[] CreateFreeForAllSpawns() =>
        [TeamSpawn(0, 0), TeamSpawn(1, 0), TeamSpawn(0, 3), TeamSpawn(1, 3),
         TeamSpawn(0, 1), TeamSpawn(1, 1), TeamSpawn(0, 2), TeamSpawn(1, 2)];

    public static Vector2? RaidSwitch(ArenaKind arena) => arena switch
    {
        ArenaKind.DockingBay => new Vector2(173, 370),
        ArenaKind.CargoMaze => new Vector2(163, 420),
        _ => null
    };

    // The first control point is also the starting pad for the Juggernaut's minigun.
    public static ArenaLayout Create(ArenaKind arena) => arena switch
    {
        ArenaKind.ReactorRing => ReactorRing(),
        ArenaKind.CargoMaze => CargoMaze(),
        ArenaKind.Foundry => Foundry(),
        ArenaKind.LiftWorks => LiftWorks(),
        _ => DockingBay()
    };

    // Two offset blast walls protect the loading lanes. The open crossover rewards flanking.
    private static ArenaLayout DockingBay() => new(
        new(0, 0, 1440, 740), new(66, 207, 238),
        [
            Prop(EnvironmentProp.FortifiedWall, 370, 235, 345, 50, 62),
            Prop(EnvironmentProp.FortifiedWall, 725, 455, 345, 50, 62),
            Prop(EnvironmentProp.BaseWall, 290, 300, 55, 140, 50),
            Prop(EnvironmentProp.BaseWall, 1095, 300, 55, 140, 50),
            Prop(EnvironmentProp.Console, 436, 82, 112, 78, 40),
            Prop(EnvironmentProp.Console, 892, 580, 112, 78, 40),
            Prop(EnvironmentProp.Fan, 500, 333, 90, 74, 44, blocksShots: false,
                vent: new(Vector2.UnitX, VentKind.Steam, 12, 1, 215, 54, 45)),
            Prop(EnvironmentProp.Fan, 850, 333, 90, 74, 44, blocksShots: false,
                vent: new(-Vector2.UnitX, VentKind.Toxic, 15, 5, 210, 62, 45))
        ],
        [
            Prop(EnvironmentProp.Fan, 40, 319, 80, 80, 4),
            Prop(EnvironmentProp.Fan, 1320, 341, 80, 80, 4)
        ],
        [
            new(BarrelKind.Explosive, new(390, 550)), new(BarrelKind.Explosive, new(1050, 190)),
            new(BarrelKind.Gas, new(610, 190)), new(BarrelKind.Gas, new(830, 550))
        ],
        [new(145, 105), new(145, 275), new(145, 465), new(145, 635)],
        [
            new(new(255, 176), WeaponKind.Burst), new(new(1185, 564), WeaponKind.Burst),
            new(new(352, 650), WeaponKind.Scatter), new(new(1088, 90), WeaponKind.Scatter),
            new(new(720, 185), WeaponKind.Rail), new(new(720, 555), WeaponKind.Rail)
        ],
        [new(422, 360), new(1018, 380), new(744, 286)],
        [new(600, 650), new(840, 90), new(250, 545), new(1190, 195)],
        [new(720, 370), new(1040, 296), new(720, 645), new(400, 444)],
        [new(new(202, 49, 1036, 133)), new(new(202, 558, 1036, 133)), new(new(344, 300, 752, 140))]
    )
    {
        PipeRoutes = [new(new(500, 370), new(1, 0), 420, 82), new(new(850, 370), new(-1, 0), 420, 84)],
        Doors = [new(702, 275, 36, 190)], DoorPhases = [1.5f]
    };

    // A clear central chamber between four power modules, with a continuous route around them.
    private static ArenaLayout ReactorRing() => new(
        new(0, 0, 1440, 800), new(117, 200, 154),
        [
            Prop(EnvironmentProp.Reactor, 441, 191, 148, 112, 60,
                reactorPulse: new(16, 1, 180)),
            Prop(EnvironmentProp.Core, 851, 191, 148, 112, 60),
            Prop(EnvironmentProp.Core, 441, 497, 148, 112, 60),
            Prop(EnvironmentProp.Reactor, 851, 497, 148, 112, 60,
                reactorPulse: new(19, 8, 185)),
            Prop(EnvironmentProp.BaseWall, 526, 58, 388, 46, 37),
            Prop(EnvironmentProp.BaseWall, 526, 696, 388, 46, 37),
            Prop(EnvironmentProp.Wall, 510, 346, 51, 108, 12, blocksShots: false),
            Prop(EnvironmentProp.Wall, 879, 346, 51, 108, 12, blocksShots: false),
            Prop(EnvironmentProp.Server, 278, 235, 68, 107, 42),
            Prop(EnvironmentProp.Server, 1094, 458, 68, 107, 42)
        ],
        [
            Prop(EnvironmentProp.Fan, 220, 30, 75, 65, 4,
                vent: new(new(1, .2f), VentKind.Steam, 14, 2, 205, 56, 5)),
            Prop(EnvironmentProp.Fan, 1145, 705, 75, 65, 4,
                vent: new(new(-1, -.2f), VentKind.Toxic, 16, 7, 210, 60, 5))
        ],
        [
            new(BarrelKind.Acid, new(394, 332)), new(BarrelKind.Acid, new(1046, 468)),
            new(BarrelKind.Gas, new(389, 652)), new(BarrelKind.Gas, new(1051, 148))
        ],
        [new(147, 110), new(147, 296), new(147, 504), new(147, 690)],
        [
            new(new(248, 152), WeaponKind.Arc), new(new(1192, 648), WeaponKind.Arc),
            new(new(460, 425), WeaponKind.Flame), new(new(980, 375), WeaponKind.Flame),
            new(new(720, 252), WeaponKind.Rail), new(new(720, 548), WeaponKind.Rail)
        ],
        [new(280, 419), new(1160, 381), new(720, 650)],
        [new(620, 150), new(820, 650), new(300, 535), new(1140, 265)],
        [new(720, 400), new(1040, 330), new(720, 614), new(400, 470)],
        [new(new(404, 158, 632, 484)), new(new(586, 328, 268, 144), Hazard: true)]
    )
    {
        PipeRoutes = [new(new(245, 70), new(1, 0), 420, 88), new(new(1190, 733), new(-1, 0), 420, 88)],
        Doors = [new(702, 310, 36, 180)], DoorPhases = [5.4f]
    };

    // Staggered storage aisles break long sightlines. All aisles reconnect at both ends.
    private static ArenaLayout CargoMaze() => new(
        new(0, 0, 1560, 840), new(242, 173, 79),
        [
            Prop(EnvironmentProp.FortifiedWall, 362, 62, 54, 300, 61),
            Prop(EnvironmentProp.FortifiedWall, 1144, 478, 54, 300, 61),
            Prop(EnvironmentProp.BaseWall, 610, 530, 54, 250, 55),
            Prop(EnvironmentProp.BaseWall, 896, 60, 54, 250, 55),
            Prop(EnvironmentProp.BaseWall, 506, 330, 202, 45, 50),
            Prop(EnvironmentProp.BaseWall, 852, 465, 202, 45, 50),
            new(new(508, 158, 164, 71), 42, true, ObstacleKind.CargoContainer),
            new(new(888, 611, 164, 71), 42, true, ObstacleKind.CargoContainer),
            new(new(206, 351, 106, 59), 36, true, ObstacleKind.CargoContainer),
            new(new(1248, 430, 106, 59), 36, true, ObstacleKind.CargoContainer),
            Prop(EnvironmentProp.Server, 440, 590, 80, 104, 42),
            Prop(EnvironmentProp.Server, 1040, 146, 80, 104, 42)
        ],
        [
            Prop(EnvironmentProp.Fan, 66, 376, 62, 78, 3,
                vent: new(Vector2.UnitX, VentKind.Steam, 13, 3, 192, 52, 4)),
            Prop(EnvironmentProp.Fan, 1432, 386, 62, 78, 3,
                vent: new(-Vector2.UnitX, VentKind.Toxic, 17, 8, 205, 60, 4))
        ],
        [
            new(BarrelKind.Explosive, new(468, 282)), new(BarrelKind.Explosive, new(1092, 558)),
            new(BarrelKind.Gas, new(535, 518)), new(BarrelKind.Gas, new(1025, 322))
        ],
        [new(135, 125), new(135, 310), new(135, 530), new(135, 715)],
        [
            new(new(253, 248), WeaponKind.Scatter), new(new(1307, 592), WeaponKind.Scatter),
            new(new(345, 590), WeaponKind.Flame), new(new(1215, 250), WeaponKind.Flame),
            new(new(765, 240), WeaponKind.Grenade), new(new(795, 600), WeaponKind.Grenade)
        ],
        [new(478, 435), new(1082, 405), new(780, 335)],
        [new(731, 732), new(829, 108), new(283, 469), new(1277, 371)],
        [new(780, 420), new(1040, 397), new(783, 717), new(520, 443)],
        [
            new(new(352, 52, 74, 320), Hazard: true), new(new(1134, 468, 74, 320), Hazard: true),
            new(new(590, 58, 380, 724)), new(new(184, 389, 1192, 62))
        ]
    )
    {
        PipeRoutes = [new(new(72, 388), new(1, 0), 420, 82), new(new(1488, 390), new(-1, 0), 420, 86)],
        Doors = [new(762, 330, 36, 180)], DoorPhases = [3.7f]
    };

    // The largest map has two firing lanes through the furnace, plus routes behind both engines.
    private static ArenaLayout Foundry() => new(
        new(0, 0, 1960, 1060), new(247, 129, 83),
        [
            Prop(EnvironmentProp.FortifiedWall, 472, 284, 413, 62, 61),
            Prop(EnvironmentProp.FortifiedWall, 1075, 714, 413, 62, 61),
            Prop(EnvironmentProp.BaseWall, 1112, 274, 326, 50, 44),
            Prop(EnvironmentProp.BaseWall, 522, 736, 326, 50, 44),
            Prop(EnvironmentProp.Wall, 337, 324, 64, 144, 48),
            Prop(EnvironmentProp.Wall, 337, 592, 64, 144, 48),
            Prop(EnvironmentProp.Wall, 1559, 324, 64, 144, 48),
            Prop(EnvironmentProp.Wall, 1559, 592, 64, 144, 48),
            Prop(EnvironmentProp.Thruster, 830, 114, 300, 103, 55),
            Prop(EnvironmentProp.Thruster, 830, 843, 300, 103, 55),
            Prop(EnvironmentProp.Reactor, 715, 443, 128, 154, 72,
                reactorPulse: new(15, 5, 205)),
            Prop(EnvironmentProp.Core, 1117, 463, 128, 154, 72,
                reactorPulse: new(18, 4, 200)),
            Prop(EnvironmentProp.HeatExchanger, 518, 489, 129, 71, 16, blocksShots: false),
            Prop(EnvironmentProp.HeatExchanger, 1313, 500, 129, 71, 16, blocksShots: false)
        ],
        [
            Prop(EnvironmentProp.Fan, 608, 85, 100, 91, 4,
                vent: new(Vector2.UnitY, VentKind.Steam, 12, 4, 195, 54, 5)),
            Prop(EnvironmentProp.Fan, 1252, 884, 100, 91, 4,
                vent: new(-Vector2.UnitY, VentKind.Toxic, 16, 10, 220, 62, 5))
        ],
        [
            new(BarrelKind.Explosive, new(456, 389)), new(BarrelKind.Explosive, new(1504, 671)),
            new(BarrelKind.Acid, new(882, 397)), new(BarrelKind.Acid, new(1078, 663)),
            new(BarrelKind.Gas, new(462, 818)), new(BarrelKind.Gas, new(1498, 242))
        ],
        [new(173, 160), new(173, 410), new(173, 650), new(173, 900)],
        [
            new(new(338, 189), WeaponKind.Burst), new(new(1622, 871), WeaponKind.Burst),
            new(new(452, 671), WeaponKind.Scatter), new(new(1508, 389), WeaponKind.Scatter),
            new(new(746, 849), WeaponKind.Rocket), new(new(1214, 211), WeaponKind.Rocket),
            new(new(980, 372), WeaponKind.Grenade), new(new(980, 688), WeaponKind.Grenade)
        ],
        [new(577, 401), new(1383, 659), new(980, 610)],
        [new(624, 665), new(1336, 395), new(233, 535), new(1727, 525)],
        [new(980, 530), new(1450, 443), new(980, 777), new(510, 617)],
        [
            new(new(414, 234, 1132, 592)), new(new(680, 423, 600, 214), Hazard: true),
            new(new(796, 64, 368, 165), Hazard: true), new(new(796, 831, 368, 165), Hazard: true)
        ]
    )
    {
        PipeRoutes = [new(new(658, 95), new(1, 0), 420, 92), new(new(1298, 965), new(-1, 0), 420, 90)],
        Doors = [new(962, 415, 36, 190)], DoorPhases = [7.2f]
    };

    private static ArenaLayout LiftWorks() => new(
        new(0, 0, 1440, 800), new(244, 179, 71),
        [
            Prop(EnvironmentProp.BaseWall, 308, 220, 48, 132, 52),
            Prop(EnvironmentProp.BaseWall, 1084, 220, 48, 132, 52),
            Prop(EnvironmentProp.BaseWall, 308, 448, 48, 132, 52),
            Prop(EnvironmentProp.BaseWall, 1084, 448, 48, 132, 52),
            Prop(EnvironmentProp.Generator, 430, 66, 92, 82, 50),
            Prop(EnvironmentProp.Generator, 918, 66, 92, 82, 50),
            Prop(EnvironmentProp.Server, 430, 652, 92, 82, 44),
            Prop(EnvironmentProp.Server, 918, 652, 92, 82, 44),
            new(new(558, 498, 48, 34), 62, true, ObstacleKind.ReinforcedWall),
            new(new(834, 498, 48, 34), 62, true, ObstacleKind.ReinforcedWall)
        ],
        [
            Prop(EnvironmentProp.Fan, 110, 371, 76, 58, 4),
            Prop(EnvironmentProp.Fan, 1254, 371, 76, 58, 4)
        ],
        [new(BarrelKind.Explosive, new(590, 572)), new(BarrelKind.Explosive, new(850, 572))],
        [new(155, 110), new(155, 286), new(155, 514), new(155, 690)],
        [
            new(new(436, 400), WeaponKind.Scatter), new(new(1004, 400), WeaponKind.Scatter),
            new(new(630, 195), WeaponKind.Pulse), new(new(810, 195), WeaponKind.Burst),
            new(new(630, 605), WeaponKind.Grenade), new(new(810, 605), WeaponKind.Rocket)
        ],
        [new(475, 270), new(965, 270), new(720, 651)],
        [new(253, 195), new(1187, 195), new(253, 605), new(1187, 605)],
        [new(720, 400), new(720, 132), new(720, 690), new(451, 535)],
        [
            new(new(408, 185, 624, 422)),
            new(new(519, 260, 402, 84), Hazard: true),
            new(new(548, 480, 344, 76), Hazard: true),
            new(new(175, 370, 1090, 60))
        ]
    )
    {
        Barriers =
        [
            new(new(549, 284, 108, 27), 70, EnvironmentProp.LiftWall),
            new(new(666, 284, 108, 27), 26, EnvironmentProp.LiftCover, Phase: 1.15f),
            new(new(783, 284, 108, 27), 70, EnvironmentProp.LiftWall, Phase: 2.3f),
            new(new(606, 501, 228, 28), 62, EnvironmentProp.BreakawayWall, Health: 115)
        ]
    };

    private static SolidCube Prop(EnvironmentProp model, int x, int y, int width, int depth, float height,
        bool blocksShots = true, ReactorPulseSettings? reactorPulse = null, VentSettings? vent = null)
    {
        Rectangle bounds = new(x, y, width, depth);
        reactorPulse ??= model == EnvironmentProp.Reactor ? Level.CreateReactorPulseSettings(bounds) : null;
        return new(bounds, height, blocksShots, Model: model, ReactorPulse: reactorPulse, Vent: vent);
    }
}

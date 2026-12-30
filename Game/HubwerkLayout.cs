using Microsoft.Xna.Framework;

namespace VoidRelay;

internal enum HubwerkStage { Approach, Power, Access, Boss, Complete }
internal enum ScoreCue { Exploration, Combat, Boss }

internal static class HubwerkLayout
{
    public const int Mission = CoopCampaigns.Hubwerk;
    public const string Title = "STOERFALL IM HUBWERK";
    public static readonly Color Accent = new(244, 179, 71);
    public static readonly Rectangle Floor = new(0, 0, 2560, 760);
    public const int TrainingEnd = 665;
    public const int FightStart = 945;
    public const int BossRoomStart = 1610;
    public static readonly Vector2 BossSpawn = new(2305, 380);
    public static readonly Vector2[] PowerPads = [new(1160, 250), new(1160, 510)];
    public const float PadRadius = 46;
    public const float PadHold = 1.25f;

    public static Rectangle[] Gates() => [new(825, 230, 36, 300), new(1610, 220, 36, 320)];

    public static SolidCube[] Obstacles() =>
    [
        new(new(305, 83, 106, 92), 53, true, Model: EnvironmentProp.HeatExchanger),
        new(new(290, 585, 112, 90), 54, true, Model: EnvironmentProp.Generator),
        new(new(1020, 95, 92, 83), 47, true, Model: EnvironmentProp.Console),
        new(new(1020, 582, 92, 83), 47, true, Model: EnvironmentProp.Console),
        new(new(1275, 333, 164, 54), 52, true, Model: EnvironmentProp.BaseWall),
        new(new(1490, 120, 71, 88), 58, true, Model: EnvironmentProp.Server),
        new(new(1490, 552, 71, 88), 58, true, Model: EnvironmentProp.Server),
        new(new(1755, 88, 143, 45), 47, true, Model: EnvironmentProp.BaseWall),
        new(new(1755, 627, 143, 45), 47, true, Model: EnvironmentProp.BaseWall),
        new(new(2380, 90, 98, 91), 60, true, Model: EnvironmentProp.Thruster),
        new(new(2380, 579, 98, 91), 60, true, Model: EnvironmentProp.Thruster)
    ];

    public static BarrierLayout[] Barriers() =>
    [
        new(new(474, 218, 27, 105), 68, EnvironmentProp.LiftWall),
        new(new(474, 328, 27, 104), 25, EnvironmentProp.LiftCover, Phase: 1.15f),
        new(new(474, 437, 27, 105), 68, EnvironmentProp.LiftWall, Phase: 2.3f),
        new(new(1884, 195, 32, 235), 74, EnvironmentProp.LiftWall, BossGroup: 0),
        new(new(1884, 487, 32, 118), 74, EnvironmentProp.LiftWall, BossGroup: 0),
        new(new(2069, 155, 32, 137), 74, EnvironmentProp.LiftWall, BossGroup: 1),
        new(new(2069, 350, 32, 246), 74, EnvironmentProp.LiftWall, BossGroup: 1)
    ];

    public static WeaponSpawn[] Loot() =>
    [
        new(new(280, 345), WeaponKind.Burst), new(new(280, 415), WeaponKind.Scatter),
        new(new(1460, 390), WeaponKind.Arc), new(new(1525, 340), WeaponKind.Rail),
        new(new(1755, 475), WeaponKind.Rocket)
    ];
}

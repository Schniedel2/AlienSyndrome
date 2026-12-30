namespace VoidRelay;

internal enum BotStyle { Aggressive, Defensive, Skirmisher, Scavenger, Marksman, Erratic, Heavy, Opportunist }

internal sealed record BotCharacter(
    string Name,
    BotStyle Style,
    float PreferredDistance,
    float RetreatHealth,
    float RetreatStrength,
    float StrafeAmplitude,
    float StrafeRate,
    float AimError,
    float PickupHealthThreshold,
    float PickupRadius,
    float PickupBias,
    float SpeedMultiplier,
    int Strength)
{
    private static readonly BotCharacter[] Roster =
    [
        new("ROOK", BotStyle.Aggressive, 175, 20, .15f, .34f, 1.55f, .17f, 36, 250, .25f, 1.10f, 4),
        new("VESPER", BotStyle.Defensive, 345, 72, .68f, .54f, 1.20f, .08f, 72, 420, .78f, .96f, 3),
        new("MAKO", BotStyle.Skirmisher, 255, 34, .30f, 1.03f, 2.05f, .12f, 48, 320, .42f, 1.08f, 4),
        new("PATCH", BotStyle.Scavenger, 315, 55, .50f, .48f, 1.35f, .15f, 82, 560, 1.35f, 1.00f, 2),
        new("HAWKE", BotStyle.Marksman, 405, 38, .24f, .30f, 1.00f, .045f, 50, 280, .25f, .95f, 5),
        new("JINX", BotStyle.Erratic, 225, 28, .20f, 1.32f, 3.25f, .21f, 42, 300, .38f, 1.12f, 3),
        new("BASTION", BotStyle.Heavy, 215, 44, .42f, .24f, .86f, .14f, 58, 350, .52f, .84f, 2),
        new("NYX", BotStyle.Opportunist, 290, 48, .43f, .76f, 1.78f, .09f, 64, 500, 1.05f, 1.04f, 4)
    ];

    public static BotCharacter ForSlot(int slot) => Roster[Math.Abs(slot) % Roster.Length];
}

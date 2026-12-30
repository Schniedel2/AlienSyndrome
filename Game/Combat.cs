using Microsoft.Xna.Framework;

namespace VoidRelay;

internal enum WeaponKind { Pulse, Burst, Scatter, Rail, Flame, Arc, Rocket, Spore, Grenade, LaserMinigun }
internal enum ShieldKind { None, Reflector, RotatingRing, Buffer, Directional }

internal readonly record struct ShieldInfo(string Name, Color Color, float Duration, float MaxHealth, string Description);

internal static class Shields
{
    public const float CenterHeight = 28;

    public static float Radius(ShieldKind kind) => kind switch
    {
        ShieldKind.Directional => 63,
        ShieldKind.RotatingRing => 43,
        _ => 38
    };
    private static readonly ShieldInfo[] Catalog =
    {
        new("KEIN SCHILD", Microsoft.Xna.Framework.Color.White, 0, 0, ""),
        new("REFLEKTOR", new(72, 239, 255), 4.2f, 100, "Reflektiert frontale Treffer; jeder Treffer kostet Schild-HP."),
        new("ROTORSCHILD", new(135, 255, 104), 5.2f, 0, "Haelt 5,2 Sekunden; jeder Treffer oeffnet dort eine 30-Grad-Luecke."),
        new("HP-PUFFER", new(255, 211, 92), 8f, 100, "Absorbiert bis zu 100 Trefferpunkte und bleibt bis zu acht Sekunden aktiv."),
        new("FRONTSCHILD", new(255, 119, 68), 4.2f, 100, "Schuetzt einen 180-Grad-Bereich und Mitspieler dahinter.")
    };
    private static readonly ShieldKind[] Kinds = Enum.GetValues<ShieldKind>()
        .Where(kind => kind != ShieldKind.None).ToArray();

    static Shields()
    {
        if (Catalog.Length != Enum.GetValues<ShieldKind>().Length)
            throw new InvalidOperationException("Jeder Schildtyp braucht einen ShieldInfo-Eintrag samt Hilfe-Text.");
    }

    public static IReadOnlyList<ShieldKind> All => Kinds;
    public static ShieldInfo Get(ShieldKind kind) => Catalog[(int)kind];
    public static string Name(ShieldKind kind) => Get(kind).Name;
    public static Color Color(ShieldKind kind) => Get(kind).Color;
    public static float Duration(ShieldKind kind) => Get(kind).Duration;
    public static float MaxHealth(ShieldKind kind) => Get(kind).MaxHealth;
    public static bool HasHealth(ShieldKind kind) => Get(kind).MaxHealth > 0;
    public static string Description(ShieldKind kind) => Get(kind).Description;
}

internal readonly record struct Weapon(string Name, Color Color, float Cadence, float Speed,
    float Damage, float Life, int Pellets = 1, float Spread = 0, float Radius = 4, int Pierce = 0,
    int ChainTargets = 2, float BlastRadius = 125, string Description = "");

internal static class Weapons
{
    private static readonly WeaponKind[] Kinds = Enum.GetValues<WeaponKind>();
    private static readonly Weapon[] Catalog =
    [
        new("PULSE", new(90, 241, 255), .18f, 790, 23, .87f,
            Description: "Zuverlaessige Praezisionswaffe mit gleichmaessigem Feuer."),
        new("BURST SMG", new(88, 218, 255), .085f, 875, 13, .92f, Spread: .12f,
            Description: "Sehr hohe Feuerrate mit leichtem Streukegel."),
        new("SCATTER", new(255, 204, 94), .56f, 755, 16, .42f, 7, .56f,
            Description: "Feuert sieben Projektile fuer hohen Nahbereichsschaden."),
        new("RAIL LANCE", new(250, 104, 255), .82f, 1570, 77, .9f, Radius: 5, Pierce: 3,
            Description: "Starker Schuss, der mehrere Gegner durchdringen kann."),
        new("FLAMMENWERFER", new(255, 116, 44), .065f, 430, 5, .31f, 3, .34f, Radius: 8,
            Description: "Kurzer Feuerstrom mit dichter Streuung."),
        new("ARC COIL", new(150, 127, 255), .36f, 915, 29, .59f, Radius: 8,
            Description: "Treffer springen als Kettenblitz auf nahe Gegner."),
        new("STARBREAKER", new(255, 202, 124), .83f, 492, 67, 1.12f, Radius: 8,
            Description: "Rakete mit starkem Explosions- und Flaechenschaden."),
        new("SPORE", new(255, 76, 135), .7f, 370, 13, 3.6f, Radius: 7,
            Description: "Langsames Projektil mit langer Flugzeit und Reichweite."),
        new("GRANATPISTOLE", new(255, 171, 73), .58f, 252.5f, 48, 1.48f, Radius: 8, BlastRadius: 138,
            Description: "Fliegt ueber niedrige Hindernisse. Explodiert nach Zuendzeit, auch am Schild."),
        new("LASER-MINIGUN", new(255, 62, 76), .052f, 1480, 10, 1.55f, Spread: .22f, Radius: 3.8f,
            Description: "Hohe Feuerrate und Reichweite. In Schaltersturm exklusiv fuer Blau.")
    ];

    static Weapons()
    {
        if (Catalog.Length != Kinds.Length || Catalog.Any(weapon => string.IsNullOrWhiteSpace(weapon.Description)))
            throw new InvalidOperationException("Jede Waffe braucht einen Weapons-Katalogeintrag mit Hilfe-Text.");
    }

    public const int MaxUpgradeLevel = 3;
    private static readonly string[] Tiers = ["MK I", "MK II", "MK III", "MK IV"];

    public static IReadOnlyList<WeaponKind> All => Kinds;
    public static Weapon Get(WeaponKind kind) => Catalog[(int)kind];
    public static string Tier(int level) => Tiers[Math.Clamp(level, 0, MaxUpgradeLevel)];
    public static string UpgradeEffect(WeaponKind kind) => kind switch
    {
        WeaponKind.Pulse => "FEUERRATE +",
        WeaponKind.Burst => "SCHADEN + / STREUUNG -",
        WeaponKind.Scatter => "PROJEKTILE +2",
        WeaponKind.Rail => "DURCHSCHLAG +1",
        WeaponKind.Flame => "FLAMMENRADIUS + / REICHWEITE +",
        WeaponKind.Arc => "KETTENSPRUNG +1",
        WeaponKind.Rocket => "EXPLOSIONSRADIUS +",
        WeaponKind.Grenade => "DETONATIONSRADIUS +",
        WeaponKind.LaserMinigun => "FEUERRATE + / REICHWEITE +",
        _ => "SPORREICHWEITE + / TEMPO +"
    };

    public static Weapon Get(WeaponKind kind, int upgradeLevel)
    {
        var weapon = Get(kind);
        int level = Math.Clamp(upgradeLevel, 0, MaxUpgradeLevel);
        return kind switch
        {
            WeaponKind.Pulse => weapon with { Cadence = weapon.Cadence * MathF.Pow(.9f, level) },
            WeaponKind.Burst => weapon with
            {
                Damage = weapon.Damage + 2.5f * level,
                Spread = Math.Max(.035f, weapon.Spread - .022f * level)
            },
            WeaponKind.Scatter => weapon with { Pellets = weapon.Pellets + level * 2 },
            WeaponKind.Rail => weapon with { Pierce = weapon.Pierce + level },
            WeaponKind.Flame => weapon with
            {
                Life = weapon.Life + .12f * level,
                Radius = weapon.Radius + 1.7f * level
            },
            WeaponKind.Arc => weapon with { ChainTargets = weapon.ChainTargets + level },
            WeaponKind.Rocket => weapon with { BlastRadius = weapon.BlastRadius + level * 24 },
            WeaponKind.Grenade => weapon with { BlastRadius = weapon.BlastRadius + level * 22 },
            WeaponKind.LaserMinigun => weapon with
            {
                Cadence = weapon.Cadence * MathF.Pow(.94f, level),
                Life = weapon.Life + .15f * level
            },
            WeaponKind.Spore => weapon with { Life = weapon.Life + .35f * level, Speed = weapon.Speed + 35 * level },
            _ => weapon
        };
    }
}

internal static class WeaponRig
{
    public const float ModelScale = 1.55f;
    // UI angle is measured above the floor: 90 degrees is a straight top-down view.
    public static int CameraAngleDegrees { get; set; } = 60;
    public static float CameraTilt => MathHelper.ToRadians(90 - CameraAngleDegrees);
    public static readonly Vector3 MarinePrimaryHand = new(7, 11, -2.8f);
    public static readonly Vector3 WeaponHand = Vector3.Zero;
    public static readonly Vector3 WeaponMuzzle = new(0, 0, -12.5f);

    public static Vector2 MuzzleScreenOffset(Vector2 aim)
    {
        Vector2 side = new(-aim.Y, aim.X);
        float forward = (WeaponHand.Z - WeaponMuzzle.Z - MarinePrimaryHand.Z) * ModelScale +
            (MarinePrimaryHand.Y + WeaponMuzzle.Y - WeaponHand.Y) * ModelScale * MathF.Sin(CameraTilt);
        return aim * forward + side * (MarinePrimaryHand.X * ModelScale);
    }
}

internal abstract class Target(Vector2 position, float radius, float health)
{
    public float NextAcidHit;
    public Vector2 Position = position;
    public Vector2 Aim = Vector2.UnitX;
    public readonly float Radius = radius;
    public float MaxHealth { get; set; } = health;
    public float Health = health;
    public float HitFlash;
    public bool Alive => Health > 0;
}

internal sealed class Fighter(int slot, bool bot, Vector2 position) : Target(position, 18, 100)
{
    private static readonly Color[] Colors =
    [
        new(70, 240, 255), new(255, 200, 89), new(170, 116, 255), new(111, 246, 163),
        new(255, 111, 135), new(110, 174, 255), new(255, 154, 75), new(117, 232, 195)
    ];
    private static readonly Color[] TeamColors =
    [
        new(68, 153, 255), new(255, 76, 91), new(62, 218, 125), new(255, 205, 72)
    ];

    public readonly int Slot = slot;
    public int Team { get; init; } = slot % 2;
    public bool Bot { get; } = bot;
    public Color Color => Colors[Slot];
    public Color TeamColor => TeamColorFor(Team);
    public BotCharacter? BotProfile { get; } = bot ? BotCharacter.ForSlot(slot) : null;
    public string Name { get; set; } = bot ? BotCharacter.ForSlot(slot).Name : $"P{slot + 1}";
    public static Color ColorForSlot(int slot) => Colors[slot];
    public static Color TeamColorFor(int team) => TeamColors[Math.Clamp(team, 0, TeamColors.Length - 1)];
    public static string TeamName(int team) => team switch
    {
        0 => "BLAU",
        1 => "ROT",
        2 => "GRUEN",
        3 => "GELB",
        _ => "TEAM"
    };
    public WeaponKind Weapon;
    public float Cooldown;
    public float Recoil;
    public float PingTime;
    public float Invulnerable;
    public float SpawnSafeTime;
    public float Respawn;
    public bool Juggernaut;
    public float Revive;
    public int Points;
    public float Walk;
    public ShieldKind Shield;
    public float ShieldTime;
    public float ShieldHealth;
    public float ShieldFlash;
    public readonly List<float> ShieldGaps = [];
    private readonly int[] weaponUpgrades = new int[Enum.GetValues<WeaponKind>().Length];

    public int UpgradeLevel(WeaponKind kind) => weaponUpgrades[(int)kind];

    public bool TryUpgrade(WeaponKind kind, out int level)
    {
        int index = (int)kind;
        if (weaponUpgrades[index] >= Weapons.MaxUpgradeLevel)
        {
            level = weaponUpgrades[index];
            return false;
        }
        level = ++weaponUpgrades[index];
        return true;
    }
}

internal sealed class Alien(AlienKind kind, Vector2 position, float health)
    : Target(position, kind switch
    {
        AlienKind.Colossus => LeviathanLayout.ColossusRadius,
        AlienKind.Riftweaver => 42, AlienKind.Nebelrochen => 40, AlienKind.Oculith => 15,
        AlienKind.Bastion => 58, AlienKind.Prism => 45, AlienKind.Warden => 53, AlienKind.Titan => 49,
        AlienKind.Sentinel => 37, AlienKind.Skitter => 12, _ => 18
    }, health)
{
    public AlienKind Kind { get; } = kind;
    public float Cooldown;
    public float Animation;
    public float MoveBlend;
    public float AttackMotion;
    public float Telegraph;
    public Vector2 AttackDirection;
    public int Pattern;
    public bool ColossusExposed => Kind == AlienKind.Colossus &&
        (Telegraph is > 0 and <= .48f || Pattern > 0 && Telegraph <= 0 && Cooldown > .85f);
    public bool IsBoss => BossKind(Kind);
    public static bool BossKind(AlienKind kind) => kind is AlienKind.Sentinel or AlienKind.Warden or AlienKind.Titan
        or AlienKind.Bastion or AlienKind.Prism or AlienKind.Colossus or AlienKind.Riftweaver or AlienKind.Nebelrochen;
    public string Name => Kind switch
    {
        AlienKind.Sentinel => "SENTINEL", AlienKind.Titan => "TITAN",
        AlienKind.Bastion => "BASTION", AlienKind.Prism => "PRISMA", AlienKind.Colossus => "KOLOSS",
        AlienKind.Riftweaver => "RIFTWEBER", AlienKind.Nebelrochen => "NEBELROCHEN", _ => "WARDEN"
    };

    public Color Color => Kind switch
    {
        AlienKind.Drone => new(104, 255, 142),
        AlienKind.Skitter => new(255, 172, 81),
        AlienKind.Spitter => new(179, 111, 255),
        AlienKind.Sentinel => new(255, 180, 76),
        AlienKind.Titan => new(112, 218, 255),
        AlienKind.Bastion => new(255, 142, 65),
        AlienKind.Colossus => new(255, 179, 87),
        AlienKind.Prism => new(198, 102, 255),
        AlienKind.Oculith => new(192, 220, 86),
        AlienKind.Riftweaver => new(112, 220, 115),
        AlienKind.Nebelrochen => new(238, 105, 190),
        _ => new(255, 62, 128)
    };
}

internal sealed class Shot(Fighter? owner, WeaponKind kind, Vector2 position, Vector2 direction,
    float speedScale, float damageScale, int variant, int upgradeLevel = 0)
{
    private readonly Weapon weapon = Weapons.Get(kind, upgradeLevel);
    public Fighter? Owner { get; set; } = owner;
    public WeaponKind Kind { get; } = kind;
    public Vector2 Position = position;
    public bool Fresh = true;
    public Vector2 Velocity = direction * Weapons.Get(kind, upgradeLevel).Speed * speedScale;
    public float Life = Weapons.Get(kind, upgradeLevel).Life;
    public float TrailTimer;
    public float Altitude = kind == WeaponKind.Grenade ? 5 : 0;
    public float VerticalVelocity = kind == WeaponKind.Grenade ? 430 : 0;
    public bool Grounded;
    public readonly int Variant = variant;
    public float Radius => weapon.Radius;
    public float Damage => weapon.Damage * damageScale;
    public int Pierces = Weapons.Get(kind, upgradeLevel).Pierce;
    public int ChainTargets => weapon.ChainTargets;
    public float BlastRadius => weapon.BlastRadius;
    public HashSet<Target>? Hits;
}

internal sealed class Pickup(Vector2 position, WeaponKind? weapon, float delay = 0)
{
    public Vector2 Position { get; } = position;
    public WeaponKind? Weapon { get; } = weapon;
    public float Wait = delay;
    public bool Permanent;
    public bool UpgradeOnly;
    public ShieldKind Shield { get; init; }
    public int? Team { get; init; }
    public int? ReservedSlot { get; init; }
}

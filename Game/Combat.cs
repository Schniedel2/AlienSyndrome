using Microsoft.Xna.Framework;

namespace VoidRelay;

internal enum WeaponKind { Pulse, Burst, Scatter, Rail, Flame, Arc, Rocket, Spore }

internal readonly record struct Weapon(string Name, Color Color, float Cadence, float Speed,
    float Damage, float Life, int Pellets = 1, float Spread = 0, float Radius = 4, int Pierce = 0,
    int ChainTargets = 2, float BlastRadius = 125);

internal static class Weapons
{
    private static readonly Weapon[] Catalog =
    [
        new("PULSE", new(90, 241, 255), .18f, 790, 23, .87f),
        new("BURST SMG", new(88, 218, 255), .085f, 875, 13, .92f, Spread: .12f),
        new("SCATTER", new(255, 204, 94), .56f, 755, 16, .42f, 7, .56f),
        new("RAIL LANCE", new(250, 104, 255), .82f, 1570, 77, .9f, Radius: 5, Pierce: 3),
        new("FLAMMENWERFER", new(255, 116, 44), .065f, 430, 5, .31f, 3, .34f, Radius: 8),
        new("ARC COIL", new(150, 127, 255), .36f, 915, 29, .59f, Radius: 8),
        new("STARBREAKER", new(255, 202, 124), .83f, 492, 67, 1.12f, Radius: 8),
        new("SPORE", new(255, 76, 135), .7f, 370, 13, 3.6f, Radius: 7)
    ];

    public const int MaxUpgradeLevel = 3;
    private static readonly string[] Tiers = ["MK I", "MK II", "MK III", "MK IV"];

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
            WeaponKind.Spore => weapon with { Life = weapon.Life + .35f * level, Speed = weapon.Speed + 35 * level },
            _ => weapon
        };
    }
}

internal static class WeaponRig
{
    public const float ModelScale = 1.55f;
    public const float CameraTilt = .52f;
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
    public Vector2 Position = position;
    public Vector2 Aim = Vector2.UnitX;
    public readonly float Radius = radius;
    public readonly float MaxHealth = health;
    public float Health = health;
    public float HitFlash;
    public bool Alive => Health > 0;
}

internal sealed class Fighter(int slot, int? device, Vector2 position) : Target(position, 18, 100)
{
    private static readonly Color[] Colors =
    [
        new(70, 240, 255), new(255, 200, 89), new(170, 116, 255), new(111, 246, 163),
        new(255, 111, 135), new(110, 174, 255), new(255, 154, 75), new(117, 232, 195)
    ];

    public readonly int Slot = slot;
    public readonly int? Device = device;
    public readonly int Team = slot % 2;
    public bool Bot => Device is null;
    public Color Color => Colors[Slot];
    public string Name => Bot ? $"BOT {Slot + 1}" : $"P{Slot + 1}";
    public WeaponKind Weapon;
    public float Cooldown;
    public float Recoil;
    public float PingTime;
    public float Invulnerable;
    public float Respawn;
    public float Revive;
    public int Points;
    public float Walk;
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
    : Target(position, kind switch { AlienKind.Warden => 53, AlienKind.Sentinel => 37, AlienKind.Skitter => 12, _ => 18 }, health)
{
    public AlienKind Kind { get; } = kind;
    public float Cooldown;
    public float Animation;
    public float MoveBlend;
    public float AttackMotion;
    public float Telegraph;
    public Vector2 AttackDirection;
    public int Pattern;
    public bool IsBoss => Kind is AlienKind.Sentinel or AlienKind.Warden;
    public string Name => Kind == AlienKind.Sentinel ? "SENTINEL" : "WARDEN";

    public Color Color => Kind switch
    {
        AlienKind.Drone => new(104, 255, 142),
        AlienKind.Skitter => new(255, 172, 81),
        AlienKind.Spitter => new(179, 111, 255),
        AlienKind.Sentinel => new(255, 180, 76),
        _ => new(255, 62, 128)
    };
}

internal sealed class Shot(Fighter? owner, WeaponKind kind, Vector2 position, Vector2 direction,
    float speedScale, float damageScale, int variant, int upgradeLevel = 0)
{
    private readonly Weapon weapon = Weapons.Get(kind, upgradeLevel);
    public Fighter? Owner { get; } = owner;
    public WeaponKind Kind { get; } = kind;
    public Vector2 Position = position;
    public bool Fresh = true;
    public Vector2 Velocity = direction * Weapons.Get(kind, upgradeLevel).Speed * speedScale;
    public float Life = Weapons.Get(kind, upgradeLevel).Life;
    public float TrailTimer;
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
}

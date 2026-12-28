using System.Collections.Immutable;

namespace Liero.Core;

/// <summary>What makes one weapon different from another. Add a weapon by adding it to <see cref="All"/>.</summary>
public sealed record Weapon
{
    /// <summary>One big blast, then a second to reload.</summary>
    public static readonly Weapon Bazooka = new()
    {
        Name = "Bazooka",
        FireDelay = 1,
        Speed = 3000,
        Gravity = 20,
        BlastRadius = 21,
        BlastDamage = 60,
        MagazineSize = 1,
        Cooldown = 60,
    };

    public static readonly Weapon MachineGun = new()
    {
        Name = "Light machine gun",
        FireDelay = 6,
        Speed = 5000,
        Gravity = 5,
        Spread = 20,
        BlastRadius = 4,
        HitDamage = 6,
    };

    /// <summary>Sprays bullets for three seconds, then has to cool down for three.</summary>
    public static readonly Weapon HeavyMachineGun = new()
    {
        Name = "Heavy machine gun",
        FireDelay = 2,
        Speed = 5000,
        Gravity = 5,
        Spread = 60,
        BlastRadius = MachineGun.BlastRadius,
        HitDamage = 4,
        MagazineSize = 90,
        Cooldown = 180,
    };

    /// <summary>A cone of pellets: strong up close, weak far away.</summary>
    public static readonly Weapon Shotgun = new()
    {
        Name = "Shotgun",
        FireDelay = 45,
        Speed = 5000,
        Gravity = 5,
        Spread = 80,
        Pellets = 8,
        BlastRadius = 4,
        HitDamage = 7,
    };

    /// <summary>Kills a healthy worm in one shot if 10 of the 12 pellets hit, but takes two seconds to reload.</summary>
    public static readonly Weapon HeavyShotgun = new()
    {
        Name = "Heavy shotgun",
        FireDelay = 1,
        Speed = 5000,
        Gravity = 5,
        Spread = 80,
        Pellets = 12,
        BlastRadius = 5,
        HitDamage = 10,
        MagazineSize = 1,
        Cooldown = 120,
    };

    /// <summary>Bounces around corners, flies past worms, and explodes after two seconds.</summary>
    public static readonly Weapon Grenade = new()
    {
        Name = "Grenade",
        FireDelay = 1,
        Speed = 2600,
        Gravity = 45,
        Bounce = 55,
        Fuse = 120,
        BlastRadius = 24,
        BlastDamage = 75,
        MagazineSize = 1,
        Cooldown = 90,
    };

    /// <summary>Sticks where it lands and waits for a worm to come near. Its owner is not safe either.</summary>
    public static readonly Weapon Mine = new()
    {
        Name = "Mine",
        FireDelay = 15,
        Speed = 800,
        Gravity = 60,
        TriggerRadius = 10,
        ArmDelay = 60,
        MaxPlaced = 3,
        BlastRadius = 21,
        BlastDamage = 110,
        MagazineSize = 1,
        Cooldown = 120,
    };

    /// <summary>Every weapon in the game.</summary>
    public static readonly ImmutableArray<Weapon> All = [MachineGun, Bazooka, HeavyMachineGun, Shotgun, HeavyShotgun, Grenade, Mine];

    /// <summary>The weapons in crates, unless the world is told otherwise.</summary>
    public static readonly ImmutableArray<Weapon> InCrates = [Bazooka, HeavyMachineGun, Shotgun, HeavyShotgun, Grenade, Mine];

    /// <summary>What a worm carries when it starts, unless the world is told otherwise.</summary>
    public static readonly ImmutableArray<Weapon> AtStart = [MachineGun];

    public required string Name { get; init; }

    /// <summary>Ticks between two shots.</summary>
    public required int FireDelay { get; init; }

    public required int Speed { get; init; }

    public required int Gravity { get; init; }

    /// <summary>Shots before the weapon must cool down, or 0 if it never has to.</summary>
    public int MagazineSize { get; init; }

    /// <summary>Ticks it takes an empty weapon to fill up again.</summary>
    public int Cooldown { get; init; }

    /// <summary>How far a shot can stray from the aim, in tenths of a degree.</summary>
    public int Spread { get; init; }

    /// <summary>How many projectiles one shot sends out. Each strays on its own.</summary>
    public int Pellets { get; init; } = 1;

    /// <summary>Percent of its speed it keeps when it bounces, or 0 if it does not bounce.</summary>
    public int Bounce { get; init; }

    /// <summary>Ticks until it explodes by itself, or 0 if it never does.</summary>
    public int Fuse { get; init; }

    /// <summary>How close a worm must come to set it off, in cells, or 0 if it does not wait for worms.</summary>
    public int TriggerRadius { get; init; }

    /// <summary>Ticks from landing until it reacts to worms.</summary>
    public int ArmDelay { get; init; }

    /// <summary>How many a player can have on the map. Placing one more sets off the oldest. 0 means no limit.</summary>
    public int MaxPlaced { get; init; }

    /// <summary>Whether it explodes when it hits a worm. Grenades and mines fly past worms.</summary>
    internal bool ExplodesOnHit => Fuse == 0 && TriggerRadius == 0;

    /// <summary>The size of the hole a shot makes, in cells.</summary>
    public required int BlastRadius { get; init; }

    /// <summary>Damage in the middle of the blast. It fades to nothing at the edge.</summary>
    public int BlastDamage { get; init; }

    /// <summary>Extra damage to a worm the shot hits directly.</summary>
    public int HitDamage { get; init; }
}

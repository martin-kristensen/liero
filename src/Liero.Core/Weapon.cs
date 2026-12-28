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

    /// <summary>Every weapon in the game.</summary>
    public static readonly ImmutableArray<Weapon> All = [Bazooka, MachineGun, HeavyMachineGun];

    /// <summary>The weapons that can be in a crate.</summary>
    public static readonly ImmutableArray<Weapon> InCrates = [Bazooka, HeavyMachineGun];

    /// <summary>What a worm carries when it starts, and when it comes back after dying.</summary>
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

    /// <summary>The size of the hole a shot makes, in cells.</summary>
    public required int BlastRadius { get; init; }

    /// <summary>Damage in the middle of the blast. It fades to nothing at the edge.</summary>
    public int BlastDamage { get; init; }

    /// <summary>Extra damage to a worm the shot hits directly.</summary>
    public int HitDamage { get; init; }
}

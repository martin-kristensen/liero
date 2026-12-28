using System.Collections.Immutable;

namespace Liero.Core;

/// <summary>What makes one weapon different from another. Add a weapon by adding it to <see cref="All"/>.</summary>
public sealed record Weapon
{
    public static readonly Weapon Bazooka = new()
    {
        Name = "Bazooka",
        FireDelay = 40,
        Speed = 3000,
        Gravity = 20,
        BlastRadius = 14,
        BlastDamage = 60,
    };

    public static readonly Weapon MachineGun = new()
    {
        Name = "Light machine gun",
        FireDelay = 6,
        Speed = 5000,
        Gravity = 5,
        Spread = 20,
        BlastRadius = 3,
        HitDamage = 6,
    };

    /// <summary>Every weapon in the game. Worms start with only the machine gun.</summary>
    public static readonly ImmutableArray<Weapon> All = [Bazooka, MachineGun];

    public required string Name { get; init; }

    /// <summary>Ticks between two shots.</summary>
    public required int FireDelay { get; init; }

    public required int Speed { get; init; }

    public required int Gravity { get; init; }

    /// <summary>How far a shot can stray from the aim, in tenths of a degree.</summary>
    public int Spread { get; init; }

    /// <summary>The size of the hole a shot makes, in cells.</summary>
    public required int BlastRadius { get; init; }

    /// <summary>Damage in the middle of the blast. It fades to nothing at the edge.</summary>
    public int BlastDamage { get; init; }

    /// <summary>Extra damage to a worm the shot hits directly.</summary>
    public int HitDamage { get; init; }
}

namespace Liero.Core;

public enum GameEventKind
{
    ShotFired,

    /// <summary>A player pressed or held fire while the weapon was cooling down.</summary>
    TriedToFire,

    /// <summary>A player began to reload before the weapon was empty.</summary>
    Reloading,

    Exploded,
    Bounced,
    MineArmed,
    Dug,

    /// <summary>A shot left a blob of dirt.</summary>
    DirtAdded,
    Jumped,
    RopeThrown,
    RopeAttached,
    WeaponPickedUp,
    HealthPickedUp,
    PowerUpPickedUp,
    WormHurt,
    WormDied,
    WormRespawned,
    RoundWon,
}

/// <summary>
/// Something that happened during one tick, for sounds and effects. Events never change the game,
/// so they are not part of the checksum.
/// </summary>
/// <param name="Weapon">The weapon involved, for shots, attempts to fire, reloads, explosions, bounces and pickups.</param>
/// <param name="Worm">The worm it happened to, for jumps, wounds, pickups and deaths.</param>
/// <param name="Amount">Cells of dirt removed by an explosion, a beam or digging, health lost or won back by a worm, or its new level
/// of a power-up.</param>
/// <param name="BeamEnd">How far the beam came, for shots that are beams.</param>
/// <param name="HitDirection">Which way the hit went, for wounds and deaths. Its length means nothing.</param>
/// <param name="PowerUp">What was in the crate, for power-ups.</param>
public readonly record struct GameEvent(
    GameEventKind Kind,
    Vector Position,
    Weapon? Weapon = null,
    Worm? Worm = null,
    int Amount = 0,
    Vector? BeamEnd = null,
    PowerUp? PowerUp = null,
    Vector HitDirection = default);

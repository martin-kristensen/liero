namespace Liero.Core;

public enum GameEventKind
{
    ShotFired,

    /// <summary>A player pressed or held fire while the weapon was cooling down.</summary>
    TriedToFire,

    /// <summary>A player began to reload before the weapon was empty.</summary>
    Reloading,

    Exploded,

    /// <summary>Poison gas touched fire and explodes.</summary>
    GasExploded,
    Bounced,
    MineArmed,

    /// <summary>Explosives count down.</summary>
    Beeped,

    /// <summary>A shot that flies on made a piece of tunnel.</summary>
    Drilled,
    Dug,

    /// <summary>A shot left a blob of dirt.</summary>
    DirtAdded,
    Jumped,

    /// <summary>A worm or a shot hit the surface of water.</summary>
    Splashed,

    /// <summary>A worm or a shot hit the surface of lava.</summary>
    SplashedInLava,

    /// <summary>Lava turned some water into steam.</summary>
    Evaporated,
    RopeThrown,
    RopeAttached,
    WeaponPickedUp,
    HealthPickedUp,
    PowerUpPickedUp,
    CrateHit,
    CrateDestroyed,
    WormHurt,

    /// <summary>A worm lost health to poison. There is no wound, so there is no blood.</summary>
    PoisonHurt,

    /// <summary>A shield took damage, and there is some of it left.</summary>
    ShieldHit,

    /// <summary>A shield took damage, and now it is gone.</summary>
    ShieldBroken,

    /// <summary>A shield starts to come back.</summary>
    ShieldRefilling,

    /// <summary>A worm hit the ground so hard that it hurt.</summary>
    LandedHard,

    WormDied,
    WormRespawned,

    /// <summary>In a gun game, a worm got a kill with a weapon and has lost it.</summary>
    WeaponFinished,

    /// <summary>In a gun game, a worm killed itself and needs another kill with the weapon it finished last.</summary>
    WeaponBroughtBack,

    /// <summary>A worm came back without one of the weapons it had found.</summary>
    WeaponLost,

    /// <summary>A worm took another worm's flag.</summary>
    FlagTaken,

    /// <summary>The worm that carried a flag died.</summary>
    FlagDropped,

    /// <summary>A flag went home, because its owner touched it or because nobody did for a long time.</summary>
    FlagReturned,

    /// <summary>A worm brought another worm's flag to its own platform.</summary>
    FlagCaptured,
    RoundWon,
}

/// <summary>
/// Something that happened during one tick, for sounds and effects. Events never change the game,
/// so they are not part of the checksum.
/// </summary>
/// <param name="Weapon">The weapon involved, for shots, attempts to fire, reloads, explosions, bounces, pickups and finished weapons.</param>
/// <param name="Worm">The worm it happened to, for jumps, wounds, pickups, deaths, finished weapons and flags.</param>
/// <param name="Amount">Cells of dirt removed by an explosion, a beam or digging, the size of a splash, cells of water turned into steam, health lost or won back by a worm, damage taken by a shield, its new level
/// of a power-up, or health lost by a crate.</param>
/// <param name="BeamEnd">How far the beam came, for shots that are beams.</param>
/// <param name="HitDirection">Which way the hit went, for wounds and deaths. Its length means nothing.</param>
/// <param name="PowerUp">What was in the crate, for power-ups.</param>
/// <param name="CrateKind">Which kind of crate was hit or destroyed.</param>
public readonly record struct GameEvent(
    GameEventKind Kind,
    Vector Position,
    Weapon? Weapon = null,
    Worm? Worm = null,
    int Amount = 0,
    Vector? BeamEnd = null,
    PowerUp? PowerUp = null,
    Vector HitDirection = default,
    CrateKind? CrateKind = null);

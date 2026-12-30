namespace Liero.Core;

/// <summary>What happens to weapons from crates when a worm dies. It always keeps the ones it starts with.</summary>
public enum WeaponsOnDeath
{
    LoseAll,
    LoseOne,
    KeepAll,
}

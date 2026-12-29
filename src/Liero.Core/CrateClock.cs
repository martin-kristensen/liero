namespace Liero.Core;

/// <summary>Decides when the next crate of one kind drops.</summary>
internal sealed class CrateClock(CrateDrops drops)
{
    private int _countdown = drops.Seconds * World.TicksPerSecond / 2;

    /// <summary>
    /// Counts down one tick, and returns true when it is time. The clock stands still while the map has as many crates
    /// as it can have.
    /// </summary>
    public bool Tick(int cratesOnMap)
    {
        if (cratesOnMap >= drops.Max || --_countdown > 0)
        {
            return false;
        }

        _countdown = drops.Seconds * World.TicksPerSecond;
        return true;
    }

    public void AddTo(ref Checksum checksum) => checksum.Add(_countdown);
}

namespace Liero.Core.Network;

/// <summary>
/// Finds out whether two computers have the same version of the rules. They can only play together if they do, since
/// each of them works out the whole match by itself.
/// </summary>
public static class RulesCheck
{
    private const int Seconds = 8;

    private static readonly Lazy<uint> Result = new(Play);

    /// <summary>The checksum of a short fight between bots with all weapons, so nobody has to remember a version number.</summary>
    public static uint Value => Result.Value;

    private static uint Play()
    {
        var world = new World(
            seed: 7,
            playerCount: 4,
            startingWeapons: Weapon.All,
            map: MapSettings.Default with { Size = MapSize.ExtraSmall, SandPercent = 30, WaterPercent = 5, LavaPercent = 5 },
            fallsHurt: true);
        var bots = Enumerable.Range(0, 4).Select(player => new Bot(world, player, BotLevel.Hard, (uint)player)).ToList();
        for (var player = 0; player < bots.Count; player++)
        {
            world.SetAimSpeed(player, AimSpeed.All[player]);
        }

        for (var tick = 0; tick < Seconds * World.TicksPerSecond; tick++)
        {
            world.Step(bots.Select(bot => bot.Think()).ToArray());
        }

        return world.GetChecksum();
    }
}

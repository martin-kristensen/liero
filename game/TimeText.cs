using Liero.Core;

namespace Liero.Game;

public static class TimeText
{
    /// <summary>Minutes and seconds, such as 2:05.</summary>
    public static string Of(int ticks)
    {
        var seconds = ticks / World.TicksPerSecond;
        return $"{seconds / 60}:{seconds % 60:00}";
    }
}

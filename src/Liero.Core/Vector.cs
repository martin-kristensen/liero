namespace Liero.Core;

/// <summary>A position or speed in <see cref="Units"/>. X grows to the right, Y grows downwards.</summary>
public readonly record struct Vector(int X, int Y)
{
    /// <summary>
    /// An arrow of the given length. The angle is in tenths of a degree:
    /// 0 is right, 900 is straight up, 1800 is left.
    /// </summary>
    public static Vector FromAngle(int angle, int length) =>
        new((int)((long)Sin(angle + 900) * length / 1000), (int)(-(long)Sin(angle) * length / 1000));

    /// <summary>
    /// How far up (positive) or down this arrow points, in tenths of a degree from straight ahead. Left or right makes
    /// no difference, like the aim of a worm.
    /// </summary>
    public int Steepness()
    {
        // Halves the range until it is one step wide, since there is no arctangent for whole numbers.
        var (low, high) = (-900, 900);
        while (low < high)
        {
            var middle = low + (high - low) / 2;
            var ahead = FromAngle(middle, 1000);
            if ((long)Math.Abs(X) * ahead.Y > (long)Y * ahead.X)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    /// <summary>The way from the second position to the first.</summary>
    public static Vector operator -(Vector to, Vector from) => new(to.X - from.X, to.Y - from.Y);

    /// <summary>The same way, but this long. Straight up if there is no way.</summary>
    public Vector WithLength(int length)
    {
        var now = DistanceTo(default);
        return now == 0 ? new Vector(0, -length) : new Vector((int)((long)X * length / now), (int)((long)Y * length / now));
    }

    public int DistanceTo(Vector other)
    {
        long dx = X - other.X;
        long dy = Y - other.Y;
        return SquareRoot(dx * dx + dy * dy);
    }

    /// <summary>The shortest distance to any place on the straight line between the two.</summary>
    public int DistanceToPath(Vector start, Vector end)
    {
        var path = end - start;
        var way = this - start;
        var length = (long)path.X * path.X + (long)path.Y * path.Y;
        var along = Math.Clamp((long)way.X * path.X + (long)way.Y * path.Y, 0, length);
        return length == 0
            ? DistanceTo(start)
            : DistanceTo(new Vector(start.X + (int)(path.X * along / length), start.Y + (int)(path.Y * along / length)));
    }

    /// <summary>Whole-number square root, rounded down (Newton's method).</summary>
    private static int SquareRoot(long number)
    {
        if (number < 2)
        {
            return (int)number;
        }

        var guess = number / 2;
        while (guess > number / guess)
        {
            guess = (guess + number / guess) / 2;
        }

        return (int)guess;
    }

    /// <summary>
    /// Sine times 1000, using Bhaskara's approximation (off by less than 0.2 %).
    /// Math.Sin may differ between computers, this cannot.
    /// </summary>
    private static int Sin(int angle)
    {
        angle = ((angle % 3600) + 3600) % 3600;
        if (angle >= 1800)
        {
            return -Sin(angle - 1800);
        }

        long product = (long)angle * (1800 - angle);
        return (int)(4000 * product / (4_050_000 - product));
    }
}

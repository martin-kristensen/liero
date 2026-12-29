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

    /// <summary>The way from the second position to the first.</summary>
    public static Vector operator -(Vector to, Vector from) => new(to.X - from.X, to.Y - from.Y);

    public int DistanceTo(Vector other)
    {
        long dx = X - other.X;
        long dy = Y - other.Y;
        return SquareRoot(dx * dx + dy * dy);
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

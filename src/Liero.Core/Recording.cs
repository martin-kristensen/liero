using System.IO.Compression;

namespace Liero.Core;

/// <summary>
/// A round that can be played again. The same world with the same buttons always gives the same round, crates and all,
/// so it only remembers the buttons.
/// </summary>
/// <param name="createWorld">Makes the world as it is when the round starts. It must be a new one each time.</param>
public sealed class Recording(Func<World> createWorld)
{
    private readonly List<PlayerInput[]> _inputs = [];
    private readonly List<(int Tick, int Player, AimSpeed Speed)> _aimSpeeds = [];

    /// <summary>The round itself. To be in the recording, everything that changes it must go through here.</summary>
    public World World { get; } = createWorld();

    /// <summary>In ticks.</summary>
    public int Length => _inputs.Count;

    public void Step(params ReadOnlySpan<PlayerInput> inputs)
    {
        if (World.Winner == null)
        {
            _inputs.Add(inputs.ToArray());
        }

        World.Step(inputs);
    }

    /// <summary>See <see cref="World.SetAimSpeed"/>.</summary>
    public void SetAimSpeed(int player, AimSpeed speed)
    {
        if (World.Winner == null)
        {
            _aimSpeeds.Add((World.Tick, player, speed));
            World.SetAimSpeed(player, speed);
        }
    }

    /// <summary>Makes the buttons small enough to save. Everything else has to be saved as well, to make the same world.</summary>
    public byte[] Pack()
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(new BrotliStream(stream, CompressionLevel.Optimal)))
        {
            writer.Write(_aimSpeeds.Count);
            foreach (var (tick, player, speed) in _aimSpeeds)
            {
                writer.Write(tick);
                writer.Write((byte)player);
                writer.Write((byte)AimSpeed.All.IndexOf(speed));
            }

            // One player after the other, since each of them mostly holds the same buttons as in the tick before.
            writer.Write(Length);
            for (var player = 0; player < World.Worms.Count; player++)
            {
                foreach (var inputs in _inputs)
                {
                    writer.Write((ushort)inputs[player]);
                }
            }
        }

        return stream.ToArray();
    }

    /// <summary>Returns null if it is not a recording. It comes from a file, so it can be anything.</summary>
    /// <param name="createWorld">See the constructor.</param>
    public static Recording? Unpack(byte[] packed, Func<World> createWorld)
    {
        var recording = new Recording(createWorld);
        var players = recording.World.Worms.Count;
        try
        {
            using var reader = new BinaryReader(new BrotliStream(new MemoryStream(packed), CompressionMode.Decompress));
            for (var left = reader.ReadInt32(); left > 0; left--)
            {
                var (tick, player, speed) = (reader.ReadInt32(), reader.ReadByte(), reader.ReadByte());
                if (player >= players || speed >= AimSpeed.All.Length)
                {
                    return null;
                }

                recording._aimSpeeds.Add((tick, player, AimSpeed.All[speed]));
            }

            var length = reader.ReadInt32();
            for (var player = 0; player < players; player++)
            {
                for (var tick = 0; tick < length; tick++)
                {
                    if (player == 0)
                    {
                        recording._inputs.Add(new PlayerInput[players]);
                    }

                    recording._inputs[tick][player] = (PlayerInput)reader.ReadUInt16();
                }
            }
        }
        catch (Exception error) when (error is IOException or InvalidOperationException or InvalidDataException)
        {
            return null;
        }

        return recording;
    }

    /// <summary>Plays the round again from the start, in a new world, and stops when this many ticks have passed.</summary>
    public World PlayUntil(int tick)
    {
        var world = createWorld();
        while (world.Tick < Math.Min(tick, Length))
        {
            PlayTick(world);
        }

        return world;
    }

    /// <summary>Moves a world from <see cref="PlayUntil"/> one tick further. It stands still after the last one.</summary>
    public void PlayTick(World world)
    {
        foreach (var (_, player, speed) in _aimSpeeds.Where(change => change.Tick == world.Tick))
        {
            world.SetAimSpeed(player, speed);
        }

        world.Step(world.Tick < Length ? _inputs[world.Tick] : new PlayerInput[world.Worms.Count]);
    }
}

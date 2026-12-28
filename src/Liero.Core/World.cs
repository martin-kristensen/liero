namespace Liero.Core;

/// <summary>
/// The whole game. Nothing in here knows about Godot, the screen or the keyboard.
/// Two worlds with the same seed and the same inputs are always identical, which is what will
/// make online play possible: computers only have to send each other their inputs.
/// </summary>
public sealed class World
{
    public const int TicksPerSecond = 60;
    public const int DefaultKillsToWin = 10;

    private const int SpawnRadius = 16;
    private const int SpawnMargin = 20;
    private const int SpawnCandidates = 10;

    private readonly List<Worm> _worms = [];
    private readonly List<Projectile> _projectiles = [];
    private readonly SeededRandom _random;
    private readonly int _killsToWin;
    private int _nextProjectileId = 1;

    public World(uint seed, int playerCount, int killsToWin = DefaultKillsToWin)
        : this(MapGenerator.Create(seed), playerCount, seed, killsToWin)
    {
    }

    public World(Terrain terrain, int playerCount, uint seed = 1, int killsToWin = DefaultKillsToWin)
    {
        _killsToWin = killsToWin;
        _random = new SeededRandom(seed);
        Terrain = terrain;

        for (var player = 0; player < playerCount; player++)
        {
            // Spread the worms evenly across the map, each in its own small cave.
            var x = terrain.Width * (player + 1) / (playerCount + 1);
            var y = terrain.Height / 2;
            _worms.Add(new Worm(DigSpawnCave(x, y)));
        }
    }

    /// <summary>The first worm to reach the kills needed, or null while the round is on.</summary>
    public Worm? Winner { get; private set; }

    public int Tick { get; private set; }

    public Terrain Terrain { get; }

    public IReadOnlyList<Worm> Worms => _worms;

    public IReadOnlyList<Projectile> Projectiles => _projectiles;

    /// <summary>Moves the game forward one tick (1/60 second), with one input per worm.
    /// Once there is a winner, the world stands still.</summary>
    public void Step(params ReadOnlySpan<PlayerInput> inputs)
    {
        if (inputs.Length != _worms.Count)
        {
            throw new ArgumentException($"Expected {_worms.Count} inputs but got {inputs.Length}.", nameof(inputs));
        }

        if (Winner != null)
        {
            return;
        }

        for (var player = 0; player < _worms.Count; player++)
        {
            var worm = _worms[player];
            if (worm.Step(inputs[player], Terrain))
            {
                var weapon = worm.Weapon;
                var spread = _random.Next(-weapon.Spread, weapon.Spread + 1);
                _projectiles.Add(new Projectile(
                    _nextProjectileId++, worm, weapon, worm.Center, worm.ShotVelocity(spread)));
            }
        }

        MoveProjectiles();
        RespawnWorms();
        Tick++;
    }

    /// <summary>A number that differs if two worlds differ. Online players can compare it.</summary>
    public uint GetChecksum()
    {
        var checksum = new Checksum();
        checksum.Add(Tick);
        checksum.Add(_nextProjectileId);
        checksum.Add((int)_random.State);
        checksum.Add(Winner == null ? -1 : _worms.IndexOf(Winner));

        foreach (var worm in _worms)
        {
            worm.AddTo(ref checksum);
        }

        foreach (var projectile in _projectiles)
        {
            projectile.AddTo(ref checksum);
            checksum.Add(_worms.IndexOf(projectile.Owner));
            checksum.Add(Weapon.All.IndexOf(projectile.Weapon));
        }

        foreach (var cell in Terrain.Cells)
        {
            checksum.Add((int)cell);
        }

        return checksum.Value;
    }

    private void MoveProjectiles()
    {
        // Backwards, so removing one does not shift the ones we have yet to visit.
        for (var i = _projectiles.Count - 1; i >= 0; i--)
        {
            var projectile = _projectiles[i];
            if (projectile.Step(Terrain, _worms))
            {
                _projectiles.RemoveAt(i);
                Explode(projectile);
            }
        }
    }

    private void Explode(Projectile projectile)
    {
        Terrain.Blast(
            Units.ToCell(projectile.Position.X),
            Units.ToCell(projectile.Position.Y),
            projectile.Weapon.BlastRadius);

        foreach (var worm in _worms)
        {
            if (!worm.IsAlive)
            {
                continue;
            }

            worm.TakeDamage(projectile.DamageTo(worm));
            if (!worm.IsAlive)
            {
                projectile.Owner.Kills += worm == projectile.Owner ? -1 : 1;
            }
        }

        if (projectile.Owner.Kills >= _killsToWin)
        {
            Winner ??= projectile.Owner;
        }
    }

    private void RespawnWorms()
    {
        foreach (var worm in _worms)
        {
            if (!worm.IsAlive && worm.RespawnCountdown <= 0)
            {
                worm.Respawn(FindSpawn());
            }
        }
    }

    /// <summary>Tries some random places and picks the one farthest from the living worms.</summary>
    private Vector FindSpawn()
    {
        var best = (X: 0, Y: 0, Distance: -1);

        for (var i = 0; i < SpawnCandidates; i++)
        {
            var x = _random.Next(SpawnMargin, Terrain.Width - SpawnMargin);
            var y = _random.Next(SpawnMargin, Terrain.Height - SpawnMargin);
            var distance = DistanceToNearestWorm(ToPosition(x, y));
            if (distance > best.Distance)
            {
                best = (x, y, distance);
            }
        }

        return DigSpawnCave(best.X, best.Y);
    }

    private int DistanceToNearestWorm(Vector position)
    {
        var nearest = int.MaxValue;
        foreach (var worm in _worms)
        {
            if (worm.IsAlive)
            {
                nearest = Math.Min(nearest, position.DistanceTo(worm.Position));
            }
        }

        return nearest;
    }

    private Vector DigSpawnCave(int x, int y)
    {
        Terrain.Fill(x, y, SpawnRadius, Cell.Air);
        return ToPosition(x, y);
    }

    private static Vector ToPosition(int cellX, int cellY) => new(cellX * Units.PerCell, cellY * Units.PerCell);
}

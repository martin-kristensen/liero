using System.Collections.Immutable;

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
    public const int DefaultHealthPerCrate = Worm.MaxHealth / 2;

    private const int SpawnRadius = 16;
    private const int SpawnMargin = 20;
    private const int SpawnCandidates = 10;

    private const int HealthCrateDelay = 15 * TicksPerSecond;
    private const int CratePlacesToTry = 50;

    /// <summary>How close to a mine a beam must pass to set it off.</summary>
    private const int BeamReachToMines = 3 * Units.PerCell;

    /// <summary>In tenths of a degree.</summary>
    private const int FullCircle = 3600;

    private readonly List<Worm> _worms = [];
    private readonly List<Projectile> _projectiles = [];
    private readonly List<Crate> _crates = [];
    private readonly List<GameEvent> _events = [];
    private readonly SeededRandom _random;
    private readonly int _killsToWin;
    private readonly ImmutableArray<Weapon> _crateWeapons;
    private readonly int _healthPerCrate;
    private readonly WeaponDrops _weaponDrops;
    private int _nextProjectileId = 1;
    private int _nextCrateId = 1;
    private int _crateCountdown;
    private int _healthCrateCountdown = HealthCrateDelay;

    public World(
        uint seed,
        int playerCount,
        int killsToWin = DefaultKillsToWin,
        ImmutableArray<Weapon>? startingWeapons = null,
        ImmutableArray<Weapon>? crateWeapons = null,
        int healthPerCrate = DefaultHealthPerCrate,
        WeaponDrops? weaponDrops = null,
        MapSize? mapSize = null)
        : this(
            MapGenerator.Create(seed, mapSize ?? MapSize.Small),
            playerCount,
            seed,
            killsToWin,
            startingWeapons,
            crateWeapons,
            healthPerCrate,
            weaponDrops)
    {
    }

    public World(
        Terrain terrain,
        int playerCount,
        uint seed = 1,
        int killsToWin = DefaultKillsToWin,
        ImmutableArray<Weapon>? startingWeapons = null,
        ImmutableArray<Weapon>? crateWeapons = null,
        int healthPerCrate = DefaultHealthPerCrate,
        WeaponDrops? weaponDrops = null)
    {
        _killsToWin = killsToWin;
        _crateWeapons = crateWeapons ?? Weapon.InCrates;
        _healthPerCrate = healthPerCrate;
        _weaponDrops = (weaponDrops ?? WeaponDrops.Normal).On(terrain);
        _crateCountdown = _weaponDrops.Delay / 2;
        _random = new SeededRandom(seed);
        Terrain = terrain;

        for (var player = 0; player < playerCount; player++)
        {
            // Spread the worms evenly across the map, each in its own small cave.
            var x = terrain.Width * (player + 1) / (playerCount + 1);
            var y = terrain.Height / 2;
            _worms.Add(new Worm(DigSpawnCave(x, y), startingWeapons ?? Weapon.AtStart));
        }

        // Worms without weapons need something to look for right away.
        if (startingWeapons is { IsEmpty: true })
        {
            for (var i = 0; i < _weaponDrops.MaxCrates; i++)
            {
                DropWeaponCrate();
            }
        }
    }

    /// <summary>The first worm to reach the kills needed, or null while the round is on.</summary>
    public Worm? Winner { get; private set; }

    public int Tick { get; private set; }

    public Terrain Terrain { get; }

    public IReadOnlyList<Worm> Worms => _worms;

    public IReadOnlyList<Projectile> Projectiles => _projectiles;

    public IReadOnlyList<Crate> Crates => _crates;

    /// <summary>What happened during the last tick, for sounds and effects.</summary>
    public IReadOnlyList<GameEvent> Events => _events;

    /// <summary>Moves the game forward one tick (1/60 second), with one input per worm.
    /// Once there is a winner, the world stands still.</summary>
    public void Step(params ReadOnlySpan<PlayerInput> inputs)
    {
        if (inputs.Length != _worms.Count)
        {
            throw new ArgumentException($"Expected {_worms.Count} inputs but got {inputs.Length}.", nameof(inputs));
        }

        _events.Clear();
        if (Winner != null)
        {
            return;
        }

        // Everyone moves before anyone fires, so two worms that fire beams at once can hit each other.
        var shots = new List<(Worm Worm, Weapon Weapon)>();
        for (var player = 0; player < _worms.Count; player++)
        {
            var worm = _worms[player];
            if (worm.Step(inputs[player], Terrain, _events) is { } weapon)
            {
                shots.Add((worm, weapon));
            }
        }

        foreach (var (worm, weapon) in shots)
        {
            if (weapon == Weapon.Shovel)
            {
                Stab(worm);
            }
            else if (weapon.BeamDepth > 0)
            {
                FireBeam(worm, weapon);
            }
            else
            {
                Fire(worm, weapon);
            }
        }

        MoveProjectiles();
        MoveCrates();
        DropCrates();
        DropHealthCrates();
        RespawnWorms();
        Tick++;
    }

    /// <summary>A number that differs if two worlds differ. Online players can compare it.</summary>
    public uint GetChecksum()
    {
        var checksum = new Checksum();
        checksum.Add(Tick);
        checksum.Add(_nextProjectileId);
        checksum.Add(_nextCrateId);
        checksum.Add(_crateCountdown);
        checksum.Add(_healthCrateCountdown);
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

        foreach (var crate in _crates)
        {
            crate.AddTo(ref checksum);
        }

        foreach (var cell in Terrain.Cells)
        {
            checksum.Add((int)cell);
        }

        return checksum.Value;
    }

    private void Fire(Worm worm, Weapon weapon)
    {
        for (var pellet = 0; pellet < weapon.Pellets; pellet++)
        {
            var spread = _random.Next(-weapon.Spread, weapon.Spread + 1);
            Launch(worm, weapon, worm.Center, worm.ShotVelocity(spread, weapon.Speed));
        }

        _events.Add(new GameEvent(GameEventKind.ShotFired, worm.Center, weapon));

        // The oldest comes first in the list, since new ones are added at the end.
        var placed = _projectiles.Where(projectile => projectile.Owner == worm && projectile.Weapon == weapon);
        if (weapon.MaxPlaced > 0 && placed.Count() > weapon.MaxPlaced)
        {
            placed.First().SetOff();
        }
    }

    private void Stab(Worm attacker)
    {
        foreach (var worm in _worms.Where(worm => worm != attacker && worm.IsAlive && attacker.CanStab(worm)))
        {
            Hurt(worm, Weapon.Shovel.HitDamage, Weapon.Shovel, attacker);
        }

        EndRoundIfWon(attacker);
    }

    private void FireBeam(Worm owner, Weapon weapon)
    {
        var path = Beam.Trace(Terrain, owner, weapon.BeamDepth);

        // Find all the ground first, since each hole also removes a bit of what comes next.
        var removed = 0;
        foreach (var point in path.Where(IsInGround).ToList())
        {
            removed += Terrain.Blast(Units.ToCell(point.X), Units.ToCell(point.Y), weapon.BlastRadius);
        }

        _events.Add(new GameEvent(GameEventKind.ShotFired, owner.Center, weapon, Amount: removed, BeamEnd: path[^1]));

        foreach (var mine in _projectiles.Where(projectile => projectile.Weapon.TriggerRadius > 0))
        {
            if (path.Any(point => point.DistanceTo(mine.Position) <= BeamReachToMines))
            {
                mine.SetOff();
            }
        }

        foreach (var worm in _worms.Where(worm => worm != owner && worm.IsAlive && path.Any(worm.Contains)))
        {
            Hurt(worm, weapon.HitDamage, weapon, owner);
        }

        EndRoundIfWon(owner);
    }

    private bool IsInGround(Vector position) =>
        Terrain.IsSolid(Units.ToCell(position.X), Units.ToCell(position.Y));

    private void Launch(Worm owner, Weapon weapon, Vector position, Vector velocity)
    {
        var fuse = weapon.Fuse + (weapon.FuseSpread > 0 ? _random.Next(0, weapon.FuseSpread + 1) : 0);
        _projectiles.Add(new Projectile(_nextProjectileId++, owner, weapon, position, velocity, fuse));
    }

    private void MoveProjectiles()
    {
        // Backwards, so removing one does not shift the ones we have yet to visit.
        for (var i = _projectiles.Count - 1; i >= 0; i--)
        {
            var projectile = _projectiles[i];
            if (projectile.Step(Terrain, _worms, _events))
            {
                _projectiles.RemoveAt(i);
                if (projectile.Weapon.DirtRadius > 0)
                {
                    AddDirt(projectile);
                }
                else
                {
                    Explode(projectile);
                }
            }
        }
    }

    /// <summary>Leaves a blob of dirt, but never on top of worms or crates.</summary>
    private void AddDirt(Projectile projectile)
    {
        var position = projectile.LastOpenPosition;
        var added = Terrain.AddDirt(
            Units.ToCell(position.X),
            Units.ToCell(position.Y),
            projectile.Weapon.DirtRadius,
            (x, y) => _worms.Any(w => w.IsAlive && Units.BoxCovers(w.Position, Worm.Width, Worm.Height, x, y))
                || _crates.Any(crate => Units.BoxCovers(crate.Position, Crate.Size, Crate.Size, x, y)));
        _events.Add(new GameEvent(GameEventKind.DirtAdded, position, projectile.Weapon, Amount: added));
    }

    private void Explode(Projectile projectile)
    {
        var removed = Terrain.Blast(
            Units.ToCell(projectile.Position.X),
            Units.ToCell(projectile.Position.Y),
            projectile.Weapon.BlastRadius);
        _events.Add(new GameEvent(GameEventKind.Exploded, projectile.Position, projectile.Weapon, Amount: removed));
        SetOffMines(projectile);
        ThrowCluster(projectile);

        // The owner last, so killing both worms at once gives the same kills no matter who fired.
        foreach (var worm in _worms.OrderBy(worm => worm == projectile.Owner))
        {
            if (!worm.IsAlive)
            {
                continue;
            }

            var damage = projectile.DamageTo(worm);
            if (damage == 0)
            {
                continue;
            }

            Hurt(worm, damage, projectile.Weapon, projectile.Owner);
        }

        EndRoundIfWon(projectile.Owner);
    }

    private void Hurt(Worm worm, int damage, Weapon weapon, Worm attacker)
    {
        worm.TakeDamage(damage);
        _events.Add(new GameEvent(GameEventKind.WormHurt, worm.Center, weapon, worm, damage));
        if (!worm.IsAlive)
        {
            _events.Add(new GameEvent(GameEventKind.WormDied, worm.Center, Worm: worm));
            attacker.Kills = worm == attacker ? Math.Max(0, attacker.Kills - 1) : attacker.Kills + 1;
        }
    }

    private void EndRoundIfWon(Worm worm)
    {
        if (Winner == null && worm.Kills >= _killsToWin)
        {
            Winner = worm;
            _events.Add(new GameEvent(GameEventKind.RoundWon, Winner.Center));
        }
    }

    /// <summary>Throws the cluster in a circle, and a little back the way the shot came from.</summary>
    private void ThrowCluster(Projectile shot)
    {
        if (shot.Weapon.Cluster is not { } cluster)
        {
            return;
        }

        var between = FullCircle / shot.Weapon.ClusterSize;
        var firstAngle = _random.Next(0, between);
        for (var i = 0; i < shot.Weapon.ClusterSize; i++)
        {
            var velocity = Vector.FromAngle(firstAngle + i * between, cluster.Speed);
            var thrown = new Vector(velocity.X - shot.Velocity.X / 4, velocity.Y - shot.Velocity.Y / 4);
            Launch(shot.Owner, cluster, shot.LastOpenPosition, thrown);
        }
    }

    /// <summary>A mine goes off when something explodes close to it, so it can be shot from a distance.</summary>
    private void SetOffMines(Projectile explosion)
    {
        var reach = explosion.Weapon.BlastRadius * Units.PerCell;
        foreach (var other in _projectiles)
        {
            if (other.Weapon.TriggerRadius > 0 && other.Position.DistanceTo(explosion.Position) <= reach)
            {
                other.SetOff();
            }
        }
    }

    private void MoveCrates()
    {
        for (var i = _crates.Count - 1; i >= 0; i--)
        {
            var crate = _crates[i];
            crate.Step(Terrain);

            foreach (var worm in _worms)
            {
                if (worm.IsAlive && crate.Touches(worm) && crate.IsUsefulTo(worm))
                {
                    Open(crate, worm);
                    _crates.RemoveAt(i);
                    break;
                }
            }
        }
    }

    private void Open(Crate crate, Worm worm)
    {
        if (crate.Weapon != null)
        {
            worm.PickUp(crate.Weapon);
            _events.Add(new GameEvent(GameEventKind.WeaponPickedUp, crate.Position, crate.Weapon));
        }
        else
        {
            var healed = worm.Heal(_healthPerCrate);
            _events.Add(new GameEvent(GameEventKind.HealthPickedUp, worm.Center, Worm: worm, Amount: healed));
        }
    }

    private void DropCrates()
    {
        // The clock stands still while the map is full of crates.
        if (_crates.Count(crate => crate.Weapon != null) >= _weaponDrops.MaxCrates || --_crateCountdown > 0)
        {
            return;
        }

        _crateCountdown = _weaponDrops.Delay;
        DropWeaponCrate();
    }

    /// <summary>
    /// One at a time, and none if they would not heal. The clock for the next one starts when the last one is taken.
    /// </summary>
    private void DropHealthCrates()
    {
        if (_healthPerCrate == 0 || _crates.Any(crate => crate.Weapon == null) || --_healthCrateCountdown > 0)
        {
            return;
        }

        _healthCrateCountdown = HealthCrateDelay;
        if (FindCratePlace() is { } position)
        {
            _crates.Add(new Crate(_nextCrateId++, weapon: null, position));
        }
    }

    private void DropWeaponCrate()
    {
        if (_crateWeapons.Length > 0 && FindCratePlace() is { } position)
        {
            var weapon = _crateWeapons[_random.Next(0, _crateWeapons.Length)];
            _crates.Add(new Crate(_nextCrateId++, weapon, position));
        }
    }

    /// <summary>A random place in the open, or null if none of the places it tries has room.</summary>
    private Vector? FindCratePlace()
    {
        for (var i = 0; i < CratePlacesToTry; i++)
        {
            var position = ToPosition(_random.Next(0, Terrain.Width), _random.Next(0, Terrain.Height));
            if (Terrain.HasRoom(position, Crate.Size, Crate.Size))
            {
                return position;
            }
        }

        return null;
    }

    private void RespawnWorms()
    {
        foreach (var worm in _worms)
        {
            if (!worm.IsAlive && worm.RespawnCountdown <= 0)
            {
                worm.Respawn(FindSpawn());
                _events.Add(new GameEvent(GameEventKind.WormRespawned, worm.Center));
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
        Terrain.RemoveLoosePieces(x, y, SpawnRadius);
        return ToPosition(x, y);
    }

    private static Vector ToPosition(int cellX, int cellY) => new(cellX * Units.PerCell, cellY * Units.PerCell);
}

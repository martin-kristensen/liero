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
    public const int DefaultFlagsToWin = 3;
    public const int DefaultHealthPerCrate = Worm.StartHealth / 2;

    public const int SpawnRadius = 16;
    private const int SpawnMargin = 20;
    private const int SpawnCandidates = 10;

    /// <summary>Between teammates when they start at their flag.</summary>
    private const int SpaceAtFlag = 5 * Units.PerCell;

    private const int CratePlacesToTry = 1000;

    /// <summary>Ticks between two steps of fire that flows down a slope.</summary>
    private const int FlowDelay = 3;

    /// <summary>Flames do not flow closer together than this.</summary>
    private const int FlameSize = 3 * Units.PerCell;

    /// <summary>Ticks between two times that a worm in the flames gets hurt by them, besides being on fire.</summary>
    private const int FlameDelay = 6;

    /// <summary>Ticks between two times that lava hurts, and how much. With the fire, it is 20 health per second.</summary>
    private const int LavaDelay = 9;
    private const int LavaDamage = 2;

    /// <summary>Water flows in each tick, and lava is thicker.</summary>
    private const int WaterFlowDelay = 1;
    private const int LavaFlowDelay = 4;

    /// <summary>Water on lava hisses for a while before it is gone.</summary>
    private const int TicksToBoil = 30;

    /// <summary>There is no lava this close to where a worm starts, in cells.</summary>
    private const int SafeFromLava = 32;

    /// <summary>How close to a mine a beam or a shot must pass to set it off.</summary>
    private const int ReachToMines = 3 * Units.PerCell;

    /// <summary>What a worm that burns or is poisoned loses each time that hurts.</summary>
    private const int LastingDamage = 1;

    // Eight health per second.
    internal const int CloudDamage = 4;
    internal const int CloudDelay = TicksPerSecond / 4;

    /// <summary>How thick a layer of dirt exploding gas tears off.</summary>
    private const int GasDigDepth = 2;

    private static readonly Vector Up = new(0, -1);

    /// <summary>In tenths of a degree.</summary>
    private const int FullCircle = 3600;

    private readonly List<Worm> _worms = [];
    private readonly List<Team> _teams = [];

    /// <summary>For each worm, everyone it can hurt, and that is also itself.</summary>
    private readonly Dictionary<Worm, List<Worm>> _targets = [];
    private readonly List<Projectile> _projectiles = [];
    private readonly List<Crate> _crates = [];
    private readonly List<Cloud> _clouds = [];
    private readonly List<Flag> _flags = [];
    private readonly List<GameEvent> _events = [];
    private readonly Liquid _water;
    private readonly Liquid _lava;
    private readonly Evaporation _evaporation;
    private readonly Cooling _cooling;
    private readonly SeededRandom _random;
    private readonly int _killsToWin;
    private readonly int _flagsToWin;
    private readonly WeaponsOnDeath _weaponsOnDeath;
    private readonly ImmutableArray<Weapon> _crateWeapons;
    private readonly int _healthPerCrate;
    private readonly bool _cratesCanBreak;
    private readonly CrateClock _weaponCrateClock;
    private readonly CrateClock _healthCrateClock;
    private readonly CrateClock _powerUpCrateClock;
    private int _nextProjectileId = 1;
    private int _nextCrateId = 1;
    private int _nextCloudId = 1;

    public World(
        uint seed,
        int playerCount,
        int killsToWin = DefaultKillsToWin,
        ImmutableArray<Weapon>? startingWeapons = null,
        ImmutableArray<Weapon>? crateWeapons = null,
        int healthPerCrate = DefaultHealthPerCrate,
        CrateDrops? weaponCrates = null,
        CrateDrops? healthCrates = null,
        CrateDrops? powerUpCrates = null,
        bool startWithAllPowerUps = false,
        ImmutableArray<bool>? switchesToPickups = null,
        bool cratesCanBreak = false,
        MapSettings? map = null,
        GameMode mode = GameMode.Normal,
        int flagsToWin = DefaultFlagsToWin,
        WeaponsOnDeath weaponsOnDeath = WeaponsOnDeath.LoseAll,
        bool fallsHurt = false,
        ImmutableArray<int>? damageTakenPercents = null,
        bool knockBack = true,
        ImmutableArray<int>? teams = null,
        bool friendlyFire = false)
        : this(
            MapGenerator.Create(seed, map ?? MapSettings.Default),
            playerCount,
            seed,
            killsToWin,
            startingWeapons,
            crateWeapons,
            healthPerCrate,
            weaponCrates,
            healthCrates,
            powerUpCrates,
            startWithAllPowerUps,
            switchesToPickups,
            cratesCanBreak,
            mode,
            flagsToWin,
            weaponsOnDeath,
            fallsHurt,
            damageTakenPercents,
            knockBack,
            teams,
            friendlyFire)
    {
    }

    /// <param name="switchesToPickups">For each player, whether the worm switches to a weapon from a crate.</param>
    /// <param name="cratesCanBreak">Whether weapons hurt crates. If not, shots fly past them.</param>
    /// <param name="damageTakenPercents">For each player, how much damage the worm takes. 100 is normal.</param>
    /// <param name="knockBack">Whether hits push worms.</param>
    /// <param name="flagsToWin">Only used in capture the flag.</param>
    /// <param name="teams">For each player, the number of its team. Without it, everyone fights everyone.</param>
    /// <param name="friendlyFire">Whether worms can hurt their teammates. If not, shots fly past them.</param>
    public World(
        Terrain terrain,
        int playerCount,
        uint seed = 1,
        int killsToWin = DefaultKillsToWin,
        ImmutableArray<Weapon>? startingWeapons = null,
        ImmutableArray<Weapon>? crateWeapons = null,
        int healthPerCrate = DefaultHealthPerCrate,
        CrateDrops? weaponCrates = null,
        CrateDrops? healthCrates = null,
        CrateDrops? powerUpCrates = null,
        bool startWithAllPowerUps = false,
        ImmutableArray<bool>? switchesToPickups = null,
        bool cratesCanBreak = false,
        GameMode mode = GameMode.Normal,
        int flagsToWin = DefaultFlagsToWin,
        WeaponsOnDeath weaponsOnDeath = WeaponsOnDeath.LoseAll,
        bool fallsHurt = false,
        ImmutableArray<int>? damageTakenPercents = null,
        bool knockBack = true,
        ImmutableArray<int>? teams = null,
        bool friendlyFire = false)
    {
        weaponCrates ??= CrateDrops.Default;
        startingWeapons ??= Weapon.AtStart;
        Mode = mode;
        if (mode == GameMode.GunGame)
        {
            startingWeapons = WeaponsForGunGame(startingWeapons.Value);
            crateWeapons = [];
        }

        _killsToWin = killsToWin;
        _flagsToWin = flagsToWin;
        _weaponsOnDeath = weaponsOnDeath;
        FallsHurt = fallsHurt;
        HasKnockBack = knockBack;
        HasFriendlyFire = friendlyFire;
        _crateWeapons = crateWeapons ?? Weapon.InCrates;
        _healthPerCrate = healthPerCrate;
        _cratesCanBreak = cratesCanBreak;
        _weaponCrateClock = new CrateClock(weaponCrates);
        _healthCrateClock = new CrateClock(healthCrates ?? CrateDrops.Default);
        _powerUpCrateClock = new CrateClock(powerUpCrates ?? CrateDrops.DefaultPowerUps);
        _random = new SeededRandom(seed);
        Terrain = terrain;

        // Teammates start next to each other.
        var teamOf = teams ?? [.. Enumerable.Range(0, playerCount)];
        var teamNumbers = teamOf.Distinct().Order().ToList();
        _teams.AddRange(teamNumbers.Select(_ => new Team()));
        var order = Enumerable.Range(0, playerCount).OrderBy(player => teamOf[player]).ToList();
        var starts = Enumerable.Range(0, playerCount)
            .Select(player => StartPlace(terrain, order.IndexOf(player), playerCount))
            .Select(place => DigSpawnCave(place.X, place.Y))
            .ToList();
        if (mode == GameMode.CaptureTheFlag)
        {
            // The caves in the middle are left open, and the worms start at their flags instead.
            var middle = starts[0];
            _flags.AddRange(_teams.Select((team, i) =>
                new Flag(team, home: FlagPlaces.Create(terrain, _random, IsOnLeft(i), middle))));
        }

        for (var player = 0; player < playerCount; player++)
        {
            var team = teamNumbers.IndexOf(teamOf[player]);
            var teammatesBefore = teamOf.Take(player).Count(other => other == teamOf[player]);
            var teamSize = teamOf.Count(other => other == teamOf[player]);
            var worm = new Worm(
                mode == GameMode.CaptureTheFlag ? PlaceAtFlag(_flags[team], teammatesBefore, teamSize) : starts[player],
                startingWeapons.Value,
                startWithAllPowerUps ? PowerUp.MaxLevel : 1,
                switchesToPickups?[player] ?? true,
                damageTakenPercents?[player] ?? 100)
            {
                Team = _teams[team],
            };
            _worms.Add(worm);
            _teams[team].Add(worm);
        }

        Sand = new Sand(terrain);
        _water = new Liquid(terrain, Cell.Water, WaterFlowDelay);
        _lava = new Liquid(terrain, Cell.Lava, LavaFlowDelay);
        _evaporation = new Evaporation(terrain, TicksToBoil);
        _cooling = new Cooling(terrain);

        foreach (var worm in _worms)
        {
            _targets.Add(worm, [.. _worms.Where(other => CanHurt(worm, other))]);
        }

        // Worms without weapons need something to look for right away.
        if (startingWeapons is { IsEmpty: true })
        {
            for (var i = 0; i < weaponCrates.Max; i++)
            {
                DropWeaponCrate();
            }
        }
    }

    /// <summary>
    /// The cell where a worm starts, except in capture the flag, in the middle of a small cave that is dug for it. The worms are spread evenly
    /// across the map.
    /// </summary>
    public static (int X, int Y) StartPlace(Terrain terrain, int player, int playerCount) =>
        (terrain.Width * (player + 1) / (playerCount + 1), terrain.Height / 2);

    /// <summary>Whether worms get hurt when they hit the ground too fast.</summary>
    public bool FallsHurt { get; }

    /// <summary>Whether hits push worms.</summary>
    public bool HasKnockBack { get; }

    /// <summary>Whether worms can hurt their teammates.</summary>
    public bool HasFriendlyFire { get; }

    public GameMode Mode { get; }

    /// <summary>
    /// The worm that did the last of what it takes in this <see cref="Mode"/>, or null while the round is on. Its whole
    /// team has won.
    /// </summary>
    public Worm? Winner { get; private set; }

    public int Tick { get; private set; }

    public Terrain Terrain { get; }

    public Sand Sand { get; }

    public IReadOnlyList<Worm> Worms => _worms;

    public IReadOnlyList<Team> Teams => _teams;

    public IReadOnlyList<Projectile> Projectiles => _projectiles;

    public IReadOnlyList<Crate> Crates => _crates;

    public IReadOnlyList<Cloud> Clouds => _clouds;

    /// <summary>One for each team, in the same order, but only in capture the flag.</summary>
    public IReadOnlyList<Flag> Flags => _flags;

    private IReadOnlyList<Crate> BreakableCrates => _cratesCanBreak ? _crates : [];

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
        SpreadFire();
        SetFireToWorms();
        HurtFallenWorms();
        HurtWormsInLava();
        HurtBurningAndPoisonedWorms();
        StepClouds();
        _worms.ForEach(worm => worm.TakePush());
        MoveSand();
        MoveWaterAndLava();
        MoveCrates();
        DropCrates();
        MoveFlags();
        RespawnWorms();
        Tick++;
    }

    /// <summary>Every worm aims at the normal speed until this is called.</summary>
    public void SetAimSpeed(int player, AimSpeed speed) => Worms[player].AimSpeed = speed;

    /// <summary>A number that differs if two worlds differ. Online players can compare it.</summary>
    public uint GetChecksum()
    {
        var checksum = new Checksum();
        checksum.Add(Tick);
        checksum.Add(_nextProjectileId);
        checksum.Add(_nextCrateId);
        _weaponCrateClock.AddTo(ref checksum);
        _healthCrateClock.AddTo(ref checksum);
        _powerUpCrateClock.AddTo(ref checksum);
        checksum.Add((int)_random.State);
        checksum.Add(Winner == null ? -1 : _worms.IndexOf(Winner));

        foreach (var worm in _worms)
        {
            worm.AddTo(ref checksum);
            checksum.Add(worm.Burn == null ? -1 : _worms.IndexOf(worm.Burn.Attacker));
            checksum.Add(worm.Poison == null ? -1 : _worms.IndexOf(worm.Poison.Attacker));
            checksum.Add(worm.PushedBy == null ? -1 : _worms.IndexOf(worm.PushedBy));
            checksum.Add(worm.HitBy == null ? -1 : _worms.IndexOf(worm.HitBy));
        }

        foreach (var team in _teams)
        {
            checksum.Add(team.Kills);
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

        foreach (var cloud in _clouds)
        {
            cloud.AddTo(ref checksum);
            checksum.Add(_worms.IndexOf(cloud.Owner));
            checksum.Add(cloud.Fire == null ? -1 : _worms.IndexOf(cloud.Fire.Owner));
            _worms.ForEach(worm => checksum.Add(cloud.Fire?.Reached.Contains(worm) == true ? 1 : 0));
        }

        foreach (var flag in _flags)
        {
            flag.AddTo(ref checksum);
            checksum.Add(flag.Carrier == null ? -1 : _worms.IndexOf(flag.Carrier));
        }

        foreach (var cell in Terrain.Cells)
        {
            checksum.Add((int)cell);
        }

        return checksum.Value;
    }

    private void Fire(Worm worm, Weapon weapon)
    {
        var shot = new Shot(weapon, worm.DamagePercent);
        worm.Stats.AddShot(weapon);
        var mostSpread = worm.HeldWeapon?.LastSpread ?? weapon.Spread;
        for (var pellet = 0; pellet < weapon.Pellets; pellet++)
        {
            var spread = _random.Next(-mostSpread, mostSpread + 1);
            var faster = weapon.SpeedSpread > 0 ? _random.Next(-weapon.SpeedSpread, weapon.SpeedSpread + 1) : 0;
            var speed = weapon.Speed * (100 + faster) / 100;
            Launch(worm, weapon, shot, worm.Center, worm.ShotVelocity(spread, speed), worm.AimAngle + spread);
        }

        if (HasKnockBack && weapon.Kick > 0)
        {
            worm.KickBack(weapon.Kick);
        }

        _events.Add(new GameEvent(GameEventKind.ShotFired, worm.Center, weapon));

        // The oldest comes first in the list, since new ones are added at the end.
        var placed = _projectiles.Where(projectile => projectile.Owner == worm && projectile.Weapon == weapon);
        if (weapon.MaxPlaced > 0 && placed.Count() > weapon.MaxPlaced)
        {
            placed.First().SetOff();
        }
    }

    private void Push(Worm worm, Vector push, Worm attacker)
    {
        if (HasKnockBack && worm.IsAlive)
        {
            worm.Push(push, attacker);
        }
    }

    private void Stab(Worm attacker)
    {
        foreach (var worm in _targets[attacker].Where(worm => worm != attacker && worm.IsAlive && attacker.CanStab(worm.Center)))
        {
            Hurt(worm, Weapon.Shovel.HitDamage, Weapon.Shovel, null, attacker, worm.Center - attacker.Center);
            Push(worm, (worm.Center - attacker.Center).WithLength(Weapon.Shovel.KnockBack), attacker);
        }

        HurtCrates(crate => attacker.CanStab(crate.Center) ? Weapon.Shovel.HitDamage : 0, attacker, attacker.DamagePercent);

        EndRoundIfWon(attacker);
    }

    private void FireBeam(Worm owner, Weapon weapon)
    {
        var shot = new Shot(weapon, owner.DamagePercent);
        owner.Stats.AddShot(weapon);
        var path = Beam.Trace(Terrain, owner, weapon.BeamDepth);

        var removed = DigAlong(path, weapon.BlastRadius);
        owner.Stats.DirtRemoved += removed;

        _events.Add(new GameEvent(GameEventKind.ShotFired, owner.Center, weapon, Amount: removed, BeamEnd: path[^1]));

        SetOffMinesAt(path);

        foreach (var worm in _targets[owner].Where(worm => worm != owner && worm.IsAlive && path.Any(worm.Contains)))
        {
            Hurt(worm, weapon.HitDamage, weapon, shot, owner, path[^1] - owner.Center);
            Push(worm, (path[^1] - owner.Center).WithLength(weapon.KnockBack), owner);
        }

        HurtCrates(crate => path.Any(crate.Contains) ? weapon.HitDamage : 0, owner, shot.DamagePercent);

        EndRoundIfWon(owner);
    }

    /// <summary>Makes a tunnel, and hurts everything the shot went through in this tick.</summary>
    private void Drill(Projectile projectile)
    {
        var (owner, weapon, shot) = (projectile.Owner, projectile.Weapon, projectile.Shot);
        var removed = DigAlong(projectile.Path, weapon.BlastRadius);
        owner.Stats.DirtRemoved += removed;
        if (removed > 0)
        {
            _events.Add(new GameEvent(GameEventKind.Drilled, projectile.Position, weapon, Amount: removed));
        }

        SetOffMinesAt(projectile.Path);
        foreach (var worm in _targets[owner].Where(worm => worm.IsAlive && projectile.GoesThrough(worm)))
        {
            Hurt(worm, weapon.HitDamage, weapon, shot, owner, projectile.Velocity);
            Push(worm, projectile.Velocity.WithLength(weapon.KnockBack), owner);
        }

        HurtCrates(crate => projectile.GoesThrough(crate) ? weapon.HitDamage : 0, owner, shot.DamagePercent);
        EndRoundIfWon(owner);
    }

    /// <summary>Returns the number of cells removed.</summary>
    private int DigAlong(IReadOnlyList<Vector> path, int radius)
    {
        // Find all the ground first, since each hole also removes a bit of what comes next.
        var removed = 0;
        foreach (var point in path.Where(IsInGround).ToList())
        {
            removed += Terrain.Blast(Units.ToCell(point.X), Units.ToCell(point.Y), radius);
        }

        return removed;
    }

    private void SetOffMinesAt(IReadOnlyList<Vector> path)
    {
        foreach (var mine in _projectiles.Where(projectile => projectile.Weapon.TriggerRadius > 0))
        {
            if (path.Any(point => point.DistanceTo(mine.Position) <= ReachToMines))
            {
                mine.SetOff();
            }
        }
    }

    private bool IsInGround(Vector position) =>
        Terrain.IsSolid(Units.ToCell(position.X), Units.ToCell(position.Y));

    private void Launch(Worm owner, Weapon weapon, Shot shot, Vector position, Vector velocity, int heading = 0)
    {
        var fuse = weapon.Fuse + (weapon.FuseSpread > 0 ? _random.Next(0, weapon.FuseSpread + 1) : 0);
        _projectiles.Add(new Projectile(_nextProjectileId++, owner, weapon, shot, position, velocity, fuse, heading));
    }

    private void MoveProjectiles()
    {
        // Backwards, so removing one does not shift the ones we have yet to visit.
        for (var i = _projectiles.Count - 1; i >= 0; i--)
        {
            var projectile = _projectiles[i];
            var start = projectile.Position;
            var mustExplode = projectile.Step(Terrain, _targets[projectile.Owner], BreakableCrates, _events);
            if (projectile.Weapon.ExplodesOnHit)
            {
                SetOffFloatingMines(start, projectile.Position);
            }

            if (projectile.Weapon.Pierces)
            {
                Drill(projectile);
            }

            if (mustExplode && projectile.CanHopOn)
            {
                Explode(projectile);
                projectile.HopOn();
                _events.Add(new GameEvent(GameEventKind.Bounced, projectile.Position, projectile.Weapon));
            }
            else if (mustExplode)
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
            else if (projectile.HasFadedAway)
            {
                _projectiles.RemoveAt(i);
            }
        }
    }

    /// <summary>Fire on the ground flows down slopes like a liquid, so it fills the bottom and does not end in one place.</summary>
    private void SpreadFire()
    {
        if (Tick % FlowDelay != 0)
        {
            return;
        }

        var flames = _projectiles.Where(projectile => projectile.Weapon.IsGroundFire).ToList();
        foreach (var flame in flames)
        {
            var neighbour = flames.Find(other => other != flame && other.Position.DistanceTo(flame.Position) < FlameSize);
            if (flame.NextStepDown(Terrain) is { } next
                && flames.All(other => other == flame || other.Position.DistanceTo(next) >= FlameSize))
            {
                flame.MoveTo(next);
            }
            else if (neighbour != null && flame.NextStepAwayFrom(neighbour, Terrain) is { } beside)
            {
                flame.MoveTo(beside);
            }
        }
    }

    private void SetFireToWorms()
    {
        foreach (var worm in _worms.Where(worm => worm.IsAlive))
        {
            // Many flames in the same place do not hurt more than one.
            var flame = _projectiles.Find(projectile =>
                projectile.Weapon.IsGroundFire && projectile.Burns(worm.Position) && CanHurt(projectile.Owner, worm));
            if (flame == null)
            {
                continue;
            }

            if (worm.Burn?.Shot == flame.Shot)
            {
                worm.Burn.Renew();
            }
            else
            {
                worm.Burn = LastingHurt.Burn(flame.Owner, flame.Weapon, flame.Shot);
            }

            if (Tick % FlameDelay == 0)
            {
                Hurt(worm, LastingDamage, flame.Weapon, flame.Shot, flame.Owner, Up);
                EndRoundIfWon(flame.Owner);
            }
        }
    }

    private void HurtWormsInLava()
    {
        foreach (var worm in _worms.Where(worm => worm.IsAlive && worm.IsInLava(Terrain)))
        {
            var attacker = worm.HitBy ?? worm;
            if (worm.Burn is { Shot: null } burn && burn.Attacker == attacker)
            {
                burn.Renew();
            }
            else
            {
                worm.Burn = LastingHurt.BurnFromLava(attacker);
            }

            if (Tick % LavaDelay == 0)
            {
                Hurt(worm, LavaDamage, weapon: null, shot: null, attacker, Up);
                EndRoundIfWon(attacker);
            }
        }
    }

    private void HurtBurningAndPoisonedWorms()
    {
        foreach (var worm in _worms)
        {
            worm.Burn = Terrain.IsWater(worm.Center) ? null : KeepHurting(worm, worm.Burn, GameEventKind.WormHurt);
            worm.Poison = KeepHurting(worm, worm.Poison, GameEventKind.PoisonHurt);
        }
    }

    /// <summary>Returns null when it is over.</summary>
    private LastingHurt? KeepHurting(Worm worm, LastingHurt? hurt, GameEventKind kind)
    {
        if (hurt == null)
        {
            return null;
        }

        if (hurt.Step())
        {
            Hurt(worm, LastingDamage, hurt.Weapon, hurt.Shot, hurt.Attacker, Up, kind);
            EndRoundIfWon(hurt.Attacker);
        }

        return worm.IsAlive && hurt.TicksLeft > 0 ? hurt : null;
    }

    internal void AddCloud(Vector position, Worm owner, Weapon weapon, Shot shot) =>
        _clouds.Add(new Cloud(_nextCloudId++, position, owner, weapon, shot, Terrain));

    private void StepClouds()
    {
        _clouds.RemoveAll(cloud => !cloud.Step());
        LightClouds();
        ExplodeClouds();
        if (_clouds.Count == 0 || Tick % CloudDelay != 0)
        {
            return;
        }

        var poison = _clouds.Where(cloud => !cloud.IsExploding).ToList();
        poison.ForEach(cloud => cloud.Spread(Terrain));
        foreach (var worm in _worms.Where(worm => worm.IsAlive))
        {
            // Two clouds in the same place do not hurt more than one.
            if (poison.Find(cloud => cloud.Touches(worm) && CanHurt(cloud.Owner, worm)) is { } cloud)
            {
                Hurt(worm, CloudDamage, cloud.Weapon, cloud.Shot, cloud.Owner, Up, GameEventKind.PoisonHurt);
                EndRoundIfWon(cloud.Owner);
            }
        }
    }

    private void LightClouds()
    {
        foreach (var cloud in _clouds.Where(cloud => !cloud.IsExploding))
        {
            if (FindSpark(cloud) is { } spark)
            {
                cloud.Light(spark.Place, spark.Fire);
                _events.Add(new GameEvent(GameEventKind.GasExploded, spark.Place, cloud.Weapon));
            }
        }
    }

    /// <summary>What lights a cloud: flames, lava, a worm that burns, or another cloud. Null if nothing does.</summary>
    private (Vector Place, GasFire Fire)? FindSpark(Cloud cloud)
    {
        if (_projectiles.Find(shot => shot.Weapon.BurnTime > 0 && cloud.Contains(shot.Position)) is { } flame)
        {
            return (flame.Position, new GasFire(flame.Owner, flame.Weapon, flame.Shot));
        }

        // Nobody has lit the lava, so it is the one who threw the gas there.
        var byItself = new GasFire(cloud.Owner, cloud.Weapon, cloud.Shot);
        if (cloud.LavaPlace is { } lava)
        {
            return (lava, byItself);
        }

        if (_worms.Find(worm => worm is { IsAlive: true, IsBurning: true } && cloud.Touches(worm)) is { Burn: { } burn } burning)
        {
            return (burning.Center, burn is { Weapon: { } weapon, Shot: { } shot } ? new GasFire(burn.Attacker, weapon, shot) : byItself);
        }

        foreach (var other in _clouds)
        {
            if (other.Fire is { } fire && other.FindWayInto(cloud) is { } place)
            {
                return (place, fire);
            }
        }

        return null;
    }

    private void ExplodeClouds()
    {
        foreach (var cloud in _clouds)
        {
            if (cloud.Fire is not { } fire || cloud.TicksBurned > Cloud.BurnTime)
            {
                continue;
            }

            // The owner last, so killing both worms at once gives the same kills no matter who lit it.
            foreach (var worm in _targets[fire.Owner].OrderBy(worm => worm == fire.Owner))
            {
                if (worm.IsAlive && cloud.Burns(worm) && fire.Reached.Add(worm))
                {
                    var away = worm.Center - cloud.SparkPosition;
                    Hurt(worm, GasFire.Damage, fire.Weapon, fire.Shot, fire.Owner, away);
                    Push(worm, away.WithLength(GasFire.KnockBack), fire.Owner);
                }
            }

            if (cloud.TicksBurned == Cloud.BurnTime)
            {
                FinishExplosion(cloud, fire);
            }

            EndRoundIfWon(fire.Owner);
        }
    }

    /// <summary>Crates, mines and dirt get hit when all of the gas has burned.</summary>
    private void FinishExplosion(Cloud cloud, GasFire fire)
    {
        HurtCrates(crate => cloud.Contains(crate.Center) ? GasFire.Damage : 0, fire.Owner, fire.Shot.DamagePercent);
        foreach (var mine in _projectiles.Where(shot => shot.Weapon.TriggerRadius > 0 && cloud.Contains(shot.LastOpenPosition)))
        {
            mine.SetOff();
        }

        fire.Owner.Stats.DirtRemoved += Terrain.BlastAround([.. cloud.FindCells()], GasDigDepth);
    }

    /// <summary>Leaves a blob of dirt, but never on top of worms, crates or flags.</summary>
    private void AddDirt(Projectile projectile)
    {
        var position = projectile.LastOpenPosition;
        var added = Terrain.AddDirt(
            Units.ToCell(position.X),
            Units.ToCell(position.Y),
            projectile.Weapon.DirtRadius,
            IsTaken);
        _events.Add(new GameEvent(GameEventKind.DirtAdded, position, projectile.Weapon, Amount: added));
    }

    /// <summary>Whether a worm, a crate or a flag is in this cell, so there must not be any ground.</summary>
    private bool IsTaken(int x, int y) =>
        _worms.Any(worm => worm.IsAlive && Units.BoxCovers(worm.Position, Worm.Width, Worm.Height, x, y))
        || _crates.Any(crate => Units.BoxCovers(crate.Position, Crate.Size, Crate.Size, x, y))
        || _flags.Any(flag => flag.Covers(x, y));

    private void MoveSand()
    {
        Sand.Step(Tick, IsTaken);
        if (Sand.Falling.Count == 0)
        {
            return;
        }

        foreach (var worm in _worms.Where(worm => worm.IsAlive))
        {
            worm.RiseInSand(Terrain);
        }

        _crates.ForEach(crate => crate.RiseInSand(Terrain));
        _flags.ForEach(flag => flag.RiseInSand(Terrain));
    }

    private void MoveWaterAndLava()
    {
        _water.Step(Tick);
        _lava.Step(Tick);
        _evaporation.Step(Tick, _events);
        _cooling.Step(Tick, IsTaken);
        if (Tick % LavaFlowDelay != 0)
        {
            return;
        }

        foreach (var flag in _flags)
        {
            // Lava that gets into the cave of a flag is gone, so nobody can lose the way home.
            var middle = flag.Home with { Y = flag.Home.Y - FlagPlaces.FloorDepth * Units.PerCell };
            RemoveLava(middle, FlagPlaces.CaveRadius);
        }
    }

    private void RemoveLava(Vector position, int radius) =>
        Terrain.Replace(Units.ToCell(position.X), Units.ToCell(position.Y), radius, Cell.Lava, Cell.Air);

    private void Explode(Projectile projectile)
    {
        var removed = Terrain.Blast(
            Units.ToCell(projectile.Position.X),
            Units.ToCell(projectile.Position.Y),
            projectile.Weapon.BlastRadius);
        projectile.Owner.Stats.DirtRemoved += removed;
        _events.Add(new GameEvent(GameEventKind.Exploded, projectile.Position, projectile.Weapon, Amount: removed));
        SetOffMines(projectile);
        ThrowCluster(projectile);

        // The owner last, so killing both worms at once gives the same kills no matter who fired.
        foreach (var worm in _targets[projectile.Owner].OrderBy(worm => worm == projectile.Owner))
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

            Hurt(worm, damage, projectile.Weapon, projectile.Shot, projectile.Owner, worm.Center - projectile.Position);
            Push(worm, projectile.PushOn(worm), projectile.Owner);
            if (!worm.IsAlive || !projectile.Hit(worm))
            {
                continue;
            }

            if (projectile.Weapon.BurnTime > 0)
            {
                worm.Burn = LastingHurt.Burn(projectile.Owner, projectile.Weapon, projectile.Shot);
            }

            if (projectile.Weapon.PoisonTime > 0)
            {
                worm.Poison = LastingHurt.Poison(projectile.Owner, projectile.Weapon, projectile.Shot);
            }
        }

        if (projectile.Weapon.CloudRadius > 0)
        {
            AddCloud(projectile.LastOpenPosition, projectile.Owner, projectile.Weapon, projectile.Shot);
        }

        HurtCrates(projectile.DamageTo, projectile.Owner, projectile.Shot.DamagePercent);

        EndRoundIfWon(projectile.Owner);
    }

    private void HurtFallenWorms()
    {
        foreach (var worm in _worms.Where(worm => FallsHurt && worm.IsAlive && worm.FallDamage > 0))
        {
            var damage = worm.FallDamage;
            _events.Add(new GameEvent(GameEventKind.LandedHard, worm.Position, Worm: worm, Amount: damage));
            var attacker = worm.PushedBy ?? worm;
            Hurt(worm, damage, weapon: null, shot: null, attacker, Up);
            EndRoundIfWon(attacker);
        }
    }

    /// <summary>What is in a destroyed crate is lost.</summary>
    private void HurtCrates(Func<Crate, int> damageTo, Worm attacker, int damagePercent)
    {
        foreach (var crate in BreakableCrates.ToList())
        {
            var damage = damageTo(crate);
            if (damage == 0)
            {
                continue;
            }

            damage = attacker.Strengthen(damage, damagePercent);
            crate.TakeDamage(damage);
            _events.Add(new GameEvent(GameEventKind.CrateHit, crate.Center, Amount: damage, CrateKind: crate.Kind));
            if (crate.IsDestroyed)
            {
                _crates.Remove(crate);
                _events.Add(new GameEvent(GameEventKind.CrateDestroyed, crate.Center, CrateKind: crate.Kind));
            }
        }
    }

    /// <param name="shot">The shot that did it, or null for the shovel.</param>
    private void Hurt(
        Worm worm,
        int damage,
        Weapon? weapon,
        Shot? shot,
        Worm attacker,
        Vector direction,
        GameEventKind kind = GameEventKind.WormHurt)
    {
        // Not a fall or lava, which have no weapon.
        if (weapon != null)
        {
            damage = attacker.Strengthen(damage, shot?.DamagePercent ?? attacker.DamagePercent);
            if (worm.Team != attacker.Team)
            {
                worm.RememberHit(attacker);
            }
        }

        damage = worm.DamageToTake(damage);
        if (worm.Team != attacker.Team && weapon != null)
        {
            attacker.Stats.AddDamage(shot?.Weapon ?? weapon, Math.Min(damage, worm.Toughness));
            if (shot is { HasHit: false })
            {
                shot.HasHit = true;
                attacker.Stats.AddHit();
            }
        }

        var shielded = worm.TakeDamage(damage);
        if (shielded > 0)
        {
            var shieldKind = worm.Shield > 0 ? GameEventKind.ShieldHit : GameEventKind.ShieldBroken;
            _events.Add(new GameEvent(shieldKind, worm.Center, weapon, worm, shielded, HitDirection: direction));
        }

        if (damage > shielded)
        {
            _events.Add(new GameEvent(
                kind, worm.Center, weapon, worm, damage - shielded, HitDirection: direction));
        }

        if (!worm.IsAlive)
        {
            _events.Add(new GameEvent(GameEventKind.WormDied, worm.Center, Worm: worm, HitDirection: direction));
            worm.Stats.AddDeath();
            if (worm.Team == attacker.Team)
            {
                // Kills only decide a normal game, so there is nothing to lose in the others.
                if (Mode == GameMode.Normal)
                {
                    attacker.Kills = Math.Max(0, attacker.Kills - 1);
                    attacker.Team.LoseKill();
                }

                PayForOwnKill(attacker.Team, shot);
            }
            else
            {
                attacker.Kills++;
                attacker.Team.AddKill();
                attacker.Stats.AddKill();

                RefundOwnKill(attacker.Team, shot);

                // The weapon it was fired with, also when a small grenade from a cluster did it.
                if (Mode == GameMode.GunGame && shot != null)
                {
                    foreach (var member in attacker.Team.Members.Where(member => member.Finish(shot.Weapon)))
                    {
                        _events.Add(new GameEvent(GameEventKind.WeaponFinished, member.Center, shot.Weapon, member));
                    }
                }
            }
        }
    }

    /// <summary>
    /// In a gun game, a worm that kills itself or a teammate loses progress for its team, unless the same shot kills an
    /// enemy too. Only once for each shot.
    /// </summary>
    private void PayForOwnKill(Team team, Shot? shot)
    {
        if (Mode != GameMode.GunGame || shot is not { HasKilled: false, BroughtBack: null })
        {
            return;
        }

        foreach (var member in team.Members)
        {
            if (member.BringBackLastFinished() is { } weapon)
            {
                shot.BroughtBack = weapon;
                _events.Add(new GameEvent(GameEventKind.WeaponBroughtBack, member.Center, weapon, member));
            }
        }
    }

    /// <summary>The small grenades of a cluster can kill the worm that fired it first, and another one after that.</summary>
    private static void RefundOwnKill(Team team, Shot? shot)
    {
        if (shot == null)
        {
            return;
        }

        shot.HasKilled = true;
        if (shot.BroughtBack is { } weapon)
        {
            foreach (var member in team.Members)
            {
                member.Finish(weapon);
            }

            shot.BroughtBack = null;
        }
    }

    private void EndRoundIfWon(Worm worm)
    {
        var hasWon = Mode switch
        {
            GameMode.GunGame => worm.WeaponsFinished == worm.WeaponsToFinish,
            GameMode.CaptureTheFlag => worm.Team.FlagsCaptured >= _flagsToWin,
            _ => worm.Team.Kills >= _killsToWin,
        };
        if (Winner == null && hasWon)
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
            Launch(shot.Owner, cluster, shot.Shot, shot.LastOpenPosition, thrown);
        }
    }

    /// <summary>One that floats has no ground next to it for a shot to explode on, so it must be hit in the air.</summary>
    private void SetOffFloatingMines(Vector start, Vector end)
    {
        foreach (var mine in _projectiles.Where(projectile => projectile.Weapon.Floats))
        {
            if (mine.Position.DistanceToPath(start, end) <= ReachToMines)
            {
                mine.SetOff();
            }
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
            if (crate.HasBurned)
            {
                _crates.RemoveAt(i);
                _events.Add(new GameEvent(GameEventKind.CrateDestroyed, crate.Center, CrateKind: crate.Kind));
                continue;
            }

            foreach (var worm in _worms)
            {
                if (worm.IsAlive && crate.Touches(worm) && IsUseful(crate, worm))
                {
                    Open(crate, worm);
                    _crates.RemoveAt(i);
                    break;
                }
            }
        }
    }

    /// <summary>A worm leaves a crate alone when it has no use for it, so it is not wasted.</summary>
    internal static bool IsUseful(Crate crate, Worm worm) => crate.Kind switch
    {
        CrateKind.Health => worm.Health < worm.MaxHealth || worm.IsPoisoned,
        CrateKind.PowerUp => PowerUp.All.Any(worm.CanUse),
        _ => true,
    };

    private void Open(Crate crate, Worm worm)
    {
        worm.Stats.CratesTaken++;
        if (crate.Weapon != null)
        {
            worm.PickUp(crate.Weapon);
            _events.Add(new GameEvent(GameEventKind.WeaponPickedUp, crate.Position, crate.Weapon, worm));
        }
        else if (crate.Kind == CrateKind.PowerUp)
        {
            // Chosen now and not when the crate dropped, so it is always something this worm can use.
            var useful = PowerUp.All.Where(worm.CanUse).ToList();
            var powerUp = useful[_random.Next(0, useful.Count)];
            worm.Take(powerUp);
            _events.Add(new GameEvent(
                GameEventKind.PowerUpPickedUp,
                worm.Center,
                Worm: worm,
                Amount: worm.LevelOf(powerUp),
                PowerUp: powerUp));
        }
        else
        {
            var healed = worm.Heal(_healthPerCrate);
            worm.Poison = null;
            _events.Add(new GameEvent(GameEventKind.HealthPickedUp, worm.Center, Worm: worm, Amount: healed));
        }
    }

    private void MoveFlags()
    {
        foreach (var flag in _flags)
        {
            flag.Step(Terrain);
            if (flag.Carrier is { } carrier)
            {
                Carry(flag, carrier);
            }
            else if (!flag.IsHome && (IsLost(flag) || FindFinder(flag) != null))
            {
                var finder = IsLost(flag) ? null : FindFinder(flag);
                flag.GoHome();
                _events.Add(new GameEvent(GameEventKind.FlagReturned, flag.Position, Worm: finder));
            }
            else if (_worms.Find(worm => worm.Team != flag.Team && worm.IsAlive && flag.IsTouchedBy(worm)) is { } thief)
            {
                flag.GiveTo(thief);
                _events.Add(new GameEvent(GameEventKind.FlagTaken, thief.Center, Worm: thief));
            }
        }
    }

    /// <summary>Whether nobody has come for it in a long time, or it lies in lava.</summary>
    private bool IsLost(Flag flag) => flag.TicksToReturn <= 0 || flag.IsInLava(Terrain);

    /// <summary>A worm of the flag's own team that touches it.</summary>
    private static Worm? FindFinder(Flag flag) =>
        flag.Team.Members.FirstOrDefault(worm => worm.IsAlive && flag.IsTouchedBy(worm));

    private void Carry(Flag flag, Worm carrier)
    {
        if (!carrier.IsAlive)
        {
            flag.Drop();
            _events.Add(new GameEvent(GameEventKind.FlagDropped, flag.Position, Worm: carrier));
            return;
        }

        // Its own flag must be there too, so two worms with each other's flags have to fight about it.
        var own = _flags.Find(other => other.Team == carrier.Team)!;
        if (own.IsHome && own.IsPlatformTouchedBy(carrier))
        {
            flag.GoHome();
            carrier.FlagsCaptured++;
            _events.Add(new GameEvent(GameEventKind.FlagCaptured, carrier.Center, Worm: carrier));
            EndRoundIfWon(carrier);
        }
    }

    private void DropCrates()
    {
        if (_weaponCrateClock.Tick(CountCrates(CrateKind.Weapon)))
        {
            DropWeaponCrate();
        }

        if (_healthCrateClock.Tick(CountCrates(CrateKind.Health)))
        {
            DropCrate(CrateKind.Health);
        }

        if (_powerUpCrateClock.Tick(CountCrates(CrateKind.PowerUp)))
        {
            DropCrate(CrateKind.PowerUp);
        }
    }

    private int CountCrates(CrateKind kind) => _crates.Count(crate => crate.Kind == kind);

    private void DropWeaponCrate()
    {
        if (_crateWeapons.Length > 0)
        {
            DropCrate(CrateKind.Weapon, _crateWeapons[_random.Next(0, _crateWeapons.Length)]);
        }
    }

    private void DropCrate(CrateKind kind, Weapon? weapon = null)
    {
        if (FindCratePlace() is { } position)
        {
            AddCrate(kind, weapon, position);
        }
    }

    internal Crate AddCrate(CrateKind kind, Weapon? weapon, Vector position)
    {
        var crate = new Crate(_nextCrateId++, kind, weapon, position);
        _crates.Add(crate);
        return crate;
    }

    /// <summary>A random place in the open, or null if none of the places it tries has room.</summary>
    private Vector? FindCratePlace()
    {
        for (var i = 0; i < CratePlacesToTry; i++)
        {
            var position = ToPosition(_random.Next(0, Terrain.Width), _random.Next(0, Terrain.Height));
            if (Terrain.HasRoom(position, Crate.Size, Crate.Size) && !Terrain.IsLava(position))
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
                var lost = worm.Respawn(FindSpawn(worm), _random, _weaponsOnDeath);
                _events.Add(new GameEvent(GameEventKind.WormRespawned, worm.Center));
                if (lost != null)
                {
                    _events.Add(new GameEvent(GameEventKind.WeaponLost, worm.Center, lost, worm));
                }
            }
        }
    }

    /// <summary>
    /// In capture the flag, a worm always comes back at its flag. Otherwise it tries some random places and picks the
    /// one farthest from the living enemies, but not next to lava if it can be avoided.
    /// </summary>
    private Vector FindSpawn(Worm worm)
    {
        if (_flags.Find(flag => flag.Team == worm.Team) is { } own)
        {
            var members = worm.Team.Members;
            return PlaceAtFlag(own, members.TakeWhile(member => member != worm).Count(), members.Count);
        }

        var best = (X: 0, Y: 0, Distance: -1);

        for (var i = 0; i < SpawnCandidates; i++)
        {
            var x = _random.Next(SpawnMargin, Terrain.Width - SpawnMargin);
            var y = _random.Next(SpawnMargin, Terrain.Height - SpawnMargin);
            var distance = Terrain.HasNear(x, y, SafeFromLava, Cell.Lava) ? 0 : DistanceToNearestEnemy(worm, ToPosition(x, y));
            if (distance > best.Distance)
            {
                best = (x, y, distance);
            }
        }

        return DigSpawnCave(best.X, best.Y);
    }

    private static bool IsOnLeft(int team) => team % 2 == 0;

    /// <summary>Teammates stand side by side on their platform.</summary>
    private static Vector PlaceAtFlag(Flag flag, int member, int teamSize) =>
        flag.Home with { X = flag.Home.X + (2 * member - (teamSize - 1)) * SpaceAtFlag / 2 };

    internal bool CanHurt(Worm attacker, Worm worm) => HasFriendlyFire || !attacker.IsTeammateOf(worm);

    private int DistanceToNearestEnemy(Worm self, Vector position)
    {
        var nearest = int.MaxValue;
        foreach (var worm in _worms)
        {
            if (worm.IsAlive && worm.Team != self.Team)
            {
                nearest = Math.Min(nearest, position.DistanceTo(worm.Position));
            }
        }

        return nearest;
    }

    private Vector DigSpawnCave(int x, int y)
    {
        Terrain.Replace(x, y, SafeFromLava, Cell.Lava, Cell.Air);
        Terrain.Fill(x, y, SpawnRadius, Cell.Air);
        Terrain.RemoveLoosePieces(x, y, SpawnRadius);
        return ToPosition(x, y);
    }

    /// <summary>Without the ones that cannot kill anyone, or nobody could win.</summary>
    private static ImmutableArray<Weapon> WeaponsForGunGame(ImmutableArray<Weapon> weapons)
    {
        var deadly = weapons.RemoveAll(weapon => weapon.DirtRadius > 0);
        return deadly.IsEmpty ? Weapon.AtStart : deadly;
    }

    private static Vector ToPosition(int cellX, int cellY) => new(cellX * Units.PerCell, cellY * Units.PerCell);
}

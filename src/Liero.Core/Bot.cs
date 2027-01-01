namespace Liero.Core;

/// <summary>
/// A player controlled by the computer. It looks at the world and presses buttons, just like a person, so the world
/// never knows the difference. It never changes the world.
/// </summary>
public sealed class Bot
{
    private const int ThinkDelay = 6;

    /// <summary>Ticks it looks ahead when it compares weapons.</summary>
    private const int FightTime = 120;

    /// <summary>Another weapon must be this much better before it is worth switching to, in percent.</summary>
    private const int WorthSwitching = 140;

    /// <summary>How much more, in percent, it can like its favorite weapon. It changes its mind now and then.</summary>
    private const int MostTaste = 200;
    private const int NewTasteDelay = 900;

    private const int NewErrorDelay = 45;
    private const int NewMoodDelay = 40;
    private const int MostLead = 60;

    private const int CrateDistance = 110 * Units.PerCell;
    /// <summary>How far away a crate can be when it is on its way to a flag.</summary>
    private const int SmallDetour = 30 * Units.PerCell;
    private const int StabDistance = 12 * Units.PerCell;

    /// <summary>It comes closer than this when it can, even if it already hits.</summary>
    private const int FightDistance = 50 * Units.PerCell;

    private readonly int _player;
    private readonly BotLevel _level;
    private readonly World _world;
    private readonly SeededRandom _random;
    private readonly BotLegs _legs;
    private readonly BotBrake _brake;
    private readonly BotClouds _clouds;
    private readonly BotFire _fire;
    private readonly BotLava _lava;
    private readonly BotMines _mines;
    private readonly BotExplosives _explosives;
    private readonly BotFriends _friends;
    private readonly bool _isGuard;
    private readonly Queue<(Vector Position, Vector Velocity)> _seen = [];
    private readonly Dictionary<Weapon, int> _values = [];
    private readonly Dictionary<Weapon, int> _taste = [];

    private PlayerInput _previous;
    private BotShot? _shot;
    private Weapon? _wanted;
    private Vector _error;
    private bool _wantsToShoot = true;
    private int _tick;
    private int _weaponToTry;
    private int _ticksToSwitch;
    private int _ticksWithShot;

    /// <param name="player">Which worm it plays, counted from 0.</param>
    /// <param name="seed">The same seed makes it do the same things in the same world.</param>
    /// <param name="isGuard">In capture the flag, whether it stays at its own flag while a teammate gets the other.</param>
    public Bot(World world, int player, BotLevel level, uint seed, bool isGuard = false)
    {
        _world = world;
        _player = player;
        _level = level;
        _random = new SeededRandom(seed);
        _legs = new BotLegs(world.Terrain, _random);
        _brake = new BotBrake(world);
        _clouds = new BotClouds(world);
        _fire = new BotFire(world);
        _lava = new BotLava(world);
        _mines = new BotMines(world, player);
        _explosives = new BotExplosives(world, player);
        _friends = new BotFriends(world);
        _isGuard = isGuard;
    }

    /// <summary>In a gun game, health does not matter, but killing itself does, unless the enemy dies too.</summary>
    private int? HealthToKill(Worm enemy) => _world.Mode == GameMode.GunGame ? enemy.Toughness : null;

    /// <summary>In a gun game, a kill with the shovel only gives the other worm its health back.</summary>
    private bool CanWinWithShovel => _world.Mode != GameMode.GunGame;

    /// <summary>The buttons it holds in the next tick. Call it once for each tick.</summary>
    public PlayerInput Think()
    {
        var worm = _world.Worms[_player];
        _tick++;
        _previous = worm.IsAlive && _world.Winner == null ? PlaySafely(worm) : PlayerInput.None;
        if (worm.MustReleaseFire || MustSteadyItsGun(worm))
        {
            _previous &= ~PlayerInput.Fire;
        }

        _previous = _friends.HoldFire(worm, _shot == null ? null : FindEnemy(worm), _previous);
        return _previous;
    }

    private PlayerInput PlaySafely(Worm worm)
    {
        if (_lava.Escape(worm, _previous) is { } escape)
        {
            _shot = null;
            return escape;
        }

        var input = _lava.StayOut(worm, _mines.Avoid(worm, _fire.StayOut(worm, _clouds.StayOut(worm, Play(worm))), _previous), _previous);
        return _brake.Brake(worm, input, _previous);
    }

    /// <summary>Shoots in short bursts with a gun that sprays, unless the enemy is so close that it hits anyway.</summary>
    private bool MustSteadyItsGun(Worm worm) =>
        _shot != null
        && worm.HeldWeapon is { Weapon.SpreadGrowth: > 0 } held
        && held.NextSpread > held.Weapon.Spread
        && FindEnemy(worm) is { } enemy
        && BotSights.SprayWidth(worm, enemy, held.NextSpread) > Worm.Height;

    private Worm? FindEnemy(Worm worm) =>
        _world.Worms
            .Where(other => other.Team != worm.Team && other.IsAlive)
            .MinBy(other => other.Center.DistanceTo(worm.Center));

    private PlayerInput Play(Worm worm)
    {
        var enemy = FindEnemy(worm);
        if (enemy == null)
        {
            _seen.Clear();
            _shot = null;
            _values.Clear();
            var tool = ChooseWeapon(worm);
            var alone = _fire.FindWayOut(worm) ?? _clouds.FindWayOut(worm) ?? FindGoal(worm, null) ?? BotPlan.FindFlagGoal(_world, worm);
            return tool | (alone is { } place ? _legs.GoTo(worm, place, _previous) : _legs.Stop(worm, _previous));
        }

        Watch(worm, enemy);
        var switching = ChooseWeapon(worm);

        if ((_explosives.FindWayOut(worm) ?? _fire.FindWayOut(worm) ?? _clouds.FindWayOut(worm)) is { } wayOut)
        {
            return switching | _legs.GoTo(worm, wayOut, _previous) | (_shot is { } last ? ShootIfAimed(worm, last) : PlayerInput.None);
        }

        var guardPlace = _isGuard ? BotPlan.FindGuardPlace(_world, worm) : null;
        var mustFight = guardPlace is { } guarded && BotPlan.IsInDanger(_world, worm, guarded);
        var isWaiting = !mustFight && guardPlace is { } waitingPlace && BotPlan.IsAtGuardPlace(worm, waitingPlace);
        var flagGoal = mustFight ? null : guardPlace ?? BotPlan.FindFlagGoal(_world, worm);
        var isInAHurry = flagGoal != null && !isWaiting && BotPlan.IsInAHurry(worm, enemy);
        if (_shot is { } shot && !isInAHurry)
        {
            _ticksWithShot++;
            return switching | Fight(worm, enemy, shot);
        }

        _ticksWithShot = 0;
        if (worm.Center.DistanceTo(enemy.Center) < StabDistance && !isInAHurry && CanWinWithShovel)
        {
            return switching | Stab(worm, enemy);
        }

        var crate = FindGoal(worm, enemy);
        if ((isInAHurry || isWaiting) && crate?.DistanceTo(worm.Center) > SmallDetour)
        {
            crate = null;
        }

        if (isWaiting && crate == null)
        {
            return switching | Prepare(worm) | _legs.Stop(worm, _previous);
        }

        var running = _legs.GoTo(worm, crate ?? flagGoal ?? enemy.Center, _previous);
        return switching | Prepare(worm) | running | (isInAHurry ? ShootOnTheRun(worm, running) : PlayerInput.None);
    }

    /// <summary>Only when it runs the right way, and does not need its aim to dig.</summary>
    private PlayerInput ShootOnTheRun(Worm worm, PlayerInput running)
    {
        const PlayerInput Aiming = PlayerInput.Dig | PlayerInput.AimUp | PlayerInput.AimDown;
        if (_shot is not { } shot || (running & Aiming) != 0 || worm.FacesRight != shot.FacesRight)
        {
            return PlayerInput.None;
        }

        var isAimed = Math.Abs(worm.Aim - shot.Aim) < 15;
        return BotLegs.AimAt(worm, shot.Aim, tolerance: 14)
            | (isAimed && _wantsToShoot ? PlayerInput.Fire : PlayerInput.None);
    }

    /// <summary>Without turning towards the enemy.</summary>
    private PlayerInput ShootIfAimed(Worm worm, BotShot shot) =>
        _wantsToShoot && worm.FacesRight == shot.FacesRight && Math.Abs(worm.Aim - shot.Aim) < 15
            ? PlayerInput.Fire
            : PlayerInput.None;

    /// <summary>Remembers where the enemy was a moment ago, and finds out how to hit it with the weapon it holds.</summary>
    private void Watch(Worm worm, Worm enemy)
    {
        _seen.Enqueue((enemy.Position, enemy.Velocity));
        while (_seen.Count > _level.Reaction)
        {
            _seen.Dequeue();
        }

        if (_tick % NewErrorDelay == 0)
        {
            _error = new Vector(RandomError(), RandomError());
        }

        if (_tick % NewTasteDelay == 0)
        {
            _taste.Clear();
        }

        if (_tick % NewMoodDelay == 0)
        {
            _wantsToShoot = _random.Next(0, 100) < _level.Eagerness;
        }

        // Bots take turns, and each looks at one weapon at a time, so no tick takes long.
        var turn = (_tick + _player) % ThinkDelay;
        if (turn == 0)
        {
            _shot = null;
        }

        if (turn == 0 && worm.HeldWeapon is { } held)
        {
            _shot = FindShot(worm, enemy, held.Weapon);
            _values[held.Weapon] = ValueOf(held, _shot) * TasteFor(held.Weapon) / 100;
        }

        if (turn == ThinkDelay / 2 && worm.Weapons.Count > 1)
        {
            _weaponToTry = (_weaponToTry + 1) % worm.Weapons.Count;
            var other = worm.Weapons[_weaponToTry];
            var shot = FindShot(worm, enemy, other.Weapon);
            _values[other.Weapon] = ValueOf(other, shot) * TasteFor(other.Weapon) / 100;
        }
    }

    private BotShot? FindShot(Worm worm, Worm enemy, Weapon weapon) =>
        BotSights.Find(_world.Terrain, _world.Clouds, worm, Imagine(worm, enemy, weapon), weapon, HealthToKill(enemy));

    /// <summary>Always taking the best weapon would be dull to play against.</summary>
    private int TasteFor(Weapon weapon)
    {
        if (!_taste.TryGetValue(weapon, out var taste))
        {
            _taste[weapon] = taste = _random.Next(100, 100 + MostTaste + 1);
        }

        return taste;
    }

    private int RandomError() => _random.Next(-_level.AimError * 1000, _level.AimError * 1000 + 1);

    /// <summary>A worm where it thinks that the enemy will be when the shot gets there.</summary>
    private Worm Imagine(Worm worm, Worm enemy, Weapon weapon)
    {
        var (position, velocity) = _seen.Peek();
        var distance = worm.Position.DistanceTo(position);
        var flight = weapon.Speed > 0 ? distance / weapon.Speed : 0;
        var lead = Math.Min(flight + _seen.Count, MostLead);
        var place = position with { X = position.X + velocity.X * lead };
        if (!_world.Terrain.HasRoom(place, Worm.Width, Worm.Height))
        {
            place = position;
        }

        // The error grows with the distance.
        var share = distance / (100 * Units.PerCell / 100);
        return new Worm(
            new Vector(place.X + _error.X / 100 * share, place.Y + _error.Y / 100 * share),
            [],
            damageTakenPercent: enemy.DamageTakenPercent);
    }

    /// <summary>How much damage this weapon could do in the next moments.</summary>
    private static int ValueOf(CarriedWeapon carried, BotShot? shot)
    {
        if (shot is not { } best)
        {
            return 0;
        }

        var weapon = carried.Weapon;
        var ticks = FightTime - carried.CooldownLeft;
        var ammo = carried.CooldownLeft > 0 ? weapon.MagazineSize : carried.Ammo;
        var shots = 0;
        while (ticks > 0)
        {
            var next = weapon.MagazineSize == 0
                ? ticks / weapon.FireDelay + 1
                : Math.Min(ammo, ticks / weapon.FireDelay + 1);
            shots += next;
            ticks -= next * weapon.FireDelay + weapon.Cooldown;
            ammo = weapon.MagazineSize;
        }

        // Poison lasts the whole fight, no matter how many shots hit.
        return shots * best.Value + (weapon.PoisonTime > 0 ? FightTime / LastingHurt.PoisonDelay : 0);
    }

    private PlayerInput ChooseWeapon(Worm worm)
    {
        _ticksToSwitch--;
        if (_wanted != null && worm.Weapons.All(carried => carried.Weapon != _wanted))
        {
            _wanted = null;
        }

        if (_shot == null && _legs.WantedWeapon is { } digger)
        {
            // There is nobody to shoot at, but there is dirt in the way.
            _wanted = digger;
        }
        else if (_ticksToSwitch <= 0 && worm.HeldWeapon is { } held)
        {
            _ticksToSwitch = _level.Patience;
            var best = worm.Weapons.MaxBy(carried => _values.GetValueOrDefault(carried.Weapon))!.Weapon;
            var bestValue = _values.GetValueOrDefault(best);
            if (bestValue * 100 > _values.GetValueOrDefault(held.Weapon) * WorthSwitching)
            {
                _wanted = best;
            }
            else if (bestValue == 0 && _level.ReloadsAhead && held.CooldownLeft == 0)
            {
                // A weapon only loads in the worm's hands.
                _wanted = worm.Weapons.FirstOrDefault(carried => carried.CooldownLeft > 0)?.Weapon ?? _wanted;
            }
        }

        if (_wanted == null || worm.Weapon == _wanted)
        {
            _wanted = null;
            return PlayerInput.None;
        }

        _shot = null;
        return BotLegs.Press(PlayerInput.NextWeapon, _previous);
    }

    private PlayerInput Fight(Worm worm, Worm enemy, BotShot shot)
    {
        var input = _legs.Stop(worm, _previous);
        var forwards = shot.FacesRight ? PlayerInput.Right : PlayerInput.Left;
        var isAimed = worm.FacesRight == shot.FacesRight && Math.Abs(worm.Aim - shot.Aim) < 15;
        input |= BotLegs.AimAt(worm, shot.Aim, tolerance: 14);

        if (worm.FacesRight != shot.FacesRight || worm.Center.DistanceTo(enemy.Center) > FightDistance)
        {
            input |= forwards;
        }

        if (isAimed && _wantsToShoot && _ticksWithShot >= _level.Reaction / 2)
        {
            // Weapons that fire one shot at a time also work when the button is held.
            input |= PlayerInput.Fire;
        }

        if (_tick % 20 == 0 && worm.IsOnGround(_world.Terrain) && _random.Next(0, 100) < _level.Dodging)
        {
            input |= PlayerInput.Jump;
        }

        return input;
    }

    private PlayerInput Stab(Worm worm, Worm enemy)
    {
        var way = enemy.Center - worm.Center;
        return _legs.Stop(worm, _previous)
            | (way.X >= 0 ? PlayerInput.Right : PlayerInput.Left)
            | BotLegs.AimAt(worm, way.Steepness(), tolerance: 15)
            | PlayerInput.Dig;
    }

    /// <summary>Loads a weapon that is almost empty while there is nobody to shoot at.</summary>
    private PlayerInput Prepare(Worm worm) =>
        _level.ReloadsAhead && _legs.WantedWeapon == null && worm.HeldWeapon is { CooldownLeft: 0 } held && held.Ammo * 3 < held.Weapon.MagazineSize
            ? BotLegs.Press(PlayerInput.Reload, _previous)
            : PlayerInput.None;

    /// <summary>A crate that is worth a detour, or null to go for the enemy.</summary>
    private Vector? FindGoal(Worm worm, Worm? enemy)
    {
        var isUnarmed = worm.Weapons.All(carried => carried.Weapon.DirtRadius > 0);
        var enemyDistance = enemy?.Center.DistanceTo(worm.Center) ?? int.MaxValue;
        var crate = _world.Crates
            .Where(crate => World.IsUseful(crate, worm) && !crate.IsInLava(_world.Terrain))
            .Where(crate => Reach(crate) is var reach && crate.Center.DistanceTo(worm.Center) < reach)
            .MinBy(crate => crate.Center.DistanceTo(worm.Center));
        return crate?.Center;

        int Reach(Crate crate)
        {
            var isNeeded = crate.Kind == CrateKind.Weapon ? isUnarmed : crate.Kind == CrateKind.Health && worm.Health < 50;
            return isNeeded ? int.MaxValue : Math.Min(CrateDistance, enemyDistance);
        }
    }
}

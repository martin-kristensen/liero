namespace Liero.Core.Tests;

public class FireAndHomingTests
{
    private const int FloorY = 150;

    [Fact]
    public void Flames_reach_a_near_worm_but_not_one_far_away()
    {
        var near = CreateWorld(Weapon.Flamethrower, distance: 45);
        var far = CreateWorld(Weapon.Flamethrower, distance: 80);

        Run(near, PlayerInput.Fire, 60);
        Run(far, PlayerInput.Fire, 400);

        Assert.True(near.Worms[1].Health < Worm.StartHealth);
        Assert.Equal(Worm.StartHealth, far.Worms[1].Health);
    }

    [Fact]
    public void Three_seconds_of_flames_kill_a_worm_that_stands_close()
    {
        var world = CreateWorld(Weapon.Flamethrower, distance: 15);

        Run(world, PlayerInput.Fire, 180);

        Assert.Equal(1, world.Worms[0].Kills);
    }

    [Fact]
    public void A_worm_keeps_burning_for_a_while_after_the_last_flame()
    {
        var world = CreateWorld(Weapon.Flamethrower, distance: 15);
        Run(world, PlayerInput.Fire, 20);
        RunUntil(world, () => world.Projectiles.Count == 0);
        var worm = world.Worms[1];
        Assert.True(worm.IsBurning);
        var health = worm.Health;

        RunUntil(world, () => !worm.IsBurning);

        Assert.InRange(health - worm.Health, 22, 28);
        health = worm.Health;
        Run(world, PlayerInput.None, 60);
        Assert.Equal(health, worm.Health);
    }

    [Fact]
    public void A_new_flame_starts_the_burning_over_but_does_not_add_to_it()
    {
        var world = CreateWorld(Weapon.Flamethrower, distance: 15);
        var worm = world.Worms[1];
        Run(world, PlayerInput.Fire, 1);
        RunUntil(world, () => world.Projectiles.Count == 0);
        Run(world, PlayerInput.None, 120);
        Assert.InRange(worm.Burn!.TicksLeft, 1, Weapon.Flamethrower.BurnTime - 120);

        Run(world, PlayerInput.Fire, 1);
        RunUntil(world, () => world.Projectiles.Count == 0);

        Assert.InRange(worm.Burn!.TicksLeft, Weapon.Flamethrower.BurnTime - 60, Weapon.Flamethrower.BurnTime);
        var health = worm.Health;
        RunUntil(world, () => !worm.IsBurning);
        Assert.InRange(health - worm.Health, 20, 28);
    }

    [Fact]
    public void Burning_to_death_is_a_kill_for_the_one_who_lit_the_fire()
    {
        var world = CreateWorld(Weapon.Flamethrower, distance: 15);
        Run(world, PlayerInput.Fire, 20);
        RunUntil(world, () => world.Projectiles.Count == 0);
        var worm = world.Worms[1];
        worm.TakeDamage(worm.Health - 1);

        RunUntil(world, () => !worm.IsAlive);

        Assert.False(worm.IsBurning);
        Assert.Equal(1, world.Worms[0].Kills);
    }

    [Fact]
    public void Flames_hardly_hurt_a_wall_and_do_not_go_through_it()
    {
        var world = CreateWorld(Weapon.Flamethrower, distance: 30);
        AddWall(world, distance: 15, thickness: 8);

        Run(world, PlayerInput.Fire, 60);

        Assert.Equal(Worm.StartHealth, world.Worms[1].Health);
        Assert.InRange(world.Worms[0].Stats.DirtRemoved, 1, 40);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(500)]
    [InlineData(900)]
    public void A_homing_rocket_turns_and_hits_a_worm_that_stands_still(int aim)
    {
        var world = CreateWorld(Weapon.HomingRocket, distance: 140);
        while (world.Worms[0].Aim < aim)
        {
            world.Step(PlayerInput.AimUp, PlayerInput.None);
        }

        world.Step(PlayerInput.Fire, PlayerInput.None);
        RunUntil(world, () => world.Projectiles.Count == 0);

        Assert.InRange(world.Worms[1].Health, 1, Worm.StartHealth - 30);
        Assert.Equal(Worm.StartHealth, world.Worms[0].Health);
    }

    [Fact]
    public void A_homing_rocket_flies_into_a_wall_that_is_in_the_way()
    {
        var world = CreateWorld(Weapon.HomingRocket, distance: 140);
        AddWall(world, distance: 60, thickness: 40);

        world.Step(PlayerInput.Fire, PlayerInput.None);
        RunUntil(world, () => world.Projectiles.Count == 0);

        Assert.Equal(Worm.StartHealth, world.Worms[1].Health);
    }

    [Fact]
    public void A_homing_rocket_flies_straight_on_when_nobody_is_left_and_only_impact_stops_it()
    {
        var world = CreateWorld(Weapon.HomingRocket, distance: 30);
        world.Worms[1].TakeDamage(1000);
        world.Step(PlayerInput.Fire, PlayerInput.None);
        var rocket = Assert.Single(world.Projectiles);
        var height = rocket.Position.Y;

        Run(world, PlayerInput.None, 50);

        Assert.Equal(height, rocket.Position.Y);
        Assert.Equal(new Vector(Weapon.HomingRocket.Speed, 0), rocket.Velocity);
        Assert.Null(rocket.TicksLeft);
    }

    [Fact]
    public void Weapons_from_crates_stay_in_the_order_they_were_found()
    {
        var world = CreateWorld(Weapon.MachineGun, distance: 100, startingWeapons: []);
        var worm = world.Worms[0];
        Weapon[] found = [Weapon.Magnum, Weapon.HeavyMachineGun, Weapon.Bazooka, Weapon.Uzi];
        foreach (var weapon in found)
        {
            worm.PickUp(weapon);
        }

        // Finding one again only loads it.
        worm.PickUp(Weapon.HeavyMachineGun);

        var order = new List<Weapon>();
        for (var i = 0; i < found.Length; i++)
        {
            order.Add(worm.Weapon!);
            world.Step(PlayerInput.NextWeapon, PlayerInput.None);
            world.Step(PlayerInput.None, PlayerInput.None);
        }

        Assert.Equal([Weapon.HeavyMachineGun, Weapon.Bazooka, Weapon.Uzi, Weapon.Magnum], order);
    }

    [Fact]
    public void Every_weapon_is_in_the_list_once()
    {
        Assert.Equal(24, Weapon.All.Length);
        Assert.Equal(Weapon.All.Length, Weapon.All.Distinct().Count());
        Assert.Equal(Weapon.MachineGun, Weapon.All[0]);
    }

    [Fact]
    public void The_same_inputs_give_the_same_game()
    {
        var worlds = Enumerable.Range(0, 2)
            .Select(_ => new World(
                seed: 5, playerCount: 2, startingWeapons: [Weapon.Flamethrower, Weapon.HomingRocket]))
            .ToList();
        var buttons = new Random(6);
        for (var tick = 0; tick < 3000; tick++)
        {
            var first = (PlayerInput)buttons.Next(1024) | PlayerInput.Fire;
            var second = (PlayerInput)buttons.Next(1024) | PlayerInput.Fire;
            worlds.ForEach(world => world.Step(first, second));
        }

        Assert.Equal(worlds[0].GetChecksum(), worlds[1].GetChecksum());
    }

    private static void Run(World world, PlayerInput input, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
        {
            world.Step(input, PlayerInput.None);
        }
    }

    private static void RunUntil(World world, Func<bool> isDone)
    {
        for (var tick = 0; tick < 1200; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.None);
            if (isDone())
            {
                return;
            }
        }

        Assert.Fail("It never happened.");
    }

    private static void AddWall(World world, int distance, int thickness)
    {
        var start = Units.ToCell(world.Worms[0].Position.X) + distance;
        for (var x = start; x < start + thickness; x++)
        {
            for (var y = 0; y < FloorY; y++)
            {
                world.Terrain[x, y] = Cell.Dirt;
            }
        }
    }

    /// <summary>Two worms on a rock floor. The first faces the second, which stands some cells to the right.</summary>
    private static World CreateWorld(
        Weapon weapon, int distance, System.Collections.Immutable.ImmutableArray<Weapon>? startingWeapons = null)
    {
        var world = new World(
            TestMaps.RockFloor(width: 600, height: 180, FloorY),
            playerCount: 2,
            startingWeapons: startingWeapons ?? [weapon],
            crateWeapons: [],
            healthCrates: new CrateDrops(Max: 0, Seconds: 20),
            powerUpCrates: new CrateDrops(Max: 0, Seconds: 20));
        Run(world, PlayerInput.None, 200);
        var first = world.Worms[0].Position;
        world.Worms[1].Respawn(first with { X = first.X + distance * Units.PerCell });
        return world;
    }
}

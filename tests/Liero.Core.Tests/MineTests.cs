namespace Liero.Core.Tests;

public class MineTests
{
    private const int FloorY = 80;

    [Fact]
    public void It_arms_after_landing_and_then_blows_up_its_owner_too()
    {
        var world = CreateWorld();
        // Straight down, so it lands at the worm's own feet.
        Run(world, PlayerInput.AimDown, 80);
        var mine = PlaceMine(world);

        var armed = false;
        for (var tick = 0; tick < 120 && !armed; tick++)
        {
            Assert.Equal(Worm.StartHealth, world.Worms[0].Health);
            world.Step(PlayerInput.None, PlayerInput.None);
            armed = world.Events.Any(e => e.Kind == GameEventKind.MineArmed);
        }

        Assert.True(armed);
        Assert.DoesNotContain(mine, world.Projectiles);
        Assert.InRange(world.Worms[0].Health, 1, Worm.StartHealth - 20);
    }

    [Fact]
    public void Aiming_up_throws_it_far_from_its_owner()
    {
        var world = CreateWorld();
        Run(world, PlayerInput.AimUp, 20);
        var mine = PlaceMine(world);
        Run(world, PlayerInput.None, 120);

        Assert.InRange(mine.Position.X - world.Worms[0].Position.X, 40 * Units.PerCell, 60 * Units.PerCell);
    }

    [Fact]
    public void It_waits_until_a_worm_comes_near()
    {
        var world = CreateWorld();
        var mine = PlaceMine(world);
        Run(world, PlayerInput.Left, 40);
        Run(world, PlayerInput.None, 200);
        Assert.True(mine.IsArmed);
        Assert.Contains(mine, world.Projectiles);

        // The other worm walks into it.
        for (var tick = 0; tick < 200 && world.Projectiles.Contains(mine); tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.Left);
        }

        Assert.DoesNotContain(mine, world.Projectiles);
        Assert.Equal(Worm.StartHealth, world.Worms[0].Health);
        Assert.True(world.Worms[1].Health < Worm.StartHealth);
    }

    [Fact]
    public void It_can_be_shot_from_a_distance()
    {
        var world = CreateWorld();
        var mine = PlaceMine(world);
        Run(world, PlayerInput.Left, 40);
        Run(world, PlayerInput.Right, 1);
        Run(world, PlayerInput.NextWeapon, 1);
        Assert.Equal(Weapon.MachineGun, world.Worms[0].Weapon);

        for (var tick = 0; tick < 200 && world.Projectiles.Contains(mine); tick++)
        {
            world.Step(PlayerInput.Fire | (tick < 4 ? PlayerInput.AimDown : PlayerInput.None), PlayerInput.None);
        }

        Assert.DoesNotContain(mine, world.Projectiles);
        Assert.Equal(Worm.StartHealth, world.Worms[0].Health);
    }

    [Fact]
    public void It_falls_when_the_ground_under_it_is_gone()
    {
        var world = CreateWorld(Cell.Dirt);
        var mine = PlaceMine(world);
        Run(world, PlayerInput.Left, 40);
        var y = mine.Position.Y;

        world.Terrain.Fill(Units.ToCell(mine.Position.X), Units.ToCell(y), radius: 6, Cell.Air);
        Run(world, PlayerInput.None, 60);

        Assert.True(mine.Position.Y > y + 4 * Units.PerCell);
    }

    [Fact]
    public void Placing_one_too_many_sets_off_the_oldest()
    {
        var world = CreateWorld();
        var mines = new List<Projectile>();
        for (var i = 0; i <= Weapon.Mine.MaxPlaced; i++)
        {
            mines.Add(PlaceMine(world));

            // Far enough apart that they do not set each other off.
            Run(world, PlayerInput.Left, 35);
            Run(world, PlayerInput.None, Weapon.Mine.Cooldown);
        }

        Assert.Equal(mines.Skip(1), world.Projectiles);
    }

    private static Projectile PlaceMine(World world)
    {
        Run(world, PlayerInput.Fire, 1);
        return world.Projectiles[^1];
    }

    private static World CreateWorld(Cell ground = Cell.Rock)
    {
        var world = new World(TestMaps.RockFloor(width: 600, height: 100, FloorY, ground), playerCount: 2);
        world.Worms[0].PickUp(Weapon.Mine);
        Run(world, PlayerInput.None, 120);
        return world;
    }

    private static void Run(World world, PlayerInput input, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
        {
            world.Step(input, PlayerInput.None);
        }
    }
}

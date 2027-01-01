namespace Liero.Core.Tests;

public class GaussGunTests
{
    private const int FloorY = 180;

    [Fact]
    public void A_slug_makes_a_tunnel_and_hits_a_worm_behind_the_dirt()
    {
        var world = CreateWorld(distance: 200, wall: Cell.Dirt);
        var y = Units.ToCell(world.Worms[0].Center.Y);

        Run(world, PlayerInput.Fire, 1);
        Run(world, PlayerInput.None, 60);

        Assert.Equal(Worm.StartHealth - Weapon.GaussGun.HitDamage, world.Worms[1].Health);
        Assert.All(Enumerable.Range(WallLeft(world), WallWidth), x => Assert.Equal(Cell.Air, world.Terrain[x, y]));
        Assert.True(world.Worms[0].Stats.DirtRemoved > 8 * WallWidth);
    }

    [Fact]
    public void Rock_stops_it()
    {
        var world = CreateWorld(distance: 200, wall: Cell.Rock);

        Run(world, PlayerInput.Fire, 1);
        Run(world, PlayerInput.None, 60);

        Assert.Empty(world.Projectiles);
        Assert.Equal(Worm.StartHealth, world.Worms[1].Health);
    }

    [Fact]
    public void It_goes_through_worms_and_hurts_each_of_them_once()
    {
        var world = CreateWorld(distance: 60, playerCount: 3);
        var worm = world.Worms[0];
        world.Worms[2].Respawn(worm.Position with { X = worm.Position.X + 120 * Units.PerCell });

        Run(world, PlayerInput.Fire, 1);
        Run(world, PlayerInput.None, 60);

        Assert.Equal(Worm.StartHealth - Weapon.GaussGun.HitDamage, world.Worms[1].Health);
        Assert.Equal(Worm.StartHealth - Weapon.GaussGun.HitDamage, world.Worms[2].Health);
        Assert.Equal(Worm.StartHealth, worm.Health);
    }

    [Fact]
    public void Two_hits_kill() =>
        Assert.InRange(Worm.StartHealth, Weapon.GaussGun.HitDamage + 1, 2 * Weapon.GaussGun.HitDamage);

    [Fact]
    public void Firing_down_lifts_the_worm_off_the_ground()
    {
        var world = CreateWorld(distance: 300);
        var worm = world.Worms[0];
        Run(world, PlayerInput.AimDown, 80);
        var (start, highest) = (worm.Position.Y, worm.Position.Y);
        Run(world, PlayerInput.Fire, 1);
        for (var tick = 0; tick < 40; tick++)
        {
            Run(world, PlayerInput.None, 1);
            highest = Math.Min(highest, worm.Position.Y);
        }

        Assert.True(start - highest > Worm.Height / 2);
    }

    [Theory]
    [InlineData(6, true)]
    [InlineData(40, false)]
    public void A_bot_only_shoots_through_thin_walls(int width, bool shoots)
    {
        var world = CreateWorld(distance: 100, wall: Cell.Dirt, wallWidth: width);

        var shot = BotSights.Find(world.Terrain, world.Clouds, world.Worms[0], world.Worms[1], Weapon.GaussGun);

        Assert.Equal(shoots, shot != null);
    }

    private const int WallWidth = 60;

    private static int WallLeft(World world) => Units.ToCell(world.Worms[0].Position.X) + 40;

    private static World CreateWorld(int distance, Cell wall = Cell.Air, int wallWidth = WallWidth, int playerCount = 2)
    {
        var world = new World(
            TestMaps.RockFloor(width: 900, height: 200, FloorY),
            playerCount,
            startingWeapons: [Weapon.GaussGun],
            crateWeapons: []);
        Run(world, PlayerInput.None, 120);
        var worm = world.Worms[0];
        world.Worms[1].Respawn(worm.Position with { X = worm.Position.X + distance * Units.PerCell });
        for (var x = WallLeft(world); x < WallLeft(world) + wallWidth; x++)
        {
            for (var y = 0; y < FloorY; y++)
            {
                world.Terrain[x, y] = wall;
            }
        }

        return world;
    }

    private static void Run(World world, PlayerInput input, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
        {
            world.Step([input, .. Enumerable.Repeat(PlayerInput.None, world.Worms.Count - 1)]);
        }
    }
}

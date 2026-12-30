namespace Liero.Core.Tests;

public class ExplosivesTests
{
    [Fact]
    public void They_lie_where_they_were_dropped_and_explode_after_three_seconds()
    {
        var world = CreateWorld(distance: 300);
        var worm = world.Worms[0];
        var start = worm.Center;
        Run(world, PlayerInput.Fire, 1);

        Run(world, PlayerInput.Right, Weapon.Explosives.Fuse - 2);
        var explosives = Assert.Single(world.Projectiles);
        Assert.Equal(start.X, explosives.Position.X);
        Assert.True(explosives.Position.Y > start.Y);

        Run(world, PlayerInput.None, 2);
        Assert.Empty(world.Projectiles);
        Assert.Equal(Worm.StartHealth, worm.Health);
    }

    [Fact]
    public void They_kill_everyone_who_stays()
    {
        var world = CreateWorld(distance: 8);

        Run(world, PlayerInput.Fire, 1);
        Run(world, PlayerInput.None, Weapon.Explosives.Fuse + 1);

        Assert.All(world.Worms, worm => Assert.False(worm.IsAlive));
    }

    [Fact]
    public void They_beep_faster_and_faster()
    {
        var world = CreateWorld(distance: 300);
        Run(world, PlayerInput.Fire, 1);
        var beeps = new List<int>();
        for (var tick = 0; tick < Weapon.Explosives.Fuse; tick++)
        {
            Run(world, PlayerInput.Right, 1);
            if (world.Events.Any(gameEvent => gameEvent.Kind == GameEventKind.Beeped))
            {
                beeps.Add(tick);
            }
        }

        var pauses = beeps.Zip(beeps.Skip(1), (first, second) => second - first).ToList();
        Assert.True(pauses.Count > 8);
        Assert.Equal(pauses.OrderDescending(), pauses);
        Assert.True(pauses[0] > 4 * pauses[^1]);
    }

    [Fact]
    public void They_have_the_biggest_blast()
    {
        var others = Weapon.All.Where(weapon => weapon != Weapon.Explosives).ToList();

        Assert.True(Weapon.Explosives.BlastRadius > others.Max(weapon => weapon.BlastRadius));
        Assert.True(Weapon.Explosives.BlastDamage > others.Max(weapon => weapon.BlastDamage));
    }

    [Fact]
    public void A_bot_drops_them_next_to_an_enemy_and_gets_away()
    {
        var world = CreateWorld(distance: 12);
        var bot = new Bot(world, 0, BotLevel.Hard, seed: 1);
        var worm = world.Worms[0];
        for (var tick = 0; tick < 400 && world.Worms[1].IsAlive; tick++)
        {
            world.Step(bot.Think(), PlayerInput.None);
        }

        Assert.False(world.Worms[1].IsAlive);
        Assert.Equal(1, worm.Kills);
        Assert.Equal(Worm.StartHealth, worm.Health);
    }

    private static World CreateWorld(int distance)
    {
        var world = new World(
            TestMaps.RockFloor(width: 900, height: 200, floorY: 180),
            playerCount: 2,
            startingWeapons: [Weapon.Explosives],
            crateWeapons: []);
        Run(world, PlayerInput.None, 120);
        var worm = world.Worms[0];
        world.Worms[1].Respawn(worm.Position with { X = worm.Position.X + distance * Units.PerCell });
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

namespace Liero.Core.Tests;

public class GasFireTests
{
    private const int FloorY = 150;

    [Fact]
    public void Gas_explodes_when_a_flame_touches_it_and_is_gone_soon_after()
    {
        var world = CreateWorld(20);
        AddCloud(world, world.Worms[1].Center, owner: 1);

        var explosions = FireInto(world);

        Assert.Equal(1, explosions);
        Assert.InRange(Worm.StartHealth - world.Worms[1].Health, GasFire.Damage, GasFire.Damage + 15);
        Run(world, 40);
        Assert.Empty(world.Clouds);
    }

    [Fact]
    public void Everyone_in_the_gas_gets_hurt_once_and_nobody_outside()
    {
        var world = CreateWorld(20, 60);
        AddCloud(world, world.Worms[1].Center, owner: 0);

        Light(world, world.Clouds[0], by: 0);
        Run(world, 40);

        Assert.Equal(Worm.StartHealth - GasFire.Damage, world.Worms[0].Health);
        Assert.Equal(Worm.StartHealth - GasFire.Damage, world.Worms[1].Health);
        Assert.Equal(Worm.StartHealth, world.Worms[2].Health);
    }

    [Fact]
    public void The_kill_goes_to_the_one_who_lit_it()
    {
        var world = CreateWorld(60, 120);
        AddCloud(world, world.Worms[1].Center, owner: 2);
        world.Worms[1].TakeDamage(Worm.StartHealth - 20);

        Light(world, world.Clouds[0], by: 0);
        Run(world, 40);

        Assert.False(world.Worms[1].IsAlive);
        Assert.Equal(1, world.Worms[0].Kills);
        Assert.Equal(0, world.Worms[2].Kills);
    }

    [Fact]
    public void A_burning_worm_lights_it()
    {
        var world = CreateWorld(60);
        world.Worms[1].Burn = LastingHurt.Burn(world.Worms[0], Weapon.Flamethrower, new Shot(Weapon.Flamethrower, 100));
        AddCloud(world, world.Worms[1].Center, owner: 1);

        Run(world, 1);

        Assert.True(world.Clouds[0].IsExploding);
        Assert.Same(world.Worms[0], world.Clouds[0].Fire!.Owner);
    }

    [Fact]
    public void Clouds_that_touch_light_each_other_but_hurt_once()
    {
        var world = CreateWorld(50);
        var (first, second) = (world.Worms[0].Center, world.Worms[1].Center);
        AddCloud(world, first, owner: 0);
        AddCloud(world, first with { X = (first.X + second.X) / 2 }, owner: 0);
        AddCloud(world, second, owner: 0);

        Light(world, world.Clouds[0], by: 0);
        Run(world, 60);

        Assert.Empty(world.Clouds);

        // The gas may poison them a little before the fire gets there.
        Assert.All(world.Worms, worm => Assert.InRange(Worm.StartHealth - worm.Health, GasFire.Damage, GasFire.Damage + 8));
    }

    [Fact]
    public void Bullets_and_explosions_do_not_light_it()
    {
        var world = CreateWorld([Weapon.Bazooka], 20);
        AddCloud(world, world.Worms[1].Center, owner: 1);

        world.Step(PlayerInput.Fire, PlayerInput.None);
        Run(world, 60);

        Assert.False(Assert.Single(world.Clouds).IsExploding);
    }

    [Fact]
    public void It_tears_a_thin_layer_off_the_dirt_but_not_off_the_rock()
    {
        var world = CreateWorld(200);
        var (x, y) = (Units.ToCell(world.Worms[0].Position.X) + 10, FloorY - 30);
        world.Terrain.Fill(x, y, 12, Cell.Dirt);
        world.Terrain.Fill(x, y, 6, Cell.Rock);
        AddCloud(world, world.Worms[0].Center, owner: 1);

        Light(world, world.Clouds[0], by: 1);
        Run(world, 40);

        Assert.Equal(Cell.Air, world.Terrain[x, y + 11]);
        Assert.Equal(Cell.Dirt, world.Terrain[x, y + 9]);
        Assert.Equal(Cell.Rock, world.Terrain[x, y]);
        Assert.Equal(Cell.Rock, world.Terrain[x, FloorY]);
    }

    [Fact]
    public void Teammates_are_spared_without_friendly_fire()
    {
        var world = new World(
            TestMaps.RockFloor(600, 200, FloorY), 2, startingWeapons: [Weapon.Flamethrower], crateWeapons: [],
            teams: [0, 0, 1], friendlyFire: false);
        Run(world, 120);
        world.Worms[1].Respawn(world.Worms[0].Position);
        AddCloud(world, world.Worms[0].Center, owner: 0);

        Light(world, world.Clouds[0], by: 0);
        Run(world, 40);

        Assert.Equal(Worm.StartHealth - GasFire.Damage, world.Worms[0].Health);
        Assert.Equal(Worm.StartHealth, world.Worms[1].Health);
    }

    [Fact]
    public void A_bot_shoots_fire_at_gas_only_when_the_enemy_is_in_it_and_it_is_not()
    {
        var world = CreateWorld([Weapon.Napalm], 110);
        var (bot, enemy) = (world.Worms[0], world.Worms[1]);
        AddCloud(world, enemy.Center, owner: 0);
        var outside = BotSights.Find(world.Terrain, world.Clouds, bot, enemy, Weapon.Napalm);

        AddCloud(world, bot.Center with { X = (bot.Center.X + enemy.Center.X) / 2 }, owner: 0);
        bot.Respawn(bot.Position with { X = bot.Position.X + 40 * Units.PerCell });
        var inside = BotSights.Find(world.Terrain, world.Clouds, bot, enemy, Weapon.Flamethrower);

        Assert.True(outside is { Value: > 25 });
        Assert.Null(inside);
    }

    [Fact]
    public void Two_games_with_exploding_gas_stay_identical()
    {
        var games = Enumerable.Range(0, 2)
            .Select(_ => new World(seed: 5, playerCount: 2, startingWeapons: [Weapon.PoisonGrenade, Weapon.Flamethrower, Weapon.Napalm]))
            .ToList();
        var buttons = new SeededRandom(5);
        var explosions = 0;
        for (var tick = 0; tick < 4000; tick++)
        {
            var (one, two) = ((PlayerInput)buttons.Next(0, 1024), (PlayerInput)buttons.Next(0, 1024));
            games.ForEach(game => game.Step(one, two));
            explosions += games[0].Events.Count(gameEvent => gameEvent.Kind == GameEventKind.GasExploded);
            Assert.Equal(games[0].GetChecksum(), games[1].GetChecksum());
        }

        Assert.InRange(explosions, 3, int.MaxValue);
    }

    /// <summary>Burns with the flamethrower for a moment, and returns how many clouds exploded.</summary>
    private static int FireInto(World world)
    {
        var explosions = 0;
        for (var tick = 0; tick < 30 && explosions == 0; tick++)
        {
            world.Step(PlayerInput.Fire, PlayerInput.None);
            explosions += world.Events.Count(gameEvent => gameEvent.Kind == GameEventKind.GasExploded);
        }

        Run(world, 5);
        return explosions;
    }

    private static void Light(World world, Cloud cloud, int by) =>
        cloud.Light(
            cloud.Position,
            new GasFire(world.Worms[by], Weapon.Flamethrower, new Shot(Weapon.Flamethrower, damagePercent: 100)));

    private static void AddCloud(World world, Vector place, int owner) =>
        world.AddCloud(place, world.Worms[owner], Weapon.PoisonGrenade, new Shot(Weapon.PoisonGrenade, damagePercent: 100));

    private static World CreateWorld(params int[] distances) => CreateWorld([Weapon.Flamethrower], distances);

    /// <summary>The other worms stand this many cells to the right of the first.</summary>
    private static World CreateWorld(Weapon[] weapons, params int[] distances)
    {
        var world = new World(
            TestMaps.RockFloor(width: 600, height: 200, FloorY),
            playerCount: distances.Length + 1,
            startingWeapons: [.. weapons],
            crateWeapons: []);
        Run(world, 120);
        var first = world.Worms[0];
        first.Respawn(first.Position with { X = 150 * Units.PerCell });
        for (var i = 0; i < distances.Length; i++)
        {
            world.Worms[i + 1].Respawn(first.Position with { X = first.Position.X + distances[i] * Units.PerCell });
        }

        return world;
    }

    private static void Run(World world, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
        {
            world.Step([.. world.Worms.Select(_ => PlayerInput.None)]);
        }
    }
}

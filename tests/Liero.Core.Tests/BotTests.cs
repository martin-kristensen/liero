namespace Liero.Core.Tests;

public class BotTests
{
    private const int Minute = 60 * World.TicksPerSecond;

    public static TheoryData<string> Levels => [.. BotLevel.All.Select(level => level.Name)];

    [Theory]
    [MemberData(nameof(Levels))]
    public void A_bot_finds_and_kills_a_worm_that_stands_still_somewhere_else_on_the_map(string levelName)
    {
        var level = BotLevel.All.Single(level => level.Name == levelName);
        var world = new World(seed: 4, playerCount: 2, killsToWin: 1, map: new MapSettings(MapSize.Medium, 95, 5));
        var bot = new Bot(world, player: 0, level, seed: 1);
        world.SetAimSpeed(0, level.AimSpeed);

        for (var tick = 0; tick < 2 * Minute && world.Winner == null; tick++)
        {
            world.Step(bot.Think(), PlayerInput.None);
        }

        Assert.Equal(world.Worms[0], world.Winner);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 2)]
    public void A_better_bot_gets_more_kills(int worse, int better)
    {
        var worseKills = 0;
        var betterKills = 0;
        for (uint seed = 1; seed <= 12; seed++)
        {
            // They swap places, so neither has the better start.
            var isSwapped = seed % 2 == 0;
            var levels = isSwapped ? (better, worse) : (worse, better);
            var world = Fight(seed, levels, Minute, Weapon.All);
            worseKills += world.Worms[isSwapped ? 1 : 0].Kills;
            betterKills += world.Worms[isSwapped ? 0 : 1].Kills;
        }

        Assert.True(betterKills > worseKills, $"{betterKills} kills against {worseKills}");
    }

    [Fact]
    public void Bots_without_weapons_find_some()
    {
        var world = Fight(seed: 2, levels: (1, 1), ticks: Minute, startingWeapons: []);

        Assert.All(world.Worms, worm => Assert.NotNull(worm.Stats.MostUsedWeapon));
    }

    [Theory]
    [MemberData(nameof(Levels))]
    public void A_bot_brings_home_flags(string levelName)
    {
        var level = BotLevel.All.Single(level => level.Name == levelName);
        var map = MapSettings.Default with { LavaPercent = 0 };
        var world = new World(seed: 6, playerCount: 2, mode: GameMode.CaptureTheFlag, flagsToWin: 2, map: map);
        var bot = new Bot(world, player: 1, level, seed: 1);
        world.SetAimSpeed(1, level.AimSpeed);

        for (var tick = 0; tick < 3 * Minute && world.Winner == null; tick++)
        {
            world.Step(PlayerInput.None, bot.Think());
        }

        Assert.Equal(world.Worms[1], world.Winner);
    }

    [Fact]
    public void Lava_seldom_stops_a_bot_from_bringing_home_flags()
    {
        var wins = 0;
        for (var seed = 1u; seed <= 6; seed++)
        {
            var world = new World(seed, playerCount: 2, mode: GameMode.CaptureTheFlag, flagsToWin: 2);
            var bot = new Bot(world, player: 1, BotLevel.Hard, seed: 1);
            for (var tick = 0; tick < 3 * Minute && world.Winner == null; tick++)
            {
                world.Step(PlayerInput.None, bot.Think());
            }

            wins += world.Winner == null ? 0 : 1;
        }

        Assert.True(wins >= 4, $"{wins} wins");
    }

    [Fact]
    public void In_a_gun_game_bots_do_not_waste_time_on_kills_with_the_shovel()
    {
        var world = new World(seed: 3, playerCount: 2, startingWeapons: [Weapon.ClusterLauncher], mode: GameMode.GunGame);
        Bot[] bots = [new(world, player: 0, BotLevel.Normal, seed: 1), new(world, player: 1, BotLevel.Hard, seed: 2)];

        for (var tick = 0; tick < 3 * Minute && world.Winner == null; tick++)
        {
            world.Step(bots[0].Think(), bots[1].Think());
        }

        Assert.NotNull(world.Winner);
        Assert.Equal(1, world.Worms.Sum(worm => worm.Kills));
    }

    [Fact]
    public void In_capture_the_flag_bots_score_even_when_the_other_one_fights_back()
    {
        var world = new World(seed: 4, playerCount: 2, startingWeapons: Weapon.All, mode: GameMode.CaptureTheFlag);
        Bot[] bots = [new(world, player: 0, BotLevel.Hard, seed: 1), new(world, player: 1, BotLevel.Hard, seed: 2)];

        for (var tick = 0; tick < 10 * Minute && world.Winner == null; tick++)
        {
            world.Step(bots[0].Think(), bots[1].Think());
        }

        Assert.NotNull(world.Winner);
    }

    [Fact]
    public void Better_bots_aim_faster()
    {
        var speeds = BotLevel.All.Select(level => level.AimSpeed.Top).ToList();

        Assert.Equal(speeds.Distinct().Order(), speeds);
    }

    [Fact]
    public void A_bot_sends_its_own_flag_home()
    {
        var world = new World(seed: 6, playerCount: 2, mode: GameMode.CaptureTheFlag);
        var bot = new Bot(world, player: 1, BotLevel.Normal, seed: 1);
        var flag = world.Flags[1];
        flag.GiveTo(world.Worms[0]);
        world.Worms[0].TakeDamage(1000);

        for (var tick = 0; tick < 25 * World.TicksPerSecond && !flag.IsHome; tick++)
        {
            world.Step(PlayerInput.None, bot.Think());
        }

        Assert.True(flag.IsHome);
    }

    [Fact]
    public void The_same_seeds_give_the_same_fight()
    {
        var first = Fight(seed: 3, levels: (0, 2), ticks: Minute, Weapon.All);
        var second = Fight(seed: 3, levels: (0, 2), ticks: Minute, Weapon.All);

        Assert.Equal(first.GetChecksum(), second.GetChecksum());
    }

    [Fact]
    public void Thinking_does_not_change_the_world()
    {
        var world = new World(seed: 5, playerCount: 2, startingWeapons: Weapon.All);
        var bot = new Bot(world, player: 0, BotLevel.Hard, seed: 1);
        for (var tick = 0; tick < 20 * World.TicksPerSecond; tick++)
        {
            var before = world.GetChecksum();
            var input = bot.Think();
            Assert.Equal(before, world.GetChecksum());
            world.Step(input, PlayerInput.None);
        }
    }

    [Theory]
    [InlineData("Light machine gun")]
    [InlineData("Shotgun")]
    [InlineData("Magnum first")]
    public void A_bot_shoots_its_way_up_to_a_medkit(string weapons)
    {
        Weapon[] carried = weapons switch
        {
            "Shotgun" => [Weapon.Shotgun],
            "Magnum first" => [Weapon.Magnum, Weapon.Mine, Weapon.HeavyMachineGun],
            _ => [Weapon.MachineGun],
        };
        var world = CreateCaves(carried);
        var worm = world.Worms[0];
        worm.TakeDamage(60);
        world.AddCrate(CrateKind.Health, null, new Vector(60 * Units.PerCell, 48 * Units.PerCell));
        var bot = new Bot(world, player: 0, BotLevel.Normal, seed: 1);

        for (var tick = 0; tick < 10 * World.TicksPerSecond && world.Crates.Count > 0; tick++)
        {
            world.Step(bot.Think(), PlayerInput.None);
        }

        Assert.Empty(world.Crates);
        Assert.True(worm.Stats.Shots > 0);
    }

    [Fact]
    public void Only_good_diggers_are_used_for_digging()
    {
        var worm = CreateCaves().Worms[0];
        var ceiling = worm.Center with { Y = worm.Center.Y - 20 * Units.PerCell };
        var goal = worm.Center with { Y = worm.Center.Y - 70 * Units.PerCell };

        var good = Weapon.All.Where(weapon => BotDigging.IsGoodFor(weapon, worm, ceiling, goal));

        // The bazooka would hurt the worm this close to the ceiling, but the blast of a mini rocket is small enough.
        Weapon[] expected =
        [
            Weapon.MachineGun, Weapon.Uzi, Weapon.HeavyMachineGun, Weapon.Ak47, Weapon.Shotgun, Weapon.HeavyShotgun,
            Weapon.MiniRockets,
        ];
        Assert.Equal(expected, good);
    }

    [Fact]
    public void A_bazooka_digs_from_a_safe_distance()
    {
        var worm = CreateCaves().Worms[0];
        var ceiling = worm.Center with { Y = worm.Center.Y - 40 * Units.PerCell };
        var goal = worm.Center with { Y = worm.Center.Y - 90 * Units.PerCell };

        Assert.True(BotDigging.IsGoodFor(Weapon.Bazooka, worm, ceiling, goal));
        Assert.False(BotDigging.IsGoodFor(Weapon.Bazooka, worm, ceiling, ceiling));
    }

    [Theory]
    [InlineData(100, 0, 0)]
    [InlineData(-100, 0, 0)]
    [InlineData(100, -100, 450)]
    [InlineData(-100, 100, -450)]
    [InlineData(0, -100, 900)]
    [InlineData(0, 100, -900)]
    public void Steepness_is_the_way_a_worm_must_aim(int x, int y, int expected)
    {
        Assert.InRange(new Vector(x, y).Steepness(), expected - 5, expected + 5);
    }

    /// <summary>
    /// Two caves in the dirt, one right above the other. The first worm is in the lower one, and the second one is far
    /// away behind rock.
    /// </summary>
    private static World CreateCaves(params Weapon[] weapons)
    {
        var terrain = TestMaps.RockFloor(width: 300, height: 130, floorY: 0, Cell.Dirt);
        Fill(100, 0, 200, 130, Cell.Rock);
        Fill(240, 40, 30, 30, Cell.Air);
        Fill(40, 30, 40, 22, Cell.Air);
        Fill(40, 85, 40, 22, Cell.Air);
        var world = new World(
            terrain,
            playerCount: 2,
            startingWeapons: [.. weapons],
            weaponCrates: new CrateDrops(Max: 0, Seconds: 20),
            healthCrates: new CrateDrops(Max: 0, Seconds: 20),
            powerUpCrates: new CrateDrops(Max: 0, Seconds: 20));
        world.Worms[0].Respawn(new Vector(62 * Units.PerCell, 107 * Units.PerCell));
        world.Worms[1].Respawn(new Vector(255 * Units.PerCell, 70 * Units.PerCell));
        return world;

        void Fill(int left, int top, int width, int height, Cell cell)
        {
            for (var y = top; y < top + height; y++)
            {
                for (var x = left; x < left + width; x++)
                {
                    terrain[x, y] = cell;
                }
            }
        }
    }

    private static World Fight(
        uint seed, (int First, int Second) levels, int ticks,
        System.Collections.Immutable.ImmutableArray<Weapon> startingWeapons)
    {
        var world = new World(seed, playerCount: 2, killsToWin: 1000, startingWeapons: startingWeapons);
        var first = new Bot(world, player: 0, BotLevel.All[levels.First], seed);
        var second = new Bot(world, player: 1, BotLevel.All[levels.Second], seed + 1);
        world.SetAimSpeed(0, BotLevel.All[levels.First].AimSpeed);
        world.SetAimSpeed(1, BotLevel.All[levels.Second].AimSpeed);
        for (var tick = 0; tick < ticks; tick++)
        {
            world.Step(first.Think(), second.Think());
        }

        return world;
    }
}

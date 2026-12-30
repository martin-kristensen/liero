namespace Liero.Core.Tests;

public class FlagTests
{
    [Fact]
    public void Each_flag_stands_on_a_platform_on_its_owners_side()
    {
        for (uint seed = 1; seed <= 30; seed++)
        {
            var world = CreateWorld(seed);

            Assert.Equal(world.Worms, world.Flags.Select(flag => flag.Team.Members[0]));
            Assert.InRange(Units.ToCell(world.Flags[0].Home.X), 1, world.Terrain.Width / 4);
            Assert.InRange(Units.ToCell(world.Flags[1].Home.X), world.Terrain.Width * 3 / 4, world.Terrain.Width);
            foreach (var flag in world.Flags)
            {
                Assert.True(flag.IsHome);
                Assert.True(world.Terrain.HasRoom(flag.Home, Flag.PlatformWidth, Flag.Height));
                Assert.Equal(Cell.Rock, world.Terrain[Units.ToCell(flag.Home.X), Units.ToCell(flag.Home.Y)]);
            }
        }
    }

    [Fact]
    public void Even_the_smallest_map_has_room_for_both_platforms()
    {
        for (uint seed = 1; seed <= 30; seed++)
        {
            var map = new MapSettings(MapSize.ExtraSmall, MapSettings.LeastDirt, MapSettings.MostRock);
            var world = new World(seed, playerCount: 2, map: map, mode: GameMode.CaptureTheFlag);

            Assert.True(world.Flags[1].Home.X - world.Flags[0].Home.X > world.Terrain.Width * Units.PerCell / 2);
            Assert.All(world.Flags, flag => Assert.True(world.Terrain.HasRoom(flag.Home, Flag.PlatformWidth, Flag.Height)));
        }
    }

    [Fact]
    public void Flags_are_not_in_the_same_place_each_time()
    {
        var places = Enumerable.Range(1, 10).Select(seed => CreateWorld((uint)seed * 2_654_435_761).Flags[0].Home).ToList();

        Assert.True(places.Select(place => place.X).Distinct().Count() > 3);
        Assert.True(places.Select(place => place.Y).Distinct().Count() > 5);
    }

    [Fact]
    public void A_flag_is_never_behind_a_wall_of_rock()
    {
        for (uint seed = 1; seed <= 20; seed++)
        {
            var terrain = new Terrain(400, 250, Cell.Dirt);
            for (var x = 0; x < 100; x++)
            {
                terrain[x, 120] = Cell.Rock;
            }

            for (var y = 0; y <= 120; y++)
            {
                terrain[100, y] = Cell.Rock;
            }

            var world = new World(terrain, playerCount: 2, seed, mode: GameMode.CaptureTheFlag);

            Assert.True(Units.ToCell(world.Flags[0].Home.Y) > 120);
        }
    }

    [Fact]
    public void Other_modes_have_no_flags()
    {
        Assert.Empty(new World(seed: 1, playerCount: 2).Flags);
    }

    [Fact]
    public void A_worm_takes_the_other_flag_and_scores_at_its_own_platform()
    {
        var world = CreateWorld();
        var worm = world.Worms[0];
        var theirs = world.Flags[1];

        TouchFlag(world, worm, theirs);
        Assert.Equal(worm, theirs.Carrier);
        Assert.False(theirs.IsHome);
        Assert.Contains(world.Events, e => e.Kind == GameEventKind.FlagTaken && e.Worm == worm);

        GoTo(world, worm, world.Flags[0].Home);

        Assert.Equal(1, worm.FlagsCaptured);
        Assert.True(theirs.IsHome);
        Assert.Equal(theirs.Home, theirs.Position);
        Assert.Contains(world.Events, e => e.Kind == GameEventKind.FlagCaptured && e.Worm == worm);
        Assert.Null(world.Winner);
    }

    [Fact]
    public void A_worm_cannot_take_its_own_flag()
    {
        var world = CreateWorld();

        TouchFlag(world, world.Worms[0], world.Flags[0]);

        Assert.True(world.Flags[0].IsHome);
        Assert.Equal(0, world.Worms[0].FlagsCaptured);
    }

    [Fact]
    public void Nobody_scores_while_their_own_flag_is_gone()
    {
        var world = CreateWorld();
        TouchFlag(world, world.Worms[0], world.Flags[1]);
        TouchFlag(world, world.Worms[1], world.Flags[0]);

        GoTo(world, world.Worms[0], world.Flags[0].Home);

        Assert.Equal(0, world.Worms[0].FlagsCaptured);
        Assert.Equal(world.Worms[0], world.Flags[1].Carrier);
    }

    [Fact]
    public void The_first_to_bring_home_enough_flags_wins()
    {
        var world = CreateWorld(flagsToWin: 2);
        for (var i = 0; i < 2; i++)
        {
            Assert.Null(world.Winner);
            TouchFlag(world, world.Worms[1], world.Flags[0]);
            GoTo(world, world.Worms[1], world.Flags[1].Home);
        }

        Assert.Equal(world.Worms[1], world.Winner);
        Assert.Contains(world.Events, e => e.Kind == GameEventKind.RoundWon);
    }

    [Fact]
    public void A_killed_worm_drops_the_flag_and_the_owner_sends_it_home()
    {
        var world = CreateWorld();
        var flag = DropFlag(world);
        Assert.Null(flag.Carrier);
        Assert.False(flag.IsHome);
        Assert.NotEqual(flag.Home, flag.Position);

        TouchFlag(world, flag.Team.Members[0], flag);

        Assert.True(flag.IsHome);
        Assert.Contains(world.Events, e => e.Kind == GameEventKind.FlagReturned && e.Worm == flag.Team.Members[0]);
    }

    [Fact]
    public void The_thief_can_take_a_dropped_flag_again()
    {
        var world = CreateWorld();
        var flag = DropFlag(world);
        Wait(world, Worm.RespawnDelay + 1);

        TouchFlag(world, world.Worms[0], flag);

        Assert.Equal(world.Worms[0], flag.Carrier);
    }

    [Fact]
    public void A_dropped_flag_goes_home_by_itself_after_a_while()
    {
        var world = CreateWorld();
        var flag = DropFlag(world);

        Wait(world, Flag.ReturnDelay - 2);
        Assert.False(flag.IsHome);
        Wait(world, 3);

        Assert.True(flag.IsHome);
    }

    [Fact]
    public void A_dropped_flag_falls_when_the_ground_is_gone()
    {
        var world = CreateWorld();
        var flag = DropFlag(world);
        Wait(world, 60);
        var before = flag.Position;

        world.Terrain.Blast(Units.ToCell(before.X), Units.ToCell(before.Y) + 5, 12);
        Wait(world, 60);

        Assert.True(flag.Position.Y > before.Y + 5 * Units.PerCell);
    }

    [Fact]
    public void Nothing_destroys_the_platform_or_buries_it()
    {
        var world = CreateWorld();
        var home = world.Flags[0].Home;
        var (x, y) = (Units.ToCell(home.X), Units.ToCell(home.Y));

        world.Terrain.Blast(x, y, 30);
        Assert.Equal(Cell.Rock, world.Terrain[x, y]);

        var worm = world.Worms[1];
        worm.PickUp(Weapon.DirtGun);
        worm.Respawn(new Vector(home.X + 14 * Units.PerCell, home.Y));
        worm.PickUp(Weapon.DirtGun);
        for (var tick = 0; tick < 200; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.Fire | (tick < 5 ? PlayerInput.Left : PlayerInput.None));
        }

        Assert.True(world.Terrain.HasRoom(home, Flag.PlatformWidth, Flag.Height));
    }

    [Fact]
    public void Worms_start_and_come_back_at_their_flags()
    {
        var world = CreateWorld();
        for (var i = 0; i < 3; i++)
        {
            Assert.All(world.Flags, flag => Assert.Equal(flag.Home, flag.Team.Members[0].Position));
            foreach (var worm in world.Worms)
            {
                GoTo(world, worm, new Vector(200 * Units.PerCell, 125 * Units.PerCell));
                worm.TakeDamage(1000);
            }

            while (world.Worms.Any(worm => !worm.IsAlive))
            {
                world.Step(PlayerInput.None, PlayerInput.None);
            }
        }
    }

    [Fact]
    public void A_worm_comes_back_at_its_platform_when_the_flag_is_gone()
    {
        var world = CreateWorld();
        var flag = world.Flags[1];
        TouchFlag(world, world.Worms[0], flag);
        flag.Team.Members[0].TakeDamage(1000);

        Wait(world, Worm.RespawnDelay + 1);

        Assert.False(flag.IsHome);
        Assert.True(flag.Team.Members[0].IsAlive);
        Assert.Equal(flag.Home, flag.Team.Members[0].Position);
    }

    [Fact]
    public void Kills_do_not_win_and_dying_by_accident_costs_nothing()
    {
        var world = CreateWorld(killsToWin: 1);
        var worm = world.Worms[0];
        worm.Kills = 1;

        // Burning to death by its own fire.
        worm.TakeDamage(worm.Health - 1);
        worm.Burn = LastingHurt.Burn(worm, Weapon.Flamethrower, new Shot(Weapon.Flamethrower, damagePercent: 100));
        Wait(world, 60);

        Assert.Equal(1, worm.Stats.Deaths);
        Assert.Equal(1, worm.Kills);
        Assert.Null(world.Winner);
    }

    [Fact]
    public void The_same_seeds_give_the_same_world()
    {
        var first = CreateWorld(seed: 7);
        var second = CreateWorld(seed: 7);
        TouchFlag(first, first.Worms[0], first.Flags[1]);
        Assert.NotEqual(first.GetChecksum(), second.GetChecksum());

        TouchFlag(second, second.Worms[0], second.Flags[1]);

        Assert.Equal(first.GetChecksum(), second.GetChecksum());
    }

    /// <summary>The first worm takes the other flag and dies a little later.</summary>
    private static Flag DropFlag(World world)
    {
        var flag = world.Flags[1];
        TouchFlag(world, world.Worms[0], flag);
        GoTo(world, world.Worms[0], new Vector(200 * Units.PerCell, 125 * Units.PerCell));
        world.Worms[0].TakeDamage(1000);
        world.Step(PlayerInput.None, PlayerInput.None);
        Assert.Contains(world.Events, e => e.Kind == GameEventKind.FlagDropped);
        return flag;
    }

    private static void TouchFlag(World world, Worm worm, Flag flag) => GoTo(world, worm, flag.Position);

    private static void GoTo(World world, Worm worm, Vector place)
    {
        world.Terrain.Fill(Units.ToCell(place.X), Units.ToCell(place.Y) - 6, 5, Cell.Air);
        worm.Respawn(place);
        world.Step(PlayerInput.None, PlayerInput.None);
    }

    private static void Wait(World world, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.None);
        }
    }

    private static World CreateWorld(uint seed = 1, int flagsToWin = 3, int killsToWin = 10) => new(
        seed,
        playerCount: 2,
        killsToWin,
        weaponCrates: new CrateDrops(Max: 0, Seconds: 20),
        healthCrates: new CrateDrops(Max: 0, Seconds: 20),
        powerUpCrates: new CrateDrops(Max: 0, Seconds: 20),
        mode: GameMode.CaptureTheFlag,
        flagsToWin: flagsToWin);
}

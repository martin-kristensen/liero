namespace Liero.Core.Tests;

public class TeamTests
{
    private const int FloorY = 80;

    [Fact]
    public void Without_teams_everyone_is_a_team_of_one()
    {
        var world = new World(seed: 1, playerCount: 3);

        Assert.Equal(3, world.Teams.Count);
        Assert.All(world.Worms, worm => Assert.Equal([worm], worm.Team.Members));
    }

    [Fact]
    public void Kills_of_teammates_are_added_together()
    {
        var world = CreateWorld([0, 0, 1], killsToWin: 2);

        Kill(world, attacker: 0, victim: 2);
        Assert.Equal(1, world.Worms[1].Team.Kills);
        Assert.Null(world.Winner);
        Kill(world, attacker: 1, victim: 2);

        Assert.Equal(world.Worms[0].Team, world.Winner?.Team);
        Assert.Equal(1, world.Worms[0].Kills);
        Assert.Equal(1, world.Worms[1].Kills);
    }

    [Fact]
    public void A_worm_without_kills_still_costs_its_team_a_point_when_it_kills_itself()
    {
        var world = CreateWorld([0, 0, 1], fallsHurt: true);
        Kill(world, attacker: 0, victim: 2);
        Kill(world, attacker: 0, victim: 2);

        KillByFall(world, player: 1);

        Assert.Equal(1, world.Worms[0].Team.Kills);
        Assert.Equal(2, world.Worms[0].Kills);
        Assert.Equal(0, world.Worms[1].Kills);
    }

    [Fact]
    public void A_teams_points_never_go_below_zero()
    {
        var world = CreateWorld([0, 0, 1], fallsHurt: true);

        KillByFall(world, player: 1);

        Assert.Equal(0, world.Worms[0].Team.Kills);
    }

    [Fact]
    public void Shots_fly_past_teammates_and_hit_the_enemy_behind_them()
    {
        var world = CreateWorld([0, 0, 1]);
        Place(world, player: 1, distance: 15);
        Place(world, player: 2, distance: 30);

        Fire(world, player: 0, ticks: 30);

        Assert.Equal(Worm.StartHealth, world.Worms[1].Health);
        Assert.True(world.Worms[2].Health < Worm.StartHealth);
    }

    [Theory]
    [InlineData("Bazooka")]
    [InlineData("Rail gun")]
    [InlineData("Flamethrower")]
    [InlineData("Poison grenade")]
    public void No_weapon_hurts_or_pushes_teammates_without_friendly_fire(string name)
    {
        var world = CreateWorld([0, 0, 1], weapon: Weapon.All.Single(weapon => weapon.Name == name));
        Place(world, player: 1, distance: 20);
        Place(world, player: 2, distance: 250);
        var position = world.Worms[1].Position;

        Fire(world, player: 0, ticks: 400);

        Assert.Equal(Worm.StartHealth, world.Worms[1].Health);
        Assert.Equal(position.X, world.Worms[1].Position.X);
    }

    [Fact]
    public void Killing_a_teammate_costs_a_point_with_friendly_fire()
    {
        var world = CreateWorld([0, 0, 1], friendlyFire: true);
        Kill(world, attacker: 0, victim: 2);

        Kill(world, attacker: 0, victim: 1);

        Assert.Equal(0, world.Worms[0].Team.Kills);
        Assert.Equal(0, world.Worms[0].Kills);
        Assert.Equal(1, world.Worms[1].Stats.Deaths);
    }

    [Fact]
    public void The_shovel_only_hurts_teammates_with_friendly_fire()
    {
        foreach (var friendlyFire in new[] { false, true })
        {
            var world = CreateWorld([0, 0, 1], friendlyFire: friendlyFire);
            Place(world, player: 1, distance: 7);

            Step(world, player: 0, PlayerInput.Dig);

            Assert.Equal(friendlyFire, world.Worms[1].Health < Worm.StartHealth);
        }
    }

    [Fact]
    public void In_a_gun_game_teammates_share_their_weapons()
    {
        var world = CreateWorld([0, 0, 1], mode: GameMode.GunGame, weapons: [Weapon.Magnum, Weapon.Uzi]);
        Step(world, player: 1, PlayerInput.NextWeapon);

        Kill(world, attacker: 0, victim: 2);

        Assert.Equal([Weapon.Uzi], world.Worms[0].Weapons.Select(carried => carried.Weapon));
        Assert.Equal([Weapon.Uzi], world.Worms[1].Weapons.Select(carried => carried.Weapon));
        Assert.Equal(2, world.Worms[2].Weapons.Count);

        Kill(world, attacker: 1, victim: 2);

        Assert.Equal(world.Worms[1], world.Winner);
    }

    [Fact]
    public void In_a_gun_game_killing_a_teammate_brings_the_last_weapon_back_for_both()
    {
        var world = CreateWorld(
            [0, 0, 1], friendlyFire: true, mode: GameMode.GunGame, weapons: [Weapon.Magnum, Weapon.Uzi, Weapon.Shotgun]);
        Kill(world, attacker: 0, victim: 2);
        Assert.Equal(Weapon.Uzi, world.Worms[0].Weapon);

        Kill(world, attacker: 0, victim: 1);
        for (var tick = 0; tick < 200 && !world.Worms[1].IsAlive; tick++)
        {
            Step(world, player: 0, PlayerInput.None);
        }

        Weapon[] all = [Weapon.Magnum, Weapon.Uzi, Weapon.Shotgun];
        Assert.Equal(all, world.Worms[0].Weapons.Select(carried => carried.Weapon));
        Assert.Equal(all, world.Worms[1].Weapons.Select(carried => carried.Weapon));

        // The one who lives keeps what it holds.
        Assert.Equal(Weapon.Uzi, world.Worms[0].Weapon);
    }

    [Fact]
    public void A_homing_rocket_never_turns_towards_a_teammate()
    {
        var rocket = Weapon.All.First(weapon => weapon.TurnSpeed > 0);
        var world = CreateWorld([0, 0, 1], friendlyFire: true, weapon: rocket);
        Place(world, player: 1, distance: -40);
        Place(world, player: 2, distance: 90);

        Fire(world, player: 0, ticks: 240);

        Assert.Equal(Worm.StartHealth, world.Worms[1].Health);
    }

    [Theory]
    [InlineData(new[] { 0, 0, 1, 1 })]
    [InlineData(new[] { 0, 1, 1, 1 })]
    [InlineData(new[] { 1, 0, 1 })]
    public void Each_team_has_one_flag_and_starts_side_by_side_there(int[] teams)
    {
        for (uint seed = 1; seed <= 20; seed++)
        {
            var world = new World(seed, teams.Length, mode: GameMode.CaptureTheFlag, teams: [.. teams]);

            Assert.Equal(2, world.Flags.Count);
            Assert.True(world.Flags[0].Home.X < world.Flags[1].Home.X);
            for (var player = 0; player < teams.Length; player++)
            {
                var worm = world.Worms[player];
                Assert.Equal(world.Teams[teams[player]], worm.Team);
                Assert.True(worm.Position.DistanceTo(world.Flags[teams[player]].Home) <= Flag.PlatformWidth / 2);
                Assert.True(world.Terrain.HasRoom(worm.Position, Worm.Width, Worm.Height));
            }

            Assert.Equal(teams.Length, world.Worms.Select(worm => worm.Position).Distinct().Count());
        }
    }

    [Fact]
    public void A_teammate_can_score_send_the_flag_home_but_not_take_it()
    {
        var world = new World(seed: 2, playerCount: 3, mode: GameMode.CaptureTheFlag, teams: [0, 0, 1], flagsToWin: 1);
        Assert.True(world.Flags[0].IsHome);
        world.Step(PlayerInput.None, PlayerInput.None, PlayerInput.None);
        Assert.True(world.Flags[0].IsHome);

        world.Flags[0].GiveTo(world.Worms[2]);
        world.Worms[2].TakeDamage(1000);
        world.Step(PlayerInput.None, PlayerInput.None, PlayerInput.None);
        world.Worms[1].Respawn(world.Flags[0].Position);
        world.Step(PlayerInput.None, PlayerInput.None, PlayerInput.None);
        Assert.True(world.Flags[0].IsHome);

        world.Worms[1].Respawn(world.Flags[0].Home);
        world.Flags[1].GiveTo(world.Worms[1]);
        world.Step(PlayerInput.None, PlayerInput.None, PlayerInput.None);

        Assert.Equal(1, world.Teams[0].FlagsCaptured);
        Assert.Equal(world.Teams[0], world.Winner?.Team);
    }

    [Fact]
    public void Teammates_start_next_to_each_other()
    {
        var world = new World(seed: 1, playerCount: 4, teams: [0, 1, 0, 1]);

        Assert.Equal([0, 2, 1, 3], Enumerable.Range(0, 4).OrderBy(player => world.Worms[player].Position.X));
    }

    private static World CreateWorld(
        int[] teams,
        bool friendlyFire = false,
        int killsToWin = 10,
        GameMode mode = GameMode.Normal,
        Weapon? weapon = null,
        Weapon[]? weapons = null,
        bool fallsHurt = false)
    {
        var world = new World(
            TestMaps.RockFloor(width: 1200, height: 400, FloorY + 300),
            teams.Length,
            killsToWin: killsToWin,
            startingWeapons: [.. weapons ?? [weapon ?? Weapon.Magnum]],
            weaponCrates: CrateDrops.None,
            healthCrates: CrateDrops.None,
            powerUpCrates: CrateDrops.None,
            mode: mode,
            fallsHurt: fallsHurt,
            teams: [.. teams],
            friendlyFire: friendlyFire);
        for (var tick = 0; tick < 240; tick++)
        {
            Step(world, player: 0, PlayerInput.None);
        }

        foreach (var worm in world.Worms)
        {
            worm.Respawn(worm.Position);
        }

        return world;
    }

    private static void Place(World world, int player, int distance)
    {
        var position = world.Worms[0].Position;
        world.Worms[player].Respawn(position with { X = position.X + distance * Units.PerCell });
    }

    private static void Step(World world, int player, PlayerInput input)
    {
        var inputs = new PlayerInput[world.Worms.Count];
        inputs[player] = input;
        world.Step(inputs);
    }

    private static void Fire(World world, int player, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
        {
            Step(world, player, tick < 5 ? PlayerInput.Fire : PlayerInput.None);
        }
    }

    private static void Kill(World world, int attacker, int victim)
    {
        var position = world.Worms[attacker].Position;
        var worm = world.Worms[victim];
        worm.Respawn(position with { X = position.X + 20 * Units.PerCell });
        worm.TakeDamage(worm.Health - 1);
        for (var tick = 0; tick < 200 && worm.IsAlive; tick++)
        {
            Step(world, attacker, tick % 2 == 0 ? PlayerInput.Fire : PlayerInput.None);
        }

        Assert.False(worm.IsAlive);
        Step(world, attacker, PlayerInput.None);
    }

    private static void KillByFall(World world, int player)
    {
        var worm = world.Worms[player];
        worm.Respawn(worm.Position with { Y = 20 * Units.PerCell });
        worm.TakeDamage(worm.Health - 1);
        for (var tick = 0; tick < 400 && worm.IsAlive; tick++)
        {
            Step(world, player: 0, PlayerInput.None);
        }

        Assert.False(worm.IsAlive);
    }
}

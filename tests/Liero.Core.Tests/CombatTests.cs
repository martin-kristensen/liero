namespace Liero.Core.Tests;

public class CombatTests
{
    private const int FloorY = 80;

    [Fact]
    public void A_direct_hit_hurts_the_other_worm_only()
    {
        var world = TwoWormsOnRock();

        AimAndFireAtOpponent(world, rockets: 1);

        Assert.Equal(Worm.StartHealth, world.Worms[0].Health);
        Assert.InRange(world.Worms[1].Health, 40, 80);
    }

    [Fact]
    public void A_blast_does_not_hurt_a_worm_outside_its_radius()
    {
        var world = TwoWormsOnRock();

        // Straight ahead, the rocket drops to the floor well before it reaches a worm further away.
        Run(world, PlayerInput.Left, 30);
        Run(world, PlayerInput.Right, 1);
        Run(world, PlayerInput.Fire, 1);
        Run(world, PlayerInput.None, 60);

        Assert.Empty(world.Projectiles);
        Assert.Equal(Worm.StartHealth, world.Worms[0].Health);
        Assert.Equal(Worm.StartHealth, world.Worms[1].Health);
    }

    [Fact]
    public void Killing_scores_and_the_dead_worm_comes_back_with_full_health()
    {
        var world = TwoWormsOnRock();

        AimAndFireAtOpponent(world, rockets: 3);

        Assert.False(world.Worms[1].IsAlive);
        Assert.Equal(1, world.Worms[0].Kills);
        Assert.Equal(0, world.Worms[1].Kills);

        Run(world, PlayerInput.None, 120);

        Assert.True(world.Worms[1].IsAlive);
        Assert.Equal(Worm.StartHealth, world.Worms[1].Health);
    }

    [Theory]
    [InlineData(3, 2)]
    [InlineData(0, 0)]
    public void Killing_yourself_costs_a_point_if_you_have_one(int killsBefore, int killsAfter)
    {
        var world = TwoWormsOnRock();
        world.Worms[0].Kills = killsBefore;
        Run(world, PlayerInput.AimDown, 60);

        for (var tick = 0; tick < 200 && world.Worms[0].IsAlive; tick++)
        {
            world.Step(PlayerInput.Fire, PlayerInput.None);
        }

        Assert.False(world.Worms[0].IsAlive);
        Assert.Equal(killsAfter, world.Worms[0].Kills);
        Assert.Equal(0, world.Worms[1].Kills);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Killing_both_worms_at_once_gives_no_kills_no_matter_who_fired(int shooter)
    {
        // A blast so wide that it reaches both worms.
        var world = new World(
            TestMaps.RockFloor(width: 60, height: 100, floorY: 80),
            playerCount: 2,
            startingWeapons: [Weapon.Bazooka with { BlastRadius = 200, BlastDamage = 1000 }],
            healthCrates: CrateDrops.None);
        Run(world, PlayerInput.None, 120);

        for (var tick = 0; tick < 100 && world.Worms[0].IsAlive; tick++)
        {
            world.Step(
                shooter == 0 ? PlayerInput.Fire : PlayerInput.None,
                shooter == 1 ? PlayerInput.Fire : PlayerInput.None);
        }

        Assert.All(world.Worms, worm => Assert.False(worm.IsAlive));
        Assert.All(world.Worms, worm => Assert.Equal(0, worm.Kills));
    }

    [Fact]
    public void A_dead_worm_ignores_its_buttons()
    {
        var world = TwoWormsOnRock();
        AimAndFireAtOpponent(world, rockets: 3);
        var position = world.Worms[1].Position;

        for (var tick = 0; tick < 30; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.Left | PlayerInput.Fire);
        }

        Assert.Equal(position, world.Worms[1].Position);
        Assert.Empty(world.Projectiles);
    }

    [Fact]
    public void The_switch_button_changes_weapon_once_per_press()
    {
        var world = TwoWormsOnRock();

        Run(world, PlayerInput.NextWeapon, 10);
        Assert.Equal(Weapon.MachineGun, world.Worms[0].Weapon);

        Run(world, PlayerInput.None, 1);
        Run(world, PlayerInput.NextWeapon, 1);
        Assert.Equal(Weapon.Bazooka, world.Worms[0].Weapon);
    }

    [Fact]
    public void The_machine_gun_fires_fast_and_each_hit_hurts_a_little()
    {
        var world = TwoWormsOnRock();
        Run(world, PlayerInput.NextWeapon, 1);

        Run(world, PlayerInput.Fire, 10 * Weapon.MachineGun.FireDelay);
        Run(world, PlayerInput.None, 60);

        Assert.Equal(Worm.StartHealth, world.Worms[0].Health);
        Assert.Equal(Worm.StartHealth - 10 * Weapon.MachineGun.HitDamage, world.Worms[1].Health);
    }

    [Fact]
    public void Reaching_the_kill_limit_wins_and_stops_the_game()
    {
        var world = TwoWormsOnRock(killsToWin: 1);
        Assert.Null(world.Winner);

        AimAndFireAtOpponent(world, rockets: 3);

        Assert.Same(world.Worms[0], world.Winner);
        var checksum = world.GetChecksum();
        Run(world, PlayerInput.Right | PlayerInput.Fire, 10);
        Assert.Equal(checksum, world.GetChecksum());
    }

    [Fact]
    public void Worms_start_with_only_the_machine_gun()
    {
        var world = new World(new Terrain(200, 100), playerCount: 1);
        Assert.Equal(Weapon.MachineGun, world.Worms[0].Weapon);

        world.Step(PlayerInput.NextWeapon);
        Assert.Equal(Weapon.MachineGun, world.Worms[0].Weapon);
    }

    /// <summary>Two worms on a flat floor. The first one also has a bazooka, and holds it.</summary>
    private static World TwoWormsOnRock(int killsToWin = World.DefaultKillsToWin)
    {
        var terrain = new Terrain(200, 100);
        for (var y = FloorY; y < terrain.Height; y++)
        {
            for (var x = 0; x < terrain.Width; x++)
            {
                terrain[x, y] = Cell.Rock;
            }
        }

        var world = new World(terrain, playerCount: 2, killsToWin: killsToWin);
        world.Worms[0].PickUp(Weapon.Bazooka);
        Run(world, PlayerInput.None, 120);
        return world;
    }

    private static void AimAndFireAtOpponent(World world, int rockets)
    {
        // Slightly upwards, because rockets drop on the way.
        Run(world, PlayerInput.AimUp, 3);

        for (var i = 0; i < rockets; i++)
        {
            Run(world, PlayerInput.Fire, 1);
            Run(world, PlayerInput.None, i == rockets - 1 ? 30 : Weapon.Bazooka.Cooldown);
        }
    }

    /// <summary>Only the first worm acts, the second stands still.</summary>
    private static void Run(World world, PlayerInput input, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
        {
            world.Step(input, PlayerInput.None);
        }
    }
}

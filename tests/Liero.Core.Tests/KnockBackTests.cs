namespace Liero.Core.Tests;

public class KnockBackTests
{
    private const int FloorY = 180;

    [Fact]
    public void A_desert_eagle_throws_a_worm_about_three_worm_heights()
    {
        Assert.InRange(PushWith(Weapon.DesertEagle), 2 * Worm.Height, 4 * Worm.Height);
        Assert.True(PushWith(Weapon.DesertEagle) > PushWith(Weapon.Magnum));
    }

    [Fact]
    public void Three_hits_from_a_desert_eagle_kill_a_healthy_worm() =>
        Assert.InRange(Worm.StartHealth, 2 * Weapon.DesertEagle.HitDamage + 1, 3 * Weapon.DesertEagle.HitDamage);

    [Fact]
    public void Hard_hitters_push_more_than_light_ones()
    {
        Assert.True(PushWith(Weapon.Magnum) > 5 * PushWith(Weapon.MachineGun));
        Assert.True(PushWith(Weapon.SniperRifle) > 5 * PushWith(Weapon.RicochetRifle));
        Assert.True(PushWith(Weapon.MachineGun) > 0);
    }

    [Fact]
    public void Some_weapons_do_not_push_at_all()
    {
        Weapon[] without =
        [
            Weapon.PoisonDarts, Weapon.PoisonGrenade, Weapon.Napalm, Weapon.DirtGun, Weapon.Flamethrower, Weapon.SpikeBalls,
        ];
        Assert.Equal(without.ToHashSet(), Weapon.All.Where(weapon => weapon.KnockBack == 0).ToHashSet());
        Assert.Equal(0, PushWith(Weapon.PoisonDarts));
    }

    [Fact]
    public void It_can_be_turned_off()
    {
        Assert.Equal(0, PushWith(Weapon.DesertEagle, knockBack: false));
    }

    [Fact]
    public void All_pellets_of_a_shot_push_together()
    {
        Assert.True(PushWith(Weapon.Shotgun, distance: 10) > 3 * PushWith(Weapon.Shotgun, distance: 90));
    }

    [Fact]
    public void An_explosion_pushes_its_owner_too()
    {
        // Straight down at its own feet.
        var world = CreateWorld(Weapon.Bazooka, distance: 200);
        Run(world, PlayerInput.AimDown, 80);
        var worm = world.Worms[0];
        var (start, highest) = (worm.Position.Y, worm.Position.Y);
        Run(world, PlayerInput.Fire, 1);
        for (var tick = 0; tick < 60; tick++)
        {
            Run(world, PlayerInput.None, 1);
            highest = Math.Min(highest, worm.Position.Y);
        }

        Assert.True(worm.IsAlive);
        Assert.True(start - highest > Worm.Height);
    }

    [Fact]
    public void Firing_the_desert_eagle_kicks_the_worm_backwards()
    {
        foreach (var knockBack in new[] { true, false })
        {
            var world = CreateWorld(Weapon.DesertEagle, distance: 200, knockBack: knockBack);
            var start = world.Worms[0].Position.X;
            Run(world, PlayerInput.Fire, 1);
            Run(world, PlayerInput.None, 30);

            Assert.Equal(knockBack, world.Worms[0].Position.X < start);
        }
    }

    [Fact]
    public void Pushes_add_up_only_to_a_limit()
    {
        var worm = CreateWorld(Weapon.Magnum, distance: 200).Worms[0];
        for (var i = 0; i < 20; i++)
        {
            worm.Push(new Vector(1500, 0), worm);
            worm.TakePush();
        }

        Assert.Equal(2600, worm.Velocity.X);
    }

    [Fact]
    public void A_fast_gun_cannot_stop_a_worm_from_walking_towards_it()
    {
        var world = CreateWorld(Weapon.HeavyMachineGun, distance: 60);
        var start = world.Worms[1].Position.X;
        for (var tick = 0; tick < 30; tick++)
        {
            world.Step(PlayerInput.Fire, PlayerInput.Left);
        }

        Assert.True(start - world.Worms[1].Position.X > 15 * Units.PerCell);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_deadly_landing_is_a_kill_for_the_one_who_pushed(bool isPushed)
    {
        var world = new World(
            TestMaps.RockFloor(width: 600, height: 900, floorY: 880), playerCount: 2, startingWeapons: [], fallsHurt: true);
        for (var tick = 0; tick < 600; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.None);
        }

        var worm = world.Worms[1];
        worm.TakeDamage(worm.Health - 1);
        worm.Respawn(worm.Position with { Y = worm.Position.Y - 300 * Units.PerCell });
        worm.TakeDamage(worm.Health - 1);
        if (isPushed)
        {
            worm.Push(new Vector(1000, 0), world.Worms[0]);
        }

        for (var tick = 0; tick < 170 && worm.IsAlive; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.None);
        }

        Assert.False(worm.IsAlive);
        Assert.Equal(isPushed ? 1 : 0, world.Worms[0].Kills);
    }

    /// <summary>How far one shot moves the other worm.</summary>
    private static int PushWith(Weapon weapon, int distance = 40, bool knockBack = true)
    {
        var world = CreateWorld(weapon, distance, knockBack);
        var start = world.Worms[1].Position.X;
        Run(world, PlayerInput.Fire, 1);
        Run(world, PlayerInput.None, 90);
        Assert.True(world.Worms[1].Health < Worm.StartHealth);
        return world.Worms[1].Position.X - start;
    }

    private static World CreateWorld(Weapon weapon, int distance, bool knockBack = true)
    {
        var world = new World(
            TestMaps.RockFloor(width: 900, height: 200, FloorY),
            playerCount: 2,
            startingWeapons: [weapon],
            knockBack: knockBack);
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

namespace Liero.Core.Tests;

public class NewGunsTests
{
    [Fact]
    public void They_come_from_crates()
    {
        Assert.All(
            [Weapon.Uzi, Weapon.SniperRifle, Weapon.Magnum, Weapon.Winchester, Weapon.DirtGun],
            weapon => Assert.Contains(weapon, Weapon.InCrates));
        Assert.DoesNotContain(Weapon.MachineGun, Weapon.InCrates);
    }

    [Fact]
    public void The_uzi_is_empty_after_a_second_and_its_bullets_are_weak()
    {
        var world = CreateWorld(Weapon.Uzi);

        Run(world, PlayerInput.Fire, World.TicksPerSecond);

        Assert.Equal(0, world.Worms[0].HeldWeapon!.Ammo);
        Assert.True(Weapon.Uzi.FireDelay < Weapon.MachineGun.FireDelay);
        Assert.True(Weapon.Uzi.HitDamage < Weapon.MachineGun.HitDamage);
    }

    [Fact]
    public void The_sniper_rifle_hits_exactly_where_it_aims()
    {
        var world = CreateWorld(Weapon.SniperRifle);
        Run(world, PlayerInput.Fire, 1);
        var bullet = Assert.Single(world.Projectiles);
        var y = bullet.Position.Y;

        Run(world, PlayerInput.None, 10);

        Assert.Equal(y, bullet.Position.Y);
        Assert.Equal(world.Worms[0].Center.Y, y);
    }

    [Theory]
    [InlineData(".44 Magnum", 8)]
    [InlineData("Sniper rifle", 6)]
    public void Three_hits_kill_and_the_magazine_is_small(string name, int magazine)
    {
        var weapon = Weapon.All.Single(w => w.Name == name);
        var world = CreateWorld(weapon);
        Assert.Equal(magazine, weapon.MagazineSize);

        Run(world, PlayerInput.Fire, 2 * weapon.FireDelay);
        Run(world, PlayerInput.None, 60);
        Assert.Equal(Worm.StartHealth - 2 * weapon.HitDamage, world.Worms[1].Health);

        Run(world, PlayerInput.Fire, 1);
        Run(world, PlayerInput.None, 60);
        Assert.False(world.Worms[1].IsAlive);
    }

    [Fact]
    public void Four_hits_from_the_winchester_kill()
    {
        var world = CreateWorld(Weapon.Winchester);

        Run(world, PlayerInput.Fire, 3 * Weapon.Winchester.FireDelay);
        Run(world, PlayerInput.None, 60);
        Assert.Equal(Worm.StartHealth - 3 * Weapon.Winchester.HitDamage, world.Worms[1].Health);

        Run(world, PlayerInput.Fire, 1);
        Run(world, PlayerInput.None, 60);
        Assert.False(world.Worms[1].IsAlive);
    }

    [Fact]
    public void The_winchester_fires_faster_than_the_magnum_but_hits_less_hard()
    {
        Assert.True(Weapon.Winchester.FireDelay < Weapon.Magnum.FireDelay);
        Assert.InRange(Weapon.Winchester.HitDamage, Weapon.Ak47.HitDamage + 1, Weapon.Magnum.HitDamage - 1);
        Assert.InRange(Weapon.Winchester.KnockBack, Weapon.Ak47.KnockBack + 1, Weapon.Magnum.KnockBack - 1);
    }

    [Fact]
    public void The_dirt_gun_builds_where_it_hits()
    {
        var world = CreateWorld(Weapon.DirtGun);
        Run(world, PlayerInput.AimDown, 20);
        var before = CountDirt(world);

        Run(world, PlayerInput.Fire, 1);
        Run(world, PlayerInput.None, 60);

        // About half of the circle is above the rock it lands on.
        Assert.InRange(CountDirt(world) - before, 60, 149);
    }

    [Fact]
    public void The_dirt_gun_hurts_nobody_and_leaves_room_for_the_worm_it_hits()
    {
        var world = CreateWorld(Weapon.DirtGun);

        Run(world, PlayerInput.Fire, 1);
        Run(world, PlayerInput.None, 60);

        var hit = world.Worms[1];
        Assert.Equal(Worm.StartHealth, hit.Health);
        Assert.True(CountDirt(world) > 0);
        Assert.True(world.Terrain.HasRoom(hit.Position, Worm.Width, Worm.Height));

        // It can dig itself out again.
        var x = hit.Position.X;
        for (var tick = 0; tick < 120; tick++)
        {
            world.Step(PlayerInput.None, PlayerInput.Right | PlayerInput.Dig);
        }

        Assert.True(hit.Position.X > x + 20 * Units.PerCell);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Dirt_never_covers_worms_or_crates(int seed)
    {
        var buttons = new Random(seed);
        var world = new World((uint)seed, playerCount: 2, startingWeapons: [Weapon.DirtGun], weaponCrates: new CrateDrops(Max: 6, Seconds: 4));
        var builds = 0;
        for (var tick = 0; tick < 3000; tick++)
        {
            world.Step(
                (PlayerInput)buttons.Next(1024) | PlayerInput.Fire,
                (PlayerInput)buttons.Next(1024) | PlayerInput.Fire);
            builds += world.Events.Count(e => e.Kind == GameEventKind.DirtAdded);
            foreach (var worm in world.Worms.Where(worm => worm.IsAlive))
            {
                Assert.True(world.Terrain.HasRoom(worm.Position, Worm.Width, Worm.Height), $"Worm buried at tick {tick}");
            }

            foreach (var crate in world.Crates)
            {
                Assert.True(world.Terrain.HasRoom(crate.Position, Crate.Size, Crate.Size), $"Crate buried at tick {tick}");
            }
        }

        Assert.True(builds > 10);
    }

    private static World CreateWorld(Weapon weapon)
    {
        var world = new World(
            TestMaps.RockFloor(width: 600, height: 100, floorY: 80),
            playerCount: 2,
            startingWeapons: [weapon],
            crateWeapons: []);
        Run(world, PlayerInput.None, 60);
        return world;
    }

    private static int CountDirt(World world)
    {
        var count = 0;
        for (var y = 0; y < world.Terrain.Height; y++)
        {
            for (var x = 0; x < world.Terrain.Width; x++)
            {
                count += world.Terrain[x, y] == Cell.Dirt ? 1 : 0;
            }
        }

        return count;
    }

    private static void Run(World world, PlayerInput input, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
        {
            world.Step(input, PlayerInput.None);
        }
    }
}

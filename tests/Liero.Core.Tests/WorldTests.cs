namespace Liero.Core.Tests;

public class WorldTests
{
    [Fact]
    public void Firing_blasts_a_hole_where_the_rocket_hits()
    {
        var world = new World(new Terrain(200, 100, Cell.Dirt), playerCount: 1);
        world.Worms[0].PickUp(Weapon.Bazooka);
        // The worm starts in a cave with radius 16, so this cell is still dirt.
        Assert.Equal(Cell.Dirt, world.Terrain[118, 45]);

        world.Step(PlayerInput.Fire);
        Assert.Single(world.Projectiles);
        for (var tick = 0; tick < 30; tick++)
        {
            world.Step(PlayerInput.None);
        }

        Assert.Empty(world.Projectiles);
        Assert.Equal(Cell.Air, world.Terrain[118, 45]);
    }

    [Fact]
    public void Holding_fire_shoots_once_per_reload()
    {
        var world = new World(new Terrain(200, 100), playerCount: 1);
        world.Worms[0].PickUp(Weapon.Bazooka);
        var ids = new HashSet<int>();

        for (var tick = 0; tick < 100; tick++)
        {
            world.Step(PlayerInput.Fire);
            ids.UnionWith(world.Projectiles.Select(projectile => projectile.Id));
        }

        // One at once, and one more after the cooldown of 60 ticks.
        Assert.Equal(2, ids.Count);
    }

    [Fact]
    public void Same_seed_and_inputs_give_the_same_game()
    {
        var first = new World(seed: 42, playerCount: 2);
        var second = new World(seed: 42, playerCount: 2);
        first.Worms[0].PickUp(Weapon.Bazooka);
        second.Worms[0].PickUp(Weapon.Bazooka);
        first.Worms[1].PickUp(Weapon.HeavyMachineGun);
        second.Worms[1].PickUp(Weapon.HeavyMachineGun);
        var random = new SeededRandom(7);

        for (var tick = 0; tick < 1800; tick++)
        {
            var one = (PlayerInput)random.Next(0, 512);
            var two = (PlayerInput)random.Next(0, 512);
            first.Step(one, two);
            second.Step(one, two);
        }

        Assert.Equal(first.GetChecksum(), second.GetChecksum());
        Assert.NotEqual(first.GetChecksum(), new World(seed: 42, playerCount: 2).GetChecksum());
    }

    [Fact]
    public void Different_seeds_give_different_maps()
    {
        Assert.NotEqual(new World(1, 1).GetChecksum(), new World(2, 1).GetChecksum());
    }

    [Fact]
    public void Two_games_with_every_weapon_stay_identical()
    {
        var first = new World(seed: 7, playerCount: 2, startingWeapons: Weapon.All);
        var second = new World(seed: 7, playerCount: 2, startingWeapons: Weapon.All);
        var buttons = new Random(7);
        var fired = new HashSet<Weapon?>();

        // The buttons are random, so it takes a while until every weapon has been fired.
        for (var tick = 0; tick < 4500 || (fired.Count < Weapon.All.Length && tick < 20000); tick++)
        {
            var one = (PlayerInput)buttons.Next(1024);
            var two = (PlayerInput)buttons.Next(1024);
            first.Step(one, two);
            second.Step(one, two);
            fired.UnionWith(first.Events.Where(e => e.Kind == GameEventKind.ShotFired).Select(e => e.Weapon));
            if (tick % 100 == 0)
            {
                Assert.Equal(first.GetChecksum(), second.GetChecksum());
            }
        }

        Assert.Equal(first.GetChecksum(), second.GetChecksum());
        Assert.Equal(Weapon.All.Length, fired.Count);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Worms_never_end_up_inside_the_ground(uint seed)
    {
        var world = new World(seed, playerCount: 2);
        world.Worms[0].PickUp(Weapon.Bazooka);
        world.Worms[1].PickUp(Weapon.HeavyMachineGun);
        var random = new SeededRandom(seed);

        for (var tick = 0; tick < 3600 && world.Winner == null; tick++)
        {
            world.Step((PlayerInput)random.Next(0, 512), (PlayerInput)random.Next(0, 512));

            foreach (var worm in world.Worms.Where(worm => worm.IsAlive))
            {
                Assert.False(IsInsideGround(worm, world.Terrain), $"Tick {tick}, at {worm.Position}");
            }

            Assert.All(world.Crates, crate =>
                Assert.True(world.Terrain.HasRoom(crate.Position, Crate.Size, Crate.Size)));
        }
    }

    private static bool IsInsideGround(Worm worm, Terrain terrain)
    {
        for (var y = worm.Position.Y - Worm.Height; y < worm.Position.Y; y += Units.PerCell / 2)
        {
            for (var x = worm.Position.X - Worm.Width / 2; x < worm.Position.X + Worm.Width / 2; x += Units.PerCell / 2)
            {
                if (terrain.IsSolid(Units.ToCell(x), Units.ToCell(y)))
                {
                    return true;
                }
            }
        }

        return false;
    }
}

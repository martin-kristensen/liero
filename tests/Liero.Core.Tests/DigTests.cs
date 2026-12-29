using System.Collections.Immutable;

namespace Liero.Core.Tests;

public class DigTests
{
    [Fact]
    public void Digging_straight_ahead_makes_a_level_tunnel()
    {
        var world = CreateWorld(Cell.Dirt);
        var worm = world.Worms[0];
        Run(world, PlayerInput.Right | PlayerInput.Dig, 60);
        var start = worm.Position;

        Run(world, PlayerInput.Right | PlayerInput.Dig, 240);

        Assert.InRange(worm.Position.X - start.X, 60 * Units.PerCell, 160 * Units.PerCell);
        Assert.Equal(start.Y, worm.Position.Y);
    }

    [Theory]
    [InlineData(PlayerInput.AimUp, 45)]
    [InlineData(PlayerInput.AimUp, 20)]
    [InlineData(PlayerInput.AimUp, 30)]
    [InlineData(PlayerInput.AimUp, 40)]
    [InlineData(PlayerInput.AimDown, 20)]
    [InlineData(PlayerInput.AimDown, 50)]
    public void A_worm_can_dig_a_sloping_tunnel_it_fits_through(PlayerInput aim, int aimTicks)
    {
        var world = CreateWorld(Cell.Dirt);
        var worm = world.Worms[0];
        Run(world, aim, aimTicks);
        Run(world, PlayerInput.Left | PlayerInput.Dig, 60);
        var start = worm.Position;

        Run(world, PlayerInput.Left | PlayerInput.Dig, 240);

        Assert.True(start.DistanceTo(worm.Position) > 30 * Units.PerCell);
        Assert.Equal(aim == PlayerInput.AimUp, worm.Position.Y < start.Y);
    }

    [Fact]
    public void Rock_cannot_be_dug()
    {
        var world = CreateWorld(Cell.Rock);
        var worm = world.Worms[0];
        Run(world, PlayerInput.Right, 60);
        var start = worm.Position;

        Run(world, PlayerInput.Right | PlayerInput.Dig, 120);

        Assert.Equal(start, worm.Position);
        Assert.DoesNotContain(world.Events, e => e.Kind == GameEventKind.Dug);
    }

    [Fact]
    public void A_worm_does_not_shoot_while_it_digs()
    {
        var world = CreateWorld(Cell.Dirt, Weapon.AtStart);

        Run(world, PlayerInput.Dig | PlayerInput.Fire, 30);

        Assert.Empty(world.Projectiles);
    }

    [Fact]
    public void Without_weapons_the_fire_button_digs_and_switching_does_nothing()
    {
        var world = CreateWorld(Cell.Dirt);
        var worm = world.Worms[0];
        Assert.Null(worm.Weapon);
        var x = worm.Position.X;

        Run(world, PlayerInput.NextWeapon, 1);
        Run(world, PlayerInput.Right | PlayerInput.Fire, 200);

        Assert.Empty(world.Projectiles);
        Assert.True(worm.Position.X > x + 40 * Units.PerCell);
    }

    [Fact]
    public void Starting_without_weapons_puts_crates_on_the_map_at_once()
    {
        Assert.Equal(CrateDrops.Default.Max, new World(seed: 1, playerCount: 2, startingWeapons: []).Crates.Count);
        Assert.Empty(new World(seed: 1, playerCount: 2).Crates);
    }

    [Fact]
    public void Crates_only_hold_the_chosen_weapons()
    {
        var chosen = new[] { Weapon.Mine, Weapon.MachineGun };

        for (uint seed = 1; seed <= 20; seed++)
        {
            var world = new World(seed, playerCount: 1, startingWeapons: [], crateWeapons: [.. chosen]);
            Assert.All(world.Crates, crate => Assert.Contains(crate.Weapon, chosen));
        }
    }

    [Fact]
    public void There_are_no_weapon_crates_when_no_weapons_are_chosen()
    {
        var world = new World(seed: 1, playerCount: 1, startingWeapons: [], crateWeapons: []);
        Run(world, PlayerInput.None, 1000);
        Assert.DoesNotContain(world.Crates, crate => crate.Weapon != null);
    }

    /// <summary>One worm in its small cave, with ground everywhere around it.</summary>
    private static World CreateWorld(Cell ground, params ImmutableArray<Weapon> weapons)
    {
        var world = new World(new Terrain(700, 500, ground), playerCount: 1, startingWeapons: weapons, crateWeapons: []);
        Run(world, PlayerInput.None, 60);
        return world;
    }

    private static void Run(World world, PlayerInput input, int ticks)
    {
        for (var tick = 0; tick < ticks; tick++)
        {
            world.Step(input);
        }
    }
}

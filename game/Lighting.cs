using System.Collections.Generic;
using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>
/// Makes the caves dark, and lights them up where there are worms, shots, fire, lava, gas, crates and explosions. It is only
/// for show. When it is turned off, the sun lights everything evenly.
/// </summary>
public partial class Lighting : Node3D
{
    /// <summary>More lights than this would be slow. The most important ones come first.</summary>
    private const int MostLights = 32;

    private const float SunEnergy = 0.42f;
    private const float AmbientEnergy = 0.3f;

    // Worms have a sun of their own, so they are as easy to see and tell apart as without the darkness.
    private const float WormSunEnergy = 1;
    private const uint CaveLayer = 1;
    private const uint WormLayer = 2;

    /// <summary>In front of the ground, so its front gets light too.</summary>
    private const float Depth = 0.9f;

    /// <summary>Flames closer together than this share a light.</summary>
    private const float FlameDistance = 0.8f;

    /// <summary>Only the lava closest to the worms gives light, so there is some left for the rest.</summary>
    private const int MostLavaLights = 12;

    private const int BlastTicks = 32;
    private const int MuzzleTicks = 4;
    private const float BlastReach = 6;
    private const float ReachPerBlastRadius = 4;
    private const float LongestReach = 18;

    /// <summary>A beam has a light for each of these steps.</summary>
    private const float BeamStep = 2;
    private const int MostBeamLights = 10;

    /// <summary>A cloud gives less light during its last ticks.</summary>
    private const float CloudFadeTicks = 60;

    private static readonly Color FireColor = new(1, 0.55f, 0.2f);
    private static readonly Color BlastColor = new(1, 0.62f, 0.28f);
    private static readonly Color MuzzleColor = new(1, 0.8f, 0.5f);
    private static readonly Color BeamColor = new(0.35f, 0.8f, 1);

    private static readonly Glow WormGlow = new(new Color(1, 0.88f, 0.7f), 1.7f, 5.5f);
    private static readonly Glow RocketGlow = new(FireColor, 3.5f, 5);
    private static readonly Glow FlameGlow = new(FireColor, 1.5f, 4.5f);
    private static readonly Glow LavaGlow = new(new Color(1, 0.6f, 0.25f), 1.7f, 5.5f);
    private static readonly Glow ZapGlow = new(BeamColor, 4.5f, 6.5f);
    private static readonly Glow MineGlow = new(new Color(1, 0.15f, 0.1f), 1.8f, 2.4f);
    private static readonly Glow CloudGlow = new(new Color(0.4f, 1, 0.2f), 2.5f, 6);
    private static readonly Glow BurningCloudGlow = new(BlastColor, 11, 14);
    private static readonly Glow WeaponCrateGlow = new(new Color(1, 0.8f, 0.45f), 1.2f, 2.6f);
    private static readonly Glow HealthCrateGlow = new(new Color(0.4f, 1, 0.5f), 1.2f, 2.6f);
    private static readonly Glow PowerUpCrateGlow = new(new Color(0.75f, 0.45f, 1), 1.2f, 2.6f);

    /// <summary>The menu shows everything from close by, where the usual light would reach the whole screen.</summary>
    private static readonly Glow MenuWormGlow = WormGlow with { Energy = 1, Reach = 3 };
    private static readonly Glow MenuLavaGlow = LavaGlow with { Energy = 2.2f, Reach = 4.5f };

    private static readonly Weapon[] Rockets = [Weapon.Bazooka, Weapon.MiniRockets, Weapon.HomingRocket];

    /// <summary>These have a red light on them.</summary>
    private static readonly Weapon[] Mines = [Weapon.Mine, Weapon.FloatingMine, Weapon.Explosives];

    private static readonly Weapon[] WithoutMuzzleFlash =
    [
        .. Mines, Weapon.Grenade, Weapon.PoisonGrenade, Weapon.Napalm, Weapon.Grasshopper, Weapon.SpikeBalls,
        Weapon.PoisonDarts, Weapon.DirtGun, Weapon.Flamethrower,
    ];

    private readonly List<OmniLight3D> _lights = [];
    private readonly List<Flash> _flashes = [];

    [Export] public DirectionalLight3D Sun { get; set; } = null!;

    [Export] public WorldEnvironment World { get; set; } = null!;

    private static bool IsOn => GameSettings.DynamicLighting;

    public override void _Ready()
    {
        if (!IsOn)
        {
            return;
        }

        World.Environment.AmbientLightEnergy = AmbientEnergy;
        Sun.LightEnergy = SunEnergy;
        Sun.LightCullMask = CaveLayer;
        AddChild(new DirectionalLight3D
        {
            Rotation = Sun.Rotation,
            LightEnergy = WormSunEnergy,
            LightCullMask = WormLayer,
        });
        for (var i = 0; i < MostLights; i++)
        {
            var light = new OmniLight3D
            {
                OmniAttenuation = 1.1f,
                LightSpecular = 0.2f,
                Visible = false,

                // A light is used for something else in each tick, so it must not glide there.
                PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off,
            };
            _lights.Add(light);
            AddChild(light);
        }
    }

    /// <summary>Gives a worm its own sun. Must be called when all of its parts are there.</summary>
    public static void AddWorm(Node3D worm)
    {
        if (!IsOn)
        {
            return;
        }

        foreach (var part in worm.FindChildren("*", nameof(VisualInstance3D), owned: false).Cast<VisualInstance3D>())
        {
            part.Layers = WormLayer;
        }
    }

    /// <summary>Flashes for what just happened.</summary>
    public void Show(GameEvent gameEvent)
    {
        if (!IsOn)
        {
            return;
        }

        var position = WorldSpace.ToGodot(gameEvent.Position);
        switch (gameEvent.Kind)
        {
            case GameEventKind.ShotFired when gameEvent.BeamEnd is { } end:
                AddBeam(position, WorldSpace.ToGodot(end));
                break;

            case GameEventKind.ShotFired when !WithoutMuzzleFlash.Contains(gameEvent.Weapon):
                _flashes.Add(new Flash(position, new Glow(MuzzleColor, 3.5f, 5), MuzzleTicks));
                break;

            case GameEventKind.Exploded when gameEvent.Weapon == Weapon.Zapper:
                _flashes.Add(new Flash(position, ZapGlow with { Energy = 9, Reach = 9 }, BlastTicks));
                break;

            case GameEventKind.Exploded when gameEvent.Weapon is { BlastDamage: > 0 } weapon:
                var reach = BlastReach + weapon.BlastRadius * WorldSpace.CellSize * ReachPerBlastRadius;
                _flashes.Add(new Flash(position, new Glow(BlastColor, 11, Mathf.Min(reach, LongestReach)), BlastTicks));
                break;
        }
    }

    /// <summary>Puts the lights where they are needed in this tick.</summary>
    public void ShowWorld(World world, LavaSurface lava)
    {
        if (!IsOn)
        {
            return;
        }

        ShowGlows(FindGlows(world, lava));
        for (var i = 0; i < _flashes.Count; i++)
        {
            _flashes[i] = _flashes[i] with { Age = _flashes[i].Age + 1 };
        }

        _flashes.RemoveAll(flash => flash.Age >= flash.Ticks);
    }

    /// <summary>For the menu, where nothing moves and there are only worms and lava.</summary>
    public void ShowCave(IEnumerable<Vector3> worms, LavaSurface lava)
    {
        if (IsOn)
        {
            ShowGlows([
                .. worms.Select(worm => new PlacedGlow(worm, MenuWormGlow, false)),
                .. lava.Pieces.Select(piece => new PlacedGlow(piece, MenuLavaGlow, false)),
            ]);
        }
    }

    private void ShowGlows(IEnumerable<PlacedGlow> glows)
    {
        var wanted = glows.Take(MostLights).ToList();
        for (var i = 0; i < _lights.Count; i++)
        {
            var light = _lights[i];
            light.Visible = i < wanted.Count;
            if (light.Visible)
            {
                var (position, glow, touchesWorms) = wanted[i];
                light.Position = position with { Z = Depth };
                light.LightColor = glow.Color;
                light.LightEnergy = glow.Energy;
                light.OmniRange = glow.Reach;
                light.LightCullMask = touchesWorms ? CaveLayer | WormLayer : CaveLayer;
            }
        }
    }

    /// <summary>Ids start over in a new round, and so does the light.</summary>
    public void Clear() => _flashes.Clear();

    private IEnumerable<PlacedGlow> FindGlows(World world, LavaSurface lava) =>
    [
        .. world.Worms.Where(worm => worm.IsAlive).Select(worm => At(worm.Center, WormGlow)),

        // Only what is over in a moment shines on worms, so nobody is green or orange for long.
        .. _flashes.AsEnumerable().Reverse().Select(flash => new PlacedGlow(flash.Position, flash.Glow.Times(flash.Strength), true)),
        .. world.Clouds.Select(cloud => cloud.IsExploding
            ? At(cloud.Position, BurningCloudGlow.Times(1 - (float)cloud.TicksBurned / Cloud.ShownBurnTime))
            : At(cloud.Position, CloudGlow.Times(Mathf.Min(cloud.TicksLeft / CloudFadeTicks, 1)))),
        .. world.Projectiles.Where(shot => Rockets.Contains(shot.Weapon)).Select(shot => At(shot.Position, RocketGlow)),
        .. world.Projectiles.Where(shot => shot.Weapon == Weapon.Zapper).Select(shot => At(shot.Position, ZapGlow)),
        .. FindFlames(world),
        .. FindLava(world, lava),
        .. world.Projectiles.Where(shot => Mines.Contains(shot.Weapon)).Select(shot => At(shot.Position, MineGlow)),
        .. world.Crates.Select(crate => At(crate.Center, crate.Kind switch
        {
            CrateKind.Health => HealthCrateGlow,
            CrateKind.PowerUp => PowerUpCrateGlow,
            _ => WeaponCrateGlow,
        })),
    ];

    private static IEnumerable<PlacedGlow> FindLava(World world, LavaSurface lava)
    {
        var worms = world.Worms.Select(worm => WorldSpace.ToGodot(worm.Center)).ToList();
        return lava.Pieces
            .OrderBy(piece => worms.Min(worm => worm.DistanceSquaredTo(piece)))
            .Take(MostLavaLights)
            .Select(piece => new PlacedGlow(piece, LavaGlow, false));
    }

    private static List<PlacedGlow> FindFlames(World world)
    {
        var flames = new List<PlacedGlow>();
        foreach (var flame in world.Projectiles.Where(shot => shot.Weapon == Weapon.Flamethrower || shot.Weapon.IsGroundFire))
        {
            var glow = At(flame.Position, FlameGlow);
            if (!flames.Exists(other => other.Position.DistanceTo(glow.Position) < FlameDistance))
            {
                flames.Add(glow);
            }
        }

        return flames;
    }

    private void AddBeam(Vector3 start, Vector3 end)
    {
        var count = Mathf.Clamp((int)(start.DistanceTo(end) / BeamStep), 1, MostBeamLights);
        for (var i = 0; i <= count; i++)
        {
            _flashes.Add(new Flash(start.Lerp(end, (float)i / count), new Glow(BeamColor, 3, 5), BlastTicks));
        }
    }

    private static PlacedGlow At(Vector position, Glow glow) => new(WorldSpace.ToGodot(position), glow, false);

    private readonly record struct Glow(Color Color, float Energy, float Reach)
    {
        public Glow Times(float strength) => this with { Energy = Energy * strength };
    }

    private readonly record struct PlacedGlow(Vector3 Position, Glow Glow, bool TouchesWorms);

    private readonly record struct Flash(Vector3 Position, Glow Glow, int Ticks, int Age = 0)
    {
        /// <summary>It starts bright and dies out softly.</summary>
        public float Strength => Mathf.Pow(1 - (float)Age / Ticks, 1.5f);
    }
}

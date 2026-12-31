using System.Collections.Immutable;

namespace Liero.Core;

/// <summary>What makes one weapon different from another. Add a weapon by adding it to <see cref="All"/>.</summary>
public sealed record Weapon
{
    /// <summary>One big blast, then a second to reload.</summary>
    public static readonly Weapon Bazooka = new()
    {
        Name = "Bazooka",
        FireDelay = 1,
        Speed = 3000,
        Gravity = 20,
        BlastRadius = 26,
        BlastDamage = 60,
        MagazineSize = 1,
        Cooldown = 60,
        KnockBack = 1700,
    };

    public static readonly Weapon MachineGun = new()
    {
        Name = "Light machine gun",
        FireDelay = 8,
        Speed = 5000,
        Gravity = 5,
        Spread = 20,
        BlastRadius = 4,
        HitDamage = 6,
        MagazineSize = 30,
        Cooldown = 60,
        KnockBack = 300,
    };

    /// <summary>Sprays bullets for three seconds, then has to cool down for three.</summary>
    public static readonly Weapon HeavyMachineGun = new()
    {
        Name = "Heavy machine gun",
        FireDelay = 2,
        Speed = 5000,
        Gravity = 5,
        Spread = 60,
        BlastRadius = MachineGun.BlastRadius,
        HitDamage = 4,
        MagazineSize = 90,
        Cooldown = 180,
        KnockBack = 150,
    };

    /// <summary>Hits hard and exactly at first, but sprays more and more while the button is held.</summary>
    public static readonly Weapon Ak47 = new()
    {
        Name = "AK-47",
        FireDelay = 8,
        Speed = 6000,
        Gravity = 5,
        Spread = 5,
        SteadyShots = 3,
        SpreadGrowth = 20,
        MaxSpread = 120,
        BlastRadius = 4,
        HitDamage = 11,
        MagazineSize = 30,
        Cooldown = 150,
        KnockBack = 400,
    };

    /// <summary>A cone of pellets: strong up close, weak far away.</summary>
    public static readonly Weapon Shotgun = new()
    {
        Name = "Shotgun",
        FireDelay = 45,
        Speed = 5000,
        Gravity = 5,
        Spread = 80,
        Pellets = 8,
        BlastRadius = 4,
        HitDamage = 7,
        KnockBack = 130,
    };

    /// <summary>Kills a healthy worm in one shot if 10 of the 12 pellets hit, but takes two seconds to reload.</summary>
    public static readonly Weapon HeavyShotgun = new()
    {
        Name = "Heavy shotgun",
        FireDelay = 1,
        Speed = 5000,
        Gravity = 5,
        Spread = 80,
        Pellets = 12,
        BlastRadius = 5,
        HitDamage = 10,
        MagazineSize = 1,
        Cooldown = 120,
        KnockBack = 110,
    };

    /// <summary>Bounces around corners, flies past worms, and explodes after two seconds.</summary>
    public static readonly Weapon Grenade = new()
    {
        Name = "Grenade",
        FireDelay = 1,
        Speed = 2600,
        Gravity = 45,
        Bounce = 55,
        Fuse = 120,
        BlastRadius = 29,
        BlastDamage = 75,
        MagazineSize = 1,
        Cooldown = 90,
        KnockBack = 2200,
    };

    /// <summary>Sticks where it lands and waits for a worm to come near. Its owner is not safe either.</summary>
    public static readonly Weapon Mine = new()
    {
        Name = "Mine",
        FireDelay = 15,
        Speed = 1700,
        Gravity = 60,
        TriggerRadius = 10,
        ArmDelay = 60,
        MaxPlaced = 3,
        BlastRadius = 21,
        BlastDamage = 110,
        MagazineSize = 1,
        Cooldown = 120,
        KnockBack = 2400,
    };

    /// <summary>A bomb that explodes when it lands, and then hops on in the same direction, five times in all.</summary>
    public static readonly Weapon Grasshopper = new()
    {
        Name = "Grasshopper",
        FireDelay = 1,
        Speed = 2500,
        Gravity = 60,
        Hops = 5,
        BlastRadius = 17,
        BlastDamage = 35,
        HitDamage = 8,
        MagazineSize = 1,
        Cooldown = 180,
        KnockBack = 1000,
    };

    /// <summary>The fire from a napalm canister. It cannot be carried, so it is not in <see cref="All"/>.</summary>
    public static readonly Weapon NapalmFlame = new()
    {
        Name = "Napalm flame",
        FireDelay = 1,
        Speed = 1100,
        Gravity = 45,
        Drag = 2,
        Fuse = 270,
        FuseSpread = 60,
        FadesAway = true,
        IsGroundFire = true,
        BlastRadius = 0,
        BurnTime = 240,
    };

    /// <summary>A canister that bursts where it lands and covers the ground with fire for five seconds.</summary>
    public static readonly Weapon Napalm = new()
    {
        Name = "Napalm",
        FireDelay = 1,
        Speed = Grenade.Speed,
        Gravity = Grenade.Gravity,
        Cluster = NapalmFlame,
        ClusterSize = 15,
        BlastRadius = 8,
        BlastDamage = 15,
        MagazineSize = 1,
        Cooldown = 240,
    };

    /// <summary>Falls straight down and explodes after three seconds. The biggest blast of all, also for its owner.</summary>
    public static readonly Weapon Explosives = new()
    {
        Name = "Explosives",
        FireDelay = 15,
        Speed = 0,
        Gravity = 60,
        LiesStill = true,
        Fuse = 180,
        BlastRadius = 44,
        BlastDamage = 130,
        MagazineSize = 1,
        Cooldown = 300,
        KnockBack = 3000,
    };

    /// <summary>Slows down and stays in the air where it was thrown.</summary>
    public static readonly Weapon FloatingMine = new()
    {
        Name = "Floating mine",
        FireDelay = 15,
        Speed = 1700,
        Gravity = 0,
        Drag = 5,
        Bounce = 40,
        Floats = true,
        TriggerRadius = Mine.TriggerRadius,
        ArmDelay = Mine.ArmDelay,
        MaxPlaced = Mine.MaxPlaced,
        BlastRadius = Mine.BlastRadius,
        BlastDamage = 90,
        MagazineSize = 1,
        Cooldown = 120,
        KnockBack = 2200,
    };

    /// <summary>The small grenades from the launcher. They cannot be carried, so they are not in <see cref="All"/>.</summary>
    public static readonly Weapon ClusterGrenade = new()
    {
        Name = "Cluster grenade",
        FireDelay = 1,
        Speed = 1700,
        Gravity = 45,
        Bounce = 55,
        Fuse = 60,
        FuseSpread = 50,
        BlastRadius = 17,
        BlastDamage = 50,
        KnockBack = 1000,
    };

    /// <summary>Flies like a rocket, then throws small grenades in all directions. Takes five seconds to reload.</summary>
    public static readonly Weapon ClusterLauncher = new()
    {
        Name = "Cluster grenade launcher",
        FireDelay = 1,
        Speed = 3000,
        Gravity = 20,
        Cluster = ClusterGrenade,
        ClusterSize = 7,
        BlastRadius = 17,
        BlastDamage = 55,
        MagazineSize = 1,
        Cooldown = 300,
        KnockBack = 1500,
    };

    /// <summary>A stream of small rockets, each with a small blast. About seven direct hits kill.</summary>
    public static readonly Weapon MiniRockets = new()
    {
        Name = "Mini rockets",
        FireDelay = 7,
        Speed = 3000,
        Gravity = 5,
        Spread = 40,
        BlastRadius = 11,
        BlastDamage = 15,
        HitDamage = 4,
        MagazineSize = 8,
        Cooldown = 180,
        KnockBack = 450,
    };

    /// <summary>
    /// A beam that hits at once, however far away. It drills a thin tunnel through dirt and goes through worms, but
    /// rock stops it.
    /// </summary>
    public static readonly Weapon RailGun = new()
    {
        Name = "Rail gun",
        FireDelay = 1,
        Speed = 0,
        Gravity = 0,
        BeamDepth = 80,
        BlastRadius = 1,
        HitDamage = 95,
        MagazineSize = 1,
        Cooldown = 180,
        KnockBack = 1400,
    };

    /// <summary>
    /// A heavy slug that flies through all dirt and everyone in its way, until it hits rock. Two hits kill. The kick
    /// throws its owner backwards.
    /// </summary>
    public static readonly Weapon GaussGun = new()
    {
        Name = "Gauss gun",
        FireDelay = 60,
        Speed = 6000,
        Gravity = 0,
        Pierces = true,
        BlastRadius = 6,
        HitDamage = 55,
        MagazineSize = 4,
        Cooldown = 180,
        KnockBack = 2200,
        Kick = 1600,
    };

    /// <summary>Empties its small magazine in one second. Each bullet hurts less than one from the light machine gun.</summary>
    public static readonly Weapon Uzi = new()
    {
        Name = "Uzi",
        FireDelay = 3,
        Speed = 5000,
        Gravity = 5,
        Spread = 50,
        BlastRadius = 3,
        HitDamage = 4,
        MagazineSize = 20,
        Cooldown = 60,
        KnockBack = 180,
    };

    /// <summary>Fast bullets that fly in a straight line and hit exactly where the worm aims.</summary>
    public static readonly Weapon SniperRifle = new()
    {
        Name = "Sniper rifle",
        FireDelay = 50,
        Speed = 12000,
        Gravity = 0,
        BlastRadius = 3,
        HitDamage = 45,
        MagazineSize = 6,
        Cooldown = 180,
        KnockBack = 1200,
    };

    /// <summary>Three hits kill a healthy worm, but it fires slowly and takes four seconds to reload.</summary>
    public static readonly Weapon Magnum = new()
    {
        Name = ".44 Magnum",
        FireDelay = 35,
        Speed = 7000,
        Gravity = 5,
        Spread = 5,
        BlastRadius = 5,
        HitDamage = 35,
        MagazineSize = 8,
        Cooldown = 240,
        KnockBack = 1000,
    };

    /// <summary>
    /// Three hits kill, like with the magnum, but it fires slower. It throws worms away, also a little the one who
    /// fires it.
    /// </summary>
    public static readonly Weapon DesertEagle = new()
    {
        Name = "Desert Eagle",
        FireDelay = 45,
        Speed = 7000,
        Gravity = 5,
        Spread = 5,
        BlastRadius = 5,
        HitDamage = 34,
        MagazineSize = 7,
        Cooldown = 180,
        KnockBack = 1700,
        Kick = 800,
    };

    /// <summary>
    /// Between the magnum and the machine guns: four hits kill. Its bullets fly straight, but it has no line to aim with
    /// like the sniper rifle.
    /// </summary>
    public static readonly Weapon Winchester = new()
    {
        Name = "Winchester",
        FireDelay = 28,
        Speed = 9000,
        Gravity = 0,
        BlastRadius = 5,
        HitDamage = 25,
        MagazineSize = 12,
        Cooldown = 150,
        KnockBack = 850,
    };

    /// <summary>Builds walls and bridges instead of making holes. It hurts nobody.</summary>
    public static readonly Weapon DirtGun = new()
    {
        Name = "Dirt gun",
        FireDelay = 10,
        Speed = 3500,
        Gravity = 20,
        BlastRadius = 0,
        DirtRadius = 7,
        MagazineSize = 15,
        Cooldown = 120,
    };

    /// <summary>
    /// Like the light machine gun, but its bullets bounce once off the ground before they break it. After the bounce
    /// they can hit the worm that fired them.
    /// </summary>
    public static readonly Weapon RicochetRifle = new()
    {
        Name = "Ricochet rifle",
        FireDelay = 8,
        Speed = 5000,
        Gravity = 5,
        Spread = 10,
        Bounce = 90,
        MaxBounces = 1,
        BlastRadius = MachineGun.BlastRadius,
        HitDamage = MachineGun.HitDamage,
        MagazineSize = 30,
        Cooldown = 90,
        KnockBack = 300,
    };

    /// <summary>One big shot that flies in straight lines and bounces around for six seconds, or until it hits.</summary>
    public static readonly Weapon Zapper = new()
    {
        Name = "Zapper",
        FireDelay = 1,
        Speed = 4000,
        Gravity = 0,
        Bounce = 100,
        Fuse = 360,
        FadesAway = true,
        BlastRadius = 5,
        HitDamage = 70,
        MagazineSize = 1,
        Cooldown = 180,
        KnockBack = 700,
    };

    /// <summary>A swarm that hardly bounces. The balls lie on the ground for a while and still hurt who steps on them.</summary>
    public static readonly Weapon SpikeBalls = new()
    {
        Name = "Spike balls",
        FireDelay = 1,
        Speed = 1500,
        SpeedSpread = 25,
        Gravity = 50,
        Spread = 120,
        Pellets = 8,
        Bounce = 20,
        RestTime = 270,
        FadesAway = true,
        BlastRadius = 0,
        HitDamage = 20,
        MagazineSize = 1,
        Cooldown = 150,
    };

    /// <summary>
    /// A stream of flames that slow down and burn out, so it only reaches a short way. It sets worms on fire, but
    /// hardly hurts the ground.
    /// </summary>
    public static readonly Weapon Flamethrower = new()
    {
        Name = "Flamethrower",
        FireDelay = 2,
        Speed = 3640,
        SpeedSpread = 10,
        Drag = 6,
        Gravity = -8,
        Spread = 60,
        Fuse = 30,
        FuseSpread = 10,
        FadesAway = true,
        BlastRadius = 0,
        HitDamage = 2,
        BurnTime = 240,
        MagazineSize = 90,
        Cooldown = 240,
    };

    /// <summary>
    /// Slower than a bazooka's rocket, but it turns towards the nearest other worm until it hits something. It turns
    /// slowly, so a worm can dodge it, and it does not see walls.
    /// </summary>
    public static readonly Weapon HomingRocket = new()
    {
        Name = "Homing rocket",
        FireDelay = 1,
        Speed = 1600,
        Gravity = 0,
        TurnSpeed = 25,
        BlastRadius = 18,
        BlastDamage = 65,
        MagazineSize = 1,
        Cooldown = 240,
        KnockBack = 1800,
    };

    /// <summary>Small hits that keep hurting for a while. Another hit makes the poison last longer, not hurt more.</summary>
    public static readonly Weapon PoisonDarts = new()
    {
        Name = "Poison darts",
        FireDelay = 40,
        Speed = 6000,
        Gravity = 5,
        BlastRadius = 0,
        HitDamage = 10,
        PoisonTime = 480,
        MagazineSize = 6,
        Cooldown = 120,
    };

    /// <summary>Hardly explodes, but leaves a cloud of poison. Its owner is not safe either.</summary>
    public static readonly Weapon PoisonGrenade = new()
    {
        Name = "Poison grenade",
        FireDelay = 1,
        Speed = Grenade.Speed,
        Gravity = Grenade.Gravity,
        Bounce = Grenade.Bounce,
        Fuse = Grenade.Fuse,
        BlastRadius = 8,
        BlastDamage = 10,
        CloudRadius = 36,
        CloudTime = 360,
        MagazineSize = 1,
        Cooldown = 240,
    };

    /// <summary>What a worm digs with. Every worm always has it, so it is not in <see cref="All"/>.</summary>
    public static readonly Weapon Shovel = new()
    {
        Name = "Shovel",
        FireDelay = 14,
        Speed = 0,
        Gravity = 0,
        BlastRadius = 8,
        HitDamage = 5,
        KnockBack = 200,
    };

    /// <summary>
    /// Every weapon a worm can carry, sorted by kind. The menu shows them in this order, and so does a worm that
    /// starts with all of them. Weapons from crates come in the order the worm finds them.
    /// </summary>
    public static readonly ImmutableArray<Weapon> All =
    [
        // Automatic guns
        MachineGun, Uzi, HeavyMachineGun, Ak47, RicochetRifle,

        // Single shots
        Magnum, DesertEagle, Winchester, SniperRifle, Shotgun, HeavyShotgun, PoisonDarts,

        // Launchers
        Bazooka, MiniRockets, HomingRocket, ClusterLauncher,

        // Thrown by hand
        Grenade, PoisonGrenade, Napalm, Grasshopper, Explosives, Mine, FloatingMine, SpikeBalls,

        // Everything else
        Flamethrower, RailGun, GaussGun, Zapper, DirtGun,
    ];

    /// <summary>The weapons in crates, unless the world is told otherwise.</summary>
    public static readonly ImmutableArray<Weapon> InCrates = All.Remove(MachineGun);

    /// <summary>What a worm carries when it starts, unless the world is told otherwise.</summary>
    public static readonly ImmutableArray<Weapon> AtStart = [MachineGun];

    public required string Name { get; init; }

    /// <summary>Ticks between two shots.</summary>
    public required int FireDelay { get; init; }

    public required int Speed { get; init; }

    public required int Gravity { get; init; }

    /// <summary>Shots before the weapon must cool down, or 0 if it never has to.</summary>
    public int MagazineSize { get; init; }

    /// <summary>Ticks it takes an empty weapon to fill up again, while the worm holds it.</summary>
    public int Cooldown { get; init; }

    /// <summary>How far a shot can stray from the aim, in tenths of a degree.</summary>
    public int Spread { get; init; }

    /// <summary>Shots in a row before it starts to spray.</summary>
    public int SteadyShots { get; init; }

    /// <summary>How much <see cref="Spread"/> grows for each shot in a row after that.</summary>
    public int SpreadGrowth { get; init; }

    /// <summary>The most it can grow to.</summary>
    public int MaxSpread { get; init; }

    /// <summary>Up to this many percent faster or slower, so several do not fly side by side.</summary>
    public int SpeedSpread { get; init; }

    /// <summary>Percent of its speed it loses each tick.</summary>
    public int Drag { get; init; }

    /// <summary>
    /// How far it turns towards the nearest other worm each tick, in tenths of a degree, or 0 if it does not.
    /// </summary>
    public int TurnSpeed { get; init; }

    /// <summary>Ticks a worm burns after the last hit, or 0 if it does not set worms on fire.</summary>
    public int BurnTime { get; init; }

    /// <summary>Ticks a worm is poisoned after the last hit, or 0 if it is not poison.</summary>
    public int PoisonTime { get; init; }

    /// <summary>How far the cloud it leaves reaches from its middle, in cells, or 0 if it leaves none.</summary>
    public int CloudRadius { get; init; }

    /// <summary>Ticks until the cloud is gone.</summary>
    public int CloudTime { get; init; }

    /// <summary>How many projectiles one shot sends out. Each strays on its own.</summary>
    public int Pellets { get; init; } = 1;

    /// <summary>Percent of its speed it keeps when it bounces, or 0 if it does not bounce.</summary>
    public int Bounce { get; init; }

    /// <summary>How many times it bounces before the ground stops it, or 0 if there is no limit.</summary>
    public int MaxBounces { get; init; }

    /// <summary>Ticks until its time is up, or 0 if it has no limit.</summary>
    public int Fuse { get; init; }

    /// <summary>Ticks from when it first touches the ground until its time is up, or 0 if it has no limit.</summary>
    public int RestTime { get; init; }

    /// <summary>Whether it disappears when its time is up, instead of exploding.</summary>
    public bool FadesAway { get; init; }

    /// <summary>Up to this many extra ticks on the fuse, so several do not explode at once.</summary>
    public int FuseSpread { get; init; }

    /// <summary>What it throws in all directions when it explodes, if anything.</summary>
    public Weapon? Cluster { get; init; }

    /// <summary>How many of them it throws.</summary>
    public int ClusterSize { get; init; }

    /// <summary>
    /// How many cells of dirt its beam can go through in total, or 0 if it does not fire a beam. A beam hits
    /// everything on its way at once, so it has no speed.
    /// </summary>
    public int BeamDepth { get; init; }

    /// <summary>The size of the blob of dirt a shot leaves, in cells, or 0 if it makes a hole instead.</summary>
    public int DirtRadius { get; init; }

    /// <summary>
    /// The speed a hit gives a worm. All pellets of a shot push, and an explosion pushes less further away from its
    /// middle. 0 for weapons that do not push.
    /// </summary>
    public int KnockBack { get; init; }

    /// <summary>The speed a shot gives the worm that fires it, the opposite way.</summary>
    public int Kick { get; init; }

    /// <summary>How close a worm must come to set it off, in cells, or 0 if it does not wait for worms.</summary>
    public int TriggerRadius { get; init; }

    /// <summary>Whether it lies on the ground and sets fire to every worm that touches it, without going out.</summary>
    public bool IsGroundFire { get; init; }

    /// <summary>How many times it explodes. It hops on after each time but the last. 0 if it does not hop.</summary>
    public int Hops { get; init; }

    /// <summary>Whether its shots go on through dirt, worms and crates. Only rock stops them.</summary>
    public bool Pierces { get; init; }

    /// <summary>Whether it lies where it lands, and beeps until its time is up.</summary>
    public bool LiesStill { get; init; }

    /// <summary>Whether it hangs in the air and waits there, instead of on the ground.</summary>
    public bool Floats { get; init; }

    /// <summary>Ticks from landing until it reacts to worms, or from the throw if it floats.</summary>
    public int ArmDelay { get; init; }

    /// <summary>How many a player can have on the map. Placing one more sets off the oldest. 0 means no limit.</summary>
    public int MaxPlaced { get; init; }

    /// <summary>Whether it explodes when it hits a worm. Grenades and mines fly past worms.</summary>
    public bool ExplodesOnHit => HitDamage > 0 || (Fuse == 0 && TriggerRadius == 0);

    /// <summary>The size of the hole a shot makes, in cells.</summary>
    public required int BlastRadius { get; init; }

    /// <summary>Damage in the middle of the blast. It fades to nothing at the edge.</summary>
    public int BlastDamage { get; init; }

    /// <summary>Extra damage to a worm the shot hits directly.</summary>
    public int HitDamage { get; init; }
}

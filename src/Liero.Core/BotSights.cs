namespace Liero.Core;

/// <summary>A way for a bot to hit its target.</summary>
/// <param name="Aim">The aim to use, in tenths of a degree, like <see cref="Worm.Aim"/>.</param>
/// <param name="Value">About how much one shot will hurt.</param>
internal readonly record struct BotShot(bool FacesRight, int Aim, int Value);

/// <summary>
/// Finds out how a bot must aim. It tries different ways to aim, and lets the shots fly just like in the real game,
/// but without telling the world about it.
/// </summary>
internal static class BotSights
{
    /// <summary>A worm can only turn its aim this much at a time, so there is no use in trying anything between.</summary>
    private const int AimStep = 15;

    private const int MaxAim = 900;

    /// <summary>How many steps up and down to try with weapons that shoot almost straight.</summary>
    private const int StraightSteps = 4;

    /// <summary>Bigger steps for weapons that shoot in an arc or bounce, since they need the whole range.</summary>
    private const int ArcStep = 60;

    private const int MaxFlight = 150;

    /// <summary>Long enough for all the hops of a grasshopper.</summary>
    private const int MaxHopFlight = 400;

    /// <summary>A shot that takes this long to arrive only hits half the time.</summary>
    private const int LongFlight = 90;

    /// <summary>Some shots go through much more, but it would be unfair to be shot through a thick wall.</summary>
    private const int MostDirt = 8;

    /// <summary>Stay this far from the small grenades of a cluster.</summary>
    private const int ClusterDistance = 45 * Units.PerCell;

    /// <summary>Fire spreads, so stay further away from where it starts.</summary>
    private const int FireDistance = 65 * Units.PerCell;

    /// <summary>The small grenades of a cluster often hit a worm this close to where they are thrown.</summary>
    private const int ClusterReach = 30 * Units.PerCell;

    /// <summary>What a worm loses when it runs through fire on the ground, more or less.</summary>
    private const int FireValue = 30;

    /// <summary>What a worm loses in a cloud before it gets out, more or less.</summary>
    private const int CloudValue = 32;

    /// <summary>Stay this far outside of its own clouds.</summary>
    private const int CloudMargin = 15 * Units.PerCell;

    private static readonly List<GameEvent> Ignored = [];

    /// <param name="target">A worm where the bot thinks that the other worm will be.</param>
    /// <param name="healthToKill">
    /// The health of the target when only the kill matters, or null. Then it is fine to get hurt, as long as the worm
    /// survives or takes the target with it.
    /// </param>
    /// <param name="clouds">The poison gas on the map, which fire can light.</param>
    public static BotShot? Find(
        Terrain terrain, IReadOnlyList<Cloud> clouds, Worm worm, Worm target, Weapon weapon, int? healthToKill = null)
    {
        if (weapon.DirtRadius > 0)
        {
            return null;
        }

        var way = target.Center - worm.Center;
        var facesRight = weapon.Speed > 0 ? way.X >= 0 : worm.FacesRight;
        var straight = weapon.Speed > 0 ? way.Steepness() / AimStep * AimStep : worm.Aim;
        BotShot? best = null;
        foreach (var aim in AimsToTry(weapon, straight))
        {
            var value = ValueOf(terrain, clouds, worm, target, weapon, facesRight ? aim : 1800 - aim, healthToKill);
            if (value > (best?.Value ?? 0))
            {
                best = new BotShot(facesRight, aim, value);
            }
        }

        return best;
    }

    /// <summary>The ones closest to straight at the target come first.</summary>
    private static IEnumerable<int> AimsToTry(Weapon weapon, int straight)
    {
        var isStraight = weapon is { Gravity: < 20, Bounce: 0, TurnSpeed: 0 } or { Fuse: 0, MaxBounces: > 0 };
        var step = isStraight ? AimStep : ArcStep;
        var steps = isStraight ? StraightSteps : 2 * MaxAim / ArcStep;
        yield return Math.Clamp(straight, -MaxAim, MaxAim);
        if (weapon.Speed == 0)
        {
            // It falls straight down, whatever the aim is.
            yield break;
        }

        for (var i = 1; i <= steps; i++)
        {
            if (straight + i * step <= MaxAim)
            {
                yield return straight + i * step;
            }

            if (straight - i * step >= -MaxAim)
            {
                yield return straight - i * step;
            }
        }
    }

    private static int ValueOf(
        Terrain terrain,
        IReadOnlyList<Cloud> clouds,
        Worm worm,
        Worm target,
        Weapon weapon,
        int angle,
        int? healthToKill)
    {
        if (weapon.BeamDepth > 0)
        {
            return Beam.Trace(terrain, worm.Center, angle, Math.Min(weapon.BeamDepth, MostDirt)).Any(target.Contains)
                ? target.GuessDamageToTake(weapon.HitDamage * worm.DamagePercent / 100)
                : 0;
        }

        var shot = new Projectile(
            id: 0,
            worm,
            weapon,
            new Shot(weapon, worm.DamagePercent),
            worm.Center,
            Vector.FromAngle(angle, weapon.Speed),
            weapon.Fuse + weapon.FuseSpread / 2,
            angle);
        Worm[] worms = [worm, target];
        var dirt = 0;
        var (totalDamage, totalToItself) = (0, 0);
        var maxFlight = weapon.Hops > 0 ? MaxHopFlight : MaxFlight;
        for (var tick = 1; tick <= maxFlight; tick++)
        {
            var hasHitGround = shot.Step(terrain, worms, [], Ignored);
            if (FindLitCloud(clouds, shot, hasHitGround) is { } gas)
            {
                if (gas.Touches(worm))
                {
                    Ignored.Clear();
                    return 0;
                }

                var isFarAway = weapon.Cluster == null || shot.Position.DistanceTo(worm.Center) >= FireDistance;
                if (gas.Touches(target) && isFarAway)
                {
                    Ignored.Clear();
                    return target.GuessDamageToTake(GasFire.Damage * worm.DamagePercent / 100)
                        * LongFlight / (LongFlight + tick);
                }
            }

            if (weapon.Pierces)
            {
                dirt += shot.Path.Count(point => terrain.IsSolid(Units.ToCell(point.X), Units.ToCell(point.Y)));
                if (dirt > MostDirt)
                {
                    return 0;
                }

                if (shot.Path.Any(target.Contains))
                {
                    return target.GuessDamageToTake(weapon.HitDamage * worm.DamagePercent / 100)
                        * LongFlight / (LongFlight + tick);
                }
            }

            if (hasHitGround && weapon.Hops > 0)
            {
                // The later ones count less, since the target has time to move.
                totalDamage += shot.DamageTo(target) * LongFlight / (LongFlight + tick);
                totalToItself += shot.DamageTo(worm);
                if (shot.CanHopOn)
                {
                    shot.HopOn();
                    continue;
                }

                Ignored.Clear();
                var toItself = worm.GuessDamageToTake(totalToItself * worm.DamagePercent / 100);
                var toTarget = target.GuessDamageToTake(totalDamage * worm.DamagePercent / 100);
                return toItself >= worm.Toughness || toItself > toTarget / 2 ? 0 : toTarget;
            }

            if (hasHitGround)
            {
                Ignored.Clear();
                var hurtsItself = worm.GuessDamageToTake(DamageOf(shot, worm, CloudMargin) * worm.DamagePercent / 100);
                var damage = target.GuessDamageToTake(DamageOf(shot, target, margin: 0) * worm.DamagePercent / 100);
                var isDangerous = hurtsItself >= worm.Toughness || hurtsItself > damage / 2
                    || (weapon.Cluster is { } parts
                        && shot.Position.DistanceTo(worm.Center) < (parts.IsGroundFire ? FireDistance : ClusterDistance));
                if (weapon.Cluster is { } cluster)
                {
                    var fire = cluster.IsGroundFire ? FireValue : 0;
                    damage += shot.Position.DistanceTo(target.Center) < ClusterReach ? cluster.BlastDamage / 2 + fire : 0;
                    hurtsItself += shot.Position.DistanceTo(worm.Center) < ClusterReach ? cluster.BlastDamage + fire : 0;
                }

                var isWorthIt = healthToKill is { } health && (hurtsItself < worm.Toughness || damage >= health);
                if (isDangerous && !isWorthIt)
                {
                    return 0;
                }

                // Even then, a way that is safe is better.
                return damage * HitsExpected(worm, target, weapon) / 100 * LongFlight / (LongFlight + tick)
                    / (isDangerous ? 2 : 1);
            }

            if (shot.HasFadedAway)
            {
                break;
            }
        }

        Ignored.Clear();
        if (weapon.LiesStill)
        {
            // It has not exploded yet, so there is time to run, for the target too.
            var isTargetNearby = shot.Position.DistanceTo(target.Center) <= weapon.BlastRadius * Units.PerCell / 2;
            return isTargetNearby && BotExplosives.FindSafePlace(terrain, worm, shot) != null
                ? target.GuessDamageToTake(weapon.BlastDamage * worm.DamagePercent / 100) / 3
                : 0;
        }

        var isMineNearby = weapon.TriggerRadius > 0
            && shot.Position.DistanceTo(target.Center) <= weapon.TriggerRadius * Units.PerCell;
        return isMineNearby ? weapon.BlastDamage / 4 : 0;
    }

    /// <summary>The poison gas that the shot sets fire to where it is now, or null.</summary>
    private static Cloud? FindLitCloud(IReadOnlyList<Cloud> clouds, Projectile shot, bool hasBurst)
    {
        var burns = shot.Weapon.BurnTime > 0 || (hasBurst && shot.Weapon.Cluster?.BurnTime > 0);
        return burns ? clouds.FirstOrDefault(cloud => !cloud.IsExploding && cloud.Contains(shot.LastOpenPosition)) : null;
    }

    /// <summary>With the cloud it leaves, if any.</summary>
    private static int DamageOf(Projectile shot, Worm worm, int margin)
    {
        var reach = shot.Weapon.CloudRadius * Units.PerCell + margin;
        var isInCloud = shot.Weapon.CloudRadius > 0 && shot.Position.DistanceTo(worm.Center) < reach;
        return shot.DamageTo(worm) + (isInCloud ? CloudValue : 0);
    }

    /// <summary>How wide the shots have spread out when they reach the target.</summary>
    public static long SprayWidth(Worm worm, Worm target, int spread)
    {
        // A tenth of a degree is about 1/573 of the distance.
        return (long)worm.Center.DistanceTo(target.Center) * spread * 2 / 573;
    }

    /// <summary>How many pellets of a shot hit, in percent. A wide spray misses more when the target is far away.</summary>
    private static int HitsExpected(Worm worm, Worm target, Weapon weapon)
    {
        // A gun that starts to spray is somewhere in between most of the time.
        var spread = weapon.SpreadGrowth > 0 ? (weapon.Spread + weapon.MaxSpread) / 2 : weapon.Spread;
        var spray = SprayWidth(worm, target, spread);
        var hits = spray <= Worm.Height ? 100 : (int)(100L * Worm.Height / spray);
        return hits * weapon.Pellets;
    }
}

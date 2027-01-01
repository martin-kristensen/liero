using System.Collections.Generic;
using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>
/// Plays a sound for each game event. Open sounds.tscn to change the volume of a sound or swap its file.
/// Give a sound an AudioStreamRandomizer with several files there, and it plays a different one each time.
/// </summary>
public partial class Sounds : Node
{
    /// <summary>Every player has their own copy of these, so each worm can have its own voice.</summary>
    private static readonly string[] VoiceSounds = ["Jump", "Hurt", "Death"];

    private readonly Dictionary<(int Player, string Sound), AudioStreamPlayer> _voices = [];

    public override void _Ready()
    {
        // A slightly different pitch each time, so repeated shots do not sound like a machine.
        foreach (var child in GetChildren())
        {
            var player = (AudioStreamPlayer)child;
            player.Bus = "Sounds";
            if (player.Stream is not AudioStreamRandomizer varied)
            {
                varied = new AudioStreamRandomizer();
                varied.AddStream(-1, player.Stream);
                player.Stream = varied;
            }

            varied.RandomPitch = 1.08f;
        }
    }

    public void SetVoice(int player, Voice voice)
    {
        foreach (var sound in VoiceSounds)
        {
            var original = GetNode<AudioStreamPlayer>(sound);
            if (!_voices.TryGetValue((player, sound), out var copy))
            {
                copy = (AudioStreamPlayer)original.Duplicate();
                copy.Name = $"{sound}{player + 1}";
                _voices[(player, sound)] = copy;
                AddChild(copy);
            }

            copy.PitchScale = original.PitchScale * voice.Pitch;
        }
    }

    /// <summary>Lets a player hear a voice while choosing it.</summary>
    public void TryVoice(int player, Voice voice)
    {
        SetVoice(player, voice);
        _voices[(player, "Hurt")].Play();
    }

    /// <summary>Crackles for as long as something burns on the ground.</summary>
    public void SetFire(bool burns)
    {
        var crackle = GetNode<AudioStreamPlayer>("FireCrackle");
        if (burns != crackle.Playing)
        {
            crackle.Playing = burns;
        }
    }

    /// <param name="player">The player whose worm it happened to, or null when it is not about a worm.</param>
    public void Play(GameEvent gameEvent, int? player)
    {
        if (SoundFor(gameEvent) is not { } sound)
        {
            return;
        }

        var speaker = player is { } number && VoiceSounds.Contains(sound)
            ? _voices[(number, sound)]
            : GetNode<AudioStreamPlayer>(sound);

        // Machine guns hurt many times a second, and water boils for a while, so let it finish before the next one.
        if (sound is "Hurt" or "Hiss" && speaker.Playing)
        {
            return;
        }

        speaker.Play();
    }

    private static string? SoundFor(GameEvent gameEvent) => gameEvent.Kind switch
    {
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.Bazooka => "RocketLaunch",
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.MiniRockets => "MiniLaunch",
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.HeavyMachineGun => "ShotHeavy",
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.Shotgun => "ShotShotgun",
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.HeavyShotgun => "ShotHeavyShotgun",
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.Grenade => "GrenadeThrow",
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.Ak47 => "ShotAk",
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.DesertEagle => "ShotEagle",
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.Winchester => "ShotWinchester",
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.Mine => "MineDrop",
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.Explosives => "MineDrop",
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.Napalm => "GrenadeThrow",
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.Grasshopper => "GrenadeThrow",
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.FloatingMine => "GrenadeThrow",
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.ClusterLauncher => "ClusterLaunch",
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.RailGun => "ShotRail",
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.GaussGun => "ShotGauss",
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.Uzi => "ShotUzi",
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.SniperRifle => "ShotSniper",
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.Magnum => "ShotMagnum",
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.DirtGun => "ShotDirt",
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.RicochetRifle => "ShotRicochet",
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.Zapper => "ShotZapper",
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.SpikeBalls => "SpikesThrow",
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.Flamethrower => "ShotFlame",
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.HomingRocket => "HomingLaunch",
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.PoisonDarts => "ShotDart",
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.PoisonGrenade => "GrenadeThrow",
        GameEventKind.ShotFired => "ShotLight",
        GameEventKind.TriedToFire => "EmptyClick",
        GameEventKind.Reloading => "Reload",
        GameEventKind.Exploded when gameEvent.Weapon == Weapon.PoisonGrenade => "PoisonCloud",
        GameEventKind.Exploded when gameEvent.Weapon == Weapon.MiniRockets => "SmallExplosion",
        GameEventKind.Exploded when gameEvent.Weapon == Weapon.Grasshopper => "SmallExplosion",
        GameEventKind.Exploded when gameEvent.Weapon == Weapon.Napalm => "NapalmBurst",
        GameEventKind.Exploded when gameEvent.Weapon == Weapon.Explosives => "BigExplosion",
        GameEventKind.Exploded when gameEvent.Weapon is { BlastDamage: > 0 } => "Explosion",
        GameEventKind.Exploded when gameEvent.Weapon == Weapon.Zapper => "ZapHit",

        // The roar of the flamethrower is enough.
        GameEventKind.Exploded when gameEvent.Weapon == Weapon.Flamethrower => null,
        GameEventKind.Exploded => "DirtHit",
        GameEventKind.GasExploded => "GasExplosion",
        GameEventKind.Bounced when gameEvent.Weapon == Weapon.RicochetRifle => "Ricochet",
        GameEventKind.Bounced when gameEvent.Weapon == Weapon.Zapper => "ZapBounce",
        GameEventKind.Bounced when gameEvent.Weapon == Weapon.Grasshopper => "Boing",
        GameEventKind.Bounced when gameEvent.Weapon == Weapon.SpikeBalls => "SpikeLand",
        GameEventKind.Bounced => "GrenadeBounce",
        GameEventKind.MineArmed => "MineArmed",
        GameEventKind.Beeped => "Beep",
        GameEventKind.Drilled => "DirtHit",
        GameEventKind.Dug => "Dig",
        GameEventKind.DirtAdded => "DirtAdded",
        GameEventKind.Jumped => "Jump",
        GameEventKind.SplashedInLava => "LavaSplash",
        GameEventKind.Evaporated => "Hiss",
        GameEventKind.Splashed when gameEvent.Worm != null => "Splash",
        GameEventKind.Splashed => "SmallSplash",
        GameEventKind.RopeThrown => "RopeThrow",
        GameEventKind.RopeAttached => "RopeAttach",
        GameEventKind.WeaponPickedUp => "Pickup",
        GameEventKind.HealthPickedUp => "Heal",
        GameEventKind.PowerUpPickedUp => "PowerUp",
        GameEventKind.WeaponFinished => "PowerUp",
        GameEventKind.FlagTaken => "Pickup",
        GameEventKind.FlagReturned => "Heal",
        GameEventKind.FlagCaptured => "PowerUp",

        // The worm has just died, and that can be heard.
        GameEventKind.FlagDropped => null,
        GameEventKind.WeaponBroughtBack => null,
        GameEventKind.WeaponLost => null,
        GameEventKind.CrateHit => "CrateHit",
        GameEventKind.CrateDestroyed => "CrateBreak",
        GameEventKind.WormHurt => "Hurt",
        GameEventKind.PoisonHurt when gameEvent.Weapon == Weapon.PoisonGrenade => "Hurt",

        // It goes on for a long time, and the green glow is enough.
        GameEventKind.PoisonHurt => null,
        GameEventKind.ShieldHit => "ShieldHit",
        GameEventKind.ShieldBroken => "ShieldBreak",
        GameEventKind.ShieldRefilling => "ShieldCharge",
        GameEventKind.LandedHard => "LandHard",
        GameEventKind.WormDied => "Death",
        GameEventKind.WormRespawned => "Respawn",
        GameEventKind.RoundWon => "Win",
        _ => throw new System.ArgumentOutOfRangeException(nameof(gameEvent), gameEvent.Kind, "No sound for this event."),
    };
}

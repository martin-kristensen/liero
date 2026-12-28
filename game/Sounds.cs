using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>
/// Plays a sound for each game event. Open sounds.tscn to change the volume of a sound or swap its file.
/// Give a sound an AudioStreamRandomizer with several files there, and it plays a different one each time.
/// </summary>
public partial class Sounds : Node
{
    public override void _Ready()
    {
        // A slightly different pitch each time, so repeated shots do not sound like a machine.
        foreach (var child in GetChildren())
        {
            var player = (AudioStreamPlayer)child;
            if (player.Stream is not AudioStreamRandomizer varied)
            {
                varied = new AudioStreamRandomizer();
                varied.AddStream(-1, player.Stream);
                player.Stream = varied;
            }

            varied.RandomPitch = 1.08f;
        }
    }

    public void Play(GameEvent gameEvent)
    {
        var player = GetNode<AudioStreamPlayer>(SoundFor(gameEvent));

        // Machine guns hurt many times a second, so let each grunt finish before the next one.
        if (gameEvent.Kind == GameEventKind.WormHurt && player.Playing)
        {
            return;
        }

        player.Play();
    }

    private static string SoundFor(GameEvent gameEvent) => gameEvent.Kind switch
    {
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.Bazooka => "RocketLaunch",
        GameEventKind.ShotFired when gameEvent.Weapon == Weapon.HeavyMachineGun => "ShotHeavy",
        GameEventKind.ShotFired => "ShotLight",
        GameEventKind.Exploded when gameEvent.Weapon == Weapon.Bazooka => "Explosion",
        GameEventKind.Exploded => "DirtHit",
        GameEventKind.Jumped => "Jump",
        GameEventKind.RopeThrown => "RopeThrow",
        GameEventKind.RopeAttached => "RopeAttach",
        GameEventKind.WeaponPickedUp => "Pickup",
        GameEventKind.WormHurt => "Hurt",
        GameEventKind.WormDied => "Death",
        GameEventKind.WormRespawned => "Respawn",
        GameEventKind.RoundWon => "Win",
        _ => throw new System.ArgumentOutOfRangeException(nameof(gameEvent), gameEvent.Kind, "No sound for this event."),
    };
}

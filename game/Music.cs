using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Liero.Game;

/// <summary>
/// Plays the tracks under "Match" while playing and the ones under "Menu" everywhere else. Godot starts it together
/// with the game and never removes it, so the music goes on when the scene changes. Open music.tscn to add a track.
/// </summary>
public partial class Music : Node
{
    private const float FadeSeconds = 1.5f;

    /// <summary>How loud it is while the game is paused.</summary>
    private const float PausedShare = 0.35f;

    private readonly Dictionary<AudioStreamPlayer, float> _normalVolume = [];
    private readonly Dictionary<AudioStreamPlayer, float> _fade = [];
    private AudioStreamPlayer? _current;
    private float _pauseFade = 1;

    public override void _Ready()
    {
        foreach (var track in GetChildren().SelectMany(group => group.GetChildren()).Cast<AudioStreamPlayer>())
        {
            _normalVolume[track] = track.VolumeDb;
            _fade[track] = 0;
            track.Finished += () => PlayAnother(track);
        }
    }

    public override void _Process(double delta)
    {
        SetVolume("Music", GameSettings.MusicVolume);
        SetVolume("Sounds", GameSettings.SoundVolume);

        // There is none for a moment while the scene changes.
        if (GetTree().CurrentScene is { } scene)
        {
            var group = GetNode(scene is Main or ReplayScreen ? "Match" : "Menu");
            if (_current?.GetParent() != group)
            {
                Play(PickFrom(group));
            }
        }

        var step = (float)delta / FadeSeconds;
        _pauseFade = Mathf.MoveToward(_pauseFade, GetTree().Paused ? PausedShare : 1, step);
        foreach (var track in _normalVolume.Keys)
        {
            _fade[track] = Mathf.MoveToward(_fade[track], track == _current ? 1 : 0, step);
            track.VolumeDb = _normalVolume[track] + Mathf.LinearToDb(_fade[track] * _pauseFade);
            if (_fade[track] == 0 && track.Playing)
            {
                track.Stop();
            }
        }
    }

    private static void SetVolume(string bus, int percent)
    {
        var index = AudioServer.GetBusIndex(bus);
        AudioServer.SetBusMute(index, percent == 0);
        AudioServer.SetBusVolumeDb(index, Mathf.LinearToDb(Mathf.Max(percent, 1) / 100f));
    }

    private void PlayAnother(AudioStreamPlayer finished)
    {
        if (finished == _current)
        {
            Play(PickFrom(finished.GetParent()));
        }
    }

    /// <summary>A random track, but not the one that just played, unless it is the only one.</summary>
    private AudioStreamPlayer PickFrom(Node group)
    {
        var tracks = group.GetChildren().Cast<AudioStreamPlayer>().ToList();
        var others = tracks.Where(track => track != _current).ToList();
        return others.Count == 0 ? tracks[0] : others[(int)(GD.Randi() % others.Count)];
    }

    private void Play(AudioStreamPlayer track)
    {
        _current = track;
        track.Play();
    }
}

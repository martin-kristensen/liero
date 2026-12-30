using Godot;

namespace Liero.Game;

/// <summary>A slider for the music and one for the sounds, with a sound to hear how loud it gets.</summary>
public partial class VolumeSliders : GridContainer
{
    public override void _Ready()
    {
        AddSlider("Music", GameSettings.MusicVolume, volume => GameSettings.MusicVolume = volume);

        var example = GetNode<AudioStreamPlayer>("Example");
        AddSlider("Sounds", GameSettings.SoundVolume, volume =>
        {
            GameSettings.SoundVolume = volume;
            if (!example.Playing)
            {
                example.Play();
            }
        });
    }

    private void AddSlider(string text, int current, System.Action<int> choose) =>
        SettingRows.AddSlider(this, text, (0, 100, 5), current, volume => volume == 0 ? "Off" : $"{volume} %", choose);
}

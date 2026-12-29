using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>The menu page about the map, with an example of what the choices give.</summary>
public partial class MapPage : Control
{
    /// <summary>Always the same example, so it is easy to see what a setting does.</summary>
    private const uint ExampleSeed = 3;

    private readonly TerrainPicture _picture = new();
    private MapSettings? _shownMap;

    private static MapSettings Map
    {
        get => GameSettings.Map;
        set => GameSettings.Map = value;
    }

    public override void _Ready()
    {
        var sizes = GetNode("%MapSize");
        SettingRows.AddChoices(sizes, MapSize.All, size => size.Name, size => Map = Map with { Size = size });
        sizes.GetChild<Button>(MapSize.All.IndexOf(Map.Size)).ButtonPressed = true;

        var ground = GetNode("%Ground");
        SettingRows.AddSlider(
            ground,
            "Dirt",
            (MapSettings.LeastDirt, MapSettings.MostDirt, Step: 5),
            Map.DirtPercent,
            percent => $"{percent} %",
            percent => Map = Map with { DirtPercent = percent });
        SettingRows.AddSlider(
            ground,
            "Rocks",
            (0, MapSettings.MostRock, Step: 1),
            Map.RockPercent,
            percent => percent == 0 ? "None" : $"{percent} %",
            percent => Map = Map with { RockPercent = percent });

        var showMiniMap = GetNode<CheckBox>("%ShowMiniMap");
        showMiniMap.ButtonPressed = GameSettings.ShowMiniMap;
        showMiniMap.Toggled += isOn => GameSettings.ShowMiniMap = isOn;
    }

    // Making a map takes a moment, so at most one for every picture while a slider moves.
    public override void _Process(double delta)
    {
        if (IsVisibleInTree() && _shownMap != Map)
        {
            _shownMap = Map;
            _picture.Show(MapGenerator.Create(ExampleSeed, Map));
            GetNode<TextureRect>("%Example").Texture = _picture.Texture;
        }
    }
}

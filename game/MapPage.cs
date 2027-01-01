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
    private MapList _ownMaps = null!;

    private static MapSettings Map
    {
        get => GameSettings.Map;
        set => GameSettings.Map = value;
    }

    public override void _Ready()
    {
        var kinds = GetNode("%MapKind");
        SettingRows.AddChoices(kinds, [false, true], isOwn => isOwn ? "My maps" : "Random map", isOwn =>
        {
            GameSettings.PlaysOwnMap = isOwn;
            ShowKind();
        });
        kinds.GetChild<Button>(GameSettings.PlaysOwnMap ? 1 : 0).ButtonPressed = true;

        _ownMaps = GetNode<MapList>("%MapList");
        _ownMaps.SelectionChanged += ChooseOwnMap;
        VisibilityChanged += ShowKind;
        ShowKind();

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
        SettingRows.AddSlider(
            ground,
            "Sand",
            (0, MapSettings.MostSand, Step: 5),
            Map.SandPercent,
            percent => percent == 0 ? "None" : $"{percent} %",
            percent => Map = Map with { SandPercent = percent });
        SettingRows.AddSlider(
            ground,
            "Water",
            (0, MapSettings.MostWater, Step: 1),
            Map.WaterPercent,
            percent => percent == 0 ? "None" : $"{percent} %",
            percent => Map = Map with { WaterPercent = percent });
        SettingRows.AddSlider(
            ground,
            "Lava",
            (0, MapSettings.MostLava, Step: 1),
            Map.LavaPercent,
            percent => percent == 0 ? "None" : $"{percent} %",
            percent => Map = Map with { LavaPercent = percent });

        var showMiniMap = GetNode<CheckBox>("%ShowMiniMap");
        showMiniMap.ButtonPressed = GameSettings.ShowMiniMap;
        showMiniMap.Toggled += isOn => GameSettings.ShowMiniMap = isOn;

        var dynamicLighting = GetNode<CheckBox>("%DynamicLighting");
        dynamicLighting.ButtonPressed = GameSettings.DynamicLighting;
        dynamicLighting.Toggled += isOn => GameSettings.DynamicLighting = isOn;
    }

    private void ShowKind()
    {
        var isOwn = GameSettings.PlaysOwnMap;
        GetNode<Control>("%RandomMap").Visible = !isOwn;
        GetNode<Control>("%ExampleCard").Visible = !isOwn;
        GetNode<Control>("%OwnMapsCard").Visible = isOwn;
        if (isOwn && IsVisibleInTree())
        {
            _ownMaps.Refresh(GameSettings.OwnMap);
        }
    }

    private void ChooseOwnMap()
    {
        GameSettings.OwnMap = _ownMaps.Selected ?? GameSettings.OwnMap;
        GetNode<Label>("%OwnMapsNote").Text = _ownMaps.IsEmpty
            ? "You have no maps yet, so the maps are random. Build one in the map editor."
            : _ownMaps.Selected == null ? "Choose a map. Until then, the maps are random."
            : "Every round starts on a fresh copy of the map.";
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

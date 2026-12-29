using System;
using Godot;

namespace Liero.Game;

/// <summary>A list of all saved maps with their pictures, where one can be chosen.</summary>
public partial class MapList : ScrollContainer
{
    private static readonly Vector2I ThumbnailSize = new(224, 140);

    private readonly GridContainer _grid = new();

    public event Action? SelectionChanged;

    [Export] public int Columns { get; set; } = 3;

    public string? Selected { get; private set; }

    public bool IsEmpty => _grid.GetChildCount() == 0;

    public override void _Ready()
    {
        FollowFocus = true;
        _grid.Columns = Columns;
        HorizontalScrollMode = ScrollMode.Disabled;
        _grid.AddThemeConstantOverride("h_separation", 10);
        _grid.AddThemeConstantOverride("v_separation", 10);
        AddChild(_grid);
    }

    /// <summary>Reads the maps again, and selects one of them if it is still there.</summary>
    public void Refresh(string? selected)
    {
        foreach (var child in _grid.GetChildren())
        {
            _grid.RemoveChild(child);
            child.QueueFree();
        }

        Selected = null;
        var onlyOne = new ButtonGroup();
        foreach (var name in SavedMaps.GetNames())
        {
            var button = new Button
            {
                Text = name,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
                Icon = SavedMaps.LoadThumbnail(name, ThumbnailSize),
                IconAlignment = HorizontalAlignment.Center,
                VerticalIconAlignment = VerticalAlignment.Top,
                CustomMinimumSize = ThumbnailSize + new Vector2(24, 48),
                ToggleMode = true,
                ButtonGroup = onlyOne,
                ButtonPressed = name == selected,
            };
            button.Pressed += () => Select(name);
            _grid.AddChild(button);
            if (name == selected)
            {
                Selected = name;
            }
        }

        SelectionChanged?.Invoke();
    }

    private void Select(string name)
    {
        Selected = name;
        SelectionChanged?.Invoke();
    }
}

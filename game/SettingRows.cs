using System;
using System.Collections.Generic;
using Godot;

namespace Liero.Game;

/// <summary>The kinds of settings that several menu pages have.</summary>
public static class SettingRows
{
    /// <summary>Fills a row with one button for each choice, where only one can be down.</summary>
    public static void AddChoices<T>(Node row, IEnumerable<T> choices, Func<T, string> getName, Action<T> choose)
    {
        var onlyOne = new ButtonGroup();
        foreach (var choice in choices)
        {
            var button = new Button
            {
                Name = getName(choice),
                Text = getName(choice),
                CustomMinimumSize = new Vector2(0, 46),
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                ToggleMode = true,
                ButtonGroup = onlyOne,
            };
            button.Pressed += () => choose(choice);
            row.AddChild(button);
        }
    }

    /// <summary>Fades a setting that makes no difference with the other settings.</summary>
    public static void SetApplies(BaseButton button, bool applies)
    {
        button.Disabled = !applies;
        button.FocusMode = applies ? Control.FocusModeEnum.All : Control.FocusModeEnum.None;
        button.Modulate = new Color(1, 1, 1, applies ? 1 : 0.35f);
    }

    /// <summary>Adds a row to a grid with three columns: what it is, a slider, and what it is set to.</summary>
    public static void AddSlider(
        Node grid,
        string text,
        (int Min, int Max, int Step) range,
        int current,
        Func<int, string> describe,
        Action<int> choose)
    {
        var slider = new HSlider
        {
            Name = text.Replace(" ", ""),
            CustomMinimumSize = new Vector2(200, 36),
            MinValue = range.Min,
            MaxValue = range.Max,
            Step = range.Step,
            Value = current,
        };
        var value = new Label { Text = describe(current), CustomMinimumSize = new Vector2(110, 0) };
        slider.ValueChanged += number =>
        {
            value.Text = describe((int)number);
            choose((int)number);
        };

        grid.AddChild(new Label { Text = text });
        grid.AddChild(slider);
        grid.AddChild(value);
    }
}

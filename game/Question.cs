using System;
using Godot;

namespace Liero.Game;

/// <summary>A question on top of everything else, with a button for each answer.</summary>
public partial class Question : Control
{
    private Label _text = null!;
    private Container _answers = null!;

    public event Action? Closed;

    public override void _Ready()
    {
        _text = GetNode<Label>("%Text");
        _answers = GetNode<Container>("%Answers");
    }

    /// <summary>The first answer gets the focus. An answer without an action only closes the question.</summary>
    public void Ask(string text, params (string Text, Action? Choose)[] answers)
    {
        foreach (var child in _answers.GetChildren())
        {
            _answers.RemoveChild(child);
            child.QueueFree();
        }

        _text.Text = text;
        foreach (var answer in answers)
        {
            var button = new Button { Text = answer.Text, CustomMinimumSize = new Vector2(170, 50) };
            button.Pressed += () =>
            {
                Close();
                answer.Choose?.Invoke();
            };
            _answers.AddChild(button);
        }

        Show();
        _answers.GetChild<Button>(0).GrabFocus();
    }

    public void Close()
    {
        Hide();
        Closed?.Invoke();
    }
}

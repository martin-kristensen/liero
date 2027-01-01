using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Counts "3", "2", "1" before a round, and says "Start" when it begins. Nothing moves until then.</summary>
public partial class Countdown : SeeThrough
{
    private const int From = 3;
    private const int TicksPerNumber = World.TicksPerSecond;
    private const int TicksOfStart = 45;

    /// <summary>It is longer than the numbers, and must not hide the characters when they can move.</summary>
    private const float SizeOfStart = 0.6f;

    // Each text lands on the screen: it starts big and shrinks to its size.
    private const float FirstSize = 1.8f;
    private const int TicksToLand = 10;
    private const int TicksToFade = 12;

    private Label _text = null!;
    private int _ticks;

    /// <summary>Whether the round has to wait.</summary>
    public bool IsCounting => Visible && _ticks < From * TicksPerNumber;

    public override void _Ready()
    {
        base._Ready();
        _text = GetNode<Label>("Text");
    }

    public void Begin()
    {
        _ticks = 0;
        Show();
        ShowTick();
    }

    /// <summary>Call this 60 times a second, also after the round has begun.</summary>
    public void Step()
    {
        if (!Visible)
        {
            return;
        }

        _ticks++;
        if (_ticks < From * TicksPerNumber + TicksOfStart)
        {
            ShowTick();
        }
        else
        {
            Hide();
        }
    }

    private void ShowTick()
    {
        var isCounting = IsCounting;
        _text.Text = isCounting ? $"{From - _ticks / TicksPerNumber}" : "Start";

        var shown = isCounting ? _ticks % TicksPerNumber : _ticks - From * TicksPerNumber;
        var left = (isCounting ? TicksPerNumber : TicksOfStart) - shown;
        var landed = Mathf.Min(1, (float)shown / TicksToLand);
        _text.PivotOffset = _text.Size / 2;
        _text.Scale = Vector2.One * Mathf.Lerp(FirstSize, 1, Mathf.Ease(landed, 0.4f)) * (isCounting ? 1 : SizeOfStart);
        Fade = Mathf.Min(landed * 2, Mathf.Min(1, (float)left / TicksToFade));
    }
}

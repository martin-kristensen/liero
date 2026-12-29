using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>A small picture of a power-up with one mark per level. It lights up when the level changes.</summary>
public partial class PowerUpBadge : Control
{
    private const float IconSize = 22;
    private const float FlashSeconds = 1.5f;

    private static readonly Vector2 MarkSize = new(9, 4);
    private const float MarkSpacing = 12;

    private static readonly Color StartColor = new(1, 1, 1, 0.5f);
    private static readonly Color BetterColor = new(1f, 0.88f, 0.3f);
    private static readonly Color EmptyColor = new(1, 1, 1, 0.18f);
    private static readonly Color GainedColor = new(0.62f, 0.34f, 0.95f);
    private static readonly Color LostColor = new(0.9f, 0.15f, 0.12f);

    private readonly Texture2D _icon;
    private int _level = 1;
    private Color _flash;

    public PowerUpBadge(PowerUp powerUp)
    {
        Name = powerUp.Name.Replace(" ", "");
        _icon = GD.Load<Texture2D>($"res://power_ups/{powerUp.Name.ToLowerInvariant().Replace(' ', '_')}.svg");
        CustomMinimumSize = new Vector2(44, 34);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public void ShowLevel(int level)
    {
        if (level == _level)
        {
            return;
        }

        _flash = level > _level ? GainedColor : LostColor;
        _level = level;
        QueueRedraw();
    }

    /// <summary>Back to the first level without lighting up, for a new round.</summary>
    public void Reset()
    {
        _level = 1;
        _flash = Colors.Transparent;
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (_flash.A > 0)
        {
            _flash.A = Mathf.MoveToward(_flash.A, 0, (float)delta / FlashSeconds);
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), _flash);

        var color = _level > 1 ? BetterColor : StartColor;
        var middle = Size.X / 2;
        DrawTextureRect(_icon, new Rect2(middle - IconSize / 2, 2, IconSize, IconSize), tile: false, color);

        for (var level = 1; level <= PowerUp.MaxLevel; level++)
        {
            var left = middle + (level - (PowerUp.MaxLevel + 1) / 2f) * MarkSpacing - MarkSize.X / 2;
            DrawRect(new Rect2(new Vector2(left, 27), MarkSize), level <= _level ? color : EmptyColor);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Liero.Game;

/// <summary>
/// Decides where the arrows and the shoulder buttons lead in all menus. Godot goes to whatever is closest on the screen,
/// which jumps between rows. Here left and right stay in the row or go across to the panel beside it, and up and down
/// go one row at a time.
/// </summary>
public partial class MenuMoves : Node
{
    /// <summary>Two controls are in the same row when this much of the lower one is beside the other.</summary>
    private const float SameRow = 0.3f;

    // A number changes faster while the button is held.
    private const double FirstRepeat = 0.4;
    private const double Repeat = 0.06;

    private static readonly Color ActiveColor = new(1, 0.75f, 0.3f);

    private static readonly (string Action, Side Side)[] Arrows =
        [("ui_left", Side.Left), ("ui_up", Side.Top), ("ui_right", Side.Right), ("ui_down", Side.Bottom)];

    private (Control From, Control To, Side Side)? _next;
    private (Control From, Control To, Side Side)? _last;
    private Panel? _frame;
    private double _untilRepeat;
    private static ulong _lastActive = ulong.MaxValue;
    private ulong _lastStickMove = ulong.MaxValue;

    /// <summary>Whether a slider is active, or was so until this frame. Then the button that goes back only lets go of it.</summary>
    public static bool IsTakingInput => _lastActive != ulong.MaxValue && Engine.GetProcessFrames() - _lastActive <= 1;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        GetViewport().GuiFocusChanged += Remember;
    }

    /// <summary>Gives the focus to the first choice on a page, or to its back button if there is nothing to choose.</summary>
    public static void FocusFirst(Control page, Button back) =>
        (FindControls(page).FirstOrDefault(control => PanelOf(control) != null && control is not LineEdit) ?? back).GrabFocus();

    /// <summary>Where an arrow leads, or null if there is nothing that way.</summary>
    public static Control? Find(Control from, Side side)
    {
        var others = FindControls(from.GetTree().Root).Where(other => other != from).ToList();
        return side is Side.Left or Side.Right
            ? FindInRow(from, side, others) ?? (PanelOf(from) == null ? null : FindAcross(from, side, others))
            : FindInNextRow(from, side, others);
    }

    public override void _Input(InputEvent input)
    {
        if (FocusOwner is not { } from)
        {
            return;
        }

        if (input is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.LeftShoulder or JoyButton.RightShoulder } shoulder)
        {
            var side = shoulder.ButtonIndex == JoyButton.LeftShoulder ? Side.Left : Side.Right;
            var others = FindControls(GetTree().Root).Where(other => other != from).ToList();
            FindAcross(from, side, others)?.GrabFocus();
            GetViewport().SetInputAsHandled();
        }
        else if (ValueOf(from) != null)
        {
            UseValue(from, input);
        }
        else
        {
            PrepareMove(from, input);
        }
    }

    /// <summary>Godot makes the move, since it also knows how to repeat it while a stick is held.</summary>
    private void PrepareMove(Control from, InputEvent input)
    {
        foreach (var (action, side) in Arrows)
        {
            if (input.IsActionPressed(action, allowEcho: true))
            {
                var to = FindTarget(from, side);
                from.SetFocusNeighbor(side, from.GetPathTo(to));
                _next = (from, to, side);
            }
        }
    }

    /// <summary>A slider or a number only changes after it has been accepted, so nobody changes it on the way past.</summary>
    private void UseValue(Control from, InputEvent input)
    {
        if (input.IsActionPressed("ui_accept"))
        {
            SetActive(_frame == null ? from : null);
            GetViewport().SetInputAsHandled();
        }
        else if (_frame != null && input.IsActionPressed("ui_cancel"))
        {
            SetActive(null);
            GetViewport().SetInputAsHandled();
        }
        else if (Arrows.Any(arrow => input.IsActionPressed(arrow.Action, allowEcho: true)))
        {
            // All arrows are taken here, or the slider would change by itself.
            GetViewport().SetInputAsHandled();
            if (_frame == null)
            {
                MoveAway(from, input);
            }
        }
    }

    private void MoveAway(Control from, InputEvent input)
    {
        // A stick sends many events while it is held, but it only goes one step.
        var isNew = input is not InputEventJoypadMotion || _lastStickMove != Engine.GetProcessFrames();
        foreach (var (action, side) in Arrows)
        {
            if (isNew && input.IsActionPressed(action, allowEcho: true) && (input.IsEcho() || Input.IsActionJustPressed(action)))
            {
                _lastStickMove = Engine.GetProcessFrames();
                var to = FindTarget(from, side);
                _next = (from, to, side);
                to.GrabFocus();
                return;
            }
        }
    }

    public override void _Process(double delta)
    {
        if (_frame == null)
        {
            return;
        }

        _lastActive = Engine.GetProcessFrames();
        if (FocusOwner is not { } owner || ValueOf(owner) is not { } value)
        {
            SetActive(null);
            return;
        }

        var way = Math.Sign(Input.GetAxis("ui_left", "ui_right"));
        _untilRepeat -= delta;
        var isNew = Input.IsActionJustPressed("ui_left") || Input.IsActionJustPressed("ui_right");
        if (way != 0 && (isNew || _untilRepeat <= 0))
        {
            value.Value += way * value.Step;
            _untilRepeat = isNew ? FirstRepeat : Repeat;
        }
    }

    /// <summary>Lets left and right change a slider or a number, and shows a frame around it. Null lets go of it.</summary>
    private void SetActive(Control? control)
    {
        if (IsInstanceValid(_frame))
        {
            _frame!.QueueFree();
        }

        _frame = null;
        if (control == null)
        {
            return;
        }

        _frame = new Panel { ShowBehindParent = true, MouseFilter = Control.MouseFilterEnum.Ignore };
        var box = new StyleBoxFlat { BgColor = new Color(ActiveColor, 0.25f), BorderColor = ActiveColor };
        box.SetBorderWidthAll(3);
        box.SetCornerRadiusAll(8);
        box.SetExpandMarginAll(6);
        _frame.AddThemeStyleboxOverride("panel", box);
        control.AddChild(_frame);
        _frame.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _lastActive = Engine.GetProcessFrames();
    }

    /// <summary>What left and right change: a slider, or a number that can also be typed. Null for anything else.</summary>
    private static Godot.Range? ValueOf(Control control) => control as Slider ?? (Godot.Range?)(control.GetParent() as SpinBox);

    private Control FindTarget(Control from, Side side) => FindWayBack(from, side) ?? Find(from, side) ?? from;

    /// <summary>
    /// The control that the arrows move away from. Null while a match is played, while somebody types, in the map editor,
    /// which is made for a mouse, and in a long text, where the arrows scroll.
    /// </summary>
    private Control? FocusOwner =>
        GetTree().CurrentScene is not MapEditor
        && GetViewport().GuiGetFocusOwner() is { } owner
        && owner.IsVisibleInTree()
        && owner is not RichTextLabel
        && !(owner is LineEdit text && text.IsEditing())
            ? owner
            : null;

    private void Remember(Control focused)
    {
        if (_frame != null)
        {
            SetActive(null);
        }

        _last = _next is { } move && move.To == focused && move.From != focused ? move : null;
        _next = null;
    }

    /// <summary>Going back the way it came leads to where it came from, also when something else is closer.</summary>
    private Control? FindWayBack(Control from, Side side) =>
        _last is { } last
        && last.To == from
        && (Side)(((int)last.Side + 2) % 4) == side
        && IsInstanceValid(last.From)
        && CanFocus(last.From)
            ? last.From
            : null;

    private static Control? FindInRow(Control from, Side side, IEnumerable<Control> others) =>
        others
            .Where(other => PanelOf(other) == PanelOf(from) && AreInSameRow(from, other) && IsBeyond(from, other, side))
            .MinBy(other => Math.Abs(MiddleOf(other).X - MiddleOf(from).X));

    /// <summary>The control at the same height in the closest panel to the left or right.</summary>
    private static Control? FindAcross(Control from, Side side, IReadOnlyCollection<Control> others)
    {
        var start = PanelOf(from) ?? from;
        var choices = others
            .Where(other => PanelOf(other) is { } panel && panel != start && IsBeyond(start, panel, side))
            .Where(other => start == from || Overlap(start, PanelOf(other)!, axis: 0) <= 0)
            .ToList();
        if (choices.Count == 0)
        {
            return null;
        }

        var closest = choices.Min(other => Gap(start, PanelOf(other)!, axis: 0));
        return choices
            .Where(other => Gap(start, PanelOf(other)!, axis: 0) < closest + 1)
            .OrderBy(other => Math.Abs(MiddleOf(other).Y - MiddleOf(from).Y))
            .ThenBy(other => Math.Abs(MiddleOf(other).X - MiddleOf(from).X))
            .First();
    }

    private static Control? FindInNextRow(Control from, Side side, IEnumerable<Control> others)
    {
        var beyond = others.Where(other => IsBeyond(from, other, side) && !AreInSameRow(from, other)).ToList();
        if (PanelOf(from) is { } panel)
        {
            // First the rest of its own panel, then what is straight above or below the panel.
            var inside = beyond.Where(other => PanelOf(other) == panel).ToList();
            var straight = beyond.Where(other => Overlap(panel, PanelOf(other) ?? other, axis: 0) > 0).ToList();
            beyond = inside.Count > 0 ? inside : straight.Count > 0 ? straight : beyond;
        }

        var first = beyond.MinBy(other => Math.Abs(MiddleOf(other).Y - MiddleOf(from).Y));
        return beyond
            .Where(other => other == first || AreInSameRow(first!, other))
            .OrderBy(other => DistanceTo(other, MiddleOf(from).X))
            .ThenBy(other => Math.Abs(MiddleOf(other).X - MiddleOf(from).X))
            .FirstOrDefault();
    }

    /// <summary>All controls that can be chosen now, in the order they have in the scene.</summary>
    private static IEnumerable<Control> FindControls(Node parent)
    {
        foreach (var child in parent.GetChildren(includeInternal: true))
        {
            if (child is Control control && CanFocus(control))
            {
                yield return control;
            }

            foreach (var inside in FindControls(child))
            {
                yield return inside;
            }
        }
    }

    private static bool CanFocus(Control control) =>
        control.IsVisibleInTree()
        && control.GetFocusModeWithOverride() == Control.FocusModeEnum.All
        && control is not BaseButton { Disabled: true };

    private static PanelContainer? PanelOf(Control control)
    {
        for (var parent = control.GetParent(); parent != null; parent = parent.GetParent())
        {
            if (parent is PanelContainer panel)
            {
                return panel;
            }
        }

        return null;
    }

    private static bool AreInSameRow(Control one, Control other) =>
        Overlap(one, other, axis: 1) > SameRow * Math.Min(one.Size.Y, other.Size.Y);

    private static bool IsBeyond(Control from, Control other, Side side)
    {
        var way = MiddleOf(other) - MiddleOf(from);
        return side switch
        {
            Side.Left => way.X < 0,
            Side.Right => way.X > 0,
            Side.Top => way.Y < 0,
            _ => way.Y > 0,
        };
    }

    private static Vector2 MiddleOf(Control control) => control.GetGlobalRect().GetCenter();

    /// <summary>How much they have beside each other, or less than 0 if there is a gap between them.</summary>
    private static float Overlap(Control one, Control other, int axis)
    {
        var (a, b) = (one.GetGlobalRect(), other.GetGlobalRect());
        return Math.Min(a.End[axis], b.End[axis]) - Math.Max(a.Position[axis], b.Position[axis]);
    }

    private static float Gap(Control one, Control other, int axis) => Math.Max(0, -Overlap(one, other, axis));

    private static float DistanceTo(Control control, float x)
    {
        var place = control.GetGlobalRect();
        return Math.Max(0, Math.Max(place.Position.X - x, x - place.End.X));
    }
}

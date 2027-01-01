using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>
/// What is shown when a round is over, before the winner screen: first how the last shot ends, and then the last seconds
/// of the round again and again, until someone presses fire or jump.
/// </summary>
public partial class InstantReplay : Control
{
    private const int ReplayTicks = 10 * World.TicksPerSecond;

    /// <summary>How long it stays on the last moment, both after the round itself and after each replay.</summary>
    private const int StillTicks = 90;

    private const int SlowTicksBeforeEnd = 45;
    private const int SlowTicksAfterEnd = 15;
    private const int SlowMotion = 3;

    /// <summary>The players are still pressing buttons when the replay starts.</summary>
    private const double SecondsBeforeSkip = 1;

    private Recording _recording = null!;
    private WorldView _view = null!;
    private IReadOnlyList<PlayerControls> _controls = [];
    private World _world = null!;

    /// <summary>The world for the next replay. It is made in the background, since that means playing the whole round.</summary>
    private Task<World>? _next;

    private int _ticksStill;
    private double _secondsShown;
    private PlayerInput _held;

    /// <summary>Time for the winner screen.</summary>
    public event Action? Finished;

    public bool IsOn { get; private set; }

    /// <summary>The physics runs slower in slow motion, so what must keep its speed has to do more each time.</summary>
    public int Slowness { get; private set; } = 1;

    public void Start(Recording recording, WorldView view, IReadOnlyList<PlayerControls> controls)
    {
        IsOn = true;
        _recording = recording;
        _view = view;
        _controls = controls;
        _world = recording.World;
        _ticksStill = 0;
        if (GameSettings.InstantReplay)
        {
            PrepareNext();
        }
    }

    /// <summary>Call this 60 times a second, or less often in slow motion.</summary>
    public void Step()
    {
        if (Visible && WantsToGoOn())
        {
            Stop();
            _view.Rewind(_recording.World);
            Finished?.Invoke();
            return;
        }

        _recording.PlayTick(_world);
        _view.Show(_world);
        if (_world.Winner != null)
        {
            _ticksStill++;
        }

        SetSlowness(Visible && IsNearEnd() ? SlowMotion : 1);
        if (_ticksStill < StillTicks)
        {
            return;
        }

        if (_next == null)
        {
            Stop();
            Finished?.Invoke();
        }
        else if (_next.IsCompleted)
        {
            StartReplay(_next.Result);
        }
    }

    public void Stop()
    {
        IsOn = false;
        _next = null;
        Hide();
        SetSlowness(1);
    }

    public override void _ExitTree() => SetSlowness(1);

    private void StartReplay(World world)
    {
        if (!Visible)
        {
            _secondsShown = 0;
            Show();
        }

        _world = world;
        _ticksStill = 0;
        _view.Rewind(world);
        PrepareNext();
    }

    private void PrepareNext()
    {
        var recording = _recording;
        _next = Task.Run(() => recording.PlayUntil(Math.Max(0, recording.Length - ReplayTicks)));
    }

    private bool IsNearEnd() =>
        _world.Tick >= _recording.Length - SlowTicksBeforeEnd && _ticksStill < SlowTicksAfterEnd;

    private bool WantsToGoOn()
    {
        _secondsShown += (double)Slowness / World.TicksPerSecond;
        var held = _controls.Aggregate(PlayerInput.None, (all, controls) => all | controls.Read());
        var pressed = held & ~_held & (PlayerInput.Fire | PlayerInput.Jump);
        _held = held;
        return _secondsShown > SecondsBeforeSkip
            && (pressed != PlayerInput.None || Input.IsActionJustPressed("ui_accept"));
    }

    /// <summary>With fewer ticks per second as well, things still glide between them.</summary>
    private void SetSlowness(int slowness)
    {
        if (slowness != Slowness)
        {
            Slowness = slowness;
            Engine.TimeScale = 1.0 / slowness;
            Engine.PhysicsTicksPerSecond = World.TicksPerSecond / slowness;
        }
    }
}

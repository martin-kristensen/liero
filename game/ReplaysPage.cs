using System.Globalization;
using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>The menu page with the saved replays, where they can be watched and deleted.</summary>
public partial class ReplaysPage : Control
{
    private Control _content = null!;
    private Container _list = null!;
    private Label _note = null!;
    private Button _back = null!;
    private Question _question = null!;

    /// <summary>Whether the button that goes back only closes the question.</summary>
    public bool IsTakingInput => _question.Visible;

    public override void _Ready()
    {
        _content = GetNode<Control>("Center");
        _list = GetNode<Container>("%List");
        _note = GetNode<Label>("%Note");
        _back = GetNode<Button>("%Back");
        _question = GetNode<Question>("Question");
        _question.Closed += () =>
        {
            _content.Show();
            FocusFirst();
        };
        VisibilityChanged += () =>
        {
            if (Visible)
            {
                ShowReplays();
            }
        };
    }

    public override void _Process(double delta)
    {
        if (IsTakingInput && (Input.IsActionJustPressed("pause") || Input.IsActionJustPressed("ui_cancel")))
        {
            _question.Close();
        }
    }

    private void FocusFirst() => MenuMoves.FocusFirst(this, _back);

    private void ShowReplays()
    {
        foreach (var child in _list.GetChildren())
        {
            _list.RemoveChild(child);
            child.QueueFree();
        }

        var replays = SavedReplays.GetAll();
        foreach (var (name, replay) in replays)
        {
            _list.AddChild(CreateRow(name, replay));
        }

        _note.Text = replays.Count == 0
            ? "You have no replays yet. When a round is over, you can save it on the screen with the winner."
            : "";
        _note.Visible = replays.Count == 0;
    }

    private HBoxContainer CreateRow(string name, SavedReplay replay)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);

        var texts = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        texts.AddThemeConstantOverride("separation", 0);
        row.AddChild(texts);

        var players = new HBoxContainer();
        players.AddThemeConstantOverride("separation", 16);
        texts.AddChild(players);
        for (var player = 0; player < replay.Players.Length; player++)
        {
            players.AddChild(new Label
            {
                Text = replay.Players[player].ToSettings().Name,
                Modulate = replay.ColorOf(player).Lightened(0.4f),
            });
        }

        var isOther = replay.IsFromOtherVersion;
        var details = new Label { Modulate = new Color(1, 1, 1, 0.65f) };
        details.AddThemeFontSizeOverride("font_size", 16);
        details.Text = string.Join("  ·  ",
        [
            replay.Date.ToString("d MMMM yyyy, HH:mm", CultureInfo.InvariantCulture),
            isOther ? "From an older version" : $"{replay.WinnerName} won",
            NameOf(replay.Rules.Mode),
            TimeText.Of(replay.Ticks),
        ]);
        texts.AddChild(details);

        var watch = new Button { Name = "Watch", Text = "Watch", CustomMinimumSize = new Vector2(110, 46), Disabled = isOther };
        watch.Pressed += () => Watch(replay);
        row.AddChild(watch);

        var delete = new Button { Name = "Delete", Text = "Delete", CustomMinimumSize = new Vector2(110, 46) };
        delete.Pressed += () => AskToDelete(name);
        row.AddChild(delete);
        return row;
    }

    private static string NameOf(GameMode mode) => mode switch
    {
        GameMode.GunGame => "Gun game",
        GameMode.CaptureTheFlag => "Capture the flag",
        _ => "Normal",
    };

    private void Watch(SavedReplay replay)
    {
        if (!ReplayScreen.Open(GetTree(), replay))
        {
            Ask("This replay does not work with this version of the game.", ("OK", null));
        }
    }

    private void AskToDelete(string name) => Ask("Delete this replay?", ("Keep it", null), ("Delete", () =>
    {
        if (SavedReplays.Delete(name))
        {
            ShowReplays();
            FocusFirst();
        }
        else
        {
            Ask("The replay could not be deleted.", ("OK", null));
        }
    }));

    /// <summary>The page is hidden meanwhile, so the arrows stay with the answers.</summary>
    private void Ask(string text, params (string Text, System.Action? Choose)[] answers)
    {
        _content.Hide();
        _question.Ask(text, answers);
    }
}

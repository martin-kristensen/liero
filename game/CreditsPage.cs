using System.Linq;
using System.Text;
using Godot;
using Godot.Collections;

namespace Liero.Game;

/// <summary>
/// The menu page that names those whose work is in the game. It also has the licences of Godot and .NET, which ask to
/// come along with every copy. Keep the names the same as in sounds/CREDITS.md and music/CREDITS.md.
/// </summary>
public partial class CreditsPage : Control
{
    private const float ScrollSpeed = 900;

    private RichTextLabel _licenses = null!;
    private Button _showLicenses = null!;

    public override void _Ready()
    {
        _licenses = GetNode<RichTextLabel>("%Licenses");
        _licenses.GuiInput += KeepScrolling;
        _showLicenses = GetNode<Button>("%ShowLicenses");
        _showLicenses.Toggled += ShowLicenses;
        VisibilityChanged += () => _showLicenses.ButtonPressed = false;
    }

    public override void _Process(double delta)
    {
        if (_licenses.HasFocus())
        {
            _licenses.GetVScrollBar().Value += Input.GetAxis("ui_up", "ui_down") * ScrollSpeed * delta;
        }
    }

    /// <summary>Up and down scroll the text while they are held, instead of going to the next button.</summary>
    private void KeepScrolling(InputEvent input)
    {
        if (input.IsAction("ui_up") || input.IsAction("ui_down"))
        {
            _licenses.AcceptEvent();
        }
    }

    private void ShowLicenses(bool isShown)
    {
        // It is long, so it is only made for those who want to read it.
        if (isShown && _licenses.Text == "")
        {
            _licenses.Text = CreateText();
        }

        GetNode<Control>("%Names").Visible = !isShown;
        GetNode<Control>("%LicenseCard").Visible = isShown;
        _showLicenses.Text = isShown ? "Names" : "Licenses";
        if (isShown)
        {
            _licenses.ScrollToLine(0);
            _licenses.GrabFocus();
        }
    }

    private static string CreateText()
    {
        var text = new StringBuilder();
        text.AppendLine("GODOT ENGINE").AppendLine().AppendLine(Engine.GetLicenseText());
        text.AppendLine("PARTS OF GODOT ENGINE").AppendLine();
        foreach (var component in Engine.GetCopyrightInfo())
        {
            text.AppendLine(component["name"].AsString());
            foreach (var part in component["parts"].AsGodotArray<Dictionary>())
            {
                var owners = part["copyright"].AsStringArray().Select(owner => $"(c) {owner}");
                text.AppendLine($"    {string.Join(", ", owners)}. {part["license"].AsString()}");
            }
        }

        foreach (var (name, license) in Engine.GetLicenseInfo())
        {
            text.AppendLine().AppendLine(name.AsString()).AppendLine().AppendLine(license.AsString());
        }

        text.AppendLine().AppendLine(".NET").AppendLine();
        text.AppendLine(FileAccess.GetFileAsString("res://licenses/dotnet.txt"));
        text.AppendLine(FileAccess.GetFileAsString("res://licenses/dotnet_parts.txt"));
        return text.ToString();
    }
}

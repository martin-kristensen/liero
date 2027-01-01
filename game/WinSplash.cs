using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>Shown when a round is over: the winner, and what all players did during the round.</summary>
public partial class WinSplash : Control
{
    private const float FadeIn = 0.4f;

    /// <summary>The players are still pressing buttons when it opens, so its own buttons wait a little.</summary>
    private const float ButtonsLocked = 0.8f;

    private const float HopSeconds = 0.8f;
    private const float HopHeight = 0.35f;

    private const float SpaceForOne = 1.7f;
    private const float FloorHeight = 1.45f;

    private static readonly Color Gold = new(1, 0.75f, 0.3f);
    private static readonly Color Faded = new(1, 1, 1, 0.6f);

    /// <summary>For two, three and four players, so they all fit.</summary>
    private static readonly int[] CellWidths = [190, 165, 145];

    private int _cellWidth;
    private Button _newRound = null!;
    private Button _mainMenu = null!;
    private Button _saveReplay = null!;
    private bool _isSaved;
    private GridContainer _table = null!;
    private Node3D _stage = null!;
    private readonly List<PosingWorm> _winners = [];
    private Camera3D _camera = null!;
    private Tween? _opening;
    private double _time;

    public event Action? NewRoundWanted;

    /// <summary>Returns false if it could not be saved.</summary>
    public Func<bool>? SaveReplay { get; set; }

    private static bool IsGuest => Network.Instance.Side is { IsHost: false };

    public override void _Ready()
    {
        _table = GetNode<GridContainer>("%Table");
        _newRound = GetNode<Button>("%NewRound");
        _newRound.Pressed += () => NewRoundWanted?.Invoke();
        _saveReplay = GetNode<Button>("%SaveReplay");
        _saveReplay.Pressed += Save;
        _mainMenu = GetNode<Button>("%MainMenu");
        _mainMenu.Text = WayBack.Text;
        _mainMenu.Pressed += () => WayBack.Go(GetTree());
        if (IsGuest)
        {
            _newRound.Text = "The host starts the next round";
        }
        _stage = CreateStage();
    }

    public override void _Process(double delta)
    {
        if (!Visible)
        {
            return;
        }

        _time += delta;
        for (var i = 0; i < _winners.Count; i++)
        {
            // Teammates hop one after the other.
            var hop = Math.Abs(Math.Sin((_time / HopSeconds + (double)i / _winners.Count) * Math.PI));
            _winners[i].Position = new Vector3(0, FloorOf(i) + HopHeight * (float)hop, 0);
        }

        // Also after the pause menu, which takes the focus.
        if (!_newRound.Disabled && GetViewport().GuiGetFocusOwner() == null)
        {
            _newRound.GrabFocus();
        }
    }

    public void Open(World world, IReadOnlyList<PlayerSettings> players, IReadOnlyDictionary<Weapon, Texture2D> pictures)
    {
        var winner = Enumerable.Range(0, world.Worms.Count).First(player => world.Worms[player] == world.Winner);
        var color = players[winner].Color;
        var title = GetNode<Label>("%Title");
        title.Text = GameSettings.HasTeams
            ? $"{GameSettings.TeamName(players[winner].TeamIndex)} wins!"
            : $"{players[winner].Name} wins!";
        title.Modulate = color.Lightened(0.4f);
        GetNode<Label>("%Time").Text = $"The round took {TimeText.Of(world.Tick)}";

        ShowWinners([.. world.Worms.Zip(players).Where(pair => pair.First.Team == world.Winner!.Team)]);
        ShowTable(world, players, pictures);

        _isSaved = false;
        _saveReplay.Text = "Save replay";
        SetLocked(true);
        Modulate = Colors.Transparent;
        Start(color);
        _opening = CreateTween();
        _opening.TweenProperty(this, "modulate", Colors.White, FadeIn);
        _opening.TweenInterval(ButtonsLocked);
        _opening.TweenCallback(Callable.From(() => SetLocked(false)));
    }

    public void Close()
    {
        _opening?.Kill();
        Hide();
    }

    private void Start(Color color)
    {
        _time = 0;
        Show();
        foreach (var (confetti, itsColor) in new[] { ("%Confetti1", color), ("%Confetti2", Gold) })
        {
            var node = GetNode<CpuParticles2D>(confetti);
            node.Position = new Vector2(Size.X / 2, -20);
            node.EmissionRectExtents = new Vector2(Size.X / 2, 1);
            node.Color = itsColor;
            node.Restart();
        }
    }

    private void SetLocked(bool isLocked)
    {
        _newRound.Disabled = isLocked || IsGuest;
        _saveReplay.Disabled = isLocked || _isSaved;
        _mainMenu.Disabled = isLocked;
    }

    private void Save()
    {
        _isSaved = SaveReplay?.Invoke() == true;
        _saveReplay.Text = _isSaved ? "Saved" : "Could not save it";
        _saveReplay.Disabled = _isSaved;
        if (_isSaved)
        {
            (_newRound.Disabled ? _mainMenu : _newRound).GrabFocus();
        }
    }

    private Node3D CreateStage()
    {
        var picture = GetNode<SubViewport>("%Picture");
        picture.AddChild(MenuLight.Create());
        _camera = new Camera3D
        {
            Projection = Camera3D.ProjectionType.Orthogonal,
            Environment = MenuLight.CreateEnvironment(),
        };
        picture.AddChild(_camera);

        var stage = new Node3D();
        picture.AddChild(stage);
        return stage;
    }

    /// <summary>The winners hop around, each with the weapon that did the most damage.</summary>
    private void ShowWinners(IReadOnlyList<(Worm Worm, PlayerSettings Player)> winners)
    {
        _winners.ForEach(winner => winner.QueueFree());
        _winners.Clear();
        foreach (var (worm, player) in winners)
        {
            var weapon = worm.Stats.BestWeapon;
            var winner = new PosingWorm(weapon == Weapon.Shovel ? null : weapon, facesRight: true);
            _winners.Add(winner);
            _stage.AddChild(winner);
            winner.SetLooks(player);
        }

        var top = FloorOf(0);
        _camera.Size = SpaceForOne + top;
        _camera.Position = new Vector3(0.1f, 0.72f + top / 2, 10);
    }

    /// <summary>Teammates stand above each other, the first at the top.</summary>
    private float FloorOf(int winner) => (_winners.Count - 1 - winner) * FloorHeight;

    private void ShowTable(
        World world,
        IReadOnlyList<PlayerSettings> players,
        IReadOnlyDictionary<Weapon, Texture2D> pictures)
    {
        // Teammates next to each other.
        var worms = world.Worms;
        if (GameSettings.HasTeams)
        {
            var order = Enumerable.Range(0, players.Count).OrderBy(player => players[player].TeamIndex).ToList();
            worms = [.. order.Select(player => world.Worms[player])];
            players = [.. order.Select(player => players[player])];
        }

        foreach (var child in _table.GetChildren())
        {
            _table.RemoveChild(child);
            child.QueueFree();
        }

        _table.Columns = players.Count + 1;
        _cellWidth = CellWidths[players.Count - GameSettings.FewestPlayers];
        AddRow("", [.. players.Select(player => CreateText(player.Name, player.Color.Lightened(0.4f)))]);
        if (GameSettings.HasTeams && world.Mode == GameMode.Normal)
        {
            AddNumbers("Team points", worms, worm => worm.Team.Kills);
        }

        if (world.Mode == GameMode.CaptureTheFlag)
        {
            AddNumbers("Flags brought home", worms, worm => worm.FlagsCaptured);
        }

        if (world.Mode == GameMode.GunGame)
        {
            AddNumbers("Weapons done", worms, worm => worm.WeaponsFinished);
        }

        AddNumbers("Kills", worms, worm => worm.Kills);
        AddNumbers("Deaths", worms, worm => worm.Stats.Deaths, lowestIsBest: true);
        AddNumbers("Best streak", worms, worm => worm.Stats.BestStreak);
        AddNumbers("Damage dealt", worms, worm => worm.Stats.DamageDealt);
        AddNumbers("Shots that hit", worms, HitPercent, unit: " %");
        AddNumbers("Crates taken", worms, worm => worm.Stats.CratesTaken);
        AddNumbers("Dirt removed", worms, worm => worm.Stats.DirtRemoved);
        AddRow("Most used", [.. worms.Select(worm => CreateWeapon(worm.Stats.MostUsedWeapon, pictures))]);
        AddRow("Most damage", [.. worms.Select(worm => CreateWeapon(worm.Stats.BestWeapon, pictures))]);
    }

    private static int HitPercent(Worm worm) =>
        worm.Stats.Shots == 0 ? 0 : (int)Math.Round(100.0 * worm.Stats.Hits / worm.Stats.Shots);

    /// <summary>The best number is gold, unless all are the same.</summary>
    private void AddNumbers(
        string name, IReadOnlyList<Worm> worms, Func<Worm, int> number, bool lowestIsBest = false, string unit = "")
    {
        var numbers = worms.Select(number).ToList();
        var best = lowestIsBest ? numbers.Min() : numbers.Max();
        var isEven = numbers.Distinct().Count() == 1;
        AddRow(name, [.. numbers.Select(n => CreateText($"{n}{unit}", n == best && !isEven ? Gold : Colors.White))]);
    }

    private void AddRow(string name, IReadOnlyList<Control> cells)
    {
        _table.AddChild(new Label { Text = name, Modulate = Faded });
        foreach (var cell in cells)
        {
            cell.CustomMinimumSize = new Vector2(_cellWidth, 0);
            _table.AddChild(cell);
        }
    }

    private static Label CreateText(string text, Color color) =>
        new() { Text = text, Modulate = color, HorizontalAlignment = HorizontalAlignment.Center };

    private static VBoxContainer CreateWeapon(Weapon? weapon, IReadOnlyDictionary<Weapon, Texture2D> pictures)
    {
        var cell = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        cell.AddThemeConstantOverride("separation", 0);
        if (weapon != null && pictures.TryGetValue(weapon, out var picture))
        {
            cell.AddChild(new TextureRect
            {
                Texture = picture,
                CustomMinimumSize = new Vector2(0, 40),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            });
        }

        var name = CreateText(weapon?.Name ?? "None", Colors.White);
        name.AddThemeFontSizeOverride("font_size", 15);
        cell.AddChild(name);
        return cell;
    }
}

using System;
using System.Linq;
using Godot;
using Liero.Core;

namespace Liero.Game;

/// <summary>The screen where players build their own maps.</summary>
public partial class MapEditor : Control
{
    private const string NewName = "My map";

    private MapBuilder _builder = null!;

    private MapCanvas _canvas = null!;
    private Control _tools = null!;
    private Control _openPage = null!;
    private MapList _mapList = null!;
    private Question _question = null!;
    private LineEdit _name = null!;
    private Label _message = null!;
    private Tween? _messageFade;
    private Label _brushSizeText = null!;
    private Slider _brushSize = null!;
    private Button _undo = null!;
    private Button _redo = null!;

    /// <summary>The saved map that is being changed, which may be saved again without asking.</summary>
    private string? _openedName;

    public override void _Ready()
    {
        var tried = MapTrial.Finish();
        _builder = tried?.Builder ?? new MapBuilder(CreateDirt(MapSize.Small));
        _openedName = tried?.OpenedName;
        _canvas = GetNode<MapCanvas>("%Canvas");
        _canvas.Open(_builder);
        _tools = GetNode<Control>("%Tools");
        _openPage = GetNode<Control>("%OpenPage");
        _mapList = GetNode<MapList>("%MapList");
        _message = GetNode<Label>("%Message");
        _question = GetNode<Question>("%Question");
        _question.Closed += UnlockTools;

        AddBrushes();
        AddMapButtons();
        AddFileButtons(tried?.Name ?? FindFreeName());
        AddOpenPage();
        GetTree().AutoAcceptQuit = false;
        GetNode<Button>(tried == null ? "%Save" : "%TryIt").GrabFocus();

        if (MapTrial.WantsToQuit)
        {
            MapTrial.WantsToQuit = false;
            AskToSave(() => GetTree().Quit());
        }
    }

    public override void _ExitTree() => GetTree().AutoAcceptQuit = true;

    public override void _Process(double delta)
    {
        _undo.Disabled = !_builder.CanUndo;
        _redo.Disabled = !_builder.CanRedo;

        if (Input.IsActionJustPressed("ui_cancel") || Input.IsActionJustPressed("pause"))
        {
            GoBack();
        }
    }

    public override void _UnhandledKeyInput(InputEvent input)
    {
        if (IsCovered || input is not InputEventKey { Pressed: true, CtrlPressed: true } key)
        {
            return;
        }

        switch (key.Keycode)
        {
            case Key.Z when key.ShiftPressed:
            case Key.Y:
                Redo();
                break;
            case Key.Z:
                Undo();
                break;
            case Key.S:
                Save();
                break;
        }
    }

    public override void _Notification(int what)
    {
        // The window was closed with the X.
        if (what == NotificationWMCloseRequest)
        {
            _openPage.Hide();
            AskToSave(() => GetTree().Quit());
        }
    }

    private bool IsCovered => _question.Visible || _openPage.Visible;

    private static Terrain CreateDirt(MapSize size) => new(size.Width, size.Height, Cell.Dirt);

    private MapSize CurrentSize => MapSize.All.First(size => size.Width == _builder.Terrain.Width);

    private void AddBrushes()
    {
        Cell[] brushes = [Cell.Dirt, Cell.Rock, Cell.Sand, Cell.Water, Cell.Lava, Cell.Air];
        SettingRows.AddChoices(
            GetNode("%Brushes"),
            brushes,
            cell => cell == Cell.Air ? "Remove" : cell.ToString(),
            cell => _canvas.Brush = cell);
        var buttons = GetNode("%Brushes").GetChildren().Cast<Button>().ToList();
        foreach (var (button, cell) in buttons.Zip(brushes))
        {
            BrushLook.Use(button, cell);
        }

        buttons[^1].ButtonPressed = true;

        _brushSizeText = GetNode<Label>("%BrushSizeText");
        _brushSize = GetNode<Slider>("%BrushSize");
        _brushSize.MaxValue = MapCanvas.LargestBrush;
        _brushSize.ValueChanged += radius =>
        {
            _canvas.BrushRadius = (int)radius;
            ShowBrushSize();
        };
        _canvas.BrushResized += ShowBrushSize;
        ShowBrushSize();

        _undo = GetNode<Button>("%Undo");
        _undo.Pressed += Undo;
        _redo = GetNode<Button>("%Redo");
        _redo.Pressed += Redo;
    }

    private void AddMapButtons()
    {
        var sizes = GetNode<OptionButton>("%MapSize");
        foreach (var size in MapSize.All)
        {
            sizes.AddItem(size.Name);
        }

        sizes.ItemSelected += index =>
        {
            if (MapSize.All[(int)index] is var size && size != CurrentSize)
            {
                _builder.Resize(size);
            }
        };
        ShowMapSize();

        GetNode<Button>("%AllDirt").Pressed += () => _builder.Replace(CreateDirt(CurrentSize));
        GetNode<Button>("%RandomMap").Pressed += () =>
            _builder.Replace(MapGenerator.Create(GD.Randi(), GameSettings.Map with { Size = CurrentSize }));
    }

    private void AddFileButtons(string name)
    {
        _name = GetNode<LineEdit>("%NameEdit");
        _name.MaxLength = SavedMaps.LongestName;
        _name.Text = name;
        _name.TextSubmitted += _ => Save();
        GetNode<Button>("%Save").Pressed += () => Save();
        GetNode<Button>("%Open").Pressed += ShowOpenPage;
        GetNode<Button>("%TryIt").Pressed += TryMap;
        GetNode<Button>("%Back").Pressed += GoBack;
    }

    private void AddOpenPage()
    {
        var open = GetNode<Button>("%OpenSelected");
        var delete = GetNode<Button>("%DeleteSelected");
        _mapList.SelectionChanged += () =>
        {
            open.Disabled = _mapList.Selected == null;
            delete.Disabled = _mapList.Selected == null;
            GetNode<Label>("%NoMaps").Visible = _mapList.IsEmpty;
        };
        open.Pressed += () => AskToSave(() => OpenMap(_mapList.Selected!));
        delete.Pressed += () => AskToDelete(_mapList.Selected!);
        GetNode<Button>("%CloseOpenPage").Pressed += CloseOpenPage;
    }

    private void Undo()
    {
        _builder.Undo();
        ShowMapSize();
    }

    private void Redo()
    {
        _builder.Redo();
        ShowMapSize();
    }

    private void ShowBrushSize()
    {
        _brushSize.SetValueNoSignal(_canvas.BrushRadius);
        _brushSizeText.Text = $"Brush size: {2 * _canvas.BrushRadius + 1}";
    }

    private void ShowMapSize() =>
        GetNode<OptionButton>("%MapSize").Select(MapSize.All.IndexOf(CurrentSize));

    /// <summary>Saves the map, and then does something else if that went well.</summary>
    private void Save(Action? andThen = null)
    {
        var name = SavedMaps.CleanName(_name.Text);
        _name.Text = name;
        if (name.Length == 0)
        {
            ShowMessage("The map needs a name.");
            _name.GrabFocus();
        }
        else if (SavedMaps.Exists(name) && !name.Equals(_openedName, StringComparison.OrdinalIgnoreCase))
        {
            Ask($"There is already a map called \"{name}\".", ("Replace it", () => SaveAs(name, andThen)), ("Cancel", null));
        }
        else
        {
            SaveAs(name, andThen);
        }
    }

    private void SaveAs(string name, Action? andThen)
    {
        if (!SavedMaps.Save(name, _builder.Terrain))
        {
            ShowMessage("The map could not be saved.");
            return;
        }

        _openedName = name;
        _builder.MarkSaved();
        ShowMessage("Saved");
        andThen?.Invoke();
    }

    private void OpenMap(string name)
    {
        CloseOpenPage();
        if (SavedMaps.Load(name) is not { } terrain)
        {
            ShowMessage("This map could not be opened.");
            return;
        }

        _builder.Replace(terrain);
        _builder.MarkSaved();
        _openedName = name;
        _name.Text = name;
        ShowMapSize();
        ShowMessage("Opened");
    }

    /// <summary>Plays on the map as it is now, saved or not. The game comes back here afterwards.</summary>
    private void TryMap()
    {
        MapTrial.Start(new EditedMap(_builder, _name.Text, _openedName));
        GetTree().ChangeSceneToFile("res://main.tscn");
    }

    private void AskToDelete(string name) =>
        Ask($"Delete \"{name}\"? It goes to the recycle bin.", ("Keep it", null), ("Delete", () => Delete(name)));

    private void Delete(string name)
    {
        var isDeleted = SavedMaps.Delete(name);
        ShowMessage(isDeleted ? "Deleted" : "The map could not be deleted.");
        if (isDeleted && name == _openedName)
        {
            _openedName = null;
        }

        _mapList.Refresh(selected: null);
    }

    /// <summary>Asks before changes are lost. Without changes it goes straight on.</summary>
    private void AskToSave(Action andThen)
    {
        if (!_builder.HasUnsavedChanges)
        {
            andThen();
            return;
        }

        Ask(
            "This map has changes that are not saved.",
            ("Save", () =>
            {
                CloseOpenPage();
                Save(andThen);
            }),
            ("Don't save", andThen),
            ("Cancel", null));
    }

    private void GoBack()
    {
        if (_question.Visible)
        {
            _question.Close();
        }
        else if (_openPage.Visible)
        {
            CloseOpenPage();
        }
        else
        {
            AskToSave(() => GetTree().ChangeSceneToFile("res://menu.tscn"));
        }
    }

    private void ShowOpenPage()
    {
        LockTools();
        _openPage.Show();
        _mapList.Refresh(_openedName);
        GetNode<Button>("%CloseOpenPage").GrabFocus();
    }

    private void CloseOpenPage()
    {
        _openPage.Hide();
        UnlockTools();
    }

    private void Ask(string text, params (string Text, Action? Choose)[] answers)
    {
        LockTools();
        _openPage.FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Disabled;
        _question.Ask(text, answers);
    }

    /// <summary>So the arrow keys cannot reach what is behind a question or the list of maps.</summary>
    private void LockTools()
    {
        _builder.EndStroke();
        _tools.FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Disabled;
    }

    private void UnlockTools()
    {
        _openPage.FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Inherited;
        if (_openPage.Visible)
        {
            GetNode<Button>("%CloseOpenPage").GrabFocus();
            return;
        }

        _tools.FocusBehaviorRecursive = FocusBehaviorRecursiveEnum.Inherited;
        GetNode<Button>("%Save").GrabFocus();
    }

    /// <summary>A short message that fades away by itself.</summary>
    private void ShowMessage(string text)
    {
        _message.Text = text;
        _message.Modulate = Colors.White;
        _messageFade?.Kill();
        _messageFade = _message.CreateTween();
        _messageFade.TweenInterval(2);
        _messageFade.TweenProperty(_message, "modulate:a", 0f, 0.5f);
    }

    private static string FindFreeName()
    {
        var number = 1;
        while (SavedMaps.Exists(NameWith(number)))
        {
            number++;
        }

        return NameWith(number);

        static string NameWith(int number) => number == 1 ? NewName : $"{NewName} {number}";
    }
}

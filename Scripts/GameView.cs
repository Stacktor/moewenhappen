using Godot;
using Moewenhappen.Core;
using Moewenhappen.Data;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Moewenhappen;

public partial class GameView : Control
{
    [ExportGroup("Arbeitsflächen / Positionen")]
    [Export] public float TargetStartX { get; set; } = 337;
    [Export] public float TargetAreaWidth { get; set; } = 1150;
    [Export] public Vector2 SourceStart { get; set; } = new(341, 609);
    [Export] public float SourceSpacing { get; set; } = 295;
    private GameRules _rules = null!;
    private GameSession _game = null!;
    private SaveStore _store = null!;
    private readonly List<Hit> _hits = [];
    private readonly List<(string Text, double Until)> _toasts = [];
    private readonly List<(Vector2 Position, string Text, double Born)> _sparks = [];
    private readonly List<(int Id, Vector2 From, Vector2 To, double Born, bool Returning)> _flights = [];
    private readonly Dictionary<int, Rect2> _sources = [];
    private readonly Dictionary<int, Rect2> _targets = [];
    private readonly Dictionary<int, Rect2> _actions = [];
    private string _overlay = "";
    private bool _focused = true, _dirty, _resultDismissed, _leftDown;
    private int _held = -1, _working = -1;
    private bool _carryClick, _pressedWithCarry;
    private Vector2 _pressPosition, _mouse, _workStart;
    private double _time, _saveAge;
    private string _shopTab = "cursor";
    private ColorPickerButton _picker = null!;
    private SynthAudio _audio = null!;
    private bool _qa;
    private Font _font = null!, _heading = null!;
    private record Hit(Rect2 Rect, Action Action, bool Enabled = true);
    private ShiftState Shift => _game.State.Shift!;
    private bool Paused => !_focused || _overlay != "" || Shift.Finished;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        _qa = OS.GetCmdlineUserArgs().Any(a => a is "--integration" or "--gallery");
        _font = new SystemFont { FontNames = ["Segoe UI", "Arial"], Antialiasing = TextServer.FontAntialiasing.Gray };
        _heading = new SystemFont { FontNames = ["Georgia", "Cambria"], Antialiasing = TextServer.FontAntialiasing.Gray };
        _rules = GD.Load<GameRules>("res://Data/Rules.tres");
        _store = new SaveStore(ProjectSettings.GlobalizePath(_qa ? "user://qa/save.json" : "user://save.json"));
        _game = new GameSession(_qa ? new GameState() : _store.Load(), _rules.ToConfig());
        _game.Changed += () => _dirty = true;
        _game.Achievement += id => { Toast("Erfolg: " + AchievementInfo(id).Title); _audio.Play("achievement"); };
        _game.Reward += value => { _sparks.Add((_mouse, $"+{value}", _time)); _audio.Play("reward"); };
        _audio = new SynthAudio();
        AddChild(_audio);
        _audio.Muted = _game.State.Muted;
        _picker = new ColorPickerButton { Position = new Vector2(1150, 625), Size = new Vector2(132, 42), Color = new Color(_game.State.CursorColor), EditAlpha = false, Visible = false };
        AddChild(_picker);
        var colorPicker = _picker.GetPicker();
        colorPicker.EditIntensity = false;
        colorPicker.SamplerVisible = false;
        colorPicker.ColorModesVisible = false;
        colorPicker.SlidersVisible = false;
        colorPicker.PresetsVisible = false;
        colorPicker.CustomMinimumSize = new Vector2(300, 300);
        var pickerTheme = new Theme { DefaultFont = _font, DefaultFontSize = 16 };
        pickerTheme.SetColor("font_color", "Label", Ink);
        pickerTheme.SetColor("font_color", "LineEdit", Ink);
        pickerTheme.SetStylebox("normal", "LineEdit", new StyleBoxFlat { BgColor = Cream, ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 5, ContentMarginBottom = 5 });
        colorPicker.Theme = pickerTheme;
        _picker.GetPopup().AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = Paper, CornerRadiusTopLeft = 17, CornerRadiusTopRight = 17, CornerRadiusBottomLeft = 17, CornerRadiusBottomRight = 17, ContentMarginLeft = 18, ContentMarginTop = 18, ContentMarginRight = 18, ContentMarginBottom = 18 });
        _picker.ColorChanged += color => { _game.SetCursorColor("#" + color.ToHtml(false)); };
        GetTree().AutoAcceptQuit = false;
        if (_game.State.Shift == null) _game.StartShift(0);
        if (_store.LastError != null) Toast(_store.LastError);
        Input.MouseMode = Input.MouseModeEnum.Hidden;
        if (_qa) CallDeferred(nameof(RunIntegration));
        QueueRedraw();
    }

    public override void _Notification(int what)
    {
        if (_game == null) return;
        if (what == NotificationWMCloseRequest) { Persist(); GetTree().Quit(); }
        if (what == NotificationApplicationFocusOut)
        {
            _focused = false; CancelCarry(); Persist(); Input.MouseMode = Input.MouseModeEnum.Visible;
        }
        if (what == NotificationApplicationFocusIn)
        {
            _focused = true; Input.MouseMode = Input.MouseModeEnum.Hidden;
        }
    }

    public override void _ExitTree()
    {
        if (_game != null) Persist();
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    private void Persist()
    {
        if (!_store.Write(_game.State) && !_toasts.Any(t => t.Text.StartsWith("Speichern"))) Toast(_store.LastError!);
        _dirty = false; _saveAge = 0;
    }

    public override void _Process(double delta)
    {
        _time += delta;
        _mouse = GetLocalMousePosition();
        _game.Tick(delta, Paused);
        if (_working >= 0 && _leftDown && !Paused && Shift.Station == 2)
        {
            if (_actions.TryGetValue(_working, out var action) && action.Grow(16).HasPoint(_mouse))
                _game.Work(_working, delta / 1.25);
            if (Shift.Items[_working].Done) _working = -1;
        }
        _saveAge += delta;
        if ((_dirty && _saveAge >= .4) || (_saveAge >= 2 && Shift.Started && !Shift.Finished)) Persist();
        _toasts.RemoveAll(t => t.Until < _time);
        _sparks.RemoveAll(t => _time - t.Born > 1.2);
        _flights.RemoveAll(t => _time - t.Born > .30);
        _picker.Visible = _overlay == "shop" && _shopTab == "cursor" && _game.State.Owned.Contains("palette");
        Input.MouseMode = _picker.GetPopup().Visible ? Input.MouseModeEnum.Visible : (_focused ? Input.MouseModeEnum.Hidden : Input.MouseModeEnum.Visible);
        QueueRedraw();
    }

    public override void _Input(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false } key)
        {
            if (key.Keycode == Key.Escape)
            {
                if (_held >= 0 || _working >= 0) CancelCarry();
                else if (_picker.GetPopup().Visible) _picker.GetPopup().Hide();
                else { _overlay = _overlay == "" ? "pause" : ""; Persist(); }
            }
            if (key.Keycode == Key.F11) DisplayServer.WindowSetMode(DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen ? DisplayServer.WindowMode.Windowed : DisplayServer.WindowMode.Fullscreen);
        }
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventMouseButton b)
        {
            if (b.ButtonIndex == MouseButton.Right && b.Pressed) CancelCarry();
            if (b.ButtonIndex == MouseButton.Left)
            {
                if (b.Pressed) Press(b.Position); else Release(b.Position);
            }
        }
        if (e is InputEventMouseMotion motion) MovePointer(motion.Position);
    }

    private void Press(Vector2 point)
    {
        _mouse = point;
        _leftDown = true;
        _pressPosition = point;
        _pressedWithCarry = _held >= 0 && _carryClick;
        if (_pressedWithCarry) { Drop(point); return; }
        for (int i = _hits.Count - 1; i >= 0; i--)
        {
            if (_hits[i].Rect.HasPoint(point))
            {
                if (_hits[i].Enabled) { _audio.Play("click"); _hits[i].Action(); }
                return;
            }
        }
        if (Paused) return;
        foreach (var (id, rect) in _actions)
        {
            if (rect.Grow(8).HasPoint(point)) { _working = id; _workStart = point; return; }
        }
        foreach (var (id, rect) in _sources)
        {
            if (rect.HasPoint(point) && !_flights.Any(f => f.Id == id) && _game.Pick(id))
            {
                _held = id; _carryClick = false; _audio.Play("pick"); return;
            }
        }
    }

    private void MovePointer(Vector2 point)
    {
        _mouse = point;
        if (_working >= 0 && _leftDown && !Paused && Shift.Station == 1)
        {
            double previous = Shift.Items[_working].Progress;
            double progress = Math.Clamp((point.Y - _workStart.Y) / 58, 0, 1);
            if (progress > previous) _game.Work(_working, progress - previous);
            if (Shift.Items[_working].Done) _working = -1;
        }
    }

    private void Release(Vector2 point)
    {
        _leftDown = false;
        _working = -1;
        if (_pressedWithCarry) { _pressedWithCarry = false; return; }
        if (_held < 0 || _carryClick) return;
        if (point.DistanceTo(_pressPosition) < 9) _carryClick = true;
        else Drop(point);
    }

    private void Drop(Vector2 point)
    {
        int id = _held;
        _held = -1; _carryClick = false;
        if (id < 0 || Paused) return;
        float grow = _game.State.Owned.Contains("snap") ? 28 : 0;
        foreach (var (kind, rect) in _targets)
        {
            if (rect.Grow(grow).HasPoint(point) && _game.Place(id, kind))
            {
                _flights.Add((id, point, rect.GetCenter(), _time, false));
                _audio.Play("place");
                _sparks.Add((rect.GetCenter(), "✓", _time));
                return;
            }
        }
        _audio.Play("return");
        if (_sources.TryGetValue(id, out var origin)) _flights.Add((id, point, origin.Position + new Vector2(72, 60), _time, true));
        Toast("Das passt hier noch nicht. Versuch das Fach mit dem gleichen Symbol.", 2.5);
    }

    private void CancelCarry() { _held = -1; _working = -1; _leftDown = false; _carryClick = false; _pressedWithCarry = false; }
    private void Toast(string text, double duration = 4) => _toasts.Add((text, _time + duration));

    private void OpenOverlay(string overlay)
    {
        CancelCarry(); _overlay = overlay; Persist();
    }

    private void SelectStation(int station)
    {
        if (station > _game.State.UnlockedStation) { Toast("Schließe zuerst die vorherige Abteilung ab."); return; }
        if (!Shift.Finished)
        {
            if (station != Shift.Station) Toast("Beende erst diese Schicht. Dein Fortschritt bleibt gespeichert.");
            return;
        }
        _game.StartShift(station); _resultDismissed = false; _flights.Clear(); CancelCarry();
    }

    private void Buy(string id, int station = 0)
    {
        if (!_game.Buy(id, station)) return;
        _audio.Play("achievement");
        if (id is "wing" or "fork") _game.EquipCursor(id);
        Toast(id == "expand" || id.StartsWith("pay") || id == "time" ? "Gekauft! Deine Verbesserung gilt ab der nächsten Schicht." : "Gekauft! Viel Freude damit.");
        Persist();
    }

    private static (string Title, string Description) AchievementInfo(string id) => id switch
    {
        "first_item" => ("Ein guter Anfang", "Deinen ersten Gegenstand einsortieren."),
        "first_shift" => ("Feierabendgefühl", "Deine erste Schicht abschließen."),
        "fifty" => ("Alles in Ordnung", "Insgesamt 50 Gegenstände einsortieren."),
        "purchase" => ("Eine Kleinigkeit für dich", "Zum ersten Mal im Shop einkaufen."),
        "all_stations" => ("Überall zu Hause", "Eine Schicht in jeder Abteilung abschließen."),
        _ => ("Platz für mehr", "Zum ersten Mal eine Station ausbauen.")
    };
}

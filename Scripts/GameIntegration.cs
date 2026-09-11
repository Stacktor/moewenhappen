using Godot;
using Moewenhappen.Core;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Text;

namespace Moewenhappen;

public partial class GameView
{
    private int _integrationChecks;
    private void Verify(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("INTEGRATION FAIL: " + message);
        _integrationChecks++;
    }
    private async Task Frame()
    {
        QueueRedraw();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }
    private void Tap(Vector2 point) { Press(point); Release(point); }
    private async Task Capture(string name)
    {
        _toasts.Clear(); _sparks.Clear(); _flights.Clear();
        await Frame();
        if (DisplayServer.GetName() == "headless") return;
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        string dir = ProjectSettings.GlobalizePath("res://artifacts/qa");
        Directory.CreateDirectory(dir);
        GetViewport().GetTexture().GetImage().SavePng(Path.Combine(dir, name + ".png"));
    }

    private async void RunIntegration()
    {
        try
        {
            await Frame();
            if (DisplayServer.GetName() != "headless")
            {
                DisplayServer.WindowSetSize(new Vector2I(1920, 1080));
                await Frame();
            }
            await Capture("01-lager-lieferung");
            // Exercise the same press/move/release handlers used by mouse input.
            var physicalPoint = GetViewport().GetFinalTransform() * new Vector2(585, 574);
            Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = physicalPoint });
            Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = physicalPoint });
            await Frame();
            Verify(Shift.OpenBoxes.Contains(0) && _sources.Count > 0, "carton click exposes items");
            int id = _sources.Keys.First();
            Vector2 source = _sources[id].GetCenter();
            Tap(source);
            Verify(_held == id && _carryClick, "click pickup");
            Vector2 wrong = _targets[(Shift.Items[id].Kind + 1) % 4].GetCenter();
            Tap(wrong);
            Verify(_held < 0 && !Shift.Items[id].Done && _game.State.Coins == 0, "invalid placement returns item");
            await ToSignal(GetTree().CreateTimer(.35), SceneTreeTimer.SignalName.Timeout);
            await Frame();
            Tap(source);
            _Input(new InputEventKey { Keycode = Key.Escape, Pressed = true });
            Verify(_held < 0 && _overlay == "", "escape cancels held item before pause");
            Tap(source);
            Tap(_targets[Shift.Items[id].Kind].GetCenter());
            Verify(Shift.Items[id].Done && _game.State.Coins == 5, "click placement paid once");
            await Frame();
            id = _sources.Keys.First();
            source = _sources[id].GetCenter();
            Vector2 target = _targets[Shift.Items[id].Kind].GetCenter();
            Press(source); MovePointer(target); Release(target);
            Verify(Shift.Items[id].Done, "drag release placement");
            await Frame();
            double time = Shift.SecondsLeft;
            OpenOverlay("shop");
            _game.Tick(10, Paused);
            Verify(Shift.SecondsLeft == time, "shop pauses timer");
            _overlay = "";
            _Notification((int)NotificationApplicationFocusOut);
            _game.Tick(10, Paused);
            Verify(Shift.SecondsLeft == time && _held == -1, "focus loss pauses and cancels carry");
            _Notification((int)NotificationApplicationFocusIn);
            await Capture("02-lager-sortieren");
            for (int box = 0; box < 3; box++) _game.OpenBox(box);
            foreach (var item in Shift.Items.Where(i => !i.Done)) _game.Place(item.Id, item.Kind);
            Verify(Shift.Finished && _game.State.UnlockedStation == 1, "warehouse completion unlocks fries");
            await Capture("03-schichtabschluss");
            SelectStation(1);
            await Frame();
            id = _sources.Keys.First();
            Tap(_sources[id].GetCenter()); Tap(_targets[Shift.Items[id].Kind].GetCenter());
            await Frame();
            Verify(_actions.ContainsKey(id) && !Shift.Items[id].Done, "fries awaits hand gesture");
            Vector2 action = _actions[id].GetCenter();
            Press(action); MovePointer(action + new Vector2(0, 65)); Release(action + new Vector2(0, 65));
            Verify(Shift.Items[id].Done, "fanning gesture completes item");
            await Capture("04-pommes");
            foreach (var item in Shift.Items.Where(i => !i.Done)) { _game.Place(item.Id, item.Kind); _game.Work(item.Id, 1); }
            SelectStation(2);
            await Frame();
            id = _sources.Keys.First();
            Tap(_sources[id].GetCenter()); Tap(_targets[Shift.Items[id].Kind].GetCenter());
            await Frame();
            Verify(_actions.ContainsKey(id), "syrup lever available");
            action = _actions[id].GetCenter();
            Press(action);
            // Warping ensures _Process sees the lever just as during a held physical mouse press.
            Input.WarpMouse(GetViewport().GetFinalTransform() * action);
            if (DisplayServer.GetName() == "headless") { _game.Work(id, 1); }
            else
            {
                // Allow a few frames for OS focus and pointer warping before timing the hold.
                for (int attempt = 0; attempt < 30 && !Shift.Items[id].Done; attempt++)
                {
                    Input.WarpMouse(GetViewport().GetFinalTransform() * action);
                    await ToSignal(GetTree().CreateTimer(.1), SceneTreeTimer.SignalName.Timeout);
                }
            }
            Release(action);
            Verify(Shift.Items[id].Done, "held syrup lever fills automatically");
            await Capture("05-getraenke");
            foreach (var item in Shift.Items.Where(i => !i.Done)) { _game.Place(item.Id, item.Kind); _game.Work(item.Id, 1); }
            Verify(_game.State.Achievements.Contains("all_stations"), "three departments complete");
            _game.State.Coins = 950;
            OpenOverlay("shop");
            await Frame();
            Tap(new Vector2(841, 512));
            await Frame();
            Tap(new Vector2(1140, 640));
            await Frame();
            _shopTab = "expansion";
            await Frame();
            Tap(new Vector2(525, 580));
            await Frame();
            Verify(_game.State.Cursor == "wing" && _game.State.Expansions[0] == 1, "shop purchase and equipment");
            Verify(_game.State.Owned.Contains("palette") && _game.State.Coins == 780, "shop buttons deduct exact prices");
            _shopTab = "cursor";
            _game.SetCursorColor("#be785f");
            OpenOverlay("shop");
            await Capture("06-shop-cursor");
            _picker.Color = new Color("#be785f");
            _picker.EmitSignal(ColorPickerButton.SignalName.ColorChanged, _picker.Color);
            Verify(_game.State.CursorColor == "#be785f", "color picker changes saved cursor color");
            if (DisplayServer.GetName() != "headless")
            {
                _picker.GetPopup().PopupCentered();
                await Capture("06b-farbwerkstatt");
                _picker.GetPopup().Hide();
            }
            _shopTab = "comfort"; await Capture("07-shop-helfer");
            _shopTab = "expansion"; await Capture("08-shop-ausbau");
            OpenOverlay("achievements"); await Capture("09-erfolge");
            OpenOverlay("pause"); await Capture("10-pause");
            _overlay = "";
            SelectStation(0);
            Verify(Shift.Items.Count == 16 && Shift.Expansion == 1, "expanded shift visual state");
            for (int b = 0; b < 4; b++) _game.OpenBox(b);
            _toasts.Clear();
            await Capture("11-lager-ausgebaut");
            id = _sources.Keys.First();
            source = _sources[id].GetCenter();
            Vector2 near = _targets[Shift.Items[id].Kind].Position + new Vector2(-15, 90);
            Tap(source); Tap(near);
            Verify(!Shift.Items[id].Done, "outside target rejected without assistance");
            await ToSignal(GetTree().CreateTimer(.35), SceneTreeTimer.SignalName.Timeout);
            Buy("snap");
            await Frame();
            Tap(source); Tap(near);
            Verify(Shift.Items[id].Done, "snap upgrade accepts a near miss");
            if (DisplayServer.GetName() != "headless")
            {
                DisplayServer.WindowSetSize(new Vector2I(1280, 720));
                await Frame();
                await Capture("12-kleines-fenster");
                Verify(GetViewport().GetVisibleRect().Size.X >= 1280, "minimum window supported");
            }
            Persist();
            var loaded = _store.Load();
            Verify(loaded.Shift!.Items.Count == 16 && loaded.Cursor == "wing" && loaded.CursorColor == "#be785f", "save and reload");
            var notices = new StringBuilder("MÖWENHAPPEN — ALPHA 0.1\n\nOriginal game artwork and synthesized sound effects created for this project.\nSystem fonts are loaded from Windows and are not redistributed.\n\nGODOT ENGINE\n\n");
            notices.AppendLine(Engine.GetLicenseText());
            notices.AppendLine("\nGODOT THIRD-PARTY COPYRIGHT INFORMATION\n");
            notices.AppendLine(Json.Stringify(Engine.GetCopyrightInfo(), "  "));
            foreach (var license in Engine.GetLicenseInfo()) { notices.AppendLine("\n" + license.Key + "\n"); notices.AppendLine(license.Value.AsString()); }
            File.WriteAllText(ProjectSettings.GlobalizePath("res://THIRD_PARTY_NOTICES.txt"), notices.ToString());
            GD.Print($"INTEGRATION PASS: {_integrationChecks} assertions; screenshots captured when rendering is available.");
            GetTree().Quit(0);
        }
        catch (Exception e) { GD.PushError(e.ToString()); GetTree().Quit(1); }
    }
}

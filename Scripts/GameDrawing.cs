using Godot;
using System;
using System.Linq;

namespace Moewenhappen;

public partial class GameView
{
    private static readonly Color Ink = new("#304d45"), Muted = new("#7c8a7f"), Cream = new("#f8f5ec"), Paper = new("#fffdf5"), Green = new("#3f6857"), Sage = new("#dce5d5"), Peach = new("#e9b49a"), Gold = new("#e9ba62"), Line = new("#e4e5d8");

    public override void _Draw()
    {
        if (_game == null) return;
        _hits.Clear(); _sources.Clear(); _targets.Clear(); _actions.Clear();
        DrawRect(new Rect2(0, 0, 1600, 900), Cream);
        DrawSidebar();
        DrawHeader();
        DrawRoom();
        DrawFooter();
        if (Shift.Finished && !_resultDismissed && _overlay == "") DrawResults();
        if (_overlay != "")
        {
            _hits.Clear();
            DrawRect(new Rect2(0, 0, 1600, 900), new Color(.12f, .22f, .18f, .38f));
            if (_overlay == "shop") DrawShop();
            if (_overlay == "achievements") DrawAchievements();
            if (_overlay == "pause") DrawPause();
        }
        if (_held >= 0 && _overlay == "")
        {
            var item = Shift.Items[_held];
            Ellipse(_mouse + new Vector2(14, 63), new Vector2(49, 12), new Color(0, 0, 0, .12f));
            DrawItem(_rules.Stations[Shift.Station].Symbols[item.Kind], _mouse + new Vector2(0, -5), 1.10f, _rules.Stations[Shift.Station].Colors[item.Kind]);
        }
        if (_overlay == "") foreach (var flight in _flights)
        {
            float progress = Mathf.Clamp((float)(_time - flight.Born) / .30f, 0, 1);
            float eased = 1 - Mathf.Pow(1 - progress, 3);
            var item = Shift.Items[flight.Id];
            var position = flight.From.Lerp(flight.To, eased) + new Vector2(0, -Mathf.Sin(progress * Mathf.Pi) * 18);
            DrawItem(_rules.Stations[Shift.Station].Symbols[item.Kind], position, Mathf.Lerp(1.1f, flight.Returning ? .77f : .45f, eased), _rules.Stations[Shift.Station].Colors[item.Kind]);
        }
        foreach (var spark in _sparks)
        {
            float age = (float)(_time - spark.Born);
            Text(spark.Text, spark.Position + new Vector2(0, -age * 46 - 14), 24, new Color(Green, Mathf.Max(0, 1 - age)), 100);
        }
        int toastIndex = 0;
        foreach (var toast in _toasts.TakeLast(3))
        {
            float width = Mathf.Min(1000, _font.GetStringSize(toast.Text, fontSize: 17).X + 52);
            var r = new Rect2(800 - width / 2, 816 - toastIndex++ * 54, width, 43);
            Panel(r, Green, 14);
            Text(toast.Text, r.Position + new Vector2(22, 28), 17, Paper, width - 40);
        }
        if (!_focused && _overlay == "")
        {
            Panel(new Rect2(665, 122, 315, 42), Paper, 14);
            Text("Pausiert · wir warten auf dich", new Vector2(684, 150), 18, Green);
        }
        if (_focused && !_picker.GetPopup().Visible) DrawCursor(_mouse, .8f, _game.State.Cursor, new Color(_game.State.CursorColor));
    }

    private void DrawSidebar()
    {
        DrawRect(new Rect2(0, 0, 250, 900), new Color("#eeeee1"));
        DrawLine(new Vector2(249, 0), new Vector2(249, 900), Line, 1);
        Panel(new Rect2(27, 30, 49, 49), Green, 16);
        Gull(new Vector2(51, 54), .40f);
        Text("möwenhappen", new Vector2(89, 51), 21, Ink, 154, true);
        Text("DEIN KLEINES KÜSTENLOKAL", new Vector2(90, 70), 8, Muted);
        Text("EIN GUTER TAG FÜR ORDNUNG", new Vector2(28, 126), 10, Muted);
        Text("Deine Abteilungen", new Vector2(28, 161), 21, Ink, 220, true);
        string[] labels = ["Vorratslager", "Pommes-Station", "Getränkestation"];
        string[] subs = ["Alles an seinem Platz", "Eine Portion Vorfreude", "Frisch aufgefüllt"];
        string[] icons = ["box", "fries_m", "orange"];
        for (int i = 0; i < 3; i++)
        {
            int station = i;
            bool active = Shift.Station == i, unlocked = i <= _game.State.UnlockedStation;
            var rect = new Rect2(16, 184 + i * 83, 218, 73);
            Panel(rect, active ? Green : unlocked && rect.HasPoint(_mouse) ? Sage : new Color("#eeeee1"), 15);
            DrawItem(icons[i], rect.Position + new Vector2(30, 36), .35f, active ? Sage : Peach);
            Text(labels[i], rect.Position + new Vector2(59, 30), 16, active ? Paper : unlocked ? Ink : Muted, 155);
            Text(unlocked ? subs[i] : "Noch geschlossen", rect.Position + new Vector2(59, 50), 11, active ? Sage : Muted);
            _hits.Add(new Hit(rect, () => SelectStation(station)));
        }
        DrawLine(new Vector2(28, 458), new Vector2(222, 458), Line.Darkened(.06f), 1);
        Button(new Rect2(24, 480, 202, 48), "◇   Kleine Fundstücke", () => OpenOverlay("shop"), false);
        Button(new Rect2(24, 538, 202, 48), "☆   Deine Erfolge", () => OpenOverlay("achievements"), false);
        Panel(new Rect2(23, 624, 204, 173), new Color("#e0e5d5"), 20);
        Gull(new Vector2(124, 672), .75f);
        Text("Immer mit der Ruhe.", new Vector2(40, 733), 18, Ink, 172, true);
        Text("Ein Ding nach dem anderen.", new Vector2(40, 757), 12, Green);
        Text("Hier gibt es keinen Stress.", new Vector2(40, 776), 12, Green);
        Text("ALPHA 0.1", new Vector2(28, 854), 11, Muted);
        Button(new Rect2(154, 827, 70, 42), "Pause", () => OpenOverlay("pause"), false);
    }

    private void DrawHeader()
    {
        var station = _rules.Stations[Shift.Station];
        Text("MÖWENHAPPEN  /  DEINE SCHICHT", new Vector2(291, 42), 11, Muted);
        Text(station.Title, new Vector2(289, 91), 38, Ink, 735, true);
        Text(station.Subtitle, new Vector2(292, 120), 16, Muted);
        Panel(new Rect2(1211, 42, 153, 49), new Color("#f0e7ce"), 24);
        Coin(new Vector2(1237, 67), 12);
        Text(_game.State.Coins.ToString(), new Vector2(1258, 74), 22, Ink, 96);
        Button(new Rect2(1380, 42, 179, 49), "Shop öffnen  →", () => OpenOverlay("shop"));
        Panel(new Rect2(291, 145, 1268, 53), Paper, 17);
        Text($"SCHICHT {_game.State.TotalShifts + (Shift.Finished ? 0 : 1):00}", new Vector2(310, 177), 11, Muted);
        Text($"{Shift.Completed} / {Shift.Items.Count} sortiert", new Vector2(423, 179), 18, Ink);
        Bar(new Rect2(578, 166, 346, 10), Shift.Completed / (float)Shift.Items.Count, Green, Sage);
        bool timed = Shift.SecondsLeft > 0;
        var remaining = TimeSpan.FromSeconds(Math.Ceiling(Shift.SecondsLeft));
        string time = !Shift.Started ? "Bonus startet mit dir" : timed ? $"Bonuszeit  {(int)remaining.TotalMinutes:00}:{remaining.Seconds:00}" : "Ganz in deinem Tempo";
        Text(time, new Vector2(959, 179), 16, timed ? Green : Muted, 256);
        Text($"+{Shift.Bonus} Bonus", new Vector2(1248, 178), 14, Muted);
        Text($"{Shift.Pay} Münzen / Ware", new Vector2(1380, 178), 13, Green);
    }

    private void DrawRoom()
    {
        var room = new Rect2(291, 218, 1268, 566);
        Panel(room, new Color("#e9ede2"), 24);
        // Quiet tiled back wall.
        for (int y = 250; y < 536; y += 53) DrawLine(new Vector2(292, y), new Vector2(1558, y), new Color("#e1e6db"), 1);
        for (int x = 335; x < 1540; x += 95) DrawLine(new Vector2(x, 220), new Vector2(x, 533), new Color("#e1e6db"), 1);
        Panel(new Rect2(1292, 232, 229, 89), new Color("#c8dcd7"), 16);
        DrawRect(new Rect2(1303, 276, 207, 32), new Color("#a9c8c1"));
        for (int i = 0; i < 6; i++) DrawLine(new Vector2(1310 + i * 34, 292), new Vector2(1329 + i * 34, 292), new Color("#dce8de"), 2);
        DrawCircle(new Vector2(1478, 253), 12, new Color("#f9e2a0"));
        DrawLine(new Vector2(1405, 233), new Vector2(1405, 317), Paper, 6);
        Plant(new Vector2(1247, 299), .75f);
        Text("FRISCHER WIND. GUTE ORDNUNG.", new Vector2(334, 264), 11, Green);
        Text(_rules.Stations[Shift.Station].Instruction, new Vector2(334, 294), 17, Ink, 893);
        // Wood countertop with gently offset front edge.
        Panel(new Rect2(306, 550, 1238, 216), new Color("#d5bfa0"), 15);
        Panel(new Rect2(306, 543, 1238, 208), new Color("#eedcc0"), 15);
        for (int x = 347; x < 1530; x += 156) DrawLine(new Vector2(x, 548), new Vector2(x + 24, 745), new Color("#e7d3b5"), 1);
        DrawTargets();
        DrawSources();
        Text("MÖWENHAPPEN", new Vector2(1310, 773), 10, new Color("#a08c71"));
    }

    private void DrawTargets()
    {
        var station = _rules.Stations[Shift.Station];
        int count = station.Labels.Length;
        float width = TargetAreaWidth / count;
        for (int k = 0; k < count; k++)
        {
            float x = TargetStartX + k * width;
            var rect = new Rect2(x, 337, width - 20, 175);
            _targets[k] = rect;
            bool compatible = _held >= 0 && Shift.Items[_held].Kind == k && !Shift.Items.Any(i => i.Kind == k && i.Placed && !i.Done);
            var color = station.Colors[k];
            Panel(rect with { Position = rect.Position + new Vector2(0, 6) }, new Color("#c0c9b9"), 16);
            Panel(rect, compatible ? Paper : new Color("#f4f4e9"), 16, compatible ? Green : new Color("#d6ddce"), compatible ? 3 : 1);
            Panel(new Rect2(x + 12, 349, width - 44, 32), color.Lightened(.25f), 9);
            Text(station.Labels[k], new Vector2(x + 26, 372), 17, Ink);
            int done = Shift.Items.Count(i => i.Kind == k && i.Done);
            int total = Shift.Items.Count(i => i.Kind == k);
            Text($"{done}/{total}", new Vector2(x + width - 84, 372), 14, Green);
            var pending = Shift.Items.FirstOrDefault(i => i.Kind == k && i.Placed && !i.Done);
            if (Shift.Station == 0)
            {
                for (int j = 0; j < 3 + Shift.Expansion; j++)
                {
                    float ix = x + 39 + j * ((width - 93) / (2 + Shift.Expansion));
                    DrawItem(station.Symbols[k], new Vector2(ix, 424), .40f, j < done ? color : color.Lightened(.55f));
                }
                DrawLine(new Vector2(x + 18, 455), new Vector2(x + width - 38, 455), new Color("#cebb9d"), 7);
                Text(compatible ? "Hier passt es rein ↓" : "Hier einsortieren", new Vector2(x + 23, 488), 13, compatible ? Green : Muted);
            }
            else if (Shift.Station == 1)
            {
                DrawItem(station.Symbols[k], new Vector2(x + 65, 434), .70f, pending != null || done > 0 ? color : color.Lightened(.4f));
                Text(pending == null ? "Platz für einen Stapel" : "Zum Auffächern ziehen ↓", new Vector2(x + 122, 411), 13, Ink);
                var action = new Rect2(x + 130, 424, width - 177, 43);
                Panel(action, pending == null ? Sage : color, 13);
                for (int j = 0; j < 3 + Shift.Expansion; j++) DrawLine(new Vector2(action.Position.X + 18, action.Position.Y + 15 + j * 4), new Vector2(action.End.X - 18, action.Position.Y + 15 + j * 4), Green, 2);
                if (pending != null) { _actions[pending.Id] = action; Bar(new Rect2(x + 128, 481, width - 173, 6), (float)pending.Progress, Green, Sage); }
                else Text($"Spender · Stufe {Shift.Expansion + 1}", new Vector2(x + 127, 490), 12, Muted);
            }
            else
            {
                Panel(new Rect2(x + 22, 393, 100 + Shift.Expansion * 7, 94), new Color("#e3e8dd"), 13, new Color("#c0ccbf"), 2);
                float fill = pending != null ? (float)pending.Progress : .15f + .60f * done / Math.Max(1, total);
                float tankHeight = 69 * fill;
                Panel(new Rect2(x + 31, 476 - tankHeight, 82 + Shift.Expansion * 7, Math.Max(3, tankHeight)), color, 7);
                Text(station.Labels[k][..1], new Vector2(x + 62, 449), 23, Green);
                Text(pending == null ? "Sirup hier anschließen" : "Füllhebel gedrückt halten", new Vector2(x + 145, 411), 13, Ink);
                var action = new Rect2(x + 153, 426, width - 200, 39);
                Panel(action, pending == null ? Sage : Green, 12);
                Text(pending == null ? "Bereit" : "HALTEN", action.Position + new Vector2(21, 26), 13, pending == null ? Green : Paper);
                if (pending != null) _actions[pending.Id] = action;
                Text(pending == null ? $"Tank · Stufe {Shift.Expansion + 1}" : $"{pending.Progress * 100:0}% · stoppt automatisch", new Vector2(x + 146, 490), 12, Muted);
            }
        }
        Panel(new Rect2(325, 517, 1200, 17), new Color("#c9b899"), 5);
        Panel(new Rect2(325, 515, 1200, 9), new Color("#dfccb0"), 4);
    }

    private void DrawSources()
    {
        var station = _rules.Stations[Shift.Station];
        if (Shift.Station == 0)
        {
            Text("DEINE LIEFERUNG", new Vector2(337, 579), 10, new Color("#8c795f"));
            int boxes = (Shift.Items.Count + 3) / 4;
            for (int b = 0; b < boxes; b++)
            {
                int box = b;
                var rect = new Rect2(506 + b * 183, 553, 172, 40);
                bool open = Shift.OpenBoxes.Contains(b);
                bool empty = Shift.Items.Where(i => i.Id / 4 == b).All(i => i.Done);
                Panel(rect, empty ? new Color("#e6dbc8") : open ? new Color("#faf0dd") : new Color("#bd9570"), 9);
                Text(empty ? $"✓ Karton {b + 1}" : open ? $"Karton {b + 1} · offen" : $"Karton {b + 1} öffnen", rect.Position + new Vector2(13, 26), 13, !open ? Paper : Ink);
                if (!open) _hits.Add(new Hit(rect, () => { if (_game.OpenBox(box)) _audio.Play("place"); }));
            }
        }
        else
        {
            Text("NACHSCHUB FÜR DEINE STATION", new Vector2(337, 579), 10, new Color("#8c795f"));
            Text("Aufnehmen, zuordnen, fertig machen.", new Vector2(1160, 579), 12, new Color("#8c795f"));
        }
        var available = Shift.Items.Where(i => _game.CanPick(i.Id)).Take(4).ToArray();
        if (available.Length == 0 && Shift.Station == 0 && !Shift.Finished && Shift.Items.Any(i => !i.Done))
        {
            DrawItem("box", new Vector2(766, 671), 1, new Color("#c39e74"));
            Text("Deine Lieferung ist da.", new Vector2(861, 663), 26, Ink, 530, true);
            Text("Klicke oben auf einen Karton, um ihn zu öffnen.", new Vector2(863, 694), 16, new Color("#8c795f"));
        }
        for (int n = 0; n < available.Length; n++)
        {
            var item = available[n];
            var rect = new Rect2(SourceStart + new Vector2(n * SourceSpacing, 0), new Vector2(263, 124));
            _sources[item.Id] = rect;
            bool held = item.Id == _held;
            Panel(rect, held ? new Color("#e9d7bb") : new Color("#fbf5e8"), 17, rect.HasPoint(_mouse) && !held ? new Color("#bba37f") : new Color("#e1ceb0"), 1);
            if (!held && !_flights.Any(f => f.Id == item.Id && f.Returning))
            {
                Ellipse(rect.Position + new Vector2(72, 98), new Vector2(37, 7), new Color("#e2d8c4"));
                DrawItem(station.Symbols[item.Kind], rect.Position + new Vector2(72, 60), .77f, station.Colors[item.Kind]);
            }
            else Text("Aufgehoben", rect.Position + new Vector2(22, 66), 13, new Color("#ae9777"));
            Text(station.Labels[item.Kind], rect.Position + new Vector2(130, 55), 16, Ink, 132);
            Text(Shift.Station == 1 ? "Packungsstapel" : Shift.Station == 2 ? "Sirupbehälter" : "Frisch geliefert", rect.Position + new Vector2(130, 79), 12, Muted);
            Text("↗", rect.Position + new Vector2(232, 110), 15, Muted);
        }
        if (available.Length == 0 && Shift.Station != 0 && !Shift.Finished)
        {
            Text("Fast geschafft!", new Vector2(600, 665), 28, Ink, 600, true);
            Text("Erledige noch die Handgriffe an den eingesetzten Waren.", new Vector2(600, 698), 17, Green);
        }
        if (Shift.Finished)
        {
            Text("Alles hat seinen Platz gefunden.", new Vector2(425, 673), 28, Ink, 710, true);
            Button(new Rect2(1136, 639, 309, 51), "Nächste Schicht starten  →", () => SelectStation(Shift.Station));
        }
    }

    private void DrawFooter()
    {
        Panel(new Rect2(291, 801, 1268, 62), Paper, 17);
        Text("SO GEHT’S", new Vector2(313, 827), 10, Muted);
        Text(_held >= 0 ? "Am passenden Platz ablegen. Rechtsklick legt zurück." : "Klicken & ziehen  oder  klicken, bewegen, klicken", new Vector2(313, 849), 14, Ink);
        Text("ESC  Pause     ·     F11  Vollbild", new Vector2(1110, 840), 14, Muted);
        Text(_store.LastError == null ? "● Gespeichert auf deinem Gerät" : "! Speichern fehlgeschlagen", new Vector2(1290, 885), 11, _store.LastError == null ? Muted : new Color("#b46048"));
    }

    private void DrawResults()
    {
        _hits.Clear();
        DrawRect(new Rect2(0, 0, 1600, 900), new Color(.12f, .22f, .18f, .35f));
        Panel(new Rect2(490, 230, 700, 441), Paper, 28);
        Gull(new Vector2(840, 292), .85f);
        Text("Das hast du schön gemacht.", new Vector2(537, 374), 34, Ink, 628, true);
        Text($"{Shift.Items.Count} Waren versorgt. Zeit für einen kleinen Moment Ruhe.", new Vector2(553, 413), 17, Muted);
        Coin(new Vector2(727, 464), 17);
        Text($"+{Shift.Earned} Münzen", new Vector2(758, 476), 30, Green);
        Text(Shift.BonusPaid ? $"Darin enthalten: {Shift.Bonus} Münzen Zeitbonus. Wunderbar!" : "Ganz ohne Eile. Jede Ware hat dir Münzen gebracht.", new Vector2(572, 517), 17, Muted);
        Text(Shift.Station < 2 ? "Die nächste Abteilung ist jetzt für dich geöffnet." : "Du kennst jetzt alle drei Ecken unseres Ladens.", new Vector2(577, 549), 16, Ink);
        Button(new Rect2(535, 589, 291, 49), "Noch ein bisschen bleiben", () => _resultDismissed = true, false);
        Button(new Rect2(845, 589, 296, 49), Shift.Station < 2 ? "Nächste Abteilung  →" : "Zum Shop  →", () => { _resultDismissed = true; if (Shift.Station < 2) SelectStation(Shift.Station + 1); else OpenOverlay("shop"); });
    }

    private void DrawShop()
    {
        Panel(new Rect2(330, 112, 1040, 670), Paper, 28);
        Text("KLEINE FUNDSTÜCKE", new Vector2(374, 155), 11, Muted);
        Text("Ein bisschen mehr dein Laden.", new Vector2(373, 203), 35, Ink, 852, true);
        Coin(new Vector2(1190, 151), 12);
        Text(_game.State.Coins.ToString(), new Vector2(1211, 158), 19, Ink);
        Button(new Rect2(1300, 130, 45, 40), "×", () => _overlay = "", false);
        string[] tabs = ["cursor", "comfort", "expansion"];
        string[] names = ["Mauszeiger & Farben", "Kleine Helfer", "Dein Ladenausbau"];
        for (int i = 0; i < tabs.Length; i++)
        {
            string tab = tabs[i];
            Button(new Rect2(374 + i * 315, 228, 301, 45), names[i], () => _shopTab = tab, _shopTab == tab);
        }
        if (_shopTab == "cursor") DrawCursorShop();
        if (_shopTab == "comfort") DrawComfortShop();
        if (_shopTab == "expansion") DrawExpansionShop();
        Text("Nur mit erspielten Münzen. Kleine Freuden, ganz ohne echtes Geld.", new Vector2(377, 750), 13, Muted);
    }

    private void DrawCursorShop()
    {
        string[] ids = ["standard", "wing", "fork"];
        string[] names = ["Der Klassiker", "Möwenflügel", "Pommesgabel"];
        string[] subs = ["Dein vertrauter Begleiter.", "Ein kleines Stück Küstenwind.", "Für eine Extraportion Ordnung."];
        for (int i = 0; i < ids.Length; i++)
        {
            string id = ids[i];
            float x = 376 + i * 315;
            Panel(new Rect2(x, 295, 299, 264), Cream, 19);
            DrawCircle(new Vector2(x + 148, 356), 40, i == 1 ? Sage : new Color("#f0e2cd"));
            DrawCursor(new Vector2(x + 139, 335), 2.1f, id, new Color(_game.State.CursorColor));
            Text(names[i], new Vector2(x + 23, 424), 25, Ink, 267, true);
            Text(subs[i], new Vector2(x + 23, 454), 13, Muted);
            bool owned = _game.State.Owned.Contains(id), equipped = _game.State.Cursor == id;
            Button(new Rect2(x + 20, 490, 259, 45), equipped ? "✓ Ausgewählt" : owned ? "Auswählen" : $"Kaufen · {_game.Price(id)} Münzen", () => { if (owned) _game.EquipCursor(id); else Buy(id); }, !equipped, !equipped && (owned || _game.CanBuy(id)));
        }
        Panel(new Rect2(376, 580, 929, 120), new Color("#eceddf"), 18);
        for (int i = 0; i < 5; i++) DrawCircle(new Vector2(408 + i * 19, 612), 9, new Color[] { Green, Peach, Gold, new("#af9dc4"), new("#89b6c1") }[i]);
        Text("Deine Farbe, dein Cursor.", new Vector2(400, 651), 23, Ink, 480, true);
        Text("Freie Farbwahl mit sofortiger Vorschau.", new Vector2(400, 677), 14, Muted);
        if (!_game.State.Owned.Contains("palette"))
            Button(new Rect2(1010, 619, 269, 45), $"Farbwerkstatt · {_game.Price("palette")} Münzen", () => Buy("palette"), true, _game.CanBuy("palette"));
        else Text("Farbe wählen  →", new Vector2(1003, 653), 16, Ink);
    }

    private void DrawComfortShop()
    {
        string[] ids = ["snap", "pay1", "pay2", "time"];
        string[] names = ["Sanfte Einrasthilfe", "Kleines Trinkgeld", "Großes Dankeschön", "Ein Moment länger"];
        string[] descriptions = ["Mehr Platz zum Treffen der richtigen Fächer.", $"{_rules.BasePay + 1} Münzen je Ware ab der nächsten Schicht.", $"{_rules.BasePay + 2} Münzen je Ware. Benötigt Kleines Trinkgeld.", $"{_rules.ExtraSeconds} Sekunden mehr Bonuszeit ab nächster Schicht."];
        for (int i = 0; i < 4; i++)
        {
            string id = ids[i];
            float y = 293 + i * 99;
            Panel(new Rect2(376, y, 929, 88), Cream, 17);
            DrawCircle(new Vector2(416, y + 44), 23, i % 2 == 0 ? Sage : new Color("#f0e2cd"));
            Text(new[] { "◎", "+", "++", "◷" }[i], new Vector2(401, y + 53), 22, Green);
            Text(names[i], new Vector2(457, y + 35), 22, Ink, 520, true);
            Text(descriptions[i], new Vector2(459, y + 62), 14, Muted);
            bool owned = _game.State.Owned.Contains(id);
            Button(new Rect2(1088, y + 21, 191, 45), owned ? "✓ In deinem Laden" : $"{_game.Price(id)} Münzen", () => Buy(id), !owned, !owned && _game.CanBuy(id));
        }
    }

    private void DrawExpansionShop()
    {
        string[] names = ["Mehr Regalplatz", "Größere Spender", "Größere Siruptanks"];
        string[] icons = ["box", "fries_l", "cola"];
        for (int i = 0; i < 3; i++)
        {
            int station = i;
            int level = _game.State.Expansions[i];
            float x = 376 + i * 315;
            Panel(new Rect2(x, 296, 299, 333), Cream, 19);
            DrawItem(icons[i], new Vector2(x + 149, 360), .95f, i == 0 ? Sage : Peach);
            Text(names[i], new Vector2(x + 23, 439), 23, Ink, 270, true);
            Text($"Ausbaustufe {level} / 2", new Vector2(x + 24, 470), 15, Green);
            Text(level < 2 ? $"Nächste Schicht: {_rules.BaseCount + (level + 1) * _rules.CountPerExpansion} Waren" : "Deine Station ist voll ausgebaut.", new Vector2(x + 24, 501), 14, Muted);
            Text("Mehr Waren, mehr Zeit, mehr Ertrag.", new Vector2(x + 24, 526), 13, Muted);
            Button(new Rect2(x + 20, 557, 259, 45), i > _game.State.UnlockedStation ? "Abteilung noch geschlossen" : level >= 2 ? "✓ Voll ausgebaut" : $"Ausbauen · {_game.Price("expand", i)} Münzen", () => Buy("expand", station), level < 2, _game.CanBuy("expand", i));
        }
        Text("Dein Ausbau wird mit der nächsten Schicht sichtbar. Laufende Aufgaben bleiben erhalten.", new Vector2(389, 675), 15, Muted);
    }

    private void DrawAchievements()
    {
        Panel(new Rect2(380, 115, 880, 667), Paper, 27);
        Text("DEINE KLEINEN MEILENSTEINE", new Vector2(423, 160), 11, Muted);
        Text("Darauf kannst du stolz sein.", new Vector2(422, 207), 35, Ink, 770, true);
        Button(new Rect2(1188, 137, 46, 40), "×", () => _overlay = "", false);
        string[] ids = ["first_item", "first_shift", "fifty", "purchase", "all_stations", "expansion"];
        for (int i = 0; i < ids.Length; i++)
        {
            var info = AchievementInfo(ids[i]);
            bool owned = _game.State.Achievements.Contains(ids[i]);
            float y = 239 + i * 77;
            Panel(new Rect2(423, y, 794, 67), owned ? new Color("#e7ecdf") : Cream, 14);
            DrawCircle(new Vector2(456, y + 34), 20, owned ? Gold : Line);
            Text(owned ? "★" : "☆", new Vector2(444, y + 42), 23, owned ? Green : Muted);
            Text(info.Title, new Vector2(493, y + 28), 19, Ink, 640);
            Text(info.Description, new Vector2(493, y + 50), 13, Muted);
            if (owned) Text("✓", new Vector2(1170, y + 41), 21, Green);
        }
        Text($"{_game.State.Achievements.Count} von 6 Erinnerungen gesammelt", new Vector2(426, 741), 14, Muted);
    }

    private void DrawPause()
    {
        Panel(new Rect2(542, 230, 558, 455), Paper, 28);
        Gull(new Vector2(820, 302), 1);
        Text("Eine kleine Pause.", new Vector2(627, 389), 36, Ink, 460, true);
        Text("Dein Laden wartet auf dich. Die Bonus-Uhr auch.", new Vector2(593, 429), 17, Muted);
        Button(new Rect2(592, 458, 458, 47), "Zurück in den Laden", () => _overlay = "");
        Button(new Rect2(592, 518, 458, 47), _game.State.Muted ? "Klänge einschalten" : "Klänge ausschalten", () => { _game.State.Muted = !_game.State.Muted; _audio.Muted = _game.State.Muted; _game.Save(); }, false);
        Button(new Rect2(592, 578, 458, 47), "Speichern & beenden", () => { Persist(); GetTree().Quit(); }, false);
        Text("F11 Vollbild · Rechtsklick legt aufgehobene Waren zurück", new Vector2(588, 656), 12, Muted);
    }

    private void Panel(Rect2 rect, Color color, int radius = 12, Color? border = null, int borderWidth = 0)
    {
        var style = new StyleBoxFlat { BgColor = color, CornerRadiusTopLeft = radius, CornerRadiusTopRight = radius, CornerRadiusBottomLeft = radius, CornerRadiusBottomRight = radius, BorderColor = border ?? color, BorderWidthTop = borderWidth, BorderWidthBottom = borderWidth, BorderWidthLeft = borderWidth, BorderWidthRight = borderWidth, AntiAliasing = true };
        DrawStyleBox(style, rect);
        style.Dispose();
    }

    private void Text(string text, Vector2 position, int size = 16, Color? color = null, float width = -1, bool heading = false)
        => DrawString(heading ? _heading : _font, position, text, HorizontalAlignment.Left, width, size, color ?? Ink);

    private void Button(Rect2 rect, string label, Action action, bool primary = true, bool enabled = true)
    {
        bool hover = enabled && rect.HasPoint(_mouse) && _held < 0;
        Panel(rect, !enabled ? new Color("#e9ebdf") : primary ? (hover ? Green.Lightened(.08f) : Green) : (hover ? Sage : new Color("#efeee3")), 12);
        int size = label.Length > 29 ? 12 : label.Length > 23 ? 14 : 16;
        float tw = _font.GetStringSize(label, fontSize: size).X;
        Text(label, new Vector2(rect.Position.X + (rect.Size.X - tw) / 2, rect.Position.Y + (rect.Size.Y + size) / 2 - 3), size, !enabled ? Muted : primary ? Paper : Ink);
        _hits.Add(new Hit(rect, action, enabled));
    }

    private void Bar(Rect2 rect, float progress, Color fill, Color bg)
    {
        Panel(rect, bg, (int)rect.Size.Y / 2);
        if (progress > 0) Panel(new Rect2(rect.Position, new Vector2(Mathf.Max(rect.Size.Y, rect.Size.X * Mathf.Clamp(progress, 0, 1)), rect.Size.Y)), fill, (int)rect.Size.Y / 2);
    }

    private void Ellipse(Vector2 center, Vector2 radius, Color color)
    {
        var points = new Vector2[40];
        for (int i = 0; i < points.Length; i++) { float angle = i * Mathf.Tau / points.Length; points[i] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius; }
        DrawColoredPolygon(points, color);
    }

    private void Coin(Vector2 p, float radius)
    {
        DrawCircle(p + new Vector2(0, 2), radius, new Color("#ca9940"));
        DrawCircle(p, radius, Gold);
        DrawArc(p, radius - 4, 0, Mathf.Tau, 28, new Color("#f7dc9e"), 1.3f, true);
        DrawLine(p + new Vector2(0, -radius * .37f), p + new Vector2(0, radius * .37f), new Color("#b58330"), 2);
    }

    private void Gull(Vector2 p, float scale)
    {
        DrawSetTransform(p, 0, Vector2.One * scale);
        Ellipse(new Vector2(0, 24), new Vector2(49, 9), new Color(0, 0, 0, .05f));
        DrawLine(new Vector2(-8, 15), new Vector2(-11, 30), Gold, 4, true);
        DrawLine(new Vector2(12, 15), new Vector2(16, 30), Gold, 4, true);
        Ellipse(new Vector2(-3, 0), new Vector2(42, 24), Paper);
        DrawCircle(new Vector2(22, -23), 22, Paper);
        DrawColoredPolygon([new(38, -27), new(62, -18), new(38, -12)], Gold);
        Ellipse(new Vector2(-12, -1), new Vector2(24, 13), new Color("#c5d7ca"));
        DrawCircle(new Vector2(28, -27), 2.7f, Ink);
        DrawCircle(new Vector2(34, -17), 4.5f, Peach.Lightened(.25f));
        DrawColoredPolygon([new(5, -42), new(17, -58), new(34, -43)], Peach);
        DrawLine(new Vector2(5, -41), new Vector2(36, -41), Peach, 5, true);
        DrawSetTransform(Vector2.Zero);
    }

    private void Plant(Vector2 p, float scale)
    {
        DrawSetTransform(p, 0, Vector2.One * scale);
        DrawLine(new Vector2(0, 1), new Vector2(-7, -58), Green, 3, true);
        DrawLine(new Vector2(0, 1), new Vector2(20, -52), Green, 3, true);
        Ellipse(new Vector2(-16, -43), new Vector2(16, 8), new Color("#87a98a"));
        Ellipse(new Vector2(8, -30), new Vector2(16, 9), new Color("#6e9276"));
        Ellipse(new Vector2(23, -51), new Vector2(10, 16), new Color("#94b499"));
        DrawColoredPolygon([new(-20, -1), new(22, -1), new(16, 29), new(-14, 29)], Peach);
        DrawSetTransform(Vector2.Zero);
    }

    private void DrawCursor(Vector2 p, float scale, string kind, Color color)
    {
        DrawSetTransform(p, 0, Vector2.One * scale);
        Vector2[] shape = kind switch
        {
            "wing" => [new(0, 0), new(31, 9), new(20, 13), new(30, 21), new(16, 20), new(21, 31), new(8, 23), new(7, 36)],
            "fork" => [new(0, 0), new(4, 0), new(4, 12), new(9, 12), new(9, 0), new(13, 0), new(13, 12), new(18, 12), new(18, 0), new(22, 0), new(22, 17), new(15, 23), new(15, 40), new(7, 40), new(7, 23), new(0, 17)],
            _ => [new(0, 0), new(0, 32), new(8, 24), new(15, 39), new(22, 35), new(15, 21), new(27, 21)]
        };
        DrawColoredPolygon(shape, color);
        DrawPolyline(shape.Append(shape[0]).ToArray(), Paper, 2, true);
        DrawSetTransform(Vector2.Zero);
    }

    private void DrawItem(string symbol, Vector2 p, float scale, Color color)
    {
        DrawSetTransform(p, 0, Vector2.One * scale);
        if (symbol == "cup")
        {
            DrawColoredPolygon([new(-29, -32), new(29, -32), new(22, 40), new(-20, 40)], color.Darkened(.10f));
            DrawColoredPolygon([new(-25, -31), new(24, -31), new(18, 37), new(-17, 37)], color);
            DrawLine(new Vector2(8, -61), new Vector2(4, -29), Peach, 6, true);
            Ellipse(new Vector2(0, -32), new Vector2(32, 7), Paper);
            DrawCircle(new Vector2(0, 4), 15, Paper);
            DrawArc(new Vector2(-7, 5), 8, Mathf.Pi, Mathf.Tau, 12, Green, 2, true);
            DrawArc(new Vector2(8, 5), 8, Mathf.Pi, Mathf.Tau, 12, Green, 2, true);
        }
        else if (symbol == "napkin")
        {
            for (int i = 3; i >= 0; i--) Panel(new Rect2(-35 + i * 2, -23 + i * 5, 65, 51), i == 0 ? Paper : color, 4, color.Darkened(.13f), 1);
            DrawLine(new Vector2(-27, -17), new Vector2(24, 23), color, 2, true);
            DrawLine(new Vector2(24, -17), new Vector2(-27, 23), color.Lightened(.2f), 1, true);
            DrawCircle(new Vector2(-5, -2), 9, color.Lightened(.25f));
        }
        else if (symbol == "sauce")
        {
            Panel(new Rect2(-25, -19, 49, 59), color, 11);
            Panel(new Rect2(-14, -32, 28, 19), color.Darkened(.18f), 5);
            Panel(new Rect2(-8, -47, 16, 19), Paper, 3);
            Panel(new Rect2(-19, -1, 37, 23), Paper, 5);
            DrawCircle(new Vector2(0, 10), 7, color.Darkened(.1f));
        }
        else if (symbol == "box")
        {
            DrawColoredPolygon([new(-40, -20), new(6, -32), new(41, -15), new(-5, -3)], color.Lightened(.18f));
            DrawColoredPolygon([new(-40, -20), new(-5, -3), new(-5, 40), new(-40, 21)], color);
            DrawColoredPolygon([new(-5, -3), new(41, -15), new(41, 28), new(-5, 40)], color.Darkened(.12f));
            DrawColoredPolygon([new(-20, -25), new(-8, -28), new(27, -10), new(15, -7)], Paper.Darkened(.08f));
            DrawColoredPolygon([new(15, -7), new(27, -10), new(27, 8), new(15, 11)], Paper.Darkened(.14f));
            DrawLine(new Vector2(5, 20), new Vector2(29, 14), Paper, 3, true);
        }
        else if (symbol.StartsWith("fries"))
        {
            float extra = symbol.EndsWith("l") ? 1.14f : symbol.EndsWith("s") ? .80f : 1;
            DrawSetTransform(p, 0, Vector2.One * scale * extra);
            for (int i = 2; i >= 0; i--)
            {
                float y = -i * 10;
                DrawColoredPolygon([new(-32, -26 + y), new(32, -26 + y), new(25, 37 + y), new(-25, 37 + y)], color.Darkened(i * .09f));
                DrawLine(new Vector2(-30, -25 + y), new Vector2(30, -25 + y), color.Lightened(.28f), 3, true);
            }
            DrawArc(new Vector2(0, -31), 18, 0, Mathf.Pi, 18, Paper, 4, true);
            DrawCircle(new Vector2(0, 10), 15, Paper);
            string letter = symbol.EndsWith("s") ? "S" : symbol.EndsWith("l") ? "L" : "M";
            Text(letter, new Vector2(-7, 17), 19, Green);
        }
        else
        {
            Panel(new Rect2(-29, -29, 58, 71), color, 10, color.Darkened(.18f), 2);
            Panel(new Rect2(-18, -39, 20, 12), color.Darkened(.28f), 3);
            DrawArc(new Vector2(17, -24), 10, Mathf.Pi, Mathf.Tau * 1.1f, 16, color.Darkened(.2f), 5, true);
            Panel(new Rect2(-23, -9, 46, 35), Paper, 6);
            if (symbol == "cola")
            {
                Text("C", new Vector2(-10, 18), 27, color.Darkened(.3f));
                DrawCircle(new Vector2(16, -17), 3, Paper);
            }
            else
            {
                Ellipse(new Vector2(0, 7), symbol == "orange" ? new Vector2(12, 12) : new Vector2(15, 10), color);
                DrawLine(new Vector2(0, -4), new Vector2(6, -10), Green, 3, true);
            }
        }
        DrawSetTransform(Vector2.Zero);
    }
}

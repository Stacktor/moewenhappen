using Godot;
using Moewenhappen.Core;
using Moewenhappen.Data;
using System;
using System.Linq;
using System.Text.Json;

namespace Moewenhappen;
public partial class RestaurantGame
{
    [Export] public bool SortingDemo { get; set; }
    SortingBoard? board;
    SortingSession? sorting;
    SortingRules sortingRules = null!;
    ReleaseIdentity release = new();
    SubViewport sortingViewport = null!;
    Label? sortingCount, sortingCoins;
    Button? nextDelivery;
    void SetupSorting()
    {
        sortingRules = GD.Load<SortingRules>("res://Data/SortingRules.tres");
        var view = new SubViewportContainer { Size = new(1600, 900), Stretch = true, MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(view);
        sortingViewport = new SubViewport { Size = new(1600, 900), OwnWorld3D = true, TransparentBg = false, Msaa3D = Viewport.Msaa.Msaa4X, RenderTargetUpdateMode = SubViewport.UpdateMode.Always, HandleInputLocally = false };
        view.AddChild(sortingViewport);
        board = new SortingBoard { Rules = sortingRules }; sortingViewport.AddChild(board);
        board.Sound += name => sounds?.Play(name);
        board.Message += message => { if (hint != null && GodotObject.IsInstanceValid(hint)) hint.Text = message; };
        DisplayServer.WindowSetTitle("Möwenhappen · Die Küstenschublade · Demo " + release.Version);
    }
    void BindSorting()
    {
        if (!SortingDemo || sortingRules == null) return;
        sorting = new(state, sortingRules.ToCore());
        if(toast!=null)toast.AddThemeColorOverride("font_color",new("355855"));
        try { SortingSession.Validate(state.Sorting, sorting.Puzzle); }
        catch (System.IO.InvalidDataException) { state.Sorting = null; Notify("Die Schublade konnte nicht rekonstruiert werden. Dein Guthaben bleibt erhalten."); }
        sorting.Changed += () => { dirty = true; Save(true); UpdateSortingHud(); };
        sorting.Reward += n => { sounds?.Play("reward"); Notify($"+{n} Muschelmünzen"); };
        sorting.Achievement += id => { sounds?.Play("achievement"); Notify("Ein neuer Eintrag im Erfolgsbuch!"); };
    }
    void SortingMenu()
    {
        Text(hud, "MÖWENHAPPEN", new(60, 48), 45, new("355855"));
        Text(hud, "Die Küstenschublade", new(65, 106), 28, new("355855"));
        var sheet = new Panel { Position = new(75, 208), Size = new(445, 625) };
        sheet.AddThemeStyleboxOverride("panel", Paper(new("f2e2c1"), 18)); hud.AddChild(sheet);
        Text(hud, "Ein Platz für kleine Dinge.", new(108, 231), 25);
        string[] labels = ["Fortsetzen", "Neue Schublade", "Spielstände", "Einstellungen", "Erfolgsbuch", "Was ist neu?", "Demo-Updates", "Beenden"];
        Action[] handlers = [SortingMode, () => Slots(true), () => Slots(false), Settings, () => SortingAchievements(), Changelog, Updates, Quit];
        for (int i = 0; i < labels.Length; i++) Button(hud, labels[i], new(108, 295 + i * 59), new(379, 48), handlers[i], i != 0 || slots.Exists(slot));
        Text(hud, "KONZEPTDEMO " + release.Version + "  ·  ohne Eile", new(1020, 845), 20, new("355855"));
    }
    void SortingMode()
    {
        Book("Wie möchtest du einräumen?");
        Text(modal, "18 kleine Dinge. Ein knapper Platz. Alle Zeit der Welt.", new(380, 225), 25);
        Button(modal, "Fächer packen\nFinde deine eigene passende Anordnung", new(380, 315), new(840, 115), () => StartSorting(false));
        Button(modal, "Feste Plätze\nJedes Ding hat seinen vorgesehenen Platz", new(380, 465), new(840, 115), () => StartSorting(true));
        Text(modal, "Eine angefangene Lieferung bleibt erhalten.\nRegelwechsel bezahlen bereits eingeräumte Waren nicht erneut.", new(380, 640), 21);
    }
    void StartSorting(bool exact)
    {
        if (sorting == null) BindSorting();
        sorting!.Start(exact); inGame = true; cozyMode = true; panel = ""; Clear(modal);
        board!.Bind(sorting);board.OpenDrawer(); RenderSorting(); ApplyCursor();
    }
    void RenderSorting()
    {
        Clear(hud); Clear(stage); panel = ""; refresh = false;
        Text(hud, "DIE KÜSTENSCHUBLADE", new(38, 23), 29, new("355855"));
        Text(hud, sorting!.State.Exact ? "Feste Plätze · ohne Eile" : "Fächer packen · deine Ordnung", new(39, 65), 18, new("355855"));
        sortingCount = Text(hud, "", new(1060, 29), 25, new("355855"));
        sortingCoins = Text(hud, "", new(1280, 29), 25, new("355855"));
        hint = Text(hud, "Ziehen oder klicken · Q/E drehen · Rechtsklick zurück · Strg+Z rückgängig", new(43, 850), 19, new("355855"));
        Button(hud, "↶", new(38, 114), new(65, 45), () => { board!.Cancel(); sorting.Undo(); board.Refresh(); });
        Button(hud, "↺ Q", new(112, 114), new(85, 45), () => board!.Rotate(-1));
        Button(hud, "E ↻", new(206, 114), new(85, 45), () => board!.Rotate(1));
        Button(hud, "Neu ordnen", new(303, 114), new(155,45), () => { board!.Cancel();sorting.Reset();board.Refresh(); });
        Button(hud, "Hinweis", new(1180, 111), new(140, 45), () => board!.Hint());
        Button(hud, "Katalog", new(1330, 111), new(130, 45), () => Shop());
        Button(hud, "Ⅱ", new(1470, 111), new(85, 45), Pause);
        nextDelivery = Button(hud, "Neue Lieferung →", new(1190, 790), new(355, 51), () => { board!.Cancel(); sorting.NewDelivery(); board.Bind(sorting); UpdateSortingHud(); });
        UpdateSortingHud();
    }
    void UpdateSortingHud()
    {
        if (sorting == null || state.Sorting == null) return;
        if (sortingCount != null && GodotObject.IsInstanceValid(sortingCount)) sortingCount.Text = $"{sorting.Completed} / 18 verstaut";
        if (sortingCoins != null && GodotObject.IsInstanceValid(sortingCoins)) sortingCoins.Text = $"{state.Coins} Münzen";
        if (nextDelivery != null && GodotObject.IsInstanceValid(nextDelivery)) nextDelivery.Visible = sorting.Finished;
    }
    void SortingShop(int page = 0)
    {
        Book("Der kleine Küstenkatalog");
        string[] ids = ["standard", "wing", "fork", "star", "leaf", "palette", "snap", "pay1", "pay2", "pay3"];
        string[] names = ["Klassischer Cursor", "Möwenflügel", "Pommesgabel", "Seestern", "Salbeiblatt", "Farbwerkstatt", "Einrasthilfe", "Verdienst I · 6 je Ware", "Verdienst II · 7 je Ware", "Verdienst III · 8 je Ware"];
        Text(modal, state.Coins + " Muschelmünzen · Verdienst gilt für die nächste Lieferung", new(380, 211), 21);
        for (int i = 0; i < 5; i++)
        {
            int k = page * 5 + i, y = 275 + i * 71; string id = ids[k]; bool owned = state.Owned.Contains(id);
            Text(modal, names[k], new(382, y + 8), 24);
            Button(modal, owned ? "Im Besitz" : cozy.Price(id, 0) + " Münzen", new(966, y), new(210, 50), () => { if (cozy.Buy(id, 0)) { Save(true); SortingShop(page); UpdateSortingHud(); } }, !owned && cozy.CanBuy(id, 0));
            if (owned && k < 5) Button(modal, state.Cursor == id ? "Aktiv" : "Anziehen", new(780, y), new(165, 50), () => { cozy.EquipCursor(id); ApplyCursor(); Save(true); SortingShop(page); });
        }
        Button(modal, page == 0 ? "Werkstatt →" : "← Mauszeiger", new(945, 681), new(230, 50), () => SortingShop(1 - page));
        if (state.Owned.Contains("palette"))
        {
            Text(modal, "Deine Cursorfarbe", new(382, 688), 20);
            var picker = new ColorPickerButton { Color = new(state.CursorColor), Position = new(650, 681), Size = new(210, 50) };
            picker.ColorChanged += c => { cozy.SetCursorColor("#" + c.ToHtml(false)); ApplyCursor(); Save(true); }; modal.AddChild(picker);
        }
    }
    void SortingAchievements()
    {
        Book("Erfolgsbuch · Kleine Küstenmomente");
        (string Id, string Name, int Progress, int Goal)[] entries = [
            ("first_item", "Ein guter Anfang", state.TotalSorted, 1), ("first_shift", "Alles an seinem Platz", state.TotalShifts, 1),
            ("sort_free", "Meine eigene Ordnung", state.Achievements.Contains("sort_free") ? 1 : 0, 1),
            ("sort_exact", "Passt ganz genau", state.Achievements.Contains("sort_exact") ? 1 : 0, 1),
            ("fifty", "Fleißige Flügel", state.TotalSorted, 50), ("three_hundred", "Küstenprofi", state.TotalSorted, 300),
            ("purchase", "Ein kleiner Wunsch", state.Achievements.Contains("purchase") ? 1 : 0, 1), ("level_five", "Lieblingsladen", state.Level, 5)];
        for (int i = 0; i < entries.Length; i++)
        {
            var e = entries[i]; bool done = state.Achievements.Contains(e.Id); int y = 235 + i * 58;
            Text(modal, (done ? "★  " : "☆  ") + e.Name, new(382, y), 25);
            Text(modal, done && state.AchievementDates.TryGetValue(e.Id, out var date) ? date.ToLocalTime().ToString("dd.MM.yyyy") : $"{Math.Min(e.Progress, e.Goal)} / {e.Goal}", new(1010, y + 4), 20);
        }
    }
    void TickSorting(double delta)
    {
        if (board == null) return;
        board.Enabled = inGame && panel == "" && focused;
        board.ReducedMotion = prefs.ReducedMotion; board.SnapAssist = state.Owned.Contains("snap"); board.ShowHints = prefs.ShowHints;
        board.Pointer(GetGlobalMousePosition());
        if (board.Enabled) state.PlaySeconds += delta;
        if (dirty) { autosave += delta; if (autosave >= 1) Save(true); }
        refresh = false;
    }
}

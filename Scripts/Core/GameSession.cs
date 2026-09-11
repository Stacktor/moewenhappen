using System;
using System.Collections.Generic;
using System.Linq;

namespace Moewenhappen.Core;

public sealed class GameSession(GameState state, GameConfig config)
{
    public GameState State { get; } = state;
    public GameConfig Config { get; } = config;
    public event Action? Changed;
    public event Action<string>? Achievement;
    public event Action<int>? Reward;
    public static readonly string[] AchievementIds = ["first_item", "first_shift", "fifty", "purchase", "all_stations", "expansion", "three_hundred", "level_five", "daily", "neighbor", "decorator", "master"];
    public TaskMechanic Mechanic => State.Shift == null ? TaskMechanic.Unpack : Config.Mechanics[State.Shift.Station];
    public double ToolSpeed => State.Owned.Contains("gloves2") ? 1.65 : State.Owned.Contains("gloves") ? 1.3 : 1;
    public int ActionCount => Mechanic switch { TaskMechanic.Fan or TaskMechanic.Seal=>3, TaskMechanic.Fill or TaskMechanic.Chop or TaskMechanic.Scrub=>2,_=>1 };
    public string CurrentAction(ItemState item)=>Mechanic switch
    {
        TaskMechanic.Fan=>new[]{"Korb absenken · halten","Korb anheben · ziehen","Portion abfüllen · halten"}[Math.Min(item.Step,2)],
        TaskMechanic.Fill=>item.Step==0?"Sirup einfüllen · halten":"Zapfhebel halten",
        TaskMechanic.Calibrate=>"Mit dem Stempel prüfen",
        TaskMechanic.Assemble=>new[]{"Brötchen öffnen · ziehen","Zutaten stapeln · ziehen","Sauce verteilen · ziehen"}[Math.Min(item.Step,2)],
        TaskMechanic.Chop=>item.Step==0?"Gemüse schneiden · ziehen":"In die Schale streichen",
        TaskMechanic.Scrub=>item.Step==0?"Schmutz wegreiben":"Mit Wasser abspülen · halten",
        TaskMechanic.Seal=>new[]{"Laschen falten · ziehen","Bestellung einlegen · halten","Klebestreifen ziehen"}[Math.Min(item.Step,2)],_=>"Einsortieren"
    };

    // Travelling between departments never discards an interrupted shift.
    public bool StartShift(int station)
    {
        if (station < 0 || station > State.UnlockedStation || station >= Config.KindCounts.Length) return false;
        if (State.Shift is { Finished: false } active)
        {
            if (active.Station == station) return true;
            State.PausedShifts[active.Station] = active;
        }
        if (State.PausedShifts.Remove(station, out var paused)) State.Shift = paused;
        else
        {
            int expansion = State.Expansions[station];
            int count = Config.BaseCount + expansion * Config.CountPerExpansion;
            State.Shift = new ShiftState
            {
                Station = station, Expansion = expansion,
                Pay = Config.BasePay + (State.Owned.Contains("pay3") ? 3 : State.Owned.Contains("pay2") ? 2 : State.Owned.Contains("pay1") ? 1 : 0),
                Bonus = (int)Math.Round(Config.BaseBonus * count / (double)Config.BaseCount),
                SecondsLeft = Config.BaseSeconds * count / (double)Config.BaseCount + (State.Owned.Contains("time2") ? Config.ExtraSeconds * 2 : State.Owned.Contains("time") ? Config.ExtraSeconds : 0),
                Tips = State.Owned.Contains("tips"),
                Items = Enumerable.Range(0, count).Select(i => new ItemState { Id = i, Kind = (i * 7 + i / Config.KindCounts[station]) % Config.KindCounts[station] }).ToList()
            };
        }
        Save(); return true;
    }
    public void Tick(double seconds, bool paused)
    {
        if (!paused && seconds > 0 && State.Shift is { Started: true, Finished: false } s) s.SecondsLeft = Math.Max(0, s.SecondsLeft - seconds);
    }
    public bool OpenBox(int box)
    {
        if (State.Shift is not { Finished: false } s || Mechanic != TaskMechanic.Unpack || box < 0 || box >= (s.Items.Count + 3) / 4) return false;
        if (!s.OpenBoxes.Add(box)) return false;
        s.Started = true; Save(); return true;
    }
    public bool CanPick(int id)
    {
        var s = State.Shift;
        var item = s?.Items.FirstOrDefault(i => i.Id == id);
        return s is { Finished: false } && item is { Placed: false, Done: false } && (Mechanic != TaskMechanic.Unpack || s.OpenBoxes.Contains(id / 4));
    }
    public bool Pick(int id)
    {
        if (!CanPick(id)) return false;
        State.Shift!.Started = true; Save(); return true;
    }
    public bool Place(int id, int targetKind)
    {
        if (!CanPick(id)) return false;
        var s = State.Shift!; var item = s.Items[id];
        if (item.Kind != targetKind || s.Items.Any(i => i.Placed && !i.Done && i.Kind == targetKind)) return false;
        s.Started = true; item.Placed = true;
        if (Mechanic == TaskMechanic.Unpack) Complete(item);
        Save(); return true;
    }
    public bool Work(int id, double amount)
    {
        if (!double.IsFinite(amount) || amount <= 0 || State.Shift is not { Finished: false } s) return false;
        var item = s.Items.FirstOrDefault(i => i.Id == id);
        if (item is not { Placed: true, Done: false } || Mechanic is TaskMechanic.Unpack or TaskMechanic.Assemble) return false;
        item.Progress = Math.Min(1, item.Progress + amount);
        if (item.Progress >= .999999) { item.Step++; if(item.Step>=ActionCount)Complete(item);else item.Progress=0; }
        Save(); return true;
    }
    public bool Assemble(int id, int step)
    {
        if (Mechanic != TaskMechanic.Assemble || State.Shift is not { Finished: false } s) return false;
        var item = s.Items.FirstOrDefault(i => i.Id == id);
        if (item is not { Placed: true, Done: false } || item.Step != step || step is < 0 or > 2) return false;
        item.Step++; item.Progress = item.Step / 3.0;
        if (item.Step == 3) Complete(item);
        Save(); return true;
    }
    private void Complete(ItemState item)
    {
        if (item.Done) return;
        var s = State.Shift!; item.Done = true; item.Progress = 1;
        int pay = s.Pay + (s.Tips && s.Completed % 4 == 0 ? 2 : 0);
        State.Coins += pay; s.Earned += pay; State.TotalSorted++;
        Reward?.Invoke(pay); Award("first_item");
        if (State.TotalSorted >= 50) Award("fifty");
        if (State.TotalSorted >= 300) Award("three_hundred");
        if (State.Level >= 5) Award("level_five");
        if (s.Items.All(i => i.Done))
        {
            s.Finished = true; State.TotalShifts++; State.StationShifts[s.Station]++;
            State.CompletedStations.Add(s.Station); State.DailyStations.Add(s.Station);
            State.UnlockedStation = Math.Max(State.UnlockedStation, Math.Min(Config.KindCounts.Length - 1, s.Station + 1));
            Award("first_shift");
            if (State.CompletedStations.Count >= Config.KindCounts.Length) Award("all_stations");
            if (State.StationShifts[s.Station] >= 6) Award("master");
        }
    }
    public int Price(string id, int station = 0)
    {
        if (id == "expand") return station >= 0 && station < Config.KindCounts.Length && State.Expansions[station] < 3 ? Config.Prices[$"expand{State.Expansions[station] + 1}"] : -1;
        return Config.Prices.GetValueOrDefault(id, -1);
    }
    public bool CanBuy(string id, int station = 0)
    {
        if (id is "expand1" or "expand2" or "expand3") return false;
        int price = Price(id, station);
        return price >= 0 && State.Coins >= price && (id != "expand" || station <= State.UnlockedStation) && (id == "expand" || !State.Owned.Contains(id))
            && (id != "pay2" || State.Owned.Contains("pay1")) && (id != "pay3" || State.Owned.Contains("pay2"))
            && (id != "time2" || State.Owned.Contains("time")) && (id != "gloves2" || State.Owned.Contains("gloves"));
    }
    public bool Buy(string id, int station = 0)
    {
        if (!CanBuy(id, station)) return false;
        State.Coins -= Price(id, station);
        if (id == "expand") { State.Expansions[station]++; Award("expansion"); } else State.Owned.Add(id);
        if (new[] { "plants", "rug", "lanterns", "aquarium", "umbrella" }.Count(State.Owned.Contains) >= 3) Award("decorator");
        Award("purchase"); Save(); return true;
    }
    public bool EquipCursor(string id)
    {
        if (id is not ("standard" or "wing" or "fork" or "star" or "leaf") || !State.Owned.Contains(id)) return false;
        State.Cursor = id; Save(); return true;
    }
    public void SetCursorColor(string hex)
    {
        if (!State.Owned.Contains("palette") || !ValidHex(hex)) return;
        State.CursorColor = hex; Save();
    }
    public static bool ValidHex(string? hex) => hex is { Length: 7 } && hex[0] == '#' && hex[1..].All(Uri.IsHexDigit);
    public (int Value, int Goal, int Reward) DailyTask(string id) => id switch
    {
        "wares" => (State.TotalSorted - State.DailySortedStart, 18, 30), "shifts" => (State.TotalShifts - State.DailyShiftsStart, 3, 45), "variety" => (State.DailyStations.Count, 2, 35), _ => (0, 1, 0)
    };
    public bool ClaimTask(string id)
    {
        var task = DailyTask(id);
        if (task.Reward == 0 || task.Value < task.Goal || !State.ClaimedTasks.Add(id)) return false;
        State.Coins += task.Reward; Reward?.Invoke(task.Reward); Award("daily"); Save(); return true;
    }
    public bool NextDay()
    {
        if (State.TotalShifts - State.DailyShiftsStart < 3) return false;
        foreach (string id in new[] { "wares", "shifts", "variety" }) ClaimTask(id);
        State.Day++; State.DailySortedStart = State.TotalSorted; State.DailyShiftsStart = State.TotalShifts;
        State.DailyStations.Clear(); State.ClaimedTasks.Clear(); Save(); return true;
    }
    public bool GreetNeighbor()
    {
        if (State.GreetedDay == State.Day) return false;
        State.GreetedDay = State.Day; State.Coins += 10; Reward?.Invoke(10); Award("neighbor"); Save(); return true;
    }
    private void Award(string id) { if (State.Achievements.Add(id)) { State.AchievementDates[id] = DateTime.UtcNow; Achievement?.Invoke(id); } }
    public void Save() => Changed?.Invoke();
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace Moewenhappen.Core;

public enum TaskMechanic { Unpack, Fan, Fill, Calibrate, Assemble, Chop, Scrub, Seal }

public sealed class GameConfig
{
    public int BaseCount { get; set; } = 12;
    public int CountPerExpansion { get; set; } = 4;
    public int BasePay { get; set; } = 5;
    public int BaseSeconds { get; set; } = 120;
    public int BaseBonus { get; set; } = 15;
    public int ExtraSeconds { get; set; } = 30;
    public Dictionary<string, int> Prices { get; set; } = new()
    {
        ["wing"] = 40, ["fork"] = 40, ["palette"] = 30, ["snap"] = 60,
        ["pay1"] = 100, ["pay2"] = 200, ["time"] = 80,
        ["expand1"] = 100, ["expand2"] = 180, ["expand3"] = 300,
        ["star"] = 65, ["leaf"] = 65, ["pay3"] = 420, ["time2"] = 160,
        ["boots"] = 90, ["gloves"] = 130, ["gloves2"] = 260, ["magnet"] = 160,
        ["tips"] = 200, ["plants"] = 60, ["rug"] = 80, ["lanterns"] = 140,
        ["aquarium"] = 220, ["musicbox"] = 75, ["umbrella"] = 160
    };
    public int[] KindCounts { get; set; } = [4, 3, 3, 4, 4, 5, 4, 4];
    public TaskMechanic[] Mechanics { get; set; } = [TaskMechanic.Unpack, TaskMechanic.Fan, TaskMechanic.Fill, TaskMechanic.Calibrate, TaskMechanic.Assemble, TaskMechanic.Chop, TaskMechanic.Scrub, TaskMechanic.Seal];
}

public sealed class ItemState
{
    public int Id { get; set; }
    public int Kind { get; set; }
    public bool Placed { get; set; }
    public bool Done { get; set; }
    public double Progress { get; set; }
    public int Step { get; set; }
}

public sealed class ShiftState
{
    public int Station { get; set; }
    public int Expansion { get; set; }
    public int Pay { get; set; }
    public int Bonus { get; set; }
    public double SecondsLeft { get; set; }
    public bool Started { get; set; }
    public bool Finished { get; set; }
    public bool BonusPaid { get; set; }
    public int Earned { get; set; }
    public bool Tips { get; set; }
    public HashSet<int> OpenBoxes { get; set; } = [];
    public List<ItemState> Items { get; set; } = [];
    public int Completed => Items.Count(i => i.Done);
}

public sealed class GameState
{
    public int Version { get; set; } = 3;
    public SortingState? Sorting { get; set; }
    public string Name { get; set; } = "Mein Küstenladen";
    public DateTime SavedAtUtc { get; set; } = DateTime.UtcNow;
    public double PlaySeconds { get; set; }
    public float PlayerX { get; set; } = 736;
    public float PlayerY { get; set; } = 696;
    public int Outfit { get; set; }
    public int Coins { get; set; }
    public int TotalSorted { get; set; }
    public int TotalShifts { get; set; }
    public int UnlockedStation { get; set; }
    public int[] Expansions { get; set; } = new int[8];
    public int[] StationShifts { get; set; } = new int[8];
    public Dictionary<int, ShiftState> PausedShifts { get; set; } = [];
    public HashSet<int> CompletedStations { get; set; } = [];
    public HashSet<string> Owned { get; set; } = ["standard"];
    public HashSet<string> Achievements { get; set; } = [];
    public string Cursor { get; set; } = "standard";
    public string CursorColor { get; set; } = "#315e54";
    public bool Muted { get; set; }
    public ShiftState? Shift { get; set; }
    public int Day { get; set; } = 1;
    public int DailySortedStart { get; set; }
    public int DailyShiftsStart { get; set; }
    public HashSet<int> DailyStations { get; set; } = [];
    public HashSet<string> ClaimedTasks { get; set; } = [];
    public int GreetedDay { get; set; }
    public ServiceShift? Service { get; set; }
    public int Served { get; set; }
    public int TutorialOrders { get; set; }
    public Dictionary<string, double> Records { get; set; } = [];
    public Dictionary<string, DateTime> AchievementDates { get; set; } = [];
    public HashSet<string> PaidOrders { get; set; } = [];
    public int Level => 1 + (TotalSorted + Served * 5) / 40;
}

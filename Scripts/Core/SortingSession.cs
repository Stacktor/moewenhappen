using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Moewenhappen.Core;

public sealed record SortItem(int Id, string Name, int Family, int Width, int Height, int TargetX, int TargetY, int TargetRotation, string Material);
public sealed record SortCompartment(int Id, string Name, int Width, int Height);
public sealed class SortPuzzle
{
    public List<SortItem> Items { get; set; } = [];
    public List<SortCompartment> Compartments { get; set; } = [];
}
public sealed record SortPlacement(int Compartment = -1, int X = 0, int Y = 0, int Rotation = 0);
public sealed class SortingState
{
    public string DeliveryId { get; set; } = Guid.NewGuid().ToString("N");
    public bool Exact { get; set; }
    public int Pay { get; set; } = 5;
    public Dictionary<int, SortPlacement> Placements { get; set; } = [];
    public HashSet<int> PaidItems { get; set; } = [];
    public bool CompletionPaid { get; set; }
    public int Earned { get; set; }
}

// Rendering never grants rewards. Committed placement and its payment share one save transaction.
public sealed class SortingSession(GameState game, SortPuzzle puzzle)
{
    readonly Stack<(int Id, SortPlacement Before)> undo = new();
    public event Action? Changed;
    public event Action<int>? Reward;
    public event Action<string>? Achievement;
    public SortingState State => game.Sorting!;
    public SortPuzzle Puzzle => puzzle;
    public int Completed => puzzle.Items.Count(i => IsCorrect(i.Id));
    public bool Finished => Completed == puzzle.Items.Count;
    public bool CanUndo => undo.Count > 0;
    public void Start(bool exact)
    {
        if (game.Sorting == null)
        {
            game.Sorting = new() { Exact = exact, Pay = 5 + (game.Owned.Contains("pay3") ? 3 : game.Owned.Contains("pay2") ? 2 : game.Owned.Contains("pay1") ? 1 : 0) };
            foreach (var i in puzzle.Items) State.Placements[i.Id] = new();
        }
        else if (State.Exact != exact)
        {
            State.Exact = exact;
            // Keep every physical position and the paid ledger when changing rules.
        }
        undo.Clear(); Changed?.Invoke();
    }
    public void NewDelivery()
    {
        if (!Finished) return;
        bool exact = State.Exact; game.Sorting = null; Start(exact);
    }
    public SortPlacement At(int id) => State.Placements.GetValueOrDefault(id) ?? new();
    public (int Width, int Height) Size(int id, int rotation)
    {
        var item = puzzle.Items.Single(i => i.Id == id);
        return rotation % 2 == 0 ? (item.Width, item.Height) : (item.Height, item.Width);
    }
    public bool CanPlace(int id, SortPlacement candidate)
    {
        var item = puzzle.Items.FirstOrDefault(i => i.Id == id);
        if (item == null || candidate.Rotation is < 0 or > 3) return false;
        if (candidate.Compartment == -1) return true;
        var bin = puzzle.Compartments.FirstOrDefault(c => c.Id == candidate.Compartment);
        if (bin == null || item.Family != bin.Id) return false;
        var (w, h) = Size(id, candidate.Rotation);
        if (candidate.X < 0 || candidate.Y < 0 || candidate.X + w > bin.Width || candidate.Y + h > bin.Height) return false;
        if (State.Exact && (candidate.X != item.TargetX || candidate.Y != item.TargetY || candidate.Rotation != item.TargetRotation)) return false;
        foreach (var other in State.Placements.Where(p => p.Key != id && p.Value.Compartment == bin.Id))
        {
            var (ow, oh) = Size(other.Key, other.Value.Rotation);
            if (candidate.X < other.Value.X + ow && candidate.X + w > other.Value.X && candidate.Y < other.Value.Y + oh && candidate.Y + h > other.Value.Y) return false;
        }
        return true;
    }
    public bool IsCorrect(int id)
    {
        var p = At(id); return p.Compartment >= 0 && CanPlace(id, p);
    }
    public bool Place(int id, SortPlacement p)
    {
        if (!CanPlace(id, p) || At(id) == p) return false;
        undo.Push((id, At(id))); State.Placements[id] = p;
        int payment = 0;
        if (p.Compartment >= 0 && State.PaidItems.Add(id))
        {
            payment = State.Pay; game.Coins += payment; State.Earned += payment; game.TotalSorted++;
            Unlock("first_item");
            if (game.TotalSorted >= 50) Unlock("fifty");
            if (game.TotalSorted >= 300) Unlock("three_hundred");
            if (game.Level >= 5) Unlock("level_five");
        }
        if (Finished && !State.CompletionPaid)
        {
            State.CompletionPaid = true; game.TotalShifts++; Unlock("first_shift");
            Unlock(State.Exact ? "sort_exact" : "sort_free");
        }
        Changed?.Invoke(); // Persist before visual/audio callbacks.
        if (payment > 0) Reward?.Invoke(payment);
        return true;
    }
    public void Undo()
    {
        if (!undo.TryPop(out var entry)) return;
        State.Placements[entry.Id] = entry.Before; Changed?.Invoke();
    }
    public void Reset()
    {
        foreach (var i in puzzle.Items) State.Placements[i.Id] = new();
        undo.Clear(); Changed?.Invoke();
    }
    void Unlock(string id)
    {
        if (!game.Achievements.Add(id)) return;
        game.AchievementDates[id] = DateTime.UtcNow; Achievement?.Invoke(id);
    }
    public static void Validate(SortingState? s, SortPuzzle? puzzle = null)
    {
        if (s == null) return;
        if (!Guid.TryParseExact(s.DeliveryId, "N", out _) || s.Pay is < 5 or > 8 || s.Earned < 0 || s.PaidItems == null || s.Placements == null
            || s.Placements.Count != 18 || !Enumerable.Range(0, 18).All(s.Placements.ContainsKey)
            || s.PaidItems.Any(i => i is < 0 or >= 18) || s.Earned != s.PaidItems.Count * s.Pay
            || s.Placements.Values.Any(p => p == null || p.Compartment is < -1 or > 5 || p.X is < 0 or > 8 || p.Y is < 0 or > 8 || p.Rotation is < 0 or > 3))
            throw new InvalidDataException("Ungültige Schubladendaten.");
        if (puzzle == null) return;
        // Structural occupancy is independent of the currently selected exact/free rule.
        var test = new GameState { Sorting = new SortingState { Placements = s.Placements } };
        var session = new SortingSession(test, puzzle);
        if (s.Placements.Any(p => !session.CanPlace(p.Key, p.Value))) throw new InvalidDataException("Waren überlappen oder passen nicht in ihre Fächer.");
    }
}

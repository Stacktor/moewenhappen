using System;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Moewenhappen.Core;

public sealed class SaveStore(string path)
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    public string? LastError { get; private set; }

    public GameState Load()
    {
        LastError = null;
        if (!File.Exists(path)) return new();
        try { return Read(path); }
        catch (Exception e) when (e is IOException or JsonException or InvalidDataException or UnauthorizedAccessException)
        {
            LastError = "Spielstand konnte nicht gelesen werden. Sicherung wird verwendet.";
            try { return Read(path + ".bak"); }
            catch { LastError = "Spielstand beschädigt. Ein neuer Spielstand wurde begonnen; die alte Datei bleibt als Sicherung erhalten."; return new(); }
        }
    }

    public static GameState Read(string source)
    {
        var state = JsonSerializer.Deserialize<GameState>(File.ReadAllText(source), Options);
        if (state is { Version: 1 })
        {
            var expanded = new int[8];
            if (state.Expansions?.Length != 3 || state.CompletedStations == null || state.Achievements == null) throw new InvalidDataException("Invalid legacy state");
            Array.Copy(state.Expansions, expanded, 3); state.Expansions = expanded;
            state.Version = 2; state.Name = "Mein Laden aus Alpha 0.1";
            foreach (int i in state.CompletedStations) if (i is >= 0 and < 3) state.StationShifts[i] = 1;
            if (state.CompletedStations.Contains(2)) state.UnlockedStation = 3;
        }
        if (state is {Version: 2}) state.Version = 3;
        if (state == null || state.Version != 3 || state.Coins < 0 || state.UnlockedStation is < 0 or > 7
            || state.Expansions?.Length != 8 || state.Expansions.Any(e => e is < 0 or > 3)
            || state.StationShifts?.Length != 8 || state.StationShifts.Any(e => e < 0)
            || state.Owned == null || state.Achievements == null || state.CompletedStations == null
            || state.PausedShifts == null || state.DailyStations == null || state.ClaimedTasks == null
            || state.Day < 1 || state.Name == null || state.Name.Length > 40
            || !float.IsFinite(state.PlayerX) || !float.IsFinite(state.PlayerY)
            || state.TotalSorted < 0 || state.TotalShifts < 0 || state.CursorColor == null
            || state.CursorColor.Length != 7 || state.CursorColor[0] != '#' || !state.CursorColor[1..].All(Uri.IsHexDigit)
            || state.Cursor is not ("standard" or "wing" or "fork" or "star" or "leaf"))
            throw new InvalidDataException("Invalid save version or state");
        foreach (var entry in state.PausedShifts) if (entry.Value == null || entry.Key != entry.Value.Station || entry.Key == state.Shift?.Station) throw new InvalidDataException("Duplicate department");
        foreach (var shift in state.PausedShifts.Values.Concat(state.Shift == null ? [] : new[] { state.Shift }))
        if (shift.Station is < 0 or > 7 || shift.Expansion is < 0 or > 3
            || shift.Items == null || shift.Items.Count is < 1 or > 1000 || shift.OpenBoxes == null
            || !double.IsFinite(shift.SecondsLeft) || shift.SecondsLeft < 0 || shift.Pay < 1 || shift.Bonus < 0
            || shift.Items.Where((item, index) => item == null || item.Id != index || item.Kind < 0
                || item.Kind >= new GameConfig().KindCounts[shift.Station] || !double.IsFinite(item.Progress) || item.Progress is < 0 or > 1
                || (item.Done && !item.Placed)).Any()
            || shift.Finished != shift.Items.All(i => i.Done))
            throw new InvalidDataException("Invalid shift state");
        ServiceSession.Validate(state);
        SortingSession.Validate(state.Sorting);
        return state;
    }

    public bool Write(GameState state)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(state, Options));
            // Never replace a valid backup with a corrupt primary file.
            if (File.Exists(path))
            {
                try { Read(path); File.Copy(path, path + ".bak", true); }
                catch (Exception e) when (e is JsonException or InvalidDataException) { File.Copy(path, path + ".corrupt", true); }
            }
            File.Move(temp, path, true);
            LastError = null;
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            LastError = "Speichern fehlgeschlagen. Bitte freien Speicher und Schreibrechte prüfen.";
            return false;
        }
    }
}

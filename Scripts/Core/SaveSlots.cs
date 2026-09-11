using System;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Moewenhappen.Core;

public sealed class Preferences
{
    public int LastSlot { get; set; } = 1;
    public int SoundVolume { get; set; } = 70;
    public int MusicVolume { get; set; } = 30;
    public int AtmosphereVolume { get; set; } = 20;
    public int ResolutionWidth { get; set; } = 1440;
    public string SeenVersion { get; set; } = "";
    public bool Fullscreen { get; set; }
    public bool Vsync { get; set; } = true;
    public bool ReducedMotion { get; set; }
    public bool ClickToWalk { get; set; } = true;
    public bool ShowHints { get; set; } = true;
    public bool AutoCheckUpdates { get; set; } = true;
}

public sealed class SaveSlots(string root)
{
    public string Root => root;
    public string? Error { get; private set; }
    public string PathFor(int slot, bool automatic = false)
    {
        if (slot is < 1 or > 3) throw new ArgumentOutOfRangeException(nameof(slot));
        return Path.Combine(root, $"slot-{slot}{(automatic ? ".auto" : "")}.json");
    }
    public bool Exists(int slot) => File.Exists(PathFor(slot)) || File.Exists(PathFor(slot, true));
    public GameState? Load(int slot, bool manualOnly = false)
    {
        Error = null;
        var paths = manualOnly ? new[] { PathFor(slot) } : new[] { PathFor(slot), PathFor(slot, true) }.OrderByDescending(p => File.Exists(p) ? File.GetLastWriteTimeUtc(p) : DateTime.MinValue).ToArray();
        foreach (var path in paths.Where(File.Exists))
        {
            try { return SaveStore.Read(path); }
            catch (Exception e) when (e is IOException or JsonException or InvalidDataException or UnauthorizedAccessException)
            {
                Error = "Ein Spielstand ist beschädigt. Eine gültige Sicherung wurde gesucht.";
                try { return SaveStore.Read(path + ".bak"); } catch { }
            }
        }
        if (paths.Any(File.Exists)) Error = "Dieser Spielstand konnte nicht geladen werden. Die Dateien bleiben erhalten.";
        return null;
    }
    public bool Save(int slot, GameState state, bool automatic)
    {
        state.SavedAtUtc = DateTime.UtcNow;
        var store = new SaveStore(PathFor(slot, automatic));
        bool ok = store.Write(state); Error = store.LastError; return ok;
    }
    public bool ImportLegacy(string legacy)
    {
        if (Enumerable.Range(1, 3).Any(Exists) || !File.Exists(legacy)) return false;
        try { var state = SaveStore.Read(legacy); return Save(1, state, false); }
        catch (Exception e) when (e is IOException or JsonException or InvalidDataException or UnauthorizedAccessException) { Error = "Der alte Spielstand konnte nicht importiert werden; er bleibt unverändert."; return false; }
    }
    public Preferences LoadPreferences()
    {
        try
        {
            var p = JsonSerializer.Deserialize<Preferences>(File.ReadAllText(Path.Combine(root, "settings.json"))) ?? new();
            p.LastSlot = Math.Clamp(p.LastSlot, 1, 3); p.SoundVolume = Math.Clamp(p.SoundVolume, 0, 100); p.MusicVolume = Math.Clamp(p.MusicVolume, 0, 100);
            return p;
        }
        catch { return new(); }
    }
    public bool SavePreferences(Preferences settings)
    {
        try
        {
            Directory.CreateDirectory(root);
            string file = Path.Combine(root, "settings.json");
            File.WriteAllText(file + ".tmp", JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(file + ".tmp", file, true); return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Error = "Einstellungen konnten nicht gespeichert werden."; return false; }
    }
}

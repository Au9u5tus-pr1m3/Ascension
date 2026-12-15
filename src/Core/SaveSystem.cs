using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Ascension.Core;

/// <summary>JSON save/load with a version number, a migration hook and the offline catch-up rule.</summary>
public static class SaveSystem
{
    public const int CurrentVersion = 2;

    public static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
    };

    /// <summary>
    /// Migration hook. Key = the version a save is coming FROM; the action edits the raw JSON so it matches version key + 1.
    /// Saves with no version count as 0. Add an entry whenever CurrentVersion is raised.
    /// </summary>
    public static readonly Dictionary<int, Action<JsonObject>> Migrations = new()
    {
        [0] = _ => { /* pre-release saves: nothing to change */ },
        // Version 2 added the Archive Vault. Older saves start with no batches woken.
        [1] = root => { if (root["Thinkers"] is not JsonObject) root["Thinkers"] = new JsonObject { ["BatchesWoken"] = 0 }; },
    };

    /// <summary>Stamps the save time and version, then returns the JSON text.</summary>
    public static string Save(GameState state, DateTime nowUtc)
    {
        state.Version = CurrentVersion;
        state.SavedUtc = nowUtc.ToUniversalTime();
        return JsonSerializer.Serialize(state, Options);
    }

    /// <summary>Parses a save, running migrations first. Throws InvalidDataException if the text is not a save.</summary>
    public static GameState Load(string json)
    {
        JsonObject root;
        try { root = JsonNode.Parse(json) as JsonObject ?? throw new InvalidDataException("Save is not a JSON object."); }
        catch (JsonException ex) { throw new InvalidDataException("Save file is not valid JSON.", ex); }

        int version = ReadVersion(root);
        while (version < CurrentVersion)
        {
            if (Migrations.TryGetValue(version, out var migrate)) migrate(root);
            version++;
            root["Version"] = version;
        }

        GameState? state;
        try { state = root.Deserialize<GameState>(Options); }
        catch (JsonException ex) { throw new InvalidDataException("Save file could not be read.", ex); }
        return state ?? throw new InvalidDataException("Save file is empty.");
    }

    private static int ReadVersion(JsonObject root)
    {
        try { return root["Version"]?.GetValue<int>() ?? 0; }
        catch (Exception e) when (e is InvalidOperationException or FormatException) { return 0; }
    }

    /// <summary>Writes the save to a path (via a temp file, so a crash cannot leave half a save).</summary>
    public static void SaveToFile(GameState state, string path, DateTime nowUtc)
    {
        string json = Save(state, nowUtc);
        string? dir = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        string tmp = path + ".tmp";
        File.WriteAllText(tmp, json);
        File.Move(tmp, path, overwrite: true);
    }

    public static GameState LoadFromFile(string path) => Load(File.ReadAllText(path));

    /// <summary>Real seconds that passed while the game was closed. Zero if the clock moved backwards.</summary>
    public static double OfflineSeconds(DateTime savedUtc, DateTime nowUtc)
    {
        if (savedUtc == default) return 0;
        double seconds = (nowUtc.ToUniversalTime() - savedUtc.ToUniversalTime()).TotalSeconds;
        return seconds > 0 && double.IsFinite(seconds) ? seconds : 0;
    }

    /// <summary>
    /// Offline catch-up: advances research clocks only (not open time, the in-world date or expeditions)
    /// by the real time since the save. Returns the scaled seconds applied.
    /// </summary>
    public static double ApplyOfflineCatchUp(GameState state, GameConfig config, ResearchSystem research, DateTime nowUtc)
    {
        double seconds = OfflineSeconds(state.SavedUtc, nowUtc) * Math.Max(0, config.DebugTimeScale);
        // Nothing was running, so there is no progress to report.
        if (state.Research.Active.Count == 0) return 0;
        research.Advance(seconds);
        return seconds;
    }
}

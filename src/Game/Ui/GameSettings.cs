using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace Ascension.Game.Ui;

/// <summary>How the player reaches room panels.</summary>
public enum PanelAccessMode
{
    /// <summary>Walk to a room and use it.</summary>
    Walk,
    /// <summary>Walk to rooms; once a room has been opened, Tab (the wrist console) can open it from anywhere.</summary>
    WristConsole,
    /// <summary>Tab opens a list of every room panel.</summary>
    Menu,
}

/// <summary>
/// Player preferences, kept apart from the save in user://settings.json: panel access mode, test speed,
/// and which rooms have been opened at least once (for the wrist console).
/// </summary>
public static class GameSettings
{
    public const string Path = "user://settings.json";

    private sealed class Data
    {
        public PanelAccessMode AccessMode { get; set; } = PanelAccessMode.Walk;
        /// <summary>True once the player has picked a mode (in Settings or from Atlas's question).</summary>
        public bool ModeChosen { get; set; }
        /// <summary>True once Atlas has asked which mode the player prefers.</summary>
        public bool ModePromptShown { get; set; }
        public double TestSpeed { get; set; } = 1;
        public List<string> Visited { get; set; } = new();
    }

    private static Data? _data;
    private static Data D => _data ??= Load();

    /// <summary>Raised after any setting changes.</summary>
    public static event Action? Changed;

    public static PanelAccessMode AccessMode => D.AccessMode;
    public static bool ModeChosen => D.ModeChosen;
    public static bool ModePromptShown => D.ModePromptShown;
    public static double TestSpeed => D.TestSpeed;
    public static IReadOnlyList<string> Visited => D.Visited;

    public static readonly double[] TestSpeeds = { 1, 10, 60 };

    public static string ModeName(PanelAccessMode m) => m switch
    {
        PanelAccessMode.Walk => "Walk to rooms",
        PanelAccessMode.WristConsole => "Walk, then wrist console",
        _ => "Open any panel from a menu",
    };

    public static string ModeBlurb(PanelAccessMode m) => m switch
    {
        PanelAccessMode.Walk => "Every room is used in person. Walk the Ark's decks and press E at a console.",
        PanelAccessMode.WristConsole => "Walk to a room once. After that, Tab opens your wrist console with every room you have used.",
        _ => "Tab opens a list of every room on the Ark. Walking is optional.",
    };

    public static void SetAccessMode(PanelAccessMode mode)
    {
        D.AccessMode = mode;
        D.ModeChosen = true;
        D.ModePromptShown = true;
        Save();
    }

    public static void MarkPromptShown()
    {
        D.ModePromptShown = true;
        Save();
    }

    public static void SetTestSpeed(double speed)
    {
        D.TestSpeed = speed;
        if (G.Session is not null) G.Session.Config.DebugTimeScale = speed;
        Save();
    }

    /// <summary>Remembers that a room's panel has been opened (for the wrist console).</summary>
    public static void MarkVisited(string panelId)
    {
        if (D.Visited.Contains(panelId)) return;
        D.Visited.Add(panelId);
        Save();
    }

    public static bool HasVisited(string panelId) => D.Visited.Contains(panelId);

    /// <summary>Applies stored values that live elsewhere (the test speed lives in the session config).</summary>
    public static void Apply()
    {
        if (G.Session is not null && D.TestSpeed > 0) G.Session.Config.DebugTimeScale = D.TestSpeed;
    }

    private static Data Load()
    {
        try
        {
            var text = G.ReadText(Path);
            return text is null ? new Data() : JsonSerializer.Deserialize<Data>(text) ?? new Data();
        }
        catch
        {
            return new Data();
        }
    }

    private static void Save()
    {
        try
        {
            using var f = FileAccess.Open(Path, FileAccess.ModeFlags.Write);
            f?.StoreString(JsonSerializer.Serialize(D));
        }
        catch (Exception e)
        {
            GD.PushWarning($"Settings could not be saved: {e.Message}");
        }
        Changed?.Invoke();
    }
}

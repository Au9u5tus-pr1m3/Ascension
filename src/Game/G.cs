using System;
using System.Text.Json;
using Ascension.Core;
using Godot;

namespace Ascension.Game;

/// <summary>UI-only progress that the core does not track (opening and guided walk).</summary>
public sealed class UiState
{
    public bool OpeningDone { get; set; }
    /// <summary>0 = not started, 1 = Grove, 2 = Research wing, 3 = Map room, 4 = Bridge, 5 = finished.</summary>
    public int GuidedWalkStep { get; set; }
    public bool FirstLifeShown { get; set; }
}

/// <summary>
/// Shared game context. Everything in src/Game reads the session from here.
/// Room ids: bridge, map, comms, lab, cradle, grove, hangar.
/// </summary>
public static class G
{
    public const string SavePath = "user://save.json";
    public const string UiPath = "user://ui_state.json";

    public static GameSession Session { get; private set; } = null!;
    public static UiState Ui { get; private set; } = new();
    public static bool IsNewGame { get; private set; }

    /// <summary>Raised when a room asks for its panel (room id).</summary>
    public static event Action<string>? PanelRequested;
    /// <summary>Raised when the open panel should close.</summary>
    public static event Action? PanelCloseRequested;
    /// <summary>Raised when a panel opens or closes (room id or null). The hub pauses movement while a panel is open.</summary>
    public static event Action<string?>? PanelChanged;
    /// <summary>Every core event, re-raised on the main thread once per frame.</summary>
    public static event Action<GameEvent>? CoreEvent;
    /// <summary>A line for Atlas to say (subtitle toast and comms log).</summary>
    public static event Action<string>? AtlasSaid;

    public static string? OpenPanelId { get; private set; }

    // Palette (dark sci-fi; cold green = hologram, warm green = real life).
    public static readonly Color Bg = new("05080d");
    public static readonly Color PanelBg = new("0c131c");
    public static readonly Color PanelEdge = new("2a3a4d");
    public static readonly Color Text = new("d6dde6");
    public static readonly Color TextDim = new("7f8c9b");
    public static readonly Color Bronze = new("c08a4a");
    public static readonly Color Copper = new("b5673a");
    public static readonly Color ColdGreen = new("7fe0c8");
    public static readonly Color WarmGreen = new("9be36b");
    public static readonly Color Warn = new("e0b050");
    public static readonly Color Danger = new("e06050");
    public static readonly Color DriveBlue = new("8fc8ff");

    public static void Boot()
    {
        var catalog = DestinationCatalog.FromJson(ReadText("res://data/exoplanets.json"), ReadText("res://data/galaxies.json"));
        var path = ProjectSettings.GlobalizePath(SavePath);
        if (FileAccess.FileExists(SavePath))
        {
            try
            {
                Session = GameSession.LoadFile(path, DateTime.UtcNow, catalog: catalog);
                IsNewGame = false;
            }
            catch (Exception e)
            {
                GD.PushWarning($"Save could not be loaded, starting a new game: {e.Message}");
                Session = GameSession.NewGame("First Light", (int)(Time.GetUnixTimeFromSystem() % int.MaxValue), catalog: catalog);
                IsNewGame = true;
            }
        }
        else
        {
            Session = GameSession.NewGame("First Light", (int)(Time.GetUnixTimeFromSystem() % int.MaxValue), catalog: catalog);
            IsNewGame = true;
        }
        Ui = LoadUi();
        if (IsNewGame) Ui = new UiState();
    }

    /// <summary>Returns the text of a res:// or user:// file, or null if missing.</summary>
    public static string? ReadText(string path)
    {
        if (!FileAccess.FileExists(path)) return null;
        using var f = FileAccess.Open(path, FileAccess.ModeFlags.Read);
        return f?.GetAsText();
    }

    public static void Save()
    {
        try
        {
            Session.SaveToFile(ProjectSettings.GlobalizePath(SavePath), DateTime.UtcNow);
            using var f = FileAccess.Open(UiPath, FileAccess.ModeFlags.Write);
            f?.StoreString(JsonSerializer.Serialize(Ui));
        }
        catch (Exception e)
        {
            GD.PushWarning($"Save failed: {e.Message}");
        }
    }

    private static UiState LoadUi()
    {
        try
        {
            var text = ReadText(UiPath);
            return text == null ? new UiState() : JsonSerializer.Deserialize<UiState>(text) ?? new UiState();
        }
        catch
        {
            return new UiState();
        }
    }

    public static void OpenPanel(string roomId) => PanelRequested?.Invoke(roomId);
    public static void ClosePanel() => PanelCloseRequested?.Invoke();

    internal static void NotifyPanelChanged(string? roomId)
    {
        OpenPanelId = roomId;
        PanelChanged?.Invoke(roomId);
    }

    /// <summary>Makes Atlas say a line for an event (null if he has nothing to say).</summary>
    public static string? Atlas(AtlasEvent ev, bool force = true)
    {
        var line = Session.RequestAtlasLine(ev, force);
        return line;
    }

    /// <summary>Shows any text as an Atlas line (used for scripted lines).</summary>
    public static void Say(string text) => AtlasSaid?.Invoke(text);

    internal static void Pump()
    {
        foreach (var e in Session.DrainEvents())
        {
            if (e is AtlasLine line) AtlasSaid?.Invoke(line.Text);
            CoreEvent?.Invoke(e);
        }
    }
}

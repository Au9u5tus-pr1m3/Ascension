using System.Text.Json;
using Godot;

namespace Ascension;

/// <summary>What he does with his hands on the ground: from the mouse and keys, or from a script that plays for him.</summary>
public static class LandKeys
{
    public static bool Auto, Scan, Hold, Jet; static bool _click, _drop, _stop;
    public static void Press() => _click = true; public static void PressDrop() => _drop = true; public static void PressStop() => _stop = true;
    static bool Once(ref bool b) { var v = b; b = false; return v; }
    /// <summary>Right button: the scanner is up.</summary>
    public static bool Scanning => Auto ? Scan : Input.IsActionPressed("grab_alt");
    /// <summary>Left button: his right hand.</summary>
    public static bool Clicked => Auto ? Once(ref _click) : Input.IsActionJustPressed("grab"); public static bool Held => Auto ? Hold : Input.IsActionPressed("grab");
    public static bool Jets => Auto ? Jet : Input.IsActionPressed("confirm"); public static bool Drop => Auto ? Once(ref _drop) : Input.IsActionJustPressed("alt");
    /// <summary>He wants to get up from what he is doing.</summary>
    public static bool Stop => Auto ? Once(ref _stop) : Input.IsActionJustPressed("use") || Input.GetVector("left", "right", "fwd", "back").Length() > 0.6f;
    public static void Clear() { Auto = Scan = Hold = Jet = _click = _drop = _stop = false; } /// <summary>Forget presses that came too early.</summary>
    public static void Clear_() => _click = _drop = _stop = false;
}

/// <summary>Atlas in his ear on the ground. Lines are in data/lines_land.json; each is said once a landing unless it is asked for again.</summary>
public static class LandTalk
{
    sealed record L(string Who, string Text); static Dictionary<string, L>? _own; static readonly HashSet<string> _said = new(); static ulong _last;
    public static void Fresh() => _said.Clear();
    static Dictionary<string, L> Own { get { if (_own != null) return _own; _own = new(); const string p = "res://data/lines_land.json"; if (Godot.FileAccess.FileExists(p)) { using var d = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(p)); foreach (var e in d.RootElement.EnumerateArray()) _own[e.GetProperty("id").GetString()!] = new(e.GetProperty("who").GetString()!, e.GetProperty("text").GetString()!); } return _own; } }
    public static bool Has(string id) => Say.I.Has(id) || Own.ContainsKey(id);
    /// <summary>Say a line now, or after what is being said.</summary>
    public static Task Line(string id) { _last = Time.GetTicksMsec(); if (Say.I.Has(id)) return Say.I.Line(id); if (Own.TryGetValue(id, out var l)) return Say.I.Raw(l.Who, l.Text); GD.PushWarning($"[land] no line {id}"); return Task.CompletedTask; }
    public static bool Once(string id) { if (_said.Contains(id) || !Has(id)) return false; _said.Add(id); _ = Line(id); return true; }
    /// <summary>One of a set (id_1, id_2, ...), not one he has heard on this landing while there are others. Quiet while someone speaks, unless it matters.</summary>
    public static bool Any(string set, bool now = false)
    {
        if (!now && Say.I.Busy) return false; var ids = Enumerable.Range(1, 12).Select(i => $"{set}_{i}").Where(Has).ToList(); if (ids.Count == 0) return Once(set); var fresh = ids.Where(i => !_said.Contains(i)).ToList(); if (fresh.Count == 0) { foreach (var i in ids) _said.Remove(i); fresh = ids; } var pick = fresh[Random.Shared.Next(fresh.Count)]; _said.Add(pick); _ = Line(pick); return true;
    }
    /// <summary>Seconds since anything was said here.</summary>
    public static double Quiet => (Time.GetTicksMsec() - _last) / 1000.0;
}

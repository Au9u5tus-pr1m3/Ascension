using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>Planting what came home, and the first thing to live.</summary>
public partial class GroveEnding : Node
{
    readonly ArkModule _grove; readonly TaskCompletionSource _planted = new(); public Task Planted => _planted.Task; UsePoint? _use;
    public GroveEnding(ArkModule grove) => _grove = grove;
    public override void _Ready()
    {
        _use = _grove.AddUse("plant", "Plant it", Plant, 2.0f);
        if (_use == null) { _use = new UsePoint { Label = "Plant it", Used = Plant, Reach = 2.6f, Position = new Vector3(0, 0, 14) }; _grove.AddChild(_use); }
    }
    async Task<float> Frame() { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); return (float)(GetProcessDeltaTime() * Say.Pace); }
    async Task Over(float s, Action<float> f) { float t = 0; while (t < 1) { t = Mathf.Min(1, t + await Frame() / s); f(t); } }
    async void Plant()
    {
        if (_use != null) _use.Enabled = false; Noah.I.CanMove = false; var h = _use?.Hand; if (h is { } t) Noah.I.Hand.Reach(t, "pinch"); Sfx.I.Play("cloth", -8); await Over(1.6f, _ => { }); Sfx.I.Play("leaf", -6); await Over(0.8f, _ => { }); Noah.I.Hand.Rest(); Noah.I.CanMove = true; _planted.TrySetResult();
    }
    /// <summary>What grows depends on what was brought back: more kinds and more knowledge give a fuller Grove.</summary>
    public async Task Grow()
    {
        var kinds = SurveyDirector.I?.Begun == true ? SurveyDirector.I.Result.Kinds() : new List<string>(); float full = Mathf.Clamp(0.45f + 0.12f * kinds.Count, 0.45f, 1f); Sfx.I.Play("life_first", 0); Sfx.I.Music("mus_grove", 5, -5);
        if (kinds.Count == 0) kinds.Add("fern"); int n = 0; foreach (var k in kinds.Take(6)) { float a = full * (n == 0 ? 1 : 0.8f); n++; await Late.Run(_grove, "Grow", k, a); }
        await Over(9, _ => { });
    }
    /// <summary>The closing card: a few plain figures, then the ship is his to walk.</summary>
    public async Task Card()
    {
        var s = Game.I.S; var c = new EndCard(); Hud.I.AddChild(c); var r = SurveyDirector.I?.Begun == true ? SurveyDirector.I.Result : null; int lost = s.Survey?.Losses.Count ?? 0, jobs = s.Jobs.Quality.Count;
        c.Rows = new() { ("Days away", $"{s.Clock.Days:0}"), ("Worlds studied", $"{s.Survey?.Worlds.Count(w => w.Scans.Count > 0) ?? 0} of 4"), ("Living kinds brought home", $"{r?.Kinds().Count ?? 0}"), ("Knowledge", $"{s.Stores.Knowledge:0}"), ("Landing craft lost", $"{lost}"), ("Jobs done on the way", $"{jobs} of 6") };
        await Over(13, _ => { }); c.Leave(); await Over(1.5f, _ => { });
    }
}

/// <summary>Reads the kinds of life that came home, whatever the survey calls them.</summary>
static class ResultWords
{
    public static List<string> Kinds(this Ascension.Core.Survey.SurveyResult r)
    {
        foreach (var n in new[] { "Kinds", "Pieces", "Life", "LifePieces" }) { var p = r.GetType().GetProperty(n)?.GetValue(r); if (p is IEnumerable<string> l) return l.Distinct().ToList(); if (p is System.Collections.IEnumerable e and not string) return e.Cast<object>().Select(x => x.GetType().GetProperty("Kind")?.GetValue(x)?.ToString() ?? x.GetType().GetProperty("Form")?.GetValue(x)?.ToString() ?? x.ToString() ?? "").Where(x => x != "").Distinct().ToList(); }
        return new();
    }
}

public sealed partial class EndCard : Control
{
    public List<(string k, string v)> Rows = new(); float _t, _a; bool _out;
    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; }
    public void Leave() => _out = true;
    public override void _Process(double d) { _t += (float)d; _a = Mathf.MoveToward(_a, _out ? 0 : 1, (float)d * 0.8f); QueueRedraw(); if (_out && _a <= 0) QueueFree(); }
    public override void _Draw()
    {
        float u = Size.Y / 1080f; float x = 96 * u, y = Size.Y * 0.36f; for (int i = 0; i < 24; i++) DrawRect(new Rect2(i * 34 * u, 0, 34 * u + 1, Size.Y), new Color(0.01f, 0.008f, 0.006f, 0.78f * _a * (1 - i / 24f)));
        DrawString(Hud.SansBold, new Vector2(x, y), "The first expedition", HorizontalAlignment.Left, -1, (int)(46 * u), Hud.Pale with { A = _a }); DrawLine(new Vector2(x, y + 22 * u), new Vector2(x + 420 * u * Mathf.Min(1, _t), y + 22 * u), Hud.Amber with { A = _a }, 2 * u, true);
        for (int i = 0; i < Rows.Count; i++) { float k = Mathf.Clamp(_t * 1.3f - 0.8f - i * 0.45f, 0, 1) * _a; DrawString(Hud.Sans, new Vector2(x, y + (72 + i * 42) * u), Rows[i].k, HorizontalAlignment.Left, -1, (int)(22 * u), Hud.Dim with { A = k }); DrawString(Hud.Mono, new Vector2(x + 330 * u, y + (72 + i * 42) * u), Rows[i].v, HorizontalAlignment.Left, -1, (int)(23 * u), Hud.Pale with { A = k }); }
    }
}

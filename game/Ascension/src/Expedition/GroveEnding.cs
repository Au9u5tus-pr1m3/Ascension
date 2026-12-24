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
        TakeVial();
    }
    async Task<float> Frame() { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); return (float)(GetProcessDeltaTime() * Say.Pace); }
    async Task Over(float s, Action<float> f) { float t = 0; while (t < 1) { t = Mathf.Min(1, t + await Frame() / s); f(t); } }
    static float Ease(float t) => t * t * (3 - 2 * t);
    async void Plant()
    {
        var n = Noah.I; if (_use != null) _use.Enabled = false;
        try
        {
            if (Body is { } b && _vial is { } vial) await SetIn(n, b, vial);
            else { n.CanMove = false; if (_use?.Hand is { } t) n.Hand.Reach(t, "pinch"); Sfx.I.Play("cloth", -8); await Over(1.6f, _ => { }); Sfx.I.Play("leaf", -6); await Over(0.8f, _ => { }); n.Hand.Rest(); }
        }
        catch (ObjectDisposedException) { return; }
        n.Drive = null; n.CanMove = n.CanLook = n.CanUse = true; n.HandsFull = false; _planted.TrySetResult();
    }

    // ------------------------------------------------ what he carries in, and how he sets it into the ground
    static NoahBody? Body => NoahBody.Real ? Noah.I?.Body : null; Node3D? _vial, _seed; OmniLight3D? _shine; static readonly Color Living = new(0.62f, 0.95f, 0.30f);
    /// <summary>In the Grove's own measure: the soil just inside the rim of the vessel, where he stands for it, up to where the unseen wall lets him and then right up to the rail, with his right shoulder before the place, and where he looks. From where he is offered it his arm does not reach.</summary>
    static readonly Vector3 Soil = new(-3.45f, 0.963f, 14.06f), Rail = new(-2.78f, 0, 14.285f), Close = new(-2.96f, 0, 14.285f), Eyes = new(-3.45f, 0.99f, 14.27f);
    /// <summary>The middle of the vessel, where the first green comes up (the soil's own starting point), and where his eyes rest while it does.</summary>
    static readonly Vector3 Middle = new(-3.92f, 0.99f, 14.26f), Wait = new(-4.02f, 1.10f, 14.22f);

    /// <summary>He takes it out when he is told where it goes, and holds it up before him on the way.</summary>
    void TakeVial()
    {
        const string path = "res://assets/models/props/seed_vial.glb"; if (Body is not { } b || !ResourceLoader.Exists(path) || Keep.Load<PackedScene>(path) is not { } p) return;
        _vial = p.Instantiate<Node3D>(); _vial.Name = "SeedVial"; Mats.Dress(_vial); foreach (var m in _vial.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>()) m.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        _seed = _vial.FindChild("glow_seed", true, false) as Node3D; _shine = new OmniLight3D { OmniRange = 0.9f, OmniAttenuation = 1.4f, LightEnergy = 0.35f, LightColor = Living, ShadowEnabled = false, LightVolumetricFogEnergy = 0.4f, Position = new Vector3(0, 0.07f, 0) }; _vial.AddChild(_shine);
        Noah.I.HandsFull = true; b.Hold(false, _vial, "raise"); Sfx.I.Play("cloth", -12);
    }
    public override void _ExitTree() { if (_vial != null && IsInstanceValid(_vial)) { Body?.Hold(false, null); _vial.QueueFree(); _vial = null; if (Noah.I is { } n) n.HandsFull = false; } }

    static void Gaze(Noah n, Vector3 at, float k) { var v = at - n.Eye.GlobalPosition; k = 1 - Mathf.Exp(-k); n.Look = new Vector2(Mathf.LerpAngle(n.Look.X, Mathf.Atan2(-v.X, -v.Z), k), Mathf.Lerp(n.Look.Y, Mathf.Atan2(v.Y, new Vector2(v.X, v.Z).Length()), k)); }
    /// <summary>A step that no wall is asked about, made in the physics step so that it is drawn evenly.</summary>
    async Task Shift(Noah n, Vector3 to, float s) { var a = n.GlobalPosition; for (float t = 0; t < 1;) { await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); t = Mathf.Min(1, t + (float)(GetPhysicsProcessDeltaTime() * Say.Pace) / s); n.GlobalPosition = a.Lerp(to, Ease(t)); } }
    async Task SetIn(Noah n, NoahBody b, Node3D vial)
    {
        var soil = _grove.GlobalTransform * Soil; var rail = _grove.GlobalTransform * Rail; var eyes = _grove.GlobalTransform * Eyes; n.CanLook = n.CanUse = false;
        // up to the rail, his eyes on the place
        for (float t = 0; t < 2.6f;)
        {
            float d = await Frame(); t += d; Gaze(n, eyes, d * 4); var v = (rail - n.GlobalPosition) with { Y = 0 }; float far = v.Length(); if (far < 0.03f && t > 0.9f) break;
            var w = far < 0.01f ? Vector3.Zero : new Basis(Vector3.Up, -n.Look.X) * (v / far * Mathf.Clamp(far / 0.5f, 0.15f, 0.7f)); n.Drive = new Vector2(w.X, w.Z);
        }
        n.Drive = Vector2.Zero; n.SetPhysicsProcess(false); n.Velocity = Vector3.Zero; var back = n.GlobalPosition; var close = Shift(n, (_grove.GlobalTransform * Close) with { Y = back.Y }, 0.9f);
        // what the hand is told is its wrist: a palm's length behind the grip, and a palm's thickness beside it
        static Transform3D Wrist(Basis r, Vector3 palm) => new(r, palm + r.Z * 0.082f + r.Y * 0.030f); var to = eyes - n.GlobalPosition; var held = new Basis(Vector3.Up, Mathf.Atan2(-to.X, -to.Z)) * new Basis(Vector3.Right, -0.30f) * new Basis(Vector3.Back, -1.15f);
        Transform3D Over_(float up) => Wrist(held, soil + new Vector3(0, 0.086f + up, 0)); var r0 = vial.GlobalBasis.Orthonormalized() * new Basis(Vector3.Back, -1.15f) * new Basis(Vector3.Right, 0.22f); var from = Wrist(r0, vial.GlobalPosition);
        Sfx.I.Play("cloth", -8); await Over(1.1f, k => { Gaze(n, eyes, 0.05f); b.HandTo(false, from.InterpolateWith(Over_(0.12f), Ease(k)), "grip", 0.05f); });
        await Over(0.8f, k => b.HandTo(false, Over_(0.12f * (1 - Ease(k))), "grip", 0.05f)); Sfx.I.Play("leaf", -6);
        // what lives in it goes down into the ground
        var spark = new OmniLight3D { OmniRange = 1.5f, OmniAttenuation = 1.3f, LightEnergy = 0, LightColor = Living, ShadowEnabled = false, LightVolumetricFogEnergy = 0.6f }; _grove.AddChild(spark); spark.GlobalPosition = soil + new Vector3(0, 0.035f, 0); var home = _seed?.Position ?? Vector3.Zero; float lit = _shine?.LightEnergy ?? 0;
        await Over(1.6f, k =>
        {
            float e = Ease(k); if (_seed != null) { _seed.Position = home + new Vector3(0, -0.018f * e, 0); _seed.Scale = Vector3.One * Mathf.Max(0.02f, 1 - Mathf.Clamp(e * 1.6f, 0, 1)); }
            if (_shine != null) { _shine.Position = new Vector3(0, 0.07f - 0.13f * e, 0); _shine.LightEnergy = lit * (1 - Mathf.Clamp((k - 0.6f) / 0.4f, 0, 1)); } spark.LightEnergy = 0.7f * Mathf.Clamp((k - 0.4f) / 0.6f, 0, 1);
        });
        if (_seed != null) _seed.Visible = false; await Over(0.5f, _ => { });
        // the empty glass goes away, and the light runs on under the soil to the middle, where the first green will come up. His eyes go with it
        await Over(0.7f, k => b.HandTo(false, Over_(0.14f * Ease(k)), "grip", 0.05f)); b.Hold(false, vial, "low"); b.HandTo(false, null, "rest", 0.6f);
        var mid = _grove.GlobalTransform * Middle; var run = spark.CreateTween(); run.TweenProperty(spark, "global_position", mid, 2.6f / Say.Pace).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut); run.Parallel().TweenProperty(spark, "light_energy", 1.0f, 2.6f / Say.Pace); run.TweenInterval(7); run.TweenProperty(spark, "light_energy", 0f, 6); run.TweenCallback(Callable.From(spark.QueueFree));
        var look = Follow(n, eyes, _grove.GlobalTransform * Wait, 2.8f); await close; await Shift(n, back, 0.9f); n.SetPhysicsProcess(true); await look; b.Hold(false, null); vial.QueueFree(); _vial = null;
    }
    /// <summary>His eyes go from one place to another and stay on it.</summary>
    async Task Follow(Noah n, Vector3 a, Vector3 to, float s) { for (float t = 0; t < 1;) { float d = await Frame(); t = Mathf.Min(1, t + d / s); Gaze(n, a.Lerp(to, Ease(t)), d * 6); } }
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
    public List<(string k, string v)> Rows = new(); float _t, _a; bool _out, _right;
    public override void _Ready() { _right = Noah.I is { Behind: true };      // seen from behind he stands on the left of the picture
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; }
    public void Leave() => _out = true;
    public override void _Process(double d) { _t += (float)d; _a = Mathf.MoveToward(_a, _out ? 0 : 1, (float)d * 0.8f); QueueRedraw(); if (_out && _a <= 0) QueueFree(); }
    public override void _Draw()
    {
        float u = Size.Y / 1080f; float x = _right ? Size.X - 610 * u : 96 * u, y = Size.Y * (_right ? 0.36f : 0.13f);      // through his own eyes the glass on its arm hangs lower down on this side
        if (_right) DrawSetTransform(new Vector2(Size.X, 0), 0, new Vector2(-1, 1)); Hud.ShadeLeft(this, 1000 * u, 0.92f * _a); DrawSetTransform(Vector2.Zero);
        DrawString(Hud.SansBold, new Vector2(x, y), "The first expedition", HorizontalAlignment.Left, -1, (int)(46 * u), Hud.Pale with { A = _a }); DrawLine(new Vector2(x, y + 22 * u), new Vector2(x + 420 * u * Mathf.Min(1, _t), y + 22 * u), Hud.Amber with { A = _a }, 2 * u, true);
        for (int i = 0; i < Rows.Count; i++) { float k = Mathf.Clamp(_t * 1.3f - 0.8f - i * 0.45f, 0, 1) * _a; DrawString(Hud.Sans, new Vector2(x, y + (72 + i * 42) * u), Rows[i].k, HorizontalAlignment.Left, -1, (int)(22 * u), Hud.Dim with { A = k }); DrawString(Hud.Mono, new Vector2(x + 330 * u, y + (72 + i * 42) * u), Rows[i].v, HorizontalAlignment.Left, -1, (int)(23 * u), Hud.Pale with { A = k }); }
    }
}

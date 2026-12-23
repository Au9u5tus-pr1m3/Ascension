using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>The ship on one sheet: three hulls, the paths cut through them, where he is and where he is wanted. Pick a stop to ride the service sled there.</summary>
public partial class ShipMap : CanvasLayer
{
    public static ShipMap? I { get; private set; } MapSheet _s = null!; public bool Shown => _s.Open;
    public override void _EnterTree() => I = this; public override void _ExitTree() { if (I == this) I = null; }
    public override void _Ready() { Layer = 40; _s = new MapSheet(); AddChild(_s); }
    public override void _Process(double delta)
    {
        if (Shot.I.Arg("map") != "" && !_s.Open) _s.Toggle(true);
        if (Input.IsActionJustPressed("map") && !GetTree().Paused && !Choose.IsOpen) { if (_s.Open) _s.Toggle(false); else if (Game.I.Stage > Stage.Waking && Noah.I is { HasControl: true }) _s.Toggle(true); }
        else if (_s.Open && Input.IsActionJustPressed("cancel")) _s.Toggle(false);
    }
    /// <summary>Ride there: a short dark, the sound of the sled, and he steps off at the stop.</summary>
    public static async void Ride(string place)
    {
        if (Ark.I is not { } ark || !ark.Places.TryGetValue(place, out var m) || Noah.I is not { } n) return; n.CanMove = n.CanUse = false; Sfx.I.Play("sled_start", -4); var run = Sfx.I.Swell("sled_loop", -6, 1.1f); await Hud.I.Fade(1, 0.8f); await ark.ToSignal(ark.GetTree().CreateTimer(0.7), SceneTreeTimer.SignalName.Timeout);
        var slot = Ark.Map.First(s => s.Key == place); var b = new Basis(Vector3.Up, Mathf.DegToRad(slot.Yaw)); var (at, yaw) = place switch { "glass_bridge" => (slot.At + new Vector3(0.9f, 0.02f, -1.5f), 0f), "grove" => (slot.At + new Vector3(0, 0.02f, 1.0f), 180f), "cabin" => (slot.At + new Vector3(-0.3f, 0.02f, 7f), 90f), "crown" => (new Vector3(0.35f, 0.02f, -5f), 0f), "waking_pod" => (new Vector3(26, 0.02f, 0.4f), 0f), _ => (slot.At + b * new Vector3(0, 0.02f, slot.Id == "node" ? 0 : 0.7f), slot.Yaw + 180f) };
        n.Place(at, yaw); Sfx.I.Fade(run, 0.6f); Sfx.I.Play("sled_stop", -4); await ark.ToSignal(ark.GetTree().CreateTimer(0.8), SceneTreeTimer.SignalName.Timeout); n.CanMove = n.CanUse = true; await Hud.I.Fade(0, 0.9f);
    }
}

sealed partial class MapSheet : Control
{
    public bool Open; float _a; string _pick = ""; float _t; readonly Dictionary<string, Vector2> _at = new(); bool _clean;
    static readonly Dictionary<string, string> Names = new() { ["glass_bridge"] = "Bridge", ["crown"] = "Crown", ["mind_archive"] = "Mind archive", ["fibre_arch"] = "Fibre arch", ["gyroscope"] = "Gyroscope", ["switchgear"] = "Switchgear", ["magnetic_spine"] = "Magnetic spine", ["reactor_shield"] = "Reactor shield", ["cabin"] = "Cabin", ["airlock"] = "Airlock", ["lab_windows"] = "Lab", ["seed_vault"] = "Seed vault", ["grove"] = "Grove", ["waking_pod"] = "Pod", ["fabrication"] = "Fabrication", ["scrap_recovery"] = "Scrap recovery", ["crawler_bay"] = "Crawler bay", ["hangar"] = "Hangar", ["heat_exchange"] = "Heat exchange", ["fuel_tanks"] = "Fuel tanks" };
    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; Visible = false; }
    public void Toggle(bool on) { if (on == Open) return; Open = on; Sfx.I.Play(on ? "ui_select" : "ui_back", -12, 1, "Ui"); if (on) { _pick = ""; Noah.I.CanLook = Noah.I.CanMove = Noah.I.CanUse = false; Input.MouseMode = Input.MouseModeEnum.Confined; } else { Noah.I.CanLook = Noah.I.CanMove = Noah.I.CanUse = true; Input.MouseMode = Input.MouseModeEnum.Captured; } }
    Vector2 P(Vector3 w) { float u = Size.Y / 1080f; return new Vector2(Size.X / 2 + (w.Z - 40) * 10.2f * u, Size.Y * 0.5f - w.X * 7.6f * u * -1); }
    Vector3 Mid(Ark.Slot s) => s.Id switch { "node" => s.At, "glass_bridge" => s.At + new Vector3(0, 0, -14), "crown" => s.At + new Vector3(8.5f, 0, 0), "waking_pod" => s.At + new Vector3(0, 0, -3), "cabin" => s.At + new Vector3(-7f, 0, 7), _ => s.At + new Basis(Vector3.Up, Mathf.DegToRad(s.Yaw)) * new Vector3(0, 0, s.Length / 2) };

    public override void _Process(double d)
    {
        _t += (float)d; _a = Mathf.MoveToward(_a, Open ? 1 : 0, (float)d * 5); Visible = _a > 0.01f; if (!Visible) return; QueueRedraw(); if (!Open) return;
        var m = GetLocalMousePosition(); if (Input.GetLastMouseVelocity().Length() > 3) { string was = _pick; float best = 46 * Size.Y / 1080f; _pick = ""; foreach (var (k, p) in _at) if (Names.ContainsKey(k) && m.DistanceTo(p) < best) { best = m.DistanceTo(p); _pick = k; } if (_pick != was && _pick != "") Sfx.I.Play("ui_move", -16, 1, "Ui"); }
        var s = new Vector2(Input.GetAxis("left", "right"), Input.GetAxis("fwd", "back")); if ((Input.IsActionJustPressed("left") || Input.IsActionJustPressed("right") || Input.IsActionJustPressed("fwd") || Input.IsActionJustPressed("back")) && s.LengthSquared() > 0.1f) { var from = _pick != "" && _at.TryGetValue(_pick, out var q) ? q : _at.GetValueOrDefault(Ark.I!.Here, Size / 2); float bs = float.MaxValue; string to = _pick; foreach (var (k, p) in _at) { if (!Names.ContainsKey(k) || k == _pick) continue; var v = p - from; float along = v.Dot(s.Normalized()); if (along < 4) continue; float sc = v.Length() + (v - s.Normalized() * along).Length() * 2; if (sc < bs) { bs = sc; to = k; } } _pick = to; Sfx.I.Play("ui_move", -14, 1, "Ui"); }
        if (_pick != "" && CanRide && (Input.IsActionJustPressed("grab") || Input.IsActionJustPressed("use") || Input.IsActionJustPressed("confirm")) && _pick != Ark.I!.Here) { var p = _pick; Toggle(false); ShipMap.Ride(p); }
    }
    static bool CanRide => Game.I.Stage is not (Stage.Waking or Stage.FirstWalk);

    public override void _Draw()
    {
        if (Ark.I is not { } ark) return; float u = Size.Y / 1080f, a = _a * _a * (3 - 2 * _a); DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.012f, 0.010f, 0.009f, 0.88f * a));
        // the three hulls, drawn as long cut shapes
        void Hull(float x, float z0, float z1, float w, float nose) { var pts = new List<Vector2> { P(new(x - w, 0, z0 + nose)), P(new(x - w * 0.3f, 0, z0)), P(new(x + w * 0.3f, 0, z0)), P(new(x + w, 0, z0 + nose)), P(new(x + w, 0, z1 - 6)), P(new(x + w * 0.6f, 0, z1)), P(new(x - w * 0.6f, 0, z1)), P(new(x - w, 0, z1 - 6)) }; DrawColoredPolygon(pts.ToArray(), new Color(0.10f, 0.085f, 0.07f, 0.55f * a)); pts.Add(pts[0]); DrawPolyline(pts.ToArray(), Hud.Dim with { A = 0.35f * a }, 1.3f, true); }
        Hull(-28, -12, 118, 9, 10); Hull(26, -12, 118, 9, 10); Hull(0, -38, 122, 8, 9);
        _at.Clear(); foreach (var s in Ark.Map) _at[s.Key] = P(Mid(s));
        // paths
        foreach (var s in Ark.Map) { if (s.Id == "node" || s.Key is "crown" or "cabin" or "waking_pod") continue; var b = new Basis(Vector3.Up, Mathf.DegToRad(s.Yaw)); var p0 = P(s.At); var p1 = P(s.At + b * new Vector3(0, 0, s.Id == "glass_bridge" ? -26 : s.Length)); bool shut = Ark.ClosedWays.Any(c => c.Item1 == s.Key || c.Item2 == s.Key); DrawLine(p0, p1, Hud.Pale with { A = (shut ? 0.08f : 0.32f) * a }, 5 * u, true); }
        DrawLine(P(new(0, 0, -5)), _at["crown"], Hud.Pale with { A = 0.22f * a }, 2 * u, true); DrawLine(P(new(-26, 0, 9)), _at["cabin"], Hud.Pale with { A = 0.22f * a }, 3 * u, true); foreach (var s in Ark.Map) if (s.Id == "node") DrawCircle(P(s.At), 5 * u, new Color(0.42f, 0.38f, 0.33f, a));
        // the way to go
        if (ark.Goal != "" && ark.Here != "") { var r = Ark.Route(ark.Here, ark.Goal).Select(k => _at[k]).ToArray(); if (r.Length > 1) { DrawPolyline(r, Hud.Amber with { A = 0.28f * a }, 7 * u, true); float len = 0; for (int i = 1; i < r.Length; i++) len += r[i].DistanceTo(r[i - 1]); float q = Mathf.PosMod(_t * 170 * u, Mathf.Max(1, len)); for (int i = 1; i < r.Length; i++) { float l = r[i].DistanceTo(r[i - 1]); if (q <= l) { DrawCircle(r[i - 1].Lerp(r[i], q / l), 5 * u, Hud.Amber with { A = a }); break; } q -= l; } } }
        var open = Expedition.I?.Open.Select(j => Expedition.PlaceOf[j]).ToHashSet() ?? new();
        foreach (var (k, name) in Names)
        {
            var p = _at[k]; bool here = k == ark.Here, want = k == ark.Goal || open.Contains(k), pick = k == _pick; float r = (pick ? 9 : 6) * u; DrawCircle(p, r + 3 * u, new Color(0.02f, 0.017f, 0.015f, a)); DrawArc(p, r, 0, Mathf.Tau, 32, (want || pick ? Hud.Amber : Hud.Pale) with { A = a * (want || pick || here ? 1 : 0.6f) }, 2 * u, true); if (want) DrawArc(p, r + (6 + 8 * Mathf.PosMod(_t * 0.7f, 1)) * u, 0, Mathf.Tau, 32, Hud.Amber with { A = a * (1 - Mathf.PosMod(_t * 0.7f, 1)) * 0.7f }, 1.5f, true);
            bool up = (k is "mind_archive" or "gyroscope" or "magnetic_spine" or "glass_bridge" or "grove" or "airlock" or "fabrication" or "crawler_bay" or "heat_exchange"); int fs = (int)((pick ? 20 : 17) * u); DrawString(Hud.Sans, p + new Vector2(-120 * u, (up ? -18 : 32) * u), name, HorizontalAlignment.Center, 240 * u, fs, (pick || want ? Hud.Amber : here ? Hud.Pale : Hud.Dim) with { A = a });
        }
        // Noah
        if (Noah.I is { } n) { var p = P(n.GlobalPosition with { Y = 0 }); if (ark.Here == "crown") p = _at["crown"]; float yaw = n.Look.X; var f = new Vector2(-Mathf.Cos(yaw), -Mathf.Sin(yaw)); var side = f.Orthogonal(); DrawColoredPolygon(new[] { p + f * 13 * u, p - f * 7 * u + side * 7 * u, p - f * 3 * u, p - f * 7 * u - side * 7 * u }, new Color("#9fc4d8") with { A = a }); }
        DrawString(Hud.SansBold, new Vector2(72, 96) * u, "The Ark", HorizontalAlignment.Left, -1, (int)(36 * u), Hud.Pale with { A = a }); DrawString(Hud.Sans, new Vector2(72, 128) * u, "Bow to the left, stern to the right", HorizontalAlignment.Left, -1, (int)(18 * u), Hud.Dim with { A = a });
        string foot = _pick == "" ? (CanRide ? "Pick a stop to ride the service sled there" : "Follow the lamps") : _pick == ark.Here ? $"{Names[_pick]}: you are here" : CanRide ? $"{Names[_pick]}: E or click to ride there" : Names[_pick]; DrawString(Hud.Sans, new Vector2(0, Size.Y - 78 * u), foot, HorizontalAlignment.Center, Size.X, (int)(21 * u), (_pick == "" ? Hud.Dim : Hud.Amber) with { A = a }); DrawString(Hud.Sans, new Vector2(0, Size.Y - 46 * u), "Tab to close", HorizontalAlignment.Center, Size.X, (int)(16 * u), Hud.Dim with { A = a * 0.8f });
    }
}

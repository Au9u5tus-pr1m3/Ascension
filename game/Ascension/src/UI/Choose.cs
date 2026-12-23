using Godot;

namespace Ascension;

/// <summary>A short row of choices, low in the picture. Pick with the pointer, or left and right and the use key.</summary>
public sealed partial class Choose : Control
{
    public sealed record Option(string Head, string Body, string Foot = "", bool Enabled = true);
    static Choose? _open; public static bool IsOpen => _open != null;
    string _title = ""; Option[] _o = []; int _at; float _in; bool _out; TaskCompletionSource<int> _done = new(); Rect2[] _r = []; Input.MouseModeEnum _mouse; int _auto = -1; bool _pointer;

    /// <summary>Ask, and wait for an answer. Returns the index picked.</summary>
    public static Task<int> Ask(string title, params Option[] options)
    {
        _open?.Finish(_open._at); var c = new Choose { _title = title, _o = options, _mouse = Input.MouseMode }; c._at = Mathf.Max(0, Array.FindIndex(options, o => o.Enabled)); if (options.Length == 3 && options[1].Enabled) c._at = 1;
        Hud.I.AddChild(c); _open = c; Input.MouseMode = Input.MouseModeEnum.Confined; Sfx.I.Play("ui_objective", -12, 1.1f, "Ui"); return c._done.Task;
    }
    /// <summary>Answer for the player (scripted playthroughs).</summary>
    public static void Pick(int i) { if (_open != null) _open._auto = i; }
    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; ProcessMode = ProcessModeEnum.Always; }
    void Finish(int i) { if (_out) return; _out = true; if (_open == this) _open = null; Input.MouseMode = _mouse; Sfx.I.Play("ui_select", -6, 1, "Ui"); _done.TrySetResult(i); }

    public override void _Process(double delta)
    {
        float d = (float)delta; _in = Mathf.MoveToward(_in, _out ? 0 : 1, d * (_out ? 5 : 3)); QueueRedraw(); if (_out) { if (_in <= 0) QueueFree(); return; }
        if (_in < 0.9f) return; int was = _at;
        if (Input.IsActionJustPressed(Nm.Of("left")) || Input.IsActionJustPressed(Nm.Of("look_left"))) { _pointer = false; Step(-1); }
        if (Input.IsActionJustPressed(Nm.Of("right")) || Input.IsActionJustPressed(Nm.Of("look_right"))) { _pointer = false; Step(1); }
        var m = GetLocalMousePosition(); if (Input.GetLastMouseVelocity().Length() > 5) _pointer = true; bool over = false; if (_pointer) for (int i = 0; i < _r.Length; i++) if (_r[i].HasPoint(m) && _o[i].Enabled) { _at = i; over = true; }
        if (was != _at) Sfx.I.Play("ui_move", -14, 1, "Ui");
        if (_auto >= 0) { Finish(Mathf.Clamp(_auto, 0, _o.Length - 1)); return; }
        if ((Input.IsActionJustPressed(Nm.Of("use")) || Input.IsActionJustPressed(Nm.Of("confirm")) || (Input.IsActionJustPressed(Nm.Of("grab")) && over)) && _o[_at].Enabled) Finish(_at);
    }
    void Step(int s) { for (int i = 0; i < _o.Length; i++) { _at = Mathf.PosMod(_at + s, _o.Length); if (_o[_at].Enabled) return; } }

    public override void _Draw()
    {
        float u = Size.Y / 1080f, a = _in * _in * (3 - 2 * _in), w = 330 * u, h = 168 * u, gap = 18 * u; int n = _o.Length; float x0 = (Size.X - n * w - (n - 1) * gap) / 2, y = Size.Y * 0.63f + (1 - a) * 18 * u; _r = new Rect2[n];
        var fade = new Color(0.02f, 0.017f, 0.014f, 0.62f * a); DrawRect(new Rect2(0, y - 78 * u, Size.X, h + 150 * u), fade);
        DrawString(Hud.SansBold, new Vector2(0, y - 26 * u), _title, HorizontalAlignment.Center, Size.X, (int)(27 * u), Hud.Pale with { A = a });
        for (int i = 0; i < n; i++)
        {
            var r = _r[i] = new Rect2(x0 + i * (w + gap), y, w, h); bool on = i == _at; float e = _o[i].Enabled ? 1 : 0.35f; float cut = 14 * u;
            Vector2[] P = { r.Position + new Vector2(cut, 0), new(r.End.X, r.Position.Y), new(r.End.X, r.End.Y - cut), new(r.End.X - cut, r.End.Y), new(r.Position.X, r.End.Y), new(r.Position.X, r.Position.Y + cut) };
            DrawColoredPolygon(P, new Color(on ? 0.16f : 0.055f, on ? 0.105f : 0.048f, on ? 0.05f : 0.04f, 0.92f * a)); DrawPolyline(P.Append(P[0]).ToArray(), (on ? Hud.Amber : Hud.Dim) with { A = a * (on ? 0.95f : 0.35f) * e }, on ? 2f * u : 1.2f, true);
            DrawString(Hud.SansBold, r.Position + new Vector2(22, 40) * u, _o[i].Head, HorizontalAlignment.Left, w - 44 * u, (int)(24 * u), (on ? Hud.Amber : Hud.Pale) with { A = a * e });
            DrawMultilineString(Hud.Sans, r.Position + new Vector2(22, 70) * u, _o[i].Body, HorizontalAlignment.Left, w - 44 * u, (int)(18 * u), 3, Hud.Pale with { A = a * e * 0.86f });
            if (_o[i].Foot != "") DrawString(Hud.Mono, new Vector2(r.Position.X + 22 * u, r.End.Y - 16 * u), _o[i].Foot, HorizontalAlignment.Left, w - 44 * u, (int)(16 * u), Hud.Dim with { A = a * e });
        }
    }
}

/// <summary>The sight used to find a point in the sky from the chair: a ring at the centre of the gaze and a bracket on the thing itself.</summary>
public sealed partial class SkySight : Control
{
    public Vector3 Target; public float Hold; public bool Locked; public string Label = "", Sub = ""; float _a, _out = 1;
    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; }
    public void Finish() => _out = 0;
    public override void _Process(double d) { _a = Mathf.MoveToward(_a, _out, (float)d * 1.6f); QueueRedraw(); if (_out == 0 && _a <= 0) QueueFree(); }
    public override void _Draw()
    {
        var cam = GetViewport().GetCamera3D(); if (cam == null) return; float u = Size.Y / 1080f; var c = Size / 2; float off = Mathf.RadToDeg((-cam.GlobalBasis.Z).AngleTo(Target)), near = Mathf.Clamp(1 - (off - 2) / 18, 0, 1);
        if (!Locked) { DrawArc(c, Mathf.Lerp(46, 20, near) * u, 0, Mathf.Tau, 64, Hud.Pale with { A = 0.30f * _a }, 1.3f, true); if (Hold > 0) DrawArc(c, 26 * u, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * Hold, 64, Hud.Amber with { A = _a }, 3 * u, true); }
        var p3 = cam.GlobalPosition + Target * 1000; if (cam.IsPositionBehind(p3)) return; var p = cam.UnprojectPosition(p3); float k = Locked ? 1 : near * 0.8f, r = Mathf.Lerp(40, 17, Locked ? 1 : near) * u; var col = Hud.Amber with { A = k * _a };
        for (int i = 0; i < 4; i++) { float a = i * Mathf.Pi / 2; DrawArc(p, r, a + 0.35f, a + Mathf.Pi / 2 - 0.35f, 12, col, 1.6f, true); }
        if (Locked && Label != "") { DrawLine(p + new Vector2(r, 0), p + new Vector2(r + 26 * u, 0), col, 1.2f, true); DrawString(Hud.SansBold, p + new Vector2(r + 34 * u, 2 * u), Label, HorizontalAlignment.Left, -1, (int)(20 * u), Hud.Pale with { A = _a }); DrawString(Hud.Mono, p + new Vector2(r + 34 * u, 23 * u), Sub, HorizontalAlignment.Left, -1, (int)(15 * u), Hud.Dim with { A = _a }); }
    }
}

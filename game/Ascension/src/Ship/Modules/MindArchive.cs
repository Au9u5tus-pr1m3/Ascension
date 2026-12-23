using Godot;

namespace Ascension;

/// <summary>
/// Thousands of dark cartridges, each a mind at rest. Two pickers tend them: they travel, reach in,
/// draw a tray, read it under a cold green light, and put it back exactly where it was.
/// </summary>
[Module("mind_archive")]
public partial class MindArchive : ArkModule
{
    const float Reach = -0.165f, Draw = 0.19f, JawOpen = 0.010f;
    enum Step { Rest, Travel, Extend, Grip, Pull, Read, Push, Release, Withdraw }

    sealed class Picker
    {
        public Node3D Mast = null!, Carriage = null!, Grab = null!; public Node3D? JawA, JawB; public GeometryInstance3D? Slit; public OmniLight3D Lamp = null!;
        public float[] Q = []; public Vector3[] At = []; public float[] Yaw = [];
        public readonly List<(float q, float y, Node3D tray, Vector3 home, GeometryInstance3D? line)> Trays = new();
        public Step Step = Step.Rest; public float T, Dur = 1, Q0, Q1, Y0, Y1, Pos, Lift, JawZ; public int Now = -1, Asked = -1; public float Hold = 1; public Vector3 JawHomeA, JawHomeB; public Random Rng = new();
    }
    readonly List<Picker> _pickers = new();

    protected override void Built()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        if (Part("glow_pips") is MeshInstance3D pips && Keep.Load<Shader>("res://shaders/ship/fibre.gdshader") is { } sh)
        {
            var m = new ShaderMaterial { Shader = sh };
            m.SetShaderParameter(Nm.Of("mode"), 1); m.SetShaderParameter(Nm.Of("tint"), new Color(0.25f, 0.95f, 0.62f)); m.SetShaderParameter(Nm.Of("energy"), 10f);
            pips.SetSurfaceOverrideMaterial(0, m);
        }
        foreach (var tag in new[] { "a", "b" }) if (Make(tag) is { } p) _pickers.Add(p);
        AddUse("archive", "Call the picker", () => Ask(0));
    }

    Picker? Make(string tag)
    {
        if (Part($"mv_{tag}_mast") is not { } mast || Part($"mv_{tag}_carr") is not { } carr || Part($"mv_{tag}_grab") is not { } grab || Mark("rail_" + tag) is not { } rail || !rail.Props.TryGetValue("pts", out var pts)) return null;
        var p = new Picker { Mast = mast, Carriage = carr, Grab = grab, JawA = Part($"mv_{tag}_jaw1"), JawB = Part($"mv_{tag}_jaw2"), Slit = Part($"glow_{tag}_read") as GeometryInstance3D, Rng = new Random(tag[0] * 7919) };
        var rows = pts.EnumerateArray().Select(r => r.EnumerateArray().Select(v => (float)v.GetDouble()).ToArray()).ToArray();
        p.Q = rows.Select(r => r[0]).ToArray(); p.At = rows.Select(r => new Vector3(r[1], 0, r[2])).ToArray(); p.Yaw = rows.Select(r => Mathf.DegToRad(r[3])).ToArray();
        for (int i = 1; Mark($"pick_{tag}{i}") is { } k; i++)
            if (Part($"mv_{tag}_tray{i}") is { } tray) p.Trays.Add((k.F("q"), k.F("y"), tray, tray.Position, Part($"glow_{tag}_tray{i}") as GeometryInstance3D));
        if (p.Trays.Count == 0) return null;
        p.JawHomeA = p.JawA?.Position ?? default; p.JawHomeB = p.JawB?.Position ?? default;
        p.Lamp = new OmniLight3D { LightColor = new Color("#58f0a6"), LightEnergy = 0, OmniRange = 1.1f, OmniAttenuation = 1.6f, LightSpecular = 0.7f, LightVolumetricFogEnergy = 0.4f, Position = new Vector3(0.43f, 0.075f, -0.06f) };
        carr.AddChild(p.Lamp);
        p.Pos = p.Trays[0].q; p.Lift = p.Trays[0].y; p.Hold = 0.6f + (float)p.Rng.NextDouble(); Place(p); Show(p, 0, 0); Jaws(p, 1); Lines(p, 0);
        return p;
    }

    /// <summary>Have a picker (0 near the bow, 1 near the stern) fetch the tray closest to Noah next.</summary>
    public void Ask(int picker)
    {
        if (picker < 0 || picker >= _pickers.Count) return;
        var p = _pickers[picker]; var eye = Noah.I != null && IsInstanceValid(Noah.I) ? ToLocal(Noah.I.GlobalPosition) : Vector3.Zero;
        int best = -1; float d = float.MaxValue;
        for (int i = 0; i < p.Trays.Count; i++) { var e = p.Trays[i].home - new Vector3(eye.X, 1.5f, eye.Z); if (i != p.Now && e.LengthSquared() < d) { d = e.LengthSquared(); best = i; } }
        p.Asked = best; if (p.Step == Step.Rest) p.T = p.Dur;
    }

    /// <summary>Where a picker's reading table is, in world space, for crawlers that carry trays away.</summary>
    public Vector3 Table(int picker) => picker >= 0 && picker < _pickers.Count ? _pickers[picker].Lamp.GlobalPosition : GlobalPosition;

    public override void _Process(double delta) { foreach (var p in _pickers) Run(p, (float)delta); }

    void Run(Picker p, float d)
    {
        p.T += d; float k = Mathf.Clamp(p.T / p.Dur, 0, 1), e = Ease(k); bool done = k >= 1;
        switch (p.Step)
        {
            case Step.Rest:
                if (done)
                {
                    int n = p.Asked >= 0 ? p.Asked : p.Rng.Next(p.Trays.Count); if (n == p.Now) n = (n + 1) % p.Trays.Count; p.Asked = -1; p.Now = n;
                    p.Q0 = p.Pos; p.Y0 = p.Lift; p.Q1 = p.Trays[n].q; p.Y1 = p.Trays[n].y;
                    Go(p, Step.Travel, 0.7f + Mathf.Max(Mathf.Abs(p.Q1 - p.Q0) / 0.62f, Mathf.Abs(p.Y1 - p.Y0) / 0.70f)); Sfx.I.At("arm_move", p.Carriage, -13, 0.8f, 9);
                }
                break;
            case Step.Travel:
                // the carriage leads a little, the mast follows, and both arrive together with the faintest bounce
                p.Pos = Mathf.Lerp(p.Q0, p.Q1, e); p.Lift = Mathf.Lerp(p.Y0, p.Y1, Ease(Mathf.Min(1, k * 1.12f))) + (k > 0.89f ? Mathf.Sin((k - 0.89f) * 90f) * 0.0022f * (1 - k) * 9f : 0); Place(p);
                if (done) { Place(p); Go(p, Step.Extend, 0.75f); }
                break;
            case Step.Extend: Show(p, e, 0); if (done) { Go(p, Step.Grip, 0.28f); Sfx.I.At("clamp", p.Carriage, -16, 1.35f, 8); } break;
            case Step.Grip: Jaws(p, 1 - e); if (done) { Go(p, Step.Pull, 1.15f); Sfx.I.At("tray_slide", p.Carriage, -11, 1f, 9); } break;
            case Step.Pull: Show(p, 1, e); if (done) Go(p, Step.Read, 2.4f + (float)p.Rng.NextDouble() * 2.2f); break;
            case Step.Read: { float r = Mathf.Min(1, Mathf.Min(k * 7, (1 - k) * 7)) * (0.72f + 0.28f * Mathf.Sin(p.T * 21f) * Mathf.Sin(p.T * 5.3f)); Lines(p, r); if (done) { Lines(p, 0); Go(p, Step.Push, 1.1f); Sfx.I.At("tray_slide", p.Carriage, -13, 0.92f, 9); } break; }
            case Step.Push: Show(p, 1, 1 - e); if (done) Go(p, Step.Release, 0.24f); break;
            case Step.Release: Jaws(p, e); if (done) Go(p, Step.Withdraw, 0.6f); break;
            case Step.Withdraw: Show(p, 1 - e, 0); if (done) Go(p, Step.Rest, 0.8f + (float)p.Rng.NextDouble() * 2.6f); break;
        }
    }

    static void Go(Picker p, Step s, float seconds) { p.Step = s; p.T = 0; p.Dur = seconds; }
    static float Ease(float k) => k * k * k * (k * (6 * k - 15) + 10);

    static void Place(Picker p)
    {
        int i = 0; while (i < p.Q.Length - 2 && p.Q[i + 1] < p.Pos) i++;
        float f = Mathf.Clamp((p.Pos - p.Q[i]) / Mathf.Max(0.0001f, p.Q[i + 1] - p.Q[i]), 0, 1);
        p.Mast.Position = p.At[i].Lerp(p.At[i + 1], f); p.Mast.Rotation = new Vector3(0, Mathf.LerpAngle(p.Yaw[i], p.Yaw[i + 1], f), 0);
        p.Carriage.Position = p.Carriage.Position with { Y = p.Lift };
    }

    /// <summary>reach is how far the grab is out, pull how far the tray is drawn.</summary>
    static void Show(Picker p, float reach, float pull)
    {
        p.Grab.Position = p.Grab.Position with { Z = Reach * reach + Draw * pull };
        if (p.Now >= 0) { var t = p.Trays[p.Now]; t.tray.Position = t.home + t.tray.Basis.Z * (Draw * pull); }
    }
    static void Jaws(Picker p, float open)
    {
        if (p.JawA != null) p.JawA.Position = p.JawHomeA + new Vector3(0, JawOpen * open, 0);
        if (p.JawB != null) p.JawB.Position = p.JawHomeB - new Vector3(0, JawOpen * open, 0);
    }
    static void Lines(Picker p, float level)
    {
        p.Lamp.LightEnergy = 0.55f * level; p.Lamp.Visible = level > 0.002f; p.Slit?.SetInstanceShaderParameter(Nm.Of("level"), 0.12f + 1.5f * level);
        for (int i = 0; i < p.Trays.Count; i++) p.Trays[i].line?.SetInstanceShaderParameter(Nm.Of("level"), i == p.Now ? 1.6f * level : 0f);
    }
}

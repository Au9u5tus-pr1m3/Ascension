using System.Text.Json;
using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>
/// The two that work outside. While he is on the bridge they are on the prows, while he is in the lab on the ledge under its windows, and while he sits in a viewing room on the walls of the well before it.
/// They walk their line, stop, weld a seam or look at one, and walk on. When the engines burn they fold up and hold fast.
/// There is no air out there: nothing of them is ever heard, their sparks fly straight, and they do not exist unless he stands behind the glass they can be seen through.
/// Where they can walk is worked out beforehand: art/ext_crawl_out.py. Add one after the Exterior: AddChild(new CrawlersOut()).
/// </summary>
public partial class CrawlersOut : Node3D
{
    public static CrawlersOut? I { get; private set; }
    /// <summary>A line on the outer skin: places every 8 cm, which way is off the skin there, and how high it really stands to both sides, for the feet.</summary>
    sealed class Line { public Vector3[] P = [], N = []; public float[][] W = []; public int Last => P.Length - 1; public readonly Track?[] Way = new Track?[2]; }
    enum Do { Think, Walk, Work, Rest, Hold }
    /// <summary>One robot and the piece of a line that is its own.</summary>
    sealed class Hand { public Crawler Body = null!; public SpotLight3D Lamp = null!; public Line? On; public int At, To, From, Till; public Do Now; public float Wait; public bool Back; }

    readonly List<Hand> _hands = new(); readonly Dictionary<string, Line[]> _lines = new(); readonly Random _r = new(); WeldFx _fx = null!; string _site = "";
    const float Bright = 0.42f;
    float Rnd(float a, float b) => a + (float)_r.NextDouble() * (b - a);
    /// <summary>For tests: every robot outside that can be seen now.</summary>
    public IEnumerable<Crawler> All => _site == "" ? [] : _hands.Where(h => h.On != null).Select(h => h.Body);

    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; }
    public override void _Ready()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; Visible = false; const string path = "res://assets/models/props/crawler_out.json"; if (!Godot.FileAccess.FileExists(path)) { GD.Print("[crawlers] nobody works outside: no lines"); SetProcess(false); return; }
        using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(path));
        foreach (var s in doc.RootElement.EnumerateObject()) _lines[s.Name] = s.Value.EnumerateArray().Select(l =>
        {
            var q = l.EnumerateArray().Select(p => p.EnumerateArray().Select(v => v.GetSingle()).ToArray()).ToArray();
            return new Line { P = q.Select(v => new Vector3(v[0], v[1], v[2])).ToArray(), N = q.Select(v => new Vector3(v[3], v[4], v[5]).Normalized()).ToArray(), W = q.Select(v => v[6..]).ToArray() };
        }).ToArray();
        AddChild(_fx = new WeldFx { Most = 2, Vacuum = true });
        for (int i = 0; i < 2; i++)
        {
            var b = new Crawler { Auto = false, Fx = _fx, Room = "outside", Pace = Rnd(0.24f, 0.33f) }; AddChild(b); _hands.Add(new Hand { Body = b });
            foreach (var n in b.FindChildren("*", "MeshInstance3D", true, false)) if (n is MeshInstance3D m) m.Layers |= Exterior.Skin;      // the lamps on the hull light nothing else
            // a lamp under its chin: the plate it stands on is as black as the sky, and without this it seems to float
            b.AddChild(_hands[i].Lamp = new SpotLight3D { Name = "Lamp", Position = new Vector3(0, 0.24f, -0.33f), Rotation = new Vector3(Mathf.DegToRad(-48), 0, 0), LightColor = new Color("#ffe0bc"), LightEnergy = Bright, SpotRange = 3.4f, SpotAttenuation = 1.1f, SpotAngle = 62, SpotAngleAttenuation = 0.9f, LightSpecular = 0.3f, LightVolumetricFogEnergy = 0, ShadowEnabled = false });
            b.AddChild(new OmniLight3D { Name = "Spill", Position = new Vector3(0, 0.60f, -0.05f), LightColor = new Color("#ffe0bc"), LightEnergy = 0.07f, OmniRange = 1.1f, OmniAttenuation = 1.1f, LightSpecular = 0.3f, LightVolumetricFogEnergy = 0, ShadowEnabled = false });      // what the lamp throws back: on the night side it would be a black shape behind its own light
        }
    }

    static Vector3 Mirror(Vector3 v) => v with { X = -v.X };
    /// <summary>A line as it lies in the ship: in its room's own space or on the hull, and mirrored for the other side.</summary>
    static Line Laid(Line l, Transform3D g, bool other)
    {
        Vector3 F(Vector3 v) => other ? Mirror(v) : v; return new Line { P = l.P.Select(p => g * F(p)).ToArray(), N = l.N.Select(n => (g.Basis * F(n)).Normalized()).ToArray(), W = other ? l.W.Select(w => w.Reverse().ToArray()).ToArray() : l.W };
    }

    /// <summary>Which glass he looks out of.</summary>
    static string Glass()
    {
        if (Ark.I is not { } ark || Landing.Away) return ""; if (Outside.I is { On: true }) return "prow"; return ark.Here switch { "glass_bridge" or "approach" or "crown" or "bridge_p1" or "bridge_s1" => "prow", "lab_windows" => "ledge", "gallery_p" or "gallery_s" => ark.Here, _ => "" };
    }

    void Settle(string site)
    {
        foreach (var h in _hands) { h.Body.Stand(); h.On = null; } _site = site; Visible = site != ""; if (site == "" || Ark.I is not { } ark) return; bool swap = _r.Next(2) == 0; Line? Of(string k, int i) => _lines.TryGetValue(k, out var l) && i < l.Length ? l[i] : null;
        void Give(int k, Line? l, Transform3D g, bool other, float a = 0, float b = 1) { if (l == null) return; var h = _hands[k]; h.On = Laid(l, g, other); h.From = Math.Max(4, (int)(h.On.Last * a)); h.Till = Math.Min(h.On.Last - 4, (int)(h.On.Last * b)); Begin(h); }     // a foot reaches further than the body, so it stays off the ends
        switch (site)
        {
            // one always ahead of the chair, where he looks; the other anywhere on the far side
            case "prow": Give(0, Of("prow", 0), Transform3D.Identity, swap); Give(1, Of("prow", _r.Next(10) switch { < 6 => 1, < 8 => 2, _ => 3 }), Transform3D.Identity, !swap); break;
            case "ledge": { var g = ark.Places["lab_windows"].GlobalTransform; Give(0, Of("ledge", 0), g, false, 0.04f, 0.46f); Give(1, Of("ledge", 0), g, false, 0.54f, 0.96f); break; }
            default: { var g = ark.Places[site].GlobalTransform; Give(0, Of("well", 0), g, swap); Give(1, Of("well", 1), g, !swap); break; }
        }
    }
    /// <summary>He comes in and finds it in the middle of its day.</summary>
    void Begin(Hand h) { var l = h.On!; h.At = _r.Next(h.From, h.Till + 1); h.Back = _r.Next(2) == 0; h.Body.Hold = false; h.Body.StandOn(Lay(l, h.Back), Along(l, h.At, h.Back)); h.Now = Do.Think; h.Wait = 0; if (_r.NextDouble() < 0.55) Toil(h); else Walk(h); }
    /// <summary>The whole line as the robot walks it, one way or the other: its feet reach further than the piece it goes.</summary>
    static Track Lay(Line l, bool back) { if (l.Way[back ? 1 : 0] is { } had) return had; var t = new Track(); for (int k = 0; k <= l.Last; k++) { int i = back ? l.Last - k : k; t.Add(l.P[i], l.N[i], back ? l.W[i].Reverse().ToArray() : l.W[i]); } return l.Way[back ? 1 : 0] = t; }
    static float Along(Line l, int i, bool back) { var t = Lay(l, back); return t.Where(Math.Clamp(back ? l.Last - i : i, 0, t.Count - 1)); }
    static Vector3 Ahead(Line l, int i, bool back) { int a = Math.Clamp(i - 2, 0, l.Last), b = Math.Clamp(i + 2, 0, l.Last); var d = (l.P[b] - l.P[a]).Normalized(); return back ? -d : d; }

    void Walk(Hand h)
    {
        var l = h.On!; int far = h.Till - h.From, to = h.At; for (int i = 0; i < 12 && Math.Abs(to - h.At) < Math.Min(10, far / 3); i++) to = _r.Next(h.From, h.Till + 1); if (to == h.At) { h.Now = Do.Rest; h.Wait = 2; return; }
        h.Back = to < h.At; h.To = to; h.Body.Walk(Lay(l, h.Back), Along(l, h.At, h.Back), Along(l, to, h.Back)); h.Now = Do.Walk;
    }
    /// <summary>A seam a hand's breadth before its feet: weld it, or run the light over it.</summary>
    void Toil(Hand h)
    {
        var l = h.On!; int k = Math.Clamp(h.At + (h.Back ? -4 : 4), 0, l.Last); bool weld = _r.NextDouble() < 0.72; var n = l.N[k]; h.Body.Work(weld ? Crawler.Mode.Weld : Crawler.Mode.Inspect, l.P[k], n, Ahead(l, k, h.Back).Cross(n), weld ? Rnd(9, 17) : Rnd(5, 9)); h.Now = Do.Work;
    }

    public override void _Process(double delta)
    {
        string at = Glass(); if (at != _site) Settle(at); if (_site == "") return; float d = (float)delta;
        // nobody lets go of the hull while it is being pushed, or on the way through a gate
        bool hold = SpaceView.I is { } v && (v.Thrust > 0.02f || v.Brake > 0.02f || v.Now == SpaceView.Mode.Crossing) || Game.I.Stage is Stage.Launch or Stage.Braking or Stage.AtGate or Stage.Crossing or Stage.ReturnCrossing;
        foreach (var h in _hands)
        {
            if (h.On is not { } l) continue; var b = h.Body; h.Wait -= d;
            if (hold && h.Now != Do.Hold) { b.Hold = true; if (h.Now != Do.Walk || b.Speed < 0.02f) { if (h.Now == Do.Walk) h.At = Near(l, b.Spot); b.Walk(new Track()); b.Sleep(); h.Now = Do.Hold; } }
            else if (!hold && h.Now == Do.Hold) { b.Hold = false; b.Stand(); h.Now = Do.Rest; h.Wait = Rnd(2, 7); }
            switch (h.Now)
            {
                case Do.Walk when b.Arrived: h.At = h.To; if (_r.NextDouble() < 0.7) Toil(h); else { h.Now = Do.Rest; h.Wait = Rnd(1, 5); } break;
                case Do.Work when !b.Working: h.Now = Do.Rest; h.Wait = Rnd(0.6f, 3); break;
                case Do.Rest or Do.Think when h.Wait <= 0: Walk(h); break;
            }
            h.Lamp.LightEnergy = Mathf.MoveToward(h.Lamp.LightEnergy, h.Now == Do.Hold ? 0.12f : Bright, d * 0.4f);
            b.Watch = Noah.I?.Eye.GlobalPosition; b.Tick(d);      // through the glass it sees him too, when he is close enough
        }
    }
    static int Near(Line l, Vector3 p) { int best = 0; float bd = float.MaxValue; for (int i = 0; i < l.P.Length; i++) { float q = l.P[i].DistanceSquaredTo(p); if (q < bd) { bd = q; best = i; } } return best; }
}

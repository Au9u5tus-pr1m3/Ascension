using Godot;

namespace Ascension;

/// <summary>
/// Review scene for Noah's body, in the ship's own light.
///   -- --gpu --scene scenes/test_noah.tscn [--module gyroscope] [--stance stand] [--cam x,y,z,rx,ry,rz,fov] --shot res://captures/noah.jpg
///   -- --gpu --scene scenes/test_noah.tscn --looks res://looks.txt      many pictures: each line "eye x,y,z  at x,y,z  fov  name [clip] [light 0..1]"
/// </summary>
public partial class TestNoah : Node3D
{
    NoahBody _b = null!; Camera3D _cam = null!; BodyLamp _lamp = null!; float _t; static readonly Vector3 Spot = new(0, 0, 3.2f);
    public override void _Ready()
    {
        AddChild(new WorldEnvironment { Environment = Gfx.Interior() }); if (Shot.I.Arg("module", "gyroscope") is { Length: > 0 } m && m != "none") AddChild(ArkModule.Create(m));
        _b = new NoahBody { Name = "Body", Whole = true }; AddChild(_b); _b.Take(Shot.I.Arg("stance", "stand"), new Transform3D(new Basis(Vector3.Up, Mathf.Pi), Spot), 0.01f);
        _cam = new Camera3D { Near = 0.03f, Far = 4000, Fov = 40 }; AddChild(_cam); _cam.MakeCurrent(); _cam.LookAtFromPosition(Spot + new Vector3(0.7f, 1.5f, 3.2f), Spot + new Vector3(0, 1.0f, 0)); _lamp = new BodyLamp(); _cam.AddChild(_lamp);
        if (Shot.I.Arg("studio") != "") { AddChild(Light(new Vector3(1.6f, 2.6f, 2.2f), 2.4f, "#ffe9d2")); AddChild(Light(new Vector3(-2.4f, 1.6f, -1.6f), 2.6f, "#ffb070")); AddChild(Light(new Vector3(-1.8f, 2.2f, 2.0f), 0.6f, "#bcd0ff")); }
        if (Shot.I.Arg("looks") is { Length: > 0 } f) _ = Tour(f);
    }
    static SpotLight3D Light(Vector3 at, float e, string c) { var l = new SpotLight3D { SpotRange = 8, SpotAngle = 38, LightEnergy = e, LightColor = new Color(c), ShadowEnabled = true, LightSize = 0.12f, ShadowBias = 0.02f, ShadowNormalBias = 0.5f }; l.SetMeta("e", e); l.LookAtFromPosition(Spot + at, Spot + new Vector3(0, 1.2f, 0)); return l; }
    async Task Tour(string file)
    {
        await Wait(1.2);
        foreach (var line in Godot.FileAccess.GetFileAsString(file).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var p = line.Split(' ', StringSplitOptions.RemoveEmptyEntries); if (p.Length < 4 || p[0][0] == '#') continue; Vector3 V(string s) { var v = s.Split(',').Select(x => (float)Shot.F(x)).ToArray(); return new(v[0], v[1], v[2]); }
            // anything written name=value sets a number or a colour (#rrggbb) of his skin for this picture and the ones after it; lights=1.5 dims or lifts the studio
            foreach (var kv in p.Where(x => x.Contains('=')).Select(x => x.Split('=')))
            {
                if (kv[0] == "lights") { foreach (var l in GetChildren().OfType<SpotLight3D>()) l.LightEnergy = (float)l.GetMeta("e", l.LightEnergy) * (float)Shot.F(kv[1]); continue; }
                foreach (var m in _b.Skins) m.SetShaderParameter(kv[0], kv[1].StartsWith('#') ? new Color(kv[1]) : (float)Shot.F(kv[1]));
            }
            p = p.Where(x => !x.Contains('=')).ToArray(); if (p.Length > 4) Shot.I.Args["clip"] = p[4]; _lamp.Level = p.Length > 5 ? (float)Shot.F(p[5]) : 1; _cam.Fov = (float)Shot.F(p[2]); _cam.LookAtFromPosition(Spot + V(p[0]), Spot + V(p[1])); _cam.ResetPhysicsInterpolation(); await Wait(0.45); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); Shot.I.Grab($"res://captures/{p[3]}.jpg");
        }
        Shot.I.SaveLog("res://captures/looks.png"); Shot.I.Log("TOUR DONE"); GetTree().Quit();
    }
    async Task Wait(double s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);
    public override void _Process(double delta) { _t += (float)delta; if (Shot.I.Arg("shot") != "" || Shot.I.Arg("looks") != "") return; var c = Spot + new Vector3(0, 1.0f, 0); float a = _t * 0.25f; _cam.LookAtFromPosition(c + new Vector3(Mathf.Sin(a) * 1.3f, 0.5f, Mathf.Cos(a) * 3.0f), c); }
}

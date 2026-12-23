using Godot;

namespace Ascension;

/// <summary>
/// Review scene for Noah's body, in the ship's own light.
///   -- --gpu --scene scenes/test_noah.tscn [--module gyroscope] [--stance stand] [--cam x,y,z,rx,ry,rz,fov] --shot res://captures/noah.jpg
///   -- --gpu --scene scenes/test_noah.tscn --looks res://looks.txt      many pictures: each line "eye x,y,z  at x,y,z  fov  name [clip] [light 0..1]"
///      a name that starts with fp is out of his own eyes: the first triple is then pitch,yaw,0 in degrees
///   -- --gpu --scene scenes/test_noah.tscn --module none --studio 1 --go 1 --shot res://captures/go.jpg --shot-time 1 --every 0.15 --count 60      walks a set course over a ruled floor
/// </summary>
public partial class TestNoah : Node3D
{
    NoahBody _b = null!; Camera3D _cam = null!; BodyLamp _lamp = null!; float _t; static readonly Vector3 Spot = new(0, 0, 3.2f);
    public override void _Ready()
    {
        Hud.I.Clean = true; AddChild(new WorldEnvironment { Environment = Gfx.Interior() }); if (Shot.I.Arg("module", "gyroscope") is { Length: > 0 } m && m != "none") AddChild(ArkModule.Create(m));
        _b = new NoahBody { Name = "Body", Whole = true }; AddChild(_b); _b.Take(Shot.I.Arg("stance", "stand"), new Transform3D(new Basis(Vector3.Up, Mathf.Pi), Spot), 0.01f);
        _cam = new Camera3D { Near = 0.03f, Far = 4000, Fov = 40 }; AddChild(_cam); _cam.MakeCurrent(); _cam.LookAtFromPosition(Spot + new Vector3(0.7f, 1.5f, 3.2f), Spot + new Vector3(0, 1.0f, 0)); _lamp = new BodyLamp(); _cam.AddChild(_lamp);
        if (Shot.I.Arg("studio") != "") { AddChild(Light(new Vector3(1.6f, 2.6f, 2.2f), 2.4f, "#ffe9d2")); AddChild(Light(new Vector3(-2.4f, 1.6f, -1.6f), 2.6f, "#ffb070")); AddChild(Light(new Vector3(-1.8f, 2.2f, 2.0f), 0.6f, "#bcd0ff")); }
        if (Shot.I.Arg("looks") is { Length: > 0 } f) _ = Tour(f);
        if (Shot.I.Arg("module", "gyroscope") == "none") Ground(); if (Shot.I.Arg("go") != "") Go();
    }
    static SpotLight3D Light(Vector3 at, float e, string c) { var l = new SpotLight3D { SpotRange = 8, SpotAngle = 38, LightEnergy = e, LightColor = new Color(c), ShadowEnabled = true, LightSize = 0.12f, ShadowBias = 0.02f, ShadowNormalBias = 0.5f }; l.SetMeta(Nm.Of("e"), e); l.LookAtFromPosition(Spot + at, Spot + new Vector3(0, 1.2f, 0)); return l; }
    async Task Tour(string file)
    {
        await Wait(1.2);
        foreach (var line in Godot.FileAccess.GetFileAsString(file).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var p = line.Split(' ', StringSplitOptions.RemoveEmptyEntries); if (p.Length < 4 || p[0][0] == '#') continue; Vector3 V(string s) { var v = s.Split(',').Select(x => (float)Shot.F(x)).ToArray(); return new(v[0], v[1], v[2]); }
            // anything written name=value sets a number or a colour (#rrggbb) of his skin for this picture and the ones after it; lights=1.5 dims or lifts the studio
            foreach (var kv in p.Where(x => x.Contains('=')).Select(x => x.Split('=')))
            {
                if (kv[0] == "skin") { _b.Tone = kv[1][0]; continue; }
                if (kv[0] == "lights") { foreach (var l in GetChildren().OfType<SpotLight3D>()) l.LightEnergy = (float)l.GetMeta(Nm.Of("e"), l.LightEnergy) * (float)Shot.F(kv[1]); continue; }
                foreach (var m in _b.Skins) m.SetShaderParameter(kv[0], kv[1].StartsWith('#') ? new Color(kv[1]) : (float)Shot.F(kv[1]));
            }
            p = p.Where(x => !x.Contains('=')).ToArray(); _b.LookAt(p[3].Contains("look") ? Spot + V(p[0]) : null); _b.Eyes = p[3].Contains("shut") ? 0 : p[3].Contains("half") ? 0.5f : 1; if (p.Length > 4) _b.Take(p[4], new Transform3D(new Basis(Vector3.Up, Mathf.Pi), Spot + (p[4] is "sit" ? Vector3.Up * 0.455f : p[4] is "ride" or "sit_edge" ? Vector3.Up * 0.54f : p[4] is "lie" ? Vector3.Up * 0.05f : Vector3.Zero)), 0.01f); _lamp.Level = p.Length > 5 ? (float)Shot.F(p[5]) : 1; _cam.Fov = (float)Shot.F(p[2]); if (p[3].StartsWith("fp")) { var v = V(p[0]); float pi = Mathf.DegToRad(v.X), ya = Mathf.DegToRad(v.Y); var home = new Basis(Vector3.Up, Mathf.Pi); _b.Whole = false; _cam.CullMask &= ~BowMirror.Seen; _cam.GlobalTransform = new Transform3D(home * Basis.FromEuler(new Vector3(pi, ya, 0)), Spot + new Vector3(0, NoahBody.EyeHeight, 0) + home * new Basis(Vector3.Up, ya) * Noah.Nod(pi)); } else { _b.Whole = true; _cam.LookAtFromPosition(Spot + V(p[0]), Spot + V(p[1])); } _cam.ResetPhysicsInterpolation(); await Wait(0.45);
            if (Shot.I.Arg("tones") is { Length: > 0 } tones) { Engine.TimeScale = 0.001; foreach (char c in tones) { _b.Tone = c; for (int i = 0; i < 26; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); Shot.I.Grab($"res://captures/{p[3]}_{c}.jpg"); } Engine.TimeScale = 1; continue; }
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); Shot.I.Grab($"res://captures/{p[3]}.jpg");
        }
        Shot.I.SaveLog("res://captures/looks.png"); Shot.I.Log("TOUR DONE"); GetTree().Quit();
    }
    async Task Wait(double s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);
    // a floor with a line every half metre, and three steps
    void Ground()
    {
        var m = new ShaderMaterial { Shader = new Shader { Code = "shader_type spatial; varying vec3 p; void vertex(){ p=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz; } void fragment(){ vec2 g=abs(fract(p.xz*2.0)-0.5); float l=smoothstep(0.488,0.496,max(g.x,g.y)); ALBEDO=mix(vec3(0.16,0.15,0.145),vec3(0.42,0.36,0.28),l); ROUGHNESS=0.55; }" } };
        void Box(Vector3 at, Vector3 size) { var b = new StaticBody3D { Position = at }; b.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size } }); b.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = size }, MaterialOverride = m }); AddChild(b); }
        Box(new Vector3(0, -0.1f, 0), new Vector3(60, 0.2f, 60)); for (int i = 0; i < 6; i++) Box(new Vector3(-6, 0.085f * (i + 1), -3.0f - 0.29f * i), new Vector3(1.6f, 0.17f * (i + 1), 0.29f));
    }
    // the course: seconds, speed, way he goes against where he looks (degrees), turn a second (degrees), in the air
    static readonly (float T, float V, float Way, float Turn, bool Air)[] Course = { (1.2f, 0, 0, 0, false), (3.2f, 1.75f, 0, 0, false), (2.2f, 3.3f, 0, 0, false), (1.4f, 0, 0, 0, false), (1.3f, 0, 0, 110, false), (1.0f, 0, 0, 0, false), (2.0f, 1.5f, 90, 0, false), (2.0f, 1.4f, 180, 0, false), (1.0f, 0, 0, 0, false), (2.4f, 1.0f, 0, 45, false), (0.7f, 1.2f, 0, 0, true), (1.6f, 0, 0, 0, false) };
    bool _go; Vector3 _pos; float _yaw, _pace; readonly Vector3?[] _held = new Vector3?[2]; readonly float[] _worst = new float[2]; readonly List<string> _said = new(); int _leg = -1;
    void Go() { _go = true; _pos = Spot; _yaw = Mathf.Pi; _b.Free(0.01f); _b.Drive = (_pos, _yaw, false); }
    void Course_(float d)
    {
        float t = _t; int i = 0; while (i < Course.Length - 1 && t > Course[i].T) t -= Course[i++].T; var c = Course[i]; if (i == Course.Length - 1 && t > c.T) { if (_go) { _go = false; Shot.I.Log("COURSE DONE"); foreach (var s in _said) Shot.I.Log(s); if (Shot.I.Arg("shot") == "") GetTree().Quit(); } return; }
        if (i != _leg) { if (_leg >= 0) { _said.Add($"leg {_leg}: v {Course[_leg].V} way {Course[_leg].Way} turn {Course[_leg].Turn} air {Course[_leg].Air}: planted feet slid at most {_worst[0] * 1000:0.0} / {_worst[1] * 1000:0.0} mm a frame"); _worst[0] = _worst[1] = 0; } _leg = i; }
        _pace = Mathf.MoveToward(_pace, c.V, d * 7); _yaw += Mathf.DegToRad(c.Turn) * d; var way = new Basis(Vector3.Up, _yaw + Mathf.DegToRad(c.Way)) * Vector3.Forward; _pos += way * _pace * d; _pos.Y = c.Air ? 0.6f * Mathf.Sin(Mathf.Pi * Mathf.Min(1, t / c.T)) : 0; _b.Drive = (_pos, _yaw, c.Air);
        for (int s = 0; s < 2; s++) { var f = _b.FootAt(s == 0); if (f is { } now) { if (_held[s] is { } was) _worst[s] = Mathf.Max(_worst[s], new Vector2(now.X - was.X, now.Z - was.Z).Length()); _held[s] = now; } else _held[s] = null; }
        var e = Spot + (_pos - Spot) * 0.96f + new Vector3(2.6f, 1.25f, 1.7f); _cam.Fov = 44; _cam.LookAtFromPosition(e, _pos + new Vector3(0, 0.92f, 0));
    }
    public override void _Process(double delta) { _t += (float)delta; if (_go) { Course_((float)delta); return; } if (Shot.I.Arg("shot") != "" || Shot.I.Arg("looks") != "") return; var c = Spot + new Vector3(0, 1.0f, 0); float a = _t * 0.25f; _cam.LookAtFromPosition(c + new Vector3(Mathf.Sin(a) * 1.3f, 0.5f, Mathf.Cos(a) * 3.0f), c); }
}

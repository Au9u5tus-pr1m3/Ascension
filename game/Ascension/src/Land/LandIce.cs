using Ascension.Core;
using Ascension.Core.Land;
using Godot;

namespace Ascension;

/// <summary>What moves and sounds on the ice moon: the vent that breathes, the window and what lives under it, the choir. It knows nothing of rules.</summary>
public partial class LandIce : Node3D
{
    public LandWorld World = null!; LandLook L => World.Look; Relief R => World.Land; readonly RandomNumberGenerator _r = new(); float _t;
    /// <summary>The ground has just been shaken from somewhere: how hard it is felt where he stands.</summary>
    public Action<float>? Felt; public float Breath { get; private set; }

    public async Task Start(Func<Task> beat) { _r.Seed = World.Seed ^ 313; LandWorld.Piece = "vent"; Vent(); await beat(); LandWorld.Piece = "window"; Window(); await beat(); LandWorld.Piece = "choir"; Choir(); }

    // ------------------------------------------------ the vent
    ShaderMaterial? _plume; Vector3 _vent; AudioStreamPlayer3D? _roar; float _next = 5, _surge = 99; GpuParticles3D? _glint; const float High = 250; float _duskIn, _duskTo = -1000, _dusk = -1000;
    void Vent()
    {
        if (R.Marks.Find(m => m.What == "vent") is not { } m) return; _vent = new Vector3(m.X, m.Y - 1, m.Z); _plume = L.Make("geyser"); if (LandLook.Pic<Texture3D>("cloud3.jpg") is { } c) _plume.SetShaderParameter(Nm.Of("cloud3"), c); _plume.SetShaderParameter(Nm.Of("foot"), _vent); _plume.SetShaderParameter(Nm.Of("high"), High); float w = 150;
        AddChild(new MeshInstance3D { Name = "Plume", Mesh = new BoxMesh { Size = new Vector3(w, High, w) }, MaterialOverride = _plume, Position = _vent + new Vector3(0, High / 2, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        // fine ice falls all about it, seen only where the star catches it
        var pm = new ParticleProcessMaterial { EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box, EmissionBoxExtents = new Vector3(13, 5, 13), Direction = Vector3.Down, Spread = 12, InitialVelocityMin = 0.25f, InitialVelocityMax = 0.6f, Gravity = new Vector3(0, -0.05f, 0), ScaleMin = 0.4f, ScaleMax = 1.5f, TurbulenceEnabled = true, TurbulenceNoiseStrength = 0.12f, TurbulenceNoiseScale = 3 }; var mat = L.Make("mote"); mat.SetShaderParameter(Nm.Of("tint"), new Vector3(0.75f, 0.90f, 1.0f)); _glint = new GpuParticles3D { Amount = 900, Lifetime = 7, Preprocess = 7, ProcessMaterial = pm, DrawPass1 = new QuadMesh { Size = Vector2.One * 0.022f, Material = mat }, VisibilityAabb = new Aabb(new Vector3(-20, -12, -20), new Vector3(40, 24, 40)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off }; AddChild(_glint);
        if (Sfx.I.Find("land_breath") is { } s) { if (s is AudioStreamOggVorbis o) o.Loop = true; _roar = new AudioStreamPlayer3D { Stream = s, UnitSize = 22, MaxDistance = 420, VolumeDb = -8, Bus = "Fx", AttenuationFilterCutoffHz = 5000, Position = _vent + new Vector3(0, 4, 0) }; AddChild(_roar); _roar.Play((float)_r.RandfRange(0, 6)); }
    }
    void Breathe(float d, Vector3 eye)
    {
        if (_plume == null) return; _next -= d; _surge += d; float near = eye.DistanceTo(_vent); if (_next < 0) { _next = _r.RandfRange(15, 24) * (1 - 0.45f * World.Worry); _surge = 0; LandEar.At("land_surge", this, _vent + new Vector3(0, 3, 0), 3, _r.RandfRange(0.92f, 1.06f), 34, 700); float felt = Mathf.Clamp(1 - near / 150, 0, 1); Felt?.Invoke(0.020f * felt * felt + 0.0018f); }
        float up = Relief.Ease(0, 1.6f, _surge) * Mathf.Exp(-Mathf.Max(0, _surge - 2.5f) * 0.22f); Breath = 0.34f + 0.66f * up + 0.25f * World.Worry; _plume.SetShaderParameter(Nm.Of("power"), Mathf.Min(1.15f, Breath)); if ((_duskIn -= d) < 0) { _duskIn = 0.7f; _duskTo = World.DuskAt(_vent); } _dusk = Mathf.Lerp(_dusk < -900 ? _duskTo : _dusk, _duskTo, 1 - Mathf.Exp(-d * 1.5f)); _plume.SetShaderParameter(Nm.Of("dusk"), _dusk); if (_roar != null) { _roar.VolumeDb = -13 + 12 * up; _roar.PitchScale = 0.92f + 0.14f * up; }
        if (_glint != null) { float k = Mathf.Clamp(1.15f - near / 130, 0, 1); _glint.GlobalPosition = eye + new Vector3(0, 1.5f, 0); bool on = k > 0.02f; if (_glint.Emitting != on) _glint.Emitting = on; if (on) _glint.AmountRatio = k; }
    }

    // ------------------------------------------------ the window
    ShaderMaterial? _glass; Vector3 _win; float _wide, _woken, _swimAt = 14, _swim = -1, _swimLong = 1, _still; Vector2 _from, _to; float _deep; Vector3 _was; /// <summary>He has stood still on it long enough for something to come and look.</summary>
    public bool Met { get; private set; }
    /// <summary>He stands on the clear ice itself.</summary>
    public bool OnGlass(Vector3 f) => _glass != null && new Vector2(f.X - _win.X, f.Z - _win.Z).Length() < _wide * 0.92f && Mathf.Abs(f.Y - _win.Y) < 1; /// <summary>For pictures: let the vent blow now.</summary>
    public void Surge() { _next = 20; _surge = 1.4f; } public void Pass(float at) { _swim = at; _swimLong = 1e6f; _deep = 6; _from = new Vector2(_win.X - 50, _win.Z - 30); _to = new Vector2(_win.X + 50, _win.Z + 30); }
    void Window()
    {
        if (R.Marks.Find(m => m.What == "window") is not { } m) return; _wide = m.Size; _win = new Vector3(m.X, m.Y + 0.035f, m.Z); _glass = L.Make("window"); LandIceSkin.Give(_glass, World); _glass.SetShaderParameter(Nm.Of("middle"), _win); _glass.SetShaderParameter(Nm.Of("wide"), _wide); if (LandLook.Pic<Texture2D>("swimmer.png") is { } p) _glass.SetShaderParameter(Nm.Of("shape"), p); const int A = 72, B = 12; var v = new List<Vector3>(); var n = new List<Vector3>(); var ix = new List<int>(); v.Add(Vector3.Zero); n.Add(Vector3.Up); for (int b = 1; b <= B; b++) for (int a = 0; a < A; a++) { float r = _wide * 1.12f * b / B, q = a * Mathf.Tau / A; float x = Mathf.Cos(q) * r, z = Mathf.Sin(q) * r; v.Add(new Vector3(x, Mathf.Max(0, R.Near(_win.X + x, _win.Z + z) + 0.035f - _win.Y), z)); n.Add(Vector3.Up); }
        for (int a = 0; a < A; a++) ix.AddRange(new[] { 0, 1 + a, 1 + (a + 1) % A }); for (int b = 0; b < B - 1; b++) for (int a = 0; a < A; a++) { int o = 1 + b * A + a, q = 1 + b * A + (a + 1) % A; ix.AddRange(new[] { o, o + A, q, q, o + A, q + A }); } var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v.ToArray(); arr[(int)Mesh.ArrayType.Normal] = n.ToArray(); arr[(int)Mesh.ArrayType.Index] = ix.ToArray(); var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); AddChild(new MeshInstance3D { Name = "Window", Mesh = mesh, MaterialOverride = _glass, Position = _win, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }
    void Look_(float d, Vector3 feet, bool there)
    {
        if (_glass == null) return; float r = new Vector2(feet.X - _win.X, feet.Z - _win.Z).Length(); bool on = there && r < _wide; float moved = feet.DistanceTo(_was) / Mathf.Max(d, 0.001f); _was = feet; _woken = Mathf.MoveToward(_woken, on ? 1 : 0, d * 0.25f); _glass.SetShaderParameter(Nm.Of("woken"), _woken); _still = on && moved < 0.5f ? _still + d : Mathf.Max(0, _still - d * 2);
        // something very large goes by now and then. If he stands still, it comes to see what is standing on its sky
        bool calls = on && _still > 6 && !Met; if (_swim < 0) { _swimAt -= d * (there && r < _wide + 30 ? 1.6f : 0.6f); if (_swimAt > 0 && !calls) { _glass.SetShaderParameter(Nm.Of("swimmer"), new Vector4(0, 0, -1, 0)); return; } float a = _r.Randf() * Mathf.Tau; var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); var by = calls ? new Vector2(feet.X, feet.Z) : new Vector2(_win.X, _win.Z) + new Vector2(-way.Y, way.X) * _r.RandfRange(-9, 9); _from = by - way * 62; _to = by + way * 62; _deep = calls ? 5.5f : _r.RandfRange(10, 17); _swim = 0; _swimLong = calls ? 26 : 30; if (calls) { Met = true; LandEar.At("land_deep", this, _win, 2, 1, 30, 400); } else if (there && r < 80) LandEar.At("land_deep", this, _win, -9, _r.RandfRange(0.8f, 1.0f), 24, 300); }
        _swim += d / _swimLong; if (_swim >= 1) { _swim = -1; _swimAt = _r.RandfRange(22, 50); return; } float u = _swim, e = u; var p = _from.Lerp(_to, e); var w = (_to - _from).Normalized(); p += new Vector2(-w.Y, w.X) * Mathf.Sin(u * 5) * 3; float rise = _deep < 7 ? _deep + 9 * Mathf.Pow(Mathf.Abs(u * 2 - 1), 2) : _deep; _glass.SetShaderParameter(Nm.Of("swimmer"), new Vector4(p.X, p.Y, rise, Mathf.Atan2(w.X, w.Y))); if (_deep < 7 && Mathf.Abs(u - 0.5f) < 0.04f && on) Felt?.Invoke(0.004f);
    }

    // ------------------------------------------------ the choir, and the ice itself
    AudioStreamPlayer3D? _sing; Vector3 _choir; float _boom = 9; public float Singing { get; private set; }
    void Choir() { if (R.Marks.Find(m => m.What == "choir") is not { } m) return; _choir = new Vector3(m.X, m.Y + 1.5f, m.Z); if (Sfx.I.Find("land_choir") is { } s) { if (s is AudioStreamOggVorbis o) o.Loop = true; _sing = new AudioStreamPlayer3D { Stream = s, UnitSize = 9, MaxDistance = 160, VolumeDb = -4, Bus = "Fx", Position = _choir }; AddChild(_sing); _sing.Play(); } }

    public void Step(float d, Vector3 eye, Vector3 feet, bool there)
    {
        _t += d; Breathe(d, eye); Look_(d, feet, there); if (_choir != Vector3.Zero) { float near = feet.DistanceTo(_choir), want = there ? Mathf.Clamp(1.2f - near / 26, 0, 1) : 0; want = Mathf.Max(want, L.Pulse.W > 0 && Mathf.Abs(new Vector2(L.Pulse.X - _choir.X, L.Pulse.Y - _choir.Z).Length() - L.Pulse.Z) < 6 ? 1 : 0); Singing = Mathf.MoveToward(Singing, want, d * (want > Singing ? 0.8f : 0.22f)); World.Sing(Singing); if (_sing != null) { _sing.VolumeDb = Mathf.Lerp(-16, 1, Singing); _sing.PitchScale = 1 - 0.03f * World.Worry; } }
        // the plain talks: the great world pulls at it, and far off something gives. More and more often as the visit goes on
        if ((_boom -= d) < 0) { float w = World.Worry; _boom = _r.RandfRange(7, 19) * Mathf.Lerp(1.3f, 0.32f, w); float a = _r.Randf() * Mathf.Tau, r = _r.RandfRange(Mathf.Lerp(120, 40, w), 260); var at = feet + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); LandEar.At("land_ice", this, at, Mathf.Lerp(-7, 2, w), _r.RandfRange(0.82f, 1.18f), 40, 900); if (w > 0.35f) Felt?.Invoke(0.004f + 0.010f * w * _r.Randf()); }
    }
}

/// <summary>Pictures and numbers that every icy surface needs.</summary>
public static class LandIceSkin
{
    static readonly float[] Tile = { 6, 6, 2.4f, 2.6f, 3.2f, 2.2f }, High = { 0.0414f, 0.225f, 0.1935f, 0.0389f, 0.0896f, 0.0439f }, Rough = { 0.10f, 0.34f, 0.40f, 0.78f, 0.52f, 0.50f };
    public static void Give(ShaderMaterial m, LandWorld w)
    {
        if (LandLook.Pic<Texture>("ice_a.jpg") is { } a) m.SetShaderParameter(Nm.Of("tex_a"), a); if (LandLook.Pic<Texture>("ice_n.jpg") is { } n) m.SetShaderParameter(Nm.Of("tex_n"), n); m.SetShaderParameter(Nm.Of("tile"), Tile); m.SetShaderParameter(Nm.Of("high"), High); m.SetShaderParameter(Nm.Of("rough_of"), Rough); const string S = "res://assets/textures/space/"; m.SetShaderParameter(Nm.Of("globe_map"), Keep.Load<Texture2D>(S + "living.jpg")); m.SetShaderParameter(Nm.Of("globe_cloud"), Keep.Load<Texture2D>(S + "living_clouds.jpg")); m.SetShaderParameter(Nm.Of("globe_way"), w.Globe); m.SetShaderParameter(Nm.Of("globe_turn"), w.GlobeTurn);
    }
    static ArrayMesh[]? _flowers;
    /// <summary>Flowers of frost: a rosette of thin ferns. The shader cuts their edges.</summary>
    public static Mesh Flower(int take)
    {
        if (_flowers == null) { _flowers = new ArrayMesh[3]; for (int k = 0; k < 3; k++) { var g = new RandomNumberGenerator { Seed = (ulong)(k * 17 + 5) }; var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var c = new List<Color>(); var ix = new List<int>(); int blades = 9 + k * 3; for (int b = 0; b < blades; b++) { float a = b * 2.39996f + g.RandfRange(-0.2f, 0.2f), rise = g.RandfRange(0.35f, 1.15f), l = g.RandfRange(0.13f, 0.24f), w = l * 0.30f, id = g.Randf(); var side = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)); int o = v.Count; const int S = 5; for (int i = 0; i <= S; i++) { float t = i / (float)S, bend = rise - 0.75f * t; var p = new Vector3(Mathf.Cos(a) * Mathf.Cos(bend), Mathf.Sin(bend), Mathf.Sin(a) * Mathf.Cos(bend)) * l * t + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.012f; float ww = w * Mathf.Sin(Mathf.Pi * Mathf.Pow(Mathf.Clamp(t * 0.93f + 0.05f, 0, 1), 0.72f)); var nn = side.Cross(new Vector3(Mathf.Cos(a) * Mathf.Cos(bend - 0.4f), Mathf.Sin(bend - 0.4f), Mathf.Sin(a) * Mathf.Cos(bend - 0.4f))).Normalized(); if (nn.Y < 0) nn = -nn; for (int q = -1; q <= 1; q += 2) { v.Add(p + side * ww * q * 0.5f); n.Add(nn); uv.Add(new Vector2(q * 0.5f + 0.5f, t)); c.Add(new Color(t, id, 1, 1)); } if (i > 0) { int e = o + i * 2; ix.AddRange(new[] { e - 2, e - 1, e, e - 1, e + 1, e }); } } } var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v.ToArray(); arr[(int)Mesh.ArrayType.Normal] = n.ToArray(); arr[(int)Mesh.ArrayType.TexUV] = uv.ToArray(); arr[(int)Mesh.ArrayType.Color] = c.ToArray(); arr[(int)Mesh.ArrayType.Index] = ix.ToArray(); _flowers[k] = new ArrayMesh(); _flowers[k].AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); } } return _flowers[take % 3];
    }
}

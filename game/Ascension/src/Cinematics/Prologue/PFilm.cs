using Godot;

namespace Ascension;

/// <summary>The colour of a scene, applied in the last pass.</summary>
internal sealed record ProLook(Vector3 Shadows, Vector3 Mids, Vector3 Highs, float Sat = 1f, float Contrast = 1.25f, float Exposure = 1f, float Grain = 0.05f, float Halation = 0.45f, float Vignette = 0.45f, float Lift = 0f, float News = 0f, float Fringe = 0.0014f);

/// <summary>What the camera and the shutter do on one frame. A shot fills this in from the time alone, so any moment can be opened directly.</summary>
internal sealed class ProFrame
{
    public Vector3 Pos, At, Up = Vector3.Up; public float Roll, Lens = 35, Focus = 4, Blur = 0.05f, Shake = 0.03f, Near = 0.05f, Far = 3000;
    public float Shutter = 0.02f, Ghost, SmearZoom, SmearRot, Fade = 1, Flash, Breathe = 1, Damage, Loss, Collapse, Gain = 1; public Vector2 Smear; public ProLook ProLook = null!;
    public float Barrel = 0.018f, Lod = 2f;
    /// <summary>A rail: the camera leans in or slides at one even speed, and is still moving when the shot is over.</summary>
    public void Rail(Vector3 p0, Vector3 p1, Vector3 a0, Vector3 a1, float p) { Pos = p0.Lerp(p1, p); At = a0.Lerp(a1, p); }
    public void Rail(Vector3 p0, Vector3 p1, Vector3 at, float p) => Rail(p0, p1, at, at, p);
}

/// <summary>
/// The film pipeline: the 3D stage is rendered at the shape of the picture, laid over the frames before it (the slow shutter),
/// then printed through one pass for lens, halation, colour and grain.
/// </summary>
internal sealed partial class ProFilm : CanvasLayer
{
    public SubViewport Stage = null!; public Camera3D Eye = null!; public ProTitleCard Titles = null!; public Rect2 Area;
    SubViewport _accum = null!, _halo = null!, _titleVp = null!; ColorRect _screen = null!, _mix = null!, _haloRect = null!, _black = null!; ShaderMaterial _grade = null!, _mixMat = null!, _haloMat = null!;
    readonly CameraAttributesPractical _lens = new(); Vector2I _size; bool _cut = true; int _since;
    public Texture2D Picture => _accum.GetTexture();

    public override void _Ready()
    {
        Layer = 1; ProcessMode = ProcessModeEnum.Always;
        _black = new ColorRect { Color = Colors.Black }; _black.SetAnchorsPreset(Control.LayoutPreset.FullRect); AddChild(_black);
        Stage = new SubViewport { OwnWorld3D = true, UseHdr2D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Always, HandleInputLocally = false, GuiDisableInput = true, PositionalShadowAtlasSize = Gfx.ShotMode ? 2048 : 6144, PhysicsObjectPicking = false, MeshLodThreshold = 3f };
        Stage.PositionalShadowAtlasQuad0 = Viewport.PositionalShadowAtlasQuadrantSubdiv.Subdiv1; Stage.PositionalShadowAtlasQuad1 = Viewport.PositionalShadowAtlasQuadrantSubdiv.Subdiv4; Stage.PositionalShadowAtlasQuad2 = Viewport.PositionalShadowAtlasQuadrantSubdiv.Subdiv4; Stage.PositionalShadowAtlasQuad3 = Viewport.PositionalShadowAtlasQuadrantSubdiv.Subdiv16;
        if (Gfx.ShotMode) Stage.ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Fxaa;
        else { Stage.Msaa3D = Gfx.Quality >= Gfx.Level.High ? Viewport.Msaa.Msaa2X : Viewport.Msaa.Disabled; Stage.ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Smaa; Stage.Scaling3DMode = Viewport.Scaling3DModeEnum.Fsr; Stage.FsrSharpness = 0.6f; }
        AddChild(Stage);
        Eye = new Camera3D { KeepAspect = Camera3D.KeepAspectEnum.Width, Attributes = _lens, Current = true, PhysicsInterpolationMode = Node.PhysicsInterpolationModeEnum.Off }; Stage.AddChild(Eye);
        _titleVp = new SubViewport { TransparentBg = true, Disable3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Always, GuiDisableInput = true }; AddChild(_titleVp); Titles = new ProTitleCard(); _titleVp.AddChild(Titles);
        _accum = new SubViewport { Disable3D = true, UseHdr2D = true, RenderTargetClearMode = SubViewport.ClearMode.Never, RenderTargetUpdateMode = SubViewport.UpdateMode.Always, GuiDisableInput = true }; AddChild(_accum);
        _mixMat = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/prologue/accum.gdshader") }; _mix = new ColorRect { Material = _mixMat }; _accum.AddChild(_mix);
        _halo = new SubViewport { Disable3D = true, UseHdr2D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Always, GuiDisableInput = true }; AddChild(_halo);
        _haloMat = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/prologue/halo.gdshader") }; _haloRect = new ColorRect { Material = _haloMat }; _halo.AddChild(_haloRect);
        _grade = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/prologue/grade.gdshader") }; _screen = new ColorRect { Material = _grade, MouseFilter = Control.MouseFilterEnum.Ignore }; AddChild(_screen);
        Fit(true); _mixMat.SetShaderParameter(Nm.Of("pic"), Stage.GetTexture()); _haloMat.SetShaderParameter(Nm.Of("pic"), _accum.GetTexture()); _grade.SetShaderParameter(Nm.Of("pic"), _accum.GetTexture()); _grade.SetShaderParameter(Nm.Of("halo"), _halo.GetTexture()); _grade.SetShaderParameter(Nm.Of("titles"), _titleVp.GetTexture());
        _lens.DofBlurFarEnabled = _lens.DofBlurNearEnabled = true; _lens.DofBlurFarTransition = _lens.DofBlurNearTransition = -1;
    }

    void Fit(bool force = false)
    {
        var vis = GetViewport().GetVisibleRect().Size; float h = Mathf.Min(vis.Y, vis.X / 2.39f); Area = new Rect2(0, (vis.Y - h) * 0.5f, vis.X, h); _screen.Position = Area.Position; _screen.Size = Area.Size;
        var win = GetWindow().Size; float s = win.X / Mathf.Max(vis.X, 1); var px = new Vector2I(Mathf.Max(64, Mathf.RoundToInt(Area.Size.X * s)), Mathf.Max(32, Mathf.RoundToInt(Area.Size.Y * s)));
        if (px == _size && !force) return; _size = px; _cut = true;
        Stage.Size = px; if (!Gfx.ShotMode) { float budget = Gfx.Quality switch { Gfx.Level.Ultra => 2.1e6f, Gfx.Level.High => 1.75e6f, Gfx.Level.Medium => 1.2e6f, _ => 0.8e6f }; Stage.Scaling3DScale = Mathf.Clamp(Mathf.Sqrt(budget / (px.X * (float)px.Y)), 0.5f, 1f); } _accum.Size = px; _titleVp.Size = px; _halo.Size = new Vector2I(Mathf.Max(16, px.X / 6), Mathf.Max(8, px.Y / 6)); _mix.Size = px; _haloRect.Size = _halo.Size; Titles.Scale = Vector2.One * (px.Y / 1000f); Titles.Size = new Vector2(px.X / (px.Y / 1000f), 1000);
        _haloMat.SetShaderParameter(Nm.Of("px"), new Vector2(1f / _halo.Size.X, 1f / _halo.Size.Y)); _grade.SetShaderParameter(Nm.Of("aspect"), (float)px.X / px.Y); _grade.SetShaderParameter(Nm.Of("lines_v"), (float)px.Y);
    }

    /// <summary>The next frame starts a new shot: forget the light of the last one.</summary>
    public void Cut() => _cut = true;

    // a heavy camera on a good head: it breathes, it never shakes
    static float N(double t, float s) => (float)(Math.Sin(t * 0.41 + s) * 0.62 + Math.Sin(t * 0.93 + s * 2.3) * 0.28 + Math.Sin(t * 1.9 + s * 4.1) * 0.10);

    public void Show(ProFrame f, double t, double delta, Godot.Environment env)
    {
        Fit(); if (_cut) _since = 0; // the haze is blended over time: start it afresh, or the last place colours the first half second of this one
        if (env.VolumetricFogEnabled && _since < 12) { env.VolumetricFogTemporalReprojectionAmount = Mathf.Min(0.9f, _since / (_since + 1f)); _since++; }
        Eye.Environment = env; Eye.Near = f.Near; Eye.Far = f.Far; if (Stage.MeshLodThreshold != f.Lod) Stage.MeshLodThreshold = f.Lod;
        float fov = Mathf.RadToDeg(2 * Mathf.Atan(24.9f / (2 * f.Lens))); Eye.Fov = Mathf.Clamp(fov, 1, 150);
        var d = (f.At - f.Pos); if (d.LengthSquared() < 1e-6f) d = Vector3.Forward; var b = Basis.LookingAt(d.Normalized(), Mathf.Abs(d.Normalized().Dot(f.Up)) > 0.995f ? Vector3.Forward : f.Up);
        float a = Mathf.DegToRad(f.Shake) * Mathf.Min(1.6f, 40f / f.Lens + 0.35f); b *= Basis.FromEuler(new Vector3(a * N(t, 1), a * N(t, 5), a * 0.6f * N(t, 9) + Mathf.DegToRad(f.Roll))); Eye.GlobalTransform = new Transform3D(b, f.Pos + b * new Vector3(N(t, 13), N(t, 17), 0) * f.Shake * 0.01f * Mathf.Min(3f, f.Focus * 0.5f));
        float px = _size.X / 960f; _lens.DofBlurAmount = f.Blur * px; _lens.DofBlurFarEnabled = _lens.DofBlurNearEnabled = f.Blur > 0.001f; _lens.DofBlurFarDistance = f.Focus * 1.02f; _lens.DofBlurNearDistance = f.Focus * 0.98f;
        float k = _cut ? 1f : (float)(1 - Math.Exp(-Math.Max(delta, 1e-4) / Math.Max(f.Shutter, 1e-3))); _mixMat.SetShaderParameter(Nm.Of("k"), k); _cut = false;
        var L = f.ProLook; void P(string n, Variant v) => _grade.SetShaderParameter(n, v);
        P("clock", (float)(t % 1000)); P("smear", f.Smear); P("smear_zoom", f.SmearZoom); P("smear_rot", f.SmearRot); P("ghost", f.Ghost); P("breathe", f.Breathe); P("barrel", f.Barrel); P("fade", f.Fade); P("flash", f.Flash); P("damage", f.Damage); P("loss", f.Loss); P("collapse", f.Collapse);
        P("shadows", L.Shadows); P("mids", L.Mids); P("highs", L.Highs); P("sat", L.Sat); P("contrast", L.Contrast); P("exposure", L.Exposure * f.Gain); P("grain", L.Grain); P("halation", L.Halation); P("vignette", L.Vignette); P("lift", Vector3.One * L.Lift); P("news", L.News); P("fringe", L.Fringe);
    }
}

/// <summary>Everything that is lettering: the mark, the typed dates, the broadcast graphics. Drawn on a 1000 unit high card.</summary>
internal sealed partial class ProTitleCard : Control
{
    public double T; TextureRect? _mark; const float Left = 150, Base = 872;
    public override void _Ready()
    {
        _mark = new TextureRect { Texture = PKit.Texture("95.png"), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, TextureFilter = TextureFilterEnum.LinearWithMipmaps, Position = new Vector2(1642, 196), Size = new Vector2(262, 262), Material = new ShaderMaterial { Shader = new Shader { Code = "shader_type canvas_item; render_mode unshaded; uniform float a = 1.0; void fragment(){ float i = 1.0 - texture(TEXTURE, UV).r; COLOR = vec4(vec3(1.0), a * smoothstep(0.02,0.90,i)); }" } } };
        AddChild(_mark);
    }
    static float SS(double a, double b, double x) => Mathf.SmoothStep(0f, 1f, (float)Math.Clamp((x - a) / (b - a), 0, 1));
    void Type(string s, float x, float y, int size, float gap, float a) { for (int i = 0; i < s.Length; i++) DrawString(Hud.Mono, new Vector2(x + i * gap, y), s[i].ToString(), HorizontalAlignment.Left, -1, size, new Color(0.90f, 0.94f, 0.98f, a)); }
    void Cursor(int n, float gap, double since) { if (since % 0.5 < 0.28) DrawRect(new Rect2(Left + n * gap + 2, Base - 23, 13, 26), new Color(0.90f, 0.94f, 0.98f, 0.85f)); }

    void Note(string text, float y) { text = Pads.Fill(text); var at = new Vector2(Size.X - 330, y); DrawStringOutline(Hud.Sans, at, text, HorizontalAlignment.Left, -1, 23, 9, new Color(0, 0, 0, 0.45f)); DrawString(Hud.Sans, at, text, HorizontalAlignment.Left, -1, 23, new Color(0.97f, 0.95f, 0.91f, 0.95f)); }
    public void Tick(double t) { T = t; if (_mark != null) { float a = SS(3.2, 4.35, t) * (1 - SS(6.12, 7.44, t)); _mark.Visible = a > 0.001f; ((ShaderMaterial)_mark.Material).SetShaderParameter(Nm.Of("a"), a); } QueueRedraw(); }

    void Skipping() { if (Prologue.SkipHold > 0.02f) { Note(Pads.Both("Hold Esc to skip", "Hold [leave] to skip"), 926); DrawRect(new Rect2(Size.X - 330, 940, 180, 2), new Color(1, 1, 1, 0.2f)); DrawRect(new Rect2(Size.X - 330, 940, 180 * Prologue.SkipHold, 2), new Color(1f, 0.72f, 0.4f, 0.95f)); } }
    public override void _Draw()
    {
        double t = T; const float gap = 24;
        if (Prologue.Waiting) { Cursor(0, gap, Time.GetTicksMsec() / 1000.0); Skipping(); return; }
        float m = SS(3.45, 4.5, t) * (1 - SS(6.1, 7.4, t)); if (m > 0.001f) { const string s = "STUDIO 95"; for (int i = 0; i < s.Length; i++) DrawString(Hud.SansBold, new Vector2(1660 + i * 26.5f, 500), s[i].ToString(), HorizontalAlignment.Left, -1, 22, new Color(0.95f, 0.97f, 1f, m)); }
        if (t >= 8.2 && t < 12.8) { const string s = "EARTH · 2052"; int n = Math.Min(s.Length, 1 + (int)((t - 8.2) / 0.119)); float a = 1 - SS(11.15, 12.08, t); Type(s[..n], Left, Base, 32, gap, a); if (t < 11.3) Cursor(n, gap, n < s.Length ? 0 : t - 9.6); }
        if (t >= 35.2 && t < 36.55) { int n = Math.Clamp(1 + (int)Math.Floor((t - 35.4) / 0.085), 0, 4); Type("2060"[..n], Left, Base, 32, gap, 1); Cursor(n, gap, 0); }
        if (t >= 36.55 && t < 56.08)
        {
            float b = 0.55f + 0.45f * Mathf.Sin((float)t * 4.2f); DrawRect(new Rect2(150, 104, 96, 38), new Color(0.70f, 0.09f, 0.07f)); DrawCircle(new Vector2(170, 123), 6, new Color(1, 1, 1, b)); DrawString(Hud.SansBold, new Vector2(186, 132), "LIVE", HorizontalAlignment.Left, -1, 25, Colors.White);
        }
        if (t >= 41.52 && t < 49.96)
        {
            float w = SS(41.52, 41.95, t) * (1 - SS(49.55, 49.9, t)); DrawRect(new Rect2(150, 780, 842 * w, 82), new Color(0.015f, 0.03f, 0.045f, 0.86f)); DrawRect(new Rect2(150, 780, 8, 82 * Mathf.Min(1, w * 3)), new Color(0.86f, 0.13f, 0.1f));
            if (w > 0.97f) DrawString(Hud.SansBold, new Vector2(182, 834), "VOLUNTEER BECOMES FIRST HUMAN TO MERGE", HorizontalAlignment.Left, -1, 40, new Color(0.95f, 0.97f, 1f));
        }
        if (t >= Prologue.Dry + 7.7 && t < Prologue.End)
        {
            int c = 1 + (int)((t - Prologue.Dry - 7.7) / 0.09); Type("EARTH · "[..Math.Min(8, c)], Left, Base, 32, gap, 1); float x = Left + 8 * gap; double s = t - Prologue.Dry - 8.61;
            if (s < 0) { int n = Math.Clamp(c - 8, 0, 2); Type("20"[..n], x, Base, 32, gap, 1); Cursor(Math.Min(8, c) + n, gap, 0); }
            else { float blur = SS(1.1, 2.85, s); for (int i = 0; i < 7; i++) { long y = 2060 + (long)(5.0 * (Math.Exp(Math.Max(0, s - i * 0.004) * 3.15) - 1)); Type(y.ToString(), x, Base + i * blur * 2.2f, 32, gap, i == 0 ? 1 - 0.72f * blur : blur * 0.19f); } }
        }
        Skipping();
        if (Prologue.PausedNow) Note("Paused", 890);
    }
}

/// <summary>One place. Built once, hidden until its shots come up.</summary>
internal abstract partial class ProFilmSet : Node3D
{
    public Godot.Environment Env = null!; public ProLook ProLook = new(Vector3.One, Vector3.One, Vector3.One); public bool Ready_;
    public abstract void Build();
    public virtual void Tick(double t) { }
    protected static readonly RandomNumberGenerator R = new() { Seed = 95 };
    protected static float Rf(float a, float b) => R.RandfRange(a, b);
    protected static Vector3 V(float x, float y, float z) => new(x, y, z);
    protected static Color L(float r, float g, float b) => PKit.Lin(r, g, b);
    protected static float SS(double a, double b, double x) { float p = (float)Math.Clamp((x - a) / (b - a), 0, 1); return p * p * (3 - 2 * p); }
    protected static float Hash(double n) { double s = Math.Sin(n * 12.9898) * 43758.5453; return (float)(s - Math.Floor(s)); }
    protected MeshInstance3D Ground(Material m, float w, float d, Vector3 at, int sub = 0) => PKit.Put(this, new PlaneMesh { Size = new Vector2(w, d), SubdivideWidth = sub, SubdivideDepth = sub }, new Transform3D(Basis.Identity, at), m, false);
    protected MeshInstance3D Sky(params (string, Variant)[] p) => PKit.Put(this, new SphereMesh { Radius = 1, Height = 2, RadialSegments = 48, Rings = 24 }, new Transform3D(Basis.Identity.Scaled(Vector3.One * 9000), Vector3.Zero), PKit.Shade("sky_dusk", p), false);
    protected static (ProFolk f, ShaderMaterial m) Who(string n, params (string, Variant)[] p) { var f = ProPeople.Get(n); return (f, f.Dress(p)); }
    /// <summary>Scatter people. Each gets a clip, a phase and a speed of its own.</summary>
    protected void Crowd(string who, IReadOnlyList<Transform3D> at, Func<int, (string clip, float pace)> act, params (string, Variant)[] p)
    { if (at.Count == 0) return; var (f, m) = Who(who, p); var ph = new float[at.Count]; for (int i = 0; i < ph.Length; i++) ph[i] = R.Randf(); PKit.Field(this, f.Mesh, at, 12f, i => { var a = act(i); return ProPeople.Custom(a.clip, ph[i], a.pace * (0.92f + 0.16f * ph[(i + 1) % ph.Length])); }, m, true, 2.5f); }
}

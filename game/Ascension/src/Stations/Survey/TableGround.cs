using Ascension.Core;
using Ascension.Core.Land;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>
/// The place itself on the table. The globe goes out and a round piece of its ground stands up in its stead, the very ground a crew walks on. Over it he flies the scout's light,
/// or he leads a crew's crawler through it. The rules are <see cref="ScoutRun"/> and <see cref="CrawlRun"/>; the words over it are drawn by <see cref="TableSheet"/>.
/// </summary>
public partial class TableGround : Node3D
{
    /// <summary>For tests: "--relief 0" leaves the small ground out, "--relief 2" plays every place on it, also where the landing has the machines' own eyes.</summary>
    static string Wish => Shot.I?.Arg("relief") ?? ""; public static bool Always; public static bool Ready_ => Wish is not ("0" or "off");
    /// <summary>Is this one played here? The landing takes it over wherever it has the ground and can look through the machine's own eyes.</summary>
    public static bool Plays(SiteState s, How how) => Ready_ && s.World < 3 && how != How.OnFoot && (Always || Wish == "2" || Landfall.Go == null || !Landfall.Plays.Contains(how) || !Landfall.Worlds.Contains(s.World));
    public const float Wide = 0.74f, Rise = 1.55f; const float Foot = 0.972f;
    public GroundPlan? Plan { get; private set; } public ScoutRun? Scout { get; private set; } public CrawlRun? Crawl { get; private set; }
    /// <summary>0 the globe, 1 the ground.</summary>
    public float Show { get; private set; } public bool Open { get; private set; } public bool Waiting { get; private set; }
    /// <summary>The last thing that happened, for the words over the table: what, which, and how long ago.</summary>
    public (string What, int Id, float Age) Last { get; private set; } = ("", 0, 99);

    readonly SurveyTable _t = null!; readonly Dictionary<int, Task<GroundPlan>> _made = new(); static LandData? _land; MeshInstance3D _slab = null!; ShaderMaterial _m = null!; Node3D _scout = null!, _crawler = null!; SpotLight3D _lamp = null!; MeshInstance3D _beam = null!; Spark _dot = null!; readonly Spark[] _way = new Spark[26]; CraftPiece? _craft; Image _seen = null!; ImageTexture _seenT = null!; byte[] _mask = new byte[M * M]; const int M = 96; float _clock, _gait, _tick, _pressed; Vector2 _aim; bool _asked; readonly List<(Node3D n, Transform3D rest, float phase)> _legs = new();
    const uint Own = 1u << 19;
    public TableGround() { } public TableGround(SurveyTable t) => _t = t;
    LabTable T => _t.T; static LandData Land => _land ??= LandData.Parse(Godot.FileAccess.GetFileAsString("res://data/land.json"));

    // ------------------------------------------------ made ahead, while he reads the card
    static SiteState Copy(SiteState s) => new() { Id = s.Id, World = s.World, Terrain = s.Terrain, Lat = s.Lat, Lon = s.Lon, Seed = s.Seed, Truth = s.Truth, Kind = s.Kind, Hazards = s.Hazards.Select(h => new HazardState { Kind = h.Kind, Strength = h.Strength }).ToList(), Swells = new(s.Swells), Met = s.Met.ToList(), Finds = s.Finds.ToList() };
    /// <summary>Begin to make a place, so that it is there when he asks for it.</summary>
    public Task<GroundPlan> Prepare(SiteState s) { if (_made.TryGetValue(s.Id, out var t) && !t.IsFaulted) return t; if (_kept.FirstOrDefault(k => k.Site == s.Id) is { } old) return Task.FromResult(old); if (_made.Count > 3) _made.Clear(); var c = Copy(s); var data = SurveyDirector.Data; var land = Land; return _made[s.Id] = Task.Run(() => GroundPlan.Make(c, data, land)); }
    /// <summary>Places that have been made are kept, the last few of them.</summary>
    readonly List<GroundPlan> _kept = new();
    void Keep_(GroundPlan p) { _made.Remove(p.Site); _kept.RemoveAll(k => k.Site == p.Site); _kept.Add(p); if (_kept.Count > 5) _kept.RemoveAt(0); }

    // ------------------------------------------------ the things on it
    static ArrayMesh? _disc;
    static ArrayMesh Disc()
    {
        if (_disc != null) return _disc; const int R = 104, S = 232; var v = new List<Vector3>(); var uv = new List<Vector2>(); var ix = new List<int>(); v.Add(Vector3.Zero); uv.Add(Vector2.Zero);
        for (int r = 1; r <= R; r++) for (int s = 0; s < S; s++) { float a = s * Mathf.Tau / S, k = r / (float)R; v.Add(new Vector3(Mathf.Cos(a) * k, 0, Mathf.Sin(a) * k)); uv.Add(Vector2.Zero); } int P(int r, int s) => 1 + (r - 1) * S + s % S; for (int s = 0; s < S; s++) ix.AddRange(new[] { 0, P(1, s), P(1, s + 1) }); for (int r = 1; r < R; r++) for (int s = 0; s < S; s++) ix.AddRange(new[] { P(r, s), P(r + 1, s), P(r + 1, s + 1), P(r, s), P(r + 1, s + 1), P(r, s + 1) });
        const int H = 7; int o = v.Count; for (int h = 0; h <= H; h++) for (int s = 0; s <= S; s++) { float a = s * Mathf.Tau / S; v.Add(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a))); uv.Add(new Vector2(1, h / (float)H)); } for (int h = 0; h < H; h++) for (int s = 0; s < S; s++) { int a = o + h * (S + 1) + s, b = a + S + 1; ix.AddRange(new[] { a, b, b + 1, a, b + 1, a + 1 }); }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v.ToArray(); arr[(int)Mesh.ArrayType.Normal] = v.Select(_ => Vector3.Up).ToArray(); arr[(int)Mesh.ArrayType.TexUV] = uv.ToArray(); arr[(int)Mesh.ArrayType.Index] = ix.ToArray(); _disc = new ArrayMesh(); _disc.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); _disc.CustomAabb = new Aabb(new Vector3(-Wide, -0.02f, -Wide), new Vector3(Wide * 2, 0.7f, Wide * 2)); return _disc;
    }
    public override void _Ready()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; Position = new Vector3(0, Foot, 0); Visible = false; _m = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/lab/ground.gdshader")! }; _m.SetShaderParameter(Nm.Of("noise_tex"), Dusty()); _slab = new MeshInstance3D { Name = "Slab", Mesh = Disc(), MaterialOverride = _m, Layers = 1 | LabTable.Casts | Own, GIMode = GeometryInstance3D.GIModeEnum.Disabled }; AddChild(_slab);
        _seen = Image.CreateFromData(M, M, false, Image.Format.R8, _mask); _seenT = ImageTexture.CreateFromImage(_seen); _m.SetShaderParameter(Nm.Of("seen"), _seenT);
        // the scout: a small body with four rings round its rotors, and the light under it
        _scout = new Node3D { Name = "Scout" }; AddChild(_scout); StandardMaterial3D Metal(string c, float rough, float metal, float glow = 0) => new() { AlbedoColor = new Color(c), Roughness = rough, Metallic = metal, EmissionEnabled = glow > 0, Emission = new Color(c), EmissionEnergyMultiplier = glow }; var white = Metal("#d8d2c4", 0.42f, 0.05f); var brass = Metal("#b9803f", 0.30f, 0.9f); var dark = Metal("#1b1a19", 0.5f, 0.4f); void Add(Node3D to, Mesh mesh, Material mat, Vector3 at, Vector3 rot = default, Vector3? size = null) { var n = new MeshInstance3D { Mesh = mesh, MaterialOverride = mat, Position = at, RotationDegrees = rot, Layers = 1 | LabTable.Casts, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled }; if (size is { } z) n.Scale = z; to.AddChild(n); }
        Add(_scout, new SphereMesh { Radius = 0.0115f, Height = 0.017f, RadialSegments = 24, Rings = 12 }, white, Vector3.Zero, default, new Vector3(1, 1, 1.35f)); Add(_scout, new TorusMesh { InnerRadius = 0.0105f, OuterRadius = 0.0128f, Rings = 32, RingSegments = 8 }, brass, Vector3.Zero, default, new Vector3(1, 1, 1.3f)); Add(_scout, new CylinderMesh { TopRadius = 0.0052f, BottomRadius = 0.0064f, Height = 0.007f, RadialSegments = 20 }, dark, new Vector3(0, -0.0095f, 0));
        for (int i = 0; i < 4; i++) { float a = Mathf.Pi / 4 + i * Mathf.Pi / 2; var at = new Vector3(Mathf.Cos(a) * 0.0235f, 0.001f, Mathf.Sin(a) * 0.0235f); Add(_scout, new CylinderMesh { TopRadius = 0.0013f, BottomRadius = 0.0013f, Height = 0.0235f, RadialSegments = 8 }, dark, at * 0.5f, new Vector3(90, -Mathf.RadToDeg(a) + 90, 0)); Add(_scout, new TorusMesh { InnerRadius = 0.0092f, OuterRadius = 0.0112f, Rings = 32, RingSegments = 8 }, brass, at); Add(_scout, new CylinderMesh { TopRadius = 0.0086f, BottomRadius = 0.0086f, Height = 0.0005f, RadialSegments = 24 }, new StandardMaterial3D { AlbedoColor = new Color(0.8f, 0.82f, 0.85f, 0.16f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.4f }, at); }
        _lamp = new SpotLight3D { Name = "Light", LightColor = new Color("#fff0da"), LightEnergy = 0, SpotRange = 0.6f, SpotAngle = 30, SpotAngleAttenuation = 0.7f, SpotAttenuation = 0.4f, ShadowEnabled = false, LightVolumetricFogEnergy = 0, LightSpecular = 0.4f, LightCullMask = Own, RotationDegrees = new Vector3(-90, 0, 0), Position = new Vector3(0, -0.012f, 0) }; _scout.AddChild(_lamp);
        _beam = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.05f, BottomRadius = 0.5f, Height = 1, RadialSegments = 40, Rings = 1, CapTop = false, CapBottom = false }, MaterialOverride = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/lab/beam.gdshader")!, RenderPriority = 6 }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled }; _scout.AddChild(_beam); AddChild(_dot = new Spark()); for (int i = 0; i < _way.Length; i++) AddChild(_way[i] = new Spark());
        // the crawler: the ship's own, the size of a beetle
        _crawler = new Node3D { Name = "Crawler" }; AddChild(_crawler); if (ResourceLoader.Exists("res://assets/models/props/crawler.glb") && Keep.Load<PackedScene>("res://assets/models/props/crawler.glb") is { } s) { var n = s.Instantiate<Node3D>(); n.Scale = Vector3.One * 0.185f; n.Position = new Vector3(0, 0.0130f, 0); _crawler.AddChild(n); Mats.Dress(n); foreach (var g in n.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>()) { g.Layers = 1 | LabTable.Casts; g.GIMode = GeometryInstance3D.GIModeEnum.Disabled; g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; } for (int i = 1; i <= 6; i++) if (n.FindChild($"mv_leg{i}_a", true, false) is Node3D leg) _legs.Add((leg, leg.Transform, i % 2 == 0 ? 0 : Mathf.Pi)); } else Add(_crawler, new BoxMesh { Size = new Vector3(0.03f, 0.014f, 0.045f) }, white, new Vector3(0, 0.012f, 0));
    }
    static NoiseTexture2D? _dusty; static Texture2D Dusty() => _dusty ??= new NoiseTexture2D { Width = 256, Height = 256, Seamless = true, GenerateMipmaps = true, Noise = new FastNoiseLite { Seed = 5, Frequency = 0.028f, FractalOctaves = 4 } };

    // ------------------------------------------------ from metres to the table
    float K => Wide / (Plan?.R ?? 220); float Lift => K * Rise;
    float Top(float x, float z) => Plan is { } p ? 0.035f + (Mathf.Max(p.Height(x, z), p.SeaNow > -900 ? p.SeaNow : -1e6f) - p.Low) * Lift : 0;
    /// <summary>Where a place on the ground stands on the table, in the room. over: metres of the table above it.</summary>
    public Vector3 On(float x, float z, float over = 0) => GlobalTransform * new Vector3(x * K, Top(x, z) * _up + over, z * K); float _up;
    /// <summary>The ground under a line of sight.</summary>
    Vector2? Under(Vector3 o, Vector3 n)
    {
        var inv = GlobalTransform.AffineInverse(); o = inv * o; n = (inv.Basis * n).Normalized(); if (n.Y > -0.05f || Plan is not { } p) return null; float y = 0.08f; Vector3 q = default; for (int i = 0; i < 6; i++) { q = o + n * ((y - o.Y) / n.Y); float x = q.X / K, z = q.Z / K; p.Keep(ref x, ref z, 0.99f); y = Mathf.Lerp(y, Top(x, z), 0.7f); } return new Vector2(q.X / K, q.Z / K);
    }

    void Fresh(bool known)
    {
        var p = Plan!; int n = GroundPlan.N; var f = new float[n * n * 4]; bool small = p.World == WorldKind.Living; for (int i = 0; i < n * n; i++) { f[i * 4] = p.Y[i]; f[i * 4 + 1] = small ? -1000 : p.Pool[i]; f[i * 4 + 2] = small ? p.Basins[i] : 0; } var b = new byte[f.Length * 4]; Buffer.BlockCopy(f, 0, b, 0, b.Length); _m.SetShaderParameter(Nm.Of("land"), ImageTexture.CreateFromImage(Image.CreateFromData(n, n, false, Image.Format.Rgbaf, b))); _m.SetShaderParameter(Nm.Of("skin"), ImageTexture.CreateFromImage(Image.CreateFromData(n, n, false, Image.Format.Rgba8, p.Skin)));
        _m.SetShaderParameter(Nm.Of("metres"), p.R); _m.SetShaderParameter(Nm.Of("wide"), Wide); _m.SetShaderParameter(Nm.Of("rise"), Lift); _m.SetShaderParameter(Nm.Of("low"), p.Low); _m.SetShaderParameter(Nm.Of("world"), (int)p.World); Array.Fill(_mask, known ? (byte)255 : (byte)0); _seen.SetData(M, M, false, Image.Format.R8, _mask); _seenT.Update(_seen);
        _scout.Visible = _crawler.Visible = false; _craft?.QueueFree(); _craft = null; foreach (var w in _way) w.Visible = false; _dot.Visible = false; Last = ("", 0, 99);
    }
    void Light(float x, float z, float round) { int r = Mathf.CeilToInt(round / Plan!.R * M * 0.5f) + 1, ci = (int)((x / Plan.R + 1) * 0.5f * M), cj = (int)((z / Plan.R + 1) * 0.5f * M); bool any = false; for (int j = Math.Max(0, cj - r); j <= Math.Min(M - 1, cj + r); j++) for (int i = Math.Max(0, ci - r); i <= Math.Min(M - 1, ci + r); i++) { float d = GroundPlan.Dist(((i + 0.5f) / M * 2 - 1) * Plan.R, ((j + 0.5f) / M * 2 - 1) * Plan.R, x, z) / round; byte v = (byte)(255 * Mathf.Clamp((1.12f - d) * 3.2f, 0, 1)); if (v > _mask[j * M + i]) { _mask[j * M + i] = v; any = true; } } if (any) { _seen.SetData(M, M, false, Image.Format.R8, _mask); _seenT.Update(_seen); } }

    // ------------------------------------------------ playing
    /// <summary>He has asked to be let go: what has been found so far counts.</summary>
    public void CallOff() => _asked = true;
    /// <summary>For scripts: where the light should go, or the crawler. Metres on the ground. Null gives it back to the hand.</summary>
    public Vector2? Steer;
    public async Task<LandingResult> Play(SiteState s, How how, int cases, CraftFit fit)
    {
        Open = true; Waiting = true; _asked = false; _up = 0; Show = 0; Scout = null; Crawl = null; Plan = null; try
        {
            var making = Prepare(s); ulong t0 = Time.GetTicksMsec(); while (!making.IsCompleted) { await Frame(); if (Time.GetTicksMsec() - t0 > 40000) throw new TimeoutException("the ground was never made"); } var ground = await making; Keep_(ground); Plan = ground.Again(Copy(s)); Waiting = false; Fresh(s.Scouted || s.Visits > 2); foreach (var q in Plan.Spots) q.Seen = q.Seen || how == How.Crawler && s.Scouted && q.Find.Marked; Visible = true;
            if (how == How.Drone) { Scout = new ScoutRun(Plan); _scout.Visible = true; } else { Crawl = new CrawlRun(Plan, cases); _crawler.Visible = true; } if (how != How.Drone) { _craft = new CraftPiece(fit); AddChild(_craft); } _aim = new Vector2(0, Plan.R * 0.2f); Sfx.I.Play("ui_scan", -7, 0.7f, "Ui");
            while (Show < 1) { Show = Mathf.Min(1, Show + await Frame() / 1.5f); Draw(0); } float held = 0; SurveyDirector.I!.Once(how == How.Drone ? "sv_fly" : "sv_lead", how == How.Drone ? "sv_teach_fly_1" : "sv_teach_lead_1");
            while (!(Scout?.Over ?? Crawl!.Over) && !_asked) { float d = await Frame(); if (GetTree().Paused) continue; Hand(d, ref held); Draw(d); }
            var r = Scout?.Result(_asked) ?? Crawl!.Result(_asked); Sfx.I.Play(r.Harm >= 0.5 ? "ui_warning" : "ui_complete", -8, 1, "Ui"); for (float w = 0; w < 1.1f;) { w += await Frame(); Draw(0); } while (Show > 0) { Show = Mathf.Max(0, Show - await Frame() / 0.9f); Draw(0); } return r;
        }
        finally { if (IsInstanceValid(this)) { Open = Waiting = false; Visible = false; Show = 0; Scout = null; Crawl = null; Steer = null; } }
    }
    async Task<float> Frame() { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (!IsInsideTree() || !_t.Active) throw new OperationCanceledException(); return (float)Math.Min(0.05, GetProcessDeltaTime()); }

    void Hand(float d, ref float held)
    {
        var cam = GetViewport().GetCamera3D(); var m = GetViewport().GetMousePosition(); var stick = Input.GetVector(Nm.Of("left"), Nm.Of("right"), Nm.Of("fwd"), Nm.Of("back")); if (Steer is { } st) _aim = st; else if (Instrument.Pad || stick.LengthSquared() > 0.02f) { var from = Scout != null ? new Vector2(Scout.X, Scout.Z) : new Vector2(Crawl!.X, Crawl.Z); var e = cam.GlobalBasis; var x = new Vector2(e.X.X, e.X.Z).Normalized(); var z = new Vector2(-x.Y, x.X); _aim = from + (x * stick.X + z * stick.Y) * Plan!.R * (Scout != null ? 0.30f : 0.16f); } else if (Under(cam.ProjectRayOrigin(m), cam.ProjectRayNormal(m)) is { } p) _aim = p;
        if (Input.IsActionJustPressed(Nm.Of("leave")) || Input.IsActionJustPressed(Nm.Of("grab_alt")) || Input.IsActionJustPressed(Nm.Of("cancel"))) { _asked = true; return; }
        if (Scout is { } s) { s.Step(d, _aim.X, _aim.Y); Light(s.X, s.Z, s.Beam); while (s.Notes.TryDequeue(out var n)) Heard(n.What, n.Id); _tick -= d * (0.4f + 6.5f * s.Near * s.Near); if (_tick <= 0) { _tick = 1; if (s.Near > 0.05f) Sfx.I.Play("ui_tick", -20 + 9 * s.Near, 0.9f + 0.7f * s.Near, "Ui"); } }
        else if (Crawl is { } c)
        {
            bool on = Steer != null || Input.IsActionPressed(Nm.Of("grab")) || Input.IsActionPressed(Nm.Of("confirm")) || stick.LengthSquared() > 0.1f; _pressed -= d; if (on && _pressed <= 0) { _pressed = 0.14f; c.Go(_aim.X, _aim.Y); } if (!on) _pressed = 0; c.Step(d, on); Light(c.X, c.Z, c.Lamp); while (c.Notes.TryDequeue(out var n)) Heard(n.What, n.Id); if (c.Moving) { held += d; if (held > 0.26f) { held = 0; Sfx.I.Play("crawl_step", -21, 1.5f); } }
        }
    }
    void Heard(string what, int id)
    {
        Last = (what, id, 0); switch (what) { case "find": Sfx.I.Play("ui_lock", -7, 1.1f, "Ui"); break; case "danger": Sfx.I.Play("ui_warning", -13, 1.1f, "Ui"); break; case "took": Sfx.I.Play("sample_drop", -3); Sfx.I.Play("ui_select", -8, 1, "Ui"); break; case "bitten": case "ice": Sfx.I.Play("hull_groan", -6, 1.6f); Sfx.I.Play("ui_alert", -9, 1, "Ui"); break; case "hurt": Sfx.I.Play("ui_alert", -11, 1, "Ui"); break; case "full": Sfx.I.Play("ui_objective", -10, 1, "Ui"); break; }
    }

    /// <summary>Everything as it stands now.</summary>
    void Draw(float d)
    {
        float dt = (float)GetProcessDeltaTime(); _clock += dt; Last = Last with { Age = Last.Age + dt }; var p = Plan!; _up = Show * Show * (3 - 2 * Show); float quake = Crawl?.Shake ?? 0; _m.SetShaderParameter(Nm.Of("up"), Mathf.Max(0.001f, _up)); _m.SetShaderParameter(Nm.Of("clock"), _clock); _m.SetShaderParameter(Nm.Of("sea"), p.SeaNow); _m.SetShaderParameter(Nm.Of("shake"), quake); _m.SetShaderParameter(Nm.Of("ghost"), _up);
        // while it rises its shadow is drawn anew each frame; afterwards nothing here moves that throws one, and the shadows of what walks and flies are painted
        _slab.Position = new Vector3(0, Show is > 0 and < 1 ? 0.00002f * (Engine.GetProcessFrames() % 2) : 0, 0); var star = (GlobalBasis.Inverse() * T.Globe.Star); var things = new Vector4[2]; if (_craft != null) things[0] = new Vector4(-star.X * 0.022f, -star.Z * 0.022f, 0.085f, 0.62f * _up); if (Crawl is { } w0) things[1] = new Vector4(w0.X / p.R - star.X * 0.014f, w0.Z / p.R - star.Z * 0.014f, 0.062f, 0.66f * _up); _m.SetShaderParameter(Nm.Of("things"), things); _m.SetShaderParameter(Nm.Of("lamp"), Crawl is { } w1 ? new Vector4(w1.X / p.R, w1.Z / p.R, 0.30f, 2.6f * _up) : Vector4.Zero); if (Crawl is { } w2) _m.SetShaderParameter(Nm.Of("lamp_way"), new Vector2(Mathf.Sin(w2.Yaw), Mathf.Cos(w2.Yaw)));
        var a = new Vector4[6]; var b = new Vector4[6]; for (int i = 0; i < Math.Min(6, p.Perils.Count); i++) { var q = p.Perils[i]; a[i] = new Vector4(q.X / p.R, q.Z / p.R, q.Round / p.R, q.Known ? _up : 0); b[i] = new Vector4(q.Rest > 0 ? 0 : q.Kind is Hazard.Vents or Hazard.Quakes or Hazard.Tide or Hazard.Storm ? q.Heat : q.Heat * 0.35f, q.Warn, q.Kind == Hazard.Tide ? 1 : 0, q.Swell); } _m.SetShaderParameter(Nm.Of("perils"), a); _m.SetShaderParameter(Nm.Of("beats"), b); _m.SetShaderParameter(Nm.Of("count"), Math.Min(6, p.Perils.Count));
        if (Scout is { } u)
        {
            float high = 0.135f, x = u.X * K, z = u.Z * K, y = Top(u.X, u.Z) * _up; var at = new Vector3(x, Mathf.Lerp(_scout.Position.Y <= 0 ? y + high : _scout.Position.Y, y + high, 1 - Mathf.Exp(-dt * 7)), z); _scout.Position = at; float tilt = 1.1f / Mathf.Max(1, p.R * 0.46f); _scout.Basis = Basis.FromEuler(new Vector3(u.VZ * tilt * 0.32f + 0.05f * u.Shake * Mathf.Sin(_clock * 31), Mathf.Sin(_clock * 0.7f) * 0.2f, -u.VX * tilt * 0.32f + 0.05f * u.Shake * Mathf.Cos(_clock * 27)));
            float r = u.Beam * K, h = Mathf.Max(0.05f, at.Y - y); _lamp.Visible = _beam.Visible = _up > 0.6f; _lamp.SpotAngle = Mathf.RadToDeg(Mathf.Atan(r * 1.12f / h)); _lamp.LightEnergy = (p.World == WorldKind.Ice ? 1.3f : 3.0f) * _up; _lamp.GlobalBasis = new Basis(Vector3.Right, -Mathf.Pi / 2); _beam.GlobalTransform = new Transform3D(new Basis(new Vector3(r * 2, 0, 0), new Vector3(0, h, 0), new Vector3(0, 0, r * 2)), GlobalTransform * new Vector3(x, y + h * 0.5f, z)); ((ShaderMaterial)_beam.MaterialOverride).SetShaderParameter(Nm.Of("power"), 0.34f * _up * (0.8f + 0.5f * u.Near)); _dot.Set(GlobalTransform * (at - new Vector3(0, 0.012f, 0)), 0.045f, new Color("#ffe9c8"), 1.5f * _up);
        }
        if (Crawl is { } c)
        {
            if (_craft != null) { _craft.Position = new Vector3(0, Top(0, 0) * _up, 0); _craft.Scale = Vector3.One * 0.52f * Mathf.Max(0.01f, _up); } var at = On(c.X, c.Z, 0); float e = p.R * 0.012f; var f = On(c.X + Mathf.Sin(c.Yaw) * e, c.Z + Mathf.Cos(c.Yaw) * e, 0) - at; var side = On(c.X + Mathf.Cos(c.Yaw) * e, c.Z - Mathf.Sin(c.Yaw) * e, 0) - at; var up = f.Cross(side).Normalized(); f = f.Normalized(); if (up.LengthSquared() < 0.5f) up = Vector3.Up; var goal = new Basis(up.Cross(f).Normalized(), up, f).Orthonormalized();
            _crawler.GlobalTransform = new Transform3D(new Basis(_crawler.GlobalBasis.Orthonormalized().GetRotationQuaternion().Slerp(goal.GetRotationQuaternion(), 1 - Mathf.Exp(-dt * 9))).Scaled(Vector3.One * Mathf.Max(0.01f, _up)), at + new Vector3(0, 0.0006f, 0) + (c.Hit > 0.05f ? new Vector3(Mathf.Sin(_clock * 61), 0, Mathf.Cos(_clock * 53)) * 0.0012f * c.Hit : Vector3.Zero)); if (c.Moving) _gait += dt * 17; foreach (var (n, rest, ph) in _legs) n.Transform = rest * new Transform3D(new Basis(Vector3.Up, 0.22f * Mathf.Sin(_gait + ph)) * new Basis(Vector3.Forward, 0.12f * Mathf.Max(0, Mathf.Cos(_gait + ph))), Vector3.Zero);
            int i = 0; float left = 0; (float X, float Z) was = (c.X, c.Z); foreach (var w in c.Ahead) { float seg = GroundPlan.Dist(w.X, w.Z, was.X, was.Z), step = p.R * 0.034f; for (float s = step - left; s <= seg && i < _way.Length; s += step) { float k = s / Mathf.Max(seg, 1e-3f); _way[i].Set(On(Mathf.Lerp(was.X, w.X, k), Mathf.Lerp(was.Z, w.Z, k), 0.008f), 0.017f, Hud.Amber, 0.9f * _up * (1 - i / (float)_way.Length * 0.6f)); i++; left = 0; } left = (left + seg) % step; was = w; } for (; i < _way.Length; i++) _way[i].Visible = false; _dot.Set(at + new Vector3(0, 0.020f, 0), 0.05f * (1 + 0.4f * c.Hit), c.Hit > 0.1f ? Hud.Alert : new Color("#ffe2b8"), 0.7f * _up);
        }
    }
}

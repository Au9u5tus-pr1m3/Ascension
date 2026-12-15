using System;
using System.Collections.Generic;
using System.Linq;
using Ascension.Core;
using Ascension.Game.Map;
using Godot;

namespace Ascension.Game.Panels;

/// <summary>
/// The 3D universe map. Three zoom levels (Universe, Milky Way, System) drawn in one SubViewport.
/// Scale is stylised everywhere: real directions and relative order, compressed distances (see MapScale).
/// </summary>
public partial class MapPanel : Control
{
    private enum Level { Universe, Galaxy, System }
    private enum Kind { Sol, Star, Host, Gate, Dest, Galaxy, Cluster, MilkyWay, GalacticCentre, World, SysStar }

    private sealed class Pick
    {
        public Kind Kind;
        public string Name = "";
        public Vector3 Pos;
        public Node3D? Node;
        public object? Data;
        public int Priority;
        public Vector3 At => Node != null && IsInstanceValid(Node) ? Node.GlobalPosition : Pos;
    }

    private sealed class SysTarget
    {
        public string StarName = "";
        public string Spec = "";
        public Color StarColour = new("fff1dc");
        public bool IsSol;
        public string? DestId;
        public string GalaxyName = "Milky Way";
        public Level Parent = Level.Galaxy;
        public Vector3 ParentPos;
    }

    private sealed class GateVis
    {
        public Node3D Root = null!;
        public MeshInstance3D Cross = null!;
        public Label3D Label = null!;
        public StandardMaterial3D Mat = null!;
        public Pick Pick = null!;
    }

    private sealed class Planet
    {
        public Node3D Holder = null!;
        public float Radius, Angle, Speed;
    }

    private readonly record struct LevelCfg(float Min, float Max, float Default, float Focus);

    private static readonly Dictionary<Level, LevelCfg> Cfg = new()
    {
        [Level.Universe] = new LevelCfg(5f, 95f, 58f, 9f),
        [Level.Galaxy] = new LevelCfg(1.1f, 75f, 9f, 2.5f),
        [Level.System] = new LevelCfg(2.5f, 16f, 9f, 4f),
    };

    private const string IntroFlag = "map-gate-intro-played";
    private static readonly Color DiplomacyColour = G.DriveBlue;
    private static readonly Color WarColour = G.Copper;

    private MapData _data = null!;

    // 3D
    private SubViewportContainer _view = null!;
    private SubViewport _vp = null!;
    private Camera3D _cam = null!;
    private Node3D _uniRoot = null!, _galRoot = null!, _sysRoot = null!, _gateRoot = null!;
    private MultiMeshInstance3D _uniRecPoints = null!, _galRecPoints = null!, _uniFleetPoints = null!, _galFleetPoints = null!;
    private ImmediateMesh _fleetLine = null!;
    private Label3D _galFleetLabel = null!, _uniFleetLabel = null!;
    private readonly Dictionary<string, GateVis> _gates = new();
    private readonly Dictionary<string, Label3D> _destLabels = new();
    private readonly Dictionary<string, Pick> _destPicks = new();
    private readonly List<Pick> _uniPicks = new(), _galPicks = new(), _sysPicks = new();
    private readonly List<Planet> _planets = new();
    private readonly List<(Label3D Label, int Priority)> _uniLabels = new(), _galLabels = new();
    private readonly List<(Label3D Label, int Priority)> _labelScratch = new();
    private readonly List<Rect2> _labelRects = new();
    private double _declutter;
    private Pick _solPick = null!, _homePick = null!;

    // Camera
    private Level _level = Level.Galaxy;
    private float _yaw = 0.75f, _pitch = 0.42f, _dist = 9f, _tDist = 9f;
    private Vector3 _pivot, _tPivot;
    private SysTarget? _sys;
    private bool _dragging, _suppressRelease;
    private float _dragMoved;
    private float _fade;
    private bool _introActive;
    private float _introT, _introGateD;
    private string? _introGateId;

    // UI
    private ColorRect _fadeRect = null!;
    private HBoxContainer _crumbs = null!;
    private PanelContainer _card = null!;
    private Label _cardTitle = null!;
    private RichTextLabel _cardBody = null!;
    private Button _zoomTo = null!;
    private VBoxContainer _recordList = null!;
    private Label _fleetText = null!;
    private readonly bool[] _layers = { true, true, true, true, true }; // surveyed, life, type I, type II, closed gates
    private Pick? _sel;
    private string _listSignature = "";
    private double _refresh;

    // Debug screenshot
    private string? _shotPath;
    private double _shotTimer;

    public override void _Ready()
    {
        _shotPath = MapDebug.ShotPath;
        if (_shotPath != null) MapDebug.Prepare();

        _data = MapData.Get();
        if (GetParent() is not Container) SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        ClipContents = true;

        Build3D();
        BuildUniverse();
        BuildGalaxy();
        BuildUi();

        SetLevel(Level.Galaxy, zoomingIn: true, instant: true);
        Select(null);
        RefreshDynamic();

        if (_shotPath != null)
        {
            _shotTimer = MapDebug.Delay;
            ApplyDebugMode();
        }
        else if (G.Ui.GuidedWalkStep == 3 && !G.Session.HasFlag(IntroFlag))
        {
            G.Session.SetFlag(IntroFlag);
            PlayGateIntro();
        }
    }

    // ------------------------------------------------------------------ 3D scene

    private void Build3D()
    {
        _view = new SubViewportContainer { Stretch = true, MouseFilter = MouseFilterEnum.Stop };
        _view.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_view);
        _vp = new SubViewport
        {
            OwnWorld3D = true,
            TransparentBg = false,
            HandleInputLocally = false,
            Msaa3D = Viewport.Msaa.Msaa2X,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always
        };
        _view.AddChild(_vp);
        _view.GuiInput += OnViewInput;

        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = G.Bg,
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.6f, 0.65f, 0.75f),
            AmbientLightEnergy = 1.0f
        };
        _vp.AddChild(new WorldEnvironment { Environment = env });

        _cam = new Camera3D { Fov = 50, Near = 0.02f, Far = 700f, Current = true };
        _vp.AddChild(_cam);

        _uniRoot = new Node3D { Name = "Universe" };
        _galRoot = new Node3D { Name = "Galaxy" };
        _sysRoot = new Node3D { Name = "System" };
        _vp.AddChild(_uniRoot);
        _vp.AddChild(_galRoot);
        _vp.AddChild(_sysRoot);
    }

    private void AddLabel(Level level, Label3D label, int priority)
    {
        (level == Level.Universe ? _uniRoot : _galRoot).AddChild(label);
        (level == Level.Universe ? _uniLabels : _galLabels).Add((label, priority));
    }

    /// <summary>Hides lower-priority labels that would sit on top of a more important one on screen.</summary>
    private void DeclutterLabels()
    {
        if (_level == Level.System) return;
        _labelScratch.Clear();
        _labelScratch.AddRange(_level == Level.Universe ? _uniLabels : _galLabels);
        if (_level == Level.Galaxy)
            foreach (var g in _gates.Values)
                if (g.Root.Visible) _labelScratch.Add((g.Label, 90));
        foreach (var (id, l) in _destLabels)
            if (id.StartsWith("gal:") == (_level == Level.Universe)) _labelScratch.Add((l, 80));
        _labelScratch.Sort((a, b) => b.Priority.CompareTo(a.Priority));
        _labelRects.Clear();
        foreach (var (label, _) in _labelScratch)
        {
            if (!IsInstanceValid(label)) continue;
            var at = label.GlobalPosition;
            if (_cam.IsPositionBehind(at)) { label.Visible = false; continue; }
            var sp = _cam.UnprojectPosition(at);
            // Label3D with FixedSize draws at about 0.7 screen pixels per font pixel here.
            float h = label.FontSize * 0.95f * (1 + label.Text.Count(ch => ch == '\n'));
            float w = label.Text.Split('\n').Max(t => t.Length) * label.FontSize * 0.42f + 8;
            float cy = sp.Y - label.Offset.Y * 0.7f - (label.VerticalAlignment == VerticalAlignment.Top ? -h / 2 : h / 2);
            var rect = new Rect2(sp.X - w / 2, cy - h / 2, w, h);
            bool clash = false;
            foreach (var r in _labelRects)
                if (r.Intersects(rect)) { clash = true; break; }
            label.Visible = !clash;
            if (!clash) _labelRects.Add(rect);
        }
    }

    private static string ShortName(string name)
    {
        int i = name.IndexOf('(');
        return (i > 0 ? name[..i] : name).Trim();
    }

    private void BuildUniverse()
    {
        float refDist = Cfg[Level.Universe].Default;
        var pts = new List<MapPoint>();
        var labelled = new List<Vector3>();

        // Home marker.
        pts.Add(new MapPoint(Vector3.Zero, 16, new Color("ffe9c4")));
        AddLabel(Level.Universe, MapGfx.MakeLabel("MILKY WAY · HOME", Vector3.Zero, G.Text, 28), 100);
        labelled.Add(Vector3.Zero);
        _homePick = new Pick { Kind = Kind.MilkyWay, Name = "Milky Way", Pos = Vector3.Zero, Priority = 3 };
        _uniPicks.Add(_homePick);

        foreach (var g in _data.Galaxies)
        {
            if (g.Name.StartsWith("Milky Way", StringComparison.OrdinalIgnoreCase)) continue;
            string t = g.Type;
            Color c = t.StartsWith("E") || t.StartsWith("S0") || t.StartsWith("dSph") || t.StartsWith("dE") ? new Color("ffd9b0")
                    : t.StartsWith("S") ? new Color("c8d8ff") : new Color("b9c2d6");
            float size = g.Mag is double m ? Mathf.Clamp(11f - (float)m * 0.55f, 3.5f, 9f) : 4f;
            c.A = g.Mag is null ? 0.6f : 0.9f;
            pts.Add(new MapPoint(g.Pos, size, c));
            _uniPicks.Add(new Pick { Kind = Kind.Galaxy, Name = g.Display, Pos = g.Pos, Data = g, Priority = 0 });
        }

        // Clusters: a soft halo plus a label. Label order decides who wins when two would overlap.
        static int Rank(ClusterRec c) => c.Kind switch { "cluster" => 0, "group" => 1, "attractor" => 1, "supercluster" => 2, _ => 3 };
        foreach (var c in _data.Clusters.OrderBy(Rank).ThenBy(c => c.DistMpc))
        {
            bool big = c.Kind is "supercluster" or "wall" or "void";
            Color halo = c.Kind == "void" ? new Color(0.4f, 0.45f, 0.6f, 0.05f) : big ? new Color(0.56f, 0.78f, 1f, 0.10f) : new Color(0.9f, 0.8f, 0.6f, 0.22f);
            pts.Add(new MapPoint(c.Pos, big ? 70 : c.Kind == "group" ? 22 : 34, halo));
            _uniPicks.Add(new Pick { Kind = Kind.Cluster, Name = c.Name, Pos = c.Pos, Data = c, Priority = 1 });
            // Catalogue-number names only get a label where there is plenty of room.
            float room = c.Name.StartsWith("Abell") || c.Name.StartsWith("NGC") ? 7f : 4f;
            if (c.Pos.Length() < 3f || labelled.Any(p => p.DistanceTo(c.Pos) < room)) continue;
            labelled.Add(c.Pos);
            AddLabel(Level.Universe, MapGfx.MakeLabel(ShortName(c.Name), c.Pos, big ? G.TextDim : new Color("d9c9a3"), big ? 17 : 19, 14), 60 - Rank(c) * 10 - (c.Name.StartsWith("Abell") ? 15 : 0) + (c.Name.StartsWith("Virgo C") || c.Name.StartsWith("Coma C") || c.Name.StartsWith("Fornax") || c.Name.StartsWith("Perseus C") ? 15 : 0));
        }

        // A few famous galaxies get their names.
        foreach (var g in _data.Galaxies.Where(g => g.Common != null || g.Name.Contains("Magellanic")).OrderBy(g => g.Mag ?? 99))
        {
            if (g.Mag is null or > 9.5) continue;
            if (labelled.Any(p => p.DistanceTo(g.Pos) < 3f)) continue;
            labelled.Add(g.Pos);
            AddLabel(Level.Universe, MapGfx.MakeLabel(g.Common ?? g.Name, g.Pos, new Color("aeb9cc"), 16, 10), 35);
        }

        _uniRoot.AddChild(MapGfx.MakePoints(pts, refDist));

        // Distance rings in the galactic plane, to show that the radius is logarithmic.
        var lines = new List<(Vector3, Vector3, Color)>();
        foreach (var (mpc, text) in new[] { (1f, "1 Mpc"), (10f, "10 Mpc"), (100f, "100 Mpc"), (1000f, "1000 Mpc") })
        {
            float r = MapScale.K * MathF.Log10(1 + mpc / MapScale.UniverseR0Mpc);
            MapGfx.AddPolyline(lines, MapGfx.Circle(Vector3.Zero, Vector3.Right, Vector3.Back, r, 128), new Color(0.35f, 0.45f, 0.6f, 0.28f), true);
            AddLabel(Level.Universe, MapGfx.MakeLabel(text, new Vector3(0, 0, r), new Color(0.45f, 0.55f, 0.7f, 0.9f), 16, 4), 5);
        }
        _uniRoot.AddChild(MapGfx.MakeLines(lines));

        _uniRecPoints = MapGfx.MakePoints(Array.Empty<MapPoint>(), refDist);
        _uniFleetPoints = MapGfx.MakePoints(Array.Empty<MapPoint>(), refDist);
        _uniRoot.AddChild(_uniRecPoints);
        _uniRoot.AddChild(_uniFleetPoints);
        _uniFleetLabel = MapGfx.MakeLabel("", Vector3.Zero, G.DriveBlue, 20, 30);
        _uniFleetLabel.Visible = false;
        _uniRoot.AddChild(_uniFleetLabel);
    }

    private void BuildGalaxy()
    {
        float refDist = Cfg[Level.Galaxy].Default;

        // Exoplanet host systems: dim dots only.
        var hostPts = new List<MapPoint>(_data.Hosts.Count);
        var hostColour = new Color(0.50f, 0.56f, 0.68f, 0.42f);
        foreach (var h in _data.Hosts)
        {
            hostPts.Add(new MapPoint(h.Pos, 3.2f, hostColour));
            _galPicks.Add(new Pick { Kind = Kind.Host, Name = h.Name, Pos = h.Pos, Data = h, Priority = 0 });
        }
        _galRoot.AddChild(MapGfx.MakePoints(hostPts, refDist));

        // Curated stars, coloured by spectral type; names for the brightest.
        var starPts = new List<MapPoint>();
        var labelled = new List<Vector3> { Vector3.Zero };
        foreach (var s in _data.Stars.OrderBy(s => s.Mag))
        {
            if (s.DistPc < 1e-6) continue; // the Sun is drawn separately
            float size = Mathf.Clamp(11f - (float)s.Mag * 1.1f, 5f, 13f);
            starPts.Add(new MapPoint(s.Pos, size, MapData.SpectralColour(s.Spec)));
            _galPicks.Add(new Pick { Kind = Kind.Star, Name = s.Name, Pos = s.Pos, Data = s, Priority = 1 });
            bool named = s.Mag <= 1.6 || s.Name is "Proxima Centauri" or "Barnard's Star" or "Polaris";
            if (!named || labelled.Any(p => p.DistanceTo(s.Pos) < 0.9f)) continue;
            labelled.Add(s.Pos);
            AddLabel(Level.Galaxy, MapGfx.MakeLabel(s.Name, s.Pos, new Color("c3cbd8"), 18, 10), 50 - (int)Math.Round(s.Mag * 4));
        }
        _galRoot.AddChild(MapGfx.MakePoints(starPts, refDist));

        // Sol: home. Earth is lifeless, so the marker is a neutral warm white, never green.
        _galRoot.AddChild(MapGfx.MakePoints(new[] { new MapPoint(Vector3.Zero, 20, new Color("fff1dc")) }, refDist));
        AddLabel(Level.Galaxy, MapGfx.MakeLabel("SOL · HOME", Vector3.Zero, G.Text, 26, 18), 100);
        _solPick = new Pick { Kind = Kind.Sol, Name = "Sol", Pos = Vector3.Zero, Priority = 2 };
        _galPicks.Add(_solPick);

        // Faint stylised disc centred on the Galactic Centre, and a marker toward it.
        var gc = MapScale.GalaxyPos(8200, 0, 0);
        var discMat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor = new Color(0.45f, 0.6f, 0.95f, 0.16f),
            AlbedoTexture = MapGfx.DiscTexture(),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = BaseMaterial3D.BlendModeEnum.Add,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            DepthDrawMode = BaseMaterial3D.DepthDrawModeEnum.Disabled
        };
        _galRoot.AddChild(new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = new Vector2(170, 170) },
            Position = gc + new Vector3(0, -0.02f, 0),
            MaterialOverride = discMat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
        _galRoot.AddChild(MapGfx.MakePoints(new[] { new MapPoint(gc, 60, new Color(1f, 0.88f, 0.7f, 0.75f)) }, refDist));
        AddLabel(Level.Galaxy, MapGfx.MakeLabel("Galactic Centre", gc, new Color("d9c9a3"), 22, 26), 70);
        _galPicks.Add(new Pick { Kind = Kind.GalacticCentre, Name = "Galactic Centre", Pos = gc, Priority = 1 });

        var lines = new List<(Vector3, Vector3, Color)>();
        // Dashed pointer from Sol toward the Galactic Centre.
        for (int i = 0; i < 120; i += 2)
            lines.Add((gc * (i / 120f), gc * ((i + 1) / 120f), new Color(0.85f, 0.75f, 0.55f, 0.3f)));
        // Distance rings in the galactic plane.
        foreach (var (pc, text) in new[] { (10f, "10 pc"), (100f, "100 pc"), (1000f, "1000 pc") })
        {
            float r = MapScale.K * MathF.Log10(1 + pc / MapScale.GalaxyR0Pc);
            MapGfx.AddPolyline(lines, MapGfx.Circle(Vector3.Zero, Vector3.Right, Vector3.Back, r, 128), new Color(0.35f, 0.45f, 0.6f, 0.25f), true);
            AddLabel(Level.Galaxy, MapGfx.MakeLabel(text, new Vector3(0, 0, r), new Color(0.45f, 0.55f, 0.7f, 0.9f), 16, 4), 5);
        }
        // The Sun's path ahead (data/sun_path.json), plus a short faint stub behind.
        for (int i = 1; i < _data.SunPath.Count; i++)
        {
            float a = Mathf.Lerp(0.95f, 0.35f, i / (float)_data.SunPath.Count);
            lines.Add((_data.SunPath[i - 1], _data.SunPath[i], new Color(G.DriveBlue.R, G.DriveBlue.G, G.DriveBlue.B, a)));
        }
        lines.Add((_data.PathPoint(0), _data.PathPoint(-7), new Color(G.DriveBlue.R, G.DriveBlue.G, G.DriveBlue.B, 0.18f)));
        _galRoot.AddChild(MapGfx.MakeLines(lines));
        AddLabel(Level.Galaxy, MapGfx.MakeLabel("Sun's path", _data.PathPoint(Mathf.Min(8.5f, _data.PathTotalLength)), new Color(G.DriveBlue.R, G.DriveBlue.G, G.DriveBlue.B, 0.85f), 18, 8), 20);

        _gateRoot = new Node3D { Name = "Gates" };
        _galRoot.AddChild(_gateRoot);

        _fleetLine = new ImmediateMesh();
        _galRoot.AddChild(new MeshInstance3D { Mesh = _fleetLine, MaterialOverride = MapGfx.LineMaterial(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _galRecPoints = MapGfx.MakePoints(Array.Empty<MapPoint>(), refDist);
        _galFleetPoints = MapGfx.MakePoints(Array.Empty<MapPoint>(), refDist);
        _galRoot.AddChild(_galRecPoints);
        _galRoot.AddChild(_galFleetPoints);
        _galFleetLabel = MapGfx.MakeLabel("", Vector3.Zero, G.DriveBlue, 20, -34);
        _galFleetLabel.VerticalAlignment = VerticalAlignment.Top;
        _galFleetLabel.Visible = false;
        _galRoot.AddChild(_galFleetLabel);
    }

    // ------------------------------------------------------------------ UI overlay

    private static StyleBoxFlat PanelStyle()
    {
        var s = new StyleBoxFlat { BgColor = new Color(G.PanelBg.R, G.PanelBg.G, G.PanelBg.B, 0.88f), BorderColor = G.PanelEdge };
        s.SetBorderWidthAll(1);
        s.SetCornerRadiusAll(4);
        s.SetContentMarginAll(10);
        return s;
    }

    private static Label MakeText(string text, Color colour, int size = 14)
    {
        var l = new Label { Text = text, MouseFilter = MouseFilterEnum.Ignore };
        l.AddThemeColorOverride("font_color", colour);
        l.AddThemeFontSizeOverride("font_size", size);
        return l;
    }

    private void BuildUi()
    {
        _fadeRect = new ColorRect { Color = new Color(G.Bg.R, G.Bg.G, G.Bg.B, 0), MouseFilter = MouseFilterEnum.Ignore };
        _fadeRect.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_fadeRect);

        // Breadcrumb.
        _crumbs = new HBoxContainer { Position = new Vector2(12, 8) };
        AddChild(_crumbs);

        // Top right: Home / Zoom to.
        var buttons = new HBoxContainer();
        buttons.SetAnchorsPreset(LayoutPreset.TopRight);
        buttons.GrowHorizontal = GrowDirection.Begin;
        buttons.OffsetRight = -12; buttons.OffsetTop = 8;
        AddChild(buttons);
        var home = new Button { Text = "Home", TooltipText = "Back to Sol" };
        home.Pressed += GoHome;
        buttons.AddChild(home);
        _zoomTo = new Button { Text = "Zoom to", Disabled = true };
        _zoomTo.Pressed += FocusSelection;
        buttons.AddChild(_zoomTo);

        // Fleet phase text, top centre.
        _fleetText = MakeText("", G.DriveBlue, 16);
        _fleetText.SetAnchorsPreset(LayoutPreset.CenterTop);
        _fleetText.GrowHorizontal = GrowDirection.Both;
        _fleetText.OffsetTop = 12;
        _fleetText.HorizontalAlignment = HorizontalAlignment.Center;
        AddChild(_fleetText);

        // Left column: records layer and legend.
        var left = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        left.SetAnchorsPreset(LayoutPreset.LeftWide);
        left.OffsetLeft = 12; left.OffsetTop = 48; left.OffsetRight = 272; left.OffsetBottom = -12;
        left.AddThemeConstantOverride("separation", 8);
        AddChild(left);

        var recPanel = new PanelContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        recPanel.AddThemeStyleboxOverride("panel", PanelStyle());
        left.AddChild(recPanel);
        var recBox = new VBoxContainer();
        recPanel.AddChild(recBox);
        recBox.AddChild(MakeText("Permanent records", G.Bronze, 16));
        string[] names = { "Surveyed worlds", "Life pieces found", "Type I outcomes", "Type II civilizations", "Closed gates" };
        Color[] colours = { G.Text, G.WarmGreen, DiplomacyColour, G.Danger, G.TextDim };
        for (int i = 0; i < names.Length; i++)
        {
            int index = i;
            var cb = new CheckBox { Text = names[i], ButtonPressed = true };
            cb.AddThemeColorOverride("font_color", colours[i]);
            cb.AddThemeColorOverride("font_pressed_color", colours[i]);
            cb.AddThemeColorOverride("font_hover_color", colours[i]);
            cb.AddThemeColorOverride("font_hover_pressed_color", colours[i]);
            cb.AddThemeFontSizeOverride("font_size", 14);
            cb.Toggled += on => { _layers[index] = on; _listSignature = ""; RefreshDynamic(); };
            recBox.AddChild(cb);
        }
        recBox.AddChild(new HSeparator());
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        recBox.AddChild(scroll);
        _recordList = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        scroll.AddChild(_recordList);

        var legPanel = new PanelContainer();
        legPanel.AddThemeStyleboxOverride("panel", PanelStyle());
        left.AddChild(legPanel);
        var leg = new VBoxContainer();
        leg.AddThemeConstantOverride("separation", 2);
        legPanel.AddChild(leg);
        leg.AddChild(MakeText("Legend", G.Bronze, 14));
        void Row(Color c, string text, bool ring = false)
        {
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 8);
            var sw = new Panel { CustomMinimumSize = new Vector2(12, 12), SizeFlagsVertical = SizeFlags.ShrinkCenter };
            var sb = new StyleBoxFlat { BgColor = ring ? Colors.Transparent : c, BorderColor = c };
            sb.SetCornerRadiusAll(6);
            if (ring) sb.SetBorderWidthAll(2);
            sw.AddThemeStyleboxOverride("panel", sb);
            row.AddChild(sw);
            row.AddChild(MakeText(text, G.TextDim, 12));
            leg.AddChild(row);
        }
        Row(new Color("fff1dc"), "Star (colour = spectral type)");
        Row(new Color(0.42f, 0.47f, 0.57f), "Exoplanet host system");
        Row(G.ColdGreen, "Gate ahead", true);
        Row(G.Text, "Gate open", true);
        Row(G.Warn, "Gate: early notice / urgent", true);
        Row(G.TextDim, "Gate closed forever (crossed)", true);
        Row(G.WarmGreen, "Life pieces found");
        Row(DiplomacyColour, "Type I: diplomacy / fleet");
        Row(WarColour, "Type I: war");
        Row(G.Danger, "Type II civilization");
        leg.AddChild(MakeText("Distances are compressed (logarithmic).\nDirections are real.", G.TextDim, 11));

        // Right: selection card.
        var right = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        right.SetAnchorsPreset(LayoutPreset.RightWide);
        right.OffsetLeft = -352; right.OffsetRight = -12; right.OffsetTop = 48; right.OffsetBottom = -36;
        AddChild(right);
        _card = new PanelContainer { SizeFlagsVertical = SizeFlags.ShrinkBegin };
        _card.AddThemeStyleboxOverride("panel", PanelStyle());
        right.AddChild(_card);
        var cardBox = new VBoxContainer();
        _card.AddChild(cardBox);
        _cardTitle = MakeText("", G.Bronze, 20);
        _cardTitle.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        cardBox.AddChild(_cardTitle);
        _cardBody = new RichTextLabel { BbcodeEnabled = true, FitContent = true, ScrollActive = false, CustomMinimumSize = new Vector2(316, 0), MouseFilter = MouseFilterEnum.Ignore };
        _cardBody.AddThemeColorOverride("default_color", G.Text);
        _cardBody.AddThemeFontSizeOverride("normal_font_size", 14);
        _cardBody.AddThemeFontSizeOverride("bold_font_size", 14);
        cardBox.AddChild(_cardBody);

        // Credits.
        var credits = MakeText("Data: NASA Exoplanet Archive; HYG; OpenNGC", G.TextDim, 11);
        credits.SetAnchorsPreset(LayoutPreset.BottomRight);
        credits.GrowHorizontal = GrowDirection.Begin;
        credits.GrowVertical = GrowDirection.Begin;
        credits.OffsetRight = -12; credits.OffsetBottom = -8;
        AddChild(credits);
    }

    private void RebuildCrumbs()
    {
        foreach (var c in _crumbs.GetChildren()) { _crumbs.RemoveChild(c); c.QueueFree(); }
        void Crumb(string text, bool current, Action? go)
        {
            if (_crumbs.GetChildCount() > 0) _crumbs.AddChild(MakeText("›", G.TextDim, 18));
            var b = new Button { Text = text, Flat = true, Disabled = current };
            b.AddThemeColorOverride("font_color", G.TextDim);
            b.AddThemeColorOverride("font_disabled_color", G.Bronze);
            b.AddThemeColorOverride("font_hover_color", G.Text);
            b.AddThemeFontSizeOverride("font_size", 18);
            if (go != null) b.Pressed += go;
            _crumbs.AddChild(b);
        }
        Crumb("Universe", _level == Level.Universe, () => SetLevel(Level.Universe, zoomingIn: false));
        if (_level == Level.Universe) return;
        bool far = _level == Level.System && _sys is { Parent: Level.Universe };
        if (far) Crumb(_sys!.GalaxyName, false, () => SetLevel(Level.Universe, zoomingIn: false));
        else Crumb("Milky Way", _level == Level.Galaxy, () => SetLevel(Level.Galaxy, zoomingIn: false));
        if (_level == Level.System) Crumb("System: " + (_sys?.StarName ?? "?"), true, null);
    }

    // ------------------------------------------------------------------ Levels and camera

    private void SetLevel(Level level, bool zoomingIn, bool instant = false)
    {
        var from = _level;
        var cfg = Cfg[level];
        _level = level;
        _uniRoot.Visible = level == Level.Universe;
        _galRoot.Visible = level == Level.Galaxy;
        _sysRoot.Visible = level == Level.System;
        _introActive = false;

        // Arriving from outside starts far away and glides in; arriving from inside starts close and pulls back.
        Vector3 pivot = Vector3.Zero;
        float target = cfg.Default;
        if (!zoomingIn && from == Level.System && _sys != null && _sys.Parent == level)
        {
            pivot = _sys.ParentPos;
            target = cfg.Focus * 1.6f;
        }
        _pivot = _tPivot = pivot;
        _tDist = target;
        _dist = instant ? target : zoomingIn ? cfg.Max * 0.8f : cfg.Min;
        if (level == Level.System) _dist = instant ? target : cfg.Max;
        _fade = instant ? 0 : 1;
        if (level != Level.System) _sys = level == from ? _sys : null;
        Select(null);
        RebuildCrumbs();
        _refresh = 0;
        _declutter = 0;
    }

    private void EnterSystem(SysTarget target)
    {
        _sys = target;
        BuildSystem(target);
        SetLevel(Level.System, zoomingIn: true);
        _sys = target;
        RebuildCrumbs();
        var first = _sysPicks.FirstOrDefault(p => p.Kind == Kind.World) ?? _sysPicks.FirstOrDefault();
        Select(first);
    }

    private void FlyTo(Vector3 pos, float dist)
    {
        _introActive = false;
        _tPivot = pos;
        _tDist = Mathf.Clamp(dist, Cfg[_level].Min, Cfg[_level].Max);
    }

    private void GoHome()
    {
        if (_level != Level.Galaxy) SetLevel(Level.Galaxy, zoomingIn: _level == Level.Universe);
        FlyTo(Vector3.Zero, Cfg[Level.Galaxy].Default);
        Select(_solPick);
    }

    private void Zoom(float factor)
    {
        _introActive = false;
        var cfg = Cfg[_level];
        float want = _tDist * factor;
        if (want < cfg.Min * 0.98f)
        {
            switch (_level)
            {
                case Level.Universe:
                    SetLevel(Level.Galaxy, zoomingIn: true);
                    return;
                case Level.Galaxy:
                    if (_sel != null && CanEnterSystem(_sel) && _tPivot.DistanceTo(_sel.At) < 0.4f) { EnterSystem(MakeTarget(_sel)); return; }
                    if (_tPivot.Length() < 0.4f) { EnterSystem(MakeTarget(_solPick)); return; }
                    break;
            }
        }
        else if (want > cfg.Max * 1.02f)
        {
            switch (_level)
            {
                case Level.Galaxy:
                    SetLevel(Level.Universe, zoomingIn: false);
                    return;
                case Level.System:
                    SetLevel(_sys?.Parent ?? Level.Galaxy, zoomingIn: false);
                    return;
            }
        }
        _tDist = Mathf.Clamp(want, cfg.Min, cfg.Max);
    }

    private static bool CanEnterSystem(Pick p) => p.Kind is Kind.Sol or Kind.Star or Kind.Host or Kind.Dest or Kind.Galaxy;

    private void FocusSelection()
    {
        if (_sel == null) return;
        var cfg = Cfg[_level];
        switch (_sel.Kind)
        {
            case Kind.MilkyWay:
                SetLevel(Level.Galaxy, zoomingIn: true);
                Select(_solPick);
                break;
            case Kind.Gate:
            case Kind.Cluster:
            case Kind.GalacticCentre:
            case Kind.World:
            case Kind.SysStar:
                FlyTo(_sel.At, _sel.Kind == Kind.GalacticCentre ? 14f : cfg.Focus);
                break;
            default:
                // First press flies to the object; a second press (already there) opens its system view.
                if (_tPivot.DistanceTo(_sel.At) < 0.05f && _tDist <= cfg.Focus * 1.05f) EnterSystem(MakeTarget(_sel));
                else FlyTo(_sel.At, cfg.Focus);
                break;
        }
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;

        if (_introActive) StepIntro(dt);

        float k = 1f - MathF.Exp(-5.5f * dt);
        _dist = Mathf.Lerp(_dist, _tDist, k);
        _pivot = _pivot.Lerp(_tPivot, k);
        var dir = new Vector3(MathF.Cos(_pitch) * MathF.Sin(_yaw), MathF.Sin(_pitch), MathF.Cos(_pitch) * MathF.Cos(_yaw));
        _cam.Position = _pivot + dir * _dist;
        _cam.LookAt(_pivot, Vector3.Up);

        if (_fade > 0)
        {
            _fade = Mathf.Max(0, _fade - dt / 0.45f);
            _fadeRect.Color = new Color(G.Bg.R, G.Bg.G, G.Bg.B, _fade * _fade);
        }

        if (_level == Level.System)
            foreach (var p in _planets)
            {
                p.Angle += p.Speed * dt;
                p.Holder.Position = new Vector3(MathF.Cos(p.Angle), 0, MathF.Sin(p.Angle)) * p.Radius;
            }

        // Gates, records, fleet and the open card are refreshed four times a second, not every frame.
        _declutter -= delta;
        if (_declutter <= 0)
        {
            _declutter = 0.1;
            DeclutterLabels();
        }
        _refresh -= delta;
        if (_refresh <= 0)
        {
            _refresh = 0.25;
            RefreshDynamic();
        }

        if (_shotPath != null)
        {
            _shotTimer -= delta;
            if (_shotTimer <= 0)
            {
                var path = _shotPath;
                _shotPath = null;
                try
                {
                    var err = GetViewport().GetTexture().GetImage().SavePng(path);
                    GD.Print($"MapPanel: screenshot {path}: {err}");
                }
                catch (Exception e)
                {
                    GD.PushWarning("MapPanel: screenshot failed: " + e.Message);
                }
                GetTree().Quit();
            }
        }
    }

    // ------------------------------------------------------------------ Input and picking

    private void OnViewInput(InputEvent e)
    {
        if (e is InputEventMouseButton mb)
        {
            if (mb.ButtonIndex == MouseButton.WheelUp && mb.Pressed) Zoom(0.88f);
            else if (mb.ButtonIndex == MouseButton.WheelDown && mb.Pressed) Zoom(1.14f);
            else if (mb.ButtonIndex == MouseButton.Left)
            {
                if (mb.Pressed)
                {
                    _dragging = true;
                    _dragMoved = 0;
                    _suppressRelease = false;
                    if (mb.DoubleClick)
                    {
                        _suppressRelease = true;
                        var p = PickAt(mb.Position);
                        if (p != null) { Select(p); FocusSelection(); }
                    }
                }
                else
                {
                    if (_dragging && _dragMoved < 5 && !_suppressRelease) Select(PickAt(mb.Position));
                    _dragging = false;
                }
            }
        }
        else if (e is InputEventMouseMotion mm && _dragging)
        {
            _dragMoved += mm.Relative.Length();
            if (_dragMoved >= 5)
            {
                _introActive = false;
                _yaw -= mm.Relative.X * 0.006f;
                _pitch = Mathf.Clamp(_pitch + mm.Relative.Y * 0.006f, -1.45f, 1.45f);
            }
        }
    }

    private IEnumerable<Pick> CurrentPicks()
    {
        switch (_level)
        {
            case Level.Universe:
                foreach (var p in _uniPicks) yield return p;
                foreach (var (id, p) in _destPicks) if (id.StartsWith("gal:")) yield return p;
                break;
            case Level.Galaxy:
                foreach (var p in _galPicks) yield return p;
                foreach (var g in _gates.Values) if (g.Root.Visible) yield return g.Pick;
                foreach (var (id, p) in _destPicks) if (!id.StartsWith("gal:")) yield return p;
                break;
            default:
                foreach (var p in _sysPicks) yield return p;
                break;
        }
    }

    private Pick? PickAt(Vector2 mouse)
    {
        Pick? best = null;
        float bestScore = float.MaxValue;
        foreach (var p in CurrentPicks())
        {
            var at = p.At;
            if (_cam.IsPositionBehind(at)) continue;
            float d = _cam.UnprojectPosition(at).DistanceTo(mouse);
            float reach = p.Kind == Kind.Gate ? 26 : 14;
            if (d > reach) continue;
            float score = d - p.Priority * 1000;
            if (score < bestScore) { bestScore = score; best = p; }
        }
        return best;
    }

    private void Select(Pick? p)
    {
        _sel = p;
        if (_card == null) return;
        _zoomTo.Disabled = p == null;
        RefreshCard();
    }

    // ------------------------------------------------------------------ Dynamic layer (gates, records, fleet)

    private static bool IsLife(MapRecord r) => r.LifePieces is { Count: > 0 };

    private bool RecordVisible(MapRecord r)
    {
        if (r.Kind == MapRecordKind.GateClosed) return _layers[4];
        return _layers[0] || (_layers[1] && IsLife(r)) || (_layers[2] && r.Encounter == EncounterType.TypeI) || (_layers[3] && r.Encounter == EncounterType.TypeII);
    }

    private Color RecordColour(MapRecord r)
    {
        if (r.Kind == MapRecordKind.GateClosed) return G.TextDim;
        if (_layers[3] && r.Encounter == EncounterType.TypeII) return G.Danger;
        if (_layers[2] && r.Encounter == EncounterType.TypeI) return r.TypeIOutcome == TypeIOutcome.DiplomacySucceeded ? DiplomacyColour : WarColour;
        if (_layers[1] && IsLife(r)) return G.WarmGreen;
        return G.Text;
    }

    private static int RecordRank(MapRecord r) =>
        r.Encounter == EncounterType.TypeII ? 3 : r.Encounter == EncounterType.TypeI ? 2 : IsLife(r) ? 1 : 0;

    private Destination? FindDest(string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        try { return G.Session.Catalog.Find(id); }
        catch { return null; }
    }

    /// <summary>Map position of a destination: galaxy-level for Milky Way systems, universe-level for far galaxies.</summary>
    private static bool DestPos(Destination? d, out Vector3 pos, out bool far)
    {
        pos = Vector3.Zero; far = false;
        if (d == null) return false;
        if (d.Planet is { X: double x, Y: double y, Z: double z }) { pos = MapScale.GalaxyPos(x, y, z); return true; }
        if (d.Galaxy is { X: double gx, Y: double gy, Z: double gz }) { pos = MapScale.UniversePos(gx, gy, gz); far = true; return true; }
        far = d.IsFarGalaxy;
        return false;
    }

    private void RefreshDynamic()
    {
        if ((object?)G.Session == null) return;
        RefreshGates();
        RefreshRecords();
        RefreshFleet();
        RefreshRecordList();
        RefreshCard();
    }

    /// <summary>
    /// Where a gate is drawn along the Sun's path, in map units from Sol.
    /// STYLISED: at 230 km/s the Sun covers only ~0.005 pc in 20 years, which is invisible at this scale,
    /// so the countdown is mapped to a distance along the drawn path instead: 1.0 + 2.6 * log10(1 + years).
    /// A nearer countdown is always nearer along the path. Closed gates the Sun has passed sit behind Sol.
    /// </summary>
    private static float GateDistance(double monthsFromNow) => 1.0f + 2.6f * MathF.Log10(1f + (float)(Math.Abs(monthsFromNow) / 12.0));

    private void RefreshGates()
    {
        var s = G.Session;
        double now = s.WorldMonth;
        var all = s.Gates.Concat(s.ClosedGates).ToList();
        var seen = new HashSet<string>();

        var ahead = all.Where(g => !(g.Closed && g.ReachedAtMonth < now)).OrderBy(g => g.ReachedAtMonth).ToList();
        var behind = all.Where(g => g.Closed && g.ReachedAtMonth < now).OrderByDescending(g => g.ReachedAtMonth).ToList();
        float last = -10;
        foreach (var g in ahead)
        {
            float d = Mathf.Max(GateDistance(g.MonthsUntilReached(now)), last + 1.0f);
            last = d;
            PlaceGate(g, Mathf.Min(d, _data.PathTotalLength), now);
            seen.Add(g.Id);
        }
        last = -10;
        foreach (var g in behind)
        {
            float d = Mathf.Max(GateDistance(now - g.ReachedAtMonth), last + 1.0f);
            last = d;
            PlaceGate(g, -d, now);
            seen.Add(g.Id);
        }
        foreach (var id in _gates.Keys.Where(id => !seen.Contains(id)).ToList())
        {
            _gates[id].Root.QueueFree();
            _gates.Remove(id);
        }
    }

    private void PlaceGate(Gate g, float d, double now)
    {
        if (!_gates.TryGetValue(g.Id, out var v))
        {
            // A gate is a thin ring frame facing along the path. Never a tunnel or a swirl.
            v = new GateVis { Root = new Node3D(), Mat = MapGfx.FlatMaterial(G.ColdGreen) };
            v.Mat.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
            v.Root.AddChild(new MeshInstance3D
            {
                Mesh = new TorusMesh { InnerRadius = 0.285f, OuterRadius = 0.31f, Rings = 64, RingSegments = 8 },
                MaterialOverride = v.Mat,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            });
            const float c = 0.215f;
            var x = new List<(Vector3, Vector3, Color)>
            {
                (new Vector3(-c, 0, -c), new Vector3(c, 0, c), Colors.White),
                (new Vector3(-c, 0, c), new Vector3(c, 0, -c), Colors.White)
            };
            v.Cross = MapGfx.MakeLines(x);
            v.Cross.MaterialOverride = v.Mat;
            v.Root.AddChild(v.Cross);
            v.Label = MapGfx.MakeLabel("", Vector3.Zero, G.Text, 20, 40);
            if (_gates.Count % 2 == 1) { v.Label.Offset = new Vector2(0, -40); v.Label.VerticalAlignment = VerticalAlignment.Top; }
            v.Root.AddChild(v.Label);
            v.Pick = new Pick { Kind = Kind.Gate, Name = g.Name, Data = g.Id, Priority = 3 };
            _gateRoot.AddChild(v.Root);
            _gates[g.Id] = v;
        }

        var pos = _data.PathPoint(d);
        var tangent = _data.PathTangent(d);
        v.Root.Transform = new Transform3D(new Basis(new Quaternion(Vector3.Up, tangent)), pos);
        v.Pick.Pos = pos;

        var state = G.Session.GateStateOf(g);
        Color col = state == GateState.Closed ? new Color(G.TextDim.R, G.TextDim.G, G.TextDim.B, 0.55f)
                  : g.WarningLevel == GateWarningLevel.Urgent ? G.Danger
                  : g.WarningLevel == GateWarningLevel.Early ? G.Warn
                  : state == GateState.Open ? G.Text : G.ColdGreen;
        v.Mat.AlbedoColor = col;
        v.Cross.Visible = state == GateState.Closed;
        v.Root.Visible = state != GateState.Closed || _layers[4];
        v.Label.Modulate = state == GateState.Closed ? G.TextDim : col;
        v.Label.Text = state switch
        {
            GateState.Closed => $"{g.Name} · closed",
            GateState.Open => $"{g.Name} · open",
            _ => $"{g.Name} · {Clock.FormatCountdown(g.MonthsUntilReached(now))}"
        };
    }

    private void RefreshRecords()
    {
        var s = G.Session;
        var uni = new List<MapPoint>();
        var gal = new List<MapPoint>();
        var seen = new HashSet<string>();
        foreach (var group in s.MapRecords.Where(r => r.Kind == MapRecordKind.WorldSurveyed && !string.IsNullOrEmpty(r.DestinationId)).GroupBy(r => r.DestinationId))
        {
            var visible = group.Where(RecordVisible).OrderByDescending(RecordRank).ToList();
            if (visible.Count == 0) continue;
            var dest = FindDest(group.Key);
            if (!DestPos(dest, out var pos, out bool far)) continue;
            string id = group.Key;
            seen.Add(id);
            var top = visible[0];
            var colour = RecordColour(top);
            (far ? uni : gal).Add(new MapPoint(pos, 22, new Color(colour.R, colour.G, colour.B, 0.35f)));
            (far ? uni : gal).Add(new MapPoint(pos, 11, colour));

            if (!_destPicks.TryGetValue(id, out var pick))
            {
                pick = new Pick { Kind = Kind.Dest, Data = id, Priority = 2 };
                _destPicks[id] = pick;
            }
            pick.Pos = pos;
            pick.Name = dest?.Name ?? top.World?.Name ?? id;

            if (!_destLabels.TryGetValue(id, out var label))
            {
                label = MapGfx.MakeLabel("", pos, colour, 18, 14);
                (far ? _uniRoot : _galRoot).AddChild(label);
                _destLabels[id] = label;
            }
            label.Text = far ? $"{pick.Name} · {top.World?.Name}" : pick.Name;
            label.Modulate = colour;
            label.Position = pos;
        }
        foreach (var id in _destPicks.Keys.Where(id => !seen.Contains(id)).ToList())
        {
            if (_sel == _destPicks[id]) Select(null);
            _destPicks.Remove(id);
            if (_destLabels.Remove(id, out var l)) l.QueueFree();
        }
        MapGfx.SetPoints(_uniRecPoints, uni);
        MapGfx.SetPoints(_galRecPoints, gal);
    }

    private void RefreshFleet()
    {
        var s = G.Session;
        var exp = s.Expedition;
        var segments = new List<(Vector3, Vector3, Color)>();
        var galPts = new List<MapPoint>();
        var uniPts = new List<MapPoint>();
        _galFleetLabel.Visible = false;
        _uniFleetLabel.Visible = false;
        if (exp == null)
        {
            _fleetText.Text = "";
        }
        else
        {
            var gate = s.GateSchedule.Find(exp.GateId);
            string gateName = gate?.Name ?? "the gate";
            string world = exp.World?.Name ?? "the far side";
            float progress = (float)Mathf.Clamp(exp.PhaseProgress, 0, 1);
            _fleetText.Text = exp.Phase switch
            {
                ExpeditionPhase.Crossing => $"{s.Fleet.Name}: crossing through gate {gateName} ({progress:P0})",
                ExpeditionPhase.Return => $"{s.Fleet.Name}: returning home through gate {gateName} ({progress:P0})",
                _ => $"{s.Fleet.Name}: {exp.Phase} at {world}, far side of gate {gateName} ({progress:P0})"
            };

            if (gate != null && _gates.TryGetValue(gate.Id, out var vis))
            {
                var gatePos = vis.Pick.Pos;
                // Route line from Sol to the gate, drawn dashed so it reads apart from the Sun's path.
                const int dashes = 24;
                for (int i = 0; i < dashes; i++)
                    segments.Add((gatePos * (i / (float)dashes), gatePos * ((i + 0.6f) / dashes), new Color(G.DriveBlue.R, G.DriveBlue.G, G.DriveBlue.B, 0.95f)));
                float t = exp.Phase == ExpeditionPhase.Crossing ? progress : exp.Phase == ExpeditionPhase.Return ? 1 - progress : 1;
                var fleetPos = gatePos * t + new Vector3(0, 0.12f, 0);
                galPts.Add(new MapPoint(fleetPos, 26, new Color(G.DriveBlue.R, G.DriveBlue.G, G.DriveBlue.B, 0.4f)));
                galPts.Add(new MapPoint(fleetPos, 12, G.DriveBlue));
                _galFleetLabel.Position = fleetPos;
                _galFleetLabel.Text = $"{s.Fleet.Name} · {exp.Phase}";
                _galFleetLabel.Visible = true;
            }

            // On the far side of a gate to another galaxy, the fleet also shows at Universe level.
            if (exp.OnFarSide && DestPos(FindDest(exp.DestinationId), out var dpos, out bool far) && far)
            {
                uniPts.Add(new MapPoint(dpos + new Vector3(0, 0.5f, 0), 12, G.DriveBlue));
                _uniFleetLabel.Position = dpos + new Vector3(0, 0.5f, 0);
                _uniFleetLabel.Text = $"{s.Fleet.Name} · {exp.Phase}";
                _uniFleetLabel.Visible = true;
            }
        }
        MapGfx.SetLines(_fleetLine, segments);
        MapGfx.SetPoints(_galFleetPoints, galPts);
        MapGfx.SetPoints(_uniFleetPoints, uniPts);
    }

    private static string RecordLine(MapRecord r)
    {
        if (r.Kind == MapRecordKind.GateClosed) return $"{GateTitle(r.GateName)} · closed";
        string name = r.World?.Name ?? r.DestinationId;
        return r.Encounter switch
        {
            EncounterType.TypeII => $"{name} · Type II",
            EncounterType.TypeI => $"{name} · Type I, {(r.TypeIOutcome == TypeIOutcome.DiplomacySucceeded ? "diplomacy" : r.TypeIOutcome is TypeIOutcome.War or TypeIOutcome.TalksLostWar ? "war" : "talks lost")}",
            _ => IsLife(r) ? $"{name} · life ({r.LifePieces.Count})" : $"{name} · surveyed"
        };
    }

    private void RefreshRecordList()
    {
        var records = G.Session.MapRecords;
        string sig = records.Count + ":" + string.Join("", _layers.Select(b => b ? '1' : '0'));
        if (sig == _listSignature) return;
        _listSignature = sig;
        foreach (var c in _recordList.GetChildren()) c.QueueFree();
        var shown = records.Where(RecordVisible).Reverse().ToList();
        if (shown.Count == 0)
        {
            var none = MakeText(records.Count == 0 ? "Nothing recorded yet.\nRecords appear when the fleet returns." : "No records in the chosen layers.", G.TextDim, 12);
            none.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            _recordList.AddChild(none);
            return;
        }
        foreach (var r in shown)
        {
            var rec = r;
            var b = new Button
            {
                Text = RecordLine(r), Flat = true, Alignment = HorizontalAlignment.Left, ClipText = true,
                TooltipText = string.IsNullOrEmpty(r.Note) ? RecordLine(r) : r.Note, SizeFlagsHorizontal = SizeFlags.ExpandFill
            };
            var col = RecordColour(r);
            b.AddThemeColorOverride("font_color", col);
            b.AddThemeColorOverride("font_hover_color", col.Lightened(0.25f));
            b.AddThemeFontSizeOverride("font_size", 13);
            b.Pressed += () => FlyToRecord(rec);
            _recordList.AddChild(b);
        }
    }

    private void FlyToRecord(MapRecord r)
    {
        if (r.Kind == MapRecordKind.GateClosed)
        {
            if (_level != Level.Galaxy) SetLevel(Level.Galaxy, zoomingIn: _level == Level.Universe);
            RefreshGates();
            if (_gates.TryGetValue(r.GateId, out var v))
            {
                FlyTo(v.Pick.Pos, Cfg[Level.Galaxy].Focus);
                Select(v.Pick);
            }
            return;
        }
        if (!DestPos(FindDest(r.DestinationId), out var pos, out bool far))
        {
            // No catalogued position: open the system view directly.
            EnterSystem(new SysTarget { DestId = r.DestinationId, StarName = r.World?.HostStar ?? "Unknown star", GalaxyName = r.World?.GalaxyName ?? "Milky Way", Parent = far ? Level.Universe : Level.Galaxy });
            return;
        }
        var want = far ? Level.Universe : Level.Galaxy;
        if (_level != want) SetLevel(want, zoomingIn: want == Level.Galaxy && _level == Level.Universe);
        RefreshRecords();
        FlyTo(pos, far ? Cfg[Level.Universe].Focus : Cfg[Level.Galaxy].Focus * 1.6f);
        if (_destPicks.TryGetValue(r.DestinationId, out var pick)) Select(pick);
    }

    // ------------------------------------------------------------------ System level (fog of war)

    private List<MapRecord> SurveysOf(string? destId) =>
        string.IsNullOrEmpty(destId) ? new List<MapRecord>()
        : G.Session.MapRecords.Where(r => r.Kind == MapRecordKind.WorldSurveyed && r.DestinationId == destId && r.World != null).ToList();

    private string? DestForHost(string host) =>
        G.Session.MapRecords.FirstOrDefault(r => r.Kind == MapRecordKind.WorldSurveyed && r.World != null && r.World.HostStar == host && !r.DestinationId.StartsWith("gal:"))?.DestinationId;

    private static Color HexColour(string? hex, Color fallback)
    {
        try { return string.IsNullOrEmpty(hex) ? fallback : new Color(hex); }
        catch { return fallback; }
    }

    private SysTarget MakeTarget(Pick p)
    {
        bool farDest = p.Kind == Kind.Galaxy || (p.Kind == Kind.Dest && p.Data is string ds && ds.StartsWith("gal:"));
        var t = new SysTarget { StarName = p.Name, ParentPos = p.At, Parent = farDest ? Level.Universe : Level.Galaxy };
        switch (p.Kind)
        {
            case Kind.Sol:
                t.IsSol = true; t.StarName = "Sol"; t.Spec = "G2V"; t.StarColour = MapData.SpectralColour("G");
                break;
            case Kind.Star when p.Data is StarRec s:
                t.Spec = s.Spec; t.StarColour = MapData.SpectralColour(s.Spec); t.DestId = DestForHost(s.Name);
                break;
            case Kind.Host when p.Data is HostRec h:
                t.Spec = h.Spec; t.StarColour = MapData.SpectralColour(h.Spec); t.DestId = DestForHost(h.Name);
                break;
            case Kind.Galaxy when p.Data is GalaxyRec g:
                t.GalaxyName = g.Name; t.DestId = "gal:" + g.Name; t.StarName = g.Display;
                break;
            case Kind.Dest when p.Data is string id:
                t.DestId = id;
                break;
        }
        var first = SurveysOf(t.DestId).FirstOrDefault()?.World;
        if (first != null)
        {
            if (!string.IsNullOrEmpty(first.HostStar)) t.StarName = first.HostStar;
            t.Spec = first.StarSpectralType;
            t.StarColour = HexColour(first.StarLightColour, t.StarColour);
            if (!string.IsNullOrEmpty(first.GalaxyName)) t.GalaxyName = first.GalaxyName;
        }
        return t;
    }

    private static Color WorldColour(WorldType type) => type switch
    {
        WorldType.Ocean => new Color("5f7fa8"),
        WorldType.Desert => new Color("c2a06a"),
        WorldType.Lava => new Color("c2553a"),
        WorldType.Ice => new Color("cfe3ee"),
        WorldType.GasGiant => new Color("c9a67a"),
        WorldType.IceGiant => new Color("8fb7c9"),
        _ => new Color("9a8f86")
    };

    private void BuildSystem(SysTarget t)
    {
        foreach (var c in _sysRoot.GetChildren()) c.QueueFree();
        _sysPicks.Clear();
        _planets.Clear();
        float refDist = Cfg[Level.System].Default;
        var surveys = t.IsSol ? new List<MapRecord>() : SurveysOf(t.DestId);
        bool known = t.IsSol || surveys.Count > 0;

        if (!known)
        {
            // Fog of war: nothing is drawn for a system the fleet has not visited.
            _sysRoot.AddChild(MapGfx.MakePoints(new[] { new MapPoint(Vector3.Zero, 16, new Color(0.5f, 0.55f, 0.65f, 0.5f)) }, refDist));
            _sysRoot.AddChild(MapGfx.MakeLabel("Unsurveyed", Vector3.Zero, G.TextDim, 40, 30));
            _sysRoot.AddChild(MapGfx.MakeLabel(t.StarName, Vector3.Zero, G.TextDim, 20, -30));
            _sysPicks.Add(new Pick { Kind = Kind.SysStar, Name = t.StarName, Pos = Vector3.Zero, Data = t, Priority = 1 });
            return;
        }

        var star = t.StarColour;
        _sysRoot.AddChild(MapGfx.MakePoints(new[]
        {
            new MapPoint(Vector3.Zero, 150, new Color(star.R, star.G, star.B, 0.35f)),
            new MapPoint(Vector3.Zero, 60, star)
        }, refDist));
        _sysRoot.AddChild(new OmniLight3D { LightColor = star, LightEnergy = 2.2f, OmniRange = 60, OmniAttenuation = 0.4f });
        _sysRoot.AddChild(MapGfx.MakeLabel(t.IsSol ? "Sol" : t.StarName, Vector3.Zero, G.Text, 24, 46));
        _sysPicks.Add(new Pick { Kind = Kind.SysStar, Name = t.StarName, Pos = Vector3.Zero, Data = t, Priority = 1 });

        var lines = new List<(Vector3, Vector3, Color)>();
        int count = t.IsSol ? 1 : surveys.Count;
        for (int i = 0; i < count; i++)
        {
            var rec = t.IsSol ? null : surveys[i];
            var w = rec?.World;
            // Stylised orbits: evenly spaced circles in visit order, not real orbital radii.
            float radius = 2.4f + 1.5f * i;
            MapGfx.AddPolyline(lines, MapGfx.Circle(Vector3.Zero, Vector3.Right, Vector3.Back, radius, 128), new Color(0.4f, 0.5f, 0.65f, 0.5f), true);

            var holder = new Node3D();
            _sysRoot.AddChild(holder);
            float size = t.IsSol ? 0.2f : Mathf.Clamp(0.13f + 0.035f * (float)(w?.RadiusEarth ?? 1), 0.14f, 0.5f);
            // Earth is lifeless: neutral grey, never green.
            var colour = t.IsSol ? new Color("8a8f96") : WorldColour(w!.Type);
            holder.AddChild(new MeshInstance3D
            {
                Mesh = new SphereMesh { Radius = size, Height = size * 2, RadialSegments = 32, Rings = 16 },
                MaterialOverride = new StandardMaterial3D { AlbedoColor = colour, Roughness = 0.9f },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            });

            string name = t.IsSol ? "Earth" : w!.Name;
            string sub = t.IsSol ? "lifeless · HOME" : $"{TypeText(w!.Type)} world";
            holder.AddChild(MapGfx.MakeLabel($"{name}\n{sub}", Vector3.Zero, G.Text, 20, 34));

            if (rec != null)
            {
                if (rec.Encounter == EncounterType.TypeII)
                {
                    var l = MapGfx.MakeLabel("Type II civilization, no Ascendants.\nGate closed.", Vector3.Zero, G.Danger, 18, -34);
                    l.VerticalAlignment = VerticalAlignment.Top;
                    holder.AddChild(l);
                }
                else if (rec.Encounter == EncounterType.TypeI)
                {
                    bool dip = rec.TypeIOutcome == TypeIOutcome.DiplomacySucceeded;
                    var l = MapGfx.MakeLabel("Type I: " + TypeIText(rec.TypeIOutcome), Vector3.Zero, dip ? DiplomacyColour : WarColour, 18, -34);
                    l.VerticalAlignment = VerticalAlignment.Top;
                    holder.AddChild(l);
                }
                else if (IsLife(rec))
                {
                    var l = MapGfx.MakeLabel("Life: " + string.Join(", ", rec.LifePieces), Vector3.Zero, G.WarmGreen, 18, -34);
                    l.VerticalAlignment = VerticalAlignment.Top;
                    holder.AddChild(l);
                }
                if (IsLife(rec))
                    holder.AddChild(new MeshInstance3D
                    {
                        Mesh = new SphereMesh { Radius = 0.06f, Height = 0.12f, RadialSegments = 12, Rings = 6 },
                        Position = new Vector3(size + 0.14f, size + 0.06f, 0),
                        MaterialOverride = MapGfx.FlatMaterial(G.WarmGreen),
                        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
                    });
            }

            float angle = 0.9f + i * 2.1f;
            holder.Position = new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle)) * radius;
            _planets.Add(new Planet { Holder = holder, Radius = radius, Angle = angle, Speed = 0.09f / MathF.Sqrt(radius) });
            _sysPicks.Add(new Pick { Kind = Kind.World, Name = name, Node = holder, Data = rec, Priority = 2 });
        }
        _sysRoot.AddChild(MapGfx.MakeLines(lines));
    }

    // ------------------------------------------------------------------ Cards

    private static string Col(Color c, string text) => $"[color=#{c.ToHtml(false)}]{text}[/color]";
    private static string Dim(string text) => Col(G.TextDim, text);

    private static string TypeText(WorldType t) => t switch
    {
        WorldType.GasGiant => "Gas giant",
        WorldType.IceGiant => "Ice giant",
        _ => t.ToString()
    };

    private static string TypeIText(TypeIOutcome o) => o switch
    {
        TypeIOutcome.DiplomacySucceeded => "diplomacy succeeded",
        TypeIOutcome.War => "war",
        TypeIOutcome.TalksLostWentHome => "talks lost, the fleet went home",
        TypeIOutcome.TalksLostWar => "talks lost, then war",
        _ => "met"
    };

    /// <summary>"N years M months", or days when under a month.</summary>
    private static string CountdownText(double months)
    {
        if (months < 1) { int days = Math.Max(1, (int)Math.Ceiling(months * 30)); return days == 1 ? "1 day" : $"{days} days"; }
        int whole = (int)Math.Floor(months + 1e-6);
        int y = whole / 12, m = whole % 12;
        string ys = y == 1 ? "1 year" : $"{y} years", ms = m == 1 ? "1 month" : $"{m} months";
        return y == 0 ? ms : m == 0 ? ys : $"{ys} {ms}";
    }

    private static string OutcomeText(MapRecord r)
    {
        string line = r.Encounter switch
        {
            EncounterType.NoLife => "No life found.",
            EncounterType.NonIntelligentLife => "Life found (not intelligent).",
            EncounterType.TypeI => Col(r.TypeIOutcome == TypeIOutcome.DiplomacySucceeded ? DiplomacyColour : WarColour, "Type I civilization: " + TypeIText(r.TypeIOutcome) + "."),
            EncounterType.TypeII => Col(G.Danger, "Type II civilization, no Ascendants. Gate closed."),
            _ => "Surveyed."
        };
        if (r.LifePieces is { Count: > 0 }) line += "\n" + Col(G.WarmGreen, "Life pieces: " + string.Join(", ", r.LifePieces));
        if (r.FleetLost) line += "\n" + Col(G.Danger, "The fleet was lost here.");
        if (r.GateClosed && r.Encounter != EncounterType.TypeII) line += "\n" + Dim("Its gate is closed.");
        if (!string.IsNullOrWhiteSpace(r.Note) && r.Encounter != EncounterType.TypeII && !line.Contains(r.Note.Trim())) line += "\n" + Dim(r.Note);
        return line;
    }

    private static string WorldText(MapRecord r)
    {
        var w = r.World;
        if (w == null) return OutcomeText(r);
        string text = $"{TypeText(w.Type)} world · {w.Climate}\n" +
                      Dim($"Radius {w.RadiusEarth:0.0} Earth · gravity {w.GravityG:0.0} g · {w.EquilibriumTempK:0} K") + "\n" +
                      Dim($"Surveyed {Clock.FormatDate(r.Month)} through gate {r.GateName}") + "\n";
        return text + OutcomeText(r);
    }

    private void RefreshCard()
    {
        if (_card == null) return;
        if (_sel == null)
        {
            _card.Visible = false;
            return;
        }
        var s = G.Session;
        string title = _sel.Name, body = "";
        switch (_sel.Kind)
        {
            case Kind.Gate:
            {
                var g = s.GateSchedule.Find(_sel.Data as string ?? "");
                if (g == null) { Select(null); return; }
                var state = s.GateStateOf(g);
                var dest = FindDest(g.DestinationId);
                title = GateTitle(g.Name);
                body = $"Leads to: [b]{g.DestinationName}[/b]\n" + Dim("Galaxy: ") + (dest?.GalaxyName ?? "Unknown") + "\n\n";
                if (state == GateState.Closed)
                {
                    body += Col(G.TextDim, "State: Closed") + "\n[b]Closed forever.[/b]\n";
                    body += Dim(g.CloseReason switch
                    {
                        GateCloseReason.EmergencyProtocol => "Closed by the emergency protocol.",
                        GateCloseReason.SealedAfterFleetLoss => "Sealed from the home side after the fleet was lost.",
                        _ => "The Solar System has passed this gate."
                    });
                    if (g.ClosedAtMonth is double cm) body += "\n" + Dim("Closed " + Clock.FormatDate(cm) + ".");
                    break;
                }
                body += "State: " + (state == GateState.Open ? Col(G.Text, "Open") : Col(G.ColdGreen, "Ahead")) + "\n";
                double months = g.MonthsUntilReached(s.WorldMonth);
                body += state == GateState.Open
                    ? "The Solar System has reached this gate.\n"
                    : $"Solar System reaches this gate in [b]{CountdownText(months)}[/b]\n";
                body += "Warning: " + g.WarningLevel switch
                {
                    GateWarningLevel.Early => Col(G.Warn, "Early notice. This gate will close."),
                    GateWarningLevel.Urgent => Col(G.Danger, "Urgent. This gate is about to close."),
                    _ => Dim("None")
                } + "\n";
                body += $"Time offset after crossing: {g.TimeOffsetYears:#,0.#} years\n";
                if (g.IsTutorialGate) body += Dim("First gate on the path.") + "\n";
                body += "\n" + Dim("Launching is done from the Bridge.");
                break;
            }
            case Kind.Sol:
                title = "Sol · Home";
                body = "The Solar System.\nEarth is lifeless.\n" + Dim("Spectral type G2V. Zoom to open the system view.");
                break;
            case Kind.MilkyWay:
                title = "Milky Way · Home";
                body = "Our galaxy.\n" + Dim("Zoom to enter the Milky Way view.");
                break;
            case Kind.GalacticCentre:
                body = "Direction of the centre of the Milky Way.\n" + Dim("About 8,200 parsecs from Sol.");
                break;
            case Kind.Star when _sel.Data is StarRec st:
                body = Dim("Spectral type ") + (st.Spec.Length > 0 ? st.Spec : "unknown") + "\n" + Dim("Distance ") + $"{st.DistPc:0.0} pc ({st.DistPc * 3.2616:0.0} light-years)\n\n" + SurveyLine(DestForHost(st.Name));
                break;
            case Kind.Host when _sel.Data is HostRec h:
                body = Dim("Exoplanet host system") + "\n" + Dim("Spectral type ") + (h.Spec.Length > 0 ? h.Spec : "unknown") + "\n" + Dim("Distance ") + $"{h.DistPc:0.0} pc\n" +
                       Dim("Known planets ") + h.Planets + "\n\n" + SurveyLine(DestForHost(h.Name));
                break;
            case Kind.Galaxy when _sel.Data is GalaxyRec g:
                body = Dim("Galaxy, type ") + (g.Type.Length > 0 ? g.Type : "unknown") + "\n" + Dim("Distance ") + $"{g.DistMpc:0.##} Mpc\n\n" + SurveyLine("gal:" + g.Name);
                break;
            case Kind.Cluster when _sel.Data is ClusterRec c:
                body = Dim(char.ToUpper(c.Kind[0]) + c.Kind[1..]) + "\n" + Dim("Distance ") + $"{c.DistMpc:0.#} Mpc";
                break;
            case Kind.Dest when _sel.Data is string id:
            {
                var dest = FindDest(id);
                var surveys = SurveysOf(id);
                body = Dim("Galaxy: ") + (dest?.GalaxyName ?? "Unknown") + "\n";
                foreach (var r in surveys) body += $"\n[b]{r.World!.Name}[/b]\n{WorldText(r)}\n";
                body += "\n" + Dim("Zoom to open the system view.");
                break;
            }
            case Kind.World:
                if (_sel.Data is MapRecord rec) body = Dim("Star: ") + (rec.World?.HostStar ?? "?") + " · " + (rec.World?.GalaxyName ?? "") + "\n" + WorldText(rec);
                else body = "Lifeless.\n" + Dim("Home world of the fleet's makers.");
                break;
            case Kind.SysStar when _sel.Data is SysTarget t:
                body = (t.Spec.Length > 0 ? Dim("Spectral type ") + t.Spec + "\n" : "") + Dim("Galaxy: ") + t.GalaxyName + "\n\n" +
                       (t.IsSol ? "Home system. Earth is lifeless." : SurveyLine(t.DestId));
                break;
        }
        _cardTitle.Text = title;
        if (_cardBody.Text != body) _cardBody.Text = body;
        _card.Visible = true;
    }

    private static string GateTitle(string name) => name.Contains("gate", StringComparison.OrdinalIgnoreCase) ? name : "Gate " + name;

    private string SurveyLine(string? destId)
    {
        int n = SurveysOf(destId).Count;
        return n == 0 ? Col(G.TextDim, "Unsurveyed") : $"Surveyed: {n} world{(n == 1 ? "" : "s")} on record. Zoom to open the system view.";
    }

    // ------------------------------------------------------------------ Guided intro

    /// <summary>Flies the camera from Sol along the Sun's path to the nearest gate and opens its card.</summary>
    public void PlayGateIntro()
    {
        if (!IsInsideTree() || _cam == null) return;
        if (_level != Level.Galaxy) SetLevel(Level.Galaxy, zoomingIn: true, instant: true);
        RefreshGates();
        var gate = G.Session.Gates.OrderBy(g => g.ReachedAtMonth).FirstOrDefault();
        if (gate == null || !_gates.TryGetValue(gate.Id, out var vis)) return;
        Select(_solPick);
        _introGateId = gate.Id;
        _introGateD = Mathf.Max(0.2f, vis.Pick.Pos.Length());
        _introT = 0;
        _pivot = _tPivot = Vector3.Zero;
        _dist = 5f;
        _tDist = 3.2f;
        _yaw = 0.95f;
        _pitch = 0.32f;
        _introActive = true;
    }

    private void StepIntro(float dt)
    {
        const float hold = 1.0f, travel = 3.5f;
        _introT += dt;
        float t = Mathf.Clamp((_introT - hold) / travel, 0, 1);
        float eased = t * t * (3 - 2 * t);
        _tPivot = _data.PathPoint(_introGateD * eased);
        _tDist = Mathf.Lerp(3.2f, 2.2f, eased);
        if (t < 1) return;
        _introActive = false;
        if (_introGateId != null && _gates.TryGetValue(_introGateId, out var vis))
        {
            _tPivot = vis.Pick.Pos;
            Select(vis.Pick);
        }
    }

    // ------------------------------------------------------------------ Debug

    private void ApplyDebugMode()
    {
        switch (MapDebug.Mode)
        {
            case "universe":
                SetLevel(Level.Universe, zoomingIn: false, instant: true);
                var far = _destPicks.FirstOrDefault(p => p.Key.StartsWith("gal:")).Value;
                if (far != null) Select(far);
                break;
            case "gate":
                var g = _gates.Values.FirstOrDefault(v => G.Session.Gates.Any(x => x.Id == (string)v.Pick.Data!));
                var closed = _gates.Values.FirstOrDefault(v => G.Session.ClosedGates.Any(x => x.Id == (string)v.Pick.Data!));
                if (OS.GetEnvironment("ASC_DEBUG_MAP_SIM").Length > 0 && closed != null) g = closed;
                if (g != null) { Select(g.Pick); _pivot = _tPivot = g.Pick.Pos * 0.5f; _dist = _tDist = 5.5f; }
                break;
            case "system":
                var rec = G.Session.MapRecords.Where(r => r.Kind == MapRecordKind.WorldSurveyed).OrderByDescending(RecordRank).FirstOrDefault();
                if (rec != null && _destPicks.TryGetValue(rec.DestinationId, out var dp)) EnterSystem(MakeTarget(dp));
                else EnterSystem(MakeTarget(_solPick));
                _dist = _tDist;
                _fade = 0;
                break;
            case "unsurveyed":
                EnterSystem(MakeTarget(_galPicks.First(p => p.Kind == Kind.Star)));
                _dist = _tDist;
                _fade = 0;
                break;
            case "far":
                _dist = _tDist = 62f;
                _pitch = 0.6f;
                break;
            case "intro":
                PlayGateIntro();
                break;
        }
    }
}

using System.Text.Json;
using Godot;

namespace Ascension;

/// <summary>
/// The Stacks: the ship's memory, standing in the hollows between the three hulls. Towers, walls, haze and shafts of light.
/// Nothing here is walked on. The walks, crossings and viewing rooms are ordinary stops and look into it.
/// Ark says what is drawn: Stacks.Show(places). The hollows make themselves the first time they are needed.
/// Pieces and places come from art/mod_stacks.py; every piece has a near and a far shape.
/// </summary>
public partial class Stacks : Node3D
{
    public static Stacks? I { get; private set; }
    /// <summary>Drawing layer of everything in the hollows. The Sun leaves it out: no daylight gets in here. (16 to 18 belong to the cabin and the lab.)</summary>
    public const uint Deep = 1u << 14;
    const float Near = 25f;

    // stops that look into the hollows: which sets they see, and what stands across from them. Draw those stops too, whenever this one is drawn
    static readonly Dictionary<string, (string[] sets, string[] over)> Over = new()
    {
        ["bridge_p1"] = (["main", "p", "fore"], ["stacks_p", "core_p2"]), ["stacks_p"] = (["main", "p"], ["bridge_p1", "core_p2", "bridge_p3"]), ["core_p2"] = (["main", "p"], ["stacks_p", "bridge_p1", "bridge_p3"]), ["bridge_p3"] = (["main", "p", "stern"], ["core_p2", "stacks_p"]),
        ["bridge_s1"] = (["main", "s", "fore"], ["stacks_s", "core_s2"]), ["stacks_s"] = (["main", "s"], ["bridge_s1", "core_s2"]), ["core_s2"] = (["main", "s"], ["stacks_s", "bridge_s1"]), ["P1"] = (["prow", "well_P1"], []), ["P3"] = (["stern", "well_P3"], []), ["S1"] = (["well_S1"], []), ["S3"] = (["stern", "well_S3"], []),
    };
    /// <summary>Does this stop look into the hollows at all?</summary>
    public static bool Looks(string place) => Over.ContainsKey(place);
    /// <summary>Places seen across a hollow from this one.</summary>
    public static IEnumerable<string> Across(string place) => Over.TryGetValue(place, out var l) ? l.over : [];

    readonly Dictionary<string, Node3D> _sets = new(); static readonly Dictionary<string, ShaderMaterial> _mat = new();

    public override void _EnterTree() { I = this; Outside.Shown += FromOutside; }
    public override void _ExitTree() { if (I == this) I = null; Outside.Shown -= FromOutside; }
    void FromOutside(bool on) => Visible = !on;

    /// <summary>Called by Ark with every place that is drawn now.</summary>
    public static void Show(HashSet<string> places)
    {
        // the rooms at the bow look back along the ship from outside: for them the armoured trench stays, and the hollows are shut away. The viewing rooms look out through the hull
        bool bow = Ark.I?.Here is "glass_bridge" or "crown" or "approach"; Exterior.I?.Trench(bow); if (bow || Ark.I?.Here is "gallery_p" or "gallery_s") { I?.See(None); return; }
        if (I == null && Ark.I is { } ark && places.Any(Looks)) ark.AddChild(new Stacks { Name = "Stacks" });
        I?.See(places);
    }
    static readonly HashSet<string> None = new();
    public void See(HashSet<string> places)
    {
        // the cabin and the Grove have windows of their own beside a well: from there it is not drawn
        var want = new HashSet<string>(); bool beside = Ark.I?.Here is "cabin" or "grove"; foreach (var p in places) if (Over.TryGetValue(p, out var l)) want.UnionWith(l.sets);
        foreach (var (k, n) in _sets) n.Visible = want.Contains(k) && !(beside && k.StartsWith("well_"));
    }

    // ------------------------------------------------ surfaces
    /// <summary>One of the hollows' own surfaces, by the file name of its shader.</summary>
    public static ShaderMaterial Skin(string shader, string key = "")
    {
        if (_mat.TryGetValue(shader + key, out var m)) return m; m = new ShaderMaterial { Shader = Keep.Load<Shader>($"res://shaders/ship/{shader}.gdshader") };
        foreach (var t in new[] { "tex_masks", "tex_scratch_n" }) if (Keep.Load<Texture2D>($"res://assets/textures/{t}.png") is { } tex) m.SetShaderParameter(t, tex); return _mat[shader + key] = m;
    }
    static ShaderMaterial? Of(string name, bool clear = false)
    {
        if (name switch { "stk" => "stacks_tower", "stk_win" => "stacks_window", "stk_lamp" => "stacks_lamp", "stk_rack" => "stacks_rack", "stk_shell" => "stacks_shell", _ => null } is not { } f) return null;
        var m = Skin(f, clear ? " clear" : ""); if (clear) { m.SetShaderParameter(Nm.Of("haze_far"), 1e6f); m.SetShaderParameter(Nm.Of("haze_gain"), 0f); } return m;      // clear: facing space, where there is no air
    }

    static readonly string[] MetalKeys = { "base", "metal", "rough", "scratch", "grime", "wear", "wear_color", "wear_metal", "wear_rough", "scale", "bump", "pattern", "pattern_scale", "pattern_strength", "vary", "clear", "tex_masks", "tex_scratch_n", "tex_pattern_n" };
    /// <summary>The same surface as Mats gives, standing in the haze. Treads (deck_rib) get their raised grid here.</summary>
    public static Material Hazed(string name)
    {
        name = name.Split('.')[0]; if (Of(name) is { } own) return own; if (_mat.TryGetValue("hazed " + name, out var had)) return had; if (Mats.Get(name) is not ShaderMaterial s) return Mats.Get(name);
        string file = s.Shader.ResourcePath.GetFile(); string twin = file switch { "metal.gdshader" or "bow_chrome.gdshader" => "stacks_walk", "glow.gdshader" => "stacks_glow", _ => "" }; if (twin == "") return s;
        if (file == "bow_chrome.gdshader") s = (ShaderMaterial)Mats.Get("steel"); var m = new ShaderMaterial { Shader = Keep.Load<Shader>($"res://shaders/ship/{twin}.gdshader") };
        foreach (var k in twin == "stacks_glow" ? new[] { "tint", "energy" } : MetalKeys) { var v = s.GetShaderParameter(k); if (v.VariantType != Variant.Type.Nil) m.SetShaderParameter(k, v); }
        if (name == "deck_rib") { m.SetShaderParameter(Nm.Of("pattern"), 8); m.SetShaderParameter(Nm.Of("pattern_scale"), 21f); m.SetShaderParameter(Nm.Of("pattern_strength"), 1f); m.SetShaderParameter(Nm.Of("base"), new Color("#1e1b19")); m.SetShaderParameter(Nm.Of("wear_color"), new Color("#8a7867")); m.SetShaderParameter(Nm.Of("rough"), 0.38f); }
        if (name == "glow_lamp") { m.SetShaderParameter(Nm.Of("tint"), new Color(1f, 0.70f, 0.36f)); m.SetShaderParameter(Nm.Of("energy"), 4.4f); } else if (name == "glow_amber") m.SetShaderParameter(Nm.Of("energy"), 2.4f);
        if (name is "hull" or "hull_pale") foreach (var (k, v) in new[] { ("scale", 0.55f), ("bump", 0.22f), ("pattern_scale", 1.6f), ("scratch", 0.3f), ("vary", 0.34f) }) m.SetShaderParameter(k, v);      // outer plates from close by: finer wear
        // out here iron is browner and rails are old bronze, as in his picture
        void Look(string body, string worn, float rough = -1) { m.SetShaderParameter(Nm.Of("base"), new Color(body)); m.SetShaderParameter(Nm.Of("wear_color"), new Color(worn)); if (rough > 0) m.SetShaderParameter(Nm.Of("rough"), rough); }
        if (name == "brass") Look("#5c4333", "#b08c6e", 0.36f); else if (name == "graphite") Look("#2a2522", "#7c6c5d"); else if (name == "gun") Look("#2f2a26", "#8a7a69"); else if (name == "dark") Look("#191716", "#5d5348");
        return _mat["hazed " + name] = m;
    }
    /// <summary>Give a stop's model the air of the hollows, or take it back. The Sun never falls on it.</summary>
    public static void Air(Node? n, bool on = true)
    {
        if (n is MeshInstance3D mi && mi.Mesh != null) { mi.Layers = on ? Deep : 1u; for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++) { var k = mi.Mesh.SurfaceGetMaterial(i)?.ResourceName; if (!string.IsNullOrEmpty(k)) mi.SetSurfaceOverrideMaterial(i, on ? Hazed(k) : Mats.Get(k)); } }
        if (n != null) foreach (var c in n.GetChildren()) Air(c, on);
    }

    // ------------------------------------------------ building
    public override void _Ready()
    {
        const string glb = "res://assets/models/ark/stacks.glb", json = "res://assets/models/ark/stacks.json"; PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        if (!ResourceLoader.Exists(glb) || !Godot.FileAccess.FileExists(json) || Keep.Load<PackedScene>(glb) is not { } scene) { GD.Print("[stacks] no model yet"); return; }
        var was = Shot.Doing; Shot.Doing = "building the hollows"; var kit = scene.Instantiate<Node3D>(); var mesh = new Dictionary<string, Mesh>(); foreach (var c in kit.GetChildren().OfType<MeshInstance3D>()) mesh[c.Name] = c.Mesh; kit.QueueFree();
        using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(json)); int i = 0;
        foreach (var p in doc.RootElement.GetProperty("pieces").EnumerateArray())
        {
            string name = p[0].GetString()!, set = p[5].GetString()!; if (!_sets.TryGetValue(set, out var into)) { into = new Node3D { Name = set, Visible = false }; AddChild(into); _sets[set] = into; } float F(int k) => (float)p[k].GetDouble();
            var at = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(F(4))), new Vector3(F(1), F(2), F(3))); float seed = i++ * 0.6180339f % 1f * 9f + 1f;
            for (int q = 0; q < 2; q++)
            {
                if (!mesh.TryGetValue($"{name}_{q}", out var m)) continue; var n = new MeshInstance3D { Name = $"{name}_{i}_{q}", Mesh = m, Transform = at, Layers = Deep, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled };
                for (int s = 0; s < m.GetSurfaceCount(); s++) { var k = m.SurfaceGetMaterial(s)?.ResourceName ?? ""; n.SetSurfaceOverrideMaterial(s, Of(k, set == "fore") ?? Hazed(k)); }
                if (q == 0) n.VisibilityRangeEnd = Near; else n.VisibilityRangeBegin = Near;      // no margins: between them neither shape would be drawn
                into.AddChild(n); n.SetInstanceShaderParameter(Nm.Of("seed"), seed);
            }
        }
        Wells(); Backs(); Shafts(); if (SpaceView.I?.Sun is { } sun) sun.LightCullMask &= ~Deep; GD.Print($"[stacks] {i} pieces"); Shot.Doing = was;
    }

    /// <summary>The round windows of the outer junctions look out through the thickness of the hull (art/mod_wells.py). The Sun may shine in.</summary>
    void Wells()
    {
        foreach (var (place, model, x, z) in new[] { ("P1", "well_fore", -28.17f, 0f), ("S1", "well_fore", 28.17f, 0f), ("P3", "well_aft", -28.17f, 96f), ("S3", "well_aft", 28.17f, 96f) })
        {
            var p = $"res://assets/models/ark/{model}.glb"; if (!ResourceLoader.Exists(p) || Keep.Load<PackedScene>(p) is not { } s) continue; bool star = x > 0;
            var n = new Node3D { Name = "well_" + place, Visible = false, Transform = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(star ? 90 : -90)) * Basis.FromScale(new Vector3(star ? -1 : 1, 1, 1)), new Vector3(x, 0, z)) }; AddChild(n); _sets[n.Name] = n;
            var m = s.Instantiate<Node3D>(); n.AddChild(m); Air(m); Lit(m); StackLook.Far(m, true); Casters.Give(m, "ark_" + model);
        }
        static void Lit(Node n) { if (n is MeshInstance3D m) { m.Layers = 1; m.GIMode = GeometryInstance3D.GIModeEnum.Disabled; if (n.Name.ToString().Contains("glass")) m.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; } foreach (var c in n.GetChildren()) Lit(c); }
    }

    // ------------------------------------------------ what closes the hollows: more towers without end, painted on the far walls
    sealed class Sheet
    {
        readonly List<Vector3> _v = new(), _n = new(); readonly List<int> _t = new();
        /// <summary>A flat wall from a to b (two opposite corners) with its face towards n. Holes are given as (a, b) in the wall's own two axes.</summary>
        public Sheet Wall(Vector3 a, Vector3 b, Vector3 n, params (Vector2 a, Vector2 b)[] holes)
        {
            int ax = Mathf.Abs(n.X) > 0.5f ? 0 : Mathf.Abs(n.Y) > 0.5f ? 1 : 2, u = ax == 0 ? 2 : 0, v = ax == 1 ? 2 : 1; var us = new SortedSet<float> { a[u], b[u] }; var vs = new SortedSet<float> { a[v], b[v] }; foreach (var h in holes) { us.Add(h.a.X); us.Add(h.b.X); vs.Add(h.a.Y); vs.Add(h.b.Y); }
            var U = us.ToArray(); var V = vs.ToArray();
            for (int i = 0; i + 1 < U.Length; i++) for (int j = 0; j + 1 < V.Length; j++)
            {
                float cu = (U[i] + U[i + 1]) / 2, cv = (V[j] + V[j + 1]) / 2; if (holes.Any(h => cu > h.a.X && cu < h.b.X && cv > h.a.Y && cv < h.b.Y)) continue; int o = _v.Count;
                foreach (var (x, y) in new[] { (U[i], V[j]), (U[i + 1], V[j]), (U[i + 1], V[j + 1]), (U[i], V[j + 1]) }) { var p = new Vector3(); p[ax] = a[ax]; p[u] = x; p[v] = y; _v.Add(p); _n.Add(n); }
                bool turn = (_v[o + 1] - _v[o]).Cross(_v[o + 2] - _v[o]).Dot(n) > 0; _t.AddRange(turn ? new[] { o, o + 2, o + 1, o, o + 3, o + 2 } : new[] { o, o + 1, o + 2, o, o + 2, o + 3 });      // Godot's front faces run clockwise
            }
            return this;
        }
        public MeshInstance3D Done(string name, Material m) { var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = _v.ToArray(); a[(int)Mesh.ArrayType.Normal] = _n.ToArray(); a[(int)Mesh.ArrayType.Index] = _t.ToArray(); var me = new ArrayMesh(); me.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); return new MeshInstance3D { Name = name, Mesh = me, MaterialOverride = m, Layers = Deep, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled }; }
    }
    void Backs()
    {
        // the sides are left open where the stops of the outer hulls stand: nothing can be seen there from the hollows, and the viewing rooms reach through
        const float X = 31.5f, Y = 49, Under = -6.6f, Over_ = 8.6f; var slot = new[] { -1, 1 }.Select(s => (new Vector2(Mathf.Min(s * 5.5f, s * 20.5f), -1.25f), new Vector2(Mathf.Max(s * 5.5f, s * 20.5f), 3.45f))).ToArray(); Vector3 V(float x, float y, float z) => new(x, y, z);
        if (_sets.TryGetValue("main", out var main)) main.AddChild(new Sheet().Wall(V(-X, -Y, 1.9f), V(X, Y, 1.9f), Vector3.Back, slot).Wall(V(-X, -Y, 94.1f), V(X, Y, 94.1f), Vector3.Forward, slot[0]).Wall(V(-X, -Y, 1.9f), V(-X, Under, 94.1f), Vector3.Right).Wall(V(-X, Over_, 1.9f), V(-X, Y, 94.1f), Vector3.Right).Wall(V(X, -Y, 1.9f), V(X, Under, 94.1f), Vector3.Left).Wall(V(X, Over_, 1.9f), V(X, Y, 94.1f), Vector3.Left).Wall(V(-X, Y, 1.9f), V(X, Y, 94.1f), Vector3.Down).Wall(V(-X, -Y, 1.9f), V(X, -Y, 94.1f), Vector3.Up).Done("back", Skin("stacks_back")));
        // a veil hangs in the slot where a glazed crossing lies: it puts the same distance on the crossing and on the stars behind it
        void Veil(string set, float x, float z) { if (_sets.TryGetValue(set, out var n)) { var v = new Sheet().Wall(V(x - 7.5f, -1.25f, z), V(x + 7.5f, 3.45f, z), z < 48 ? Vector3.Back : Vector3.Forward).Done("veil", Skin("stacks_veil")); v.SortingOffset = -20; n.AddChild(v); } }
        Veil("p", -13, 2.36f); Veil("s", 13, 2.36f); Veil("p", -13, 93.64f);
        void Pocket(string set, Vector3 a, Vector3 b, float to)
        {
            if (!_sets.TryGetValue(set, out var n)) return; var m = Skin("stacks_back", set); m.SetShaderParameter(Nm.Of("facing"), new Vector3(0, 0, Mathf.Sign(to - (a.Z + b.Z) / 2))); m.SetShaderParameter(Nm.Of("reach"), Mathf.Abs(to)); float far = to > 0 ? b.Z : a.Z;
            n.AddChild(new Sheet().Wall(V(a.X, a.Y, far), V(b.X, b.Y, far), to > 0 ? Vector3.Forward : Vector3.Back).Wall(a, V(a.X, b.Y, b.Z), Vector3.Right).Wall(V(b.X, a.Y, a.Z), b, Vector3.Left).Wall(V(a.X, b.Y, a.Z), b, Vector3.Down).Wall(a, V(b.X, a.Y, b.Z), Vector3.Up).Done("back", m));
        }
        Pocket("stern", V(-36, -34, 98.2f), V(36, 34, 142), 142); Pocket("prow", V(-31.2f, -9, -26), V(-20.6f, 4.4f, -2.3f), -26);      // it has to stay inside the prow, clear of the open well beside it
    }
    /// <summary>A few soft shafts of light fall from high above.</summary>
    void Shafts()
    {
        if (!_sets.TryGetValue("main", out var main)) return; int i = 0;
        foreach (var (x, z, w, h, top, lean) in new[] { (-14f, 66f, 9f, 62f, 40f, 5f), (-10.5f, 24f, 6f, 56f, 40f, -4f), (-16f, 86f, 12f, 60f, 42f, 3f), (13f, 70f, 9f, 62f, 40f, -5f), (12f, 20f, 7f, 56f, 40f, 4f), (16f, 40f, 5f, 50f, 38f, 3f) })
        {
            var b = Basis.FromEuler(new Vector3(0, 0, Mathf.DegToRad(lean))); var n = new MeshInstance3D { Name = $"shaft_{i}", Mesh = new QuadMesh { Size = Vector2.One }, MaterialOverride = Skin("stacks_shaft"), Layers = Deep, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 12, Transform = new Transform3D(new Basis(b.X * w, b.Y * h, b.Z), new Vector3(x, top - h / 2, z)) }; main.AddChild(n); n.SetInstanceShaderParameter(Nm.Of("seed"), i++ * 1.7f);
        }
    }
}

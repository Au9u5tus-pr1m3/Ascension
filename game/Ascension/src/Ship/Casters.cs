using System.Text.Json;
using Godot;

namespace Ascension;

/// <summary>
/// Light twins for the shadows (made by art/casters.py). A lamp draws whatever stands in its light again, and a stop of the ship is up to a million triangles of
/// bolts and bevels that no shadow can show. A twin has the same shape to within a few millimetres and a fifth of the triangles, in one piece where the part has a
/// dozen surfaces. It is drawn into shadows only, and the part itself no longer is. A part that has no twin, or was built again since, casts its own shadow as before.
/// </summary>
public static class Casters
{
    static readonly Dictionary<string, Dictionary<string, (Mesh M, int Of)>?> _kits = new(); static readonly HashSet<string> _told = new();
    /// <summary>"--casters 0" draws all shadows from the models themselves, to compare.</summary>
    static bool Off => Shot.I?.Arg("casters") == "0";

    static Dictionary<string, (Mesh M, int Of)>? Kit(string file)
    {
        if (_kits.TryGetValue(file, out var had)) return had; string p = $"res://assets/models/casters/{file}"; _kits[file] = null; if (!Godot.FileAccess.FileExists(p + ".json") || !ResourceLoader.Exists(p + ".glb") || Keep.Load<PackedScene>(p + ".glb") is not { } scene) return null;
        var of = new Dictionary<string, int>(); using (var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(p + ".json"))) foreach (var q in doc.RootElement.GetProperty("parts").EnumerateObject()) of[q.Name] = q.Value[0].GetInt32();
        var kit = new Dictionary<string, (Mesh, int)>(); var n = scene.Instantiate<Node3D>(); foreach (var c in n.GetChildren().OfType<MeshInstance3D>()) if (of.TryGetValue(c.Name, out int k)) kit[c.Name] = (c.Mesh, k); n.Free(); return _kits[file] = kit;
    }
    static int Triangles(Mesh m) { int n = 0; if (m is ArrayMesh a) for (int i = 0; i < a.GetSurfaceCount(); i++) n += a.SurfaceGetArrayIndexLen(i) / 3; return n; }
    static bool Fits(string file, Node part, Mesh m, int of) { if (Triangles(m) == of) return true; if (_told.Add(file + part.Name)) GD.Print($"[casters] {part.Name} in {file} has {Triangles(m)} triangles, its shadow was made from {of}: run art/casters.py"); return false; }

    /// <summary>Hang a twin on every part of this model that casts a shadow. Call it once the parts have their layers. file: ark_gyroscope for assets/models/ark/gyroscope.glb.</summary>
    public static void Give(Node root, string file) { if (!Off && Kit(file) is { } k) Hang(root, k, file); }
    static void Hang(Node n, Dictionary<string, (Mesh M, int Of)> kit, string file)
    {
        foreach (var c in n.GetChildren()) Hang(c, kit, file);
        // what casts no shadow needs no shape for one: the engine makes a second copy of every shape for that, 340 MB on the card for the whole ship
        if (n is MeshInstance3D { CastShadow: GeometryInstance3D.ShadowCastingSetting.Off, Mesh: ArrayMesh { ShadowMesh: not null } dim }) dim.ShadowMesh = null;
        if (n is not MeshInstance3D { Mesh: { } mesh } m || m.CastShadow != GeometryInstance3D.ShadowCastingSetting.On || !kit.TryGetValue(m.Name.ToString().TrimSuffix("_back"), out var t) || !Fits(file, m, mesh, t.Of)) return;
        m.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; m.AddChild(new MeshInstance3D { Name = "twin", Mesh = t.M, CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly, Layers = m.Layers, GIMode = GeometryInstance3D.GIModeEnum.Disabled });
        if (mesh is ArrayMesh own) own.ShadowMesh = null;
    }

    // ------------------------------------------------ robots: twenty parts each that all move
    static readonly HashSet<ulong> _given = new();
    /// <summary>
    /// The same for things made of many small moving parts: here the engine itself takes the light shape whenever it draws a shadow, so that there is nothing more to move about.
    /// It asks for the levels of detail by the number the part itself is at, so the light shape has to have as many of them.
    /// </summary>
    public static void Swap(Node root, string file)
    {
        if (Off || Kit(file) is not { } kit) return;
        foreach (var n in root.FindChildren("*", "MeshInstance3D", true, false).Prepend(root))
        {
            if (n is not MeshInstance3D { Mesh: ArrayMesh mesh } m || !kit.TryGetValue(m.Name, out var t) || !_given.Add(mesh.GetInstanceId()) || t.M is not ArrayMesh light || light.GetSurfaceCount() != mesh.GetSurfaceCount() || !Fits(file, m, mesh, t.Of)) continue;
            var to = new ArrayMesh(); bool all = true;
            for (int i = 0; i < mesh.GetSurfaceCount(); i++)
            {
                var a = light.SurfaceGetArrays(i); var ix = a[(int)Mesh.ArrayType.Index].AsInt32Array(); var shape = new Godot.Collections.Array(); shape.Resize((int)Mesh.ArrayType.Max); shape[(int)Mesh.ArrayType.Vertex] = a[(int)Mesh.ArrayType.Vertex];
                shape[(int)Mesh.ArrayType.Index] = ix.Append(ix[0]).Append(ix[0]).Append(ix[0]).ToArray();      // a level has to be smaller than the shape itself, so the shape gets one triangle of no size
                var lods = new Godot.Collections.Dictionary(); int k = Levels(mesh, i); for (int q = 1; q <= k; q++) lods[q * 0.001f] = ix; to.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, shape, null, lods); all &= Levels(to, i) == k;
            }
            if (all) mesh.ShadowMesh = to; else GD.Print($"[casters] {m.Name} keeps its own shadow: the levels do not match");      // one level too few, and the card would read past the end
        }
    }
    static int Levels(Mesh m, int surface) => RenderingServer.MeshGetSurface(m.GetRid(), surface).TryGetValue("lods", out var l) ? l.AsGodotArray().Count : 0;

    // ------------------------------------------------ a body with bones
    /// <summary>
    /// A light twin for a skinned part, made here from its own levels of detail: the coarsest that is still this near to the real shape. It moves with the same bones.
    /// Null when the part has no such level, and then nothing has changed.
    /// </summary>
    public static MeshInstance3D? Skinned(MeshInstance3D m, float near = 0.005f)
    {
        if (Off || m.Mesh is not ArrayMesh mesh || m.CastShadow != GeometryInstance3D.ShadowCastingSetting.On) return null; var to = new ArrayMesh();
        for (int i = 0; i < mesh.GetSurfaceCount(); i++)
        {
            var d = RenderingServer.MeshGetSurface(mesh.GetRid(), i); if (!d.TryGetValue("lods", out var l)) return null; Godot.Collections.Dictionary? best = null; foreach (var x in l.AsGodotArray()) { var q = x.AsGodotDictionary(); if (q["edge_length"].AsSingle() <= near && (best == null || q["index_data"].AsByteArray().Length < best["index_data"].AsByteArray().Length)) best = q; }
            var a = mesh.SurfaceGetArrays(i); int[] ix; if (best == null) ix = a[(int)Mesh.ArrayType.Index].AsInt32Array(); else { var b = best["index_data"].AsByteArray(); bool small = d["vertex_count"].AsInt32() <= 65536; ix = new int[b.Length / (small ? 2 : 4)]; for (int k = 0; k < ix.Length; k++) ix[k] = small ? BitConverter.ToUInt16(b, k * 2) : BitConverter.ToInt32(b, k * 4); }
            // only the points it uses: the card bends every one of them each frame
            var at = a[(int)Mesh.ArrayType.Vertex].AsVector3Array(); var bones = a[(int)Mesh.ArrayType.Bones].AsInt32Array(); var weights = a[(int)Mesh.ArrayType.Weights].AsFloat32Array(); if (at.Length == 0 || bones.Length == 0) return null; int per = bones.Length / at.Length; var now = new Dictionary<int, int>(); foreach (int k in ix) if (!now.ContainsKey(k)) now[k] = now.Count;
            var v = new Vector3[now.Count]; var bo = new int[now.Count * per]; var we = new float[now.Count * per]; foreach (var (k, q) in now) { v[q] = at[k]; Array.Copy(bones, k * per, bo, q * per, per); Array.Copy(weights, k * per, we, q * per, per); } for (int k = 0; k < ix.Length; k++) ix[k] = now[ix[k]];
            var s = new Godot.Collections.Array(); s.Resize((int)Mesh.ArrayType.Max); s[(int)Mesh.ArrayType.Vertex] = v; s[(int)Mesh.ArrayType.Bones] = bo; s[(int)Mesh.ArrayType.Weights] = we; s[(int)Mesh.ArrayType.Index] = ix; to.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, s, null, null, per == 8 ? Mesh.ArrayFormat.FlagUse8BoneWeights : 0);
        }
        var twin = new SkinTwin { Of = m, Name = m.Name + "_twin", Mesh = to, Skin = m.Skin, Layers = m.Layers, CustomAabb = m.CustomAabb, CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly, GIMode = GeometryInstance3D.GIModeEnum.Disabled };
        m.GetParent().AddChild(twin); twin.Transform = m.Transform; twin.Skeleton = m.Skeleton; m.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; return twin;
    }
}

/// <summary>The light twin of a skinned part: there whenever the part is, on the same layers.</summary>
public partial class SkinTwin : MeshInstance3D
{
    public MeshInstance3D Of = null!;
    public override void _Ready() { ProcessPriority = 60; PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; }      // after NoahBody has had its say
    public override void _Process(double delta) { if (Layers != Of.Layers) Layers = Of.Layers; if (Visible != Of.Visible) Visible = Of.Visible; }
}

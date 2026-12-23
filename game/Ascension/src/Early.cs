using System.Collections.Concurrent;
using System.Text.Json;
using Godot;

namespace Ascension;

/// <summary>
/// The card's programs, built early. On a PC that has never run the game the driver has to translate every surface the first time it is seen, a tenth to a
/// whole second each, and the picture stands still for it: 25 s before the film and 36 s before the ship. Here that is done on a thread beside the game:
/// what the film needs while the title is on the screen, what the ship needs while the film plays. Later starts find the results on the disk, and then it takes a second.
/// The list, assets/warm.json, says which surface goes with which kind of mesh. "--pipes 1" writes it anew (src/Test/PipeList.cs); a surface that is missing
/// from it is built when it is first seen, as before. "--early 0" leaves all this out, to compare.
/// </summary>
public partial class Early : Node
{
    public static Early? I { get; private set; }
    public const string List = "res://assets/warm.json";
    /// <summary>One surface: a shader's file, or the settings of an ordinary material, and the kinds of mesh it is laid on.</summary>
    sealed record Need(string Group, string Shader, Dictionary<string, JsonElement>? Plain, List<(long Format, int Primitive)> On);
    readonly List<Need> _todo = new(); Need? _now; static readonly List<Material> _film = new(), _ship = new(); readonly BlockingCollection<(Rid Skin, long Format, int Primitive)> _jobs = new(); System.Threading.Thread? _hand; volatile bool _stop; double _next = 1.5, _t; int _done; string _first = "film"; bool _only;

    /// <summary>Begin with what this part of the game needs ("film" or "ship"), or go over to it. The rest comes after, unless it is no longer wanted.</summary>
    public static void First(string group, bool only = false)
    {
        if (I != null) { I._first = group; if (only) I._todo.RemoveAll(n => n.Group != group); return; } if (Shot.I.Arg("early") == "0" || DisplayServer.GetName() == "headless" || Gfx.ShotMode || _once) return; _once = true; Director.I.AddChild(new Early { Name = "Early", _first = group, _only = only });
    }
    /// <summary>The film is over, and what it was made of may go (<see cref="Keep"/>).</summary>
    public static void DropFilm() => _film.Clear();
    static bool _once;

    public override void _EnterTree() => I = this;
    public override void _ExitTree() { if (I == this) I = null; _stop = true; _jobs.CompleteAdding(); _hand?.Join(4000); }
    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; if (!Godot.FileAccess.FileExists(List)) { QueueFree(); return; }
        using var doc = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(List));
        foreach (var g in doc.RootElement.EnumerateObject()) foreach (var n in g.Value.EnumerateArray())
            _todo.Add(new Need(g.Name, n.GetProperty("shader").GetString()!, n.TryGetProperty("plain", out var p) ? p.EnumerateObject().ToDictionary(x => x.Name, x => x.Value.Clone()) : null, n.GetProperty("on").EnumerateArray().Select(x => (x[0].GetInt64(), x[1].GetInt32())).ToList()));
        if (_only) _todo.RemoveAll(n => n.Group != _first); _hand = new System.Threading.Thread(Work) { IsBackground = true, Priority = System.Threading.ThreadPriority.BelowNormal, Name = "Early" }; _hand.Start();
    }

    public override void _Process(double delta)
    {
        // here only the files are asked for, one at a time; the engine reads them on a thread of its own
        _t += delta; if (_now != null && _now.Plain == null) { var st = ResourceLoader.LoadThreadedGetStatus(_now.Shader); if (st == ResourceLoader.ThreadLoadStatus.InProgress) return; if (st == ResourceLoader.ThreadLoadStatus.Loaded && ResourceLoader.LoadThreadedGet(_now.Shader) != null && Keep.Load<Shader>(_now.Shader) is { } s) Hand(new ShaderMaterial { Shader = s }, _now); _now = null; }
        if ((_next -= delta) > 0) return; if (_todo.Count == 0) { if (_jobs.Count == 0 && _done >= _asked) { GD.Print($"[early] {_done} surfaces ready after {_t:0.0} s"); QueueFree(); } return; }
        int i = _todo.FindIndex(n => n.Group == _first); if (i < 0) i = 0; var next = _todo[i]; _todo.RemoveAt(i); _next = 0.05;
        if (next.Plain != null) Hand(Plain(next.Plain), next); else if (Godot.FileAccess.FileExists(next.Shader) || ResourceLoader.Exists(next.Shader)) { if (ResourceLoader.LoadThreadedRequest(next.Shader) == Error.Ok) _now = next; }
    }
    int _asked;
    void Hand(Material m, Need n) { (n.Group == "film" ? _film : _ship).Add(m); var id = m.GetRid(); foreach (var (f, p) in n.On) { _asked++; _jobs.Add((id, f, p)); } }

    /// <summary>An ordinary material with the same things switched on. Colours and pictures make no difference to the program.</summary>
    static Material Plain(Dictionary<string, JsonElement> what) { var m = new StandardMaterial3D(); foreach (var (k, v) in what) m.Set(k, v.ValueKind == JsonValueKind.Number ? v.GetInt32() : v.GetBoolean()); return m; }

    // ------------------------------------------------ on the other thread
    /// <summary>A mesh that comes with its material when it is made has all its programs built before the call returns: so the engine does for models that it reads beside the game.</summary>
    void Work()
    {
        try
        {
            foreach (var (skin, format, primitive) in _jobs.GetConsumingEnumerable())
            {
                if (_stop) return; var mesh = RenderingServer.MeshCreateFromSurfaces(new Godot.Collections.Array<Godot.Collections.Dictionary> { Speck(skin, format, primitive) }); RenderingServer.FreeRid(mesh); _done++;
            }
        }
        catch (Exception e) { GD.Print($"[early] {e.Message}"); }
    }
    /// <summary>One triangle of no size, made of the same kinds of numbers as the real mesh.</summary>
    static Godot.Collections.Dictionary Speck(Rid skin, long format, int primitive)
    {
        bool Has(Mesh.ArrayFormat f) => (format & (long)f) != 0; bool small = Has(Mesh.ArrayFormat.FlagCompressAttributes); int v = 0, a = 0, s = 0; const int n = 3;
        if (Has(Mesh.ArrayFormat.FormatVertex)) v += small || Has(Mesh.ArrayFormat.FlagUse2DVertices) ? 8 : 12; if (Has(Mesh.ArrayFormat.FormatNormal)) v += 4; if (Has(Mesh.ArrayFormat.FormatTangent) && !small) v += 4;
        if (Has(Mesh.ArrayFormat.FormatColor)) a += 4; if (Has(Mesh.ArrayFormat.FormatTexUV)) a += small ? 4 : 8; if (Has(Mesh.ArrayFormat.FormatTexUV2)) a += small ? 4 : 8;
        int[] shift = { 13, 16, 19, 22 }, size = { 4, 4, 4, 8, 4, 8, 12, 16 }; for (int i = 0; i < 4; i++) if (Has((Mesh.ArrayFormat)((long)Mesh.ArrayFormat.FormatCustom0 << i))) a += size[(format >> shift[i]) & 7]; if (Has(Mesh.ArrayFormat.FormatBones)) s += Has(Mesh.ArrayFormat.FlagUse8BoneWeights) ? 32 : 16;
        var d = new Godot.Collections.Dictionary { ["primitive"] = primitive, ["format"] = format, ["vertex_data"] = new byte[v * n], ["vertex_count"] = n, ["aabb"] = new Aabb(Vector3.Zero, Vector3.One), ["material"] = skin }; if (a > 0) d["attribute_data"] = new byte[a * n]; if (s > 0) d["skin_data"] = new byte[s * n]; if (Has(Mesh.ArrayFormat.FormatIndex)) { d["index_data"] = new byte[n * 2]; d["index_count"] = n; } return d;
    }
}

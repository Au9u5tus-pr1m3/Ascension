using System.Text.Json;
using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>
/// "--pipes 1" writes assets/warm.json: which surface goes with which kind of mesh, in the film and in the ship (read by <see cref="Early"/>).
/// It opens the film, waits until every place in it is built, goes on into the ship, and writes down what is there. Works without a picture too. Run it after new surfaces or models have come.
/// </summary>
public partial class PipeList : Node
{
    readonly SortedDictionary<string, (string Shader, SortedDictionary<string, object> Plain, SortedSet<(long, int)> On)> _film = new(StringComparer.Ordinal), _ship = new(StringComparer.Ordinal);

    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; await Drive.Wait(this, 1); await Drive.Until(this, () => GetTree().CurrentScene is TitleScene && !Director.I.Busy, 60, "the title"); await Drive.Wait(this, 1);
        Director.I.StartNew(); await Drive.Until(this, () => Prologue.Now is { Rolling: true }, 150, "the film"); Read(GetTree().Root, _film, null);
        await Drive.Until(this, () => !Director.I.Busy, 30, "the way on"); Game.I.SetStage(Stage.Cruise); Director.I.Goto("res://scenes/ark.tscn"); await Drive.Until(this, () => ArkScene.I != null && Ark.I is { Here: not "" } && !Director.I.Busy, 90, "the ship"); await Drive.Wait(this, 6); Read(GetTree().Root, _ship, _film);
        object[] Rows(SortedDictionary<string, (string Shader, SortedDictionary<string, object> Plain, SortedSet<(long, int)> On)> l) => l.Values.Select(v => (object)(v.Plain.Count == 0 && v.Shader != "" ? new { shader = v.Shader, on = v.On.Select(o => new object[] { o.Item1, o.Item2 }) } : new { shader = v.Shader, plain = v.Plain, on = v.On.Select(o => new object[] { o.Item1, o.Item2 }) })).ToArray();
        var text = "{\n" + string.Join(",\n", new[] { ("film", _film), ("ship", _ship) }.Select(g => $"\"{g.Item1}\": [\n" + string.Join(",\n", Rows(g.Item2).Select(r => JsonSerializer.Serialize(r))) + "\n]")) + "\n}\n";
        var to = ProjectSettings.GlobalizePath(Early.List); File.WriteAllText(to, text); Drive.Finish(this, $"PIPES DONE film {_film.Count} surfaces on {_film.Values.Sum(v => v.On.Count)} kinds of mesh, ship {_ship.Count} on {_ship.Values.Sum(v => v.On.Count)}");
    }

    static void Read(Node n, SortedDictionary<string, (string Shader, SortedDictionary<string, object> Plain, SortedSet<(long, int)> On)> into, SortedDictionary<string, (string Shader, SortedDictionary<string, object> Plain, SortedSet<(long, int)> On)>? had)
    {
        void Take(Mesh? mesh, Func<int, Material?> skin) { if (mesh == null) return; for (int i = 0; i < mesh.GetSurfaceCount(); i++) for (var m = skin(i) ?? mesh.SurfaceGetMaterial(i); m != null; m = m.NextPass) Put(mesh, i, m); }
        void Put(Mesh mesh, int i, Material m)
        {
            string file = "", key; var plain = new SortedDictionary<string, object>(StringComparer.Ordinal);
            if (m is ShaderMaterial { Shader: { } sh }) { file = sh.ResourcePath; key = file; if (!file.StartsWith("res://") || file.Contains("::")) return; }
            else if (m is StandardMaterial3D) { foreach (var p in m.GetPropertyList()) { var name = p["name"].AsString(); if (((PropertyUsageFlags)p["usage"].AsInt64() & PropertyUsageFlags.Storage) == 0 || (Variant.Type)p["type"].AsInt64() is not (Variant.Type.Bool or Variant.Type.Int) || name is "render_priority" or "resource_local_to_scene") continue; var v = m.Get(name); var was = ClassDB.ClassGetPropertyDefaultValue("StandardMaterial3D", name); if (v.VariantType == Variant.Type.Bool ? v.AsBool() == was.AsBool() : v.AsInt64() == was.AsInt64()) continue; plain[name] = v.VariantType == Variant.Type.Bool ? v.AsBool() : v.AsInt64(); } key = "* " + JsonSerializer.Serialize(plain); }
            else return;
            var d = RenderingServer.MeshGetSurface(mesh.GetRid(), i); if (!d.TryGetValue("format", out var f)) return; var on = (f.AsInt64(), d["primitive"].AsInt32());
            if (had != null && had.TryGetValue(key, out var h) && h.On.Contains(on)) return; if (!into.TryGetValue(key, out var e)) into[key] = e = (file, plain, new()); e.On.Add(on);
        }
        if (n is GeometryInstance3D g) switch (g)
        {
            case MeshInstance3D m: Take(m.Mesh, i => m.MaterialOverride ?? m.GetSurfaceOverrideMaterial(i)); if (m.MaterialOverlay is { } o) Take(m.Mesh, _ => o); break;
            case MultiMeshInstance3D m: Take(m.Multimesh?.Mesh, _ => m.MaterialOverride); break;
            case GpuParticles3D p: for (int i = 0; i < p.DrawPasses; i++) Take(p.GetDrawPassMesh(i), _ => p.MaterialOverride); break;
        }
        foreach (var c in n.GetChildren()) Read(c, into, had);
    }
}

using Godot;

namespace Ascension;

/// <summary>"--disk 1" writes down how much room each drive has, how much memory is left, and what this game keeps in its own folder (user://). It only looks.</summary>
public static class DiskCheck
{
    public static string Drives() => string.Join("  ", DriveInfo.GetDrives().Where(d => { try { return d.IsReady && d.DriveType == DriveType.Fixed; } catch { return false; } }).Select(d => $"{d.Name} {d.AvailableFreeSpace / 1073741824.0:0.00} GB free of {d.TotalSize / 1073741824.0:0}"));

    public static void Run()
    {
        var root = ProjectSettings.GlobalizePath("user://"); Shot.I.Log($"disk: {Drives()}"); Shot.I.Log(Memory());
        // our own programs only: is a test of ours still running that nobody waits for?
        foreach (var p in System.Diagnostics.Process.GetProcesses().Where(p => p.ProcessName.Contains("godot", StringComparison.OrdinalIgnoreCase) || p.ProcessName.Contains("ascension", StringComparison.OrdinalIgnoreCase))) { string t = ""; try { t = $"since {p.StartTime:HH:mm:ss}, {p.TotalProcessorTime.TotalSeconds:0} s of work, {p.WorkingSet64 / 1048576} MB"; } catch { } Shot.I.Log($"ours: {p.Id} {p.ProcessName} {t}{(p.Id == System.Environment.ProcessId ? " (this one)" : "")}"); } Shot.I.Log($"disk: this game keeps its files in {root}"); List(root);
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] struct Mem { public uint Length, Load; public ulong Total, Free, CommitTotal, CommitFree, VTotal, VFree, Ext; }
    [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref Mem m);
    /// <summary>How much memory the PC has left, and how much this game has asked for.</summary>
    public static string Memory() { try { var m = new Mem { Length = 64 }; GlobalMemoryStatusEx(ref m); const double G = 1073741824.0; using var p = System.Diagnostics.Process.GetCurrentProcess(); return $"memory: {m.Free / G:0.0} of {m.Total / G:0.0} GB free; Windows has promised {(m.CommitTotal - m.CommitFree) / G:0.0} of {m.CommitTotal / G:0.0} GB; this game asked for {p.PrivateMemorySize64 / G:0.0} GB, uses {p.WorkingSet64 / G:0.0} GB"; } catch (Exception e) { return "memory: " + e.Message; } }

    /// <summary>One line with everything that takes memory in this game: what Windows has promised it, what the engine counts, what C# holds, and what lies on the graphics card.</summary>
    public static string Parts()
    {
        try
        {
            const double M = 1048576.0; using var p = System.Diagnostics.Process.GetCurrentProcess(); var g = GC.GetGCMemoryInfo(); double Mon(Performance.Monitor m) => Performance.GetMonitor(m) / M; double Vid(RenderingServer.RenderingInfo i) => RenderingServer.GetRenderingInfo(i) / M; var w = new Mem { Length = 64 }; GlobalMemoryStatusEx(ref w);
            return $"asked {p.PrivateMemorySize64 / M:0}, in use {p.WorkingSet64 / M:0}, address space {p.VirtualMemorySize64 / M / 1024:0} GB; engine {Mon(Performance.Monitor.MemoryStatic):0} (most {Mon(Performance.Monitor.MemoryStaticMax):0}); C# {GC.GetTotalMemory(false) / M:0}, held for C# {g.TotalCommittedBytes / M:0}; card {Vid(RenderingServer.RenderingInfo.VideoMemUsed):0} = pictures {Vid(RenderingServer.RenderingInfo.TextureMemUsed):0} + shapes {Vid(RenderingServer.RenderingInfo.BufferMemUsed):0}; threads {p.Threads.Count}; PC free {w.Free / M:0}, may still promise {w.CommitFree / M:0}";
        }
        catch (Exception e) { return e.Message; }
    }

    /// <summary>
    /// How many parts have numbers of their own in their surface (heat, frost, the level of a light). The engine has room for buffer_size / 16 of them (project.godot);
    /// a part that comes too late shows the numbers of another. By scene, and by surface.
    /// </summary>
    public static string Slots()
    {
        var tree = (SceneTree)Engine.GetMainLoop(); var own = new Dictionary<ulong, string>(); var by = new Dictionary<string, int>(); int n = 0;
        string Of(Material? m) { if (m is not ShaderMaterial { Shader: { } s }) return ""; if (!own.TryGetValue(s.GetInstanceId(), out var k)) own[s.GetInstanceId()] = k = s.Code.Contains("instance uniform") ? s.ResourcePath.GetFile().GetBaseName() : ""; return k; }
        string Face(Mesh? m) { if (m == null) return ""; for (int i = 0; i < m.GetSurfaceCount(); i++) if (Of(m.SurfaceGetMaterial(i)) is { Length: > 0 } k) return k; return ""; }
        void Walk(Node x)
        {
            if (x is GeometryInstance3D g)
            {
                string k = Of(g.MaterialOverride); if (k == "") k = Of(g.MaterialOverlay);
                if (k == "" && g is MeshInstance3D m) { for (int i = 0; i < m.GetSurfaceOverrideMaterialCount() && k == ""; i++) k = Of(m.GetSurfaceOverrideMaterial(i)); if (k == "") k = Face(m.Mesh); }
                else if (k == "" && g is MultiMeshInstance3D mm) k = Face(mm.Multimesh?.Mesh); else if (k == "" && g is GpuParticles3D p) for (int i = 0; i < p.DrawPasses && k == ""; i++) k = Face(p.GetDrawPassMesh(i));
                if (k != "") { n++; by[k] = by.GetValueOrDefault(k) + 1; }
            }
            foreach (var c in x.GetChildren()) Walk(c);
        }
        Walk(tree.Root); int room = ProjectSettings.GetSetting("rendering/limits/global_shader_variables/buffer_size").AsInt32() / 16;
        return $"own numbers: {n} parts, room for {room}: " + string.Join(", ", by.OrderByDescending(x => x.Value).Select(x => $"{x.Value} {x.Key}"));
    }

    /// <summary>"--weigh 1": what all shapes in the tree weigh on the card, and how much of it is shapes for shadows that nothing ever draws, because the part casts none itself.</summary>
    public static string Shapes()
    {
        double main = 0, levels = 0, shade = 0, idle = 0; var casts = new HashSet<ulong>(); var all = new Dictionary<ulong, ArrayMesh>();
        void Walk(Node x) { if (x is GeometryInstance3D g && (x is MeshInstance3D m ? m.Mesh : x is MultiMeshInstance3D q ? q.Multimesh?.Mesh : null) is ArrayMesh a) { all[a.GetInstanceId()] = a; if (g.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off) casts.Add(a.GetInstanceId()); } foreach (var c in x.GetChildren()) Walk(c); }
        (double Own, double Levels) Of(ArrayMesh a)
        {
            double own = 0, lev = 0; for (int i = 0; i < a.GetSurfaceCount(); i++) { var d = RenderingServer.MeshGetSurface(a.GetRid(), i); foreach (var k in new[] { "vertex_data", "attribute_data", "skin_data", "index_data" }) if (d.TryGetValue(k, out var v)) own += v.AsByteArray().Length; if (d.TryGetValue("lods", out var l)) foreach (var q in l.AsGodotArray()) lev += q.AsGodotDictionary()["index_data"].AsByteArray().Length; }
            return (own / 1048576, lev / 1048576);
        }
        Walk(((SceneTree)Engine.GetMainLoop()).Root); foreach (var (id, a) in all) { var (o, l) = Of(a); main += o; levels += l; if (a.ShadowMesh is { } sh) { var (o2, l2) = Of(sh); shade += o2 + l2; if (!casts.Contains(id)) idle += o2 + l2; } }
        return $"shapes: {all.Count} of them, {main:0} MB, their coarser levels {levels:0} MB, shapes for shadows {shade:0} MB, of these never drawn {idle:0} MB";
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] struct Region { public nint Base, Owner; public uint OwnerProtect; public ushort Partition; public nint Size; public uint State, Protect, Type; }
    [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern nint VirtualQuery(nint at, out Region r, nint size);
    /// <summary>wc: memory the graphics card reads from (Windows calls it write-combined); x: programs written while the game runs; nothing: ordinary memory.</summary>
    static string Way(uint p) => ((p & 0xff) switch { 0x04 => "", 0x02 => "r", 0x08 => "c", 0x10 or 0x20 or 0x40 or 0x80 => "x", _ => $"p{p & 0xff:x}" }) + ((p & 0x400) != 0 ? "wc" : "") + ((p & 0x200) != 0 ? "nc" : "");
    /// <summary>Walks the whole address space and says which blocks this game has asked for: how many of which size, and the biggest ones. Looks only at sizes, reads no contents.</summary>
    public static List<string> Blocks()
    {
        var o = new List<string>(); if (!OperatingSystem.IsWindows()) return o; var own = new Dictionary<nint, (long Private, long Mapped, long Image, int Parts, uint Way, long Most)>(); nint at = 0; int size = System.Runtime.InteropServices.Marshal.SizeOf<Region>();
        while (VirtualQuery(at, out var r, size) != 0) { if (r.State == 0x1000) { own.TryGetValue(r.Owner, out var v); if (r.Type == 0x20000) v.Private += r.Size; else if (r.Type == 0x40000) v.Mapped += r.Size; else v.Image += r.Size; v.Parts++; if (r.Size > v.Most) { v.Most = r.Size; v.Way = r.Protect; } own[r.Owner] = v; } nint next = r.Base + r.Size; if (next <= at) break; at = next; }
        const double M = 1048576.0; o.Add($"blocks: {own.Count} owners; private {own.Values.Sum(v => v.Private) / M:0} MB, mapped {own.Values.Sum(v => v.Mapped) / M:0} MB, programs {own.Values.Sum(v => v.Image) / M:0} MB");
        double[] steps = { 0, 0.0625, 0.25, 1, 2, 4, 8, 16, 32, 64, 128, 256, 512, 1e9 }; for (int i = 0; i + 1 < steps.Length; i++) { var g = own.Values.Where(v => v.Private / M > steps[i] && v.Private / M <= steps[i + 1]).ToList(); if (g.Count > 0) o.Add($"blocks:   {steps[i],8:0.###} to {steps[i + 1],-10:0.###} MB: {g.Count,6} of them, {g.Sum(v => v.Private) / M,7:0} MB"); }
        o.Add("blocks: the biggest: " + string.Join(", ", own.Values.OrderByDescending(v => v.Private).Take(40).Select(v => $"{v.Private / M:0.#}{Way(v.Way)}{(v.Parts > 1 ? $"/{v.Parts}" : "")}"))); o.Add("blocks: same size again and again: " + string.Join(", ", own.Values.Where(v => v.Private > 0.9 * M).GroupBy(v => (S: Math.Round(v.Private / M, 1), W: Way(v.Way))).OrderByDescending(g => g.Key.S * g.Count()).Take(24).Select(g => $"{g.Count()} x {g.Key.S:0.#}{g.Key.W}")));
        return o;
    }

    static FileInfo[] Files(string root) => new DirectoryInfo(root).GetFiles("*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true });

    static void List(string root)
    {
        var all = Files(root); Shot.I.Log($"disk: {all.Length} files, {all.Sum(f => f.Length) / 1048576.0:0.0} MB in all");
        foreach (var g in all.GroupBy(f => Path.GetRelativePath(root, f.FullName).Replace('\\', '/').Split('/') is { Length: > 1 } p ? p[0] + "/" : ".").OrderByDescending(g => g.Sum(f => f.Length))) Shot.I.Log($"disk:   {g.Key,-28} {g.Count(),6} files {g.Sum(f => f.Length) / 1048576.0,9:0.0} MB");
        foreach (var f in all.OrderByDescending(f => f.Length).Take(8)) Shot.I.Log($"disk:     {Path.GetRelativePath(root, f.FullName)}  {f.Length / 1048576.0:0.0} MB  {f.LastWriteTime:HH:mm}");
        Shot.I.Log("disk:   loose files: " + string.Join(", ", all.Where(f => f.DirectoryName!.TrimEnd('\\', '/') == root.Replace('/', Path.DirectorySeparatorChar).TrimEnd('\\', '/')).Select(f => f.Name)));
    }
}

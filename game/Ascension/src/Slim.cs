using System.Buffers.Binary;
using Godot;

namespace Ascension;

/// <summary>
/// Makes the engine's store of translated surfaces lighter before the engine reads it, and with it the game: four gigabytes of main memory less after the film.
/// Godot 4.8 loads every surface shader in 28 variants, and for each variant that lists constants it keeps a taken-apart copy of the whole program in memory
/// (rendering_device_driver_vulkan.cpp, respv_stage_shaders), 22 MB a shader, to put the constants in itself when a pipeline is built. If the list is empty it
/// keeps nothing and hands the constants to the driver, as every Godot before did: the program on the card is the same. So the list is emptied here, in the files
/// under user://shader_cache. The numbers themselves are still in the program and still get their values.
/// And fourteen of the variants are for things this game does not have (light maps, voxel light, SDF light, baking of materials): an empty program stands in for
/// each. SHOULD THE GAME EVER USE ONE OF THOSE, take <see cref="Never"/> out and delete the store once.
/// art/slim_cache.py does the same to a store that is shipped with a build. "--slim 0" leaves the files alone.
/// </summary>
public static class Slim
{
    /// <summary>The variants that nobody asks for, by their place in the second kind of file: three kinds of depth pass, twice, and the eight colour passes with light maps.</summary>
    static readonly HashSet<int> Never = new() { 0, 1, 2, 3, 4, 5, 8, 9, 10, 11, 16, 17, 18, 19 };
    const uint Store = 0x43534447, Box = 0x43565053;       // "GDSC", and the engine's own mark for a program for Vulkan
    const int BoxAt = 16, ListAt = 32, NameAt = 84;

    /// <summary>Call this before anything that is drawn is loaded. Quick when there is nothing to do: then it only reads the names of the files.</summary>
    public static void Run()
    {
        try
        {
            if (OS.GetCmdlineUserArgs().SkipWhile(a => a != "--slim").Skip(1).FirstOrDefault() == "0") return; var root = Path.Combine(OS.GetUserDataDir(), "shader_cache"); var dir = Path.Combine(root, "SceneForwardClusteredShaderRD"); if (!Directory.Exists(dir)) return;
            var files = new DirectoryInfo(dir).GetFiles("*.cache", SearchOption.AllDirectories); var note = new FileInfo(Path.Combine(root, "slim.txt")); if (note.Exists && File.ReadAllText(note.FullName) == Seen(files) && files.All(f => f.LastWriteTimeUtc <= note.LastWriteTimeUtc)) return;
            var t = System.Diagnostics.Stopwatch.StartNew(); int done = 0; long was = 0, now = 0; Parallel.ForEach(files, f => { if (Lighten(f.FullName) is not { } n) return; Interlocked.Increment(ref done); Interlocked.Add(ref was, f.Length); Interlocked.Add(ref now, n); });
            File.WriteAllText(note.FullName, Seen(files)); if (done > 0) GD.Print($"[slim] {done} of {files.Length} stored surfaces made lighter, {was / 1048576} MB to {now / 1048576}, in {t.ElapsedMilliseconds} ms");
        }
        catch (Exception e) { GD.Print($"[slim] left as it was: {e.Message}"); }
    }
    static string Seen(FileInfo[] files) => $"1 {files.Length}";

    /// <summary>Rewrite one file. Null when it is light already, or not of the kind known here: then it stays as it is.</summary>
    static long? Lighten(string path)
    {
        try
        {
            var d = File.ReadAllBytes(path); if (U(d, 0) != Store || U(d, 4) != 4 || U(d, 8) is not (8 or 20)) return null; int n = (int)U(d, 8), at = 12; if (U(d, BoxAt + ListAt) == 0) return null;
            using var o = new MemoryStream(d.Length); o.Write(d, 0, 12); for (int v = 0; v < n; v++) { int size = (int)U(d, at); at += 4; var b = Lighter(d.AsSpan(at, size), n == 20 && Never.Contains(v)); at += size; Put(o, (uint)b.Length); o.Write(b); }
            if (at != d.Length) return null; var tmp = path + ".new"; File.WriteAllBytes(tmp, o.ToArray()); File.Move(tmp, path, true); return o.Length;
        }
        catch { return null; }
    }
    static uint U(ReadOnlySpan<byte> d, int at) => BinaryPrimitives.ReadUInt32LittleEndian(d[at..]);
    static void Put(Stream s, params uint[] l) { Span<byte> q = stackalloc byte[4]; foreach (uint x in l) { BinaryPrimitives.WriteUInt32LittleEndian(q, x); s.Write(q); } }

    /// <summary>One variant: head (20), what it asks for (64), its name, the things it is bound to, the list of constants (16 each), its stages, its programs.</summary>
    static byte[] Lighter(ReadOnlySpan<byte> b, bool never)
    {
        if (U(b, 4) != 2 || U(b, 8) != Box || U(b, 12) != 1) throw new InvalidDataException("another kind of store"); int list = (int)U(b, ListAt), sets = (int)U(b, 64), name = ((int)U(b, 80) + 3) / 4 * 4, at = NameAt + name; for (int i = 0; i < sets; i++) at += 4 + (int)U(b, at) * 28;
        if (!never) { var r = new byte[b.Length - list * 16]; b[..at].CopyTo(r); b[(at + list * 16)..].CopyTo(r.AsSpan(at)); BinaryPrimitives.WriteUInt32LittleEndian(r.AsSpan(ListAt), 0); return r; }
        using var o = new MemoryStream(); o.Write(b[..20]); Put(o, 0, 0, 0, 0, U(b, 36), 0, 0, 0, 0, 0, 0, 0, 0, 0, 2, U(b, 80)); o.Write(b.Slice(NameAt, name)); Put(o, 0, 1); foreach (uint stage in new uint[] { 0, 1 }) { var p = Nothing(stage); Put(o, stage, (uint)p.Length * 4, 0, 0); Put(o, p); } return o.ToArray();
    }
    /// <summary>The smallest program there is: it begins and ends.</summary>
    static uint[] Nothing(uint stage)
    {
        var w = new List<uint> { 0x07230203, 0x00010300, 0, 6, 0 }; void Op(uint code, params uint[] a) { w.Add((uint)(a.Length + 1) << 16 | code); w.AddRange(a); }
        Op(17, 1); Op(14, 0, 1); Op(15, stage == 0 ? 0u : 4u, 4, 0x6e69616d, 0); if (stage == 1) Op(16, 4, 7); Op(19, 2); Op(33, 3, 2); Op(54, 2, 4, 0, 3); Op(248, 5); Op(253); Op(56); return w.ToArray();
    }
}

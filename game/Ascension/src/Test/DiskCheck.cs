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

    static FileInfo[] Files(string root) => new DirectoryInfo(root).GetFiles("*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true });

    static void List(string root)
    {
        var all = Files(root); Shot.I.Log($"disk: {all.Length} files, {all.Sum(f => f.Length) / 1048576.0:0.0} MB in all");
        foreach (var g in all.GroupBy(f => Path.GetRelativePath(root, f.FullName).Replace('\\', '/').Split('/') is { Length: > 1 } p ? p[0] + "/" : ".").OrderByDescending(g => g.Sum(f => f.Length))) Shot.I.Log($"disk:   {g.Key,-28} {g.Count(),6} files {g.Sum(f => f.Length) / 1048576.0,9:0.0} MB");
        foreach (var f in all.OrderByDescending(f => f.Length).Take(8)) Shot.I.Log($"disk:     {Path.GetRelativePath(root, f.FullName)}  {f.Length / 1048576.0:0.0} MB  {f.LastWriteTime:HH:mm}");
        Shot.I.Log("disk:   loose files: " + string.Join(", ", all.Where(f => f.DirectoryName!.TrimEnd('\\', '/') == root.Replace('/', Path.DirectorySeparatorChar).TrimEnd('\\', '/')).Select(f => f.Name)));
    }
}

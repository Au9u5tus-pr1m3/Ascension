using Godot;

namespace Ascension;

/// <summary>
/// A crossing of paths. One model serves all nine corners: sides that lead nowhere get a machine face,
/// or a thick round window where the hull is, and either can be shut for a while.
/// </summary>
[Module("node")]
public partial class Junction : ArkModule
{
    // sides that are open, and what fills the rest: b a machine face, w a window
    static readonly Dictionary<string, (string open, string windows)> Plan = new()
    {
        ["J1"] = ("nsew", ""), ["J2"] = ("nsew", ""), ["J3"] = ("nsew", ""), ["P1"] = ("se", "wn"), ["P2"] = ("nse", "w"), ["P3"] = ("ne", "ws"), ["S1"] = ("nsw", "e"), ["S2"] = ("nsw", "e"), ["S3"] = ("nw", "es"),
    };
    protected override void Built()
    {
        var (open, windows) = Plan.TryGetValue(Name, out var p) ? p : ("nsew", "");
        foreach (var s in "nsew") { bool o = open.Contains(s), w = windows.Contains(s); Put("mv_blank_" + s, !o && !w); Put("mv_window_" + s, !o && w); Wall(s, !o); }
    }
    void Put(string part, bool on) { if (Part(part) is { } n) n.Visible = on; }
    void Wall(char side, bool on)
    {
        foreach (var b in Bodies(this)) if (b.Name.ToString().StartsWith($"stop_{side}") || b.GetParent().Name.ToString().StartsWith($"stop_{side}")) b.CollisionLayer = on ? 1u : 0u;
    }
    static IEnumerable<StaticBody3D> Bodies(Node n) { foreach (var c in n.GetChildren()) { if (c is StaticBody3D b) yield return b; foreach (var q in Bodies(c)) yield return q; } }
    /// <summary>Close or open one side for the story.</summary>
    public void Shut(string side, bool shut) { Put("mv_blank_" + side, shut); Wall(side[0], shut); }
}

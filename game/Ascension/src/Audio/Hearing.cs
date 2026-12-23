using Godot;

namespace Ascension;

/// <summary>
/// What gets through. A machine is heard in its own stop, and in the next one only as far as the door between them stands open.
/// Never through a wall. Whoever builds the doors sets <see cref="Gap"/>; until then every way counts as nearly shut.
/// </summary>
public static class Hearing
{
    /// <summary>How far the way between two neighbouring places stands open, 0 to 1.</summary>
    public static Func<string, string, float>? Gap;
    const float Shut = 0.10f;
    static readonly Dictionary<(string, string), Vector3?> Ways = new();

    /// <summary>The place a node belongs to, or "" when it belongs to none.</summary>
    public static string Place(Node? n) { for (; n != null; n = n.GetParent()) if (n is ArkModule m) return m.Name; return ""; }

    /// <summary>How much of a sound in this place reaches Noah: 1 all of it, 0 nothing.</summary>
    public static float Of(string place)
    {
        if (place == "" || Ark.I is not { } ark || ark.Here == "" || ark.Here == place) return 1;
        return Way(ark.Here, place) == null ? 0 : Mathf.Clamp(Gap?.Invoke(ark.Here, place) ?? Shut, 0, 1);
    }

    /// <summary>The same for a sound at a point. What happens in the doorway itself is heard from both sides.</summary>
    public static float Of(string place, Vector3 at)
    {
        float k = Of(place); if (k >= 1 || Ark.I is not { } ark || Way(ark.Here, place) is not { } w) return k;
        return w.DistanceTo(at with { Y = w.Y }) < 1.9f ? 1 : k;
    }

    /// <summary>Where two neighbouring places meet, or null when they do not.</summary>
    public static Vector3? Way(string a, string b)
    {
        if (string.CompareOrdinal(a, b) > 0) (a, b) = (b, a); return Ways.TryGetValue((a, b), out var had) ? had : Ways[(a, b)] = Meet(a, b);
    }
    // apart from Way, which is asked a hundred times a frame and must leave nothing behind for the garbage collector
    static Vector3? Meet(string a, string b)
    {
        Vector3? w = null;
        var s = Ark.Map.FirstOrDefault(x => x.Key == a); var t = Ark.Map.FirstOrDefault(x => x.Key == b);
        if (s != null && t != null && (s.Next.Contains(b) || t.Next.Contains(a))) w = Ends(s).Select(p => (p, d: Off(t, p))).Concat(Ends(t).Select(p => (p, d: Off(s, p)))).MinBy(x => x.d).p;
        return w;
    }
    static Transform3D Frame(Ark.Slot s) => new(new Basis(Vector3.Up, Mathf.DegToRad(s.Yaw)), s.At);
    static IEnumerable<Vector3> Ends(Ark.Slot s)
    {
        Vector3[] p = s.Id switch { "node" => [new(2, 0, 0), new(-2, 0, 0), new(0, 0, 2), new(0, 0, -2)], "glass_bridge" or "waking_pod" => [Vector3.Zero], "cabin" => [new(-1.9f, 0, 7)], "crown" => [new(-1.75f, 0, 0)], _ => [Vector3.Zero, new(0, 0, s.Length)] };
        var g = Frame(s); return p.Select(q => g * q);
    }
    /// <summary>How far a point is from the middle line of a place.</summary>
    static float Off(Ark.Slot s, Vector3 p) { var q = Frame(s).AffineInverse() * p; var (a, b) = s.Id switch { "node" => (-2f, 2f), "glass_bridge" => (-28f, 0f), "waking_pod" => (-6f, 0f), "crown" => (-3f, 3f), _ => (0f, s.Length) }; return new Vector3(s.Id == "node" ? Mathf.Max(0, Mathf.Abs(q.X) - 2) : q.X, 0, q.Z - Mathf.Clamp(q.Z, a, b)).Length(); }
}

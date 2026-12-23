using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>A place in the far system, in kilometres from its star. Doubles, because planets are far apart and small.</summary>
public readonly record struct Km(double X, double Y, double Z)
{
    public const double Au = 149_597_870.7;
    public double Length => Math.Sqrt(X * X + Y * Y + Z * Z);
    public Vector3 Unit() { double l = Math.Max(Length, 1e-9); return new Vector3((float)(X / l), (float)(Y / l), (float)(Z / l)); }
    public static Km Of(Vector3 v) => new(v.X, v.Y, v.Z);
    public static Km operator +(Km a, Km b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    public static Km operator -(Km a, Km b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    public static Km operator -(Km a) => new(-a.X, -a.Y, -a.Z);
    public static Km operator *(Km a, double k) => new(a.X * k, a.Y * k, a.Z * k);
}

/// <summary>Where the ship sits at one world, and how that picture is composed from the bridge.</summary>
public sealed class Vantage
{
    /// <summary>Directions in the ship's frame: to the middle of the world, and to its star.</summary>
    public Vector3 ToWorld, ToStar;
    /// <summary>Distance from the world's middle in its own radii.</summary>
    public float Dist;
    /// <summary>The world's north pole in the ship's frame, and the longitude turned towards the ship.</summary>
    public Vector3 Pole; public float FacingLon;
    /// <summary>Star light on the ground, for the camera's exposure.</summary>
    public float Light;
    public float RadiusKm;
    /// <summary>Turns the system's frame into the ship's.</summary>
    public Basis Turn;
    public float StarSize;
    /// <summary>Spin about the star's direction: decides where everything else in the system appears.</summary>
    public float Around;
}

/// <summary>The lie of the land: Neptune's surroundings and the whole system beyond Gate 4. Figures follow Gate4System in Contracts.cs.</summary>
public static class SpaceMap
{
    /// <summary>A direction from the bridge: azimuth to starboard of the bow, elevation above the deck, in degrees.</summary>
    public static Vector3 Dir(float az, float el)
    {
        float a = Mathf.DegToRad(az), e = Mathf.DegToRad(el); return new Vector3(Mathf.Sin(a) * Mathf.Cos(e), Mathf.Sin(e), -Mathf.Cos(a) * Mathf.Cos(e));
    }
    /// <summary>A place on a globe, in the globe's own frame. Matches the maps.</summary>
    public static Vector3 LatLon(float lat, float lon)
    {
        float a = Mathf.DegToRad(lat), o = Mathf.DegToRad(lon); return new Vector3(Mathf.Cos(a) * Mathf.Sin(o), Mathf.Sin(a), Mathf.Cos(a) * Mathf.Cos(o));
    }

    // ------------------------------------------------ home
    public static readonly Vector3 GateAxis = Vector3.Forward;
    public static readonly Vector3 SunAtNeptune = Dir(-36, 21);
    /// <summary>Neptune's own frame to the ship's, in parking orbit. The rings lie round its equator, so this also places the glittering band.</summary>
    public static Basis NeptuneTurn { get; private set; } = Basis.Identity;
    public static Basis HomeGalaxy { get; private set; } = Basis.Identity;
    public static Basis FarGalaxy { get; private set; } = Basis.Identity;

    // ------------------------------------------------ beyond the gate
    public static readonly Vector3 StarLight = new(1f, 0.76f, 0.54f);
    public static readonly Vector3[] Tints = { new(0.20f, 0.30f, 0.33f), new(0.74f, 0.80f, 0.84f), new(0.30f, 0.17f, 0.09f), new(0.60f, 0.48f, 0.34f) };
    public static readonly Color[] Shine = { new(0.30f, 0.42f, 0.42f), new(0.62f, 0.64f, 0.66f), new(0.34f, 0.12f, 0.03f), new(0.55f, 0.42f, 0.28f) };
    public static Vector3 GiantPole { get; private set; } = Vector3.Up;
    public static readonly Vantage[] Vantages =
    {
        // the living world: half the glass, sun from port, night coming round to starboard
        new() { ToWorld = Dir(8, -24), ToStar = Dir(-96, 26), Dist = 1.46f, Pole = Dir(-20, 62), FacingLon = -14, Light = 7.0f, Around = 40 },
        // the ice moon: low sun ahead to port, ridges in long shadow, the ocean world above the ice
        new() { ToWorld = Dir(12, -39), ToStar = Dir(-74, 14), Dist = 1.30f, Pole = Dir(30, 40), FacingLon = 0, Light = 5.2f, Around = 200 },
        // the ember world: mostly night, a thin day along one edge
        new() { ToWorld = Dir(-6, -22), ToStar = Dir(80, 12), Dist = 1.50f, Pole = Dir(20, 60), FacingLon = 24, Light = 6.0f, Around = 120 },
        // the giant: whole, with its rings across the glass
        new() { ToWorld = Dir(13, -5), ToStar = Dir(-82, 24), Dist = 3.05f, Pole = Dir(-24, 66), FacingLon = -40, Light = 5.6f, Around = 300 },
    };
    public const double MoonOrbitKm = 128_000;
    static readonly double[] OrbitDeg = { 20, 20, 74, 236 };
    static readonly Km[] _pos = new Km[4]; static readonly Km[] _moon = new Km[4]; static readonly Basis[] _base = new Basis[4];
    /// <summary>Geysers on the ice moon: direction in its own frame, and height in radii.</summary>
    public static Vector4[] Vents { get; } = new Vector4[8];
    /// <summary>Lightning and radio sources for each world. Those of the living world sit on its five great storms.</summary>
    public static Vector4[][] Storms { get; } = new Vector4[4][];

    public static float StarSize(float au) => (float)(0.716 * 695_700 / (Math.Max(au, 0.02) * Km.Au));
    /// <summary>Position of world i while the ship is at world focus (the moon goes round between visits).</summary>
    public static Km Place(int i, int focus) => i == 1 ? _moon[focus] : _pos[i];

    static Basis FromTwo(Vector3 a, Vector3 b) { a = a.Normalized(); var y = (b - a * b.Dot(a)).Normalized(); return new Basis(a, y, a.Cross(y)); }
    /// <summary>A globe whose north pole points one way and whose given longitude faces another.</summary>
    static Basis Globe(Vector3 pole, Vector3 facing, float lon)
    {
        pole = pole.Normalized(); var z = (facing - pole * facing.Dot(pole)).Normalized(); return new Basis(pole.Cross(z), pole, z) * new Basis(Vector3.Up, -Mathf.DegToRad(lon));
    }

    static bool _built;
    public static void Build()
    {
        if (_built) return; _built = true;
        // Neptune: seen from 38 degrees off its equator, with the rings rising ahead to port
        var up = -Dir(44, -47); var ahead = Dir(-30, 2); ahead = (ahead - up * ahead.Dot(up)).Normalized(); float lat = Mathf.DegToRad(-38);
        var pole = up * Mathf.Sin(-lat) - ahead * Mathf.Cos(lat); NeptuneTurn = Globe(pole, up, 18);
        HomeGalaxy = Galaxy(Dir(-20, 40), Dir(40, 30)); FarGalaxy = Galaxy(Dir(-62, 28), Dir(20, 6));

        for (int i = 0; i < 4; i++)
        {
            var w = Gate4System.Worlds[i]; double a = OrbitDeg[i] * Math.PI / 180; _pos[i] = new Km(Math.Cos(a), 0.02 * Math.Sin(a * 2 + i), Math.Sin(a)) * (w.OrbitAu * Km.Au); Vantages[i].RadiusKm = (float)w.RadiusKm; Vantages[i].StarSize = StarSize((float)w.OrbitAu);
        }
        for (int i = 0; i < 4; i++)
        {
            var v = Vantages[i]; var s = (_pos[i] * -1).Unit(); float g = v.ToWorld.AngleTo(v.ToStar);
            var side = s.Cross(Vector3.Up).Normalized().Rotated(s, Mathf.DegToRad(v.Around)); var p = s * Mathf.Cos(g) + side * Mathf.Sin(g);
            v.Turn = (FromTwo(v.ToStar, v.ToWorld) * FromTwo(s, p).Transposed()).Orthonormalized();
        }
        // the moon stands where it looks best from each place; days pass between visits
        var living = Vantages[0]; var ship = _pos[0] - Km.Of(living.Turn.Transposed() * living.ToWorld) * (living.Dist * living.RadiusKm); var toMoon = Km.Of(living.Turn.Transposed() * Dir(-23, 18));
        _moon[0] = ship + toMoon * (MoonOrbitKm * 0.96); _moon[1] = _pos[0] - Km.Of(Vantages[1].Turn.Transposed() * Dir(-15, 14)) * MoonOrbitKm; _moon[2] = _moon[3] = _moon[0];
        _pos[1] = _moon[1];
        for (int i = 0; i < 4; i++) _base[i] = Globe(Vantages[i].Pole, -Vantages[i].ToWorld, Vantages[i].FacingLon);
        GiantPole = Vantages[3].Turn.Transposed() * Vantages[3].Pole.Normalized();

        // geysers stand on the piece of limb that has black sky behind it, port side
        var iv = Vantages[1]; var c = iv.ToWorld; var inv = _base[1].Transposed(); float h = Mathf.Acos(1f / iv.Dist); var r = new Rng(77);
        for (int i = 0; i < 8; i++)
        {
            float turn = Mathf.DegToRad((float)(-64 + i * 6.5 + r.Range(-2, 2))); var e = (Vector3.Up - c * c.Dot(Vector3.Up)).Normalized().Rotated(c, -turn);
            var n = (-c * Mathf.Cos(h + 0.01f + (float)r.Range(-0.05, 0.03)) + e * Mathf.Sin(h + 0.01f)).Normalized(); var q = inv * n; Vents[i] = new Vector4(q.X, q.Y, q.Z, (float)r.Range(0.045, 0.125));
        }
        Storms[0] = Spots((17, -34, .20f), (-15, 62, .15f), (21, 118, .17f), (-18, -118, .14f), (13, -158, .10f), (-52, 8, .16f));
        Storms[1] = Spots(); Storms[2] = Spots((8, 12, .20f), (-22, 44, .22f), (26, 60, .18f), (-8, -30, .2f), (40, 5, .2f), (-40, 20, .2f)); Storms[3] = Spots((-19, -30, .13f), (31, 80, .07f), (-37, 120, .06f), (-30, -62, .08f), (12, -10, .09f), (22, -75, .08f));
        for (int i = 0; i < 4 && i < 8; i++) Storms[1][i] = Vents[i * 2] with { W = 0.05f };
    }

    static Vector4[] Spots(params (float Lat, float Lon, float Size)[] s) { var o = new Vector4[6]; for (int i = 0; i < s.Length && i < 6; i++) { var d = LatLon(s[i].Lat, s[i].Lon); o[i] = new Vector4(d.X, d.Y, d.Z, s[i].Size); } return o; }

    /// <summary>Ship frame to a galaxy's frame: which way its north pole points, and where its bright heart lies.</summary>
    static Basis Galaxy(Vector3 pole, Vector3 heart) => Globe(pole, heart, 0).Transposed();

    /// <summary>The world's own frame to the ship's frame at that world's vantage, after it has turned this many degrees.</summary>
    public static Basis WorldTurn(int i, float spin) => _base[i] * new Basis(Vector3.Up, Mathf.DegToRad(i == 1 ? spin * 0.15f : i == 3 ? spin * 2.2f : spin));
    /// <summary>The moon keeps one face to its world: its own frame to the system's.</summary>
    public static Basis MoonTurn(int focus) => Globe(Vector3.Up, (_pos[0] - _moon[focus]).Unit(), 0);

    /// <summary>A smooth path through five directions.</summary>
    public static Vector3 Path(float t, params Vector3[] p)
    {
        float x = Mathf.Clamp(t, 0, 1) * (p.Length - 1); int i = Math.Min((int)x, p.Length - 2); float f = x - i;
        var a = p[Math.Max(i - 1, 0)]; var b = p[i]; var c = p[i + 1]; var d = p[Math.Min(i + 2, p.Length - 1)];
        return b.CubicInterpolate(c, a, d, f).Normalized();
    }
}

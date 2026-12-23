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
    /// <summary>Colour of the star's light as the eye settles to it here.</summary>
    public Vector3 Tint = new(1f, 0.78f, 0.57f);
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
    /// <summary>Where the gate's point of light stands in parking orbit: port of the bow, in the black between the rings and the planet.</summary>
    public static readonly Vector3 GateInOrbit = Dir(-30, 1);
    /// <summary>Where the middle of Neptune lies in parking orbit, and how far off, in its own radii.</summary>
    public static readonly Vector3 NeptuneInOrbit = Dir(46, -50);
    public const float OrbitRadii = 1.135f;
    // The turn that brings the gate dead ahead and lays the planet under the keel, leaning a little to starboard.
    static readonly Quaternion TurnOut = (FromTwo(Vector3.Forward, Vector3.Down.Rotated(Vector3.Forward, Mathf.DegToRad(-14))) * FromTwo(GateInOrbit, NeptuneInOrbit).Transposed()).Orthonormalized().GetRotationQuaternion(), TurnHome = new Quaternion(Vector3.Up, Mathf.DegToRad(149)) * new Quaternion(GateInOrbit, Dir(-31, 0));

    /// <summary>The ship comes about as it leaves, and the whole sky wheels with it until the gate stands dead ahead. Coming home it swings round into orbit at the end.</summary>
    public static Basis HomeSky(float depart, bool homeward)
    {
        float t = Mathf.Clamp(homeward ? depart / 0.45f : depart, 0, 1); return new Basis(Quaternion.Identity.Slerp((homeward ? TurnHome : TurnOut).Normalized(), t * t * (3 - 2 * t)));
    }
    /// <summary>The sky's turn while the ship comes about before it leaves: 0 parked, 1 with the gate ahead.</summary>
    public static Basis TurnSky(float turn) => new(Quaternion.Identity.Slerp(TurnOut.Normalized(), Mathf.Clamp(turn, 0, 1)));
    /// <summary>The Sun during the voyage out: it turns with the sky, then falls behind as the weeks go by.</summary>
    public static Vector3 SunOut(float turn, float voyage) { var a = (TurnSky(turn) * Dir(-36, 21)).Normalized(); var b = Dir(-130, 22); float t = Mathf.Clamp(voyage, 0, 1); return t <= 0 ? a : a.Slerp(b, t * t * (3 - 2 * t)).Normalized(); }
    /// <summary>The Sun falls behind as the ship passes it on the way out. On the way home it waits ahead.</summary>
    public static Vector3 SunDir(float depart, bool homeward) => homeward ? Path(depart, Dir(-36, 21), Dir(-24, 18), Dir(-8, 12), Dir(4, 7), Dir(9, 5)) : Path(depart, Dir(-36, 21), Dir(-54, 26), Dir(-80, 29), Dir(-108, 27), Dir(-130, 22));
    /// <summary>Neptune's own frame to the ship's, in parking orbit. The rings lie round its equator, so this also places the glittering band.</summary>
    public static Basis NeptuneTurn { get; private set; } = Basis.Identity;
    public static Basis HomeGalaxy { get; private set; } = Basis.Identity;
    public static Basis FarGalaxy { get; private set; } = Basis.Identity;

    // ------------------------------------------------ beyond the gate
    public static readonly Vector3[] Tints = { new(0.20f, 0.30f, 0.33f), new(0.74f, 0.80f, 0.84f), new(0.30f, 0.17f, 0.09f), new(0.60f, 0.48f, 0.34f) };
    public static readonly Color[] Shine = { new(0.30f, 0.42f, 0.42f), new(0.62f, 0.64f, 0.66f), new(0.34f, 0.12f, 0.03f), new(0.55f, 0.42f, 0.28f) };
    public static Vector3 GiantPole { get; private set; } = Vector3.Up;
    public static readonly Vantage[] Vantages =
    {
        // the living world: half the glass, sun from port, night coming round to starboard
        new() { ToWorld = Dir(8, -24), ToStar = Dir(-88, 23), Dist = 1.46f, Pole = new(0.689f, 0.685f, 0.239f), FacingLon = -20, Light = 7.0f, Around = 40 },
        // the ice moon: low sun ahead to port, ridges in long shadow, the ocean world above the ice
        new() { ToWorld = Dir(12, -39), ToStar = Dir(-74, 14), Dist = 1.30f, Pole = Dir(30, 40), FacingLon = 0, Light = 5.2f, Around = 200, Tint = new(1f, 0.90f, 0.80f) },
        // the ember world: mostly night, a thin day along one edge
        new() { ToWorld = Dir(-6, -22), ToStar = Dir(66, 10), Dist = 1.50f, Pole = Dir(20, 60), FacingLon = 24, Light = 6.0f, Around = 120 },
        // the giant: whole, with its rings across the glass
        new() { ToWorld = Dir(11, 3), ToStar = Dir(-78, 22), Dist = 2.95f, Pole = RingPole(Dir(11, 3), 8.5f, -13f), FacingLon = -40, Light = 5.6f, Around = 300 },
    };
    /// <summary>A pole that leaves the ship a few degrees above the ring plane, with the rings leaning over by the given roll.</summary>
    static Vector3 RingPole(Vector3 toWorld, float above, float roll)
    {
        var up = (Vector3.Up - toWorld * toWorld.Y).Normalized().Rotated(toWorld, Mathf.DegToRad(roll)); float a = Mathf.DegToRad(above); return up * Mathf.Cos(a) - toWorld * Mathf.Sin(a);
    }
    public const double MoonOrbitKm = 128_000, GateRadiusKm = 500;
    /// <summary>Where the gate stands once the ship has arrived at the living world: direction, and distance in ring radii.</summary>
    public static readonly Vector3 GateBehind = Dir(172, 7);
    public const float GateAstern = 18.2f;
    /// <summary>Where the ship is when it sits at world i, this many of its radii out.</summary>
    public static Km Ship(int i, float dist) { var v = Vantages[i]; return Place(i, i) - Km.Of(v.Turn.Transposed() * v.ToWorld) * (dist * v.RadiusKm); }
    /// <summary>The far mouth of the gate, close astern of the ship when it arrives at the living world.</summary>
    public static Km GateFar { get; private set; }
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

    /// <summary>The turn that carries the far star from the middle of the ring to its place at arrival.</summary>
    public static Quaternion GateSwing => new Quaternion(Dir(6.5f, 3.5f), Vantages[0].ToStar).Normalized();

    /// <summary>Where the new world stands as the ship drops out of the jump: whole, and all but dead ahead.</summary>
    public static readonly Vector3 DropWorld = Dir(9, -5);
    /// <summary>The ship's heading as it drops out, against its heading in orbit: its star is in the picture then, to port of the world.</summary>
    public static Quaternion DropSwing => new Quaternion(Vantages[0].ToStar, Dir(-40, 13)).Normalized();

    static bool _built;
    public static void Build()
    {
        if (_built) return; _built = true;
        // Neptune: seen from 50 degrees off its equator, with the rings rising ahead to port
        var up = -Dir(46, -50); var ahead = Dir(-52, 8); ahead = (ahead - up * ahead.Dot(up)).Normalized(); float lat = Mathf.DegToRad(-50);
        var pole = up * Mathf.Sin(-lat) - ahead * Mathf.Cos(lat); NeptuneTurn = Globe(pole, up, 18);
        // the galaxy crosses behind the gate, in a dark rift between two bright star clouds (longitude 88)
        var along = new Vector3(Mathf.Cos(0.66f), Mathf.Sin(0.66f), 0); float l88 = Mathf.DegToRad(88);
        HomeGalaxy = Galaxy(along.Cross(Vector3.Forward), Vector3.Forward * Mathf.Cos(l88) + along * Mathf.Sin(l88)) * HomeSky(1, false);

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
        // the far galaxy is hung so that, seen through the gate, its bright heart lies across the ring
        FarGalaxy = Galaxy(Dir(-58, 40), Dir(-13, -11)) * new Basis(GateSwing.Inverse()) * Vantages[0].Turn;
        // the moon stands where it looks best from each place; days pass between visits
        var living = Vantages[0]; var ship = _pos[0] - Km.Of(living.Turn.Transposed() * living.ToWorld) * (living.Dist * living.RadiusKm); var toMoon = Km.Of(living.Turn.Transposed() * Dir(-23, 18));
        GateFar = ship + Km.Of(living.Turn.Transposed() * GateBehind) * (GateAstern * GateRadiusKm); _moon[0] = ship + toMoon * (MoonOrbitKm * 0.96); _moon[1] = _pos[0] - Km.Of(Vantages[1].Turn.Transposed() * Dir(-15, 14)) * MoonOrbitKm; _moon[2] = _moon[3] = _moon[0];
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

    /// <summary>A smooth curve through evenly spaced values.</summary>
    public static float Curve(float t, params float[] v)
    {
        float x = Mathf.Clamp(t, 0, 1) * (v.Length - 1); int i = Math.Min((int)x, v.Length - 2);
        return Mathf.CubicInterpolate(v[i], v[i + 1], v[Math.Max(i - 1, 0)], v[Math.Min(i + 2, v.Length - 1)], x - i);
    }
    /// <summary>A smooth path through several directions.</summary>
    public static Vector3 Path(float t, params Vector3[] p)
    {
        float x = Mathf.Clamp(t, 0, 1) * (p.Length - 1); int i = Math.Min((int)x, p.Length - 2); float f = x - i;
        var a = p[Math.Max(i - 1, 0)]; var b = p[i]; var c = p[i + 1]; var d = p[Math.Min(i + 2, p.Length - 1)];
        return b.CubicInterpolate(c, a, d, f).Normalized();
    }
}

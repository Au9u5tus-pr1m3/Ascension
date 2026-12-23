using Ascension.Core.Land;
using Godot;

namespace Ascension;

/// <summary>
/// Light, air and surfaces for the ground of another world. Numbers that move are shared by every shader through global values; pictures are
/// handed to each material once. One landing at a time.
/// </summary>
public sealed class LandLook
{
    const string Shaders = "res://shaders/land/", Pics = "res://assets/textures/land/";
    static bool _globals; readonly List<ShaderMaterial> _all = new(); readonly Dictionary<string, Texture?> _tex = new();
    static readonly (string Name, RenderingServer.GlobalShaderParameterType Type)[] Shared =
    {
        ("land_star", RenderingServer.GlobalShaderParameterType.Vec4), ("land_star_col", RenderingServer.GlobalShaderParameterType.Vec4), ("land_haze", RenderingServer.GlobalShaderParameterType.Vec4), ("land_mist", RenderingServer.GlobalShaderParameterType.Vec4),
        ("land_wind", RenderingServer.GlobalShaderParameterType.Vec4), ("land_cam", RenderingServer.GlobalShaderParameterType.Vec4), ("land_feet", RenderingServer.GlobalShaderParameterType.Vec4), ("land_sea", RenderingServer.GlobalShaderParameterType.Vec4), ("land_cloud", RenderingServer.GlobalShaderParameterType.Vec4), ("land_clock", RenderingServer.GlobalShaderParameterType.Float),
    };

    public Vector3 Star = new(0.3f, 0.2f, 0.9f); public Color StarColour = Colors.White; public float StarWide = 0.0056f, StarShare = 1;
    /// <summary>Haze: thickness per metre, one over its height, share of plain grey, level it starts from. Mist: the same for the low layer.</summary>
    public Vector4 Haze = new(6e-5f, 1f / 1300, 0, 0), Mist = new(5e-4f, 1f / 16, 0, 0);
    public Vector2 WindWay = new(0.8f, -0.6f); public float Wind = 0.35f, Blown; public Vector3 Eye, Feet; public float EyeUp = 1.7f, HasFeet;
    public float Sea = -1000, Swell = 0.6f, WetLine = 0.5f; public bool HasSea; public Vector2 CloudAt; public float Cover = 0.45f, Storm; public double Clock;

    public LandLook()
    {
        if (_globals) return; _globals = true; foreach (var (n, t) in Shared) RenderingServer.GlobalShaderParameterAdd(n, t, t == RenderingServer.GlobalShaderParameterType.Float ? 0f : new Vector4());
    }

    /// <summary>A material from one of the shaders for the ground, with the light and air already in it.</summary>
    public ShaderMaterial Make(string shader)
    {
        var m = new ShaderMaterial { Shader = Keep.Load<Shader>(Shaders + shader + ".gdshader") }; _all.Add(m); foreach (var (k, t) in _tex) if (t != null) m.SetShaderParameter(k, t); return m;
    }
    /// <summary>Give every material, made or still to be made, this picture or number.</summary>
    public void Set(string slot, Texture? t) { _tex[slot] = t; if (t != null) foreach (var m in _all) m.SetShaderParameter(slot, t); }
    public static T? Pic<T>(string file) where T : Texture { var p = Pics + file; if (ResourceLoader.Exists(p)) return Keep.Load<T>(p); GD.PushWarning($"[land] no picture {file}"); return null; }

    /// <summary>Hand this frame's numbers to the shaders.</summary>
    public void Push()
    {
        void V(string n, float x, float y, float z, float w) => RenderingServer.GlobalShaderParameterSet(n, new Vector4(x, y, z, w));
        V("land_star", Star.X, Star.Y, Star.Z, StarShare); V("land_star_col", StarColour.R, StarColour.G, StarColour.B, StarWide); V("land_haze", Haze.X, Haze.Y, Haze.Z, Haze.W); V("land_mist", Mist.X, Mist.Y, Mist.Z, Mist.W); V("land_wind", WindWay.X, WindWay.Y, Wind, Blown); V("land_cam", Eye.X, Eye.Y, Eye.Z, EyeUp); V("land_feet", Feet.X, Feet.Y, Feet.Z, HasFeet); V("land_sea", Sea, Swell, WetLine, HasSea ? 1 : 0); V("land_cloud", CloudAt.X, CloudAt.Y, Cover, Storm);
        RenderingServer.GlobalShaderParameterSet("land_clock", (float)(Clock % 7200.0));
    }

    // ------------------------------------------------ pictures made from numbers
    public static ImageTexture One(float[] a, int w, int h) => Raw(a, w, h, Image.Format.Rf);
    public static ImageTexture Two(float[] a, float[] b, int w, int h) { var o = new Half[a.Length * 2]; Parallel.For(0, h, j => { for (int i = 0; i < w; i++) { int k = j * w + i; o[k * 2] = (Half)a[k]; o[k * 2 + 1] = (Half)b[k]; } }); return Raw(o, w, h, Image.Format.Rgh); }
    public static ImageTexture Raw<T>(T[] a, int w, int h, Image.Format f, bool mips = false) where T : unmanaged { var img = Image.CreateFromData(w, h, false, f, System.Runtime.InteropServices.MemoryMarshal.AsBytes(a.AsSpan()).ToArray()); if (mips) img.GenerateMipmaps(); return ImageTexture.CreateFromImage(img); }
    public static ImageTexture Colours(float[] rgb, int w, int h) { var o = new Half[w * h * 4]; for (int i = 0; i < w * h; i++) { o[i * 4] = (Half)rgb[i * 3]; o[i * 4 + 1] = (Half)rgb[i * 3 + 1]; o[i * 4 + 2] = (Half)rgb[i * 3 + 2]; o[i * 4 + 3] = Half.One; } return Raw(o, w, h, Image.Format.Rgbah); }
}

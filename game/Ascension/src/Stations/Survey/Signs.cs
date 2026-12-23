using Godot;

namespace Ascension;

/// <summary>
/// The small line drawings as things of light in the room: over a jar, under a lens, beside a place on the globe.
/// All of them live in one picture that holds distances to the nearest stroke, so they stay sharp at any size.
/// </summary>
public static class Signs
{
    const int Cell = 96, Cols = 12; const float Spread = 14, Stroke = 0.075f, Fit = 0.80f; static ImageTexture? _tex; static readonly Dictionary<string, int> _at = new(); static Shader? _shader; static int _rows; static ShaderMaterial? _flat, _face; static QuadMesh? _quad;

    static float Seg(Vector2 p, Vector2 a, Vector2 b) { var ab = b - a; float t = Mathf.Clamp((p - a).Dot(ab) / Mathf.Max(ab.LengthSquared(), 1e-9f), 0, 1); return (p - a - ab * t).Length(); }
    static void Build()
    {
        if (_tex != null) return; var names = Glyphs.Names.ToArray(); for (int i = 0; i < names.Length; i++) _at[names[i]] = i; _rows = (names.Length + Cols - 1) / Cols; int w = Cols * Cell, h = _rows * Cell; var px = new byte[w * h]; var shapes = names.Select(Glyphs.Shape).ToArray();
        Parallel.For(0, names.Length, i =>
        {
            var (st, ro) = shapes[i]; int ox = i % Cols * Cell, oy = i / Cols * Cell; float k = Cell * 0.5f * Fit;
            for (int y = 0; y < Cell; y++) for (int x = 0; x < Cell; x++)
            {
                var p = new Vector2(x + 0.5f - Cell * 0.5f, y + 0.5f - Cell * 0.5f) / k; float d = 9; foreach (var s in st) for (int q = 1; q < s.Length; q++) d = Mathf.Min(d, Seg(p, s[q - 1], s[q])); d -= Stroke;
                foreach (var (c, r, fill) in ro) { float e = (p - c).Length() - r; d = Mathf.Min(d, fill ? e - Stroke * 0.4f : Mathf.Abs(e) - Stroke); }
                px[(oy + y) * w + ox + x] = (byte)Mathf.Clamp((0.5f - d * k / (2 * Spread)) * 255f, 0, 255);
            }
        });
        var im = Image.CreateFromData(w, h, false, Image.Format.L8, px); im.GenerateMipmaps(); _tex = ImageTexture.CreateFromImage(im);
        _shader = Keep.Load<Shader>("res://shaders/lab/sign.gdshader")!; ShaderMaterial M(bool face) { var m = new ShaderMaterial { Shader = _shader, RenderPriority = 10 }; m.SetShaderParameter(Nm.Of("atlas"), _tex!); m.SetShaderParameter(Nm.Of("grid"), new Vector2(Cols, _rows)); m.SetShaderParameter(Nm.Of("facing"), face); return m; } _flat = M(false); _face = M(true); _quad = new QuadMesh { Size = Vector2.One };
    }

    /// <summary>A sign of this size in metres. Facing signs turn to the eye; others lie as they are put, drawn on their local x and y.</summary>
    public static MeshInstance3D Make(string name, float size, bool facing = true)
    {
        Build(); var m = new MeshInstance3D { Mesh = _quad, MaterialOverride = facing ? _face : _flat, Scale = Vector3.One * size, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled, Layers = 1 }; Change(m, name); Set(m, Hud.Amber, 1); return m;
    }
    public static void Change(MeshInstance3D m, string name) { Build(); int i = _at.TryGetValue(name, out var k) ? k : _at["Unknown"]; m.SetInstanceShaderParameter(Nm.Of("cell"), new Vector2(i % Cols, i / Cols)); }
    /// <summary>Its colour, and how brightly it burns: 0 out, 1 plain, more for a glow.</summary>
    public static void Set(MeshInstance3D m, Color c, float level) { bool on = level > 0.004f; if (m.Visible != on) m.Visible = on; if (!on) return; m.SetInstanceShaderParameter(Nm.Of("ink"), c); m.SetInstanceShaderParameter(Nm.Of("glow"), level); }
}

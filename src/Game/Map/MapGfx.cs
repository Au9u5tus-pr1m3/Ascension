using System;
using System.Collections.Generic;
using Godot;

namespace Ascension.Game.Map;

public readonly record struct MapPoint(Vector3 Pos, float SizePx, Color Colour);

/// <summary>Small drawing helpers for the map: generated textures, point clouds, lines, labels.</summary>
public static class MapGfx
{
    private static ImageTexture? _glow;
    private static ImageTexture? _disc;
    private static Shader? _pointShader;

    // Billboard points whose on-screen size shrinks only slowly with distance (size ~ distance^-0.25),
    // so dots stay readable across a whole zoom level. Instance scale = size in pixels at the reference distance.
    private const string PointShaderCode = @"
shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled;
uniform sampler2D tex : source_color, filter_linear;
uniform float ref_dist = 10.0;
void vertex() {
    float size_px = length(MODEL_MATRIX[0].xyz);
    vec4 centre = VIEW_MATRIX * vec4(MODEL_MATRIX[3].xyz, 1.0);
    float d = max(0.05, length(centre.xyz));
    float s = size_px * 0.0025 * pow(d, 0.75) * pow(ref_dist, 0.25);
    MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0], INV_VIEW_MATRIX[1], INV_VIEW_MATRIX[2], MODEL_MATRIX[3]);
    MODELVIEW_NORMAL_MATRIX = mat3(MODELVIEW_MATRIX);
    VERTEX *= s;
}
void fragment() {
    vec4 t = texture(tex, UV);
    ALBEDO = COLOR.rgb * t.rgb;
    ALPHA = t.a * COLOR.a;
}";

    /// <summary>Soft round dot: bright core, gentle falloff.</summary>
    public static ImageTexture GlowTexture()
    {
        if (_glow != null) return _glow;
        const int n = 64;
        var img = Image.CreateEmpty(n, n, false, Image.Format.Rgba8);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2 - 1, dy = (y + 0.5f) / n * 2 - 1;
                float r = MathF.Sqrt(dx * dx + dy * dy);
                float core = Mathf.Clamp(1f - r / 0.38f, 0, 1);
                float halo = Mathf.Clamp(1f - r, 0, 1);
                float a = Mathf.Clamp(core * core * 1.2f + halo * halo * 0.45f, 0, 1);
                img.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        _glow = ImageTexture.CreateFromImage(img);
        return _glow;
    }

    /// <summary>Faint stylised galactic disc: bright bulge, two soft spiral arms, fading edge.</summary>
    public static ImageTexture DiscTexture()
    {
        if (_disc != null) return _disc;
        const int n = 256;
        var img = Image.CreateEmpty(n, n, false, Image.Format.Rgba8);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2 - 1, dy = (y + 0.5f) / n * 2 - 1;
                float r = MathF.Sqrt(dx * dx + dy * dy);
                float ang = MathF.Atan2(dy, dx);
                float arms = 0.5f + 0.5f * MathF.Cos(2 * ang - 9f * MathF.Log(r + 0.05f));
                float body = Mathf.Clamp(1f - r, 0, 1);
                float bulge = MathF.Exp(-r * r / 0.012f);
                float a = Mathf.Clamp(body * body * (0.35f + 0.65f * arms) * 0.8f + bulge, 0, 1);
                img.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        _disc = ImageTexture.CreateFromImage(img);
        return _disc;
    }

    public static ShaderMaterial PointMaterial(float refDist)
    {
        _pointShader ??= new Shader { Code = PointShaderCode };
        var m = new ShaderMaterial { Shader = _pointShader };
        m.SetShaderParameter("tex", GlowTexture());
        m.SetShaderParameter("ref_dist", refDist);
        return m;
    }

    public static MultiMeshInstance3D MakePoints(IReadOnlyList<MapPoint> points, float refDist)
    {
        var quad = new QuadMesh { Size = Vector2.One };
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = quad };
        var mmi = new MultiMeshInstance3D
        {
            Multimesh = mm,
            MaterialOverride = PointMaterial(refDist),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            CustomAabb = new Aabb(new Vector3(-600, -600, -600), new Vector3(1200, 1200, 1200))
        };
        SetPoints(mmi, points);
        return mmi;
    }

    public static void SetPoints(MultiMeshInstance3D mmi, IReadOnlyList<MapPoint> points)
    {
        var mm = mmi.Multimesh;
        if (mm.InstanceCount != points.Count) mm.InstanceCount = points.Count;
        for (int i = 0; i < points.Count; i++)
        {
            var p = points[i];
            mm.SetInstanceTransform(i, new Transform3D(Basis.Identity.Scaled(Vector3.One * Mathf.Max(0.1f, p.SizePx)), p.Pos));
            mm.SetInstanceColor(i, p.Colour);
        }
        mmi.Visible = points.Count > 0;
    }

    public static StandardMaterial3D LineMaterial() => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        VertexColorUseAsAlbedo = true,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled
    };

    public static StandardMaterial3D FlatMaterial(Color c, bool additive = false) => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        AlbedoColor = c,
        Transparency = c.A < 0.999f || additive ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.Disabled,
        BlendMode = additive ? BaseMaterial3D.BlendModeEnum.Add : BaseMaterial3D.BlendModeEnum.Mix,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled
    };

    /// <summary>Replaces the contents of an ImmediateMesh with line segments (pairs of points).</summary>
    public static void SetLines(ImmediateMesh mesh, IReadOnlyList<(Vector3 A, Vector3 B, Color C)> segments)
    {
        mesh.ClearSurfaces();
        if (segments.Count == 0) return;
        mesh.SurfaceBegin(Mesh.PrimitiveType.Lines);
        foreach (var (a, b, c) in segments)
        {
            mesh.SurfaceSetColor(c);
            mesh.SurfaceAddVertex(a);
            mesh.SurfaceSetColor(c);
            mesh.SurfaceAddVertex(b);
        }
        mesh.SurfaceEnd();
    }

    public static MeshInstance3D MakeLines(IReadOnlyList<(Vector3 A, Vector3 B, Color C)> segments)
    {
        var mesh = new ImmediateMesh();
        SetLines(mesh, segments);
        return new MeshInstance3D { Mesh = mesh, MaterialOverride = LineMaterial(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    }

    public static void AddPolyline(List<(Vector3, Vector3, Color)> into, IReadOnlyList<Vector3> pts, Color c, bool closed = false)
    {
        for (int i = 1; i < pts.Count; i++) into.Add((pts[i - 1], pts[i], c));
        if (closed && pts.Count > 2) into.Add((pts[^1], pts[0], c));
    }

    public static List<Vector3> Circle(Vector3 centre, Vector3 axisA, Vector3 axisB, float radius, int steps = 96)
    {
        var pts = new List<Vector3>(steps);
        for (int i = 0; i < steps; i++)
        {
            float a = Mathf.Tau * i / steps;
            pts.Add(centre + (axisA * MathF.Cos(a) + axisB * MathF.Sin(a)) * radius);
        }
        return pts;
    }

    /// <summary>Screen-facing label with a constant on-screen size.</summary>
    public static Label3D MakeLabel(string text, Vector3 pos, Color colour, int fontSize = 26, float offsetY = 22)
    {
        return new Label3D
        {
            Text = text,
            Position = pos,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FixedSize = true,
            PixelSize = 0.00075f,
            FontSize = fontSize,
            OutlineSize = 6,
            Modulate = colour,
            OutlineModulate = new Color(0.01f, 0.02f, 0.04f, 0.9f),
            NoDepthTest = true,
            RenderPriority = 5,
            OutlineRenderPriority = 4,
            Offset = new Vector2(0, offsetY),
            VerticalAlignment = VerticalAlignment.Bottom,
            Shaded = false,
            DoubleSided = true
        };
    }
}

using Godot;

namespace Ascension;

/// <summary>His surfaces: the fibre of his skin, the gold down in its furrows, the light under his ears, lashes, and the two eyes. One set, shared by every part of him.</summary>
public sealed class NoahLook
{
    public readonly ShaderMaterial Head, Skin, Glow, Gold, Hair, Eye, Wet; readonly ShaderMaterial[] _all;
    static ShaderMaterial Make(string f) => new() { Shader = Keep.Load<Shader>($"res://shaders/ship/{f}.gdshader")! };
    static void Tex(ShaderMaterial m, string slot, string file) { var p = $"res://assets/textures/noah/{file}.png"; if (ResourceLoader.Exists(p) && Keep.Load<Texture2D>(p) is { } t) m.SetShaderParameter(slot, t); }
    static void Set(ShaderMaterial m, params (string Name, Variant Value)[] all) { foreach (var (n, v) in all) m.SetShaderParameter(Nm.Of(n), v); }
    public NoahLook()
    {
        Head = Make("noah_fibre"); Skin = Make("noah_fibre"); Tex(Head, "masks", "head_m"); Tex(Head, "slopes", "head_s_n"); Tex(Head, "joints", "head_l"); Tex(Head, "face", "head_c"); Tex(Skin, "masks", "body_m"); Tex(Skin, "slopes", "body_s_n");
        Glow = Make("pearl_glow"); Eye = Make("pearl_eye"); Hair = Make("pearl_hair"); Wet = Make("pearl_wet"); Gold = Make("pearl_wire"); Set(Gold, ("tint", new Color("#d99b5e")), ("rough", 0.34f), ("metal", 0.85f)); Shine = 1; _all = [Head, Skin, Glow, Gold, Hair, Eye, Wet];
    }
    /// <summary>How much light his gold gives of itself. 1 is a filament turned low; 0 is plain metal. The one value for every line of it.</summary>
    public float Shine { set { Gold.SetShaderParameter(Nm.Of("lift"), 0.105f * value); Head.SetShaderParameter(Nm.Of("gold"), value); Skin.SetShaderParameter(Nm.Of("gold"), value); } }
    public Material For(string name) => name switch { "noah_skin_head" => Head, "noah_skin_body" => Skin, "noah_glow" => Glow, "noah_gold" => Gold, "noah_hair" => Hair, "noah_wet" => Wet, "noah_eye" => Eye, _ => Skin };
    /// <summary>Harm, 0 to 1: the gold heats and the light under his ears rises.</summary>
    public float Heat { set { foreach (var m in new[] { Head, Skin, Glow, Gold }) m.SetShaderParameter(Nm.Of("heat"), value); } }
    /// <summary>Faded out, 0 to 1, in fine grain.</summary>
    public float Veil { set { foreach (var m in _all) m.SetShaderParameter(Nm.Of("veil"), value); } }
    public void Dress(MeshInstance3D m) { for (int i = 0; i < m.Mesh.GetSurfaceCount(); i++) { var n = m.Mesh.SurfaceGetMaterial(i)?.ResourceName ?? ""; if (n == "" && m.Mesh is ArrayMesh a) n = a.SurfaceGetName(i); m.SetSurfaceOverrideMaterial(i, For(n)); } }
}

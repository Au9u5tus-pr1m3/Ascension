using Godot;

namespace Ascension;

/// <summary>His surfaces: pearl skin, silver and gold, brows, the light behind his jaw, and the two eyes. One set, shared by every part of him.</summary>
public sealed class NoahLook
{
    public readonly ShaderMaterial Head, Skin, Glow, Silver, Gold, Hair, Eye;
    static ShaderMaterial Make(string f) => new() { Shader = Keep.Load<Shader>($"res://shaders/ship/{f}.gdshader") };
    static void Tex(ShaderMaterial m, string slot, string file) { var p = $"res://assets/textures/noah/{file}.png"; if (ResourceLoader.Exists(p) && Keep.Load<Texture2D>(p) is { } t) m.SetShaderParameter(slot, t); }
    public NoahLook()
    {
        Head = Make("pearl"); Tex(Head, "masks", "head_m"); Tex(Head, "slopes", "head_s_n"); Tex(Head, "face", "head_c"); Skin = Make("pearl"); Tex(Skin, "masks", "body_m"); Tex(Skin, "slopes", "body_s_n");
        Glow = Make("pearl_glow"); Eye = Make("pearl_eye"); Hair = Make("pearl_hair"); Silver = Make("pearl_wire"); Gold = Make("pearl_wire"); Gold.SetShaderParameter(Nm.Of("tint"), new Color("#e0a04a")); Gold.SetShaderParameter(Nm.Of("rough"), 0.24f); Gold.SetShaderParameter(Nm.Of("metal"), 0.85f); Gold.SetShaderParameter(Nm.Of("lift"), 0.05f);
    }
    public Material For(string name) => name switch { "noah_skin_head" => Head, "noah_skin_body" => Skin, "noah_glow" => Glow, "noah_silver" => Silver, "noah_gold" => Gold, "noah_hair" => Hair, "noah_eye" => Eye, _ => Skin };
    /// <summary>Harm, 0 to 1: the seams heat and the light behind his jaw rises.</summary>
    public float Heat { set { foreach (var m in new[] { Head, Skin, Glow, Silver }) m.SetShaderParameter(Nm.Of("heat"), value); } }
    public void Dress(MeshInstance3D m) { for (int i = 0; i < m.Mesh.GetSurfaceCount(); i++) { var n = m.Mesh.SurfaceGetMaterial(i)?.ResourceName ?? ""; if (n == "" && m.Mesh is ArrayMesh a) n = a.SurfaceGetName(i); m.SetSurfaceOverrideMaterial(i, For(n)); } }
}

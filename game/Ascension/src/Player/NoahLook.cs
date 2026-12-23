using Godot;

namespace Ascension;

/// <summary>His surfaces: skin, silver and gold, the sockets down his spine, lashes, the light behind his jaw, and the two eyes. One set, shared by every part of him.</summary>
public sealed class NoahLook
{
    /// <summary>Which skin he wears: a pale and cool, b light tan, c bronze. --skin b shows another.</summary>
    public static char Tone = Shot.I?.Arg("skin", "a") is { Length: > 0 } t ? t[0] : 'a';
    // measured in light: the skin itself; what blood makes of it and what its absence makes (factors); palms and soles (factor); the light that comes through
    static (Vector3 Skin, Vector3 Ruddy, Vector3 Wan, Vector3 Palm, Vector3 Deep) Of(char c) => c switch
    {
        'b' => (new(0.470f, 0.290f, 0.200f), new(1.05f, 0.66f, 0.56f), new(0.84f, 0.92f, 0.97f), new(1.25f, 1.26f, 1.24f), new(1.0f, 0.26f, 0.11f)),
        'c' => (new(0.235f, 0.122f, 0.070f), new(1.12f, 0.74f, 0.66f), new(0.80f, 0.87f, 0.93f), new(1.90f, 2.20f, 2.50f), new(0.9f, 0.20f, 0.07f)),
        _ => (new(0.605f, 0.510f, 0.470f), new(1.03f, 0.66f, 0.62f), new(0.80f, 0.90f, 0.98f), new(1.05f, 0.92f, 0.88f), new(1.0f, 0.30f, 0.15f)),
    };
    public readonly ShaderMaterial Head, Skin, Glow, Silver, Port, Gold, Hair, Eye, Wet; readonly Shader _whole, _fading;
    static Shader Text(string f) => Keep.Load<Shader>($"res://shaders/ship/{f}.gdshader")!;
    static ShaderMaterial Make(string f) => new() { Shader = Text(f) };
    static void Tex(ShaderMaterial m, string slot, string file) { var p = $"res://assets/textures/noah/{file}.png"; if (ResourceLoader.Exists(p) && Keep.Load<Texture2D>(p) is { } t) m.SetShaderParameter(slot, t); }
    static void Set(ShaderMaterial m, params (string Name, Variant Value)[] all) { foreach (var (n, v) in all) m.SetShaderParameter(Nm.Of(n), v); }
    public NoahLook()
    {
        _whole = Text("noah_skin"); _fading = Text("noah_skin_fade"); Head = new() { Shader = _whole }; Skin = new() { Shader = _whole };
        Tex(Head, "masks", "head_m"); Tex(Head, "slopes", "head_s_n"); Tex(Head, "face", "head_c"); Tex(Head, "pores", "pores"); Set(Head, ("tile", 19f)); Tex(Skin, "masks", "body_m"); Tex(Skin, "slopes", "body_s_n"); Tex(Skin, "joints", "body_l"); Tex(Skin, "pores", "pores"); Set(Skin, ("tile", 45f), ("clad", 1f));
        Glow = Make("pearl_glow"); Eye = Make("pearl_eye"); Hair = Make("pearl_hair"); Wet = Make("pearl_wet"); Silver = Make("pearl_wire"); Set(Silver, ("rough", 0.36f)); Gold = Make("pearl_wire"); Set(Gold, ("tint", new Color("#edb678")), ("rough", 0.22f), ("metal", 0.78f), ("lift", 0.075f)); Port = Make("pearl_wire"); Set(Port, ("tint", new Color("#8f9298")), ("rough", 0.46f), ("metal", 0.75f), ("lift", 0.008f)); Wear(Tone);
    }
    /// <summary>Another skin, at once. Body, silver and light stay as they are.</summary>
    public void Wear(char tone) { var t = Of(tone); foreach (var m in new[] { Head, Skin }) Set(m, ("base", t.Skin), ("ruddy", t.Ruddy), ("wan", t.Wan), ("palm", t.Palm), ("deep", t.Deep)); }
    public Material For(string name) => name switch { "noah_skin_head" => Head, "noah_skin_body" => Skin, "noah_glow" => Glow, "noah_silver" => Silver, "noah_port" => Port, "noah_gold" => Gold, "noah_hair" => Hair, "noah_wet" => Wet, "noah_eye" => Eye, _ => Skin };
    /// <summary>Harm, 0 to 1: the seams heat and the light behind his jaw rises.</summary>
    public float Heat { set { foreach (var m in new[] { Head, Skin, Glow, Silver }) m.SetShaderParameter(Nm.Of("heat"), value); } }
    /// <summary>Faded out, 0 to 1, in fine grain. Skin that fades is drawn by a shader of its own: light that spreads under the skin and grain in one shader hang some drivers.</summary>
    public float Veil { set { var s = value > 0 ? _fading : _whole; if (Head.Shader != s) Head.Shader = Skin.Shader = s; foreach (var m in new[] { Head, Skin, Glow, Silver, Port, Gold, Hair, Eye, Wet }) m.SetShaderParameter(Nm.Of("veil"), value); } }
    public void Dress(MeshInstance3D m) { for (int i = 0; i < m.Mesh.GetSurfaceCount(); i++) { var n = m.Mesh.SurfaceGetMaterial(i)?.ResourceName ?? ""; if (n == "" && m.Mesh is ArrayMesh a) n = a.SurfaceGetName(i); m.SetSurfaceOverrideMaterial(i, For(n)); } }
}

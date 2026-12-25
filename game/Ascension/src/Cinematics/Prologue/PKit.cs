using Godot;

namespace Ascension;

/// <summary>What the Earth shots are made with.</summary>
internal static class PKit
{
    const string Tex = "res://assets/textures/prologue/", Sh = "res://shaders/prologue/";
    public static Texture2D Texture(string n) => Keep.Load<Texture2D>(Tex + n)!;
    public static ShaderMaterial Shade(string shader, params (string, Variant)[] p) { var m = new ShaderMaterial { Shader = Keep.Load<Shader>($"{Sh}{shader}.gdshader")! }; foreach (var (k, v) in p) m.SetShaderParameter(k, v); return m; }
    public static MeshInstance3D Put(Node3D parent, Mesh mesh, Transform3D t, Material? over = null, bool shadow = true)
    {
        var mi = new MeshInstance3D { Mesh = mesh, Transform = t, MaterialOverride = over, CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off };
        parent.AddChild(mi); mi.SetInstanceShaderParameter(Nm.Of("heat"), 0f); mi.SetInstanceShaderParameter(Nm.Of("frost"), 0f); return mi;   // unset values read a neighbour's number
    }
    public static Godot.Environment Env(Color ambient, float amount, float exposure = 1f)
    {
        var e = Gfx.Interior();
        e.AmbientLightColor = ambient; e.AmbientLightEnergy = amount; e.TonemapExposure = exposure; e.AdjustmentEnabled = false;
        e.GlowIntensity = 0.42f; e.GlowStrength = 1.0f; e.GlowBloom = 0.015f; e.GlowHdrThreshold = 1.0f; e.VolumetricFogSkyAffect = 1f; e.GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Screen;
        e.SetGlowLevel(0, 0.2f); e.SetGlowLevel(1, 0.6f); e.SetGlowLevel(2, 1f); e.SetGlowLevel(3, 1f); e.SetGlowLevel(4, 1f); e.SetGlowLevel(5, 0.8f); e.SetGlowLevel(6, 0.5f);
        e.SsrEnabled = false; e.SsilEnabled = false; e.VolumetricFogTemporalReprojectionEnabled = true;
        return e;
    }
}

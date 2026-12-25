using Godot;
using static Ascension.PKit;

namespace Ascension;

/// <summary>Earth from orbit, alive or dry: the angle, the light and the slow turn of Praj's first prologue. One full screen card.</summary>
internal sealed partial class ProEarthSet : ProFilmSet
{
    ShaderMaterial _m = null!;
    public override void Build()
    {
        Env = PKit.Env(Colors.Black, 0, 1.0f); Env.TonemapMode = Godot.Environment.ToneMapper.Linear; Env.GlowEnabled = Env.VolumetricFogEnabled = Env.SsaoEnabled = Env.SsilEnabled = Env.FogEnabled = false;
        ProLook = new(V(1, 1, 1), V(1, 1, 1), V(1, 1, 1), 1f, 1f, 1f, 0.026f, 0.10f, 0.10f, 0f, 0f, 0.0005f);
        _m = Shade("planet"); foreach (var n in new[] { ("surface", "earth_surface.jpg"), ("clouds", "earth_clouds.jpg"), ("height", "earth_height.png"), ("bath", "earth_bath.png") }) _m.SetShaderParameter(n.Item1, Texture(n.Item2));
        var q = Put(this, new QuadMesh { Size = Vector2.One }, Transform3D.Identity, _m, false); q.CustomAabb = new Aabb(-V(9e3f, 9e3f, 9e3f), V(18e3f, 18e3f, 18e3f)); q.IgnoreOcclusionCulling = true;
    }
    /// <summary>s counts from the first frame of the shot, so both Earths begin at the same longitude. A tenth of a degree a second, and nothing else moves.</summary>
    public void At(float s, bool dry) { _m.SetShaderParameter(Nm.Of("desert"), dry ? 1f : 0f); _m.SetShaderParameter(Nm.Of("spin"), s * 0.1f); }
}

using Godot;

namespace Ascension;

/// <summary>Graphics quality in one place. High targets an RTX 4060 at 1440p.</summary>
public static class Gfx
{
    public enum Level { Low, Medium, High }
    public static Level Quality { get; private set; } = Level.High;
    /// <summary>True when rendering still pictures on the software renderer.</summary>
    public static bool ShotMode { get; set; }
    static float _bright = 1; static readonly List<WeakReference<Godot.Environment>> _made = new();
    /// <summary>The player's own brightness, 0.7 to 1.6.</summary>
    public static float Brightness { get => _bright; set { _bright = value; foreach (var w in _made) if (w.TryGetTarget(out var e) && GodotObject.IsInstanceValid(e)) e.TonemapExposure = 1.35f * value; } }

    public static void Apply(Viewport vp, Level level)
    {
        Quality = level;
        if (ShotMode)
        {
            vp.UseTaa = false; vp.Msaa3D = Viewport.Msaa.Disabled; vp.ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Fxaa;
            vp.Scaling3DMode = Viewport.Scaling3DModeEnum.Bilinear; vp.Scaling3DScale = 1f;
            return;
        }
        vp.Msaa3D = Viewport.Msaa.Disabled;
        vp.ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Disabled;
        vp.Scaling3DMode = Viewport.Scaling3DModeEnum.Fsr2;
        vp.FsrSharpness = 0.35f;
        vp.Scaling3DScale = level switch { Level.High => 0.77f, Level.Medium => 0.67f, _ => 0.5f };
        vp.MeshLodThreshold = level == Level.High ? 1f : 2f;
    }

    /// <summary>The one look for the inside of the ship. Cinematics start from this too.</summary>
    public static Godot.Environment Interior()
    {
        var e = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = Colors.Black,
            AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.50f, 0.45f, 0.40f), AmbientLightEnergy = 0.05f,
            ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled,
            TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.35f * _bright,
            GlowEnabled = true, GlowIntensity = 0.55f, GlowBloom = 0.04f, GlowHdrThreshold = 1.1f, GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Screen,
            SsaoEnabled = true, SsaoRadius = 0.9f, SsaoIntensity = 2.6f, SsaoPower = 1.6f, SsaoLightAffect = 0.25f,
            SsilEnabled = Quality != Level.Low, SsilRadius = 3.5f, SsilIntensity = 1.1f,
            SsrEnabled = true, SsrMaxSteps = 48, SsrFadeIn = 0.1f, SsrFadeOut = 2f, SsrDepthTolerance = 0.3f,
            VolumetricFogEnabled = Quality != Level.Low, VolumetricFogDensity = 0.022f, VolumetricFogAlbedo = new Color(0.9f, 0.82f, 0.72f),
            VolumetricFogLength = 26f, VolumetricFogAnisotropy = 0.35f, VolumetricFogAmbientInject = 0.0f, VolumetricFogSkyAffect = 0f,
            AdjustmentEnabled = true, AdjustmentContrast = 1.06f, AdjustmentSaturation = 1.02f,
        };
        _made.RemoveAll(w => !w.TryGetTarget(out _)); _made.Add(new(e)); return e;
    }
}

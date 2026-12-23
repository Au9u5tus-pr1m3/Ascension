using Godot;

namespace Ascension;

/// <summary>
/// The light of the jump on the glass bridge: a steady glow from ahead, and slow swells of light that pass from bow to stern
/// outside the glass, so the shadows of the frames sweep over the deck. Never faster than about one a second: it must not flicker.
/// </summary>
public partial class JumpGlow : Node3D
{
    SpotLight3D _ahead = null!; readonly OmniLight3D[] _pass = new OmniLight3D[3]; float _t, _level;
    public override void _Ready()
    {
        _ahead = new SpotLight3D { Position = new Vector3(0, 3.5f, -62), RotationDegrees = new Vector3(-3, 180, 0), SpotRange = 60, SpotAngle = 32, SpotAttenuation = 0.4f, ShadowEnabled = true, LightEnergy = 0, LightVolumetricFogEnergy = 0.4f, LightSize = 0.4f, Visible = false }; AddChild(_ahead);
        for (int i = 0; i < 3; i++) AddChild(_pass[i] = new OmniLight3D { OmniRange = 26, OmniAttenuation = 0.9f, ShadowEnabled = i == 0, LightEnergy = 0, LightVolumetricFogEnergy = 0.2f, Visible = false });
    }
    public override void _Process(double delta)
    {
        if (SpaceView.I is not { } v) return; float d = (float)delta, want = v.Now == SpaceView.Mode.Crossing ? v.InJump : 0; _level = Mathf.Lerp(_level, want, 1 - Mathf.Exp(-d * (want > _level ? 3f : 7f))); bool on = _level > 0.004f;
        if (_ahead.Visible != on) { _ahead.Visible = on; foreach (var p in _pass) p.Visible = on; } if (!on) return; _t += d; var c = v.JumpLight;
        _ahead.LightColor = c.Lerp(Colors.White, 0.25f); _ahead.LightEnergy = 9f * _level * (1 + 0.10f * Mathf.Sin(_t * 1.7f) + 0.06f * Mathf.Sin(_t * 2.9f));
        for (int i = 0; i < 3; i++)
        {
            float k = Mathf.PosMod(_t / 2.7f + i / 3f, 1), side = i == 1 ? -1 : 1, near = Mathf.Sin(k * Mathf.Pi); _pass[i].Position = new Vector3(side * (10.5f - i), i == 2 ? 9f : 4.5f, Mathf.Lerp(-56, 10, k)); _pass[i].LightColor = c; _pass[i].LightEnergy = 6.5f * _level * near * near;
        }
    }
}

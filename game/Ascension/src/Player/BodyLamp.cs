using Godot;

namespace Ascension;

/// <summary>
/// The soft lamp in Noah's chest plate. It is why machinery near him is readable while the rest of the
/// ship stays dark. Follows the eye a little late, so shadows slide as he turns.
/// </summary>
public partial class BodyLamp : Node3D
{
    public float Level = 1f;
    /// <summary>Where it shines from when that is not the eye it hangs on: his own chest, while the camera is behind him.</summary>
    public Transform3D? At;
    SpotLight3D _key = null!; OmniLight3D _near = null!, _self = null!; const uint Him = NoahBody.Seen | BowMirror.Seen; Quaternion _q = Quaternion.Identity;

    public override void _Ready()
    {
        TopLevel = true;
        // what is near him throws its shadow a long way, and every step of the shadow map is thrown with it: so the lamp opens no wider than he sees, and the edge is a soft one
        _key = new SpotLight3D { SpotRange = 9f, SpotAngle = 64, SpotAngleAttenuation = 0.58f, SpotAttenuation = 0.9f, LightColor = new Color("#ffeeda"), LightEnergy = 1.5f, ShadowEnabled = true, LightSize = 0, ShadowBlur = 3.2f, ShadowBias = 0.03f, ShadowNormalBias = 1.6f, LightSpecular = 0.7f, LightVolumetricFogEnergy = 0f };
        _near = new OmniLight3D { OmniRange = 3.2f, OmniAttenuation = 1.3f, LightColor = new Color("#ffe6cc"), LightEnergy = 0.18f, LightSpecular = 0.2f, LightVolumetricFogEnergy = 0f };
        // his own skin is an arm's length from the lamp and would burn out white: the lamp passes him by, and a faint light of its own shows him his hands
        _key.LightCullMask = _near.LightCullMask = 0xFFFFF & ~Him; _key.ShadowCasterMask = 0xFFFFF & ~NoahBody.Seen; _self = new OmniLight3D { OmniRange = 2.2f, OmniAttenuation = 1.0f, LightColor = new Color("#ffe9d6"), LightEnergy = 0.06f, LightSpecular = 0.4f, LightSize = 0.15f, LightVolumetricFogEnergy = 0f, LightCullMask = Him };
        AddChild(_key); AddChild(_near); AddChild(_self);
    }

    public override void _Process(double delta)
    {
        if (GetParent() is not Node3D eye) return; var from = At ?? eye.GlobalTransform;
        var want = from.Basis.Orthonormalized().GetRotationQuaternion(); _q = _q == Quaternion.Identity ? want : _q.Normalized().Slerp(want.Normalized(), 1 - Mathf.Exp(-(float)delta * 7f)).Normalized();
        var b = new Basis(_q); GlobalTransform = new Transform3D(b, from.Origin + b * new Vector3(0.22f, 0.34f, 0.12f));
        _key.LightEnergy = 1.5f * Level; _near.LightEnergy = 0.18f * Level; _self.LightEnergy = 0.06f * Mathf.Min(1, Level);
    }
}

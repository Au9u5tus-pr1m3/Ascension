using Ascension.Core.Land;
using Godot;

namespace Ascension;

/// <summary>The lamp on his helmet. It comes on by itself as the light goes, and shows him the ground he is about to walk on.</summary>
public partial class LandTorch : Node3D
{
    public LandVisit Visit = null!; SpotLight3D _l = null!; float _k; Quaternion _q = Quaternion.Identity; const uint Him = NoahBody.Seen | BowMirror.Seen;
    public override void _Ready()
    {
        TopLevel = true; PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        _l = new SpotLight3D { LightColor = new Color("#ffe3c4"), LightEnergy = 0, SpotRange = 30, SpotAngle = 33, SpotAngleAttenuation = 0.75f, SpotAttenuation = 0.5f, LightSpecular = 0.8f, LightSize = 0.05f, ShadowEnabled = true, ShadowBias = 0.04f, ShadowNormalBias = 1.0f, LightVolumetricFogEnergy = 0, Visible = false }; _l.LightCullMask = _l.ShadowCasterMask = 0xFFFFF & ~Him; AddChild(_l);
    }
    public override void _Process(double delta)
    {
        if (Noah.I is not { } n || Visit.World is not { } w) return; float d = (float)delta; bool on = !Visit.Craft.Aboard(n.GlobalPosition) && !Visit.Falling; _k = Mathf.MoveToward(_k, on ? Relief.Ease(0.12f, 0.75f, w.Gloom) : 0, d * 0.5f); _l.Visible = _k > 0.01f; if (!_l.Visible) { _q = Quaternion.Identity; return; }
        var from = n.Lamp.At ?? n.Eye.GlobalTransform; var want = from.Basis.Orthonormalized().GetRotationQuaternion().Normalized(); _q = _q == Quaternion.Identity ? want : _q.Slerp(want, 1 - Mathf.Exp(-d * 11)).Normalized(); var b = new Basis(_q); GlobalTransform = new Transform3D(b * new Basis(Vector3.Right, -0.06f), from.Origin + b * new Vector3(-0.09f, 0.13f, -0.05f));
        _l.LightEnergy = _k * (w.Burning ? 2.6f : w.Airless ? 0.8f : 1.2f) * (1 - 0.70f * Mathf.Min(1, Visit.Stooped * 1.4f));
    }
}

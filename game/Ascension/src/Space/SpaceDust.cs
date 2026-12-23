using Godot;

namespace Ascension;

/// <summary>Fine dust near the hull. It is the only thing that shows the ship is moving, so its speed follows the engines.</summary>
public partial class SpaceDust : Node3D
{
    const int Count = 5600;
    MultiMeshInstance3D _mm = null!; ShaderMaterial _mat = null!; double _travel; float _speed = 2.2f, _shown = 1;

    public override void _Ready()
    {
        _mat = new ShaderMaterial { Shader = Keep.Load<Shader>("res://shaders/space/dust.gdshader"), RenderPriority = -60 };
        var mesh = new QuadMesh { Size = Vector2.One, Material = _mat };
        var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true, Mesh = mesh, InstanceCount = Count };
        var r = new RandomNumberGenerator { Seed = 4401 };
        for (int i = 0; i < Count; i++)
        {
            mm.SetInstanceTransform(i, Transform3D.Identity);
            mm.SetInstanceCustomData(i, new Color(r.Randf(), r.Randf(), r.Randf(), r.Randf()));
        }
        _mm = new MultiMeshInstance3D { Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new Aabb(-Vector3.One * 5000, Vector3.One * 10000), GIMode = GeometryInstance3D.GIModeEnum.Disabled, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
        AddChild(_mm);
    }

    public void Drive(float d, float thrust, float brake, Vector3 toStar, SpaceView.Mode mode, float cross)
    {
        if (_mm == null) return;
        float want = mode == SpaceView.Mode.FarSystem ? 1.4f : 2.2f + 26f * thrust + 95f * thrust * thrust * thrust + 26f * brake;
        _speed = Mathf.Lerp(_speed, want, 1 - Mathf.Exp(-d * 0.8f)); _travel = (_travel + _speed * d) % 360000.0;
        float at = cross * SpaceView.CrossSeconds, show = mode == SpaceView.Mode.Crossing ? Mathf.Clamp((SpaceView.LipAt - 1 - at) / 3, 0, 1) + Mathf.Clamp((at - SpaceView.OutAt - 1) / 5, 0, 1) : 1; _shown = show;
        _mm.Visible = _shown > 0.01f;
        _mat.SetShaderParameter(Nm.Of("travel"), (float)(_travel % 130.0)); _mat.SetShaderParameter(Nm.Of("speed"), _speed); _mat.SetShaderParameter(Nm.Of("to_star"), toStar);
        _mat.SetShaderParameter(Nm.Of("gain"), _shown); _mat.SetShaderParameter(Nm.Of("tint"), mode == SpaceView.Mode.FarSystem || (mode == SpaceView.Mode.Crossing && cross > 0.5f) ? new Vector3(1f, 0.78f, 0.56f) : new Vector3(0.80f, 0.90f, 1f));
    }
}

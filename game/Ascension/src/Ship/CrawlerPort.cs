using Godot;

namespace Ascension;

/// <summary>
/// A small round burrow in a wall, a ceiling or the side of a machine, where the crawlers come from and go to. Never through a door.
/// +Y is out of the wall and the robot leaves towards -Z. The lid (mv_lid) is hinged on the +Z side. CrawlerLife works it.
/// </summary>
public partial class CrawlerPort : Node3D
{
    /// <summary>How far the lid should stand open: 0 shut, about 0.15 a crack to look through, 1 right up.</summary>
    public float Want;
    public float Open { get; private set; }
    /// <summary>The stop it is in, so that it is not heard through a wall.</summary>
    public string Room = "";
    public const float Most = 102;      // degrees, as in art/ext_crawl_fit.py
    public bool Shut => Open <= 0.0005f && Want <= 0; public bool Up => Open > 0.995f;
    Node3D? _lid; MeshInstance3D? _ring, _sign; float _v, _glow = 0.2f, _t, _lit = -1; bool _moving;

    public override void _Ready()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; const string path = "res://assets/models/props/crawler_port.glb"; if (!ResourceLoader.Exists(path) || Keep.Load<PackedScene>(path) is not { } p) return;
        var m = p.Instantiate<Node3D>(); AddChild(m); Mats.Dress(m); _lid = m.FindChild("mv_lid", true, false) as Node3D; _ring = m.FindChild("glow_ring", true, false) as MeshInstance3D; _sign = m.FindChild("glow_sign", true, false) as MeshInstance3D; _t = GD.Randf() * 9;
    }

    /// <summary>Shut at once, when nobody can see it.</summary>
    public void Close() { Want = Open = _v = 0; _moving = false; if (_lid != null) _lid.Rotation = Vector3.Zero; }
    public void Tick(float dt)
    {
        _t += dt; float left = Want - Open; if (Mathf.Abs(left) > 0.0004f)
        {
            // a heavy little lid on a motor: it starts gently, and settles
            float most = Mathf.Min(0.95f, Mathf.Sqrt(2 * 1.5f * Mathf.Abs(left)) + 0.01f); _v = Mathf.MoveToward(_v, Mathf.Sign(left) * most, dt * 2.6f); float to = Open + _v * dt; if ((Want - to) * left <= 0) { to = Want; _v = 0; } to = Mathf.Clamp(to, 0, 1);
            if (!_moving) { _moving = true; if (Open < 0.02f) Say("port_open", -21); } if (to <= 0.001f && Open > 0.001f) Say("port_shut", -19); Open = to;
        }
        else { Open = Want; _v = 0; _moving = false; }
        if (_lid != null) _lid.Rotation = new Vector3(Mathf.DegToRad(Most * Open), 0, 0);
        _glow = Mathf.Lerp(_glow, Open > 0.01f || Want > 0 ? 1.15f : 0.22f, 1 - Mathf.Exp(-dt * 4)); float g = _glow * (Want > 0 && Open < 0.99f ? 0.8f + 0.2f * Mathf.Sin(_t * 7) : 1); if (Mathf.Abs(g - _lit) > 0.02f) { _lit = g; _sign?.SetInstanceShaderParameter(Nm.Of("level"), g); _ring?.SetInstanceShaderParameter(Nm.Of("level"), 0.3f + g); }
    }
    void Say(string cue, float db) { if (Sfx.I != null && Hearing.Of(Room) > 0.5f) Sfx.I.At(cue, this, db, 0.97f + GD.Randf() * 0.06f, 5); }
}

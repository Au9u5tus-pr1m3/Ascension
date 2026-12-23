using Godot;

namespace Ascension;

/// <summary>
/// Anything that takes over the camera for a while: a job, the observatory, the lab, the helm.
/// Noah's eyes glide to the station's view, the work happens, then they glide back. E always leaves; Escape is only ever the menu.
/// </summary>
public partial class Station : Node3D
{
    public bool Active { get; private set; }
    /// <summary>Camera place in world space.</summary>
    public Transform3D ViewAt;
    public float ViewFov = 55;
    public event Action? Closed;
    protected Camera3D Cam = null!;
    Transform3D _from; float _fromFov; float _t; bool _leaving; protected float Seconds = 0.9f;
    /// <summary>Where the eyes go back to when this closes. Left empty, they go back to Noah standing.</summary>
    public Func<(Transform3D at, float fov)>? Back;
    /// <summary>Set while another station has borrowed the camera from this one.</summary>
    public bool Suspended;
    protected bool Leaving => _leaving;
    Vector3 _step;
    /// <summary>Extra sway or lean the station adds to its camera.</summary>
    protected Vector3 Lean;
    /// <summary>Stop E from leaving (for story beats).</summary>
    protected bool Locked;

    public void Open(Transform3D view, float fov = 55, float seconds = 0.9f)
    {
        if (Active) return;
        ViewAt = view; ViewFov = fov; Seconds = seconds; Active = true; _leaving = false; _t = 0;
        var n = Noah.I; _from = n.Eye.GlobalTransform; _fromFov = n.Eye.Fov; Cam = n.Eye; n.Take(this);
        Input.MouseMode = Input.MouseModeEnum.Confined; Hud.I.NoPrompt(); Hud.I.ShowDot = false;
        Opened();
    }

    public void Close() { if (!Active || _leaving) return; _leaving = true; _t = 0; Closing(); }

    /// <summary>The view has started to move in. Set the station up here.</summary>
    protected virtual void Opened() { }
    /// <summary>The player has asked to leave, or the work is done.</summary>
    protected virtual void Closing() { }
    /// <summary>Runs each frame while the station is open and the camera has settled.</summary>
    protected virtual void Work(float delta) { }

    public override void _Process(double delta)
    {
        if (!Active || Suspended) return;
        float d = (float)delta; _t = Mathf.Min(1, _t + d / Seconds);
        float k = _t * _t * (3 - 2 * _t);
        var (home, homeFov) = Back?.Invoke() ?? (Noah.I.EyeHome, Noah.I.BaseFov);
        var view = ViewAt with { Origin = ViewAt.Origin + ViewAt.Basis * Lean };
        _step = _step.Lerp(!_leaving && _t >= 1 && NoahBody.I is { } him ? him.StepIn(view) : Vector3.Zero, 1 - Mathf.Exp(-d * 4.5f)); view.Origin += _step;      // he steps in to what is out of his reach, along the line to it, so it stays under the pointer
        if (!_leaving) { Cam.GlobalTransform = _from.InterpolateWith(view, k); Cam.Fov = Mathf.Lerp(_fromFov, ViewFov, k); }
        else { Cam.GlobalTransform = view.InterpolateWith(home, k); Cam.Fov = Mathf.Lerp(ViewFov, homeFov, k); }
        if (_leaving && _t >= 1) { Active = false; Noah.I.Give(this); Input.MouseMode = Input.MouseModeEnum.Captured; Hud.I.ShowDot = true; Closed?.Invoke(); return; }
        if (!_leaving && _t >= 1) { if (!Locked && Input.IsActionJustPressed("leave")) { Close(); return; } Work(d); }
    }

    /// <summary>Where the pointer meets a plane, for turning and dragging things by hand.</summary>
    protected Vector3? PointerOn(Plane plane)
    {
        var m = GetViewport().GetMousePosition(); var o = Cam.ProjectRayOrigin(m); return plane.IntersectsRay(o, Cam.ProjectRayNormal(m));
    }
    /// <summary>Stick and arrow keys, for playing without a mouse.</summary>
    protected static Vector2 Stick => Input.GetVector("left", "right", "fwd", "back") + Input.GetVector("look_left", "look_right", "look_up", "look_down");
}

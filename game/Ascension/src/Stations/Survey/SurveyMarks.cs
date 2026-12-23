using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>
/// The survey as seen from the bridge: the same world through the glass, with small rings where a craft could land and a word where a crew is.
/// Nothing can be pressed. It is there so that the world outside and the world on the table are one.
/// </summary>
public partial class SurveyMarks : CanvasLayer
{
    MarksSheet _s = null!;
    public override void _Ready() { Layer = 6; _s = new MarksSheet(); AddChild(_s); }
    public override void _Process(double delta)
    {
        bool on = SurveyDirector.I is { Begun: true, Finished: false } && Ark.I?.Here is "glass_bridge" or "approach" && Game.I.Stage == Ascension.Core.Stage.Survey && SpaceView.I is { Travelling: false } && Outside.I is not { On: true } && !GetTree().Paused; _s.On = on; Visible = _s.Strength > 0.01f || on;
    }
}
public sealed partial class MarksSheet : Instrument
{
    public bool On; public float Strength { get; private set; }
    protected override void Think(float d) { Strength = Mathf.MoveToward(Strength, On ? 1 : 0, d * 1.5f); Live = false; }
    protected override void Paint()
    {
        if (Strength <= 0.01f || SurveyDirector.I is not { Begun: true } dir || SpaceView.I is not { } sky || GetViewport().GetCamera3D() is not { } cam) return; var r = dir.R; if (sky.World != r.S.World) return;
        foreach (var s in r.Here.Sites)
        {
            var stage = r.StageOf(s); if (stage == Found.Hidden || sky.SurfacePoint((float)s.Lat, (float)s.Lon) is not { } at || cam.IsPositionBehind(at)) continue; var p = cam.UnprojectPosition(at); if (p.X < 0 || p.Y < 0 || p.X > Size.X || p.Y > Size.Y || InTheWay(cam, at)) continue; var team = r.TeamAt(s.Id); bool call = team is { Phase: TeamPhase.Calling or TeamPhase.Deciding }; Alpha = Strength * (call ? 0.95f : team != null ? 0.75f : 0.42f); float k = stage == Found.Landing ? 11 : 6; var c = call ? Alert : Amber;
            if (stage == Found.Landing) Ring(p, k, c, 1.5f); else Dot(p, 2.4f, c); if (team == null) continue; Dot(p, 3.2f, c); if (call) Ring(p, k + 8 + 14 * Mathf.PosMod(Now * 0.8f, 1), Alert with { A = 1 - Mathf.PosMod(Now * 0.8f, 1) }, 1.5f); Text(p + new Vector2(k + 9, 6), call ? "calling" : team.Phase switch { TeamPhase.Descending => "going down", TeamPhase.Climbing => "coming up", _ => r.SiteName(s.Id).ToLowerInvariant() }, Hud.Sans, 18, call ? Alert : Pale);
        }
        Alpha = 1;
    }
    /// <summary>Is the frame of the bridge, or anything else of the ship, in the way?</summary>
    static bool InTheWay(Camera3D cam, Vector3 at) { var w = cam.GetWorld3D().DirectSpaceState; var from = cam.GlobalPosition; var q = PhysicsRayQueryParameters3D.Create(from, from + (at - from).Normalized() * 40f); return w.IntersectRay(q).Count > 0; }
}

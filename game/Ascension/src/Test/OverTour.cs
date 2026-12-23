using Godot;

namespace Ascension;

/// <summary>
/// Stands him at every spot of the ship that has a use or lies on a path, puts the camera over his shoulder (key C), turns it all the way round, up and down,
/// and checks that it is never in a wall and never in his head, and that C brings his own eyes back:
///   -- --scene scenes/ark.tscn --stage Free --over all        (or a list of places: --over cabin,hangar)      pictures with --overshots 1
/// </summary>
public partial class OverTour : Node
{
    static Noah N => Noah.I; readonly SphereShape3D _ball = new() { Radius = 0.06f };
    async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    async Task Wait(double s) { double t = 0; while (t < s) { await Frame(); t += GetProcessDeltaTime(); } }
    async Task<bool> Until(Func<bool> f, double most) { double t = 0; while (!f()) { await Frame(); t += GetProcessDeltaTime(); if (t > most) return false; } return true; }
    bool InWall(Vector3 at) { var q = new PhysicsShapeQueryParameters3D { Shape = _ball, Transform = new Transform3D(Basis.Identity, at), CollisionMask = 1, Exclude = [N.GetRid()] }; return N.GetWorld3D().DirectSpaceState.IntersectShape(q, 1).Count > 0; }
    public override async void _Ready()
    {
        try
        {
            await Until(() => N.HasControl && Ark.I!.Here != "", 60); await Wait(2); var ark = Ark.I!; var want = Shot.I.Arg("over"); int spots = 0, looks = 0, bad = 0, close = 0; float least = 9;
            foreach (var place in ark.Places.Keys.Where(k => want is "all" or "1" || want.Split(',').Contains(k)).ToList())
            {
                var m = ark.Places[place]; var list = new List<(string, Vector3, float)>(); foreach (var k in m.Markers.Values.Where(k => k.Name.StartsWith("use_"))) { var g = m.GlobalTransform * k.At; list.Add((k.Name, g.Origin, g.Basis.GetEuler().Y)); }
                if (m.Mark("path") is { } p && p.Props.TryGetValue("pts", out var pts)) { int i = 0; foreach (var q in pts.EnumerateArray()) list.Add(($"path_{i++}", m.GlobalTransform * new Vector3((float)q[0].GetDouble(), 0, (float)q[1].GetDouble()), 0)); }
                float narrow = 9; int here = 0; foreach (var (name, at, yaw) in list)
                {
                    N.Behind = true; N.Place(at + Vector3.Up * 0.02f, Mathf.RadToDeg(yaw)); await Wait(0.9); if (new Vector2(N.GlobalPosition.X - at.X, N.GlobalPosition.Z - at.Z).Length() > 0.8f || N.GlobalPosition.Y < at.Y - 4.5f || N.GlobalPosition.Y > at.Y + 1.5f) { Shot.I.Log($"over {place} {name}: he does not stay there ({N.GlobalPosition:0.0} instead of {at:0.0}), left out"); continue; } spots++;
                    for (int i = 0; i < 6; i++) foreach (float pitch in new[] { -0.6f, 0f, 0.35f })
                    {
                        N.Look = new Vector2(yaw + i * Mathf.Pi / 3, pitch); await Wait(0.42); looks++; var e = N.Eye.GlobalPosition; float d = e.DistanceTo(N.Body.Head.Origin); narrow = Mathf.Min(narrow, d); if (d < 0.55f) close++;
                        if (InWall(e)) { bad++; if (bad < 40) Shot.I.Log($"PROBLEM over {place} {name}: the camera is in something at {e:0.00}, looking {i * 60} up {pitch}"); } if (N.Body.Visible && N.Body.Veil < 0.5f && d < 0.5f) { bad++; Shot.I.Log($"PROBLEM over {place} {name}: {d:0.00} m from his head and he is drawn"); }
                    }
                    if (Shot.I.Arg("overshots") != "" && here++ < 3) { N.Look = new Vector2(yaw + 0.5f, -0.12f); await Wait(0.9); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); Shot.I.Grab($"res://captures/over_{place}_{here}.jpg"); }
                    N.Behind = false; await Wait(0.7); if (N.Eye.GlobalPosition.DistanceTo(N.EyeHome.Origin) > 0.03f || N.Eye.GlobalPosition.DistanceTo(N.GlobalPosition + new Vector3(0, NoahBody.EyeHeight, 0)) > 0.25f) { bad++; Shot.I.Log($"PROBLEM over {place} {name}: C does not bring his own eyes back"); }
                }
                least = Mathf.Min(least, narrow); if (list.Count > 0) Shot.I.Log($"over {place}: {list.Count} spots, nearest the camera came to his head {narrow:0.00} m");
            }
            if ((want is "all" or "1" || want.Split(',').Contains("lift")) && Approach.I is { } lift)      // up and down in the lift, with the camera going round him all the while
            {
                N.Behind = true; N.Place(lift.GlobalPosition + new Vector3(-0.30f, 0.02f, 3.0f), 90); await Wait(1.5); int frames = 0, inside = 0, gone = 0; float nearest = 9; double shot = 0;
                foreach (bool up in new[] { true, false })
                {
                    var ride = lift.RideTo(up); double t = 0; while (!ride.IsCompleted)
                    {
                        await Frame(); float dt = (float)GetProcessDeltaTime(); t += dt; N.Look = new Vector2(N.Look.X + dt * 0.9f, 0.25f * Mathf.Sin((float)t * 1.3f)); var e = N.Eye.GlobalPosition; float d = e.DistanceTo(N.Body.Head.Origin); frames++; nearest = Mathf.Min(nearest, d); if (N.Body.Unseen) gone++;
                        if (InWall(e)) { inside++; bad++; if (inside < 4) Shot.I.Log($"PROBLEM over lift: {t:0.0} s into the ride {(up ? "up" : "down")} the camera is in something at {e:0.00}, {d:0.00} m from his head"); }
                        if (Shot.I.Arg("overshots") != "" && (shot += dt) > 1.3) { shot = 0; await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); Shot.I.Grab($"res://captures/over_lift_{frames}.jpg"); }
                    }
                    await Wait(0.8);
                }
                N.Behind = false; await Wait(0.7); Shot.I.Log($"over lift: {frames} frames, camera in a wall {inside} times, he is faded out {gone} times, nearest {nearest:0.00} m");
            }
            Shot.I.Log($"OVER DONE, {spots} spots, {looks} looks, {bad} problems, {close} times so close that he is not drawn, nearest {least:0.00} m");
        }
        catch (ObjectDisposedException) { return; }
        Shot.I.SaveLog("res://captures/live.png"); Shot.I.SaveLog("res://captures/play.png"); GetTree().Quit();
    }
}

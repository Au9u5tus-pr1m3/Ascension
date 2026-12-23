using Godot;

namespace Ascension;

/// <summary>
/// The robots that work outside, and those in the Stacks, from where he stands: --scene scenes/ark.tscn --stage Free --outtour 1 [--stands bridge,chair,lab,gallery_s,gallery_p,stacks_s,core_s2] [--shots 6] [--every 2].
/// He looks at one of them and stays so: captures/out_PLACE_0.jpg and on are what he sees while it works, a picture every two seconds, and out_PLACE_near.jpg is the last moment through a long lens. In the Stacks also
/// out_PLACE_bare.jpg, the same without the haze on it. The log says where in the picture each one is, how far off, and what it does. Without a picture it only writes the log.
/// </summary>
public partial class OutTour : Node
{
    async Task Frame() { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (!IsInsideTree()) throw new OperationCanceledException(); }
    async Task Wait(double s) { while (s > 0) { await Frame(); s -= GetProcessDeltaTime(); } }
    static readonly (string Name, string Place, Vector3 At, float Yaw)[] Stands = { ("bridge", "glass_bridge", new(0, 0.02f, -14), 0), ("chair", "glass_bridge", new(0, 0.02f, -20), 0), ("lab", "lab_windows", new(-4.6f, 0.02f, 8), 90), ("gallery_s", "gallery_s", new(0.6f, 0.02f, 5.4f), 180), ("gallery_p", "gallery_p", new(-0.6f, 0.02f, 5.4f), 180), ("stacks_s", "stacks_s", new(0, 0.02f, 8), 180), ("core_s2", "core_s2", new(0, 0.02f, 4), 180) };
    static string F(Vector3 v) => FormattableString.Invariant($"{v.X:0.000},{v.Y:0.000},{v.Z:0.000}");
    async Task Shoot(string name) { if (DisplayServer.GetName() == "headless") return; await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); Shot.I.Grab($"res://captures/out_{name}.jpg"); }
    public override async void _Ready()
    {
        try
        {
            ulong t0 = Time.GetTicksMsec(); while (!(Noah.I != null && Ark.I is { } a && a.Here != "" && CrawlersOut.I != null && Noah.I.HasControl) && Time.GetTicksMsec() - t0 < 90000) await Frame(); await Wait(2); Say.I.Clear(); Hud.I.Visible = false; var n = Noah.I!; n.CanMove = false; int shots = (int)Shot.F(Shot.I.Arg("shots", "6")); double every = Shot.F(Shot.I.Arg("every", "2"));
            var lens = new Camera3D { Near = 0.03f, Far = 120000, Fov = 11 }; AddChild(lens); string only = Shot.I.Arg("stands");
            foreach (var (name, place, at, yaw) in Stands)
            {
                if (only != "" && !only.Split(',').Contains(name)) continue; var m = Ark.I!.Places[place]; bool hall = m.Id is "stack_walk" or "core_bridge";
                if (GlassBridge.I?.Helm.Active == true) { GlassBridge.I.Helm.Rise(); await Wait(12); } n.Place(m.GlobalTransform * at, Mathf.RadToDeg(m.GlobalRotation.Y) + yaw); if (name == "chair") { await Wait(1); GlassBridge.I!.Helm.SitNow(); }
                await Wait(4); Crawler[] All() => hall ? CrawlerLife.I!.All.Where(c => c.Room == place && c.Visible).ToArray() : CrawlersOut.I!.All.ToArray();
                Vector3 Eye() => GetViewport().GetCamera3D().GlobalPosition; bool busy = GlassBridge.I!.Helm.Active; var b = All().OrderBy(c => hall ? Mathf.Abs(c.Spot.DistanceTo(Eye()) - 6) : busy ? c.Spot.Z : c.Now == Crawler.Mode.Walk ? 0 : 1).FirstOrDefault(); if (b == null) { Shot.I.Log($"PROBLEM: nobody to see at {name}"); continue; }
                void Look() { var to = (b.Spot + b.Upward * 0.12f - Eye()).Normalized(); if (busy) GlassBridge.I.Helm.LookTo(b.Spot, 0.8f); else n.Look = new Vector2(Mathf.Atan2(-to.X, -to.Z), Mathf.Asin(to.Y)); } Look(); await Wait(busy ? 1.6 : 1.2); if (!busy) Look();
                for (int i = 0; i < shots; i++)
                {
                    await Wait(i == 0 ? 0.6 : every); var cam = GetViewport().GetCamera3D(); foreach (var c in All()) { var p = cam.UnprojectPosition(c.Spot + c.Upward * 0.1f); float d = c.Spot.DistanceTo(cam.GlobalPosition); if (d > 32) continue; Shot.I.Log($"[out] {name} {i}{(c == b ? " *" : "")}: {c.Now} {d:0.0} m off, {Mathf.RadToDeg(0.55f / d):0.0} degrees wide, at {(cam.IsPositionBehind(c.Spot) ? "behind" : $"{p.X:0},{p.Y:0}")}, pace {c.Speed:0.00}"); if (!hall) Shot.I.Log($"[feet] {name} {F(c.Spot)} {F(c.Upward)} " + string.Join(" ", c.Feet.Where(f => f.Down).Select(f => F(f.At)))); }
                    await Shoot($"{name}_{i}");
                }
                if (hall) { foreach (var c in All()) c.Haze(false); await Wait(0.5); await Shoot(name + "_bare"); foreach (var c in All()) c.Haze(true); }
                var was = GetViewport().GetCamera3D(); lens.GlobalPosition = was.GlobalPosition; lens.LookAt(b.Spot + b.Upward * 0.12f); lens.MakeCurrent(); await Wait(0.6); await Shoot(name + "_near"); was.MakeCurrent(); await Wait(0.2);
            }
        }
        catch (OperationCanceledException) { return; }
        catch (Exception e) { Shot.I.Log("PROBLEM " + e); }
        Shot.I.SaveLog("res://captures/views.png"); Shot.I.Log("TOUR DONE"); GetTree().Quit();
    }
}

using Godot;

namespace Ascension;

/// <summary>
/// The robots that work outside, from where he can see them: --scene scenes/ark.tscn --stage Free --outtour 1 [--stands bridge,chair,lab,gallery_s,gallery_p] [--shots 3].
/// captures/out_PLACE_n.jpg is what he sees when he looks at one, out_PLACE_n_near.jpg the same through a long lens. The log says how far off each is, how large, and what it does. Without a picture it only writes the log.
/// </summary>
public partial class OutTour : Node
{
    async Task Frame() { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (!IsInsideTree()) throw new OperationCanceledException(); }
    async Task Wait(double s) { while (s > 0) { await Frame(); s -= GetProcessDeltaTime(); } }
    static readonly (string Name, string Place, Vector3 At, float Yaw)[] Stands = { ("bridge", "glass_bridge", new(0, 0.02f, -11), 0), ("chair", "glass_bridge", new(0, 0.02f, -20), 0), ("lab", "lab_windows", new(-5.6f, 0.02f, 8), 90), ("gallery_s", "gallery_s", new(0.6f, 0.02f, 5.6f), 180), ("gallery_p", "gallery_p", new(-0.6f, 0.02f, 5.6f), 180) };
    public override async void _Ready()
    {
        try
        {
            ulong t0 = Time.GetTicksMsec(); while (!(Noah.I != null && Ark.I is { } a && a.Here != "" && CrawlersOut.I != null && Noah.I.HasControl) && Time.GetTicksMsec() - t0 < 90000) await Frame(); await Wait(2); Say.I.Clear(); Hud.I.Visible = false; var n = Noah.I!; n.CanMove = false; bool blind = DisplayServer.GetName() == "headless"; int shots = (int)Shot.F(Shot.I.Arg("shots", "3"));
            var lens = new Camera3D { Near = 0.03f, Far = 120000, Fov = 11 }; AddChild(lens); string only = Shot.I.Arg("stands");
            foreach (var (name, place, at, yaw) in Stands)
            {
                if (only != "" && !only.Split(',').Contains(name)) continue; var m = Ark.I!.Places[place]; if (GlassBridge.I?.Helm.Active == true) { GlassBridge.I.Helm.Rise(); await Wait(12); }
                if (name == "chair") { n.Place(m.GlobalTransform * at, 0); await Wait(1); GlassBridge.I!.Helm.SitNow(); GlassBridge.I.Helm.LookFree(); } else n.Place(m.GlobalTransform * at, Mathf.RadToDeg(m.GlobalRotation.Y) + yaw);
                await Wait(3);
                for (int i = 0; i < shots; i++)
                {
                    var all = CrawlersOut.I!.All.ToArray(); if (all.Length == 0) { Shot.I.Log($"PROBLEM: nobody outside at {name}"); break; } var eye = GetViewport().GetCamera3D().GlobalPosition; foreach (var c in all) { float d = c.Spot.DistanceTo(eye); Shot.I.Log($"[out] {name}: {c.Now} at {c.Spot:0.0}, {d:0.0} m off, {Mathf.RadToDeg(0.55f / d):0.0} degrees wide, pace {c.Speed:0.00}, up {c.Upward:0.00}"); string F(Vector3 v) => FormattableString.Invariant($"{v.X:0.000},{v.Y:0.000},{v.Z:0.000}"); Shot.I.Log($"[feet] {name} {F(c.Spot)} {F(c.Upward)} " + string.Join(" ", c.Feet.Where(f => f.Down).Select(f => F(f.At)))); }
                    var b = all[i % all.Length]; var to = (b.Spot + b.Upward * 0.12f - eye).Normalized(); if (!GlassBridge.I!.Helm.Active) n.Look = new Vector2(Mathf.Atan2(-to.X, -to.Z), Mathf.Asin(to.Y)); await Wait(1.2);
                    if (!blind) { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); Shot.I.Grab($"res://captures/out_{name}_{i}.jpg"); var was = GetViewport().GetCamera3D(); lens.GlobalPosition = was.GlobalPosition; lens.LookAt(b.Spot + b.Upward * 0.12f); lens.MakeCurrent(); await Wait(0.4); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); Shot.I.Grab($"res://captures/out_{name}_{i}_near.jpg"); was.MakeCurrent(); }
                    await Wait(3.5);
                }
            }
        }
        catch (OperationCanceledException) { return; }
        catch (Exception e) { Shot.I.Log("PROBLEM " + e); }
        Shot.I.SaveLog("res://captures/views.png"); Shot.I.Log("TOUR DONE"); GetTree().Quit();
    }
}

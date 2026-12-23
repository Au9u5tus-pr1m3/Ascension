using Godot;

namespace Ascension;

/// <summary>
/// His skin in daylight: he stands on the coast and holds a hand out, in the sun and in the storm, seen with the light and against it, then from over his shoulder.
///   -- --scene scenes/test_land.tscn --type living --how foot --ashore 1        pictures ash_sun_*.jpg and ash_storm_*.jpg
/// </summary>
public partial class NoahAshore : Node
{
    static Noah N => Noah.I; bool _out;
    async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    async Task Wait(double s) { double t = 0; while (t < s) { await Frame(); t += GetProcessDeltaTime(); } }
    async Task<bool> Until(Func<bool> f, double most) { double t = 0; while (!f()) { await Frame(); t += GetProcessDeltaTime(); if (t > most) return false; } return true; }
    async Task Take(string name) { await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); Shot.I.Grab($"res://captures/ash_{name}.jpg"); Shot.I.Log($"ashore {name}: storm {LandWorld.I?.Look.Storm:0.00} dark {LandWorld.I?.Look.Dark:0.00} rain {LandWorld.I?.Look.Rain:0.00}, his own lights {NoahBody.Ashore:0.0}, hand there {N.Body.HandThere(true)}"); }
    /// <summary>--ashore pod, with --play 1 --stage Waking: time stands still while his hand is up in the pod, and every lamp that reaches it goes out once: which one makes which light?</summary>
    async Task Pod()
    {
        await Until(() => N.Body.Stance == "pod" && N.Body.HandThere(false), 90); await Wait(double.Parse(Shot.I.Arg("after", "4"), System.Globalization.CultureInfo.InvariantCulture)); Engine.TimeScale = 0; var hand = N.Body.Head.Origin + N.Body.Head.Basis.Z * -0.3f; var all = new List<Light3D>(); void Find(Node n) { if (n is Light3D l && l.IsVisibleInTree() && l.LightEnergy > 0.001f && (l.LightCullMask & NoahBody.Seen) != 0 && (l is DirectionalLight3D || l.GlobalPosition.DistanceTo(hand) < 6)) all.Add(l); foreach (var c in n.GetChildren()) Find(c); } Find(GetTree().Root);
        async Task Still(string name) { for (int i = 0; i < 24; i++) await Frame(); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); Shot.I.Grab($"res://captures/pl_{name}.jpg"); }
        await Still("00_all"); int k = 1; foreach (var l in all) { Shot.I.Log($"[podlight] {k:00} {l.GetPath()} {l.GetType().Name} energy {l.LightEnergy:0.000} shadow {l.ShadowEnabled} from the hand {l.GlobalPosition - hand:0.00} colour {l.LightColor.ToHtml(false)}"); l.Visible = false; await Still($"{k++:00}"); l.Visible = true; }
        Engine.TimeScale = 1; Shot.I.Log("POD DONE"); Shot.I.SaveLog("res://captures/play.png");
    }
    public override void _Process(double delta)
    {
        if (!_out) return; var turn = new Basis(Vector3.Up, N.Look.X); var eye = N.GlobalPosition + new Vector3(0, NoahBody.EyeHeight, 0);
        N.Body.HandTo(true, new Transform3D(Basis.LookingAt(turn * new Vector3(0.10f, 0.12f, -1), turn * new Vector3(0.25f, 1, 0.1f)), eye + turn * new Vector3(-0.13f, -0.30f, -0.40f)), "open", 0.2f);
    }
    public override async void _Ready()
    {
        try
        {
            if (Shot.I.Arg("ashore") == "pod") { await Pod(); GetTree().Quit(); return; }
            await Until(() => LandVisit.I != null && LandWorld.I != null && N.HasControl, 90); await Wait(2); var w = LandWorld.I!; float x = 2, z = 15;
            foreach (var (when, share) in new[] { ("sun", 0f), ("storm", 0.8f) })
            {
                if (share > 0) { LandVisit.I!.Run.Skip(share); await Wait(8); }
                N.Behind = false; N.Place(new Vector3(x, w.Land.Height(x, z) + 0.05f, z), 180); _out = true; await Wait(1.6);
                foreach (var (name, yaw, own) in new[] { ("with", 25f, 1f), ("with_less", 25f, 0.3f), ("with_more", 25f, 2.5f), ("against", 190f, 1f) }) { NoahBody.Ashore = own; N.Look = new Vector2(Mathf.DegToRad(yaw), -0.62f); await Wait(0.9); await Take($"{when}_{name}"); }
                NoahBody.Ashore = 1; _out = false; N.Body.HandTo(true, null); N.Behind = true; N.Look = new Vector2(Mathf.DegToRad(60), -0.10f); await Wait(1.6); await Take($"{when}_behind"); N.Look = new Vector2(Mathf.DegToRad(190), -0.10f); await Wait(1.2); await Take($"{when}_behind2");
            }
            Shot.I.Log("ASHORE DONE");
        }
        catch (ObjectDisposedException) { return; }
        Shot.I.SaveLog("res://captures/play.png"); GetTree().Quit();
    }
}

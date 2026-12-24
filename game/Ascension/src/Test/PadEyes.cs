using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>
/// Leads the team's crawler and flies the scout drone with the made-up controller, as he would who sees what the picture shows: the sticks to go and to look, the left one pressed to hurry, A to set the drill,
/// the stick against the bubble, the right trigger to mark, B to bring it back.
/// </summary>
public static class PadEyes
{
    static async Task<float> Frame(Node n) { await Drive.Frame(n); return n.IsInsideTree() ? Mathf.Clamp((float)n.GetProcessDeltaTime(), 0.001f, 0.05f) : throw new OperationCanceledException(); }
    static void Look(LandEyes e, float yaw, float pitch, float rate, float rise) { float a = Mathf.AngleDifference(e.Gaze.Yaw, yaw), b = pitch - e.Gaze.Pitch; FakePad.Right(new Vector2(FakePad.Need(-a / rate * 7), FakePad.Need(-b / rise * 7))); }
    static LandEyes? Now => Landing.I.GetChildren().OfType<LandEyes>().FirstOrDefault();

    /// <summary>What came of it, in words; it starts with PROBLEM when he could not do something.</summary>
    public static async Task<string> Run(Node n, int most = 5)
    {
        LandEyes? e = null; for (ulong t = Time.GetTicksMsec(); Time.GetTicksMsec() - t < 180000 && (e = Now) is not { Sees: true };) await Frame(n); if (e is not { Sees: true }) return "PROBLEM: no picture from the machine"; await FakePad.Pause(n, 0.5);
        string s; try { s = e is LandGuide g ? await Crawl(n, g) : e is LandScout d ? await Fly(n, d, most) : "PROBLEM: whose eyes are these"; } finally { FakePad.Rest(); } return s;
    }

    static async Task<string> Crawl(Node n, LandGuide g)
    {
        var way = g.Route(); double t = 0, since = 0; float side = 0; bool set = false, hurry = false; int slips = 0; var was = g.Feet; var last = Vector2.Zero; float went = 0, held = 0, all = 0; var before = g.Feet;
        while (GodotObject.IsInstanceValid(g) && !g.Over && t < 420)
        {
            float d = await Frame(n); if (!GodotObject.IsInstanceValid(g)) break; t += d; var f = g.Feet; went += f.DistanceTo(before); before = f;
            if (g.Drilling)
            {
                FakePad.Right(Vector2.Zero); if (!g.Sight.Bubble) { FakePad.Left(Vector2.Zero); continue; } var b = g.Sight.BubbleAt; var v = (b - last) / d; last = b; all += d; if (b.Length() < 0.42f) held += d; var hand = -(b * 1.5f + v * 0.5f); FakePad.Left(hand.Length() < 0.05f ? Vector2.Zero : hand.LimitLength(1)); continue;
            }
            float away = new Vector2(g.Target.X - f.X, g.Target.Z - f.Z).Length(); if (away < 1.9f && !set) { FakePad.Rest(); await FakePad.Press(n, JoyButton.A); if (g.Drilling) set = true; else if (++slips > 4) return "PROBLEM: A does not set the drill"; continue; } set = false;
            while (way.Count > 1 && new Vector2(way[0].X - f.X, way[0].Z - f.Z).Length() < 2.4f) way.RemoveAt(0); var to = way.Count > 0 ? new Vector2(way[0].X - f.X, way[0].Z - f.Z) : new Vector2(g.Target.X - f.X, g.Target.Z - f.Z); float yaw = Mathf.Atan2(-to.X, -to.Y); Look(g, yaw, -0.05f, 2.2f, 1.5f);
            FakePad.Left(Mathf.Abs(Mathf.AngleDifference(g.Gaze.Yaw, yaw)) < 0.8f ? new Vector2(side, -1).Normalized() : Vector2.Zero); if (!hurry && t > 1.5) { hurry = true; await FakePad.Press(n, JoyButton.LeftStick); if (!Pads.Hurry) return "PROBLEM: the stick pressed does not make it hurry"; }
            if ((since += d) > 1.5) { side = f.DistanceTo(was) < 0.5f ? side == 0 ? 0.8f : -side : 0; was = f; since = 0; if (side != 0) hurry = false; }
        }
        return t >= 420 ? "PROBLEM: it never got there" : $"the crawler went {went:0} m and drilled, the bubble in the ring {held:0.0} of {all:0.0} s";
    }

    static async Task<string> Fly(Node n, LandScout s, int most)
    {
        double t = 0; float y = s.Feet.Y; FakePad.Button(JoyButton.A, true); await FakePad.Pause(n, 1.2); FakePad.Button(JoyButton.A, false); if (!GodotObject.IsInstanceValid(s)) return "PROBLEM: it is gone"; float rose = s.Feet.Y - y; if (rose < 1.5f) return $"PROBLEM: A does not make it climb ({rose:0.0} m)"; int had = s.Marked;
        while (GodotObject.IsInstanceValid(s) && !s.Over && t < 150)
        {
            float d = await Frame(n); if (!GodotObject.IsInstanceValid(s)) break; t += d; if (s.Marked - had >= most || s.Unseen() is not { } at) { FakePad.Rest(); int got = s.Marked - had; await FakePad.Press(n, JoyButton.B); return s.Over ? $"the drone rose {rose:0.0} m with A, marked {got} in {t:0} s, and B brought it back" : "PROBLEM: B does not bring it back"; }
            var v = at - s.Feet; float l = v.Length(), yaw = Mathf.Atan2(-v.X, -v.Z); Look(s, yaw, Mathf.Clamp(Mathf.Atan2(v.Y, new Vector2(v.X, v.Z).Length()), -1.1f, 0.3f), 2.0f, 1.4f); bool ahead = Mathf.Abs(Mathf.AngleDifference(s.Gaze.Yaw, yaw)) < 0.7f; FakePad.Left(!ahead ? Vector2.Zero : l > 24 ? new Vector2(0, -1) : l > 14 ? new Vector2(0, -0.45f) : new Vector2(0, 0.45f)); FakePad.Triggers(0, s.Rests ? 1 : 0);
        }
        int all = GodotObject.IsInstanceValid(s) ? s.Marked - had : 0; return all > 0 ? $"the drone rose {rose:0.0} m with A and marked {all} until its charge was gone" : "PROBLEM: nothing was marked";
    }
}

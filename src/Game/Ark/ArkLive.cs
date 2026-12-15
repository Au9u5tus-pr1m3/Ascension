using System;
using System.Linq;
using Ascension.Game.Ark.Layout;
using Godot;

namespace Ascension.Game.Ark;

/// <summary>Per-frame drawing under the actors: doors, the guide path, Grove life, the Brain, tram cars, ships outside.</summary>
public partial class ArkLiveBelow : Node2D
{
    private readonly ArkHub _hub;
    public ArkLiveBelow(ArkHub hub) { _hub = hub; }
    public ArkLiveBelow() { _hub = null!; }

    public override void _Process(double delta) => QueueRedraw();

    public static Rect2 View(ArkHub hub)
    {
        var size = hub.GetViewportRect().Size / (ArkPlan.U * Mathf.Max(0.1f, hub.CamZoom));
        return new Rect2(hub.CamCenterU - size / 2, size).Grow(6);
    }

    public override void _Draw()
    {
        var p = new Pen(this);
        var d = _hub.Level;
        var view = View(_hub);
        float t = _hub.Time;

        Outside(p, d, view, t);
        foreach (var r in d.Rooms)
        {
            if (!view.Intersects(r.Rect.Grow(2))) continue;
            if (!r.Round) Door(p, r);
            if (r.Id == "grove") GroveLife(p, r, t);
            if (r.Id == "brain") Brain(p, r, t);
            if (r.Id == "map") foreach (var pr in r.Props.Where(x => x.Kind == PropKind.HoloTable)) Sweep(p, pr, t);
        }
        if (d.Tram != null) Trams(p, d, t);
        if (_hub.Repairs) RepairProps(p, d);
        GuidePath(p, t);
    }

    private void Door(Pen p, RoomPlan r)
    {
        _hub.DoorOpen.TryGetValue(r, out float open);
        bool locked = r.IsLocked && _hub.IsLockedForPlayer(r);
        var st = DeckStyle.For(r.Deck);
        float half = r.DoorWidth / 2;
        float leaf = half * (1 - open * 0.92f);
        var col = locked ? new Color("6a2420") : r.Id == "lumen" ? new Color("5a3a30") : st.HullLight.Darkened(0.15f);
        var edge = locked || r.Id == "lumen" ? G.Danger : st.Lamp;
        if (r.DoorHorizontal)
        {
            float y = r.DoorPos.Y - 0.45f;
            p.Rect(new Rect2(r.DoorPos.X - half, y, leaf, 0.9f), col);
            p.Rect(new Rect2(r.DoorPos.X + half - leaf, y, leaf, 0.9f), col);
            if (open < 0.05f) p.Rect(new Rect2(r.DoorPos.X - 0.08f, y, 0.16f, 0.9f), edge);
        }
        else
        {
            float x = r.DoorPos.X - 0.45f;
            p.Rect(new Rect2(x, r.DoorPos.Y - half, 0.9f, leaf), col);
            p.Rect(new Rect2(x, r.DoorPos.Y + half - leaf, 0.9f, leaf), col);
            if (open < 0.05f) p.Rect(new Rect2(x, r.DoorPos.Y - 0.08f, 0.9f, 0.16f), edge);
        }
    }

    private static Vector2[] LifeZones(RoomPlan grove)
    {
        var i = grove.Inner.Grow(-5);
        var zones = new Vector2[12];
        for (int k = 0; k < 12; k++)
        {
            float a = k * Mathf.Tau / 12 + 0.3f;
            zones[k] = i.GetCenter() + new Vector2(Mathf.Cos(a) * i.Size.X * 0.36f, Mathf.Sin(a) * i.Size.Y * 0.38f);
            if (Mathf.Abs(zones[k].Y + 7) < 4) zones[k].Y += 7;
        }
        return zones;
    }

    private void GroveLife(Pen p, RoomPlan r, float t)
    {
        var zones = LifeZones(r);
        var pieces = G.Session.Resources.LifePieces;
        for (int k = 0; k < _hub.LifeCount && k < zones.Length; k++)
        {
            var c = zones[k];
            for (int j = 0; j < 9; j++)
            {
                var at = c + Vector2.FromAngle(j * 0.7f + k) * (0.6f + ArkUtil.Hash(k * 20 + j) * 3f);
                float sway = 0.1f * Mathf.Sin(t * 1.3f + j + k);
                p.Circle(at + new Vector2(sway, 0), 0.7f + ArkUtil.Hash(k * 20 + j + 5) * 0.9f, new Color(G.WarmGreen.Darkened(0.25f), 0.9f));
                p.Circle(at + new Vector2(sway, -0.2f), 0.35f, G.WarmGreen);
            }
            string name = k < pieces.Count ? pieces[k] : "first life";
            p.Text(c + new Vector2(0, 4.4f), name, 11, new Color(G.WarmGreen, 0.9f));
        }
    }

    private void Brain(Pen p, RoomPlan r, float t)
    {
        var core = r.Props.FirstOrDefault(x => x.Kind == PropKind.Rail);
        if (core == null) return;
        int done = G.Session.Brain.CompletedCount;
        var c = core.C;
        var nodes = BrainNodes(c);
        for (int k = 0; k < nodes.Length; k++)
            for (int j = k + 1; j < nodes.Length; j++)
                if (nodes[k].DistanceTo(nodes[j]) < 5.2f)
                    p.Line(nodes[k], nodes[j], k < done && j < done ? new Color("bfeee0", 0.7f) : new Color("3a4a4e", 0.8f), 0.12f);
        for (int k = 0; k < nodes.Length; k++)
        {
            bool on = k < done;
            p.Circle(nodes[k], on ? 0.9f + 0.12f * Mathf.Sin(t * 2 + k) : 0.7f, on ? new Color("dff8f0") : new Color("2a3438"));
            p.Ring(nodes[k], 0.9f, on ? G.ColdGreen : new Color("4a5a5e"), 0.1f, 16);
        }
    }

    public static Vector2[] BrainNodes(Vector2 c)
    {
        var n = new Vector2[10];
        for (int k = 0; k < 10; k++)
        {
            float a = k * 2.4f;
            float rad = 1.4f + Mathf.Sqrt(k) * 2.2f;
            n[k] = c + Vector2.FromAngle(a) * (k == 0 ? 0 : rad);
        }
        return n;
    }

    private void Sweep(Pen p, Prop table, float t)
    {
        float rad = table.R.Size.X / 2 - 1.2f;
        float a = t * 0.8f;
        for (int k = 0; k < 8; k++)
            p.Line(table.C, table.C + Vector2.FromAngle(a - k * 0.06f) * rad, new Color("5fe0a0", 0.35f - k * 0.04f), 0.12f);
    }

    private void Trams(Pen p, DeckPlan d, float t)
    {
        var lane = d.Tram!;
        // the sealed sample car: Cradle bay to the Grove and back, slowly
        float a = lane.X0 + 50, b = lane.X1 - 60;
        float cycle = Mathf.PosMod(t / 70f, 1f);
        float f = cycle < 0.4f ? Mathf.SmoothStep(0, 1, cycle / 0.4f) : cycle < 0.5f ? 1 : cycle < 0.9f ? 1 - Mathf.SmoothStep(0, 1, (cycle - 0.5f) / 0.4f) : 0;
        float sx = Mathf.Lerp(a, b, f);
        if (Mathf.Abs(sx - _hub.TramCarX) < 12) sx = _hub.TramCarX + (sx < _hub.TramCarX ? -12 : 12);
        Car(p, new Vector2(sx, lane.LaneY), 7, true);
        Car(p, new Vector2(_hub.TramCarX, lane.LaneY), 10, false);
    }

    private static void Car(Pen p, Vector2 c, float len, bool sealedCar)
    {
        var r = new Rect2(c.X - len / 2, c.Y - 2.2f, len, 4.4f);
        p.Rect(new Rect2(r.Position + new Vector2(0.3f, 0.4f), r.Size), new Color(0, 0, 0, 0.35f));
        p.Poly(Pen.Bevel(r.Grow(0.12f), 1.4f), new Color("15130f"));
        p.Poly(Pen.Bevel(r, 1.4f), sealedCar ? new Color("8a9094") : new Color("c8ccc8"));
        if (sealedCar)
        {
            p.Rect(r.Grow(-0.8f), new Color("5a6468"));
            SpineView.Hazard(p, new Rect2(r.Position.X + 0.8f, c.Y - 0.3f, len - 1.6f, 0.6f));
            p.Circle(c, 0.5f, new Color("e06050"));
        }
        else
        {
            for (float x = r.Position.X + 1.2f; x < r.End.X - 1.2f; x += 1.6f) p.Rect(new Rect2(x, r.Position.Y + 0.5f, 1.1f, 0.8f), new Color("1a2a38"));
            for (float x = r.Position.X + 1.2f; x < r.End.X - 1.2f; x += 1.6f) p.Rect(new Rect2(x, r.End.Y - 1.3f, 1.1f, 0.8f), new Color("1a2a38"));
            p.Rect(new Rect2(r.Position.X + 0.6f, c.Y - 0.2f, len - 1.2f, 0.4f), new Color("5fc4b8"));
        }
    }

    private void RepairProps(Pen p, DeckPlan d)
    {
        if (d.IsSub) return;
        for (int k = 0; k < 3; k++)
        {
            float x = d.SpineX0 + 30 + ArkUtil.Hash(d.Number * 7 + k) * (d.SpineX1 - d.SpineX0 - 60);
            var at = new Vector2(x, d.SpineTop + 1.6f);
            // an open wall panel, cones and a tool cart
            p.Rect(new Rect2(at.X - 1.5f, d.SpineTop - 0.6f, 3, 1.2f), new Color("1a1816"));
            p.Rect(new Rect2(at.X - 1.3f, d.SpineTop - 0.4f, 2.6f, 0.8f), new Color("3a2e26"));
            foreach (float dx in new[] { -3f, 3f })
                p.Poly(new[] { at + new Vector2(dx, -0.6f), at + new Vector2(dx + 0.6f, 0.5f), at + new Vector2(dx - 0.6f, 0.5f) }, new Color("e08a3a"));
            p.Rect(new Rect2(at.X + 4.4f, at.Y - 0.8f, 2.4f, 1.6f), new Color("5a5450"));
            p.Rect(new Rect2(at.X + 4.6f, at.Y - 0.6f, 2f, 0.5f), new Color("d9a03a"));
        }
    }

    private void Outside(Pen p, DeckPlan d, Rect2 view, float t)
    {
        // fleet ships drifting past the viewing windows, and the gate ring (once per deck) when one is near
        bool ringDrawn = false;
        foreach (var r in d.Rooms.Where(r => r.HullWindow && (r.Id.StartsWith("view") || r.Id is "officers" or "crown" or "canopy" or "bridge")))
        {
            Vector2 baseAt, along;
            if (r.Id == "crown") { baseAt = new Vector2(0, -30); along = new Vector2(1, 0); }
            else
            {
                switch (r.WindowSide)
                {
                    case WallSide.Port: baseAt = new Vector2(r.Center.X, -d.HalfWidth - 16); along = new Vector2(1, 0); break;
                    case WallSide.Starboard: baseAt = new Vector2(r.Center.X, d.HalfWidth + 16); along = new Vector2(1, 0); break;
                    default: baseAt = new Vector2(d.X1 + d.HalfWidth * 0.8f, r.Center.Y - 20); along = new Vector2(0, 1); break;
                }
            }
            if (!view.HasPoint(baseAt)) continue;
            for (int k = 0; k < 2; k++)
            {
                float phase = Mathf.PosMod(t * (0.6f + k * 0.25f) / 40f + k * 0.37f + r.Id.Length * 0.1f, 1f);
                var at = baseAt + along * ((phase - 0.5f) * 60) + new Vector2(along.Y, along.X) * (k - 1) * 5.5f;
                Ship(p, at, 1.2f + ArkUtil.Hash(k + r.Id.Length) * 1.2f);
            }
            if (_hub.GateNear && !ringDrawn && (r.Id.StartsWith("view") || r.Id == "crown"))
            {
                ringDrawn = true;
                var ringAt = baseAt + new Vector2(along.Y, along.X) * (r.WindowSide == WallSide.Port ? -40 : 40) + along * 30;
                p.Ring(ringAt, 26, new Color("8fc8ff", 0.12f), 4f, 96);
                p.Ring(ringAt, 26, new Color("3a3633"), 1.6f, 96);
                p.Ring(ringAt, 26, new Color("c08a4a", 0.8f), 0.3f, 96);
                for (int k = 0; k < 16; k++) p.Circle(ringAt + Vector2.FromAngle(k * Mathf.Tau / 16 + t * 0.03f) * 26, 0.5f, new Color("ffd6a0"));
            }
        }
    }

    private static void Ship(Pen p, Vector2 at, float s)
    {
        p.Poly(new[] { at + new Vector2(3.2f, 0) * s, at + new Vector2(0.6f, -1.1f) * s, at + new Vector2(-2.2f, -1.2f) * s, at + new Vector2(-2.6f, 0) * s, at + new Vector2(-2.2f, 1.2f) * s, at + new Vector2(0.6f, 1.1f) * s }, new Color("3a4252"));
        p.Line(at + new Vector2(-2, 0) * s, at + new Vector2(2.4f, 0) * s, new Color("56607a"), 0.12f);
        p.Circle(at + new Vector2(-2.7f, 0) * s, 0.35f * s, new Color("8fc8ff"));
    }

    private void GuidePath(Pen p, float t)
    {
        var path = _hub.GuidePath;
        if (path.Count < 2) return;
        var col = ArkUtil.AtlasLight;
        float acc = 0;
        for (int k = 1; k < path.Count; k++)
        {
            var a = path[k - 1];
            var b = path[k];
            float len = a.DistanceTo(b);
            for (float s = Mathf.PosMod(-acc + t * 2.4f, 2.2f); s < len; s += 2.2f)
                p.Circle(a.Lerp(b, s / len), 0.28f, new Color(col, 0.75f));
            acc += len;
        }
        var end = path[^1];
        float pulse = 0.5f + 0.5f * Mathf.Sin(t * 4);
        p.Ring(end, 1.4f + pulse * 0.5f, new Color(col, 0.85f), 0.18f, 24);
    }
}

/// <summary>Additive light drawn over everything: Atlas, thinkers, the mind core, alerts, sparks, life.</summary>
public partial class ArkLiveAbove : Node2D
{
    private readonly ArkHub _hub;
    public ArkLiveAbove(ArkHub hub) { _hub = hub; }
    public ArkLiveAbove() { _hub = null!; }

    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        var p = new Pen(this);
        var d = _hub.Level;
        var view = ArkLiveBelow.View(_hub);
        float t = _hub.Time;

        // thinkers: small soft lights at workstations, blinking as they work
        foreach (var r in d.Rooms)
        {
            if (!view.Intersects(r.Rect)) continue;
            int k = 0;
            foreach (var pr in r.Props)
            {
                if (!pr.Thinker) continue;
                k++;
                var at = pr.C + new Vector2(0, -0.2f);
                float pulse = 0.75f + 0.25f * Mathf.Sin(t * (1.3f + (pr.Seed % 7) * 0.2f) + pr.Seed);
                p.Glow(at, 2.4f * pulse, new Color("7fe0c8", 0.30f));
                p.Glow(at, 0.7f, new Color("e8fff8", 0.8f));
                for (int j = 0; j < 3; j++)
                {
                    bool on = Mathf.Sin(t * (2.5f + j) + pr.Seed + j * 2) > 0.4f;
                    if (on) p.Glow(at + Vector2.FromAngle(j * 2.1f + t * 0.6f) * 1.1f, 0.35f, new Color("e8fff8", 0.9f));
                }
            }
            if (r.Id == "brain")
            {
                var core = r.Props.FirstOrDefault(x => x.Kind == PropKind.Rail);
                if (core != null)
                {
                    int done = G.Session.Brain.CompletedCount;
                    var nodes = ArkLiveBelow.BrainNodes(core.C);
                    for (int n = 0; n < Math.Min(done, nodes.Length); n++) p.Glow(nodes[n], 2.6f, new Color(G.ColdGreen, 0.35f));
                    p.Glow(core.C, 6 + done, new Color(G.ColdGreen, 0.08f + done * 0.02f));
                }
            }
            if (r.Id == "grove" && _hub.LifeCount > 0)
            {
                p.GlowRect(r.Inner, new Color(G.WarmGreen, 0.03f + _hub.LifeCount * 0.008f));
                var i = r.Inner.Grow(-5);
                for (int z = 0; z < _hub.LifeCount && z < 12; z++)
                {
                    float a = z * Mathf.Tau / 12 + 0.3f;
                    var c = i.GetCenter() + new Vector2(Mathf.Cos(a) * i.Size.X * 0.36f, Mathf.Sin(a) * i.Size.Y * 0.38f);
                    if (Mathf.Abs(c.Y + 7) < 4) c.Y += 7;
                    p.Glow(c, 6, new Color(G.WarmGreen, 0.35f));
                }
            }
            if (r.Id == "reactor" || r.Id == "keel-core")
                foreach (var pr in r.Props.Where(x => x.Kind == PropKind.ReactorDisc))
                    p.Glow(pr.C, pr.R.Size.X * (0.45f + 0.05f * Mathf.Sin(t * 2.2f)), new Color("4a90ff", 0.25f));
        }

        // the mind core breathes
        if (d.HasCore)
        {
            var c = _hub.Plan.Core;
            float col = ArkNav.CoreColumn(_hub.Plan);
            p.Glow(c, col * (1.2f + 0.1f * Mathf.Sin(t * 1.3f)), new Color("5fe0b0", 0.45f));
            for (int k = 0; k < 12; k++)
            {
                bool on = Mathf.Sin(t * (1.5f + k * 0.37f) + k) > 0.2f;
                if (on) p.Glow(c + Vector2.FromAngle(k * Mathf.Tau / 12) * (col - 0.7f), 0.6f, new Color("bfffe8", 0.9f));
            }
        }

        // red alert beacons along the spine
        if (_hub.Alert && !d.IsSub)
            for (float x = d.SpineX0 + 12; x < d.SpineX1; x += 26)
            {
                foreach (float y in new[] { d.SpineTop + 0.6f, d.SpineBottom - 0.6f })
                {
                    var at = new Vector2(x, y);
                    p.Glow(at, 4.5f, new Color(1f, 0.2f, 0.12f, 0.35f + 0.25f * Mathf.Sin(t * 6)));
                    p.Glow(at + Vector2.FromAngle(t * 5) * 3, 2.5f, new Color(1f, 0.3f, 0.2f, 0.5f));
                }
            }

        // sparks where repair crews are working
        if (_hub.Repairs && !d.IsSub)
            for (int k = 0; k < 3; k++)
            {
                float x = d.SpineX0 + 30 + ArkUtil.Hash(d.Number * 7 + k) * (d.SpineX1 - d.SpineX0 - 60);
                var at = new Vector2(x, d.SpineTop);
                if (Mathf.Sin(t * 7 + k * 3) > 0.1f)
                    for (int s = 0; s < 6; s++)
                    {
                        float a = ArkUtil.Hash((int)(t * 20) + s + k * 50) * Mathf.Pi;
                        float len = ArkUtil.Hash((int)(t * 20) + s + 9) * 1.8f;
                        p.Line(at, at + Vector2.FromAngle(a) * len, new Color(1f, 0.8f, 0.4f, 0.9f), 0.06f);
                    }
                p.Glow(at, 2.4f, new Color(1f, 0.7f, 0.3f, 0.3f + 0.2f * Mathf.Sin(t * 13 + k)));
            }

        // lift pad under the player brightens
        foreach (var l in d.Lifts)
            if (Mathf.Abs(_hub.PlayerU.X - l.X) < _hub.Plan.LiftSize / 2 && Mathf.Abs(_hub.PlayerU.Y) < _hub.Plan.LiftSize / 2)
                p.Glow(new Vector2(l.X, 0), 5 + Mathf.Sin(t * 3), new Color(G.Bronze, 0.3f));

        Atlas(p, t);
    }

    private void Atlas(Pen p, float t)
    {
        float a = _hub.AtlasAlpha;
        if (a <= 0.01f) return;
        var at = _hub.AtlasPos;
        bool speak = _hub.AtlasSpeaking > 0;
        float pulse = speak ? 1.15f + 0.45f * Mathf.Sin(t * 9f) * Mathf.Sin(t * 2.3f + 1f) : 0.85f + 0.1f * Mathf.Sin(t * 1.4f);
        p.Glow(at, 7 * pulse, new Color(G.Bronze, 0.45f * a));
        p.Glow(at, 3.2f * pulse, new Color(ArkUtil.AtlasLight, 0.8f * a));
        var half = _hub.AtlasHorizontal ? new Vector2(2.6f * pulse, 0) : new Vector2(0, 2.6f * pulse);
        p.Line(at - half, at + half, new Color(ArkUtil.AtlasLight, 0.9f * a), 0.4f);
        p.Line(at - half * 0.45f, at + half * 0.45f, new Color(1, 1, 1, 0.95f * a), 0.22f);
        if (speak)
            for (int i = 0; i < 2; i++)
            {
                float q = Mathf.PosMod(t * 1.2f + i * 0.5f, 1f);
                p.Ring(at, 1.2f + q * 5, new Color(ArkUtil.AtlasLight, (1 - q) * 0.5f * a), 0.12f, 32);
            }
    }
}

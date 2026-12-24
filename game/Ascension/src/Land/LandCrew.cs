using Ascension.Core;
using Ascension.Core.Land;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>
/// One of the team's field machines: six legs that stay where they are put, a low body with a rack, a drill underneath and one eye.
/// It walks any ground it is given a way over.
/// </summary>
public partial class LandMachine : Node3D
{
    public const float Ride = 0.92f, La = 0.62f, Lb = 0.86f; sealed class Leg { public Node3D A = null!, B = null!; public Vector3 Hip, Home, Foot, From, To; public float T = 1; public int Set; public float Side; }
    readonly List<Leg> _legs = new(); Node3D _body = null!; Node3D? _drill, _eye, _head; OmniLight3D _lamp = null!; Relief _r = null!; Vector3 _at, _way = Vector3.Forward, _up = Vector3.Up; float _v, _t, _set_, _drillDown, _drillSpin, _hum, _look; int _set, _leg; readonly List<Vector3> _road = new(); GpuParticles3D? _dirt; AudioStreamPlayer3D? _drillS; float _y;
    public UsePoint Use = null!; public float Pace = 1.15f, Top = 1.3f; public Vector3 Where => _at; public bool Arrived => _road.Count == 0; public Vector3 Facing => _way; public Vector3? Watch; public bool Stuck; public float Drilling; public int Id; public Transform3D Eye => (_eye ?? _body).GlobalTransform; public Node3D Body => _body; /* its head would stand in its own picture */ public void Headless() { if (_head != null) _head.Visible = false; } public Func<Vector3, float>? Floor;
    public Vector3 Wish; public bool Driven;

    public static LandMachine Make(LandWorld w, int id) => new() { _r = w.Land, Id = id, Name = $"Machine{id}" };
    public override void _Ready()
    {
        TopLevel = true; PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; var set = LandKit.Scene("mule"); if (set != null) { AddChild(set); Mats.Dress(set); FineMats.Dress(set, 1.4f, 0.5f, 0.7f); }
        _body = set?.FindChild("mv_body", true, false) as Node3D ?? new Node3D(); if (_body.GetParent() == null) { AddChild(_body); _body.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.8f, 0.34f, 1.25f) }, MaterialOverride = Mats.Get("hull") }); } _drill = set?.FindChild("mv_drill", true, false) as Node3D; _eye = set?.FindChild("mv_eye", true, false) as Node3D; _head = _eye;
        for (int i = 0; i < 6; i++) { float s = i % 2 == 0 ? -1 : 1; int row = i / 2; var l = new Leg { Hip = new Vector3(s * 0.40f, -0.02f, (row - 1) * 0.46f), Home = new Vector3(s * (row == 1 ? 0.98f : 0.86f), 0, (row - 1) * 0.86f), Set = (i + row) % 2, Side = s }; l.A = Part(set, $"mv_leg{i + 1}_a", La, 0.06f); l.B = Part(set, $"mv_leg{i + 1}_b", Lb, 0.045f); _legs.Add(l); }
        _lamp = new OmniLight3D { LightColor = new Color("#ffc58a"), LightEnergy = 1.2f, OmniRange = 5 }; _body.AddChild(_lamp); _lamp.Position = new Vector3(0, 0.1f, -0.85f); Use = new UsePoint { Reach = 2.3f, Label = "Hand over what you carry", Enabled = false }; AddChild(Use); foreach (var l in _legs) l.Foot = l.From = l.To = On(_at + Turned(l.Home)); Pose(0.016f);
    }
    Node3D Part(Node3D? set, string name, float len, float thick) { if (set?.FindChild(name, true, false) is Node3D n) { n.GetParent().RemoveChild(n); AddChild(n); return n; } var b = new Node3D(); b.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = thick * 0.6f, BottomRadius = thick, Height = len }, Position = new Vector3(0, len / 2, 0), MaterialOverride = Mats.Get("hull") }); AddChild(b); return b; }
    public void Place(Vector3 at, Vector3 way) { _at = On(at); _way = (way with { Y = 0 }).Normalized(); _y = _at.Y; _road.Clear(); _v = 0; foreach (var l in _legs) { l.Foot = l.From = l.To = On(_at + Turned(l.Home)); l.T = 1; } }
    public void Go(IEnumerable<(float X, float Z)> way) { _road.Clear(); foreach (var (x, z) in way) _road.Add(new Vector3(x, 0, z)); }
    public void Halt() => _road.Clear();
    /// <summary>Turn on the spot, or while it walks: so far a second.</summary>
    public void Face(Vector3 to, float rate) { to = (to with { Y = 0 }).Normalized(); if (to.LengthSquared() < 0.5f) return; float t = _way.SignedAngleTo(to, Vector3.Up), d = LandTime.Of(this); _way = _way.Rotated(Vector3.Up, Mathf.Clamp(t, -rate * d, rate * d)).Normalized(); }
    Vector3 Turned(Vector3 v) => new Basis(Vector3.Up, Mathf.Atan2(-_way.X, -_way.Z)) * v;
    Vector3 On(Vector3 p) => new(p.X, Floor?.Invoke(p) ?? _r.Height(p.X, p.Z), p.Z);

    public override void _Process(double delta)
    {
        float d = Mathf.Min((float)delta, 0.05f); _t += d; Vector3 want = Vector3.Zero; if (Driven) want = Wish; else if (_road.Count > 0 && !Stuck) { var v = (_road[0] - _at) with { Y = 0 }; if (v.Length() < (_road.Count == 1 ? 0.25f : 1.1f)) _road.RemoveAt(0); else want = v.Normalized() * Pace * Mathf.Clamp(_road.Count == 1 ? v.Length() / 1.2f : 1, 0.25f, 1); }
        if (Drilling > 0.01f) want = Vector3.Zero; float sp = want.Length(); if (sp > 0.02f && !Driven) { var to = want / sp; float turn = _way.SignedAngleTo(to, Vector3.Up); _way = _way.Rotated(Vector3.Up, Mathf.Clamp(turn, -1.3f * d, 1.3f * d)).Normalized(); sp *= Mathf.Clamp(1.2f - Mathf.Abs(turn), 0.1f, 1); } _v = Mathf.MoveToward(_v, sp, d * 1.8f); _at += (Driven && want.LengthSquared() > 0.001f ? want.Normalized() : _way) * _v * d; Pose(d);
        if (_head != null) { var aim = Watch is { } w ? w : _at + _way * 4 + new Vector3(Mathf.Sin(_t * 0.5f + Id) * 2, -0.6f, 0); var loc = _body.GlobalTransform.AffineInverse() * aim - _head.Position; float yaw = Mathf.Clamp(Mathf.Atan2(-loc.X, -loc.Z), -1.2f, 1.2f), pit = Mathf.Clamp(Mathf.Atan2(loc.Y, new Vector2(loc.X, loc.Z).Length()), -0.6f, 0.6f); if (!Driven) _head.Rotation = new Vector3(Mathf.LerpAngle(_head.Rotation.X, pit, 1 - Mathf.Exp(-d * 4)), Mathf.LerpAngle(_head.Rotation.Y, yaw, 1 - Mathf.Exp(-d * 4)), 0); }
        _drillDown = Mathf.MoveToward(_drillDown, Drilling > 0 ? 1 : 0, d * 0.9f); _drillSpin += d * 14 * _drillDown; if (_drill != null) { _drill.Position = new Vector3(_drill.Position.X, -0.12f - 0.62f * _drillDown, _drill.Position.Z); _drill.Rotation = new Vector3(0, _drillSpin, 0); }
        if (Drilling > 0 && _drillDown > 0.9f && _dirt == null && LandFx.I is { } fx) { _dirt = fx.Puffs(26, 0.9f, 0.1f, 0.9f, 0.6f, 2.2f, 70, Vector3.Up, 1.5f, 1.4f, new Color(0.26f, 0.22f, 0.18f), 0.45f, false, 0.2f); AddChild(_dirt); _drillS = LandEar.At("land_drill", this, _at, -2, 1, 7, 90); } if (_dirt != null) { _dirt.GlobalPosition = On(_at) + new Vector3(0, 0.05f, 0); if (Drilling <= 0) { _dirt.Emitting = false; var q = _dirt; _dirt = null; GetTree().CreateTimer(1.5, false).Timeout += () => { if (IsInstanceValid(q)) q.QueueFree(); }; if (_drillS != null && IsInstanceValid(_drillS)) _drillS.QueueFree(); _drillS = null; } } Use.GlobalPosition = Stone != null && !_loose ? _stoneAt : _at; Stoned(d);
    }
    void Pose(float d)
    {
        float cad = Mathf.Lerp(0.36f, 0.17f, Mathf.Clamp(_v / 2.4f, 0, 1)), stride = Mathf.Clamp(_v * cad * 2.1f, 0.12f, 0.75f); _set_ += d; if (_legs.All(l => l.T >= 1)) { float worst = 0; foreach (var l in _legs) if (l.Set == _set) worst = Mathf.Max(worst, Flat(l.Foot - (_at + Turned(l.Home)))); if (worst > stride * 0.45f + 0.03f || _v > 0.1f && _set_ > cad * 2) { foreach (var l in _legs) if (l.Set == _set) { l.From = l.Foot; l.To = On(_at + Turned(l.Home) + _way * (_v * cad * 1.55f)); l.T = 0; } _set_ = 0; } _set = 1 - _set; }
        float sum = 0; Vector3 fr = Vector3.Zero, bk = Vector3.Zero, le = Vector3.Zero, ri = Vector3.Zero; foreach (var l in _legs) { if (l.T < 1) { bool was = l.T < 1; l.T = Mathf.Min(1, l.T + d / cad); float k = l.T * l.T * (3 - 2 * l.T); l.Foot = l.From.Lerp(l.To, k) + new Vector3(0, Mathf.Sin(l.T * Mathf.Pi) * (0.14f + 0.4f * Mathf.Max(0, l.To.Y - l.From.Y)), 0); if (l.T >= 1 && was && Noah.I is { } n && n.GlobalPosition.DistanceSquaredTo(_at) < 500) LandEar.At("land_mech_step", this, l.Foot, -14, (float)GD.RandRange(0.9, 1.1), 4, 40); } var g = l.T >= 1 ? l.Foot : l.To; sum += g.Y; if (l.Home.Z < -0.1f) fr += g / 2; else if (l.Home.Z > 0.1f) bk += g / 2; if (l.Side < 0) le += g / 3; else ri += g / 3; }
        var up = (bk - fr).Cross(ri - le).Normalized(); if (up.Y < 0) up = -up; if (up.Y < 0.5f) up = Vector3.Up; _up = _up.Lerp(up, 1 - Mathf.Exp(-d * 5)).Normalized(); float low = sum / 6 + Ride * (1 - 0.22f * _drillDown); _y = Mathf.Lerp(_y == 0 ? low : _y, low, 1 - Mathf.Exp(-d * 7)); _at.Y = _y; var f = (_way - _up * _way.Dot(_up)).Normalized(); _body.GlobalTransform = new Transform3D(Basis.LookingAt(f, _up), _at + _up * (0.012f * Mathf.Sin(_t * 2.1f + Id) + (Stuck ? 0.03f * Mathf.Sin(_t * 23) : 0)));
        foreach (var l in _legs) { var hip = _body.GlobalTransform * l.Hip; var v = l.Foot - hip; float len = Mathf.Clamp(v.Length(), 0.3f, (La + Lb) * 0.998f), x = (La * La - Lb * Lb + len * len) / (2 * len), h = Mathf.Sqrt(Mathf.Max(0, La * La - x * x)); var dir = v.Normalized(); var o = (_body.GlobalBasis * new Vector3(l.Side, 1.6f, 0)).Normalized(); o = (o - dir * o.Dot(dir)).Normalized(); var knee = hip + dir * x + o * h; Aim(l.A, hip, knee, o); Aim(l.B, knee, l.Foot, o); }
    }
    /// <summary>The stone that lies on one of its feet until somebody lifts it off, and the way out from under it.</summary>
    public Node3D? Stone { get; private set; } public Vector3 StoneOut { get; private set; } = Vector3.Forward; public float StoneWide { get; private set; } Vector3 _stoneAt, _stoneAxis; Basis _stoneTurn = Basis.Identity; float _lift, _roll; bool _loose;
    /// <summary>A stone has come down on the foot that is nearest to him.</summary>
    public void Trap(Mesh mesh, Material skin, float wide, Vector3 near)
    {
        if (Stone != null && !_loose) return; var l = _legs.OrderBy(q => (q.Foot - near).LengthSquared()).First(); StoneOut = ((l.Foot - _at) with { Y = 0 }).Normalized(); StoneWide = wide; var box = mesh.GetAabb().Size; float own = Mathf.Max(box.X, Mathf.Max(box.Y, box.Z)), low = Mathf.Min(box.X, Mathf.Min(box.Y, box.Z)) / own; var foot = On(l.Foot); _stoneAt = foot + StoneOut * 0.05f + new Vector3(0, wide * (0.18f + 0.22f * low), 0); _stoneAxis = StoneOut.Cross(Vector3.Up).Normalized(); _stoneTurn = Basis.FromEuler(new Vector3(0.5f, foot.X * 3.1f, 0.35f)) * Basis.FromScale(Vector3.One * (wide / Mathf.Max(0.01f, own))); _lift = _roll = 0; _loose = false;
        Stone = new Node3D { TopLevel = true, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off }; AddChild(Stone); Stone.AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = skin }); Stone.GlobalTransform = new Transform3D(_stoneTurn, _stoneAt);
    }
    /// <summary>How far it is lifted, 0 to 1. Let go of, it settles again.</summary>
    public void Heave(float k) => _lift = k;
    /// <summary>It rolls off, and lies where it stops.</summary>
    public void Shed() { if (Stone != null) _loose = true; }
    void Stoned(float d)
    {
        if (Stone is not { } s || _roll >= 1) return; float k = _lift * _lift * (3 - 2 * _lift); if (_loose) { _roll = Mathf.Min(1, _roll + d / 0.8f); float e = 1 - (1 - _roll) * (1 - _roll); var p = _stoneAt + StoneOut * (0.12f * k + 0.85f * e); p.Y = Mathf.Lerp(_stoneAt.Y + 0.20f * k, On(p).Y + StoneWide * 0.26f, e) + 0.10f * Mathf.Sin(e * Mathf.Pi); s.GlobalTransform = new Transform3D(new Basis(_stoneAxis, -0.6f * k - 2.3f * e) * _stoneTurn, p); if (_roll >= 1) LandEar.At("land_drop", this, p, -8, 0.7f, 6, 40); return; }
        float shiver = Stuck ? 0.004f * Mathf.Sin(_t * 23) : 0; s.GlobalTransform = new Transform3D(new Basis(_stoneAxis, -0.6f * k) * _stoneTurn, _stoneAt + StoneOut * 0.12f * k + new Vector3(0, 0.20f * k + shiver, 0));
    }
    static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();
    static void Aim(Node3D n, Vector3 a, Vector3 b, Vector3 back) { var y = (b - a).Normalized(); var x = y.Cross(back).Normalized(); n.GlobalTransform = new Transform3D(new Basis(x, y, x.Cross(y)), a); }
}

/// <summary>The team on the ground: three machines with work of their own, that take what he hands them and now and then need a hand themselves.</summary>
public partial class LandCrew : Node3D
{
    public LandVisit Visit = null!; public sealed class Ask { public string Kind = "", Head = "", Sub = ""; public LandMachine Who = null!; public LandThing? What; public float Left; public LandHud.Mark Mark = null!; } public Ask? Asking { get; private set; }
    sealed class Hand { public LandMachine M = null!; public float Busy; public string Doing = "work"; public int Load; public LandThing? Dig; public float Dug; public LandHud.Mark Mark = null!; } readonly List<Hand> _h = new(); float _next, _t; int _asked; bool _home, _helping; readonly RandomNumberGenerator _r = new(); LandingOrder _o = null!; 
    /// <summary>How far the nearest of them is.</summary>
    public float Nearest(Vector3 f) { float b = 1e9f; foreach (var h in _h) b = Mathf.Min(b, h.M.Where.DistanceTo(f)); return b; }
    public IReadOnlyList<LandMachine> Machines => _h.Select(x => x.M).ToList();

    public void Start(LandingOrder o)
    {
        _o = o; _r.Seed = o.GroundSeed; var d = Visit.Run.Data.Crew; _next = d.AskFirst; var spots = Visit.Places.OrderBy(p => p.X * p.X + p.Z * p.Z).ToList(); for (int i = 0; i < d.Count; i++) { var m = LandMachine.Make(Visit.World, i + 1); AddChild(m); var p = spots.Count > 0 ? spots[i % spots.Count] : null; var at = p == null ? new Vector3(12 + i * 6, 0, 14) : Dry(new Vector3(p.X * 0.62f, 0, p.Z * 0.62f), 14); m.Place(at, new Vector3(_r.Randfn(), 0, _r.Randfn())); m.Pace = d.Walk; var h = new Hand { M = m, Busy = _r.RandfRange(4, 14) }; m.Use.Used = () => _ = Used(h); _h.Add(h); }
    }
    public void Marks() { foreach (var h in _h) { h.Mark = new LandHud.Mark { Shape = 3, Tint = Hud.Pale, Text = "The team" }; Visit.Sight.Marks.Add(h.Mark); } Vector3 Lander() => Visit.Craft.Seat.GlobalPosition + new Vector3(0, 3.4f, 0); Visit.Sight.Marks.Add(new LandHud.Mark { Shape = 2, Tint = Hud.Amber, Text = "Lander", At = Lander(), On = Lander, Always = true, Way = true }); }
    Vector3 Dry(Vector3 at, float round) { var R = Visit.World.Land; for (int i = 0; i < 200; i++) { float a = _r.Randf() * 6.28f, q = _r.Randf() * round; var p = at + new Vector3(Mathf.Cos(a) * q, 0, Mathf.Sin(a) * q); var (gx, gz) = R.Grade(p.X, p.Z, 1.2f); if (gx * gx + gz * gz < 0.16f && R.Pool(p.X, p.Z) == null && (R.Sea < -900 || R.Near(p.X, p.Z) > R.Sea + R.Tide + 0.4f)) return new Vector3(p.X, R.Near(p.X, p.Z), p.Z); } return at with { Y = R.Near(at.X, at.Z) }; }
    void Send(Hand h, Vector3 to) { var w = Visit.Way.Find(h.M.Where.X, h.M.Where.Z, to.X, to.Z); if (w.Count == 0) w.Add((to.X, to.Z)); h.M.Go(w); }
    /// <summary>The weather is turning: everyone back to the lander.</summary>
    public void Home() { _home = true; End(false); int i = 0; foreach (var h in _h) { h.Doing = "home"; h.M.Drilling = 0; h.M.Stuck = false; h.M.Pace = 1.9f; Send(h, new Vector3(-4 + 4 * i++, 0, 9)); } }
    /// <summary>He has read something that lies too deep for a hand: the nearest of them goes to it.</summary>
    public void Wanted(LandThing t) { if (_home || _h.Any(h => h.Dig == t)) return; var h = _h.Where(x => x.Dig == null && !x.M.Stuck).OrderBy(x => x.M.Where.DistanceSquaredTo(t.GlobalPosition)).FirstOrDefault(); if (h == null) return; h.Dig = t; h.Dug = 0; h.Doing = "dig"; Send(h, t.GlobalPosition + (h.M.Where - t.GlobalPosition).Normalized() * 0.4f); LandTalk.Any("ld_crew_dig"); }

    public override void _Process(double delta)
    {
        if (Visit.Run == null || !Visit.IsInsideTree() || Visit.Sight == null) return; float d = Mathf.Min((float)delta, 0.05f); _t += d; var run = Visit.Run; var feet = Noah.I != null ? Visit.Feet : Vector3.Zero; if (_h.Count > 0 && _h[0].Mark == null) Marks();
        foreach (var h in _h)
        {
            h.Mark.At = h.M.Where + new Vector3(0, 0.75f, 0); float near = h.M.Where.DistanceTo(feet); h.M.Watch = near < 11 ? Noah.I!.Eye.GlobalPosition : null; h.M.Use.Enabled = near < 4 && !_helping && (run.Carried.Count > 0 && h.Doing != "away" || Asking?.Who == h.M || h.Doing == "dig" && h.M.Drilling > 0); h.M.Use.Label = Asking?.Who == h.M ? Asking.Kind == "free" ? "Free its leg" : "Hold the drill true" : h.Doing == "dig" && h.M.Drilling > 0 ? "Hold the drill true" : $"Hand over {(run.Carried.Count == 1 ? "the find" : $"all {run.Carried.Count}")}";
            if (near < 3.2f && h.Doing == "work" && h.M.Arrived == false && run.Carried.Count > 0) h.M.Halt();
            switch (h.Doing)
            {
                case "work": if (!h.M.Arrived || h.M.Stuck) break; if ((h.Busy -= d) > 0) { h.M.Drilling = h.Busy is > 4 and < 9 ? 1 : 0; break; } h.Busy = _r.RandfRange(9, 22); var p = Visit.Places.Count > 0 ? Visit.Places[_r.RandiRange(0, Visit.Places.Count - 1)] : null; var c = p == null ? h.M.Where : h.M.Where.Lerp(new Vector3(p.X, 0, p.Z), 0.25f); if (new Vector2(c.X, c.Z).Length() > 260) c *= 0.6f; h.M.Drilling = 0; Send(h, Dry(c, 16)); break;
                case "dig": if (h.Dig == null || h.Dig.Spot.Gone) { h.Dig = null; h.M.Drilling = 0; h.Doing = "work"; break; } if (!h.M.Arrived) break; h.M.Drilling = 1; h.Dug += d / 46; if (h.Dug >= 1) Out(h); break;
                case "away": if (h.M.Arrived) { h.Busy -= d; if (h.Busy < 0) { h.Load = 0; h.Doing = "work"; h.M.Pace = run.Data.Crew.Walk; } } break;
            }
        }
        // one of them calls for him
        if (Asking is { } a) { a.Mark.At = a.Who.Where + new Vector3(0, 1.2f, 0); if (!_helping && (a.Left -= d) < 0) { LandTalk.Any("ld_ask_late"); End(false); } }
        else if (!_home && run.Time > _next && _asked < run.Data.Crew.AskMost && run.Stage < LandStage.Worse && !Visit.Busy) { var h = _h.Where(x => x.Doing == "work").OrderBy(x => Mathf.Abs(x.M.Where.DistanceTo(feet) - 45)).FirstOrDefault(); if (h != null) Ask_(h, _asked % 2 == 0); }
    }
    void Ask_(Hand h, bool free)
    {
        var run = Visit.Run; var feet = Visit.Feet; _asked++; _next = (float)run.Time + run.Data.Crew.AskEvery; h.M.Halt(); h.M.Drilling = free ? 0 : 1; h.M.Stuck = true; Asking = new Ask { Kind = free ? "free" : "hold", Who = h.M, Left = run.Data.Crew.AskWait, Head = free ? "One of the team is caught" : "The drill is walking off its mark", Sub = free ? "Free its leg, and what it found goes up" : "Hold it true, and the core goes up", Mark = new LandHud.Mark { Shape = 3, Tint = Hud.Amber, Text = "Needs a hand", Always = true } }; Visit.Sight.Marks.Add(Asking.Mark); if (free && Visit.World.Stone(_asked) is { } st) h.M.Trap(st.Item1, st.Item2, 0.58f, feet); LandTalk.Any(free ? "ld_ask_free" : "ld_ask_hold", true); Sfx.I.Play("land_call", -4);
    }
    /// <summary>For tests: this one needs a hand now, and he gives it.</summary>
    public void Call(LandMachine m, bool free) { End(false); if (_h.Find(x => x.M == m) is { } h) { h.Doing = "work"; Ask_(h, free); } } public Task Help(LandMachine m) => _h.Find(x => x.M == m) is { } h ? Used(h) : Task.CompletedTask;
    void End(bool done) { if (Asking is not { } a) return; Visit.Sight.Marks.Remove(a.Mark); a.Who.Shed(); a.Who.Stuck = false; a.Who.Drilling = 0; Asking = null; if (_h.Find(x => x.M == a.Who) is { } h) h.Busy = 3; }
    void Out(Hand h) { var t = h.Dig!; h.Dig = null; h.M.Drilling = 0; Visit.Dug(t); Sfx.I.Play("land_stow", -4); Hud.I.Toast("The team has it, and it is safe", 4); LandTalk.Any("ld_dug", true); h.Doing = "work"; h.Busy = 6; }

    async Task Used(Hand h)
    {
        var run = Visit.Run; if (Asking?.Who != h.M && !(h.Doing == "dig" && h.M.Drilling > 0)) { if (run.Carried.Count == 0) return; LandDid.Now("hand"); int n = Visit.HandOver(); h.Load += n; h.Doing = "away"; h.Busy = 6; h.M.Pace = 1.7f; Send(h, new Vector3(3.4f, 0, 8.5f)); LandTalk.Any("ld_handed", true); return; }
        _helping = true; bool ok = Asking is { Kind: "free" } q && q.Who == h.M ? await Free(h) : await Hold(h); _helping = false; if (!ok) return; if (h.Doing == "dig") { Out(h); return; }
        var sd = Visit.Kinds; var g = new Rng(Rng.Mix(_o.GroundSeed, "gift" + _asked)); var terr = sd.Terrains.FirstOrDefault(t => t.Id == _o.Site.Terrain) ?? sd.Terrains.First(t => t.World == _o.Site.World); var kind = sd.Kind(_o.Site.Kind) ?? sd.Kinds.First(k => k.World == _o.Site.World); var f = SiteMaker.MakeFind(_o.Site, terr, kind, g.Chance(0.6) ? Nature.Useful : Nature.Inert, 2, false, sd, g); f.Deep = false; run.Reward(f); Hud.I.Toast("What it found is on its way up", 4); LandTalk.Any("ld_helped", true); End(true);
    }
    /// <summary>Its leg is under a stone: get a grip and pull, and keep pulling.</summary>
    async Task<bool> Free(Hand h)
    {
        var n = Noah.I; var m = h.M; n.CanMove = n.CanLook = false; LandSign.NoAsk(); float k = 0, t = 0; var at = m.Stone?.GlobalPosition ?? m.Where; var from = n.GlobalPosition; var back = (from - at) with { Y = 0 }; back = (back.Normalized() + m.StoneOut * 1.1f).Normalized(); var stand = at + back * 0.74f; stand.Y = Mathf.Max(Visit.World.Land.Near(stand.X, stand.Z), from.Y - 0.5f);
        float yaw0 = n.Look.X, turn = Mathf.AngleDifference(yaw0, Mathf.Atan2(back.X, back.Z)); Visit.Lend(() => { var s = m.Stone?.GlobalPosition ?? at; return (s + new Vector3(0, 0.08f, 0), s + back * m.StoneWide * 0.36f + new Vector3(0, m.StoneWide * 0.02f, 0), -back * 0.75f + new Vector3(0, -0.55f, 0), "grip", 0.72f); });
        if (n.Behind) n.Body.Take("crouch", new Transform3D(Basis.LookingAt(-back, Vector3.Up), stand), 0.4f); for (float u = 0; u < 1; u += LandTime.Of(this) / 0.45f) { float e = u * u * (3 - 2 * u); n.GlobalPosition = from.Lerp(stand, e); n.Look = new Vector2(yaw0 + turn * e, Mathf.Lerp(n.Look.Y, -0.45f, e * 0.3f)); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); } LandKeys.Clear_();
        while (k < 1 && IsInsideTree() && Visit.Run.End == null) { float d = LandTime.Of(this); t += d; k = LandKeys.Held ? k + d / 2.6f : Mathf.Max(0, k - d * 0.5f); m.Heave(k); LandSign.Ask(Hud.Click, "Hold to lift"); Visit.Sight.Reading = k; Visit.Sight.Raised = 1; Visit.Sight.Aim = h.M.Where; n.Tremor = k * 0.004f; if (LandKeys.Stop && t > 0.6f && !LandKeys.Held) break; await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        LandSign.NoAsk(); Visit.Lend(null); if (n.Behind) n.Body.Free(0.4f); if (k < 1) m.Heave(0); Visit.Sight.Reading = 0; Visit.Sight.Aim = null; n.Tremor = 0; n.CanMove = n.CanLook = true; if (k >= 1) { Sfx.I.Play("land_freed", -4); return true; } return false;
    }
    /// <summary>The drill wanders: lean against it with the mouse and keep the bubble in the ring until the core is out.</summary>
    async Task<bool> Hold(Hand h) { var n = Noah.I; n.CanMove = n.CanLook = false; var m = h.M;
        // between two of its legs, a hand on its back
        var side = (n.GlobalPosition - m.Where) with { Y = 0 }; float a = m.Facing.SignedAngleTo(side.Normalized(), Vector3.Up), at = new[] { 0f, 67.5f, -67.5f, 112.5f, -112.5f, 180f }.Select(q => Mathf.DegToRad(q)).OrderBy(q => Mathf.Abs(Mathf.AngleDifference(a, q))).First(); var to = m.Facing.Rotated(Vector3.Up, at).Normalized(); var from = n.GlobalPosition; var stand = m.Where + to * 1.28f; stand.Y = Mathf.Max(Visit.World.Land.Near(stand.X, stand.Z), from.Y - 0.5f); float yaw0 = n.Look.X, turn = Mathf.AngleDifference(yaw0, Mathf.Atan2(to.X, to.Z));
        Visit.Lend(() => { var o = m.Body.GlobalPosition; return (o + new Vector3(0, 0.40f, 0) - to * 0.25f, o + new Vector3(0, 0.24f, 0) + to * 0.42f, -to * 0.9f + new Vector3(0, -0.30f, 0), "rest_on", 0.30f); }); for (float u = 0; u < 1; u += LandTime.Of(this) / 0.5f) { float e = u * u * (3 - 2 * u); n.GlobalPosition = from.Lerp(stand, e); n.Look = new Vector2(yaw0 + turn * e, Mathf.Lerp(n.Look.Y, -0.45f, e * 0.3f)); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        bool ok = await Steady(Visit.Sight, h.M, this, () => Visit.Run.End != null, 5.5f, LandKeys.Auto); Visit.Lend(null); n.Tremor = 0; n.CanMove = n.CanLook = true; return ok; }
    /// <summary>The same for whoever holds it: seconds is how long it takes when it is held well.</summary>
    public static async Task<bool> Steady(LandHud sight, LandMachine m, Node who, Func<bool> stop, float seconds, bool auto)
    {
        float k = 0, t = 0, wob = GD.Randf() * 9; var bub = Vector2.Zero; var vel = Vector2.Zero; m.Drilling = 1; sight.Bubble = true; while (k < 1 && who.IsInsideTree() && !stop())
        {
            float d = Mathf.Min(LandTime.Of(who), 0.05f); t += d; wob += d; var push = new Vector2(Mathf.Sin(wob * 1.3f) + 0.7f * Mathf.Sin(wob * 2.9f + 1), Mathf.Cos(wob * 1.1f + 2) + 0.7f * Mathf.Sin(wob * 2.3f)) * 1.9f; var hand = auto ? -bub * 9 : Input.GetLastMouseVelocity() * 0.004f + Input.GetVector(Nm.Of("left"), Nm.Of("right"), Nm.Of("fwd"), Nm.Of("back")) * 4.2f + Input.GetVector(Nm.Of("look_left"), Nm.Of("look_right"), Nm.Of("look_up"), Nm.Of("look_down")) * 4.2f; vel += (push + hand - vel * 2.4f + bub * 1.5f) * d; bub += vel * d; if (bub.Length() > 1) { bub = bub.Normalized(); vel *= 0.4f; }
            bool good = bub.Length() < 0.42f; k = Mathf.Clamp(k + d * (good ? 1 / seconds : -0.12f), 0, 1); sight.BubbleAt = bub; sight.BubbleDone = k; if (Noah.I != null) Noah.I.Tremor = good ? 0.0012f : 0.0045f; LandSign.Ask("Mouse", "Keep the drill true"); if (t > 0.6f && !auto && Input.IsActionJustPressed(Nm.Of("use"))) break; await who.ToSignal(who.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        LandSign.NoAsk(); if (IsInstanceValid(sight)) sight.Bubble = false; if (IsInstanceValid(m)) m.Drilling = 0; return k >= 1;
    }
}

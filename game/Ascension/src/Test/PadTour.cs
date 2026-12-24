using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>
/// "--padtour 1 --play 1 --pad 1": everything beside the story, with a controller and nothing else, from the save kept at the cruise: walking and hurrying, looking, over his shoulder, map and sled, the ship from outside,
/// the menu and its pages, the chair and radio in his room, a bench, the telescope. It also checks that one press never does two things.
/// </summary>
public partial class PadTour : Node
{
    int _bad; static Noah N => Noah.I; static Ark A => Ark.I!;
    void Check(string what, bool ok, string more = "") { Drive.Log($"{(ok ? "pass" : "PROBLEM")}  {what}{(more == "" ? "" : "  · " + more)}"); if (!ok) _bad++; }
    Task Wait(double s) => FakePad.Pause(this, s); Task Cap(string n) => Drive.Cap(this, "pad_" + n); Task Press(JoyButton b) => FakePad.Press(this, b);
    async Task<bool> Until(Func<bool> f, double most) { for (double t = 0; t < most; t += 0.05) { if (f()) return true; await Wait(0.05); } return f(); }
    async Task<bool> Ride(string to) { ShipMap.Ride(to); await Wait(0.5); bool ok = await Until(() => N.HasControl && !Director.I.Busy, 8); await Wait(1); return ok; }
    /// <summary>Go there and press A. Where something stands in the straight way he is put there: how he walks round it is the playthrough's business.</summary>
    async Task<bool> Use(string place, string name) { var u = UsePoint.All.FirstOrDefault(x => A.Places[place].IsAncestorOf(x) && x.Name == "use_" + name); if (u == null) { Check($"there is a use_{name} in {place}", false); return false; } var from = A.Places[place].GlobalPosition; bool near = await FakePad.Go(this, u.GlobalPosition, 1.1f, 5); if (!near) { N.Place(u.GlobalPosition with { Y = N.GlobalPosition.Y + 0.02f }, 0); await Wait(0.3); } bool ok = await FakePad.Use(this, u); Check($"A at '{u.Label}'", ok, near ? "" : $"stood {N.GlobalPosition.DistanceTo(u.GlobalPosition):0.0} m away"); return ok; }

    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always; try { await Go(); } catch (Exception e) { Check("no errors", false, e.ToString()); }
        FakePad.Rest(); Drive.Finish(this, $"PAD TOUR DONE, {(_bad == 0 ? "ALL PASS" : _bad + " FAILED")}");
    }
    async Task Go()
    {
        var from = ProjectSettings.GlobalizePath("user://snap_Cruise.json"); if (File.Exists(from)) File.Copy(from, ProjectSettings.GlobalizePath("user://save.json"), true); await Wait(5);
        // the title
        await FakePad.Flick(this, Vector2.Down); Check("the game knows it is a controller", Pads.On, Pads.Cap("use")); await Cap("title"); Check("there is a game to go on with", Game.HasSave); await FakePad.Flick(this, Vector2.Up); await Press(JoyButton.A); Check("A goes on with it", await Until(() => ArkScene.I != null && Ark.I is { Here: not "" } && !Director.I.Busy, 40)); await Wait(4);
        if (N.AtStation) { await Press(JoyButton.B); await Until(() => N.HasControl, 12); } Check("he stands", N.HasControl); await Ride("fibre_arch");
        // walking
        double w = N.Walked; FakePad.Left(new Vector2(0, -1)); await Wait(1.5); double slow = N.Walked - w; await Press(JoyButton.LeftStick); w = N.Walked; await Wait(1.2); double fast = N.Walked - w; Check("the left stick walks", slow > 1.4, $"{slow:0.0} m in 1.5 s"); Check("pressed once, it makes him hurry", fast / 1.3 > slow / 1.5 * 1.3 && Pads.Hurry, $"{fast:0.0} m in 1.2 s"); FakePad.Left(Vector2.Zero); await Wait(0.4); Check("and he walks again after he has stood still", !Pads.Hurry); w = N.Walked; await Wait(0.5); Check("a stick at rest does not move him", N.Walked - w < 0.03);
        var l = N.Look; await Wait(0.6); Check("nor turn him", N.Look.DistanceTo(l) < 0.01f, $"{N.Look.DistanceTo(l):0.000}"); FakePad.Right(new Vector2(0.5f, 0)); await Wait(0.8); float half = Mathf.Abs(N.Look.X - l.X); l = N.Look; FakePad.Right(new Vector2(1, 0)); await Wait(0.8); float full = Mathf.Abs(N.Look.X - l.X); FakePad.Rest(); Check("half a push turns him slowly, a full one fast", half > 0.15f && full > half * 2.6f, $"{Mathf.RadToDeg(half) / 0.8f:0} and {Mathf.RadToDeg(full) / 0.8f:0} degrees a second"); await Wait(0.2);
        bool behind = N.Behind; await Press(JoyButton.RightStick); await Wait(0.8); await Cap("behind"); Check("the right stick pressed looks over his shoulder", N.Behind != behind); await Press(JoyButton.RightStick); await Wait(0.6); Check("and back", N.Behind == behind);
        // the map
        int uses = N.Uses; await Press(JoyButton.Back); await Wait(1); Check("the View button opens the map", ShipMap.I!.Shown); await FakePad.Tap(this, JoyButton.DpadRight); await Wait(0.2); await FakePad.Flick(this, Vector2.Right); await Wait(0.3); await Cap("map"); await Press(JoyButton.B); await Wait(0.5); Check("B closes it", !ShipMap.I.Shown && N.HasControl); var was = A.Here; await Press(JoyButton.Back); await Wait(0.8); await FakePad.Flick(this, Vector2.Right); await FakePad.Flick(this, Vector2.Right); await Press(JoyButton.A); await Wait(0.6); Check("A rides the sled", await Until(() => N.HasControl && A.Here != was, 8), $"{was} to {A.Here}"); Check("and does nothing else", N.Uses == uses); await Wait(1);
        // outside
        await Press(JoyButton.Y); await Until(() => Outside.I!.On, 3); await Wait(1); Check("Y shows the ship from outside", Outside.I!.On); FakePad.Right(new Vector2(0.9f, -0.2f)); await Wait(0.8); FakePad.Rest(); await Cap("outside"); await Press(JoyButton.B); await Until(() => !Outside.I.On, 3); await Wait(1); Check("B comes back in", !Outside.I.On && N.HasControl);
        // the menu
        await Ride("cabin"); await Use("cabin", "chair"); await Until(() => N.AtStation, 2); await Wait(5.5); var chair = (Cabin)A.Places["cabin"]; await Press(JoyButton.Start); await Wait(0.8); Check("the Menu button stops the game", GetTree().Paused); await FakePad.Tap(this, JoyButton.DpadDown); await FakePad.Flick(this, Vector2.Down); await Cap("menu"); await Press(JoyButton.A); await Wait(0.6); await Cap("controls"); await Press(JoyButton.B); await Wait(0.4); Check("B goes a page back and the game still stands", GetTree().Paused);
        await FakePad.Flick(this, Vector2.Down); await Press(JoyButton.A); await Wait(0.5); bool shakes = Settings.Rumble; for (int i = 0; i < 9; i++) await FakePad.Tap(this, JoyButton.DpadDown); await Cap("settings"); await FakePad.Tap(this, JoyButton.DpadRight); Check("the cross changes a setting", Settings.Rumble != shakes); await FakePad.Tap(this, JoyButton.DpadRight); Check("and back", Settings.Rumble == shakes); await Press(JoyButton.B); await Wait(0.3); await Press(JoyButton.B); await Wait(0.6); Check("B on the first page goes on with the game", !GetTree().Paused); Check("and does not make him stand up", N.AtStation);
        // his chair and the radio
        float turned = chair.ChairTurn; FakePad.Left(new Vector2(1, 0)); await Wait(1.2); FakePad.Rest(); Check("the left stick turns the chair", Mathf.Abs(Mathf.AngleDifference(turned, chair.ChairTurn)) > 0.25f, $"{Mathf.RadToDeg(Mathf.AngleDifference(turned, chair.ChairTurn)):0} degrees"); int st = chair.Station; await Cap("chair");
        for (double t = 0; t < 14 && chair.Station == st; t += 0.05) { var r = chair.At("radio").Origin; var c = N.Eye.GlobalTransform; var v = c.Basis.Inverse() * (r - c.Origin); float yaw = Mathf.Atan2(v.X, -v.Z), pit = Mathf.Atan2(v.Y, new Vector2(v.X, v.Z).Length()); if (Mathf.Abs(yaw) > 0.9f) { FakePad.Left(new Vector2(Mathf.Sign(yaw), 0)); FakePad.Right(Vector2.Zero); } else { FakePad.Left(Vector2.Zero); FakePad.Right(new Vector2(FakePad.Need(yaw * 2), FakePad.Need(-pit * 2))); } if (Mathf.Abs(yaw) + Mathf.Abs(pit) < 0.1f) { FakePad.Rest(); await Cap("radio"); await Press(JoyButton.A); } await Wait(0.05); } FakePad.Rest(); Check("A works the radio", chair.Station != st, $"{st} to {chair.Station}");
        await Press(JoyButton.B); Check("B stands up", await Until(() => N.HasControl, 8)); await Wait(0.6);
        // one press, one thing: he stands before something he can use, opens the menu and closes it with A
        var bunk = UsePoint.All.First(x => A.Places["cabin"].IsAncestorOf(x) && x.Name == "use_chair"); await FakePad.Go(this, bunk.GlobalPosition, 1.1f, 6); for (double t = 0; t < 4 && N.Aimed == null; t += 0.05) { FakePad.LookAt(bunk.Hand?.Origin ?? bunk.GlobalPosition + new Vector3(0, 1.2f, 0), 0.016f); await Wait(0.016); } FakePad.Rest(); uses = N.Uses; Check("he looks at something he can use", N.Aimed != null, N.Aimed?.Label ?? ""); await Cap("prompt"); await Press(JoyButton.Start); await Wait(0.7); await Press(JoyButton.A); await Wait(0.7); Check("A on 'Carry on' closes the menu and does not take what is behind it", !GetTree().Paused && N.Uses == uses && N.HasControl);
        // a quiet look, the telescope and its bench
        await Ride("crawler_bay"); if (await Use("crawler_bay", "dock")) { await Wait(1.6); await Cap("dock"); await Press(JoyButton.B); Check("B steps back from it", await Until(() => N.HasControl, 4)); }
        foreach (var (key, m) in A.Places.Where(p => p.Value is Gallery).ToList())
        {
            await Ride(key); var g = (Gallery)m; if (await Use(key, "scope")) { Check("his eye is at the glass", await Until(() => g.Telescope.Inside, 8)); await Wait(0.8); float p = g.Telescope.Power; var to = g.Telescope.Towards; FakePad.Triggers(0, 1); await Wait(0.9); FakePad.Triggers(0, 0); await Wait(0.8); float closer = g.Telescope.Power; Check("the right trigger brings it closer", closer > p * 1.3f, $"{p:0.0} to {closer:0.0}"); FakePad.Triggers(1, 0); await Wait(0.9); FakePad.Triggers(0, 0); await Wait(0.8); Check("the left one takes it back", g.Telescope.Power < closer * 0.8f, $"{g.Telescope.Power:0.0}"); FakePad.Right(new Vector2(-0.9f, 0.1f)); await Wait(0.8); FakePad.Rest(); await Wait(0.4); Check("the stick turns it", g.Telescope.Towards.AngleTo(to) > 0.05f); await Cap("scope"); await Press(JoyButton.B); Check("B takes his eye away", await Until(() => N.HasControl, 8)); await Wait(0.8); }
            if (await Use(key, "bench")) { await Until(() => g.Seat.Active, 3); await Wait(1.8); await Cap("bench"); await Press(JoyButton.B); Check("B gets him up from the bench", await Until(() => N.HasControl, 6)); await Wait(0.8); } break;
        }
        // the bed: with nothing to sleep towards he only rests
        await Ride("cabin"); if (await Use("cabin", "bunk")) { await Until(() => Sleeper.I!.Active, 3); bool asleep = await Until(() => Sleeper.I!.Asleep, 22); await Wait(3); await Cap("bed"); await Press(JoyButton.B); Check(asleep ? "B wakes him" : "B gets him up", await Until(() => !Sleeper.I!.Active && N.HasControl, 16)); }
        Check("he can still walk", N.HasControl && N.IsOnFloor());
    }
}

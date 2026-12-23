using Ascension.Core;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>
/// Plays the survey table in the ship by script, at real speed, and writes down what comes out of the loudspeakers, so that every sound of it can be measured against the room it is heard in:
///   -- --scene scenes/ark.tscn --stage Survey --at lab --tableear 1 [--part hands|crew|small|jars|world]        (headless, no --fixed-fps)
/// Leaves tear_PART_Master.wav, _Fx, _Ui and _Ship.wav in captures (or in --out) and tear_PART.txt with the second at which each thing happened. art/ears_table.py reads them.
/// </summary>
public partial class TableEar : Node
{
    static SurveyTable T => SurveyTable.I!; static SurveyDirector D => SurveyDirector.I!; static SurveyRules R => D.R; readonly System.Text.StringBuilder _log = new(); ulong _t0; Vector2 _ptr; bool _down;
    async Task Frame() { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (!IsInsideTree()) throw new OperationCanceledException(); }
    async Task Wait(double s) { ulong t = Time.GetTicksMsec(); while (Time.GetTicksMsec() - t < s * 1000) await Frame(); }
    async Task<bool> Until(Func<bool> f, double most) { ulong t = Time.GetTicksMsec(); while (Time.GetTicksMsec() - t < most * 1000) { if (f()) return true; await Frame(); } return f(); }
    void Mark(string what) { _log.AppendLine($"{(Time.GetTicksMsec() - _t0) / 1000.0:0.00} {what}"); GD.Print($"[tear] {what}"); }
    static void Send(InputEvent e) => Input.ParseInputEvent(e);
    void Aim(Vector2 p) { Send(new InputEventMouseMotion { Position = p, GlobalPosition = p, Relative = p - _ptr + new Vector2(1, 0), ButtonMask = _down ? MouseButtonMask.Left : 0 }); _ptr = p; }
    void Grip(bool down) { _down = down; Send(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down, Position = _ptr, GlobalPosition = _ptr }); }
    async Task Drag(Vector2 a, Vector2 b, double s) { Aim(a); await Wait(0.15); Grip(true); await Wait(0.05); ulong t = Time.GetTicksMsec(); while (Time.GetTicksMsec() - t < s * 1000) { float k = (float)((Time.GetTicksMsec() - t) / (s * 1000)); Aim(a.Lerp(b, k * k * (3 - 2 * k))); await Frame(); } Grip(false); }
    SiteState? Best(int skip = 0) => R.Here.Sites.Where(s => R.StageOf(s) == Found.Landing && s.Finds.Count > 0 && R.TeamAt(s.Id) == null).OrderByDescending(s => s.Finds.Count).Skip(skip).FirstOrDefault();
    void Run(double days) { for (double d = 0; d < days; d += 0.25) { Game.I.S.Clock.Days += 0.25; R.Tick(); R.Notes.Clear(); } }
    void Know(int passes) { for (int i = 0; i < passes; i++) { R.StartScan((Scan)new[] { 0, 3, 1, 2 }[i % 4]); for (double q = 0; q < 30 && R.Busy; q += 0.25) Run(0.25); } R.Notes.Clear(); }

    public override async void _Ready()
    {
        string part = Shot.I.Arg("part", "hands"), to = Shot.I.Arg("out") is { Length: > 0 } o ? o : ProjectSettings.GlobalizePath("res://captures"); string[] buses = { "Master", "Fx", "Ui", "Ship" }; var rec = new AudioEffectRecord[4];
        try
        {
            ulong w0 = Time.GetTicksMsec(); while (!(Noah.I != null && Noah.I.HasControl && Ark.I!.Here == "lab_windows" && SurveyDirector.I is { Begun: true } && SurveyTable.I != null) && Time.GetTicksMsec() - w0 < 90000) await Frame();
            D.Speak = part == "talk"; Sfx.I.Music("", 0.1f); Game.I.S.Stores.Fuel = 90; for (int i = 0; i < 4; i++) { rec[i] = new AudioEffectRecord { Format = AudioStreamWav.FormatEnum.Format16Bits }; AudioServer.AddBusEffect(AudioServer.GetBusIndex(buses[i]), rec[i]); rec[i].SetRecordingActive(true); }
            _t0 = Time.GetTicksMsec(); _log.AppendLine("gain " + string.Join(' ', buses.Select(b => $"{b}={AudioServer.GetBusVolumeDb(AudioServer.GetBusIndex(b)):0.0}"))); Sfx.Told = (cue, db, where) => _log.AppendLine($"  {(Time.GetTicksMsec() - _t0) / 1000.0:0.00} . {cue} {db:0} dB, {where}"); if (part != "hands") { Know(6); } await Wait(part == "hands" ? 6 : 4.5); Mark("take"); T.Take(); await Until(() => T.Active && T.Sheet.Offers("lens0"), 8); await Wait(3);
            switch (part)
            {
                case "hands":
                    Mark("rest"); await Wait(4); Mark("turn"); await Drag(new Vector2(900, 500), new Vector2(1180, 560), 0.9); await Wait(2); Mark("turn"); await Drag(new Vector2(1100, 470), new Vector2(760, 520), 0.7); await Wait(2.5);
                    for (int i = 0; i < 4; i++) { Mark("lens" + i); T.Sheet.Press("lens" + i); await Wait(0.8); if (i == 1) { Mark("lens_back"); T.PutBack(); await Wait(1); Mark("lens1"); T.Sheet.Press("lens1"); await Wait(0.8); } Mark("swing"); await Drag(new Vector2(820, 470 + 20 * i), new Vector2(1130, 430 + 60 * i), 1.8); Mark("run" + i); await Wait(0.4); await Until(() => R.S.Scanning == null, 12); Mark("read"); await Wait(2.2); }
                    break;
                case "crew":
                    for (int n = 0; n < 2; n++)
                    {
                        var s = Best()!; Mark("card"); T.Choose(s.Id); await Wait(2); Mark("shut"); T.Shut(); await Wait(1.2); int k = Enumerable.Range(0, 4).First(i => R.S.Craft[i].Status == CraftStatus.Ready); Mark("craft"); T.Sheet.Press("craft" + k); await Wait(1.2); Mark("set"); T.SetOn(s.Id); await Wait(1.6); Mark("send"); T.SendCrew(); await Wait(9.5); Mark("down");
                        Mark("rush"); Send(new InputEventKey { PhysicalKeycode = Godot.Key.Space, Keycode = Godot.Key.Space, Pressed = true }); Aim(new Vector2(960, 1010)); await Until(() => D.Asked, 25); Send(new InputEventKey { PhysicalKeycode = Godot.Key.Space, Keycode = Godot.Key.Space, Pressed = false }); Mark("call"); await Wait(2.5); if (R.TeamAt(s.Id) is { Phase: TeamPhase.Deciding } t) R.Choose(t.Id, 0); if (R.TeamAt(s.Id) is { } u) { u.Phase = TeamPhase.Calling; u.Event = ""; } T.Choose(s.Id); await Wait(0.6); Mark("up"); T.Order(Order.PullOut); await Wait(10.5); if (n == 0) { Mark("home"); await Wait(1.5); }
                    }
                    break;
                case "small":
                    {
                        var s = Best()!; TableGround.Always = true; T.Choose(s.Id); await Wait(1); Mark("scout"); T.Scout(); var g = T.Relief; await Until(() => g.Open && !g.Waiting && g.Show > 0, 60); Mark("rise"); await Until(() => g.Show >= 1, 5); ulong t1 = Time.GetTicksMsec(); while (g.Scout != null && Time.GetTicksMsec() - t1 < 34000) { var p = g.Plan!; var q = p.Spots.Where(v => !v.Seen).OrderBy(v => GroundPlan.Dist(v.X, v.Z, g.Scout.X, g.Scout.Z)).FirstOrDefault(); var b = p.Perils.FirstOrDefault(v => !v.Known); g.Steer = q != null ? new Vector2(q.X, q.Z) : b != null ? new Vector2(b.X, b.Z) : new Vector2(0, 40); await Frame(); } Mark("off"); g.CallOff(); await Until(() => !g.Open, 6); await Wait(2); T.Shut();
                        R.Launch(s.Id, R.S.Craft.First(c => c.Status == CraftStatus.Ready).Id); Run(60); if (R.TeamAt(s.Id) is { } u) { u.Phase = TeamPhase.Calling; u.Event = ""; } T.Choose(s.Id); await Wait(1.5); Mark("guide"); T.Guide(); await Until(() => g.Open && !g.Waiting && g.Show >= 1, 60); Mark("crawl"); t1 = Time.GetTicksMsec(); while (g.Crawl is { } c && Time.GetTicksMsec() - t1 < 30000) { var p = g.Plan!; var q = p.Spots.Where(v => !c.Taken.Contains(v)).OrderBy(v => GroundPlan.Dist(v.X, v.Z, 0, 0)).FirstOrDefault(); float x = q?.X ?? 0, z = q?.Z ?? 0; g.Steer = GroundPlan.Dist(x, z, c.X, c.Z) < p.R * 0.026f ? null : new Vector2(x, z); await Frame(); } Mark("off"); g.CallOff(); await Until(() => !g.Open, 6); await Wait(2);
                        break;
                    }
                case "jars":
                    string[] kinds = { "tide_skin", "lean_frond", "ash_seed", "ice_choir", "night_bell" }; for (int i = 0; i < 5; i++) { var kd = R.Data.Kind(kinds[i]); if (kd == null) { Mark("no " + kinds[i]); continue; } R.S.Cradles[i < 3 ? 0 : 1].Pieces.Add(new LifePiece { Kind = kd.Id, Name = kd.Name, Form = kd.Form, World = kd.World, Vigour = 0.7, Look = (ulong)(77 + i) }); await Wait(0.3); int w = (int)kd.Want; Mark("fill" + w); T.Voice.Fill(w); await Wait(7); }
                    break;
                case "world": Mark("card"); T.ChooseWorld(1); await Wait(1.5); Mark("go"); T.Travel(); await Until(() => R.S.HeadingFor < 0, 20); Mark("there"); await Wait(4); break;
            }
            Mark("leave"); T.Close(); await Wait(3.5); Mark("end");
        }
        catch (OperationCanceledException) { return; }
        catch (Exception e) { Mark("PROBLEM " + e); }
        for (int i = 0; i < 4; i++) if (rec[i] is { } x) { x.SetRecordingActive(false); x.GetRecording()?.SaveToWav($"{to}/tear_{part}_{buses[i]}.wav"); }
        File.WriteAllText($"{to}/tear_{part}.txt", _log.ToString()); Sfx.Told = null; GetTree().Quit();
    }
}

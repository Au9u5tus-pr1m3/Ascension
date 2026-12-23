using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>
/// Listens while something goes on, at real speed, bus by bus, and writes down every sound that begins and every change of place. Headless, no --fixed-fps.
///   -- --scene scenes/ark.tscn --stage Free --ears NAME --way glass_bridge,approach,J1,mind_archive [--pace 1.7]     drifts along the path at walking speed without a footstep (--steps 1 leaves them in): steps in loudness between two places show
///   -- --scene scenes/ark.tscn --stage Launch --play 1 --speed 1 --caps 0 --ears NAME --secs 110 [--after 5]          records what the scripted player plays
/// Leaves ears_NAME_Master.wav (and Music, Ship, Fx, Ui) and ears_NAME.txt in --out. art/ears_walk.py reads them.
/// </summary>
public partial class EarWalk : Node
{
    static readonly string[] Buses = { "Master", "Music", "Ship", "Fx", "Ui" }; readonly System.Text.StringBuilder _log = new(); readonly AudioEffectRecord?[] _rec = new AudioEffectRecord?[5]; ulong _t0; string _place = ""; Stage _stage = (Stage)(-1); bool _on;
    async Task Frame() { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (!IsInsideTree()) throw new OperationCanceledException(); }
    async Task Wait(double s) { ulong t = Time.GetTicksMsec(); while (Time.GetTicksMsec() - t < s * 1000) await Frame(); }
    double Now => (Time.GetTicksMsec() - _t0) / 1000.0;
    void Mark(string w) => _log.AppendLine($"{Now:0.00} {w}");
    public override void _Process(double delta)
    {
        if (!_on) return; if (Ark.I is { } a && a.Here != _place) { _place = a.Here; Mark("@" + _place); } if (Game.I.Stage != _stage) { _stage = Game.I.Stage; Mark("#" + _stage); }
    }
    /// <summary>Also when the scripted player ends the game before the time is up.</summary>
    public override void _ExitTree() { if (_on) { Mark("left"); Save(); } }
    void Save()
    {
        _on = false; Sfx.Told = null; Sfx.Deaf = null; string name = Shot.I.Arg("ears"), to = Shot.I.Arg("out") is { Length: > 0 } o ? o : ProjectSettings.GlobalizePath("res://captures");
        for (int i = 0; i < Buses.Length; i++) if (_rec[i] is { } x) { x.SetRecordingActive(false); x.GetRecording()?.SaveToWav($"{to}/ears_{name}_{Buses[i]}.wav"); }
        File.WriteAllText($"{to}/ears_{name}.txt", _log.ToString());
    }
    static List<Vector3> Along(string key)
    {
        var m = Ark.I!.Places[key]; var xf = m.GlobalTransform; var l = new List<Vector3>(); if (m.Mark("path") is { } p && p.Props.TryGetValue("pts", out var pts)) foreach (var q in pts.EnumerateArray()) l.Add(xf * new Vector3((float)q[0].GetDouble(), 0, (float)q[1].GetDouble()));
        else if (key == "glass_bridge") l.AddRange(new[] { xf * new Vector3(0, 0, -7), xf * new Vector3(0, 0, -0.4f) }); else if (key == "cabin") l.AddRange(new[] { xf * new Vector3(-0.35f, 0, 7), xf * new Vector3(-2.6f, 0, 7), xf * new Vector3(-6.2f, 0, 6.6f) }); else if (key == "waking_pod") l.Add(xf * new Vector3(0, 0, -0.8f)); else l.Add(xf.Origin); return l;
    }
    public override async void _Ready()
    {
        var rec = _rec; double secs = Shot.F(Shot.I.Arg("secs", "100")), after = Shot.F(Shot.I.Arg("after", "0")); bool walk = Shot.I.Arg("way") != "";
        try
        {
            ulong w0 = Time.GetTicksMsec(); while (!(Noah.I != null && Ark.I is { } a && a.Here != "" && (!walk || Noah.I.HasControl)) && Time.GetTicksMsec() - w0 < 90000) await Frame(); await Wait(walk ? 2.5 : after); if (walk) { Sfx.I.Music("", 0.1f); Say.I.Clear(); if (Shot.I.Arg("steps") == "") Sfx.Deaf = c => c.StartsWith("step_") || c.StartsWith("cloth"); }
            for (int i = 0; i < Buses.Length; i++) { var x = rec[i] = new AudioEffectRecord { Format = AudioStreamWav.FormatEnum.Format16Bits }; AudioServer.AddBusEffect(AudioServer.GetBusIndex(Buses[i]), x); }
            var way = new List<Vector3>(); if (walk) { var keys = Shot.I.Arg("way").Split(','); var at = Along(keys[0])[0]; foreach (var k in keys) { var l = Along(k); if (l.Count > 1 && l[^1].DistanceTo(at) < l[0].DistanceTo(at)) l.Reverse(); int from = 0; for (int i = 1; i < l.Count; i++) if (l[i].DistanceTo(at) < l[from].DistanceTo(at)) from = i; way.AddRange(l.Skip(from)); at = way[^1]; } Noah.I!.Place(way[0] + new Vector3(0, 0.03f, 0), 0); await Wait(3.5); }
            _t0 = Time.GetTicksMsec(); _on = true; for (int i = 0; i < Buses.Length; i++) { _log.AppendLine($"gain {Buses[i]}={Mix.Now(Buses[i]):0.0}"); rec[i]!.SetRecordingActive(true); } Sfx.Told = (cue, db, where) => _log.AppendLine($"  {Now:0.00} . {cue} {db:0} dB, {where}");
            if (!walk) await Wait(secs);
            else
            {
                float pace = (float)Shot.F(Shot.I.Arg("pace", "1.7")); var n = Noah.I!; for (int i = 1; i < way.Count && Now < secs + 60; i++)
                {
                    var p = way[i - 1]; float len = p.DistanceTo(way[i]), done = 0; ulong last = Time.GetTicksMsec(); while (done < len) { await Frame(); ulong t = Time.GetTicksMsec(); done += (t - last) / 1000f * pace; last = t; var v = (way[i] - p).Normalized(); n.Place(p.Lerp(way[i], Mathf.Min(1, done / Mathf.Max(len, 0.01f))) + new Vector3(0, 0.03f, 0), Mathf.RadToDeg(Mathf.Atan2(-v.X, -v.Z))); }
                }
                await Wait(2.5);
            }
            Mark("end");
        }
        catch (OperationCanceledException) { return; }
        catch (Exception e) { Mark("PROBLEM " + e); }
        Save(); GetTree().Quit();
    }
}

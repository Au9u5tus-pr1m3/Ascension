using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>
/// Stands Noah in one stop after another and writes down what comes out of the loudspeakers, so that the sound can be measured where a person would hear it:
///   -- --scene scenes/ark.tscn --stage Survey --ear lab_windows,glass_bridge,gyroscope --secs 20        (at real speed: no --fixed-fps)
/// Leaves captures/ear_STOP.wav for each.
/// </summary>
public partial class EarTest : Node
{
    async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    async Task Wait(double s) { ulong t = Time.GetTicksMsec(); while (Time.GetTicksMsec() - t < s * 1000) await Frame(); }
    public override async void _Ready()
    {
        try
        {
            ulong t0 = Time.GetTicksMsec(); while (!(Noah.I != null && Noah.I.HasControl && Ark.I!.Here != "") && Time.GetTicksMsec() - t0 < 60000) await Frame(); await Wait(3);
            var rec = new AudioEffectRecord { Format = AudioStreamWav.FormatEnum.Format16Bits }; AudioServer.AddBusEffect(0, rec); double secs = double.TryParse(Shot.I.Arg("secs", "20"), out var q) ? q : 20;
            foreach (var id in Shot.I.Arg("ear").Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                var s = Ark.Map.FirstOrDefault(m => m.Key == id); if (s == null) { Shot.I.Log($"PROBLEM: no stop {id}"); continue; }
                var at = new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(s.Yaw)), s.At) * new Vector3(0, 0.05f, id == "glass_bridge" ? -6 : 2.2f); var room = Ark.I!.Places.GetValueOrDefault(id); var mark = Shot.I.Arg("mark"); if (id == "cabin") mark = "use_chair"; else if (id == "lab_windows") mark = "use_table"; if (mark != "" && room != null && room.Markers.ContainsKey(mark)) at = room.At(mark).Origin with { Y = room.GlobalPosition.Y + 0.05f }; Noah.I!.Place(at, s.Yaw); await Wait(4);
                rec.SetRecordingActive(true); await Wait(secs); rec.SetRecordingActive(false); var w = rec.GetRecording(); if (w == null) { Shot.I.Log($"PROBLEM: nothing heard in {id}"); continue; }
                w.SaveToWav($"{(Shot.I.Arg("out") is { Length: > 0 } to ? to : "res://captures")}/ear_{id}.wav"); Shot.I.Log($"heard {id}: here {Ark.I!.Here}, {w.GetLength():0.0} s");
            }
        }
        catch (ObjectDisposedException) { return; }
        Shot.I.SaveLog("res://captures/play.png"); GetTree().Quit();
    }
}

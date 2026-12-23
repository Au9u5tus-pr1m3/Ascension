using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>
/// Goes to bed when the work is done, sleeps the voyage away, is woken and gets up, at real speed, for the pictures to be looked at:
///   -- --scene scenes/ark.tscn --stage Cruise --bed 1 --shot res://captures/bed.jpg --every 1 --count 60
/// Add --early 1 to wake him with E half way.
/// </summary>
public partial class BedTest : Node
{
    static Noah N => Noah.I;
    async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    async Task Wait(double s) { double t = 0; while (t < s) { await Frame(); t += GetProcessDeltaTime(); } }
    async Task Until(Func<bool> f, string what, double most = 40) { double t = 0; while (!f()) { await Frame(); t += GetProcessDeltaTime(); if (t > most) { Shot.I.Log($"PROBLEM: waited for {what}"); return; } } Shot.I.Log($"{what} after {t:0.0}s"); }
    async Task Tap(string action) { Input.ActionPress(action); await Frame(); await Frame(); Input.ActionRelease(action); }
    static IEnumerable<UsePoint> Uses(Node n) => n.GetChildren().SelectMany(c => c is UsePoint u ? new[] { u } : Uses(c));
    public override async void _Ready()
    {
        try
        {
            await Until(() => N.HasControl && Ark.I!.Here == "glass_bridge", "on the bridge"); await Wait(1); var room = Ark.I!.Places["cabin"]; var u = Uses(room).FirstOrDefault(x => x.Name.ToString() is "use_bunk" or "use_bed");
            if (u == null) { Shot.I.Log("PROBLEM: no bed"); GetTree().Quit(); return; } var at = room.At("use_bunk"); N.Place(at.Origin with { Y = room.GlobalPosition.Y + 0.02f }, Mathf.RadToDeg(at.Basis.GetEuler().Y)); await Until(() => Ark.I!.Here == "cabin", "in his room"); await Wait(2); Expedition.I!.MayRest(); await Wait(1);
            double t = 0; while (N.Aimed != u && t < 6) { await Frame(); t += GetProcessDeltaTime(); var v = u.GlobalPosition - N.Eye.GlobalPosition; N.Look = new Vector2(Mathf.Atan2(-v.X, -v.Z), Mathf.Atan2(v.Y, new Vector2(v.X, v.Z).Length())); }
            Shot.I.Log($"offer: {u.Label}, he stands at {N.GlobalPosition:0.00}"); await Tap("use"); await Until(() => Sleeper.I!.Asleep, "asleep"); double day = Game.I.S.Clock.Days; if (Shot.I.Arg("early") != "") { await Wait(7); await Tap("leave"); }
            await Until(() => !Sleeper.I!.Asleep, "woken"); Shot.I.Log($"{Game.I.S.Clock.Days - day:0} days asleep, stage {Game.I.Stage}"); await Until(() => !Sleeper.I!.Active && N.HasControl, "up again"); Shot.I.Log($"he stands at {N.GlobalPosition:0.00} in {Ark.I!.Here}"); await Wait(3);
        }
        catch (ObjectDisposedException) { return; }
        Shot.I.SaveLog("res://captures/play.png"); GetTree().Quit();
    }
}

using Ascension.Core;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>
/// The survey as a stage of the story. Atlas leads him from the bridge to the table in the lab; from then on the survey runs wherever he is,
/// and what he is led to is whatever needs him most: a crew that calls, a craft that waits for him, samples, a job. It ends when everybody is aboard.
/// </summary>
public partial class Expedition
{
    SurveyDirector? _dir; SurveyTable? _table; LabStation? _lab; UsePoint? _tableUse, _benchUse, _craftUse; SurveyMarks? _marks;
    /// <summary>A craft stands ready for him to go down in himself: which place, which craft.</summary>
    (int site, int craft)? _own; double _jobDay;

    async Task Survey()
    {
        if (_cold) { Stand(Stage.Survey); if (Shot.I.Arg("at") == "lab") await Arrive("lab_windows", Ark.Places["lab_windows"].GlobalPosition + new Vector3(0, 0.02f, 3.2f), 137); else { H.SitNow(); await Arrive("glass_bridge", OnBridge, 0); } }
        _dir = new SurveyDirector { Name = "Survey" }; GetParent().AddChild(_dir); _dir.Begin(); Survey_Lab(); if (_table == null) { await Until(() => _dir.Finished); return; } _own = null; _jobDay = 0; Open.Remove(Job.Hangar); _table.GoingDown += OwnCraft;
        while (!_dir.Finished)
        {
            await Frame(); if (Landing.Away) continue; bool lab = Ark.Here == "lab_windows"; if (lab && !_table.Woken && N.GlobalPosition.DistanceTo(_table.T.GlobalPosition) < 7.5f) { _table.Wake(); if (First("sv_table")) Say.Queue("sv_table_1"); }
            if (_table.Active || _lab is { Active: true }) { Ark.Goal = ""; if (Hud.I.ObjectiveNow != "") Hud.I.Objective(""); continue; } Work(); Guide(lab);
        }
        _table.GoingDown -= OwnCraft; if (_table is { Active: true }) _table.Close(); if (_lab is { Active: true }) _lab.Close(); await Until(() => _table is not { Active: true } && _lab is not { Active: true }); Open.Remove(Job.Hangar); Hud.I.Objective("");
    }

    /// <summary>Lead him to what matters most now. Nothing nags: the words change only when the need does.</summary>
    void Guide(bool lab)
    {
        void To(string place, string head, string sub) { string goal = Ark.Here == place ? "" : place; if (Ark.Goal != goal) Ark.Goal = goal; if (Hud.I.ObjectiveNow != head) Hud.I.Objective(head, sub); } var r = _dir!.R;
        if (_own is { } o) { To("hangar", "Your craft is ready", "Starboard side, in the hangar"); return; }
        if (!Flag("sv_five")) { To("lab_windows", lab ? "Take hold of the table" : "Go to the lab", lab ? "" : "Port side, past the airlock"); return; }
        if (_dir.Asked) { To("lab_windows", "A crew is calling", "Answer at the table"); return; }
        if (Open.Contains(Job.Hangar) && Ark.Here is "crawler_bay" or "hangar" or "S2" or "scrap_recovery") { To("hangar", NameOf[Job.Hangar], JobWords[Job.Hangar]); return; }
        if (r.S.Samples.Count > 0) { To("lab_windows", "Test what they brought", "At the window in the lab"); return; } To("lab_windows", "Survey the worlds", "At the table in the lab");
    }

    /// <summary>The ship asks for his hands once while the crews are out: the hangar wants to know what each craft should carry from now on.</summary>
    void Work()
    {
        var r = _dir!.R; if (_jobDay == 0 && r.S.Landings >= 2 && !S.Jobs.Done(Job.Hangar) && r.S.Teams.Count > 0 && !_dir.Asked && !Say.Busy && r.S.Worlds.Sum(w => w.Sites.Sum(s => s.Visits)) >= 2) { _jobDay = S.Clock.Days; Open.Add(Job.Hangar); Needed?.Invoke("job"); Sfx.I.Play("ui_objective", -4, 0.9f, "Ui"); Say.Queue("jb_hangar_call"); }
        if (S.Jobs.Done(Job.Hangar) && !Flag("sv_refit")) { S.Flags.Add("sv_refit"); r.Refit(); Hud.I.Toast("The craft are fitted as you asked, and mended", 5); }
    }

    // ------------------------------------------------ going down himself
    void OwnCraft(int site, int craft) { _own = (site, craft); _table?.Close(); Say.Queue("sv_go_1"); }
    async void StepIn()
    {
        if (_own is not { } o || _dir is not { } d) return; _own = null; if (Hangar.I is { } bay) bay.Own = o.craft; var a = d.Do(r => r.BeginGoDown(o.site, o.craft)); if (!a.Ok) { if (Hangar.I is { } not) not.Own = -1; Hud.I.Toast(a.Why, 5); return; } var s = d.R.Site(o.site)!; d.Hold = true; N.CanMove = N.CanUse = false; LandingResult got;
        await Hud.I.Fade(1, 0.9f);
        if (Landfall.Go is { } go) { try { got = await go(s, How.OnFoot); } catch (Exception e) { GD.PushError($"[survey] the ground failed: {e}"); got = d.R.StandIn(o.site, How.OnFoot); } } else { got = d.R.StandIn(o.site, How.OnFoot, 0.75); Hud.I.Toast("The ground is still being built. This time the craft went down and came back by itself.", 6); await Wait(3.5); }
        if (!IsInsideTree()) return; d.R.EndGoDown(o.site, o.craft, got); if (Hangar.I is { } home) home.Own = -1; N.CanMove = N.CanUse = N.CanLook = true; N.Eye.MakeCurrent(); Pointer.Mode = Input.MouseModeEnum.Captured; if (got.Fell && Ark.Places.TryGetValue("waking_pod", out var pod)) { N.Place(pod.GlobalPosition + new Vector3(0, 0.02f, -1.6f), 180); await Frame(); await Frame(); } _ = Hud.I.Fade(0, 1.6f); d.Hold = false; Say.Queue(got.Fell ? "sv_fell_1" : got.Taken.Count > 0 ? "sv_back_1" : "sv_back_2");
    }

    /// <summary>The lab's table and bench, and the places where he can take hold of them. On the way home only the bench is left to work at.</summary>
    void Survey_Lab()
    {
        if (_lab != null || !Ark.Places.TryGetValue("lab_windows", out var m) || m is not LabWindows { Model: not null } hall) return; _lab = new LabStation { Name = "Lab" }; m.AddChild(_lab); _lab.Fit(m); _table = new SurveyTable { Name = "Table", Bench = _lab }; m.AddChild(_table); _table.Fit(hall);
        _benchUse = m.AddUse("lab", "Work at the window", () => _lab.OpenBench(), 1.8f); if (_benchUse != null) _benchUse.When = () => SurveyDirector.I is { Begun: true } && !_lab.Active && !_table.Active && SurveyDirector.I.R.S.Samples.Count > 0;
        _tableUse = m.AddUse("table", "Take hold of the table", () => _table.Take(), 1.9f); if (_tableUse != null) { _tableUse.When = () => SurveyDirector.I is { Begun: true, Finished: false } && _table.Woken && !_table.Active && Game.I.Stage == Stage.Survey; _tableUse.AddChild(new RimFollower { Table = hall.Table }); }
        if (Ark.Places.TryGetValue("hangar", out var h) && h.Mark("use_hangar") is { } u) { _craftUse = new UsePoint { Name = "use_own_craft", Transform = new Transform3D(u.At.Basis, u.At.Origin + new Vector3(0, 0, -1.4f)), Label = "Board your craft", Used = StepIn, Reach = 2.2f, When = () => _own != null }; h.AddChild(_craftUse); }
        if (Ark.Places.TryGetValue("glass_bridge", out var b)) { _marks = new SurveyMarks { Name = "SurveyMarks" }; GetParent().AddChild(_marks); }
    }
}

/// <summary>Keeps the place where he can take hold of the table at whatever part of the rim is nearest to him.</summary>
public partial class RimFollower : Node
{
    public LabTable Table = null!;
    public override void _Process(double delta)
    {
        if (GetParent() is not UsePoint u || Noah.I is not { } n || !u.IsVisibleInTree()) return; var c = Table.GlobalPosition; var v = (n.GlobalPosition - c) with { Y = 0 }; if (v.Length() is < 0.2f or > 6) return; v = v.Normalized();
        u.GlobalPosition = c + v * LabTable.StandAt; var side = Vector3.Up.Cross(v).Normalized(); u.Hand = new Transform3D(new Basis(-side * -1, Vector3.Up, v).Orthonormalized(), c + v * LabTable.Rim + side * 0.18f + new Vector3(0, 0.905f, 0));
    }
}

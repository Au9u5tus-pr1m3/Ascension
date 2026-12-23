using Ascension.Core;
using Godot;

namespace Ascension;

/// <summary>The survey as a stage of the story: how he comes to it, what runs beside it, and when it is over.</summary>
public partial class Expedition
{
    SurveyDirector? _dir; SurveyStation? _glass;
    /// <summary>The survey screen, opened from the chair.</summary>
    void OpenSurvey()
    {
        if (_glass == null) { _glass = new SurveyStation { Name = "SurveyGlass" }; GetParent().AddChild(_glass); _glass.Back = () => (H.SeatEye(), 66); _glass.Closed += () => { N.Take(H); H.Suspended = false; Input.MouseMode = Input.MouseModeEnum.Captured; }; }
        H.Suspended = true; Hud.I.NoPrompt(); Hud.I.Hint(""); _glass.Open(new Transform3D(N.Eye.GlobalBasis, new Vector3(0, 1.45f, -26f) + GlassBridge.I!.GlobalPosition * 0 + new Vector3(0, 0, -8.6f)), SurveyStation.Fov, 1.8f);
    }
    async Task Survey()
    {
        if (_cold) { Stand(Stage.Survey); H.SitNow(); await Arrive("glass_bridge", OnBridge, 0); Sfx.I.Music("mus_survey", 4, -9, true); }
        _dir = new SurveyDirector { Name = "Survey" }; GetParent().AddChild(_dir); _dir.Begin(); Survey_Lab(); bool told = false;
        while (!_dir.Finished)
        {
            await Frame(); if (_glass is { Active: true }) continue;
            if (H.Settled && !H.Suspended) { Hud.I.Objective("Survey the worlds", ""); Ark.Goal = ""; var p = H.Offered("Open the survey glass"); while (!p.IsCompleted && H.Settled && !_dir.Finished) await Frame(); if (p.IsCompleted) { OpenSurvey(); if (!told) told = true; } else H.Withdraw(); continue; }
            if (!H.Seated) { var needs = _dir.Needs().Where(n => n.kind is not "samples").ToList(); bool jars = _dir.R.S.Samples.Count > 0; Hud.I.Objective(needs.Count > 0 ? "A team is calling" : "Survey the worlds", needs.Count > 0 ? "Answer from the chair" : jars ? "Samples are waiting in the lab, port side" : "Run it from the chair, or work in the lab"); Ark.Goal = needs.Count > 0 ? "glass_bridge" : jars ? "lab_windows" : "glass_bridge"; if (jars && First("ar_lab")) Say.Queue("ar_lab"); }
        }
        if (_glass is { Active: true }) _glass.Close(); await Until(() => _glass is not { Active: true });
    }
    LabStation? _lab;
    void Survey_Lab()
    {
        if (_lab != null || !Ark.Places.TryGetValue("lab_windows", out var m)) return; _lab = new LabStation { Name = "Lab" }; m.AddChild(_lab); _lab.Fit(m); var u = m.AddUse("lab", "Work at the window", () => _lab.OpenBench(), 1.8f); if (u != null) u.When = () => SurveyDirector.I is { Begun: true } && !_lab.Active;
    }
}

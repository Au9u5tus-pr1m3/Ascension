using Ascension.Core;
using Ascension.Core.Survey;
using Godot;

namespace Ascension;

/// <summary>
/// Review scene for the lab table. Pictures: "-- --views res://views.txt", each line "state x,y,z,rx,ry,rz,fov name",
/// where state is a world and what is on show, for example living, living+bands+sites, ice, ember, giant, living+jars.
/// Add "--room 1" to stand it in the lab itself.
/// </summary>
public partial class TestTable : Node3D
{
    Camera3D _cam = null!; LabTable _t = null!;
    public override void _Ready()
    {
        AddChild(new WorldEnvironment { Environment = Gfx.Interior() }); SpaceMap.Build(); bool room = Shot.I.Arg("room") != "";
        if (room) { var sv = new SpaceView(); AddChild(sv); sv.SetMode(SpaceView.Mode.FarSystem); var m = ArkModule.Create("lab_windows"); AddChild(m); _t = m.FindChildren("*", "", true, false).OfType<LabTable>().FirstOrDefault() ?? new LabTable(); if (_t.GetParent() == null) { AddChild(_t); _t.Position = LabWindows.TableAt; } }
        else
        {
            _t = new LabTable(); AddChild(_t); AddChild(new MeshInstance3D { Mesh = new PlaneMesh { Size = new Vector2(16, 16) }, MaterialOverride = Mats.Get("deck") }); AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 6, BottomRadius = 6, Height = 9, CapTop = true }, MaterialOverride = Mats.Get("dark"), Position = new Vector3(0, 3, 0) });
            foreach (var (p, r) in new[] { (new Vector3(3.4f, 0.2f, 2.2f), 58f), (new Vector3(-3.4f, 0.2f, 2.4f), 235f - 360), (new Vector3(3.2f, 0.2f, -2.6f), 130f - 0), (new Vector3(-3.0f, 0.2f, -2.8f), 225f - 0) }) { var l = new FloorLamp { Position = p }; AddChild(l); l.LookAt(new Vector3(0, 0.2f, 0), Vector3.Up); }
            AddChild(new SpotLight3D { Position = new Vector3(0.8f, 4.4f, 0), RotationDegrees = new Vector3(-90, 0, 0), LightColor = new Color("#ffdcb4"), LightEnergy = 3.2f, SpotRange = 6, SpotAngle = 36, ShadowEnabled = true, LightVolumetricFogEnergy = 0.5f }); AddChild(new ReflectionProbe { Position = new Vector3(0, 1.8f, 0), Size = new Vector3(11, 6, 11), Interior = true, UpdateMode = ReflectionProbe.UpdateModeEnum.Once, AmbientMode = ReflectionProbe.AmbientModeEnum.Color, AmbientColor = new Color(0.5f, 0.38f, 0.27f), AmbientColorEnergy = 0.05f, Intensity = 1.5f });
        }
        _cam = new Camera3D { Near = 0.03f, Far = 60000 }; AddChild(_cam); _cam.MakeCurrent(); _ = Tour(Shot.I.Arg("views", "res://views.txt"));
    }

    void Set(string state)
    {
        var p = state.Split('+'); var g = _t.Globe; int w = p[0] switch { "ice" => 1, "ember" => 2, "giant" => 3, _ => 0 }; g.Show(w); g.Whole = p.Contains("half") ? 0.5f : 1; g.Bands.Clear(); g.Places.Clear(); g.Storms.Clear(); g.StormShow = 0; g.AimWidth = 0; g.LikelyShow = 0; g.Drift = 0;
        var d = SurveyDirector.Data; var face = w < d.Faces.Length ? d.Faces[w] : new[] { 0.0, 0.0 }; g.Turn = g.Facing(face[0], face[1], _t.GlobalPosition + new Vector3(3.3f, 2.4f, 0)); foreach (var c in _t.Cradles) { c.Craft?.QueueFree(); c.Craft = null; }
        for (int i = 0; i < 4; i++) { var c = new CraftPiece((CraftFit)i); _t.AddChild(c); c.Transform = _t.Berth(i); _t.Cradles[i].Craft = c; }
        _t.Fuel.To = 0.62f; _t.Days.To = 0.80f; _t.Fuel.GhostTo = p.Contains("cost") ? 0.05f : 0;
        if (p.Contains("bands")) { void B(double la1, double lo1, double la2, double lo2, int kind, float gone = 1) { var n = LabGlobe.Dir(la1, lo1).Cross(LabGlobe.Dir(la2, lo2)).Normalized(); g.Bands.Add(new LabGlobe.Band { Pole = n, From = (-LabGlobe.Dir(la1, lo1)).Normalized(), Width = Mathf.Sin(Mathf.DegToRad(11)), Gone = gone, Kind = new Vector4(kind == 0 ? 1 : 0, kind == 1 ? 1 : 0, kind == 2 ? 1 : 0, kind == 3 ? 1 : 0) }); } double a = face[0], o = face[1]; B(a + 14, o - 40, a + 4, o + 30, 0); B(a - 30, o - 20, a + 30, o + 4, 1); B(a - 16, o - 40, a - 8, o + 40, 3); B(a + 34, o - 30, a + 20, o + 34, 2, p.Contains("sweep") ? 0.55f : 1); }
        if (p.Contains("sites")) { var r = new Rng(5); int n = 0; foreach (var s in SiteMaker.Make(95, Gate4System.Worlds[w], d, () => ++n)) { float K() => r.Chance(0.4) ? 1 : r.Chance(0.4) ? 0.5f : 0; g.Places.Add(new LabGlobe.Place { At = LabGlobe.Dir(s.Lat, s.Lon), Shown = 1, Landing = n > 2, Know = new Vector4(K(), K(), K(), K()), Time = n == 4 ? 0.6f : -1, Team = n is 4 or 6 ? 1 : 0, Calling = n == 6 ? 1 : 0, Chosen = n == 5 ? 1 : 0 }); } }
        if (p.Contains("storms")) { g.StormShow = 1; foreach (var (la, lo) in new[] { (17f, -34f), (-15f, 62f), (21f, 118f) }) g.Storms.Add((la, lo, 14)); }
        if (p.Contains("aim")) { g.AimPole = LabGlobe.Dir(face[0] + 20, face[1] - 30).Cross(LabGlobe.Dir(face[0] - 10, face[1] + 20)).Normalized(); g.AimWidth = Mathf.Sin(Mathf.DegToRad(11)); }
        if (p.Contains("jars")) { var kinds = new[] { "glass_swimmer", "lean_frond", "ash_seed", "ice_choir", "night_bell" }; for (int i = 0; i < 5; i++) { var k = d.Kind(kinds[i])!; _t.Settle(i, i == 2 ? null : new LifePiece { Kind = k.Id, Name = k.Name, Form = k.Form, Look = (ulong)(77 + i) }); } }
        if (p.Contains("likely")) { var im = Image.CreateEmpty(128, 64, false, Image.Format.R8); foreach (var s in d.Spots[w]) for (int y = 0; y < 64; y++) for (int x = 0; x < 128; x++) { var q = LabGlobe.Dir(90 - (y + 0.5) * 180 / 64, (x + 0.5) * 360 / 128 - 180); float e = q.AngleTo(LabGlobe.Dir(s.Lat, s.Lon)) / 0.13f, v = im.GetPixel(x, y).R + 0.5f * Mathf.Exp(-e * e); im.SetPixel(x, y, new Color(Mathf.Min(v, 1), 0, 0)); } g.Likely = ImageTexture.CreateFromImage(im); g.LikelyShow = 1; }
    }

    async Task Tour(string file)
    {
        await Wait(1.2); foreach (var line in Godot.FileAccess.GetFileAsString(file).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var p = line.Split(' ', StringSplitOptions.RemoveEmptyEntries); if (p.Length < 3 || p[0].StartsWith('#')) continue; var v = p[1].Split(',').Select(x => (float)Shot.F(x)).ToArray(); var o = Shot.I.Arg("room") != "" && !p[0].Contains("abs") ? LabWindows.TableAt : Vector3.Zero;
            _cam.Position = o + new Vector3(v[0], v[1], v[2]); _cam.RotationDegrees = new Vector3(v[3], v[4], v[5]); _cam.Fov = v.Length > 6 ? v[6] : 62; _cam.ResetPhysicsInterpolation(); try { Set(p[0]); } catch (Exception e) { Shot.I.Log($"[table] {p[0]}: {e}"); }
            await Wait(p[0].Contains("jars") ? 3.4 : 1.6); int f = 0; ulong t0 = Time.GetTicksUsec(); while (f < 60) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); f++; } Shot.I.Log($"{p[2]}: {(Time.GetTicksUsec() - t0) / 60000.0:0.00} ms a frame at {GetViewport().GetVisibleRect().Size}"); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); Shot.I.Grab($"res://captures/{p[2]}.jpg");
        }
        Shot.I.SaveLog("res://captures/views.png"); Shot.I.Log("TOUR DONE"); GetTree().Quit();
    }
    async Task Wait(double s) => await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);
}

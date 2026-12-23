using Godot;

namespace Ascension;

/// <summary>The cold vault. Drawers slide out by themselves to check their seeds, and breathe mist when they do.</summary>
[Module("seed_vault")]
public partial class SeedVault : ArkModule
{
    sealed class Drawer { public Node3D Node = null!; public Vector3 Home, Out; public float Open, Want, Timer; public GpuParticles3D? Mist, Spill; public OmniLight3D? Light; public float LightFull; public int State; public GeometryInstance3D? Mesh; }
    readonly List<Drawer> _d = new(); float _t; readonly RandomNumberGenerator _r = new() { Seed = 41 };
    /// <summary>How far each drawer is out, 0 to 1. Drawers are 1, 2 and 3.</summary>
    public float Open(int drawer) => drawer >= 1 && drawer <= _d.Count ? _d[drawer - 1].Open : 0;
    /// <summary>Send a drawer out and hold it there, or let it go back to its own round.</summary>
    public void Hold(int drawer, bool hold) { if (drawer >= 1 && drawer <= _d.Count) { var x = _d[drawer - 1]; x.State = hold ? 9 : 2; x.Timer = 1; } }

    protected override void Built()
    {
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; if (Model != null) PortSide.Reskin(Model, PortSide.Pane);
        for (int i = 1; i <= 3; i++)
        {
            if (Part($"mv_drawer_{i}") is not { } n || Mark($"drawer_{i}") is not { } m) continue;
            var o = m.At.Basis * Vector3.Forward; var x = new Drawer { Node = n, Home = n.Position, Out = o * m.F("out", 0.6f), Timer = 1.5f + i * 4.7f, Mesh = n as GeometryInstance3D };
            x.Mesh?.SetInstanceShaderParameter(Nm.Of("frost"), 0.34f);
            var at = new Transform3D(m.At.Basis, m.At.Origin - o * 0.12f + Vector3.Up * 0.03f);
            x.Mist = PortSide.Mist(this, at, new Vector3(0.40f, 0.03f, 0.05f), 22, 3.2f, 0.42f, new Vector3(0, -0.06f, -0.17f), 0.15f); x.Spill = PortSide.Mist(n, new Transform3D(Basis.Identity, m.At.Origin - n.Position - o * 0.45f + Vector3.Up * 0.06f), new Vector3(0.34f, 0.02f, 0.34f), 26, 3.6f, 0.36f, new Vector3(0, 0.012f, 0), 0.11f);
            x.Light = GetNodeOrNull<OmniLight3D>($"omni_vault_{i}"); x.LightFull = x.Light?.LightEnergy ?? 0; x.Mist.AmountRatio = 0.15f; x.Spill.AmountRatio = 0.1f; _d.Add(x);
        }
        // cold air runs off the domes and lies along the floor
        AddChild(new FogVolume { Position = new Vector3(0, 0.16f, 8), Size = new Vector3(3.8f, 0.9f, 15.4f), Shape = RenderingServer.FogVolumeShape.Box, Material = new FogMaterial { Density = 0.10f, Albedo = new Color(0.84f, 0.91f, 1f), HeightFalloff = 3f, EdgeFade = 0.5f } });
        for (int i = 0; i < 4; i++) AddChild(new OmniLight3D { Position = new Vector3(i % 2 == 0 ? -0.80f : 0.90f, 0.42f, 2.1f + i * 3.9f), LightColor = new Color("#c3d8ff"), LightEnergy = 0.13f, OmniRange = 2.4f, OmniAttenuation = 1.4f, LightSpecular = 0.15f, LightVolumetricFogEnergy = 1.6f, DistanceFadeEnabled = true, DistanceFadeBegin = 16, DistanceFadeLength = 4 });
        for (int i = 0; i < 3; i++) PortSide.Mist(this, new Transform3D(Basis.Identity, new Vector3(i == 1 ? 0.35f : -0.25f, 0.10f, 3.2f + i * 4.7f)), new Vector3(0.75f, 0.03f, 1.6f), 22, 8f, 1.1f, new Vector3(0.02f, 0.01f, -0.06f), 0.075f);
        AddUse("drawer", "Look at the seeds", () => { Hold(1, true); _look?.Open(At("view_drawer"), 50, 1.1f); }, 1.7f); _look = new QuietLook(); AddChild(_look); _look.Closed += () => Hold(1, false);
        AddUse("window", "Look out", () => _look.Open(GlobalTransform * new Transform3D(new Basis(Vector3.Up, Mathf.Pi / 2), (Mark("use_window")?.At.Origin ?? Vector3.Zero) + new Vector3(-0.22f, 1.52f, 0)), 56, 0.9f));
    }
    QuietLook? _look;

    public override void _Process(double delta)
    {
        float d = (float)delta; _t += d; int busy = _d.Count(x => x.State is 0 or 1 && x.Want > 0.5f);
        foreach (var x in _d)
        {
            x.Timer -= d;
            switch (x.State)
            {
                case 0: if (x.Timer < 0 && busy < 2) { x.Want = 1; x.State = 1; x.Timer = _r.RandfRange(7, 12); busy++; if (IsVisibleInTree()) Sfx.I.At("cradle_clear", x.Node, -22, 0.8f, 7); } break;
                case 1: if (x.Timer < 0) { x.State = 2; x.Timer = 0.5f; } break;
                case 2: x.Want = 0; if (x.Timer < 0 && x.Open <= 0.001f) { x.State = 0; x.Timer = _r.RandfRange(3, 11); } break;
                case 9: x.Want = 1; break;
            }
            float v = x.Want > x.Open ? 0.42f : 0.36f; x.Open = Mathf.MoveToward(x.Open, x.Want, d * v); float k = PortSide.Ease(x.Open);
            // it arrives a little fast and settles
            float settle = Mathf.Sin(Mathf.Clamp(x.Open * 1.0f, 0, 1) * Mathf.Pi) * 0.012f; x.Node.Position = x.Home + x.Out * (k + settle);
            if (x.Mist != null) x.Mist.AmountRatio = Mathf.Lerp(0.12f, 1f, k); if (x.Spill != null) x.Spill.AmountRatio = Mathf.Lerp(0.08f, 1f, k); if (x.Light != null) x.Light.LightEnergy = x.LightFull * (0.25f + 0.75f * k); x.Mesh?.SetInstanceShaderParameter(Nm.Of("frost"), Mathf.Lerp(0.30f, 0.46f, k));
        }
    }
}

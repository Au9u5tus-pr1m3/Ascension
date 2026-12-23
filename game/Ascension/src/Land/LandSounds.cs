using Ascension.Core;
using Ascension.Core.Land;
using Godot;

namespace Ascension;

/// <summary>What he hears of the place itself: surf by how near the shore is, wind and rain and storm by the weather, small life where it grows. Behind the closed ramp it is only a murmur.</summary>
public partial class LandSounds : Node
{
    public LandWorld World = null!; public LandCraft? Craft; public Func<Vector3> Ear = () => Vector3.Zero; public Func<bool> Roof = () => false; sealed class Bed { public AudioStreamPlayer? P; public float Db = -60, To = -60, Trim; } readonly Dictionary<string, Bed> _b = new(); float _all;
    void Add(string cue, float trim) { var p = Sfx.I.Bed(cue, -60, "Fx"); _b[cue] = new Bed { P = p, Trim = trim }; }
    public override void _Ready() { ProcessMode = ProcessModeEnum.Pausable; Add(World.Airless ? "land_hush" : "land_wind", 2); if (World.Kind == WorldKind.Living) { Add("land_sea", 3); Add("land_life", 2); Add("land_rain", 1); } if (World.Kind != WorldKind.Ice) Add("land_storm", 2); }
    public override void _ExitTree() { foreach (var b in _b.Values) if (b.P != null && IsInstanceValid(b.P)) b.P.QueueFree(); }
    static float Db(float v) => v < 0.002f ? -60 : 20 * MathF.Log10(v);
    void Want(string cue, float v) { if (_b.TryGetValue(cue, out var b)) b.To = Db(v) + b.Trim; }
    public override void _Process(double delta)
    {
        float d = (float)delta; var e = Ear(); var L = World.Look; bool inside = Craft != null && Craft.Aboard(e - new Vector3(0, 1.4f, 0)); float open = inside ? 0.10f + 0.75f * Craft!.RampAt : 1, roof = Roof() ? 0.55f : 1; _all = Mathf.MoveToward(_all, 1, d * 0.5f); float k = open * _all;
        float shore = World.ShoreAt(e.X, e.Z), up = Mathf.Max(0, e.Y - World.SeaNow - 2), near = shore > 0 ? 1 : 1 / (1 + -shore / 26f); near *= 1 / (1 + up / 55f); Want("land_sea", k * Mathf.Lerp(0.16f, 1f, near) * (0.75f + 0.55f * L.Storm));
        Want("land_wind", k * roof * Mathf.Clamp(0.10f + 0.75f * L.Wind + up / 260f, 0, 1.4f)); Want("land_hush", 0.9f * _all); Want("land_storm", k * roof * Mathf.Clamp(L.Storm * 1.25f - 0.12f, 0, 1.2f)); Want("land_rain", k * (Roof() ? 0.45f : 1) * Mathf.Clamp(L.Rain * 1.1f, 0, 1.1f)); Want("land_life", k * (0.25f + 0.75f * Mathf.Max(World.Land.Covered(0, e.X, e.Z), World.Land.Covered(1, e.X, e.Z))) * (1 - 0.8f * L.Storm));
        foreach (var b in _b.Values) { b.Db = Mathf.MoveToward(b.Db, b.To, d * (b.To > b.Db ? 34 : 22)); if (b.P != null && IsInstanceValid(b.P)) b.P.VolumeDb = b.Db; }
    }
}

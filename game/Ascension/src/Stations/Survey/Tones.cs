using Godot;

namespace Ascension;

/// <summary>Short sounds made in code for the press test, so what is alive, dead and wrong can be told apart by ear.</summary>
public static class Tones
{
    const int Rate = 22050; static readonly Dictionary<string, AudioStreamWav> Made = new();
    static AudioStreamWav Make(string key, float seconds, Func<float, float> wave)
    {
        if (Made.TryGetValue(key, out var hit)) return hit; int n = (int)(seconds * Rate); var d = new byte[n * 2]; for (int i = 0; i < n; i++) { float t = i / (float)Rate, edge = Mathf.Min(1, Mathf.Min(t * 60, (seconds - t) * 12)); short s = (short)(Mathf.Clamp(wave(t) * edge, -1, 1) * 30000); d[i * 2] = (byte)(s & 255); d[i * 2 + 1] = (byte)(s >> 8 & 255); }
        return Made[key] = new AudioStreamWav { Data = d, Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Rate, Stereo = false };
    }
    static float S(float hz, float t) => Mathf.Sin(Mathf.Tau * hz * t);
    /// <summary>Gives, comes back, and beats twice.</summary>
    public static AudioStream Alive => Make("alive", 2.6f, t => { float v = 0.42f * Mathf.Exp(-t * 2.6f) * (S(110 + 5 * Mathf.Sin(t * 21), t) + 0.4f * S(221, t)); foreach (float at in new[] { 0.75f, 1.02f, 1.75f, 2.02f }) { float q = t - at; if (q > 0) v += 0.5f * Mathf.Exp(-q * 16) * S(62 - 20 * q, q); } return v; });
    /// <summary>A dull knock and nothing after it.</summary>
    public static AudioStream Dead => Make("dead", 0.5f, t => 0.7f * Mathf.Exp(-t * 34) * (S(172, t) + 0.5f * S(391, t) + 0.25f * S(1130, t)));
    /// <summary>Goes on after the arm has let go, and climbs.</summary>
    public static AudioStream Wrong => Make("wrong", 3.0f, t => { float f = 74 + 46 * t * t * 0.55f, beat = 0.55f + 0.45f * Mathf.Sin(Mathf.Tau * (2.2f + 1.7f * t) * t); return 0.42f * Mathf.Min(1, t * 1.8f) * beat * (S(f, t) + 0.55f * S(f * 1.06f, t) + 0.3f * S(f * 2.98f, t)); });
    /// <summary>Loose and scattered: there was nothing to press.</summary>
    public static AudioStream Loose => Make("loose", 0.9f, t => 0.12f * Mathf.Exp(-t * 4) * (float)(Random.Shared.NextDouble() * 2 - 1));
    public static void Play(Node on, AudioStream s, float db = -8) { var p = new AudioStreamPlayer { Stream = s, VolumeDb = db, Bus = "Fx" }; on.AddChild(p); p.Finished += p.QueueFree; p.Play(); }
}

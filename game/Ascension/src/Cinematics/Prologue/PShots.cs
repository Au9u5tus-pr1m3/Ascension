using Godot;

namespace Ascension;

/// <summary>The edit. In and out points follow Praj's mix; each shot fills in camera, lens, focus and shutter from the time alone.</summary>
internal static class ProShotList
{
    static Vector3 V(float x, float y, float z) => new(x, y, z);
    static float SS(double a, double b, double x) { float p = (float)Math.Clamp((x - a) / (b - a), 0, 1); return p * p * (3 - 2 * p); }
    static float Lerp(float a, float b, float p) => a + (b - a) * p;
    static float Hit(double t, double at, double len) => t >= at && t < at + len ? 1 - SS(at, at + len, t) : 0;

    // where the voices surface
    static readonly (double a, double b)[] Clear = { (15.32, 17.87), (19.63, 21.07), (24.03, 25.92), (26.23, 26.79), (28.71, 32.38) };
    static float Lucid(double t) { float f = 0; foreach (var (a, b) in Clear) f = Mathf.Max(f, SS(a - 0.22, a + 0.04, t) * (1 - SS(b, b + 0.42, t))); return f; }
    static readonly double[] Breaks = { 15.03, 18.39, 23.68, 32.67 };

    /// <summary>The memory look: when the voices go under, the shutter hangs open, focus wanders and the picture doubles.</summary>
    static void Memory(ProFrame f, double t, float focus, float lost, float blur = 0.055f)
    {
        float c = Lucid(t), u = 1 - c; f.Shutter = Lerp(0.05f, 0.34f, u); f.Ghost = 0.75f * u; f.Focus = Lerp(focus, lost, u * (0.75f + 0.25f * Mathf.Sin((float)t * 1.1f))); f.Blur = Lerp(blur, blur * 1.45f, u); f.Smear = new Vector2(0.024f * Mathf.Sin((float)t * 1.3f), 0.012f * Mathf.Cos((float)t * 0.9f)) * u; f.SmearZoom = 0.020f * u; f.Shake = Lerp(0.28f, 0.75f, u); f.Gain = Lerp(1f, 1.08f, u) * (1 + 0.03f * Mathf.Sin((float)t * 6.1f));
        foreach (var b in Breaks) f.Damage = Mathf.Max(f.Damage, 0.34f * Hit(t, b, 0.19)); f.Fade = SS(12.8, 13.7, t) * (1 - SS(34.35, 35.15, t));
    }
    static readonly double[] Tears = { 35.2, 56.08, 58.66, 59.4, 64.33, 64.87, 71.14 };
    static void News(ProFrame f, double t) { foreach (var b in Tears) f.Damage = Mathf.Max(f.Damage, Hit(t, b, 0.20)); f.Damage = Mathf.Max(f.Damage, 0.6f * Hit(t, 58.91, 0.12)); if (t >= 72.14) f.Collapse = (float)Math.Clamp((t - 72.14) / 0.44, 0.001, 1); }
    static void Press(ProFrame f, double t, float flash = 0.13f) { News(f, t); f.Flash = flash * ProStageSet.Flash(t); f.Gain = 1 + 0.35f * ProStageSet.Flash(t); }

    public static List<Prologue.ProShot3> Make(ProFilm film)
    {
        var earth = new ProEarthSet(); var room = new ProRoomSet(); var stage = new ProStageSet(); var street = new ProStreetSet(); var queue = new ProQueueSet(); var hall = new ProHallSet(); var canyon = new ProCanyonSet(); var town = new ProTownSet(); var sea = new ProSeaSet(); var reef = new ProReefSet(); var ward = new ProWardSet(); var endless = new ProEndlessSet(); var dry = new ProDrySeaSet();
        var l = new List<Prologue.ProShot3>(); void S(double a, double b, ProFilmSet s, Action<ProFrame, float, double> d) => l.Add(new(a, b, s, d));

        // ---- 1. Earth ----
        void Orbit(ProFrame f, double t, double start) { f.Pos = Vector3.Zero; f.At = V(0, 0, -1); f.Lens = 34; f.Blur = 0; f.Shake = 0.035f; f.Shutter = 0.03f; f.Focus = 100; }
        S(Prologue.Black, 12.8, earth, (f, p, t) => { Orbit(f, t, Prologue.Black); earth.At((float)(t - Prologue.Black), false); f.Fade = SS(0.8, 2.6, t); });

        // ---- 2. Two voices ----
        S(12.80, 15.08, room, (f, p, t) => { room.Block(V(-0.75f, 0, 0.75f), 80, V(0.1f, 0, 0.55f), -110, true); room.Wind(1.1f, 0.42f); f.Move(V(1.13f, 0.872f, 1.93f), V(1.06f, 0.868f, 1.90f), V(0.845f, 0.853f, 1.35f), V(0.838f, 0.856f, 1.35f), p); f.Lens = 44; Memory(f, t, 0.60f, 0.66f, 0.085f); f.Gain *= 1.15f; f.Shutter = 0.10f; f.Ghost *= 0.35f; f.Smear *= 0.35f; });
        S(15.08, 17.95, room, (f, p, t) => { room.Block(V(-0.62f, 0, 1.00f), 62, V(0.52f, 0, 0.62f), 200, false, true, false, true); f.Move(V(-0.10f, 1.40f, 4.35f), V(-0.02f, 1.42f, 3.95f), V(-0.05f, 1.45f, 0), V(0.0f, 1.45f, 0), p); f.Lens = 34; Memory(f, t, 3.4f, 2.3f, 0.085f); });
        S(17.95, 19.47, room, (f, p, t) => { room.Block(V(-0.52f, 0, 0.62f), 84, V(0.42f, 0, 0.02f), -96, true, false, false, false); room.Wind(1.3f, 0.52f); f.Move(V(0.55f, 1.25f, 2.7f), V(0.35f, 1.28f, 2.55f), V(-0.05f, 1.40f, 0), V(-0.10f, 1.42f, 0), p); f.Lens = 40; Memory(f, t, 2.5f, 2.0f, 0.07f); });
        S(19.47, 21.56, room, (f, p, t) => { room.Block(V(-1.9f, 0, 1.9f), 70, V(0.30f, 0, 0.66f), -84, false, false, false, false); f.Move(V(0.62f, 1.44f, 2.62f), V(0.52f, 1.45f, 2.48f), V(0.13f, 1.43f, 0.6f), V(0.10f, 1.44f, 0.6f), p); f.Lens = 54; Memory(f, t, 1.95f, 1.5f, 0.11f); });
        S(21.56, 23.78, room, (f, p, t) => { room.Block(V(-0.98f, 0, 0.95f), 74, V(0.86f, 0, 0.55f), 186, true, true, true, true); room.Wind(1.2f, 0.46f); f.Move(V(2.9f, 1.02f, 6.6f), V(2.5f, 1.06f, 6.3f), V(-0.05f, 1.62f, 0), V(-0.1f, 1.62f, 0), p); f.Lens = 30; Memory(f, t, 5.8f, 4.2f, 0.07f); });
        S(23.78, 26.23, room, (f, p, t) => { room.Block(V(-0.42f, 0, 0.95f), 118, V(1.35f, 0, 0.5f), -96, false, false, false, false); f.Move(V(-0.98f, 1.54f, 3.00f), V(-0.80f, 1.56f, 2.84f), V(-0.27f, 1.63f, 0.8f), V(-0.23f, 1.64f, 0.8f), p); f.Lens = 47; Memory(f, t, 2.05f, 1.5f, 0.11f); });
        S(26.23, 27.58, room, (f, p, t) => { room.Block(V(-1.8f, 0, 1.4f), 80, V(0.20f, 0, 0.72f), -128, false, false, false, false); f.Move(V(-0.30f, 1.40f, 2.35f), V(-0.24f, 1.41f, 2.30f), V(0.14f, 1.46f, 0.7f), V(0.13f, 1.47f, 0.7f), p); f.Lens = 47; Memory(f, t, 1.62f, 1.3f, 0.12f); });
        S(27.58, 30.66, room, (f, p, t) => { room.Block(V(-0.44f, 0, 0.72f), 92, V(0.30f, 0, 0.72f), -90, false, false, false, false); f.Move(V(-0.12f, 1.46f, 3.60f), V(-0.09f, 1.49f, 3.10f), V(-0.08f, 1.55f, 0.7f), V(-0.08f, 1.57f, 0.7f), p); f.Lens = 44; Memory(f, t, 2.65f, 2.0f, 0.10f); });
        S(30.66, 32.76, room, (f, p, t) => { room.Block(V(-0.60f, 0, 1.42f), 128, V(0.22f, 0, 0.62f), -52, false, false, false, false); f.Move(V(-0.62f, 1.62f, 2.45f), V(-0.55f, 1.60f, 2.25f), V(0.18f, 1.43f, 0.62f), V(0.17f, 1.44f, 0.62f), p); f.Lens = 50; Memory(f, t, 1.95f, 1.4f, 0.12f); });
        S(32.76, 34.02, room, (f, p, t) => { room.Block(V(-0.80f, 0, 1.1f), 96, V(0.45f + 1.15f * SS(32.8, 34.3, t), 0, 0.55f), 96, true, false, false, false); room.Wind(1.3f, 0.50f); f.Move(V(0.15f, 1.30f, 3.3f), V(0.25f, 1.31f, 3.2f), V(-0.05f, 1.42f, 0), V(0.05f, 1.42f, 0), p); f.Lens = 38; Memory(f, t, 2.8f, 2.2f, 0.07f); });
        S(34.02, 35.20, room, (f, p, t) => { room.Block(V(-0.9f, 0, 0.9f), 100, V(9, 0, 9), 0, true, true, true, true); room.Wind(1.6f, 0.50f); f.Move(V(1.30f, 1.00f, 2.60f), V(1.26f, 0.99f, 2.57f), V(0.30f, 1.16f, 0.3f), V(0.26f, 1.16f, 0.3f), p); f.Lens = 34; Memory(f, t, 1.3f, 1.25f, 0.09f); f.Smear *= 0.4f; f.Ghost *= 0.5f; });

        // ---- 3. The news ----
        ProPose stand = stage.Stand_, talk = stage.Talk, bow = stand.With("neck:6,0,0 head:10,-6,0");
        S(35.20, 36.55, stage, (f, p, t) => { stage.Lamps(0.25f + 0.75f * SS(35.55, 36.5, t)); stage.Spirit(0.5f); stage.Block(V(0, 0.86f, -1.9f), 0, stand); f.Move(V(-7.5f, 2.1f, 16.5f), V(-6.6f, 2.2f, 15.8f), V(0.3f, 2.4f, -4), V(0.2f, 2.4f, -4), p); f.Lens = 26; f.Focus = 14; f.Blur = 0.02f; Press(f, t); f.Gain *= Lerp(0.55f, 1f, SS(35.5, 36.5, t)); });
        S(36.55, 37.79, stage, (f, p, t) => { stage.Lamps(1); stage.Spirit(0.6f); stage.Block(V(0, 0.86f, -1.9f), 0, stand); f.Move(V(1.3f, 2.02f, 12.6f), V(0.9f, 2.12f, 12.0f), V(0, 2.20f, -3), V(0, 2.20f, -3), p); f.Lens = 42; f.Focus = 12.5f; f.Blur = 0.04f; Press(f, t); });
        S(37.79, 40.19, stage, (f, p, t) => { float ph = (float)((t - 37.79) * 0.62); stage.Lamps(0.06f); stage.Spirit(0.50f, 1.5f); stage.Block(V(0.30f, 0.86f, -7.2f + 2.6f * p), 4, ProPeople.Walk(ph, "neck:-2,0,0"), false); f.Move(V(-0.75f, 1.22f, 3.5f), V(-0.55f, 1.26f, 3.2f), V(0.24f, 1.72f, -6), V(0.28f, 1.80f, -5), p); f.Lens = 58; f.Focus = Lerp(10.0f, 7.3f, p); f.Blur = 0.105f; f.Shutter = 0.12f; Press(f, t); });
        S(40.19, 41.52, stage, (f, p, t) => { f.Move(V(0.30f, 40.10f, 1.15f), V(0.16f, 40.09f, 1.08f), V(0.06f, 40.02f, 0.0f), V(-0.02f, 40.02f, 0.0f), p); f.Lens = 58; f.Focus = Lerp(1.24f, 1.02f, SS(0.15, 0.7, p)); f.Blur = 0.10f; Press(f, t, 0.10f); });
        S(41.52, 44.92, stage, (f, p, t) => { stage.Lamps(0.09f); stage.Spirit(0.30f); stage.Block(V(0, 0.86f, -1.72f), 0, ProPose.Mix(stand, talk, SS(42.0, 43.4, t))); f.Move(V(-0.42f, 2.20f, 2.65f), V(-0.20f, 2.24f, 2.20f), V(0.02f, 2.20f, -1.7f), V(0.0f, 2.24f, -1.7f), p); f.Lens = 56; f.Focus = 3.95f; f.Blur = 0.095f; f.Shutter = 0.09f; Press(f, t, 0.10f); });
        S(44.92, 46.09, stage, (f, p, t) => { stage.Lamps(0.40f); stage.Spirit(0.7f); stage.Block(V(0, 0.86f, -1.72f), 0, talk); f.Move(V(5.85f, 1.78f, 5.1f), V(5.35f, 1.80f, 5.5f), V(1.7f, 1.78f, 0.2f), V(1.4f, 1.80f, 0.2f), p); f.Lens = 36; f.Focus = 2.1f; f.Blur = 0.05f; Press(f, t); });
        S(46.09, 49.96, stage, (f, p, t) => { stage.Lamps(0.09f); stage.Spirit(0.30f); stage.Block(V(0.02f, 0.86f, -1.80f), 0, ProPose.Mix(talk, bow, SS(47.4, 49.2, t))); f.Move(V(-0.78f, 1.86f, 0.62f), V(-0.42f, 1.90f, 0.56f), V(0.06f, 2.14f, -1.4f), V(0.02f, 2.16f, -1.4f), p); f.Lens = 40; f.Focus = Lerp(1.15f, 2.4f, SS(48.0, 49.3, t)); f.Blur = 0.075f; f.Shutter = 0.10f; Press(f, t, 0.10f); });
        S(49.96, 51.12, stage, (f, p, t) => { stage.Lamps(0.40f); stage.Spirit(0.7f); stage.Block(V(0, 0.86f, -1.72f), 0, bow); f.Move(V(-5.2f, 1.83f, 5.5f), V(-4.95f, 1.80f, 5.25f), V(-1.5f, 1.75f, 0.0f), V(-1.35f, 1.75f, -0.2f), p); f.Lens = 40; f.Focus = 2.2f; f.Blur = 0.055f; Press(f, t); });
        S(51.12, 52.68, stage, (f, p, t) => { f.Move(V(-0.52f, 40.03f, 0.92f), V(-0.40f, 40.04f, 0.88f), V(-0.30f, 40.02f, -0.1f), V(-0.22f, 40.02f, -0.1f), p); f.Lens = 74; f.Focus = Lerp(0.88f, 1.05f, SS(0.2, 0.8, p)); f.Blur = 0.11f; Press(f, t, 0.10f); });
        S(52.68, 56.08, stage, (f, p, t) => { stage.Lamps(Lerp(0.08f, 0.60f, SS(54.6, 56.0, t))); stage.Spirit(0.42f + 0.58f * SS(53.4, 55.6, t), 1 + 1.6f * SS(54.0, 56.0, t)); stage.Block(V(0, 0.86f, -1.72f), 0, ProPose.Mix(stage.Clasp, stage.Sides, SS(53.4, 55.4, t)), false); f.Move(V(0.06f, 1.92f, 3.4f), V(0.02f, 2.12f, 1.55f), V(0, 2.10f, -1.7f), V(0, 2.22f, -1.7f), p); f.Lens = 64; f.Focus = Lerp(5.0f, 3.2f, p); f.Blur = 0.05f; f.Shutter = 0.16f; Press(f, t, 0.12f); f.Gain *= 1 + 0.9f * SS(54.6, 56.0, t); });
        S(56.08, 56.49, street, (f, p, t) => { float g = (float)(t - 55.6); street.Cast(false, true, false, false, true, g); f.Move(V(-1.0f, 0.62f, 21.6f), V(-0.8f, 0.66f, 21.9f), V(0.2f, 1.25f, 8), V(0.3f, 1.3f, 8), p); f.Lens = 28; f.Focus = 6; f.Blur = 0.03f; f.Shutter = 0.07f; f.Shake = 2.6f; f.Smear = new Vector2(0.03f, 0.008f); News(f, t); });
        S(56.49, 58.66, street, (f, p, t) => { street.Search(0, Vector3.Zero); street.Rain.SetShaderParameter("energy", 0.34f); street.Surge(0); street.Cast(true, false, false, true, true); f.Move(V(-2.9f, 0.70f, 11.4f), V(-2.45f, 0.74f, 10.9f), V(-0.55f, 2.12f, 5.6f), V(-0.55f, 2.16f, 5.4f), p); f.Lens = 26; f.Focus = 5.6f; f.Blur = 0.035f; f.Shutter = 0.06f; f.Shake = 0.9f; News(f, t); });
        S(58.66, 59.40, street, (f, p, t) => { street.Cast(true, false, true, false, true, (float)(t - 57.6)); f.Move(V(-5.8f, 1.7f, 15.5f), V(-5.3f, 1.7f, 15.2f), V(1.2f, 1.7f, 0), V(1.6f, 1.7f, 0), p); f.Lens = 32; f.Focus = 14; f.Blur = 0.02f; f.Shutter = 0.10f; f.Shake = 1.4f; News(f, t); });
        S(59.40, 61.67, queue, (f, p, t) => { f.Move(V(-33f, 7.4f, 66), V(-29.5f, 8.8f, 63), V(2f, 12.6f, 0), V(2.5f, 12.4f, 0), p); f.Lens = 20; f.Focus = 60; f.Blur = 0.006f; f.Gain = 1.22f; News(f, t); });
        S(61.67, 64.33, queue, (f, p, t) => { f.Move(V(9.6f, 1.72f, 18.4f), V(8.4f, 1.74f, 17.9f), V(-0.6f, 4.1f, 0), V(-1.0f, 4.2f, 0), p); f.Lens = 27; f.Focus = 9; f.Gain = 0.85f; f.Blur = 0.045f; f.Shutter = 0.05f; News(f, t); });
        S(64.33, 64.87, street, (f, p, t) => { street.Cast(false, false, true, false, true, (float)(t - 63.2)); f.Move(V(-1.7f, 0.95f, 15.6f), V(-0.9f, 0.95f, 15.4f), V(-1.6f, 1.25f, 5), V(0.8f, 1.25f, 5), p); f.Lens = 26; f.Focus = 6.0f; f.Blur = 0.03f; f.Shutter = 0.09f; f.Shake = 2.4f; f.Smear = new Vector2(0.030f, 0); News(f, t); });
        S(64.87, 66.62, street, (f, p, t) => { street.Cast(false, false, false, false, true); f.Move(V(-3.9f, 1.32f, -3.35f), V(-2.7f, 1.34f, -3.15f), V(0.9f, 1.42f, -6.5f), V(2.0f, 1.42f, -6.6f), p); f.Lens = 38; f.Focus = 3.6f; f.Blur = 0.05f; f.Shutter = 0.05f; f.Shake = 0.6f; f.Smear = new Vector2(0.011f, 0); News(f, t); });
        S(66.62, 68.52, street, (f, p, t) => { street.Cast(true, false, false, false, true); f.Move(V(1.25f, 2.02f, -9.25f), V(0.95f, 2.04f, -9.05f), V(1.5f, 1.55f, 2), V(1.9f, 1.58f, 2), p); f.Lens = 30; f.Focus = 3.2f; f.Blur = 0.05f; f.Shutter = 0.06f; f.Shake = 0.8f; News(f, t); });
        S(68.52, 69.61, street, (f, p, t) => { street.Cast(true, false, false, false, true); street.Surge(SS(68.45, 69.3, t)); f.Move(V(-2.9f, 1.86f, 4.6f), V(-2.4f, 1.90f, 3.4f), V(0.3f, 1.62f, -8), V(0.6f, 1.60f, -8), p); f.Lens = 26; f.Focus = 5.5f; f.Blur = 0.03f; f.Shutter = 0.12f; f.Shake = 2.2f; f.Smear = new Vector2(0.018f, 0); News(f, t); });
        S(69.61, 71.14, street, (f, p, t) => { street.Surge(0); street.Cast(false, false, true, false, false, (float)(t - 68.7)); f.Move(V(-0.6f, 0.72f, 7.6f), V(-0.2f, 0.76f, 7.3f), V(3.6f, 1.60f, 1.0f), V(3.7f, 1.65f, 1.0f), p); f.Lens = 30; f.Focus = 7.4f; f.Blur = 0.045f; f.Shutter = 0.05f; f.Shake = 0.7f; News(f, t); });
        S(71.14, 74.20, street, (f, p, t) => { street.Surge(0.35f); street.Search(15, V(-2.4f + 2.6f * (float)Math.Min(1, (t - 71.14) / 1.2), 0, -2.4f)); street.Rain.SetShaderParameter("energy", 0.22f); street.Cast(true, false, false, false, true); float q = (float)Math.Min(1, (t - 71.14) / 1.4); f.Move(V(-6.6f, 8.8f, 15.5f), V(-5.4f, 7.6f, 13.2f), V(1.1f, 0.4f, -3.0f), V(1.4f, 0.5f, -4.0f), q); f.Lens = 24; f.Focus = 17; f.Blur = 0.010f; f.Shutter = 0.06f; f.Gain = 1.15f; f.Shake = 0.5f; News(f, t); });

        // ---- 4. The narration ----
        S(74.20, 76.00, hall, (f, p, t) => { hall.Lit((float)Lerp(-135, 12, SS(74.35, 75.75, t))); f.Move(V(0.0f, 0.62f, 6.2f), V(0.0f, 0.66f, 5.4f), V(0, 1.45f, -20), V(0, 1.45f, -20), p); f.Lens = 22; f.Focus = 5.5f; f.Blur = 0.025f; f.Shake = 0.10f; });
        S(76.00, 78.63, hall, (f, p, t) => { hall.Lit(20, false, -2.2f - 1.25f * (float)(t - 76.0), 0.42f); f.Move(V(-0.34f, 0.98f, 4.5f), V(-0.22f, 1.02f, 3.3f), V(0.05f, 1.32f, -8), V(0.05f, 1.32f, -8), p); f.Lens = 38; f.Focus = Lerp(6.8f, 8.6f, p); f.Gain = 1.15f; f.Blur = 0.05f; f.Shutter = 0.05f; f.Shake = 0.16f; });
        S(78.63, 81.02, hall, (f, p, t) => { hall.Lit(-999, true); var o = ProHallSet.FanAt; f.Move(o + V(-1.9f, -0.85f, 3.0f), o + V(-1.35f, -0.70f, 2.75f), o + V(0.10f, 0.10f, 0), o + V(0.08f, 0.08f, 0), p); f.Lens = 30; f.Focus = 3.3f; f.Blur = 0.05f; f.Shutter = 0.045f; f.Shake = 0.14f; });
        S(81.02, 82.66, hall, (f, p, t) => { hall.Lit(20); f.Move(V(0.52f, 1.16f, 3.30f), V(0.46f, 1.22f, 3.12f), V(1.02f, 1.14f, 1.9f), V(1.04f, 1.20f, 1.4f), p); f.Lens = 38; f.Focus = Lerp(0.72f, 1.05f, SS(0.2, 0.8, p)); f.Blur = 0.085f; f.Shake = 0.14f; });
        S(82.66, 85.79, canyon, (f, p, t) => { f.Move(V(0.5f, 7.5f, 7.2f), V(0.2f, 2.2f, 6.2f), V(0, 1.5f, -12), V(0, 0.6f, -14), p); f.Lens = 24; f.Focus = 14; f.Blur = 0.022f; f.Shake = 0.12f; });
        S(85.79, 87.42, town, (f, p, t) => { var o = ProTownSet.Pylon0; f.Move(o + V(13f, 1.7f, 30), o + V(10.5f, 1.9f, 27), o + V(-34, 27, -90), o + V(-36, 28, -90), p); f.Lens = 21; f.Focus = 40; f.Blur = 0.008f; f.Far = 12000; f.Near = 0.2f; f.Shake = 0.14f; });
        S(87.42, 90.71, town, (f, p, t) => { f.Move(V(330, 172, 690), V(255, 158, 560), V(-80, 92, -260), V(-100, 88, -330), p); f.Lens = 28; f.Blur = 0; f.Focus = 500; f.Far = 12000; f.Near = 1f; f.Shake = 0.10f; });
        S(90.71, 92.36, town, (f, p, t) => { f.Move(V(-330, 560, 1050), V(-290, 600, 960), V(-40, -10, -420), V(-30, -20, -450), p); f.Lens = 24; f.Blur = 0; f.Focus = 900; f.Far = 14000; f.Near = 2f; f.Shake = 0.08f; });
        S(92.36, 94.04, sea, (f, p, t) => { f.Move(V(-10.5f, -2.2f, 15.5f), V(-9.3f, -2.1f, 14.4f), V(1.6f, 0.2f, 0.0f), V(1.9f, 0.2f, 0.0f), p); f.Lens = 27; f.Focus = 16f; f.Blur = 0.02f; f.Shake = 0.35f; f.Far = 9500; f.Shutter = 0.04f; });
        S(94.04, 97.17, reef, (f, p, t) => { f.Move(V(-0.7f, 1.62f, 4.6f), V(0.2f, 1.95f, 2.9f), V(0.5f, 0.9f, -6), V(1.0f, 1.25f, -8), p); f.Lens = 26; f.Focus = Lerp(2.6f, 5.0f, p); f.Blur = 0.032f; f.Shake = 0.45f; });
        S(97.17, 99.05, sea, (f, p, t) => { f.Move(V(-21f, -2.75f, 40), V(-19f, -2.7f, 38.5f), V(6, 0.4f, -5), V(7.5f, 0.4f, -5), p); f.Lens = 30; f.Focus = 30; f.Blur = 0.016f; f.Shake = 0.55f; f.Far = 9500; f.Shutter = 0.06f; });
        S(99.05, 100.63, sea, (f, p, t) => { f.Move(V(20, -1.7f, 70), V(22, -1.3f, 68), V(52, 9.5f, -60), V(54, 10.0f, -60), p); f.Lens = 28; f.Gain = 0.60f; f.ProLook = sea.ProLook with { Contrast = sea.ProLook.Contrast * 1.30f }; f.Focus = 45; f.Blur = 0.008f; f.Shake = 0.16f; f.Far = 9500; });
        S(100.63, 102.31, queue, (f, p, t) => { f.Move(V(-1.05f, 1.52f, 17.6f), V(-0.75f, 1.56f, 15.2f), V(0.1f, 4.4f, 0), V(0.1f, 4.7f, 0), p); f.Lens = 24; f.Focus = 7.5f; f.Blur = 0.03f; f.Shutter = 0.06f; f.Shake = 0.35f; f.Gain = 0.80f; f.ProLook = queue.ProLook with { News = 0 }; });
        S(102.31, 104.02, ward, (f, p, t) => { ward.Block(-6.5f, 0.35f, false); f.Move(V(-5.9f, 1.62f, 5.4f), V(-5.2f, 1.62f, 5.2f), V(1.2f, 1.20f, -8), V(1.6f, 1.20f, -8), p); f.Lens = 28; f.Focus = 5.2f; f.Blur = 0.045f; f.Shake = 0.18f; f.Shutter = 0.10f; });
        S(104.02, 105.71, ward, (f, p, t) => { ward.Block(1.7f - 1.55f * (float)(t - 104.02), 1.35f); f.Move(V(0.75f, 1.36f, 3.3f), V(0.62f, 1.38f, 3.0f), V(2.35f, 1.12f, -0.6f), V(2.2f, 1.14f, -0.8f), p); f.Lens = 40; f.Focus = 3.4f; f.Blur = 0.045f; f.Shake = 0.12f; f.Shutter = 0.20f; });
        S(105.71, 108.97, ward, (f, p, t) => { ward.Block(99); f.Move(V(0, 1.75f, 4.6f), V(0, 2.55f, 1.2f), V(0, 1.10f, -14), V(0, 0.75f, -18), p); f.Lens = 24; f.Focus = 7; f.Blur = 0.026f; f.Shake = 0.12f; f.Shutter = 0.12f; });
        S(108.97, 112.30, endless, (f, p, t) => { endless.Die(-1e5f); f.Move(V(0, 1.7f, 12), V(0, 11.0f, 6), V(0, 2.6f, -30), V(0, 0.8f, -60), p); f.Lens = 22; f.Focus = 18; f.Blur = 0.014f; f.Shake = 0.08f; });
        S(112.30, 117.14, dry, (f, p, t) => { f.Move(V(-11.5f, 0.86f, 13.5f), V(-8.6f, 1.10f, 11.2f), V(2.0f, 6.3f, -30), V(2.8f, 6.7f, -30), p); f.Lens = 22; f.Focus = 22; f.Blur = 0.022f; f.Shake = 0.16f; f.Far = 9500; });
        S(117.14, Prologue.Dry, endless, (f, p, t) => { endless.Die(Lerp(-420, 26, Mathf.Pow((float)Math.Clamp((t - 117.35) / 2.75, 0, 1), 0.72f))); f.Move(V(0, 11.5f, 6), V(0, 9.0f, 8), V(0, 0.8f, -58), V(0, 1.2f, -50), p); f.Lens = 24; f.Focus = 30; f.Blur = 0.010f; f.Shake = 0.08f; f.Fade = 1 - SS(120.12, 120.36, t); });

        // ---- the same Earth ----
        S(Prologue.Dry, Prologue.End, earth, (f, p, t) =>
        {
            Orbit(f, t, Prologue.Dry); earth.At((float)(t - Prologue.Dry), true);
            foreach (var (at, len, k) in new[] { (130.65, 0.118, 0.37f), (131.28, 0.197, 0.66f), (131.80, 0.196, 0.86f), (132.045, 0.315, 1f) }) if (t >= at && t < at + len) f.Damage = Mathf.Max(f.Damage, k * (1 - SS(0.25, 1.0, (t - at) / len)));
            f.Loss = SS(132.02, 132.38, t); f.ProLook = earth.ProLook with { Shadows = V(0.98f, 0.97f, 1.06f), Highs = V(1.03f, 1.0f, 0.95f) };
        });
        return l;
    }
}

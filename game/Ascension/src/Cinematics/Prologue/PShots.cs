using Godot;

namespace Ascension;

/// <summary>The edit. In and out points follow Praj's mix; each shot fills in camera, lens, focus and shutter from the time alone.</summary>
internal static class ProShotList
{
    static Vector3 V(float x, float y, float z) => new(x, y, z);
    static float SS(double a, double b, double x) { float p = (float)Math.Clamp((x - a) / (b - a), 0, 1); return p * p * (3 - 2 * p); }
    static float Lerp(float a, float b, float p) => a + (b - a) * p;
    /// <summary>The same framing with a third of the travel.</summary>
    static void Calm(ProFrame f, Vector3 p0, Vector3 p1, Vector3 a0, Vector3 a1, float p, float k = 0.32f) => f.Rail(p0, p1, a0, a1, 0.5f + (p - 0.5f) * k);
    static float Hit(double t, double at, double len) => t >= at && t < at + len ? 1 - SS(at, at + len, t) : 0;

    // where the voices surface
    static readonly (double a, double b)[] Clear = { (15.32, 17.87), (19.63, 21.07), (24.03, 25.92), (26.23, 26.79), (28.71, 32.38) };
    static float Lucid(double t) { float f = 0; foreach (var (a, b) in Clear) f = Mathf.Max(f, SS(a - 0.22, a + 0.04, t) * (1 - SS(b, b + 0.42, t))); return f; }
    static readonly double[] Breaks = { 15.03, 18.39, 23.68, 32.67 };

    /// <summary>The memory look: when the voices go under, the light swells and the focus slips a little. Nothing doubles and nothing swings.</summary>
    static void Memory(ProFrame f, double t, float focus, float lost, float blur = 0.055f)
    {
        float u = 1 - Lucid(t); f.Shutter = Lerp(0.006f, 0.014f, u); f.Focus = Lerp(focus, lost, u * 0.35f); f.Blur = Lerp(blur, blur * 1.2f, u); f.Gain = Lerp(1f, 1.07f, u);
        foreach (var b in Breaks) f.Damage = Mathf.Max(f.Damage, 0.20f * Hit(t, b, 0.16)); f.Fade = SS(12.8, 13.9, t) * (1 - SS(34.2, 35.12, t));
    }
    static readonly double[] Tears = { 35.2, 56.08, 58.66, 59.4, 64.33, 64.87, 71.14 };
    static void News(ProFrame f, double t) { foreach (var b in Tears) f.Damage = Mathf.Max(f.Damage, 0.7f * Hit(t, b, 0.17)); if (t >= 72.14) f.Collapse = (float)Math.Clamp((t - 72.14) / 0.44, 0.001, 1); }
    static void Press(ProFrame f, double t, float flash = 0.05f) { News(f, t); f.Flash = flash * ProStageSet.Flash(t); f.Gain = 1 + 0.22f * ProStageSet.Flash(t); }

    public static List<Prologue.ProShot3> Make(ProFilm film)
    {
        var earth = new ProEarthSet(); var room = new ProRoomSet(); var stage = new ProStageSet(); var street = new ProStreetSet(); var queue = new ProQueueSet(); var hall = new ProHallSet(); var canyon = new ProCanyonSet(); var town = new ProTownSet(); var sea = new ProSeaSet(); var reef = new ProReefSet(); var ward = new ProWardSet(); var endless = new ProEndlessSet(); var dry = new ProDrySeaSet();
        var l = new List<Prologue.ProShot3>(); void S(double a, double b, ProFilmSet s, Action<ProFrame, float, double> d) => l.Add(new(a, b, s, d));

        // ---- 1. Earth ----
        void Orbit(ProFrame f) { f.Pos = Vector3.Zero; f.At = V(0, 0, -1); f.Blur = f.Shake = f.Barrel = 0; f.Breathe = 1 / 1.004f; f.Shutter = 0.000f; f.Focus = 100; }
        S(Prologue.Black, 12.8, earth, (f, p, t) => { Orbit(f); earth.At((float)(t - Prologue.Black), false); f.Fade = SS(0.8, 2.6, t); });

        // ---- 2. Two voices ----
        // a glass of tea; behind it, out of focus, two people stand at the window
        S(12.80, 15.08, room, (f, p, t) => { room.Both("talk", 0.9 + t - 12.80, V(-0.62f, 0, 0.30f)); room.Dress(null, true, false, false); room.Light(); Calm(f, V(1.13f, 0.915f, 1.96f), V(1.09f, 0.912f, 1.94f), V(0.835f, 0.872f, 1.35f), V(0.832f, 0.873f, 1.35f), p); f.Lens = 40; Memory(f, t, 0.60f, 0.66f, 0.16f); f.Gain *= 1.08f; });
        // both, from the waist up, against the window
        S(15.08, 17.95, room, (f, p, t) => { room.Both("talk", 4.72 + (t - 15.08) * 0.97, V(0, 0, 1.05f)); room.Dress(null, false, false, true); room.Light(1, 0.55f); Calm(f, V(0.60f, 1.54f, 4.45f), V(0.50f, 1.54f, 4.25f), V(0.0f, 1.50f, 1.05f), V(0.0f, 1.50f, 1.05f), p); f.Lens = 38; Memory(f, t, 3.25f, 2.8f, 0.12f); });
        // his hand on her shoulder
        S(17.95, 19.47, room, (f, p, t) => { var o = V(0, 0, 1.0f); room.Both("touch", 0.40 + (t - 17.95) * 0.7, o); room.Dress(); room.Light(1, 1.4f); var h = o + room.He.Joint("hand_R", "touch_he", 1.0).Origin; Calm(f, h + V(0.12f, 0.17f, 1.34f), h + V(0.08f, 0.165f, 1.28f), h + V(0.045f, 0.040f, 0), h + V(0.035f, 0.036f, 0), p); f.Lens = 52; Memory(f, t, 1.30f, 1.2f, 0.14f); });
        // she listens
        S(19.47, 21.56, room, (f, p, t) => { room.Only(room.Her, "still_she", 3.95 + t - 19.47, V(0.16f, 0, 0.90f), -96); room.Dress(); room.Light(1, 1.1f); Calm(f, V(0.52f, 1.57f, 2.85f), V(0.44f, 1.57f, 2.72f), V(0.04f, 1.51f, 0.9f), V(0.03f, 1.51f, 0.9f), p); f.Lens = 56; Memory(f, t, 1.98f, 1.7f, 0.15f); });
        // the whole room
        S(21.56, 23.78, room, (f, p, t) => { room.Both("talk", 0.3 + t - 21.56, V(-0.30f, 0, 0.95f)); room.Dress(V(0.62f, 0.36f, 1.5f), true, true, true, 0.8f, 0.42f); room.Light(1, 0.8f); Calm(f, V(2.35f, 1.18f, 6.7f), V(2.10f, 1.19f, 6.4f), V(-0.02f, 1.36f, 0), V(-0.05f, 1.36f, 0), p); f.Lens = 31; Memory(f, t, 5.9f, 4.4f, 0.05f); });
        // he, from behind; his head goes down
        S(23.78, 26.23, room, (f, p, t) => { room.Her.Upright = 0; room.Only(room.He, "still_he", t - 23.78, V(-0.10f, 0, 0.95f), 168, "neck:9,3,0 head:13,5,0", SS(24.2, 25.7, t)); room.Dress(); room.Light(1, 1.2f); Calm(f, V(0.62f, 1.70f, 3.10f), V(0.54f, 1.70f, 2.98f), V(-0.10f, 1.625f, 0.95f), V(-0.10f, 1.615f, 0.95f), p); f.Lens = 45; Memory(f, t, 2.18f, 1.8f, 0.14f); });
        // she, from behind, at the glass
        S(26.23, 27.58, room, (f, p, t) => { room.Her.Upright = 0.55f; room.Only(room.Her, "still_she", 4.5 + t - 26.23, V(0.12f, 0, 0.62f), 158); room.Dress(); room.Light(1, 1.2f); Calm(f, V(-0.52f, 1.55f, 2.62f), V(-0.47f, 1.55f, 2.55f), V(0.10f, 1.49f, 0.62f), V(0.10f, 1.49f, 0.62f), p); f.Lens = 50; Memory(f, t, 2.02f, 1.7f, 0.14f); });
        // close together, the sun between them
        S(27.58, 30.66, room, (f, p, t) => { room.Her.Upright = 0; room.Both("hold", (t - 27.58) * 0.82, V(0, 0, 0.95f)); room.Dress(); room.Light(1, 0.35f); Calm(f, V(-0.34f, 1.62f, 3.95f), V(-0.28f, 1.61f, 3.72f), V(0.0f, 1.565f, 0.95f), V(0.0f, 1.565f, 0.95f), p); f.Lens = 46; Memory(f, t, 2.85f, 2.4f, 0.13f); });
        // her hands, over his shoulder
        S(30.66, 32.76, room, (f, p, t) => { room.Both("hold", 0.9 + (t - 30.66) * 0.62, V(0, 0, 0.95f), -62); room.Dress(); room.Light(1, 1.4f); Calm(f, V(0.80f, 1.60f, 2.86f), V(0.74f, 1.595f, 2.76f), V(0.00f, 1.44f, 0.95f), V(0.00f, 1.44f, 0.95f), p); f.Lens = 52; Memory(f, t, 1.70f, 1.5f, 0.14f); });
        // she goes; he stays where he is
        S(32.76, 34.02, room, (f, p, t) => { room.Apart("still_he", 1.0 + t - 32.76, V(-0.52f, 0, 2.45f), 172, "walk_she", t - 32.76, V(0.02f + room.Her.Pace("walk_she") * (float)(t - 32.76), 0, 0.80f), 90); room.Dress(null, false, false, true); room.Light(1, 1.1f); Calm(f, V(0.02f, 1.58f, 4.25f), V(0.06f, 1.58f, 4.15f), V(0.10f, 1.40f, 0.8f), V(0.16f, 1.40f, 0.8f), p); f.Lens = 40; Memory(f, t, 3.4f, 3.2f, 0.12f); f.Shutter = 0.010f; });
        // the same room, and nobody in it
        S(34.02, 35.20, room, (f, p, t) => { room.Nobody(); room.Dress(V(0.62f, 0.36f, 1.5f), true, true, true, 0.8f, 0.42f); room.Light(); Calm(f, V(2.35f, 1.18f, 6.7f), V(2.10f, 1.19f, 6.4f), V(-0.02f, 1.36f, 0), V(-0.05f, 1.36f, 0), p); f.Lens = 31; Memory(f, t, 5.9f, 4.4f, 0.05f); });

        // ---- 3. The news ----
        S(35.20, 36.55, stage, (f, p, t) => { stage.Her.Upright = 0; stage.Storm = 0; stage.Eye = V(-7, 2.1f, 16); stage.Lamps(0.25f + 0.65f * SS(35.55, 36.5, t)); stage.Lost(0.6f); stage.Block(V(0, 0.86f, -1.9f), 0, "still_she", 3.9 + t - 35.2, true, 0.6f); Calm(f, V(-7.5f, 2.1f, 16.5f), V(-6.6f, 2.2f, 15.8f), V(0.3f, 2.4f, -4), V(0.2f, 2.4f, -4), p); f.Lens = 26; f.Focus = 14; f.Blur = 0.02f; f.Lod = 7; Press(f, t); f.Gain *= Lerp(0.55f, 1f, SS(35.5, 36.5, t)); });
        S(36.55, 37.79, stage, (f, p, t) => { stage.Eye = V(1, 2, 12.3f); stage.Lamps(0.42f); stage.Lost(0.6f, 0.35f); stage.Block(V(0, 0.86f, -1.9f), 0, "still_she", 3.9 + t - 35.2, true, 0.6f); Calm(f, V(1.3f, 2.02f, 12.6f), V(0.9f, 2.12f, 12.0f), V(0, 2.20f, -3), V(0, 2.20f, -3), p); f.Lens = 46; f.Focus = 12.5f; f.Blur = 0.04f; f.Lod = 7; Press(f, t); });
        // she walks out to them; we stay behind her
        S(37.79, 40.19, stage, (f, p, t) => { stage.Behind(); stage.Lost(0); stage.Block(V(0.06f, 0.86f, -4.75f + stage.Her.Pace("walk_she") * (float)(t - 37.79)), 1, "walk_she", t - 37.79, true, 1.2f); Calm(f, V(-0.42f, 2.36f, -7.25f), V(-0.36f, 2.36f, -6.95f), V(0.12f, 2.16f, -2.0f), V(0.10f, 2.16f, -2.0f), p); stage.Eye = f.Pos; f.Lens = 42; f.Focus = Lerp(2.7f, 3.9f, p); f.Blur = 0.10f; f.Shutter = 0.010f; f.Lod = 7; Press(f, t); });
        S(40.19, 41.52, stage, (f, p, t) => { Calm(f, V(0.30f, 40.10f, 1.15f), V(0.16f, 40.09f, 1.08f), V(0.06f, 40.02f, 0.0f), V(-0.02f, 40.02f, 0.0f), p); f.Lens = 58; f.Focus = Lerp(1.24f, 1.02f, SS(0.15, 0.7, p)); f.Blur = 0.10f; f.Lod = 7; Press(f, t, 0.10f); });
        // at the microphones, over her shoulder: what she sees
        S(41.52, 44.92, stage, (f, p, t) => { stage.Behind(0.9f); stage.Lost(0); stage.AtDesk(t - 41.52, 1.2f, "neck:4,-6,0 head:3,-7,0"); Calm(f, V(-0.72f, 2.50f, -2.98f), V(-0.66f, 2.50f, -2.88f), V(-0.02f, 2.27f, -0.9f), V(-0.01f, 2.27f, -0.9f), p); stage.Eye = f.Pos; f.Lens = 40; f.Focus = 1.62f; f.Blur = 0.12f; f.Shutter = 0.010f; f.Lod = 7; Press(f, t); });
        S(44.92, 46.09, stage, (f, p, t) => { stage.Lamps(0.34f); stage.Lost(0.5f); stage.AtDesk(t - 41.52, 0.8f); Calm(f, V(5.85f, 1.78f, 5.1f), V(5.35f, 1.80f, 5.5f), V(1.7f, 1.78f, 0.2f), V(1.4f, 1.80f, 0.2f), p); stage.Eye = f.Pos; f.Lens = 36; f.Focus = 8.4f; f.Blur = 0.05f; f.Lod = 7; Press(f, t); });
        // her hand on the edge of the lectern
        S(46.09, 49.96, stage, (f, p, t) => { stage.Behind(0.8f); stage.Lost(0); stage.AtDesk(t - 41.52, 2.4f); var h = ProStageSet.RightHand; Calm(f, h + V(-0.60f, 0.33f, -0.50f), h + V(-0.55f, 0.32f, -0.46f), h + V(0.10f, -0.005f, 0.11f), h + V(0.10f, -0.005f, 0.11f), p); stage.Eye = f.Pos; f.Lens = 42; f.Focus = 0.84f; f.Blur = 0.09f; f.Shutter = 0.010f; f.Lod = 7; Press(f, t); });
        S(49.96, 51.12, stage, (f, p, t) => { stage.Lamps(0.34f); stage.Lost(0.5f); stage.AtDesk(t - 47.5, 0.8f); Calm(f, V(-5.2f, 1.83f, 5.5f), V(-4.95f, 1.80f, 5.25f), V(-1.5f, 1.75f, 0.0f), V(-1.35f, 1.75f, -0.2f), p); stage.Eye = f.Pos; f.Lens = 40; f.Focus = 2.2f; f.Blur = 0.055f; f.Lod = 7; Press(f, t); });
        S(51.12, 52.68, stage, (f, p, t) => { Calm(f, V(-0.52f, 40.03f, 0.92f), V(-0.40f, 40.04f, 0.88f), V(-0.30f, 40.02f, -0.1f), V(-0.22f, 40.02f, -0.1f), p); f.Lens = 74; f.Focus = Lerp(0.88f, 1.05f, SS(0.2, 0.8, p)); f.Blur = 0.11f; f.Lod = 7; Press(f, t, 0.10f); });
        // and then there is only light
        S(52.68, 56.08, stage, (f, p, t) => { float q = SS(53.4, 55.95, t); stage.Behind(0.7f); stage.Her.Upright = 0.8f; stage.Storm = q; stage.Lost(1 + 2 * SS(54.6, 56.0, t)); stage.Block(V(0, 0.86f, -1.72f), 0, "still_she", 3.95 + (t - 52.68) * 0.66, false, 1.2f + 3 * q); Calm(f, V(0.16f, 2.46f, -4.05f), V(0.06f, 2.44f, -3.55f), V(0.02f, 2.26f, 0), V(0.02f, 2.26f, 0), p); stage.Eye = f.Pos; f.Lens = 50; f.Focus = Lerp(2.2f, 1.9f, p); f.Blur = 0.11f; f.Shutter = 0.010f; f.Lod = 7; Press(f, t, 0.05f); f.Flash += 0.85f * Mathf.Pow(SS(54.7, 56.05, t), 1.6f); f.Gain *= 1 + 0.9f * q; });
        S(56.08, 56.49, street, (f, p, t) => { street.Cast(false, true, false, false, true, (float)(t - 55.9)); Calm(f, V(-1.0f, 0.86f, 25.6f), V(-0.9f, 0.88f, 25.5f), V(0.4f, 1.30f, 8), V(0.5f, 1.32f, 8), p); f.Lens = 40; f.Focus = 11; f.Blur = 0.035f; f.Shutter = 0.004f; f.Lod = 10; News(f, t); });
        // somebody has a voice
        S(56.49, 58.66, street, (f, p, t) => { street.Search(0, Vector3.Zero); street.Rain.SetShaderParameter(Nm.Of("energy"), 0.26f); street.Surge(0); street.Cast(true, false, false, true, true); street.Speak(0.4 + t - 56.49); Calm(f, V(0.10f, 2.42f, 8.55f), V(0.06f, 2.43f, 8.38f), V(-0.92f, 2.33f, 6.0f), V(-0.92f, 2.33f, 6.0f), p); f.Lens = 40; f.Focus = 2.45f; f.Blur = 0.07f; f.Shutter = 0.016f; f.Lod = 9; News(f, t); });
        S(58.66, 59.40, street, (f, p, t) => { street.Cast(true, false, true, false, true, (float)(t - 56.4)); Calm(f, V(-5.6f, 1.78f, 15.5f), V(-5.3f, 1.78f, 15.3f), V(1.2f, 1.62f, 0), V(1.4f, 1.62f, 0), p); f.Lens = 36; f.Focus = 7; f.Blur = 0.03f; f.Shutter = 0.004f; f.Lod = 10; News(f, t); });
        S(59.40, 61.67, queue, (f, p, t) => { queue.Enter(0, 0, false); queue.Glare(1); Calm(f, V(-33f, 7.4f, 66), V(-29.5f, 8.8f, 63), V(2f, 12.6f, 0), V(2.5f, 12.4f, 0), p); f.Lens = 20; f.Focus = 60; f.Blur = 0.006f; f.Gain = 1.22f; News(f, t); });
        S(61.67, 64.33, queue, (f, p, t) => { queue.Enter(0, 0, false); queue.Glare(1); Calm(f, V(9.6f, 1.72f, 18.4f), V(8.4f, 1.74f, 17.9f), V(-0.6f, 4.1f, 0), V(-1.0f, 4.2f, 0), p); f.Lens = 27; f.Focus = 9; f.Gain = 0.85f; f.Blur = 0.045f; f.Shutter = 0.020f; News(f, t); });
        S(64.33, 64.87, street, (f, p, t) => { street.Cast(false, false, true, false, true, (float)(t - 61.9)); Calm(f, V(-0.9f, 0.34f, 15.6f), V(-0.7f, 0.34f, 15.5f), V(0.0f, 0.62f, 8), V(0.2f, 0.62f, 8), p); f.Lens = 40; f.Focus = 5.4f; f.Blur = 0.04f; f.Shutter = 0.004f; f.Lod = 10; News(f, t); });
        S(64.87, 66.62, street, (f, p, t) => { street.Cast(false, false, false, false, true); Calm(f, V(-3.9f, 1.32f, -3.35f), V(-2.7f, 1.34f, -3.15f), V(0.9f, 1.42f, -6.5f), V(2.0f, 1.42f, -6.6f), p); f.Lens = 38; f.Focus = 3.6f; f.Blur = 0.05f; f.Shutter = 0.020f; f.Lod = 10; News(f, t); });
        // a hand on the other side
        S(66.62, 68.52, street, (f, p, t) => { street.Cast(true, false, false, false, false); street.Palm(t - 66.62); var o = ProStreetSet.PalmAt; Calm(f, o + V(-0.42f, 0.14f, -1.12f), o + V(-0.37f, 0.13f, -1.06f), o + V(-0.02f, 0.03f, 0.1f), o + V(-0.01f, 0.03f, 0.1f), p); f.Lens = 44; f.Focus = 1.16f; f.Blur = 0.08f; f.Shutter = 0.020f; f.Lod = 9; News(f, t); });
        S(68.52, 69.61, street, (f, p, t) => { street.Cast(true, false, false, false, true); street.Surge(SS(68.45, 69.3, t)); Calm(f, V(-2.9f, 1.86f, 4.6f), V(-2.4f, 1.90f, 3.4f), V(0.3f, 1.62f, -8), V(0.6f, 1.60f, -8), p); f.Lens = 26; f.Focus = 5.5f; f.Blur = 0.03f; f.Shutter = 0.006f; f.Lod = 10; News(f, t); });
        S(69.61, 71.14, street, (f, p, t) => { street.Surge(0); street.Cast(false, false, true, false, false, (float)(t - 67.0)); Calm(f, V(-0.6f, 0.92f, 16.4f), V(-0.4f, 0.93f, 16.1f), V(2.6f, 1.45f, 1.0f), V(2.7f, 1.48f, 1.0f), p); f.Lens = 42; f.Focus = 8.0f; f.Blur = 0.045f; f.Shutter = 0.004f; f.Lod = 10; News(f, t); });
        S(71.14, 74.20, street, (f, p, t) => { street.Surge(0.35f); street.Search(15, V(-2.4f + 2.6f * (float)Math.Min(1, (t - 71.14) / 1.2), 0, -2.4f)); street.Rain.SetShaderParameter(Nm.Of("energy"), 0.22f); street.Cast(true, false, false, false, true); float q = (float)Math.Min(1, (t - 71.14) / 1.4); Calm(f, V(-6.6f, 8.8f, 15.5f), V(-5.4f, 7.6f, 13.2f), V(1.1f, 0.4f, -3.0f), V(1.4f, 0.5f, -4.0f), q); f.Lens = 24; f.Focus = 17; f.Blur = 0.010f; f.Shutter = 0.006f; f.Gain = 1.15f; f.Lod = 10; News(f, t); });

        // ---- 4. The narration ----
        S(74.20, 76.00, hall, (f, p, t) => { hall.Lit((float)Lerp(-60, 14, SS(74.15, 75.35, t))); Calm(f, V(0.0f, 0.62f, 6.2f), V(0.0f, 0.66f, 5.4f), V(0, 1.45f, -20), V(0, 1.45f, -20), p); f.Lens = 22; f.Focus = 5.5f; f.Blur = 0.025f; });
        S(76.00, 78.63, hall, (f, p, t) => { hall.Lit(20, false, 99, 0.30f); hall.Walk(t - 76.0, 0.4f); Calm(f, V(-0.46f, 1.34f, 3.9f), V(-0.36f, 1.35f, 2.6f), V(0.06f, 1.30f, -8), V(0.06f, 1.30f, -8), p, 0.6f); f.Lens = 38; f.Focus = Lerp(3.6f, 4.6f, p); f.Gain = 1.15f; f.Blur = 0.05f; f.Shutter = 0.010f; });
        S(78.63, 81.02, hall, (f, p, t) => { hall.Lit(-999, true); var o = ProHallSet.FanAt; Calm(f, o + V(-1.9f, -0.85f, 3.0f), o + V(-1.35f, -0.70f, 2.75f), o + V(0.10f, 0.10f, 0), o + V(0.08f, 0.08f, 0), p); f.Lens = 30; f.Focus = 3.3f; f.Blur = 0.05f; f.Shutter = 0.018f; });
        S(81.02, 82.66, hall, (f, p, t) => { hall.Lit(20); hall.Near(true); Calm(f, V(0.52f, 1.16f, 3.30f), V(0.46f, 1.22f, 3.12f), V(1.02f, 1.14f, 1.9f), V(1.04f, 1.20f, 1.4f), p); f.Lens = 38; f.Focus = Lerp(0.95f, 1.15f, SS(0.2, 0.8, p)); f.Blur = 0.07f; f.Gain = 1.15f; });
        S(82.66, 85.79, canyon, (f, p, t) => { Calm(f, V(0.5f, 7.5f, 7.2f), V(0.2f, 2.2f, 6.2f), V(0, 1.5f, -12), V(0, 0.6f, -14), p); f.Lens = 24; f.Focus = 14; f.Blur = 0.022f; });
        S(85.79, 87.42, town, (f, p, t) => { var o = ProTownSet.Pylon0; Calm(f, o + V(13f, 1.7f, 30), o + V(10.5f, 1.9f, 27), o + V(-34, 27, -90), o + V(-36, 28, -90), p); f.Lens = 21; f.Focus = 40; f.Blur = 0.008f; f.Far = 12000; f.Near = 0.2f; });
        S(87.42, 90.71, town, (f, p, t) => { Calm(f, V(330, 172, 690), V(255, 158, 560), V(-80, 92, -260), V(-100, 88, -330), p); f.Lens = 28; f.Blur = 0; f.Focus = 500; f.Far = 12000; f.Near = 1f; });
        S(90.71, 92.36, town, (f, p, t) => { Calm(f, V(-330, 560, 1050), V(-290, 600, 960), V(-40, -10, -420), V(-30, -20, -450), p); f.Lens = 24; f.Blur = 0; f.Focus = 900; f.Far = 14000; f.Near = 2f; });
        S(92.36, 94.04, sea, (f, p, t) => { Calm(f, V(-10.5f, -2.2f, 15.5f), V(-9.3f, -2.1f, 14.4f), V(1.6f, 0.2f, 0.0f), V(1.9f, 0.2f, 0.0f), p); f.Lens = 27; f.Focus = 16f; f.Blur = 0.02f; f.Far = 9500; f.Shutter = 0.016f; });
        S(94.04, 97.17, reef, (f, p, t) => { Calm(f, V(-0.7f, 1.62f, 4.6f), V(0.2f, 1.95f, 2.9f), V(0.5f, 0.9f, -6), V(1.0f, 1.25f, -8), p); f.Lens = 26; f.Focus = Lerp(2.6f, 5.0f, p); f.Blur = 0.032f; });
        S(97.17, 99.05, sea, (f, p, t) => { Calm(f, V(-21f, -2.75f, 40), V(-19f, -2.7f, 38.5f), V(6, 0.4f, -5), V(7.5f, 0.4f, -5), p); f.Lens = 30; f.Focus = 30; f.Blur = 0.016f; f.Far = 9500; f.Shutter = 0.024f; });
        S(99.05, 100.63, sea, (f, p, t) => { Calm(f, V(20, -1.7f, 70), V(22, -1.3f, 68), V(52, 9.5f, -60), V(54, 10.0f, -60), p); f.Lens = 28; f.Gain = 0.60f; f.ProLook = sea.ProLook with { Contrast = sea.ProLook.Contrast * 1.30f }; f.Focus = 45; f.Blur = 0.008f; f.Far = 9500; });
        S(100.63, 102.31, queue, (f, p, t) => { queue.Enter(t - 100.63, 10.6f); queue.Glare(0.16f); Calm(f, V(-0.55f, 1.42f, 17.6f), V(-0.40f, 1.45f, 16.4f), V(0.1f, 2.75f, 0), V(0.1f, 2.85f, 0), p); f.Lens = 34; f.Focus = 6.5f; f.Blur = 0.035f; f.Shutter = 0.010f; f.Gain = 0.55f; f.ProLook = queue.ProLook with { News = 0 }; });
        S(102.31, 104.02, ward, (f, p, t) => { ward.Block(t - 102.31, -5.2f, 0.35f); Calm(f, V(-5.9f, 1.62f, 5.4f), V(-5.2f, 1.62f, 5.2f), V(1.2f, 1.20f, -8), V(1.6f, 1.20f, -8), p); f.Lens = 28; f.Focus = 5.2f; f.Blur = 0.045f; f.Shutter = 0.010f; });
        S(104.02, 105.71, ward, (f, p, t) => { ward.Block(t - 104.02, 1.4f, 1.35f); Calm(f, V(0.75f, 1.36f, 3.3f), V(0.62f, 1.38f, 3.0f), V(2.35f, 1.12f, -0.6f), V(2.2f, 1.14f, -0.8f), p); f.Lens = 40; f.Focus = 3.4f; f.Blur = 0.045f; f.Shutter = 0.010f; });
        S(105.71, 108.97, ward, (f, p, t) => { ward.Block(0, 99); Calm(f, V(0, 1.75f, 4.6f), V(0, 2.55f, 1.2f), V(0, 1.10f, -14), V(0, 0.75f, -18), p); f.Lens = 24; f.Focus = 7; f.Blur = 0.026f; f.Shutter = 0.010f; });
        S(108.97, 112.30, endless, (f, p, t) => { endless.Die(-1e5f); Calm(f, V(0, 1.7f, 12), V(0, 11.0f, 6), V(0, 2.6f, -30), V(0, 0.8f, -60), p); f.Lens = 22; f.Focus = 18; f.Blur = 0.014f; });
        S(112.30, 117.14, dry, (f, p, t) => { Calm(f, V(-11.5f, 0.86f, 13.5f), V(-8.6f, 1.10f, 11.2f), V(2.0f, 6.3f, -30), V(2.8f, 6.7f, -30), p); f.Lens = 22; f.Focus = 22; f.Blur = 0.022f; f.Far = 9500; });
        S(117.14, Prologue.Dry, endless, (f, p, t) => { endless.Die(Lerp(-420, 26, Mathf.Pow((float)Math.Clamp((t - 117.35) / 2.75, 0, 1), 0.72f))); Calm(f, V(0, 11.5f, 6), V(0, 9.0f, 8), V(0, 0.8f, -58), V(0, 1.2f, -50), p); f.Lens = 24; f.Focus = 30; f.Blur = 0.010f; f.Fade = 1 - SS(120.12, 120.36, t); });

        // ---- the same Earth ----
        S(Prologue.Dry, Prologue.End, earth, (f, p, t) =>
        {
            Orbit(f); earth.At((float)(t - Prologue.Dry), true);
            foreach (var (at, len, k) in new[] { (130.65, 0.118, 0.37f), (131.28, 0.197, 0.66f), (131.80, 0.196, 0.86f), (132.045, 0.315, 1f) }) if (t >= at && t < at + len) f.Damage = Mathf.Max(f.Damage, k * (1 - SS(0.25, 1.0, (t - at) / len)));
            f.Loss = SS(132.02, 132.38, t);
        });
        return l;
    }
}

"""
A four-minute walk through the sound of the first expedition, mixed at the levels the game uses.
  python art/audio_reel.py out.ogg      writes the reel and prints what happens when
"""
import sys
from audio_lib import *
import audio_build
BUS = dict(bed=-3, machine=-3, music=-4, ui=-4)
LOG = []
def main(out):
    D = 262; n = ns(D); mix = np.zeros((2, n), np.float32)
    def snd(name): q = os.path.join(PARTS, name + ".ogg"); x = sf.read(q if os.path.exists(q) else os.path.join(OUT, name + ".ogg"), always_2d=True)[0].T; return x if x.shape[0] == 2 else np.vstack([x, x]) * .8
    def one(t, name, db=None, p=0., say=None, bus=None):
        c = CUES[name]; g = (c["db"] if db is None else db) + (BUS.get(c["role"], 0) if bus is None else bus); a = (p + 1) * np.pi / 4; x = snd(name) * np.array([[np.cos(a)], [np.sin(a)]]) * 1.4142; add(mix, x, t, float(dbg(g)))
        if say: LOG.append((t, say))
    def bed(t0, t1, name, db=0., fi=2., fo=2., p=0., say=None, bus=None):
        c = CUES[name]; x = snd(name); m = ns(t1 - t0); y = np.take(x, np.arange(m) % x.shape[1], axis=1) if c["loop"] else x[:, :m]; m = y.shape[1]; e = np.clip(tt(m) / max(fi, .01), 0, 1) * np.clip((m / SR - tt(m)) / max(fo, .01), 0, 1); a = (p + 1) * np.pi / 4
        add(mix, y * e * np.array([[np.cos(a)], [np.sin(a)]]) * 1.4142, t0, float(dbg(db + (BUS.get(c["role"], 0) if bus is None else bus))))
        if say: LOG.append((t0, say))
    def walk(t, kind, k, gap=.62, db=-9):
        for i in range(k): one(t + i * gap + .02 * np.sin(i * 2.3), f"step_{kind}_{i % (5 if kind == 'soft' else 6) + 1}", db, .12 * (-1) ** i)
    bed(0, 24, "bed_pod", 0, 2, 3, say="In the pod: a slow pump, ice on the glass"); bed(1, 60, "mus_waking", -6, 3, 6, say="mus_waking"); one(5, "servo_hand_1", say="The hand lifts, clears the frost"); one(6.2, "frost_wipe_1"); one(8.0, "frost_wipe_2"); one(11, "pod_release", say="The seal breaks"); one(15.2, "pod_open"); walk(20, "metal", 4)
    bed(22, 62, "bed_flank", 0, 3, 3, say="Out into the ship"); one(23.6, "door_open", -3); walk(26, "metal", 9); bed(30, 42, "hum_fab", -3, 4, 4, .5, "Past fabrication: arms, a press"); one(33, "arm_move_2", None, .5); bed(36.5, 41, "weld_loop", -6, .05, .1, -.5, "A crawler welding"); one(36, "weld_start", -4, -.5); one(41, "weld_stop", -4, -.5); one(42.4, "crawl_chirp_2", None, -.4)
    for i in range(12): one(43 + i * .11, f"crawl_step_{i % 8 + 1}", None, -.5 + .06 * i)
    walk(40, "grate", 8); bed(46, 62, "hum_archive", 0, 4, 4, -.4, "The mind archive"); one(50, "tray_slide_1", None, -.3); walk(47, "metal", 12)
    one(61, "door_open", -2, say="The bridge: almost silence"); bed(61, 98, "bed_bridge", 2, 2, 2); walk(63.5, "glass", 6); one(68, "chair_sit", say="The chair: sit, turn, lock, glide to the glass"); one(70, "chair_turn"); one(73, "chair_lock"); one(74.6, "chair_glide"); one(76.4, "chair_arms"); one(78.6, "chair_stop")
    for i in range(16): one(80.4 + i * .085, f"ui_type_{i % 4 + 1}", say="Text and controls" if i == 0 else None)
    one(82.4, "ui_move"); one(82.9, "ui_select"); one(83.8, "ui_launch_ready", say="Ready"); one(87.2, "switch_guard"); one(88.2, "switch_throw", say="The switch"); one(89.6, "launch_clamps", say="Six clamps let go"); bed(93, 105.0, "engine_ignite", 0, .01, .001, say="Ignition (light at 102.5 s)", bus=-3); bed(105, 122, "engine_loop", 0, .001, .15, say="The burn"); one(110, "hull_groan_3"); one(121.9, "engine_cut", 0, say="Engines cut", bus=-3); one(125, "hull_tick_2")
    bed(124, 170, "bed_spine", 0, 4, 3); bed(126, 171, "mus_cruise_2", -6, 4, 4, say="Cruise: the spine, mus_cruise_2"); bed(130, 142, "hum_switchgear", 0, 3, 3, .3); one(134, "breaker_throw_1", -2, .3, "Switchgear: the breakers"); one(136.2, "breaker_throw_2", -2, .3); one(136.4, "breaker_arc", -4, .3); bed(142, 156, "hum_fibre", 0, 3, 3, -.3); one(146, "fibre_pick_1", None, -.3, "The fibre arch: find the dead strand, join it"); one(148, "fibre_join", None, -.3); one(150.2, "fibre_live")
    bed(158, 182, "gate_near", 0, 9, .3, say="The gate"); one(172, "cross_enter", 0, say="Drawn in (no return at 180.7 s)", bus=-3); X = snd("cross_inside")[:, ns(16):]; X[:, :ns(.4)] *= np.linspace(0, 1, ns(.4)); add(mix, X, 183.0, float(dbg(-3))); LOG.append((183.0, "The passage (its last 14 seconds)")); one(197.0, "cross_silence", 4, say="Silence", bus=-3); one(202.5, "cross_arrive", 0, say="Another sun", bus=-3)
    one(221, "team_call", say="A team calls, and is lost"); one(223.4, "team_lost"); one(229, "grove_open", -2, say="Home: the Grove opens"); bed(236, 262, "bed_grove_alive", 0, 8, 4); one(241.5, "life_first", 0, say="The first living thing"); one(252.5, "leaf_1"); bed(249, 262, "water_1", -3, 4, 4, .4)
    mix = limit(np.asarray(mix, float) * float(dbg(3)), -1.2); e = ns(3); mix[:, -e:] *= np.linspace(1, 0, e)
    y = mix.T.astype(np.float32)
    with sf.SoundFile(out, "w", SR, 2, format="OGG", subtype="VORBIS", compression_level=.4) as f:
        for i in range(0, len(y), 16384): f.write(y[i:i + 16384])
    print(f"{out}  {D} s, {loud(mix):.1f} LUFS, peak {20*np.log10(np.abs(mix).max()):.1f} dB"); [print(f"  {int(t)//60}:{int(t)%60:02d}  {s}") for t, s in sorted(LOG)]
if __name__ == "__main__": main(sys.argv[1])

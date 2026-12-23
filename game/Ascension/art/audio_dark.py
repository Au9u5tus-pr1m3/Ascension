"""What is heard between two scenes, while nothing can be seen: a slow, deep beat, like something large and calm waiting in the dark. It runs while the ship is read, however long that takes, and goes when the first light comes."""
from audio_lib import *

@cue("dark_pulse", "bed", -31, 1, True, note="Runs in the dark between the film and the pod, until his eyes open. Two soft strokes, a long rest, and the air of a small closed place. No two beats are quite the same.")
def dark_pulse(c):
    r = rng(c["name"]); beat = 1.76; k = 27; n = loopn(beat * k); y = np.zeros(n); step = n / SR / k; late = np.convolve(np.r_[r.standard_normal(2), r.standard_normal(k)], [.25, .5, .25], "valid") * .07; push = 1 + .16 * r.standard_normal(k)
    for i in range(k):
        for at, g, f0 in ((0., 1., 41.), (.36, .62, 49.)):
            fs = f0 * np.array([1, 1.62, 2.38, 3.4]) * (1 + .012 * r.standard_normal(4)); h = bank(fs, np.array([.62, .40, .24, .13]), np.array([1, .55, .26, .10]), 1.3)
            h = conv(h, pulse(.016))[:h.shape[-1]]; addc(y, h * np.clip(push[i], .7, 1.25) * g, i * step + late[i] + at * (1 + .05 * r.standard_normal()) + .02)
    y = unit(y); air = cnoise(n, [(60, -6), (140, 0), (320, -8), (900, -24), (3000, -44)], r)[0] if cnoise(16, [(60, 0), (900, 0)], r).ndim == 2 else cnoise(n, [(60, -6), (140, 0), (320, -8), (900, -24), (3000, -44)], r)
    q = np.arange(n) / n; air = unit(air) * (.6 + .4 * wander(n, .05, .3, r)); return y + .16 * air

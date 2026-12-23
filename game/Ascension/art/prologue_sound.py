"""The film's sound. Runs Praj's own mix script (ProloguePreview/edit/mix.py) with one change: the newsreader no longer names anybody.
"Confirmed in the last hour. The volunteer, [known to the public only as ...,] has become the first human being" - the bracket is cut out of the
take, "volunteer" is given the falling end it needs now, and the part before the join moves later, so every word after it stays where the picture expects it.
   python3 prologue_sound.py <ProloguePreview/edit folder> <Audio Ascension folder> <folder for the result> [--as-it-was]"""
import sys, numpy as np
from pathlib import Path
R = 48000
# seconds in the take: the last sound of "hour." from and to, start of "The", where the last vowel of "volunteer" begins to fall, its end, the start of "has"; how long he rests between the sentences
OUR, HOUR, THE, FALL, VOLUNTEER, HAS, REST = 1.390, 1.492, 1.600, 2.105, 2.212, 4.372, 0.80

def glide(x, f_from, f_to, longer, high=340, low=170):
    """Bend the pitch of a short voiced piece and stretch it, one period of the voice at a time."""
    lo, hi = int(R / high), int(R / low); marks = [int(np.argmax(x[:hi]))]
    while True:                                         # one mark on the peak of every period
        a = marks[-1]; w = x[a:a + 2 * hi + 200]
        if len(w) < 2 * hi: break
        c = [np.dot(w[:400], w[k:k + 400]) / (np.linalg.norm(w[:400]) * np.linalg.norm(w[k:k + 400]) + 1e-9) for k in range(lo, hi)]; k = lo + int(np.argmax(c)); s = max(0, a + k - 25); marks.append(s + int(np.argmax(x[s:a + k + 25])))
    n = round(len(x) * longer); y = np.zeros(n + 2 * hi); t = float(marks[0]); m = np.array(marks); per = np.diff(m)
    while t < n:
        q = t / n; i = int(np.argmin(abs(m - q * len(x)))); p = int(per[min(i, len(per) - 1)]); a = m[i]; w = np.hanning(2 * p + 1); g = np.zeros(2 * p + 1); l = max(0, a - p); r = min(len(x), a + p + 1); g[l - a + p:r - a + p] = x[l:r]
        b = int(round(t)) - p; l = max(0, -b); y[b + l:b + 2 * p + 1] += (g * w)[l:]; t += R / (f_from + (f_to - f_from) * q)
    return y[:n]

def without_the_name(x):
    n = lambda s: round(s * R); fall = lambda k: np.cos(np.linspace(0, np.pi / 2, k)); rise = lambda k: np.sin(np.linspace(0, np.pi / 2, k))
    k = n(.006); join = lambda p, q: np.concatenate([p[:-k], p[-k:] * fall(k) ** 2 + q[:k] * rise(k) ** 2, q[k:]])
    a = join(x[:n(OUR)].copy(), glide(x[n(OUR):n(HOUR)], 131, 104, 1.6, 190, 95)); a[-n(.12):] *= fall(n(.12)) ** 2
    b = x[n(THE):n(FALL)].copy(); b[:n(.012)] *= rise(n(.012)) ** 2; b = join(b, glide(x[n(FALL):n(VOLUNTEER)], 290, 206, 1.32)); b[-n(.045):] *= fall(n(.045))
    y = np.zeros_like(x); s = n(HAS); c = x[s:].copy(); c[:n(.008)] *= rise(n(.008)); y[s:] += c      # "has" and all that follows: untouched
    j = s + n(.018) - len(b); y[j:j + len(b)] += b; i = j - n(REST) - len(a); y[i:i + len(a)] += a
    print('P3 reader starts', round(37.2 + i / R + .12, 3), 'the volunteer', round(37.2 + j / R, 3), 'has become', round(37.2 + HAS, 3)); return y

if __name__ == '__main__':
    EDIT, AUDIO, OUT = Path(sys.argv[1]).resolve(), Path(sys.argv[2]).resolve(), Path(sys.argv[3]).resolve()
    (OUT / 'film').mkdir(parents=True, exist_ok=True); (OUT / 'proof').mkdir(exist_ok=True); s = (EDIT / 'mix.py').read_text(encoding='utf-8')
    def change(a, b):
        global s
        assert s.count(a) == 1, (s.count(a), a); s = s.replace(a, b)
    change("edit=Path(__file__).resolve().parent", f"edit=Path({str(EDIT)!r})")
    change("film=Path(sys.argv[1]).resolve() if len(sys.argv)>1 else edit.parent / 'film'", f"film=Path({str(OUT / 'film')!r})")
    change("original=Path(sys.argv[2]).resolve() if len(sys.argv)>2 else edit.parents[2] / 'Audio Ascension'", f"original=Path({str(AUDIO)!r})")
    change("film.parent/'proof'/'Noah_and_Mira_Voices.mp3'", "film.parent/'proof'/'two_voices.mp3'")
    if '--as-it-was' not in sys.argv:
        change("    if kind=='crowd':room(s,x,.33,.76)\n", "    if n=='report':x=without_the_name(x)\n    if kind=='crowd':room(s,x,.33,.76)\n")
        change("(36.88,3),(37.2,-2)", "(36.9,3),(37.5,6),(38.25,5.6),(38.66,-2)")   # until he speaks the music and the storm of shutters carry the picture
        a = "for at in (36.62,43.15,49.62): layer('p3_press_flashes',at,6.46,-41.5,.16,.42)"; change(a, a + "\nlayer('p3_press_flashes',35.8,3.3,-32.0,.6,.7,2.1)")
    exec(compile(s, str(EDIT / 'mix.py'), 'exec'), {'__name__': '__main__', '__file__': str(EDIT / 'mix.py'), 'without_the_name': without_the_name})

"""
Listening with numbers and pictures.
  python art/audio_check.py              table of every cue, with warnings
  python art/audio_check.py step_ bed_   only names that start so
  python art/audio_check.py --sheet out.png step_metal   spectrogram sheet (log frequency) to look at
"""
import sys, os, glob
from audio_lib import *

BANDS = [("sub", 20, 60), ("low", 60, 250), ("lomid", 250, 1000), ("mid", 1000, 2000), ("harsh", 2000, 5000), ("high", 5000, 10000), ("air", 10000, 20000)]
def bands(x):
    m = np.atleast_2d(x); n = min(8192, m.shape[-1]); f, p = sg.welch(m, SR, nperseg=n, axis=-1); p = p.mean(0); tot = p.sum() + 1e-20
    return [10 * np.log10(p[(f >= a) & (f < b)].sum() / tot + 1e-12) for _, a, b in BANDS]
def seam(x):
    """How the join compares with the rest of the loop: click energy (dB over the median) and the step in level."""
    m = np.atleast_2d(x); y = np.concatenate([m[:, -SR:], m[:, :SR]], -1); d = np.abs(np.diff(m, axis=-1)).max(0); j = np.abs(m[:, 0] - m[:, -1]).max() / (np.percentile(d, 99.5) + 1e-12)
    h = np.square(hp(y, 5000, 4)).sum(0); b = 96; e = h[:len(h) // b * b].reshape(-1, b).mean(1); k = len(e) // 2; around = np.concatenate([e[20:k - 6], e[k + 6:-4]])
    click = 10 * np.log10(e[k - 2:k + 2].max() / (np.percentile(around, 95) + 1e-7 * np.mean(m ** 2) + 1e-15) + 1e-9)
    lv = lambda z: 10 * np.log10(np.mean(z ** 2) + 1e-15); q = ns(.25); step = lv(m[:, -q:]) - lv(m[:, :q])
    return j, click, step
def report(path):
    x, sr = sf.read(path, always_2d=True); x = x.T; name = os.path.basename(path)[:-4]; assert sr == SR, name
    pk = 20 * np.log10(np.abs(x).max() + 1e-12); dc = np.abs(x.mean(-1)).max(); I = loud(x); M = loud(x, .1); b = bands(x)
    return dict(name=name, dur=x.shape[-1] / SR, ch=x.shape[0], peak=pk, dc=dc, I=I, M=M, bands=b, x=x)
def warns(q, loop):
    w = []; b = q["bands"]
    if q["peak"] > -.3: w.append("HOT")
    if q["dc"] > .002: w.append("DC")
    if b[4] > max(b[1], b[2], b[3], b[0]) + 1: w.append("harsh 2-5k leads")
    if b[5] > max(b[:5]): w.append("hiss leads")
    if loop:
        j, c, s = seam(q["x"])
        if j > 1.6: w.append(f"seam jump {j:.1f}")
        if c > 4: w.append(f"seam click {c:+.1f}")
        if q["ch"] == 2:
            k = np.corrcoef(q["x"])[0, 1]
            if k < -.2: w.append(f"phasey {k:.2f}")
    return w
def sheet(paths, out, cols=3, w=430, h=250, zoom=None):
    import matplotlib; matplotlib.use("Agg"); import matplotlib.pyplot as plt
    rows = -(-len(paths) // cols); fig, ax = plt.subplots(rows, cols, figsize=(cols * w / 72, rows * h / 72), squeeze=False)
    for a in ax.flat: a.axis("off")
    for a, p in zip(ax.flat, paths):
        x, _ = sf.read(p, always_2d=True); m = x.mean(1); m = m if zoom is None else m[ns(zoom[0]):ns(zoom[1])]; n = len(m); W = 4096 if n > SR * 6 else 2048 if n > SR * 1.5 else 1024
        hop = max(32, n // 700); _, t, S = sg.stft(m, SR, nperseg=W, noverlap=max(W - hop, 0), nfft=max(W, 4096)); f = np.fft.rfftfreq(max(W, 4096), 1 / SR)
        g = np.geomspace(25, 20000, 220); L = 20 * np.log10(np.abs(S) + 1e-7); I = np.empty((220, L.shape[1])); k = np.interp(g, f, np.arange(len(f))); i = np.minimum(k.astype(int), len(f) - 2)
        I = L[i] * (1 - (k - i))[:, None] + L[i + 1] * (k - i)[:, None]; top_ = np.percentile(I, 99.8)
        a.axis("on"); a.imshow(I, origin="lower", aspect="auto", cmap="magma", vmin=top_ - 70, vmax=top_, extent=[0, n / SR, 0, 220])
        tick = [50, 100, 200, 500, 1000, 2000, 5000, 10000]; a.set_yticks(np.interp(np.log(tick), np.log(g), np.arange(220)), ["50", "100", "200", "500", "1k", "2k", "5k", "10k"], fontsize=7); a.tick_params(axis="x", labelsize=7)
        e = np.abs(m[:n // 400 * 400]).reshape(400, -1).max(1); a.plot(np.linspace(0, n / SR, 400), e / (e.max() + 1e-9) * 45, color="#7fe0ff", lw=.7)
        a.set_title(f"{os.path.basename(p)[:-4]}  top {top_:.0f} dB  pk {20*np.log10(abs(x).max()+1e-9):.1f}", fontsize=8); a.set_ylim(0, 220)
    plt.tight_layout(pad=.4); plt.savefig(out, dpi=72); plt.close(fig)

if __name__ == "__main__":
    a = sys.argv[1:]; out = None; zoom = None
    if "--zoom" in a: i = a.index("--zoom"); zoom = (float(a[i + 1]), float(a[i + 2])); del a[i:i + 3]
    if a[:1] == ["--sheet"]: out = a[1]; a = a[2:]
    files = sorted(p for p in glob.glob(OUT + "/*.ogg") if not a or any(os.path.basename(p).startswith(k) for k in a))
    if out: sheet(files, out, zoom=zoom); print(out, len(files)); sys.exit()
    try: import audio_build; reg = CUES
    except Exception as e: print("no registry:", e); reg = {}
    print(f"{'cue':18s} {'sec':>6s} ch {'peak':>6s} {'LUFS':>6s} {'M100':>6s} | " + " ".join(f"{n:>5s}" for n, *_ in BANDS))
    for p in files:
        q = report(p); w = warns(q, reg.get(q["name"], {}).get("loop", False))
        print(f"{q['name']:18s} {q['dur']:6.2f} {q['ch']:2d} {q['peak']:6.1f} {q['I']:6.1f} {q['M']:6.1f} | " + " ".join(f"{v:5.0f}" for v in q["bands"]) + ("   <- " + ", ".join(w) if w else ""))

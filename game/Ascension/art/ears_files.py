"""
Every sound file by itself, measured for the faults an ear notices. Prints only what is suspicious (or everything with --all).
  python3 art/ears_files.py [FOLDER] [--all] [names...]
 loops:  shorter than a minute; hiss; a steady whistle; one event that stands out and will be recognised; a join that clicks or steps
 others: a late start (over 30 ms), an end that is cut off, clipping, an offset, a needle (peak far over the body)
"""
import sys, os, glob; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from audio_lib import *
import audio_build                                                                          # fills CUES
from concurrent.futures import ProcessPoolExecutor
db = lambda v: 20 * np.log10(np.abs(v) + 1e-12)
LAND = {}
try:
    import land_audio; LAND = land_audio.MINE
except Exception as e: print('no land_audio:', e)
def one(p):
    n = os.path.basename(p)[:-4]; c = CUES.get(n) or LAND.get(n) or {}; x, sr = sf.read(p, always_2d=True); x = x.T; m = x.mean(0); L = len(m) / sr; loop = bool(c.get('loop')); music = c.get('role') == 'music'; w = []; pk = db(x).max(); I = loud(x, None, loop); M = loud(x, .1)
    if pk > -.4: w.append(f'clips {pk:.1f}')
    if abs(x.mean(1)).max() > .002: w.append(f'offset {abs(x.mean(1)).max():.4f}')
    f, P = sg.welch(m, sr, nperseg=min(16384, len(m))); T = P.sum() + 1e-20; share = lambda a, b: 10 * np.log10(P[(f >= a) & (f < b)].sum() / T + 1e-12)
    if loop and not music:
        if L < 59: w.append(f'SHORT LOOP {L:.0f} s')
        if share(4000, 20000) > -16: w.append(f'hiss {share(4000, 20000):.0f} dB')
        lp_ = 10 * np.log10(P + 1e-20); k = 61; md = sg.medfilt(lp_, k); q = (f > 250) & (f < 9000); t = (lp_ - md)[q]; j = t.argmax(); lev = lp_[q][j] - 10 * np.log10(T)
        if t[j] > 15 and lev > -26: w.append(f'whistle {f[q][j]:.0f} Hz +{t[j]:.0f}')
        h = sr // 20; k = len(m) // h; e = 10 * np.log10(np.square(m[:k * h]).reshape(k, h).mean(1) + 1e-14); S = np.abs(np.fft.rfft(m[:k * h].reshape(k, h) * np.hanning(h), axis=1)) ** 2; ff = np.fft.rfftfreq(h, 1 / sr); fb = np.geomspace(80, 9000, 13); E = np.stack([10 * np.log10(S[:, (ff >= a) & (ff < b)].mean(1) + 1e-14) if ((ff >= a) & (ff < b)).any() else np.zeros(k) for a, b in zip(fb, fb[1:])], 1); up = (E - np.median(E, 0)); z = np.sort(up.max(1))[::-1]; out = z[0] - z[min(k - 1, 60)]
        if out > 14: w.append(f'one event +{out:.0f} dB over the next ones at {up.max(1).argmax() / 20:.0f} s')
        dm = np.abs(np.diff(m)); jump = abs(m[0] - m[-1]) / (np.percentile(dm, 99.9) + 1e-12); a = int(.25 * sr); st = 10 * np.log10((np.mean(m[:a] ** 2) + 1e-14) / (np.mean(m[-a:] ** 2) + 1e-14)); hf = sg.sosfilt(sg.butter(4, 6000, 'hp', fs=sr, output='sos'), np.concatenate([m[-sr:], m[:sr]])) ** 2; b = 96; g = hf[:len(hf) // b * b].reshape(-1, b).mean(1); k = sr // b; cl = 10 * np.log10(g[k - 2:k + 3].max() / (np.percentile(np.delete(g[20:-4], np.arange(k - 30, k - 14)), 98) + 1e-13)) if g[k - 2:k + 3].max() > 10 ** -8.2 else 0      # below -82 dBFS nobody hears a click
        if jump > 1.5: w.append(f'join jumps {jump:.1f}')
        if cl > 5: w.append(f'join clicks +{cl:.0f} dB')
        if abs(st) > 5: w.append(f'join steps {st:+.0f} dB')
    else:
        a = np.abs(x).max(0); on = np.argmax(a > 10 ** ((pk - 34) / 20)) / sr
        if on > .030 and not music and L < 4: w.append(f'late by {on*1000:.0f} ms')
        z = db(np.sqrt(np.mean(m[-int(.004 * sr):] ** 2))) - pk
        if z > -50: w.append(f'cut off at the end ({z:.0f} dB)')
        if not music and pk - M > 19 and M > -40: w.append(f'needle +{pk - M:.0f} dB')
        if share(5000, 20000) > -7: w.append(f'hiss {share(5000, 20000):.0f} dB')
    return n, L, x.shape[0], I, M, pk, share(20, 120), share(5000, 20000), loop, w
if __name__ == '__main__':
    a = sys.argv[1:]; every = '--all' in a; a = [v for v in a if v != '--all']; D = a.pop(0) if a and os.path.isdir(a[0]) else OUT; fs = sorted(glob.glob(D + '/*.ogg')); fs = [p for p in fs if not a or any(os.path.basename(p).startswith(k) for k in a)]
    with ProcessPoolExecutor(4) as ex: R = list(ex.map(one, fs, chunksize=4))
    print(f'{len(R)} files'); print(f"{'cue':20s} {'sec':>6} ch {'I':>6} {'M100':>6} {'peak':>6} {'low':>4} {'hiss':>4}")
    for n, L, ch, I, M, pk, lo, hi, loop, w in R:
        if w or every: print(f"{n:20s} {L:6.1f} {ch}{'o' if loop else ' '} {I:6.1f} {M:6.1f} {pk:6.1f} {lo:4.0f} {hi:4.0f}  {'; '.join(w)}")

"""
Reads what src/Test/EarWalk.cs recorded and names what an ear would complain about.
  python3 art/ears_walk.py FOLDER NAME [out.jpg]
Prints: loudness of each place, steps between places, clicks (a sample that jumps out of its surroundings), holes (dead silence), clipping, narrow steady tones (whistles), hiss; and draws the whole thing.
"""
import sys, wave, numpy as np
from scipy import signal as sg
from PIL import Image, ImageDraw
sys.path.insert(0, __file__.rsplit('/', 1)[0] if '/' in __file__ else '.')
from ears_table import rd, pw, L, slide
def main(D, name, out=None):
    T = [l.rstrip('\n') for l in open(f'{D}/ears_{name}.txt')]; gain = dict(l.split()[1].split('=') for l in T if l.startswith('gain')); X = {}
    for b in ('Master', 'Music', 'Ship', 'Fx', 'Ui'):
        X[b], fs = rd(f'{D}/ears_{name}_{b}.wav'); X[b] = X[b] * (1 if b == 'Master' else 10 ** (float(gain.get(b, 0)) / 20))
    n = min(x.shape[1] for x in X.values()); X = {k: v[:, :n] for k, v in X.items()}; P = {k: pw(v, fs) for k, v in X.items()}; S = n / fs
    ev = [(float(l.split(' ', 1)[0]), l.split(' ', 1)[1]) for l in T if l[:1].isdigit()]; said = [(float(l.split()[0]), l.split('. ', 1)[1]) for l in T if l.startswith('  ')]; pl = [(t, w[1:]) for t, w in ev if w[0] == '@']; m = X['Master'].mean(0)
    print(f'{name}: {S:.0f} s, everything {L(P["Master"].mean()):.1f} LUFS, loudest 400 ms {L(slide(P["Master"], 40)).max():.1f}, peak {20*np.log10(np.abs(X["Master"]).max()+1e-9):.1f} dBFS, buses ' + ' '.join(f'{b} {L(P[b].mean()):.0f}' for b in ('Music', 'Ship', 'Fx', 'Ui')))
    # each place, by its quiet level (what goes on) and its loudest second
    s1 = L(slide(P['Master'], 100)); prev = None
    for i, (t, w) in enumerate(pl):
        a, b = int(t * 100), int((pl[i + 1][0] if i + 1 < len(pl) else S) * 100); q = s1[a:max(a + 1, b - 100)]
        if b - a < 120: continue
        lo = np.percentile(q, 30); print(f'   {t:6.1f} {w:16s} {lo:6.1f} usual  {q.max():6.1f} loudest second' + (f'   STEP {lo - prev:+.0f}' if prev is not None and abs(lo - prev) > 7 else '')); prev = lo
    # clicks: a jump of the wave far above what is usual within 30 ms round it
    d = np.abs(np.diff(m, 2)); k = int(fs * .03); env = sg.fftconvolve(d, np.ones(k) / k, 'same') + 2e-5; r = d / env; c = np.nonzero((r > 26) & (d > .006))[0]; c = c[np.insert(np.diff(c) > fs * .05, 0, True)] if len(c) else c
    for i in c[:14]: t = i / fs; near = [s.split(',')[0] for u, s in said if t - .25 < u < t + .08]; print(f'   click at {t:7.2f} s, {20*np.log10(d[i]):.0f} dB, {r[i]:.0f} times its surroundings   {", ".join(near[:4])}')
    q = L(slide(P['Master'], 20)); dead = np.nonzero(q < -72)[0]
    if len(dead) > 30: g = np.split(dead, np.nonzero(np.diff(dead) > 5)[0] + 1); [print(f'   dead silence {len(z)/100:.1f} s from {z[0]/100:.1f} s') for z in g if len(z) > 30]
    if np.abs(X['Master']).max() > .985: print('   CLIPS')
    # whistles: lines that stand out for more than 4 s
    N = 8192; f, tt, F = sg.stft(m, fs, nperseg=N, noverlap=N // 2); A = 20 * np.log10(np.abs(F) + 1e-8); ok = (f > 250) & (f < 9000); med = sg.medfilt2d(A[ok].astype(np.float32), (41, 1)); up = A[ok] - med; w4 = int(4 / (tt[1] - tt[0])); st = np.stack([np.convolve(v, np.ones(w4) / w4, 'valid') for v in up]); lev = np.stack([np.convolve(v, np.ones(w4) / w4, 'valid') for v in A[ok]]); hit = np.argwhere((st > 17) & (lev > -84)); seen = []
    for i, j in sorted(hit.tolist(), key=lambda z: -st[z[0], z[1]]):
        if all(abs(f[ok][i] - a) > a * .04 or abs(tt[j] - b) > 6 for a, b in seen): seen.append((f[ok][i], tt[j])); print(f'   steady tone {f[ok][i]:5.0f} Hz, +{st[i, j]:.0f} dB at {lev[i, j]:.0f} dBFS, round {tt[j] + 2:.0f} s')
        if len(seen) > 7: break
    # what repeats: the same take of the same cue often in a short time
    from collections import Counter; C = Counter(s.split(' ')[0] for _, s in said); print('   heard: ' + ', '.join(f'{k} {v}' for k, v in C.most_common(26)))
    if not out: return
    W, H = 1600, 300; im = Image.new('RGB', (W, H + 230)); dr = ImageDraw.Draw(im); g = np.geomspace(40, 14000, H); N = 4096; k = (np.arange(W) * (n - N) / W).astype(int); F = np.abs(np.fft.rfft(np.stack([m[i:i + N] for i in k]) * np.hanning(N), axis=1)).T; f = np.fft.rfftfreq(N, 1 / fs); I = 20 * np.log10(np.stack([np.interp(g, f, F[:, i]) for i in range(W)], 1) + 1e-6); G = np.clip((I + 42) / 74, 0, 1)[::-1]
    c3 = np.stack([np.clip(G * 1.5, 0, 1), np.clip(G * 1.7 - .6, 0, 1), np.clip(.25 * G + 2.7 * np.clip(G - .75, 0, 1), 0, 1)], -1); im.paste(Image.fromarray((c3 * 255).astype(np.uint8)), (0, 0)); lo, hi = -66, -8; yy = lambda v: H + 225 - np.clip((v - lo) / (hi - lo), 0, 1) * 215
    for v in range(-60, -9, 10): dr.line([(0, yy(v)), (W, yy(v))], fill=(60, 60, 60)); dr.text((2, yy(v) - 11), str(v), fill=(140, 140, 140))
    for hz in (100, 1000, 10000): yh = H - np.interp(np.log(hz), np.log(g), np.arange(H)); dr.text((2, yh - 6), f'{hz}', fill=(200, 200, 200))
    for nm, col in (('Music', (80, 200, 120)), ('Ship', (120, 120, 255)), ('Fx', (255, 150, 60)), ('Ui', (240, 90, 200)), ('Master', (240, 240, 240))): q = L(slide(P[nm], 20)); q = q[np.linspace(0, len(q) - 1, W).astype(int)]; dr.line([(i, yy(v)) for i, v in enumerate(q)], fill=col)
    for i, (t, w) in enumerate(ev): x = t / S * W; dr.line([(x, 0), (x, H + 228)], fill=(70, 130, 70) if w[0] == '@' else (170, 70, 70)); dr.text((x + 2, H + 2 + 11 * (i % 3)), w[:14], fill=(150, 230, 150))
    im.save(out, quality=88)
if __name__ == '__main__': main(sys.argv[1], sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else None)

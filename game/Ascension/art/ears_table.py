"""
Reads what src/Test/TableEar.cs recorded: how loud each thing on the survey table is at his ear, against the room.
  python3 art/ears_table.py FOLDER part [out.jpg]
For every event: the loudest 100 ms and 400 ms (LUFS) of the table's own sounds (Fx and Ui) until the next event, what the ship's bed does meanwhile, and how far the table stands over it in its best band.
"""
import sys, os, wave, numpy as np
from scipy import signal as sg
from PIL import Image, ImageDraw
B = [(60, 120), (120, 250), (250, 500), (500, 1000), (1000, 2000), (2000, 4000), (4000, 9000)]
def rd(p):
    w = wave.open(p); return np.frombuffer(w.readframes(w.getnframes()), np.int16).reshape(-1, w.getnchannels()).T / 32768., w.getframerate()
def kw(x, fs):
    # K-weighting for any rate (ITU-R BS.1770)
    f0, G, Q = 1681.974450955533, 3.999843853973347, .7071752369554196; K = np.tan(np.pi * f0 / fs); Vh = 10 ** (G / 20); Vb = Vh ** .4996667741545416; a0 = 1 + K / Q + K * K; b1 = [(Vh + Vb * K / Q + K * K) / a0, 2 * (K * K - Vh) / a0, (Vh - Vb * K / Q + K * K) / a0]; a1 = [1, 2 * (K * K - 1) / a0, (1 - K / Q + K * K) / a0]
    f0, Q = 38.13547087602444, .5003270373238773; K = np.tan(np.pi * f0 / fs); a0 = 1 + K / Q + K * K; b2 = [1, -2, 1]; a2 = [1, 2 * (K * K - 1) / a0, (1 - K / Q + K * K) / a0]; return sg.lfilter(b2, a2, sg.lfilter(b1, a1, x))
def pw(x, fs, ms=10): y = kw(x, fs); n = int(fs * ms / 1000); m = y.shape[1] // n; return np.square(y[:, :m * n]).reshape(y.shape[0], m, n).mean(-1).sum(0)
def L(p): return -.691 + 10 * np.log10(np.maximum(p, 1e-12))
def slide(p, k): return np.convolve(np.concatenate([p, np.zeros(k)]), np.ones(k) / k, 'valid')[:len(p)]
def main(D, part, out=None):
    X = {}
    for b in ('Master', 'Fx', 'Ui', 'Ship'): X[b], fs = rd(f'{D}/tear_{part}_{b}.wav')
    gain = dict(kv.split('=') for l in open(f'{D}/tear_{part}.txt') if l.startswith('gain') for kv in l.split()[1:])
    for b in ('Fx', 'Ui', 'Ship'): X[b] = X[b] * 10 ** (float(gain.get(b, 0)) / 20)      # each bus as it reaches the ear
    n = min(x.shape[1] for x in X.values()); X = {k: v[:, -n:] if k == 'Master' else v[:, :n] for k, v in X.items()}; own = X['Fx'] + X['Ui']; P = {k: pw(v, fs) for k, v in list(X.items()) + [('own', own)]}; T = len(P['own']) / 100
    ev = [(float(l.split(' ', 1)[0]), l.split(' ', 1)[1].strip()) for l in open(f'{D}/tear_{part}.txt') if l[0].isdigit()]; said = [(float(l.split()[0]), l.split('. ', 1)[1].strip()) for l in open(f'{D}/tear_{part}.txt') if l[:2] == '  ']; fr = lambda x: np.stack([10 * np.log10(np.maximum(slide(np.square(sg.sosfilt(sg.butter(2, (a, b), 'bp', fs=fs, output='sos'), x)).mean(0).reshape(-1)[:n // 441 * 441].reshape(-1, 441).mean(1), 10), 1e-13)) for a, b in B]); O, S = fr(own), fr(X['Ship']); room = np.median(S, 1)
    print(f'{part}: {T:.0f} s. Ship bed {L(P["Ship"].mean()):.1f} LUFS, everything {L(P["Master"].mean()):.1f}, loudest 400 ms {L(slide(P["Master"], 40)).max():.1f}, peak {20*np.log10(np.abs(X["Master"]).max()+1e-9):.1f} dBFS'); print(f'{"at":>6} {"event":14s} {"100ms":>6} {"400ms":>6} {"over the room":>14}  in band')
    for i, (t, w) in enumerate(ev[:-1]):
        a, b = int(max(0, t - .1) * 100), int(max(t + .2, ev[i + 1][0] - .1) * 100); q = P['own'][a:b]
        if len(q) < 10: continue
        o = (O[:, a:b].max(1) - room); j = int(o.argmax()); print(f'{t:6.1f} {w:14s} {L(slide(q, 10)).max():6.1f} {L(slide(q, 40)).max():6.1f} {o[j]:+10.0f} dB  {B[j][0]}-{B[j][1]}   ' + ', '.join(s.split(',')[0] for u, s in said if t - .05 <= u < ev[i + 1][0] - .05))
    if not out: return
    W, H = 1600, 260; im = Image.new('RGB', (W, H * 2 + 230)); d = ImageDraw.Draw(im); g = np.geomspace(40, 14000, H)
    for r, (nm, x) in enumerate((('what he hears', X['Master']), ("the table's own", own))):
        m = x.mean(0); N = 4096; k = (np.arange(W) * (n - N) / W).astype(int); F = np.abs(np.fft.rfft(np.stack([m[i:i + N] for i in k]) * np.hanning(N), axis=1)).T; f = np.fft.rfftfreq(N, 1 / fs); I = 20 * np.log10(np.stack([np.interp(g, f, F[:, i]) for i in range(W)], 1) + 1e-6); G = np.clip((I + 42) / 66, 0, 1)[::-1]
        c = np.stack([np.clip(G * 1.5, 0, 1), np.clip(G * 1.7 - .6, 0, 1), np.clip(.25 * G + 2.7 * np.clip(G - .75, 0, 1), 0, 1)], -1); im.paste(Image.fromarray((c * 255).astype(np.uint8)), (0, r * H)); d.text((6, r * H + 3), nm, fill=(255, 255, 255))
    y0 = H * 2; yy = lambda v: y0 + 225 - np.clip((v + 66) / 46, 0, 1) * 215
    for v in range(-60, -19, 10): d.line([(0, yy(v)), (W, yy(v))], fill=(60, 60, 60)); d.text((2, yy(v) - 11), str(v), fill=(140, 140, 140))
    for nm, col in (('Ship', (120, 120, 255)), ('own', (255, 170, 60)), ('Master', (235, 235, 235))): q = L(slide(P[nm], 10)); d.line([(i * W / len(q), yy(v)) for i, v in enumerate(q)], fill=col)
    for t, w in ev: x = t / T * W; d.line([(x, 0), (x, y0 + 228)], fill=(70, 130, 70)); d.text((x + 2, y0 + 2 + 11 * (ev.index((t, w)) % 3)), w[:12], fill=(150, 230, 150))
    im.save(out, quality=88)
if __name__ == '__main__': main(sys.argv[1], sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else None)

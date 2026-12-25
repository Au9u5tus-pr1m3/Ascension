"""Draws the narration piece by piece: python3 farm.py WIDTH OUTDIR SECONDS RANK t0 t1 [...]. Every piece is 12 frames in one small file, without grain, 10 bit."""
import sys, os, time, subprocess, numpy as np
from narr import frame, FPS
W, out, lim, rank = int(sys.argv[1]), sys.argv[2], float(sys.argv[3]), int(sys.argv[4]); R = list(map(float, sys.argv[5:])); H = {1920: 804, 2560: 1072, 960: 402}[W]; N = 12; T = time.time(); os.makedirs(out, exist_ok=True); S = 12
seg = []
for a, b in zip(R[::2], R[1::2]): i0, i1 = int(np.ceil(a * FPS - 1e-6)), int(np.ceil(b * FPS - 1e-6)); seg += [(i, min(i + N, i1)) for i in range(i0, i1, N)]
n = int(os.environ.get('RANKS', '1')); k = len(seg) * rank // n; seg = seg[k:] + seg[:k]; last = 0; done = 0
for a, b in seg:
    f = f'{out}/p_{a:05d}_{b:05d}.mp4'; l = f[:-4] + '.lock'
    if os.path.exists(f) or (os.path.exists(l) and time.time() - os.path.getmtime(l) < 175): continue
    if time.time() - T + last * 1.25 > lim: break
    open(l, 'w').write(str(rank)); t1 = time.time(); tmp = f[:-4] + '.part.mp4'
    p = subprocess.Popen(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb48le', '-s', f'{W}x{H}', '-r', str(FPS), '-i', '-', '-vf', 'scale=out_color_matrix=bt709:out_range=tv', '-c:v', 'libx264', '-preset', 'faster', '-crf', '13', '-g', '12', '-pix_fmt', 'yuv420p10le', '-color_primaries', 'bt709', '-color_trc', 'bt709', '-colorspace', 'bt709', tmp], stdin=subprocess.PIPE)
    for i in range(a, b): x = frame((i + .5) / FPS, W, H, S, raw=True); p.stdin.write((x * 65535 + .5).astype(np.uint16).tobytes())
    p.stdin.close(); assert p.wait() == 0; os.replace(tmp, f); last = time.time() - t1; done += 1; print(f'{a / FPS:.1f}s {last / (b - a):.2f}', end='  ', flush=True)
left = sum(not os.path.exists(f'{out}/p_{a:05d}_{b:05d}.mp4') for a, b in seg); print(f'| rank {rank}: {done} pieces, {left} of {len(seg)} left, {time.time() - T:.0f}s')

"""Joins the pieces that farm.py drew into one master: python3 join.py PIECES_DIR OUT.mp4. Where two pieces hold the same picture the newer one counts, so a scene is redone by drawing it again."""
import os, glob, subprocess, sys
O, OUT = sys.argv[1], sys.argv[2]; P = []
for f in glob.glob(O + '/p_*.mp4'):
    if 'part' in f: continue
    a, b = map(int, os.path.basename(f)[:-4].split('_')[1:3]); P.append((os.path.getmtime(f), a, b, f))
i0, i1 = 1755, 2890; pick = {}
for m, a, b, f in sorted(P):
    for i in range(a, b): pick[i] = (f, i - a)
miss = [i for i in range(i0, i1) if i not in pick]; print('missing', len(miss), miss[:5]); assert not miss
runs = []
for i in range(i0, i1):
    f, k = pick[i]
    if runs and runs[-1][0] == f and runs[-1][2] == k: runs[-1][2] = k + 1
    else: runs.append([f, k, k + 1])
C = ['-color_primaries', 'bt709', '-color_trc', 'bt709', '-colorspace', 'bt709']
e = subprocess.Popen(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'yuv420p10le', '-s', '2560x1072', '-r', '24', '-i', '-', '-c:v', 'libx264', '-preset', 'fast', '-crf', '12', '-g', '24', '-pix_fmt', 'yuv420p10le', *C, OUT], stdin=subprocess.PIPE)
n = 0; sz = 2560 * 1072 * 3
for f, a, b in runs:
    d = subprocess.run(['ffmpeg', '-loglevel', 'error', '-i', f, '-vf', f'select=between(n\\,{a}\\,{b - 1})', '-vsync', '0', '-f', 'rawvideo', '-pix_fmt', 'yuv420p10le', '-'], stdout=subprocess.PIPE).stdout
    assert len(d) == sz * (b - a), (f, a, b, len(d) / sz); e.stdin.write(d); n += b - a
e.stdin.close(); print(e.wait(), n, 'pictures')

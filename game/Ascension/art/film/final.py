"""Puts the whole film together as the game shows it: 1920 x 1080 with the wide picture in the middle, letters and captions on top, the grain last."""
import subprocess, numpy as np, cv2, json, sys, time
from PIL import Image, ImageDraw, ImageFont
FPS, W, H, PH, PY = 24, 1920, 1080, 804, 138; import os; D = os.environ.get('FILM', '/home/claude/work/film/'); FN = os.environ.get('FONTS', '/home/claude/ascension/game/Ascension/assets/fonts/'); CJ = os.environ.get('CAPS', '/home/claude/ascension/game/Ascension/assets/audio/prologue/captions.json'); SND = os.environ.get('SND', '/home/claude/work/sound/new.wav'); EA = os.environ.get('EARTH', '/home/claude/work/earth/')
F = lambda n, s: ImageFont.truetype(FN + n, s)
MONO, BOLD25, BOLD40, SANS = F('IBMPlexMono-Medium.ttf', 32), F('BarlowSemiCondensed-SemiBold.ttf', 25), F('BarlowSemiCondensed-SemiBold.ttf', 40), F('Barlow-Medium.ttf', 31)
CAP = json.load(open(CJ)); CAP[-1][0], CAP[-1][1] = 117.10, 120.05
def ss(a, b, x): p = min(max((x - a) / (b - a), 0), 1); return p * p * (3 - 2 * p)
class Src:
    def __init__(s, f, skip=0, vf='null'): s.p = subprocess.Popen(['ffmpeg', '-loglevel', 'error', '-i', f, '-vf', f'{vf},scale={W}:{PH}:flags=lanczos:in_color_matrix=bt709,format=bgr24', '-f', 'rawvideo', '-'], stdout=subprocess.PIPE, bufsize=1 << 24); [s.get() for _ in range(skip)]
    def get(s): b = s.p.stdout.read(W * PH * 3); return np.frombuffer(b, np.uint8).reshape(PH, W, 3) if len(b) == W * PH * 3 else None
def letters(t):
    """Everything written, as a picture with alpha, or None."""
    im = None
    def d():
        nonlocal im
        if im is None: im = Image.new('RGBA', (W, H), (0, 0, 0, 0))
        return ImageDraw.Draw(im, 'RGBA')
    c = lambda r, g, b, a=1.: tuple(int(round(v * 255)) for v in (r, g, b, a))
    if 35.2 <= t < 36.55:
        n = min(max(1 + int(np.floor((t - 35.4) / .085)), 0), 4); q = d(); [q.text((150 + i * 24, 872), ch, font=MONO, fill=c(.90, .94, .98), anchor='ls') for i, ch in enumerate('2060'[:n])]; q.rectangle((150 + n * 24 + 2, 849, 150 + n * 24 + 15, 875), fill=c(.90, .94, .98, .85))
    if 36.55 <= t < 56.08: q = d(); b = .55 + .45 * np.sin(t * 4.2); q.rectangle((150, 104 + 62, 246, 142 + 62), fill=c(.70, .09, .07)); q.ellipse((164, 117 + 62, 176, 129 + 62), fill=c(1, 1, 1, b)); q.text((186, 132 + 62), 'LIVE', font=BOLD25, fill=(255, 255, 255, 255), anchor='ls')
    if 41.52 <= t < 49.96:
        w = ss(41.52, 41.95, t) * (1 - ss(49.55, 49.9, t)); q = d(); q.rectangle((150, 780, 150 + 842 * w, 862), fill=c(.015, .03, .045, .86)); q.rectangle((150, 780, 158, 780 + 82 * min(1, w * 3)), fill=c(.86, .13, .1))
        if w > .97: q.text((182, 834), 'VOLUNTEER BECOMES FIRST HUMAN TO MERGE', font=BOLD40, fill=c(.95, .97, 1), anchor='ls')
    for a, b, s in CAP:
        if a <= t < b: d().text((W / 2, 1012), s, font=SANS, fill=(242, 236, 226, 255), anchor='ms'); break
    return im
PHONE = os.environ.get('PHONE', '')
def main(out, crf, a=0., b=133.):
    """Pictures only; the sound is added when the pieces are joined."""
    C = ['-pix_fmt', 'yuv420p', '-profile:v', 'high', '-color_primaries', 'bt709', '-color_trc', 'bt709', '-colorspace', 'bt709']; V = '[0:v]scale=out_color_matrix=bt709:out_range=tv,split=2[x][y]'
    e = subprocess.Popen(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'bgr24', '-s', f'{W}x{H}', '-r', '24', '-i', '-', '-filter_complex', V, '-map', '[x]', '-c:v', 'libx264', '-preset', 'fast', '-crf', str(crf), *C, out, '-map', '[y]', '-c:v', 'libx264', '-preset', 'medium', '-crf', '24.5', '-maxrate', '10M', '-bufsize', '16M', *C, PHONE], stdin=subprocess.PIPE)
    P = [(19, 308, lambda: Src(EA + 'a.mp4', 0, 'crop=1920:804:0:138'), 0), (308, 845, lambda: Src(D + 'dlg.mp4'), .013), (845, 1755, lambda: Src(D + 'news.mp4'), .017), (1755, 2890, lambda: Src(D + 'narr.mp4'), .016), (2890, 3192, lambda: Src(EA + 'b.mp4', 2, 'crop=1920:804:0:138'), 0)]
    g = np.random.default_rng(95); N = [g.normal(0, 1, (PH + 64, W + 64, 1)).astype(np.float32) for _ in range(3)]; N = [cv2.GaussianBlur(n, (0, 0), .55)[..., None] for n in N]; N = [n / n.std() for n in N]; v_ = np.arange(256) / 255; lut = (.30 + .70 * np.clip(4 * v_ ** .8 * (1 - v_ ** .8), 0, 1) - .12 * v_ ** 4).astype(np.float32); cur = None; black = np.zeros((H, W, 3), np.uint8); T = time.time(); i0, i1 = round(a * FPS), round(b * FPS)
    for i in range(3192):
        for q in P:
            if i == q[0]: cur = [q[2](), q[1], q[3]]
        x = None
        if cur is not None and i < cur[1]: x = cur[0].get(); assert x is not None, i
        if i < i0: continue
        if i >= i1: break
        f = black.copy(); t = (i + .5) / FPS
        if x is not None:
            if cur[2]:
                n = N[i % 3]; oy, ox = int(g.integers(64)), int(g.integers(64)); l = lut[cv2.cvtColor(x, cv2.COLOR_BGR2GRAY)][..., None]; x = cv2.add(x, cv2.merge([(n[oy:oy + PH, ox:ox + W] * l * cur[2] * 255)[..., 0]] * 3), dtype=cv2.CV_8U)
            f[PY:PY + PH] = x
        im = letters(t)
        if im is not None: bb = im.getbbox(); o = np.asarray(im)[bb[1]:bb[3], bb[0]:bb[2]].astype(np.float32); al = o[..., 3:] / 255; r = f[bb[1]:bb[3], bb[0]:bb[2]]; r[:] = (r * (1 - al) + o[..., 2::-1] * al + .5).astype(np.uint8)
        e.stdin.write(f.tobytes())
        if i % 480 == 0: print(f'{i / 24:.0f}s {time.time() - T:.0f}', flush=True)
    e.stdin.close(); print(e.wait(), round(time.time() - T), 's')
if __name__ == '__main__': main(sys.argv[1], sys.argv[2], *(map(float, sys.argv[3:5]) if len(sys.argv) > 4 else ()))

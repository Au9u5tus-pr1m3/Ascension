"""12.8 - 35.2  The two at the window. Only their shapes, dark, and all the light in the world behind them. The poses are the pictures of the first version."""
from comp import *
# the light is a sun that goes in and out behind the curtain: it swells wherever the voices go under
SWELL = Path((12.8, .86), (15.2, .92), (17.3, .95), (18.4, 1.20), (19.6, 1.0), (21.0, 1.0), (22.6, 1.26), (23.9, .96), (25.8, .94), (26.9, 1.32), (28.4, 1.05), (30.4, 1.0), (32.4, 1.05), (33.5, 1.28), (35.2, 1.10))
CUTS = (15.20, 17.95, 21.56, 23.78, 26.23, 27.58, 30.66, 34.02)
def shot(t0, t1, n, u, cx, cy, wide, roll=(0, 0), dark=.40, warm=1., sway=0., gain=1.): return dict(t0=t0, t1=t1, n=n, u=u, cx=cx, cy=cy, wide=wide, roll=roll, dark=dark, warm=warm, sway=sway, gain=gain)
S = [shot(12.80, 15.20, 'cine_apart', None, (.500, .515), (.400, .415), (.99, .92), (.0, .25), dark=.20, sway=1., gain=1.12),
     shot(15.20, 17.95, 'anim_wide', Path((15.2, 0), (15.42, .35), (15.72, 1.35), (15.98, 2.15), (16.55, 3.05), (16.95, 4.0), (17.32, 5.0), (17.95, 5.55)), (.52, .50), (.395, .385), (.95, .88), (-.2, .3)),
     shot(17.95, 21.56, 'anim_answer', Path((17.95, .1), (18.75, 1.0), (19.45, 2.05), (20.0, 3.4), (20.75, 5.0), (21.56, 5.7)), (.50, .54), (.47, .45), (.96, .84), (.3, -.2)),
     shot(21.56, 23.78, 'move_sway', Path((21.56, 0), (21.95, .25), (22.6, 1.25), (23.2, 2.4), (23.78, 2.95)), (.54, .51), (.44, .45), (.88, .96), (-.3, .2), dark=.17),
     shot(23.78, 26.23, 'anim_argument', Path((23.78, .3), (24.25, 1.2), (24.9, 2.6), (25.5, 3.9), (26.23, 4.9)), (.50, .54), (.420, .435), (.98, .84), (-.2, .5)),
     shot(26.23, 27.58, 'anim_smile', Path((26.23, .2), (26.6, 1.3), (27.0, 3.0), (27.58, 5.3)), (.56, .60), (.44, .43), (.92, .84), (.0, .4), dark=.36),
     shot(27.58, 30.66, 'anim_plea', Path((27.58, 3.05), (28.3, 3.8), (29.0, 5.1), (29.55, 6.4), (30.0, 7.5), (30.35, 7.97), (30.66, 7.98)), (.50, .53), (.400, .585), (.97, .90), (.3, .0)),
     shot(30.66, 34.02, 'anim_reach', Path((30.66, 0), (31.2, .8), (31.75, 2.2), (32.2, 3.3), (32.75, 4.3), (33.15, 5.4), (33.5, 6.6), (33.8, 7.4), (34.02, 7.8)), (.50, .49), (.50, .49), (.93, .82), (-.4, .2), dark=.42),
     shot(34.02, 35.25, 'anim_leave', Path((34.02, 5.0), (34.5, 6.6), (35.0, 7.9), (35.25, 7.98)), (.46, .44), (.46, .45), (.98, .92), (.0, -.2))]
_r = np.random.default_rng(8); MOTE = dict(x=_r.random(70), y=_r.random(70), v=_r.uniform(-.020, .020, 70), w=_r.uniform(-.012, .020, 70), z=_r.uniform(.25, 1, 70), p=_r.random(70) * 6.3)
def motes(t, W, H):
    """Dust that hangs in the sun, far out of focus."""
    w, h = W // 2, H // 2; o = np.zeros((h, w), F32); k = w / 1280
    for x, y, v, u, z, p in zip(*MOTE.values()):
        X = ((x + v * t + .012 * np.sin(t * .8 + p)) % 1.1 - .05) * w; Y = ((y - u * t * .6 + .010 * np.sin(t * .6 + p * 2)) % 1.1 - .05) * h; r = (2.0 + 9 * (1 - z) ** 2) * k; a = (.5 + .5 * np.sin(t * 1.7 + p * 3)) * (.16 * z ** 3 + .012); cv2.circle(o, (int(X * 16), int(Y * 16)), max(int(r * 16), 8), float(a), -1, cv2.LINE_8, 4)
    return cv2.resize(cv2.GaussianBlur(o, (0, 0), 1.1 * k), (W, H), interpolation=cv2.INTER_LINEAR)
def picture(s, t, W, H):
    k = float((t - s['t0']) / (s['t1'] - s['t0'])); e = k; h_ = lambda a: np.sin(t * a[0] + a[1]); ey = float(ss(.35, .92, k)) if s['n'] == 'anim_plea' else e; cx, cy = lerp(*s['cx'], e) + .0016 * (h_((1.3, 0)) + .6 * h_((2.9, 1))), lerp(*s['cy'], ey) + .0022 * (h_((1.1, 2)) + .5 * h_((2.3, 4))); wide = lerp(*s['wide'], e); roll = lerp(*s['roll'], e) + .10 * h_((.9, 1))
    if s['u'] is None: a = key(s['n']); h, w = a.shape[:2]
    else: h, w = key(s['n'], int(s['u'](t) + 1e-6)).shape[:2]
    if (h * wide * 0 + w * wide * H / W) > h * .985: wide = h * .985 / (w * H / W)
    half = w * wide * H / W / 2 / h; cy = float(np.clip(cy, half + .004, 1 - half - .004)); cx = float(np.clip(cx, wide / 2 + .002, 1 - wide / 2 - .002)); x, y = view(W, H, w, h, cx, cy, wide, roll)
    if s['sway']:
        # the curtain breathes; it hangs from above, so the hem moves most
        l = cv2.GaussianBlur(cv2.resize(cv2.cvtColor(a, cv2.COLOR_BGR2GRAY), (w // 8, h // 8), interpolation=cv2.INTER_AREA).astype(F32) / 255, (0, 0), 2.5); m = np.clip((l - .16) / .16, 0, 1); m = cv2.remap(m, x / 8, y / 8, cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE); q = np.clip(y / h, 0, 1) ** 1.4 * m * F32(s['sway']); x = x + q * (9 * np.sin(x * F32(.0075) - F32(t * 1.25)) + 5 * np.sin(x * F32(.017) + F32(t * 1.9 + 1)) + 6 * np.sin(F32(t * .7)))
    im = look(a, x, y) if s['u'] is None else pose(s['n'], s['u'](t), x, y)[0]
    return lin(im)
def frame(t, W, H):
    s = next(q for q in S if t < q['t1']); x = picture(s, t, W, H); sw = float(SWELL(t)); l = x @ LUM; d = F32(s['dark'] ** 2.2 * 1.25)
    # what is dark becomes one dark shape without a face; what is light keeps its folds
    ls = cv2.GaussianBlur(l, (0, 0), W / 1100); k = np.clip(ls / d, 0, 1.6); m = k * k * (3 - 2 * np.minimum(k, 1)); m = np.minimum(m, 1); keep = m ** F32(1.15); ink = np.array([.0032, .0052, .0100], F32); x = x * keep[..., None] + ink * (1 - keep[..., None]) * (F32(.7) + 2.2 * blur(l, W / 14)[..., None])
    # the sun behind it: comes and goes, wanders through the folds
    c = drift(W, H, t * 5.5, t * 1.2, .16, 5) + .5 * drift(W, H, -t * 9, 40 + t, .42, 6); x = x * (F32(sw * s['gain']) * (1 + F32(.16) * c))[..., None]
    f = max(float(np.exp(-((t - q) / .085) ** 2)) for q in CUTS) if t < 34.5 else float(np.exp(-((t - 34.02) / .085) ** 2)); hot = np.maximum(x - .30, 0); g = blur(hot, W / 170) * F32(.34) + blur(hot, W / 38) * F32(.26) + blur(hot, W / 11) * F32(.16 + .9 * f); x = x + g * F32(1 + 1.1 * f) + np.array([.10, .34, .72], F32) * F32(.42 * f) * np.clip(blur(l, W / 9) * 2.2, .25, 1.3)[..., None]
    x = x + (motes(t, W, H) * (F32(.06) + 2.2 * blur(l, W / 24)))[..., None] * np.array([.34, .66, 1.0], F32) * F32(.55)
    Y, X = np.ogrid[0:H, 0:W]; v = 1 - F32(.42) * np.clip((((X / W - .5) * 1.75) ** 2 + ((Y / H - .5) * 1.55) ** 2), 0, 1.3).astype(F32) ** F32(1.25); x = x * v[..., None]
    x = x * F32(float(ss(12.80, 13.75, t)) * float(1 - ss(34.25, 35.12, t))); return out(x)
if __name__ == '__main__': run('dlg', frame, 12.8, 35.2)

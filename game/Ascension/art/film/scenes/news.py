"""35.2 - 73.1  The broadcast. She is only a white shape: no face, no name. Everybody else is dark. Then the streets."""
from comp import *
from mask2 import PAD
TINT = np.array([1.0, .50, .215], F32)                       # the blue of the hall, BGR
FLASH = [36.68, 37.2, 37.48, 38.33, 39.22, 39.56, 40.51, 41.01, 41.48, 42.76, 43.57, 44.51, 45.05, 45.82, 46.12, 47.96, 49.48, 50.14, 50.62, 52.77, 54.53]          # when a shutter is heard
def flash(t): return float(sum(np.exp(-(t - q) / .055) * (.6 + .4 * np.sin(q * 77)) for q in FLASH if 0 <= t - q < .4))
def dim(x, top=.16, knee=.55, keep=.25):
    """The picture as a dark blue room: what was white becomes haze."""
    l = (x @ LUM)[..., None]; k = l / (l + F32(knee)) * F32(top * (1 + knee)); return k * TINT * F32(1 - keep) + x * (k / np.maximum(l, 1e-4)) * F32(keep)
def edge(d, px): return np.clip(d * F32(px) + F32(.5), 0, 1)
_c = {}
def once(n, f):
    if n not in _c: _c[n] = f()
    return _c[n]
def fill(x, m, s):
    """What may lie behind a thing: its surroundings, blurred into the gap."""
    w = (1 - m)[..., None]; a = x * w; o = None
    for q in (s, s * 3, s * 9): b, c = blur(a, q), blur(w[..., 0], q)[..., None]; v = b / np.maximum(c, 1e-3); o = v if o is None else np.where(c0 > .12, o, v); c0 = np.maximum(c, 0) if o is v else np.maximum(c0, c)
    return x * w + blur(o, s * .7) * (1 - w)
# ---- the hall ----
SX0, SX1, SY0, SY1 = .3147, .6853, .0797, .4705
def hall():
    a = cv2.imread(K + 'stage_big.png'); h, w = a.shape[:2]; x = lin(a); Y, X = np.mgrid[0:h, 0:w].astype(F32); X, Y = (X + .5) / w, (Y + .5) / h
    # her old reflection out of the floor
    i0, i1 = int(.462 * w), int(.540 * w); j0, j1 = int(.468 * h), int(.632 * h); L, R = x[j0:j1, i0 - 40:i0].mean(1), x[j0:j1, i1:i1 + 40].mean(1); k = np.linspace(0, 1, i1 - i0)[None, :, None].astype(F32); g = L[:, None] * (1 - k) + R[:, None] * k; dark = (x[j0:j1, i0:i1] @ LUM < .012) & (Y[j0:j1, i0:i1] > .60); x[j0:j1, i0:i1] = np.where(dark[..., None], x[j0:j1, i0:i1], g)
    f = lambda v, a, b: np.clip((v - a) / (b - a), 0, 1); m = f(X, SX0 - .0006, SX0 + .0006) * f(X, SX1 + .0006, SX1 - .0006) * f(Y, SY0 - .001, SY0 + .001) * f(Y, SY1 + .0012, SY1 - .0012); m = m.astype(F32); y = dim(x, .125, .7, .15); fl = f(Y, .468, .474) * f(Y, .645, .632); y = y * (1 - F32(.35) * fl[..., None]).astype(F32)
    r = np.hypot((X - .5) * w / h, (Y - .30) * 1.25); c = (F32(.022) + .105 * np.exp(-(r / .27) ** 2) + .036 * np.exp(-(r / .62) ** 2))[..., None] * TINT; led = 1 - .16 * ((np.arange(h) // 3) % 2)[:, None, None].astype(F32); led2 = 1 - .10 * ((np.arange(w) // 3) % 2)[None, :, None].astype(F32); c = c * led * led2; halo = blur(m, 60)[..., None] * TINT * F32(.020); y = (y + halo * (1 - m[..., None])) * (1 - m[..., None]) + c * m[..., None]; aud = ((x @ LUM < .020) & (Y > .50)).astype(F32); return y.astype(F32), cv2.GaussianBlur(aud, (0, 0), 1.5)
def walker(u, X, Y):
    """Her shape on the stage at pose u, for places X, Y in the hall (0..1)."""
    S = once('walk', lambda: np.load(K + 'walk.npy')); D = once('wf', lambda: {k: v.astype(F32) for k, v in np.load(K + 'walkflow.npz').items()}); xp = F32(.5) + (X - F32(.5)) / F32(.912); yp = F32(.067) + (Y - F32(.0797)) / F32(.842); cx, cy = (xp - F32(.40)) * 2204, (yp - F32(.20)) * 1228; i = int(min(np.floor(u + 1e-6), 7)); t = float(u - i); L = lambda q, a, b: cv2.remap(q, a, b, cv2.INTER_LINEAR, borderMode=cv2.BORDER_CONSTANT, borderValue=0)
    if t < .01: return L(S[i], cx, cy).astype(F32) / 255
    if t > .99: return L(S[i + 1], cx, cy).astype(F32) / 255
    F, G, M = D['F'][i], D['G'][i], D['M'][i]; F = F / TS[:, None, None, None].astype(F32); G = G / (1 - TS)[:, None, None, None].astype(F32); v = np.clip(t * 8 - 1, 0, 6); a = min(int(v), 5); k = F32(v - a); mix = lambda Q: Q[a] * (1 - k) + Q[a + 1] * k; f, g, m = mix(F) * F32(t), mix(G) * F32(1 - t), mix(M); m = lerp(1, m, t * 8) if t < 1 / 8 else lerp(m, 0, t * 8 - 7) if t > 7 / 8 else m; R = lambda q: cv2.remap(q.astype(F32), cx, cy, cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE); f, g, m = R(f), R(g), R(m); A = L(S[i], cx + f[..., 0], cy + f[..., 1]).astype(F32) / 255 * m + L(S[i + 1], cx + g[..., 0], cy + g[..., 1]).astype(F32) / 255 * (1 - m); return np.clip((A - .5) * 2.2 + .5, 0, 1)
FEET = {0: 196, 1: 200, 2: 202, 3: 210, 4: 231, 5: 238, 6: 242, 7: 244, 8: 229}
def stage(t, W, H, u, cx, cy, wide, roll=0.):
    B, aud = once('hall', hall); h, w = B.shape[:2]; x, y = view(W, H, w, h, cx, cy, wide, roll); o = look(B, x, y, cv2.INTER_LINEAR); X, Y = (x + .5) / w, (y + .5) / h; a = walker(u, X, Y); i = int(min(np.floor(u), 7)); fy = (lerp(FEET[i], FEET[i + 1], u - i) / .48 / 1228 + .20 - .067) * .842 + .0797 - .003; am = look(aud, x, y, cv2.INTER_LINEAR)
    # the white shape on the wet black floor
    r = walker(u, X + F32(.0012) * np.sin(Y * 900 + F32(t * 9)), F32(2 * fy) - Y) * (Y > fy); r = cv2.GaussianBlur(r, (0, 0), W / 700) * np.clip(1 - (Y - F32(fy)) / F32(.105), 0, 1) ** 1.5 * F32(.42); f = flash(t)
    # flashes in the crowd
    st = np.zeros((H // 4, W // 4), F32); g = np.random.default_rng(int(t * 24) // 2)
    for q in FLASH:
        if 0 <= t - q < .16: p = np.random.default_rng(int(q * 100)); sx, sy = p.uniform(.12, .88), p.uniform(.50, .62); px, py = ((sx - cx) * w / (wide * w) + .5) * W / 4, ((sy - cy) * h / (wide * w) * W + H / 2) / 4; e = float(np.exp(-(t - q) / .05)); cv2.circle(st, (int(px * 16), int(py * 16)), int(W / 4 * .0042 * 16), 2.2 * e, -1, cv2.LINE_AA, 4)
    s4 = st + 30 * cv2.GaussianBlur(st, (0, 0), W / 4 * .010) * .5 + 60 * cv2.GaussianBlur(st, (W // 4 // 2 * 2 + 1, 1), W / 4 * .06) * .16 + 160 * cv2.GaussianBlur(st, (0, 0), W / 4 * .05) * .30; s4 = cv2.resize(s4, (W, H), interpolation=cv2.INTER_LINEAR)
    o = o * F32(1 + .8 * f); o = o * (1 - r[..., None] * .5) + r[..., None] * np.array([1.0, .93, .86], F32) * (1 - am[..., None]); front = am * (Y > fy + .01); a = a * (1 - front); o = o * (1 - a[..., None]) + a[..., None] * F32(1.05); return o + s4[..., None] * np.array([1.0, .86, .72], F32), a
# ---- at the microphones ----
def haze():
    a = lin(key('anim_turn', 0)); h, w = a.shape[:2]; d = np.load(K + 'her.npy')[0].astype(F32)[PAD:]; m = cv2.resize(np.clip(d + 24, 0, 1), (w, h), interpolation=cv2.INTER_LINEAR); mi = cv2.resize(cv2.imread(K + 'mics.png', 0)[PAD * 2:], (w, h), interpolation=cv2.INTER_AREA).astype(F32) / 255; m = np.maximum(m, np.clip(cv2.GaussianBlur(mi, (0, 0), 9) * 4, 0, 1)); s = 4; f = lambda q: cv2.resize(q, (w // s, h // s), interpolation=cv2.INTER_AREA); b = fill(f(a), f(m), 16); b = cv2.resize(b, (w, h), interpolation=cv2.INTER_CUBIC); mm = np.clip(cv2.GaussianBlur(m, (0, 0), 16) * 1.35, 0, 1)[..., None]; x = a * (1 - mm) + np.maximum(b, 0) * mm; x = cv2.GaussianBlur(x, (0, 0), 5); return dim(x, .115, .60, .18).astype(F32)
def podium(t, W, H, u, cx, cy, wide, roll=0., bg=(.5, .5, .90), glow=1.):
    """cx, cy, wide in the figure's own sheet: 2208 x 1352."""
    B = once('haze', haze); h, w = B.shape[:2]; bx, by, bw = bg; x, y = view(W, H, w, h, bx, by, bw, roll * .6); o = look(B, x, y, cv2.INTER_LINEAR); D = once('her', lambda: np.load(K + 'her.npy').astype(F32)); M = once('mic', lambda: cv2.imread(K + 'mics.png', 0)); i = int(min(np.floor(u + 1e-6), 7)); k = F32(u - i); d = D[i] * (1 - k) + D[i + 1] * k; x, y = view(W, H, 2208, 1352, cx, cy, wide, roll); px = W / (wide * 1104); s = cv2.remap(d, x / 2, y / 2, cv2.INTER_LINEAR, borderMode=cv2.BORDER_CONSTANT, borderValue=-60); low = (y > 1340).astype(F32); s = np.where((y > 1346) & (np.abs(x - 1104) < 460), 9, s); a = edge(s, px * .8); mi = cv2.remap(M, x, np.minimum(y, 1350), cv2.INTER_LINEAR, borderMode=cv2.BORDER_CONSTANT, borderValue=0).astype(F32) / 255
    f = flash(t); n = drift(W, H, t * 4, t * 1.5, .20, 11); o = o * (F32(1 + 1.3 * f) * (1 + F32(.22) * n))[..., None]; g = blur(a, W / 20) * F32(.060) + blur(a, W / 7) * F32(.070); o = o + g[..., None] * np.array([1.0, .74, .52], F32) * F32(glow); inner = F32(1.05) - F32(.05) * np.clip((y - 700) / 600, 0, 1); o = o * (1 - a[..., None]) + (a * inner)[..., None] * np.array([1.0, .985, .97], F32)
    rim = blur(a * (1 - mi), W / 420) * mi * F32(.20) + blur(a * (1 - mi), W / 90) * mi * F32(.05); mc = np.array([.013, .008, .005], F32) + rim[..., None] * np.array([1.0, .82, .66], F32) * F32(.55); o = o * (1 - mi[..., None]) + mc * mi[..., None]; return o, a * (1 - mi)
def hand(t, W, H, u, cx, cy, wide, roll=0.):
    h, w = key('move_podium', 0).shape[:2]; x, y = view(W, H, w, h, cx, cy, wide, roll); E = once('hand', lambda: [cv2.imread(f'{K}hand_{i}.png', 0) for i in range(4)]); im, m = pose('move_podium', u, x, y, E); a = np.clip((m.astype(F32) / 255 - .5) * 1.9 + .5, 0, 1); x_ = lin(im); l = blur(a, W / 260); o = dim(x_, .26, .5, .25) * (1 - np.clip(l * 1.6, 0, 1))[..., None] + np.array([.012, .008, .005], F32) * np.clip(l * 1.6, 0, 1)[..., None]; f = flash(t); o = o * F32(1 + 1.4 * f); g = blur(a, W / 22) * F32(.06) + blur(a, W / 7) * F32(.06); o = o + g[..., None] * np.array([1.0, .74, .52], F32); L_ = x_ @ LUM; de = np.clip(L_ / np.maximum(blur(L_, W / 70), .01), .55, 1.0); de = 1 - (1 - cv2.GaussianBlur(de, (0, 0), W / 1300)) * F32(.55); return o * (1 - a[..., None]) + (a * de)[..., None] * np.array([1.04, 1.02, 1.0], F32), a
def warpin(o, im, q, W, H, x, y, w, h, gain=1., lines=True):
    """Puts a picture on a screen inside the picture. q: its corners in the source (0..1)."""
    hh, ww = im.shape[:2]; P = np.array(q, F32) * [w, h]; T = cv2.getPerspectiveTransform(P.astype(F32), np.array([[0, 0], [ww, 0], [ww, hh], [0, hh]], F32)); d = T[2, 0] * x + T[2, 1] * y + T[2, 2]; u, v = ((T[0, 0] * x + T[0, 1] * y + T[0, 2]) / d).astype(F32), ((T[1, 0] * x + T[1, 1] * y + T[1, 2]) / d).astype(F32); e = np.minimum(np.minimum(u, ww - u), np.minimum(v, hh - v)); m = np.clip(e * F32(.7), 0, 1); s = cv2.remap(im, u, v, cv2.INTER_AREA if ww > W else cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)
    if lines: s = s * (F32(.90) + F32(.16) * np.sin(v * F32(2 * np.pi / 3.2)) ** 2)[..., None]
    return o * (1 - m[..., None]) + s * m[..., None] * F32(gain)
def control(t, W, H, cx, cy, wide, roll=0.):
    a = once('ctl', lambda: lin(cv2.imread(K + 'control_big.png'))); h, w = a.shape[:2]; x, y = view(W, H, w, h, cx, cy, wide, roll); o = look(a, x, y, cv2.INTER_LINEAR); l = (o @ LUM)[..., None]; o = o * F32(.72); s = lambda k: (W // k, H // k); z = float(ss(51.1, 52.7, t)); m, am = podium(t, W * 2 // 3, int(W * 2 / 3 * .5655), lerp(4.0, 4.6, z), .50, .505, 1.10, 0, (.5, .5, .97)); m = screen(m, t, .5); q = [(.2608, .126), (.6862, .1745), (.6905, .6035), (.2612, .6085)]; o = warpin(o, m, q, W, H, x, y, w, h, .92); st, _ = stage(t, W // 3, int(W / 3 * .56), 8., .5, .40, .95); o = warpin(o, st, [(.0455, .408), (.2335, .401), (.2345, .599), (.0435, .600)], W, H, x, y, w, h, .75)
    c, _ = podium(t, W // 3, int(W / 3 * .80), 7.6, .50, .335, .56, 0, (.5, .5, .5)); hd = np.clip((x / w - .8465) * w / 6, 0, 1); keep = o.copy(); o = warpin(o, c, [(.7115, .1755), (.8480, .1830), (.8480, .3740), (.7115, .3700)], W, H, x, y, w, h, .60); return o, None
def screen(x, t, k=1.):
    """It is a broadcast: fine lines, a little colour out of register."""
    H, W = x.shape[:2]; s = 1.1 * k * W / 1920; M = lambda d: np.array([[1, 0, d], [0, 1, 0]], F32); b, r = cv2.warpAffine(x[..., 0], M(s), (W, H), borderMode=cv2.BORDER_REPLICATE), cv2.warpAffine(x[..., 2], M(-s), (W, H), borderMode=cv2.BORDER_REPLICATE); x = np.stack([b, x[..., 1], r], -1); n = np.arange(H) * (1072 / H); ln = 1 - F32(.055 * k) * (np.sin(n * np.pi * 2 / 4.) * .5 + .5); band = 1 + F32(.022 * k) * np.exp(-(((n / 1072 - t * .23) % 1 - .5) / .10) ** 2); return x * (ln * band)[:, None, None].astype(F32)
# ---- the streets ----
_g2 = np.random.default_rng(5)
def rain(t, W, H, n=190, k=1.):
    w, h = W // 2, H // 2; o = np.zeros((h, w), F32); g = np.random.default_rng(int(t * 24)); X, Y, L, A = g.random(n) * 1.1 * w, g.random(n) * 1.3 * h - .2 * h, g.uniform(.03, .13, n) * h, g.uniform(.015, .10, n) * k
    for x, y, l, a in zip(X, Y, L, A): cv2.line(o, (int(x * 16), int(y * 16)), (int((x - l * .10) * 16), int((y + l) * 16)), float(a), 1, cv2.LINE_AA, 4)
    return cv2.resize(cv2.GaussianBlur(o, (0, 0), .7 * w / 1280), (W, H), interpolation=cv2.INTER_LINEAR)
def street(t, W, H, n, u, cx, cy, wide, roll=0., shake=1., wet=1., siren=0., big=False, cold=0., lift=1.):
    s = lambda f, p: np.sin(t * f + p); cx += .0042 * shake * (s(9.1, 0) + .7 * s(14.3, 2) + .5 * s(23.7, 4)); cy += .0052 * shake * (s(8.3, 1) + .7 * s(15.9, 3) + .5 * s(26.1, 5)); roll += .55 * shake * (s(5.7, 2) + .5 * s(11.9, 0))
    if u is None: a = once(n, lambda: cv2.imread(K + n + '_big.png')); h, w = a.shape[:2]
    else: h, w = key(n, int(u + 1e-6)).shape[:2]
    half = w * wide * H / W / 2 / h; cy = float(np.clip(cy, half + .006, 1 - half - .006)); cx = float(np.clip(cx, wide / 2 + .004, 1 - wide / 2 - .004)); x, y = view(W, H, w, h, cx, cy, wide, roll); im = look(a, x, y) if u is None else pose(n, u, x, y)[0]; o = lin(im); b, g, r = o[..., 0], o[..., 1], o[..., 2]; l = o @ LUM
    k = np.clip(l / F32(.050 if n != 'anim_rush' else .17), 0, 1); o = o * (k * k * (3 - 2 * k) * F32(.92) + F32(.08))[..., None] * F32(1.22 * lift)                # people become dark shapes
    fire = np.clip((r - b * 1.2) * 6, 0, 1); fl = .30 * s(11, 0) * s(7.3, 1) + .16 * s(29, 2) + .10 * s(43, 1); o = o * (1 + fire * F32(fl))[..., None]
    if siren: blue = np.clip((b - r * 1.1) * 5, 0, 1); red = np.clip((r - g * 2.2) * 6, 0, 1); p = (t * 2.1) % 1; o = o * (1 + F32(siren) * blue * F32(1.1 * np.exp(-((p - .2) / .09) ** 2) + .8 * np.exp(-((p - .42) / .07) ** 2) - .30) + F32(siren) * red * F32(1.0 * np.exp(-((p - .72) / .10) ** 2) - .25))[..., None]
    if cold: lm = (o @ LUM)[..., None]; o = lerp(o, lm * np.array([1.45, .98, .66], F32), F32(cold))
    if wet: o = o + (rain(t, W, H, k=wet) * (F32(.25) + 2.2 * blur(o @ LUM, W / 60)))[..., None] * np.array([1.0, .92, .86], F32)
    return o, None
def tear(x, t, k):
    """The signal breaks: bands slide aside, blocks hang."""
    H, W = x.shape[:2]; g = np.random.default_rng(int(t * 24)); dx = np.zeros(H, F32); y = 0
    while y < H: n = int(g.uniform(.004, .09) * H) + 2; dx[y:y + n] = (g.normal() * .05 * k * W if g.random() < .30 + .5 * k else 0) + g.normal() * .002 * k * W; y += n
    X, Y = np.meshgrid(np.arange(W, dtype=F32), np.arange(H, dtype=F32)); s = [cv2.remap(x[..., c], X + dx[:, None] * F32(1 + .10 * (c - 1)) + F32((c - 1) * 4 * k * W / 1920), Y, cv2.INTER_LINEAR, borderMode=cv2.BORDER_REFLECT_101) for c in range(3)]; o = np.stack(s, -1)
    for _ in range(int(9 * k)): a, b, c, d = int(g.random() * W), int(g.random() * H), int(g.uniform(.03, .16) * W), int(g.uniform(.01, .05) * H); a2, b2 = int(g.random() * (W - c)), int(g.random() * (H - d)); q = o[b2:b2 + d, a2:a2 + c].copy(); v = o[b:b + d, a:a + c]; v[:] = q[:v.shape[0], :v.shape[1]] * F32(g.uniform(.6, 1.5))
    return o
P_ = Path
S = [(36.55, lambda t, W, H, k: street(t, W, H, 'platform', None, lerp(.52, .49, k), lerp(.505, .49, k), lerp(.92, .84, k), lerp(-.6, .2, k), shake=.12, wet=0, cold=.55, lift=.92)),
     (37.79, lambda t, W, H, k: stage(t, W, H, 0., .5, lerp(.385, .378, k), lerp(.96, .88, k))),
     (40.19, lambda t, W, H, k: stage(t, W, H, float(P_((37.79, 0), (38.0, .2), (38.6, 1.7), (39.3, 3.8), (39.9, 5.6), (40.19, 6.3))(t)), .5, lerp(.362, .372, k), lerp(.60, .52, k), lerp(-.3, .3, k))),
     (41.52, lambda t, W, H, k: street(t, W, H, 'anim_lenses', float(lerp(0, 3.9, ss(0, 1, k) * .5 + k * .5)), lerp(.52, .47, k), .50, lerp(.96, .86, k), lerp(.5, -.4, k), shake=.35, wet=0, cold=.85, lift=.55 + 1.3 * flash(t))),
     (44.92, lambda t, W, H, k: podium(t, W, H, float(P_((41.52, 0), (42.4, .35), (43.4, 1.6), (44.2, 2.9), (44.92, 3.5))(t)), .50, lerp(.492, .468, k), lerp(1.37, 1.20, k), lerp(-.3, .2, k), (lerp(.49, .515, k), .5, lerp(.965, .93, k)))),
     (46.09, lambda t, W, H, k: stage(t, W, H, 8., lerp(.485, .515, k), .392, lerp(.86, .80, k), lerp(.4, .1, k))),
     (49.96, lambda t, W, H, k: hand(t, W, H, float(P_((46.09, 0), (46.9, .05), (47.6, .8), (48.4, 1.9), (49.0, 2.75), (49.5, 2.98), (49.96, 2.99))(t)), lerp(.50, .44, k), lerp(.53, .575, k), lerp(.97, .80, k), lerp(.2, -.3, k))),
     (51.12, lambda t, W, H, k: street(t, W, H, 'anim_lenses', float(lerp(4, 7.95, k)), lerp(.48, .53, k), .50, lerp(.88, .97, k), lerp(-.4, .5, k), shake=.35, wet=0, cold=.85, lift=.55 + 1.3 * flash(t))),
     (52.68, lambda t, W, H, k: control(t, W, H, lerp(.52, .50, k), lerp(.42, .405, k), lerp(.95, .80, k), .0)),
     (56.08, lambda t, W, H, k: podium(t, W, H, float(P_((52.68, 4.0), (53.4, 4.2), (54.2, 5.2), (54.9, 6.8), (55.4, 7.7), (56.08, 7.98))(t)), lerp(.50, .515, k), lerp(.335, .285, k), lerp(1.02, .70, float(ss(0, 1, k))), lerp(.2, -.2, k), (lerp(.50, .53, k), .47, lerp(.90, .70, k)))),
     (56.49, lambda t, W, H, k: street(t, W, H, 'anim_rush', float(lerp(0, 4.6, k)), .5, .5, .94, 0, 1.5, siren=.8)),
     (58.66, lambda t, W, H, k: street(t, W, H, 'move_voice', float(P_((56.49, .9), (57.0, 1.7), (57.6, 2.4), (58.66, 2.98))(t)), lerp(.53, .50, k), .50, lerp(.97, .86, k), lerp(-.8, .6, k), 1.0, siren=.8, lift=1.35)),
     (59.40, lambda t, W, H, k: street(t, W, H, 'street', None, lerp(.47, .52, k), .47, lerp(.90, .84, k), -.6, 1.3, siren=.8)),
     (61.67, lambda t, W, H, k: street(t, W, H, 'line', None, lerp(.45, .62, float(ss(0, 1, k))), lerp(.62, .60, k), lerp(.96, .72, float(ss(0, 1, k))), .0, .12, wet=.8, cold=.30, lift=1.10)),
     (64.33, lambda t, W, H, k: street(t, W, H, 'anim_queue', float(lerp(0, 7.95, k)), lerp(.50, .545, k), lerp(.49, .47, k), lerp(.96, .82, k), .0, .22, wet=.9, cold=.35, lift=1.15)),
     (64.87, lambda t, W, H, k: street(t, W, H, 'anim_rush', float(lerp(4.6, 7.95, k)), .5, .52, .90, 0, 1.5, siren=.8)),
     (66.62, lambda t, W, H, k: street(t, W, H, 'anim_riot', float(lerp(0, 7.95, k)), lerp(.48, .53, k), .46, lerp(.96, .86, k), lerp(-.5, .5, k), 1.2, siren=.7)),
     (68.52, lambda t, W, H, k: street(t, W, H, 'move_barricade', float(P_((66.62, .1), (67.0, .9), (67.6, 1.6), (68.1, 2.4), (68.52, 2.98))(t)), lerp(.47, .52, k), .49, lerp(.97, .86, k), .4, 1.0, siren=.8, lift=1.2)),
     (69.61, lambda t, W, H, k: street(t, W, H, 'anim_surge', float(lerp(2.0, 7.9, k)), lerp(.52, .47, k), .50, lerp(.94, .84, k), -.4, 1.1, siren=.6)),
     (71.14, lambda t, W, H, k: street(t, W, H, 'move_streetfire', float(lerp(0, 2.98, float(ss(0, 1, k)) * .4 + k * .6)), lerp(.52, .47, k), .49, lerp(.95, .85, k), .3, 1.0, siren=.8)),
     (73.12, lambda t, W, H, k: podium(t, W, H, 0., .5, lerp(.42, .36, k), lerp(1.16, .84, k), .0, (.5, .48, lerp(.95, .80, k)), glow=1.25))]
STARTS = [35.2] + [q[0] for q in S]
def frame(t, W, H):
    i = next(j for j, q in enumerate(S) if t < q[0]); t0, t1 = STARTS[i], S[i][0]; x, a = S[i][1](t, W, H, float((t - t0) / (t1 - t0))); air = i <= 9 or i == len(S) - 1
    hot = np.maximum(x - F32(.42), 0); x = x + blur(hot, W / 240) * F32(.20) + blur(hot, W / 60) * F32(.10) + blur(hot, W / 18) * F32(.055)
    if air: x = screen(x, t, 1.)
    c = min((abs(t - q) for q in STARTS[1:11]), default=9)
    if air and c < .045 and t < 57: x = tear(x, t, .35)
    if 72.05 < t: x = tear(x, t, float(np.clip((t - 72.05) / .75, 0, 1)) ** 1.4 * (.6 + .4 * np.sin(t * 60)))
    Y, X = np.ogrid[0:H, 0:W]; v = 1 - F32(.36) * np.clip((((X / W - .5) * 1.75) ** 2 + ((Y / H - .5) * 1.5) ** 2), 0, 1.3).astype(F32) ** F32(1.3); x = x * v[..., None]
    if t > 72.80:
        # switched off: the picture falls into a line, the line into a point
        k = float(ss(72.80, 72.90, t)); q = float(ss(72.90, 73.00, t)); f = float(1 - ss(73.00, 73.10, t)); sy = max(1 - k, .004); sx = max(1 - q, .003); m = np.array([[1 / sx, 0, W / 2 * (1 - 1 / sx)], [0, 1 / sy, H / 2 * (1 - 1 / sy)]], F32); y = cv2.warpAffine(x, m, (W, H), flags=cv2.INTER_AREA | cv2.WARP_INVERSE_MAP, borderMode=cv2.BORDER_CONSTANT, borderValue=0) * F32(1 - k)
        d = np.exp(-(((Y + .5 - H / 2) / (H * .0022 + H * .5 * (1 - k) ** 3)) ** 2)) * np.exp(-(((X + .5 - W / 2) / (W * .5 * sx + W * .0025)) ** 4)); x = y + d[..., None].astype(F32) * np.array([1.0, .93, .86], F32) * F32(1.6 * k * f + 5 * k * q * f); g = blur(x, W / 90) * F32(.8) + blur(x, W / 25) * F32(.6); x = x + g
    if t < 35.42: x = x * F32(float(ss(35.2, 35.40, t)) * (1 if int(t * 24) % 3 else .55))
    return out(x)
if __name__ == '__main__': run('news', frame, 35.2, 73.1)

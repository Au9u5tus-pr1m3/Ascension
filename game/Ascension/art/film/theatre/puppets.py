"""Shadow puppets of our own: thin, long, a little crooked, cut from black card with small holes, jointed at shoulder, elbow, hip and knee. They look to the right."""
from sand import *
PX = 1500
def curve(P, n=14, closed=True):
    P = np.asarray(P, float); m = len(P); o = []
    for i in range(m if closed else m - 1):
        a, b, c, d = (P[(i - 1) % m], P[i], P[(i + 1) % m], P[(i + 2) % m]) if closed else (P[max(i - 1, 0)], P[i], P[i + 1], P[min(i + 2, m - 1)]); t = np.linspace(0, 1, n, endpoint=False)[:, None]; o.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.concatenate(o)
class Card:
    """A piece of card. add/cut take outlines in puppet units; soft ones are rounded, hard ones keep their corners."""
    def __init__(s, lo, hi, px=PX): s.lo = np.array(lo, float); s.px = px; w, h = (np.array(hi) - lo) * px; s.m = np.zeros((int(h) + 1, int(w) + 1), np.uint8)
    def _p(s, P): P = np.asarray(P, float); return np.stack([(P[:, 0] - s.lo[0]) * s.px, s.m.shape[0] - 1 - (P[:, 1] - s.lo[1]) * s.px], 1)
    def fill(s, P, v=255, soft=True): cv2.fillPoly(s.m, [np.round(s._p(curve(P) if soft else P) * 16).astype(np.int32)], v, cv2.LINE_AA, 4); return s
    def add(s, P, soft=True): return s.fill(P, 255, soft)
    def cut(s, P, soft=True): return s.fill(P, 0, soft)
    def limb(s, P, w, v=255):
        """A tapering stroke through points with a width at each."""
        P = curve(P, 12, False) if len(P) > 2 else np.linspace(P[0], P[1], 16); w = np.interp(np.linspace(0, 1, len(P)), np.linspace(0, 1, len(w)), w)
        for (x, y), r in zip(s._p(P), w): cv2.circle(s.m, (int(round(x * 16)), int(round(y * 16))), int(max(r * s.px * .5, .6) * 16), v, -1, cv2.LINE_AA, 4)
        Q = s._p(P)
        for i in range(len(Q) - 1): cv2.line(s.m, tuple(np.round(Q[i] * 16).astype(int)), tuple(np.round(Q[i + 1] * 16).astype(int)), v, max(1, int(round((w[i] + w[i + 1]) * .5 * s.px))), cv2.LINE_AA, 4)
        return s
    def holes(s, P, r=.004, kind='o'):
        for x, y in np.atleast_2d(P): s.cut([(x - r, y), (x, y + r * 1.6), (x + r, y), (x, y - r * 1.6)], kind == 'o')
        return s
    def grains(s, m, pivot=(0, 0), r=None, z=0.):
        M = cv2.GaussianBlur(s.m, (0, 0), 2.6); ys, xs = np.nonzero(M > 127); A = len(ys) / s.px ** 2; i = RG.integers(0, len(ys), m); p = np.stack([(xs[i] + RG.random(m) - .5) / s.px + s.lo[0] - pivot[0], (s.m.shape[0] - 1 - ys[i] + RG.random(m) - .5) / s.px + s.lo[1] - pivot[1]], 1); return p.astype(F32), np.sqrt(3.2 * A / (np.pi * m)) if r is None else r, A
def rot2(a): c, s = np.cos(a), np.sin(a); return np.array([[c, -s], [s, c]])
# ---- pieces ----
def man_parts(kind=0):
    body = Card((-.30, .16), (.24, 1.0)); body.add([(-.036, .905), (-.066, .852), (-.082, .772), (-.070, .690), (-.050, .612), (-.074, .500), (-.112, .350), (-.158, .222), (-.098, .252), (-.052, .216), (-.006, .250), (.058, .206), (.046, .330), (.036, .480), (.026, .610), (.046, .720), (.050, .800), (.030, .872)], False)
    body.add([(-.040, .860), (-.062, .940), (-.004, .892), (.024, .866)], False).add([(.010, .870), (.066, .930), (.040, .846)], False)
    for i in range(7): body.holes((-.128 + i * .026, .276 + .010 * np.cos(i * 1.9)), .0042, 'd')
    for i in range(4): body.holes((.018, .760 - i * .045), .0032)
    head = Card((-.20, .82), (.22, 1.20)); head.limb([(-.006, .84), (-.002, .905)], [.032, .024]).add([(.034, 1.004), (.037, .974), (.050, .956), (.070, .942), (.044, .936), (.047, .928), (.039, .921), (.044, .913), (.036, .905), (.046, .888), (.012, .878), (-.010, .892), (-.034, .915), (-.052, .944), (-.080, .954), (-.060, .976), (-.092, .998), (-.062, 1.010), (-.082, 1.036), (-.042, 1.036), (-.020, 1.054), (.006, 1.040), (.024, 1.036)], False)
    if kind == 1: head.add([(-.080, 1.012), (.066, 1.022), (.064, 1.032), (.034, 1.034), (.024, 1.140), (-.034, 1.132), (-.044, 1.030), (-.082, 1.022)], False)   # a tall hat
    if kind == 2: head.add([(-.066, .905), (-.074, .980), (-.040, 1.050), (.014, 1.062), (.044, 1.010), (.030, .985), (.004, .965), (-.004, .900), (-.030, .872)])       # a hood
    up = Card((-.05, -.24), (.06, .05)); up.add([(-.022, .016), (.022, .018), (.026, -.03), (.016, -.110), (.013, -.190), (-.013, -.190), (-.018, -.110), (-.026, -.03)]); fo = Card((-.06, -.30), (.09, .04)); fo.add([(-.013, .008), (.013, .008), (.012, -.080), (.019, -.150), (-.017, -.150), (-.012, -.080)], False).limb([(0, -.145), (.002, -.182)], [.011, .015])
    for a, l in ((-.42, .038), (-.12, .058), (.10, .060), (.34, .050)): d = np.array([np.sin(a), -np.cos(a)]); fo.limb([(.002, -.178), tuple(np.array([.002, -.178]) + d * l * .55), tuple(np.array([.002, -.178]) + d * l + [.008, 0])], [.0078, .0058, .0026])
    th = Card((-.05, -.30), (.05, .06)); th.limb([(0, .02), (.004, -.10), (0, -.245)], [.050, .036, .024]); sh = Card((-.08, -.32), (.13, .04)); sh.limb([(0, .005), (-.006, -.10), (0, -.225)], [.024, .021, .013]).add([(-.017, -.205), (.010, -.205), (.026, -.238), (.076, -.257), (.078, -.268), (-.022, -.268)], False)
    return dict(body=(body, (0, .50)), head=(head, (0, .875)), up=(up, (0, 0)), fo=(fo, (0, 0)), th=(th, (0, 0)), sh=(sh, (0, 0)), shoulder=(-.018, .820), hip=(-.012, .505), arm=.185, leg=.245, neck=(0, .875))
def woman_parts():
    body = Card((-.36, .0), (.32, 1.0)); body.add([(-.022, .880), (-.052, .825), (-.050, .740), (-.030, .650), (-.060, .560), (-.130, .38), (-.215, .16), (-.265, .035), (-.20, .028), (-.13, .050), (-.06, .026), (.01, .048), (.08, .026), (.15, .040), (.115, .20), (.070, .40), (.036, .560), (.026, .650), (.050, .725), (.036, .805), (.020, .878)])
    for k, y in enumerate((.095, .135)): body.holes([(-.215 + k * .012 + i * .036, y + .006 * np.sin(i)) for i in range(9)], .0052 - k * .001, 'd' if k else 'o')
    body.holes([(-.012, .60 - i * .055) for i in range(6)], .0036)
    head = Card((-.20, .82), (.20, 1.12)); head.limb([(0, .84), (.002, .91)], [.026, .022]).add([(-.004, .892), (-.034, .925), (-.050, .970), (-.034, 1.012), (.006, 1.024), (.036, 1.004), (.046, .975), (.050, .955), (.070, .940), (.052, .934), (.054, .920), (.058, .910), (.050, .902), (.054, .886), (.030, .882)]).add([(-.034, .985), (-.070, 1.000), (-.090, 1.035), (-.068, 1.066), (-.034, 1.056), (-.020, 1.02)])
    head.limb([(-.076, 1.058), (-.12, 1.09)], [.004, .003]).limb([(-.040, .95), (-.060, .92), (-.052, .885)], [.008, .006, .002])
    up = Card((-.06, -.24), (.06, .05)); up.add([(-.02, .02), (.02, .022), (.034, -.02), (.022, -.07), (.012, -.175), (-.012, -.175), (-.020, -.07), (-.034, -.02)]); fo = man_parts()['fo'][0]; p = man_parts(); return dict(body=(body, (0, .50)), head=(head, (0, .868)), up=(up, (0, 0)), fo=(fo, (0, 0)), th=p['th'], sh=p['sh'], shoulder=(-.006, .800), hip=(-.01, .505), arm=.175, leg=.245, neck=(0, .868))
class Puppet:
    """grains: how many altogether"""
    PARTS = (('up', 'B'), ('fo', 'B'), ('th', 'B'), ('sh', 'B'), ('th', 'F'), ('sh', 'F'), ('body', ''), ('head', ''), ('up', 'F'), ('fo', 'F'))
    def __init__(s, parts, m=60000):
        s.d = parts; A = [np.count_nonzero(parts[n][0].m > 100) for n, _ in s.PARTS]; s.g = []; s.n = 0
        for (n, side), a in zip(s.PARTS, A): p, r, _ = parts[n][0].grains(max(int(m * a / sum(A)), 300), parts[n][1]); s.g.append(p); s.n += len(p); s.r = r
        s.rr = np.concatenate([np.full(len(p), np.sqrt(8. * a / PX ** 2 / (np.pi * len(p))), F32) for p, a in zip(s.g, A)])
    def pose(s, legF=(0, 0), legB=(0, 0), armF=(0, 0), armB=(0, 0), lean=0., head=0., up=0.):
        """Angles in radians, forward is positive: (thigh, knee), (shoulder, elbow). Gives x, y and a small depth for each grain. Feet stand on y = 0 when up is 0."""
        d = s.d; hip = np.array(d['hip']) + [0, up]; L = rot2(-lean); at = lambda q: hip + L @ (np.array(q) - d['hip']); out = []; ex = {}
        for (n, side), p in zip(s.PARTS, s.g):
            if n == 'body': q = p @ L.T + at((0, .50)); z = 0.
            elif n == 'head': q = p @ rot2(-lean - head).T + at(d['neck']); z = -.004
            elif n in ('up', 'fo'): a, e = armF if side == 'F' else armB; o = at(d['shoulder']); R = rot2(a - lean * .3); z = .02 if side == 'F' else -.02; q = p @ R.T + o if n == 'up' else p @ rot2(a + e - lean * .3).T + o + R @ [0, -d['arm']]
            else: a, e = legF if side == 'F' else legB; R = rot2(a); z = .008 if side == 'F' else -.012; q = p @ R.T + hip if n == 'th' else p @ rot2(a - e).T + hip + R @ [0, -d['leg']]
            out.append(np.concatenate([q, np.full((len(p), 1), z)], 1))
        return np.concatenate(out).astype(F32)
    def hand(s, arm=(0, 0), lean=0., up=0.): d = s.d; hip = np.array(d['hip']) + [0, up]; o = hip + rot2(-lean) @ (np.array(d['shoulder']) - d['hip']); return o + rot2(arm[0] - lean * .3) @ [0, -d['arm']] + rot2(arm[0] + arm[1] - lean * .3) @ [0, -.20]
def walk(ph, big=1., lean=.10):
    """A slow puppet walk. ph in steps*pi."""
    f = lambda p: (.42 * big * np.sin(p) + .04, .10 + .62 * big * np.maximum(0, np.cos(p)) ** 1.6 * (np.cos(p) > 0)); return dict(legF=f(ph), legB=f(ph + np.pi), armF=(-.34 * big * np.sin(ph), .30 + .12 * np.sin(ph)), armB=(.34 * big * np.sin(ph), .30 - .12 * np.sin(ph)), lean=lean + .02 * np.sin(2 * ph), head=.06 * np.sin(ph + .6), up=-.010 + .016 * np.abs(np.cos(ph)) - .012 * big)
STEP = .42 * 2 * .49 * 2      # roughly how far one full turn of the phase carries it
def flat(p, r, scale=1., at=(0, 0, 0), yaw=0., seed=0):
    p = p * scale; q = p @ ROTY(yaw).T.astype(F32) if yaw else p; return Sand(q + np.asarray(at, F32), np.tile(np.array([[0, 0, 1]], F32), (len(p), 1)), a=(.02, .015, .01), r=r * scale)
def ROTY(d): a = np.radians(d); c, s = np.cos(a), np.sin(a); return np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])
def ink(s, cam0, cam1=None, p1=None, W=1920, H=804, S=12, near=.05):
    """Only what blocks the light, and light of its own: no lamps, no shadows. Gives colour, cover, depth."""
    cam1 = cam1 or cam0; n = len(s); p1 = s.p if p1 is None else np.ascontiguousarray(p1, F32); c0, c1 = cam0.arr(W, H), cam1.arr(W, H); col = np.zeros((n, 3), F32) if s.e is None else s.e; acc, cov, zav = np.empty((H, W, 3), F32), np.empty((H, W), F32), np.empty((H, W), F32); le, ji = lens(S)
    L.splat(i64(n), fp(s.p), fp(p1), fp(col), fp(s.r), fp(s.u), fp(c0), fp(c1), i32(W), i32(H), i32(S), fp(le), fp(ji), f32(cam0.stop), f32(cam0.focus), f32(near), fp(acc), fp(cov), fp(zav)); return acc, cov, zav
def ground(f, x0, x1, z=0., deep=1.5, m=140000, yaw=0., seed=0, wob=.0025):
    """A strip of black card whose upper edge follows f(x). Fine along the edge, coarse below."""
    g = np.random.default_rng(seed + 77); w = x1 - x0; n = int(260000 * min(1, w / 8) + 60000); x = g.uniform(x0, x1, n); r = max(.0022, np.sqrt(5 * w * .05 / np.pi / n)); y = f(x) + wob * noise3(x[:, None], 26., seed, 2) - g.random(n) * .05 - r * .8; R = np.sqrt(6 * w * deep / np.pi / m); x2 = g.uniform(x0, x1, m); y2 = f(x2) - R - .004 - g.random(m) * deep
    p = np.stack([np.concatenate([x, x2]), np.concatenate([y, y2]), np.full(n + m, z)], 1); p[:, 2] += g.normal(size=n + m) * .003; p = p @ ROTY(yaw).T if yaw else p; return Sand(p, np.tile([0, 0, 1.], (n + m, 1)), a=(.02, .015, .01), r=np.concatenate([np.full(n, r), np.full(m, R)]))
if __name__ == '__main__':
    import lantern as LA
    M, M2, Wm = Puppet(man_parts(), 220000), Puppet(man_parts(1), 220000), Puppet(woman_parts(), 260000); L_ = []; print(M.rr[:3])
    for i, (P, kw, sc) in enumerate([(M, walk(.6), 1), (Wm, dict(armF=(.3, .7), armB=(-.1, .3), lean=.03), .96), (M2, walk(2.4), 1.0), (M, dict(armF=(2.2, .5), armB=(1.7, .7), lean=-.12, head=-.35, legF=(.10, .05), legB=(-.16, .05)), 1), (Wm, dict(armF=(1.9, .4), armB=(.5, .9), lean=-.05, head=-.2), .9), (M2, walk(3.7), .62)]): L_.append(flat(P.pose(**kw), P.rr, sc, (i * .52 - 1.35, 0, 0)))
    g = np.random.default_rng(1); m = 260000; x = g.uniform(-3, 3, m); y = -g.random(m) ** 1.5 * .5; L_.append(Sand(np.stack([x, y + .01 * np.sin(x * 9), np.zeros(m)], 1), np.tile([0, 0, 1.], (m, 1)), r=.004)); s = join(*L_); t = time.time()
    a, c, z = ink(s, Cam((0, .55, 3.3), (0, .50, 0), 30, stop=.004), S=16); x = LA.show(a, c, z, 3., lamp=(.52, .36), size=.80, power=.80, near=2, thick=30); print(time.time() - t); cv2.imwrite('/home/claude/work/pup.jpg', film(x, glow=.3, expo=1., sat=1., vign=0), [1, 92])

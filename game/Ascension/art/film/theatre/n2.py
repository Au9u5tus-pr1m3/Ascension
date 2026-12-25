"""83.0 - 90.9  They found things for us. Faster than we could look. Then faster than we could ask.

A man asks for something. Long thin arms bring it. Then they do not stop."""
import sys; from puppets import *; import lantern as LA
def things(m=5200):
    """What they bring. Each about a sixth of a man."""
    C = lambda: Card((-.13, -.13), (.13, .13), 1600); L = []
    c = C(); c.limb([(0, -.085), (0, .030)], [.013, .013]); cv2.circle(c.m, tuple(int(v) for v in c._p([(0, .062)])[0]), int(.040 * 1600), 255, -1); cv2.circle(c.m, tuple(int(v) for v in c._p([(0, .062)])[0]), int(.022 * 1600), 0, -1); c.add([(0, -.085), (.040, -.085), (.040, -.070), (.026, -.070), (.026, -.058), (.036, -.058), (.036, -.044), (0, -.044)], False); L.append(c)     # a key
    c = C(); c.add([(-.10, -.055), (-.004, -.075), (0, -.070), (.004, -.075), (.10, -.055), (.10, .055), (.05, .066), (0, .046), (-.05, .066), (-.10, .055)], False).cut([(-.002, -.060), (.002, -.060), (.002, .040), (-.002, .040)], False); [c.cut([(sx * .018, y), (sx * .082, y + .012), (sx * .082, y + .019), (sx * .018, y + .007)], False) for sx in (-1, 1) for y in (-.038, -.014, .010)]; L.append(c)     # a book
    c = C(); c.add([(-.075, -.050), (.075, -.050), (.092, .055), (.045, .005), (0, .078), (-.045, .005), (-.092, .055)], False).holes([(-.045, -.028), (0, -.028), (.045, -.028)], .008); L.append(c)     # a crown
    c = C(); c.add([(0, .040), (-.036, .058), (-.068, .030), (-.064, -.030), (-.030, -.072), (0, -.064), (.030, -.072), (.064, -.030), (.068, .030), (.036, .058)]).limb([(0, .040), (.010, .090)], [.007, .005]).add([(.010, .062), (.050, .092), (.062, .070), (.030, .058)]); L.append(c)     # an apple
    c = C(); q = tuple(int(v) for v in c._p([(0, 0)])[0]); cv2.circle(c.m, q, int(.080 * 1600), 255, -1); cv2.circle(c.m, q, int(.066 * 1600), 0, -1); cv2.circle(c.m, q, int(.008 * 1600), 255, -1); c.limb([(0, 0), (.0, .050)], [.008, .004]).limb([(0, 0), (.036, -.018)], [.008, .004]); [c.limb([(.058 * np.cos(a), .058 * np.sin(a)), (.070 * np.cos(a), .070 * np.sin(a))], [.007, .007]) for a in np.arange(12) * np.pi / 6]; c.limb([(0, .08), (0, .105)], [.010, .010]); L.append(c)     # a clock
    c = C(); c.add([(-.060, .000), (-.020, .026), (.030, .020), (.058, .034), (.078, .024), (.096, .018), (.074, .008), (.050, -.020), (.0, -.036), (-.050, -.018), (-.110, -.030), (-.104, -.010)]).add([(-.012, .012), (-.040, .080), (-.010, .096), (.022, .060), (.030, .016)]); L.append(c)     # a bird
    c = C(); c.add([(-.085, -.055), (.085, -.055), (.085, .055), (-.085, .055)], False).cut([(-.078, .049), (0, -.012), (.078, .049), (.070, .049), (0, -.003), (-.070, .049)], False); L.append(c)     # a letter
    c = C(); c.limb([(-.070, -.095), (-.010, -.010), (.060, .095)], [.004, .006, .003]).add([(-.034, -.040), (-.040, .020), (.010, .075), (.066, .100), (.052, .040), (.020, -.010), (-.016, -.040)]); c.cut([(-.020, -.020), (.050, .078), (.046, .080), (-.024, -.016)], False); L.append(c)     # a feather
    c = C(); c.add([(0, -.082), (-.070, -.010), (-.076, .036), (-.042, .066), (0, .038), (.042, .066), (.076, .036), (.070, -.010)]); L.append(c)     # a heart
    return [q.grains(m) for q in L]
def sheet(n, a, b, g): X, Y = np.meshgrid((np.arange(a) + .5) / a * 2 - 1, ((np.arange(b) + .5) / b * 2 - 1) * .7); q = np.stack([X.ravel(), Y.ravel(), np.zeros(a * b)], -1); return q[None] + np.stack([g.uniform(-.6, .6, (n, a * b)) / a, g.uniform(-.6, .6, (n, a * b)) * .7 / b, np.zeros((n, a * b))], -1)
class Arms:
    t0, t1 = 83.0, 91.0
    def __init__(s, k=1.):
        s.man = Puppet(man_parts(1), int(110000 * k)); s.things = things(int(6000 * k)); g = np.random.default_rng(21); s.arms = []
        # when each arm comes, and from where: the gaps get shorter and shorter
        T = [83.95, 85.10]; t = 85.85; gap = .52
        while t < 90.5: T.append(t); t += gap; gap = max(gap * .90, .055)
        side = -1
        for i, ti in enumerate(T):
            side = -side; slow = max(.55, 1.5 - .055 * i * 1.6); top = i > 2 and g.random() < .34; b = np.array([g.uniform(-1.3, 1.3), 1.95]) if top else np.array([side * 2.35, g.uniform(.25, 1.55)]); aim = np.array([side * (.30 + .10 * g.random()), .92 + .10 * g.random()]) if i < 2 else np.array([side * g.uniform(.16, .52), g.uniform(.45, 1.25)]); s.arms.append(dict(t=ti, d=slow, b=b, aim=aim, side=side, z=g.uniform(-.35, .35) if i > 1 else .06, thing=[0, 1, 2, 4, 3, 5, 6, 7, 8][i % 9], bend=-1 if g.random() < .5 else 1, L=(1.45 + .35 * g.random(), 1.25 + .3 * g.random()), spin=g.uniform(-.4, .4)))
        m = int(15000 * k); s.am = m; s.as_ = g.random(m); s.an = g.uniform(-1, 1, m); s.aa = g.random(m) * 2 * np.pi; s.aq = np.sqrt(g.random(m)); s.ak = np.searchsorted(np.cumsum([.40, .36, .06, .06, .04, .08]), g.random(m)); s.wall = s.walls(int(330000 * k))
        n = 1500; s.sh = dict(ta=85.9 + 4.3 * g.random(n) ** .62, ro=g.uniform(.30, 1.75, n), h=g.uniform(-.05, 1.75, n), ph=g.random(n) * 6.283, w=g.uniform(1.6, 4.4, n), sz=g.uniform(.030, .062, n), ax=unit(g.normal(size=(n, 3))), sp=g.uniform(2, 8, n), near=g.random(n) < .10); s.shq = sheet(n, 18, 12, g); s.sn = n
        n = 3000; q = np.sqrt(g.random(n)) * 1.25; a = g.random(n) * 6.283; s.pl = dict(x=q * np.cos(a), z=q * np.sin(a) * .5, u=g.random(n), R=q, ax=unit(g.normal(size=(n, 3)) * [1, .3, 1]), an=g.uniform(-.9, .9, n), sz=g.uniform(.035, .065, n)); s.plq = sheet(n, 13, 9, g)
        s.fl = ground(lambda x: -.012 + .014 * np.sin(x * 2.1), -3.5, 3.5, -.05, .9, 90000, seed=5)
        s.at = Path((82.9, (-.22, .70, 5.4)), (84.8, (.06, .74, 4.25)), (87.0, (.10, .76, 3.75)), (89.2, (-.06, .84, 3.15)), (91.0, (0, .98, 2.4))); s.to = Path((82.9, (.0, .66, 0)), (84.8, (.02, .70, 0)), (87.0, (0, .72, 0)), (91.0, (0, .86, 0))); s.ro = Path((83, 0), (85.5, 1.0), (87.2, -2.0), (88.8, 3.0), (90.4, -3.5), (91, -3))
    def walls(s, m):
        """Chests of small drawers to both sides, up to the roof, with light coming through the cracks."""
        L = []
        for side in (-1, 1):
            c = Card((0, -.2), (1.7, 2.6), 520); c.add([(0, -.2), (1.7, -.2), (1.7, 2.6), (0, 2.6)], False); g = np.random.default_rng(4 + side); y = -.05
            while y < 2.5:
                h = g.choice([.10, .13, .17]); x = .035
                while x < 1.62: w = g.choice([.12, .16, .22]); c.cut([(x, y), (x + w, y), (x + w, y + .012), (x, y + .012)], False); c.cut([(x, y), (x + .010, y), (x + .010, y + h), (x, y + h)], False); c.holes((x + w * .5, y + h * .5), .013, 'd'); x += w
                y += h
            p, r, _ = c.grains(m // 2); x = 1.62 + p[:, 0]; L.append(Sand(np.stack([side * x, p[:, 1], np.full(len(p), -.55, F32) + .25 * (p[:, 0])], 1), np.tile([0, 0, 1.], (len(p), 1)), r=r * 1.5))
        return join(*L)
    def arm(s, A, t):
        """Two long bones, a wrist, three fingers. Gives the grains, and where the grip is."""
        u = (t - A['t']) / A['d']
        if u <= 0 or u >= 1.7: return None
        e = ss(0, .55, u) - ss(1.05, 1.7, u); b = A['b']; away = b + (A['aim'] - b) * .12; tip = away + (A['aim'] - away) * e + [0, .10 * np.sin(np.pi * np.clip(u / .6, 0, 1)) * A['bend']]; d = tip - b; r = min(np.linalg.norm(d), sum(A['L']) * .995); d = d / np.linalg.norm(d); l1, l2 = A['L']; k = (l1 * l1 + r * r - l2 * l2) / (2 * r); h = np.sqrt(max(l1 * l1 - k * k, 0)); n = np.array([-d[1], d[0]]) * A['bend']; el = b + d * k + n * h; w = b + d * r; f = unit(w - el); fn = np.array([-f[1], f[0]])
        x, y = np.zeros(s.am), np.zeros(s.am); q, v = s.as_, s.an; K = s.ak
        def bone(i, a, c, w0, w1): g = unit(c - a); o = np.array([-g[1], g[0]]); W = (w0 + (w1 - w0) * q[i]) * v[i]; P = a + (c - a) * q[i, None] + o * W[:, None]; x[i], y[i] = P.T
        bone(K == 0, b, el, .018, .011); bone(K == 1, el, w, .012, .006)
        for j, (c, R) in enumerate(((el, .030), (w, .017), (b, .07))): i = K == 2 + j; x[i], y[i] = c[0] + R * s.aq[i] * np.cos(s.aa[i]), c[1] + R * s.aq[i] * np.sin(s.aa[i])
        op = .55 - .32 * (ss(.0, .05, u) - ss(.95, 1.1, u)); i = np.nonzero(K == 5)[0]; j = i % 3; a = (j - 1) * op; p1 = np.cos(a)[:, None] * f + np.sin(a)[:, None] * fn; p2 = np.cos(-a * .6)[:, None] * f + np.sin(-a * .6)[:, None] * fn; g = q[i]; P = w + p1 * (np.minimum(g, .5) * .11)[:, None] + p2 * (np.maximum(g - .5, 0) * .11)[:, None] + np.stack([-p1[:, 1], p1[:, 0]], 1) * (v[i] * .0052 * (1.2 - g))[:, None]; x[i], y[i] = P.T
        return np.stack([x, y, np.full(s.am, A['z'])], 1).astype(F32), w + f * .10, np.arctan2(f[1], f[0]), u
    def scene(s, t):
        P, R = [], []; add = lambda p, r: (P.append(np.asarray(p, F32)), R.append(np.broadcast_to(np.asarray(r, F32), (len(p),)))); mad = ss(86.6, 89.4, t); g = np.sin
        # he asks, he looks, he turns, he throws up his hands
        turn = 1.
        for a in s.arms[:9]: turn = lerp(turn, float(a['side']), float(ss(a['t'] - .05, a['t'] + .20, t)))
        ask = ss(83.2, 83.8, t) * (1 - ss(84.6, 85.0, t)); take = ss(84.5, 84.9, t) * (1 - ss(86.6, 87.2, t)); q = s.man.pose(legF=(.12 + .10 * mad, .06 + .2 * mad), legB=(-.14 - .06 * mad, .06 + .15 * mad), armF=(.15 + 1.35 * ask + 1.0 * take + mad * (2.3 + .35 * g(t * 9)), .30 + .9 * take + .5 * mad), armB=(.05 + .5 * take + mad * (1.9 + .35 * g(t * 8 + 2)), .35 + .7 * mad), lean=-.02 - .10 * mad + .03 * g(t * 5) * mad, head=-.05 - .22 * ask + .25 * mad * g(t * 4), up=-.035 * mad); q = q * [turn if abs(turn) > .05 else .05, 1, 1]; add(q, s.man.rr)
        for a in s.arms:
            o = s.arm(a, t)
            if o is None: continue
            p, grip, ang, u = o; add(p, .0026); T, r, _ = s.things[a['thing']]; c = rot2(ang * .0 + a['spin'] + .06 * g(t * 6 + a['t'] * 9)); add(np.concatenate([T @ c.T + grip, np.full((len(T), 1), a['z'] + .01)], 1), r * 1.4)
        S = s.sh; on = t > S['ta']; n = on.sum()
        if n: k = np.nonzero(on)[0]; age = t - S['ta'][k]; sp = 1 + 1.3 * ss(87, 90, t); a = S['ph'][k] + S['w'][k] * age * sp; ro = S['ro'][k] * (1.35 - .35 * np.minimum(age, 1)); y = S['h'][k] + .10 * g(age * 3 + S['ph'][k]) + (1 - np.minimum(age / .7, 1)) * .8; c = np.stack([ro * np.cos(a), y, ro * np.sin(a) * .8 + np.where(S['near'][k], 1.1 + .6 * np.cos(a * .5), 0)], 1); th = S['sp'][k] * age + S['ph'][k]; ax = S['ax'][k]; q = s.shq[k] * S['sz'][k][:, None, None]; co, si = np.cos(th)[:, None, None], np.sin(th)[:, None, None]; X = np.broadcast_to(ax[:, None], q.shape); q = q * co + np.cross(X, q) * si + X * (X * q).sum(-1, keepdims=True) * (1 - co); q[..., 2] += (q[..., 0] ** 2) * 6; add((q + c[:, None]).reshape(-1, 3), np.repeat(S['sz'][k] * .092, s.shq.shape[1]))
        L = s.pl; hh = 1.05 * ss(86.4, 90.6, t) ** 1.4 * np.maximum(1 - (L['R'] / 1.25) ** 1.6, 0); k = np.nonzero(hh > .01)[0]
        if len(k): y = L['u'][k] * hh[k]; q = s.plq[k] * L['sz'][k][:, None, None]; co, si = np.cos(L['an'][k])[:, None, None], np.sin(L['an'][k])[:, None, None]; X = np.broadcast_to(L['ax'][k][:, None], q.shape); q = q * co + np.cross(X, q) * si + X * (X * q).sum(-1, keepdims=True) * (1 - co); q = q[..., [0, 2, 1]] * [1, .5, 1] + q * .4; add((q + np.stack([L['x'][k], y, L['z'][k]], 1)[:, None]).reshape(-1, 3), np.repeat(L['sz'][k] * .125, s.plq.shape[1]))
        return P, R
    def layers(s, t, W, H, S):
        P, R = s.scene(t); P1, _ = s.scene(t + SHUT); p, r = np.concatenate(P), np.concatenate(R); p1 = np.concatenate(P1); 
        if len(p1) != len(p): m = min(len(p), len(p1)); p1 = np.concatenate([p1[:m], p[m:]]); far = np.abs(p1 - p).max(1) > .30; p1[far] = p[far]
        a = join(Sand(p, np.zeros_like(p), r=r), s.wall, s.fl); a.p = np.ascontiguousarray(a.p); C = lambda x: Cam(s.at(x), s.to(x), 29, stop=.020, roll=s.ro(x)); return ink(a, C(t), C(t + SHUT), np.concatenate([p1, s.wall.p, s.fl.p]), W, H, S)
if __name__ == '__main__':
    from shots import lit; lit(Arms(), sys.argv[1:], 'n2', lambda t: dict(lamp=(.50, .40), size=.70, power=.72, near=3.0, thick=16))

"""
The Grove. A tight dark throat, two sliding leaves, and then the largest space in the ship: hull ribs like a cathedral,
black soil in separate vessels, and in the middle the light of a tree that is not there.
The tree itself, and everything alive, is made by src/Ship/Modules/Grove.cs and mod_grove_life.py.
"""
from parts_port import *
L = 28; m = Mod('grove', L, 7); g = m.rng
ZA, ZB, ZC = 3.5, 24.9, 14.2                                  # inner faces of the two end walls, and the middle
r = Route(m, [(0, 0), (0, 3.4), (.35, 8), (.75, ZC), (.35, 20.4), (0, 25), (0, 28)], 1.30); m.parts.pop('walls-colonly', None)
px = lambda z: float(np.interp(z, r.P[:, 2], r.P[:, 0])); TC = np.array([-9.2, -6.0, ZC]); OC, OR = np.array([-.95, 0, ZC]), 2.25; LV, LR, LY = np.array([-4.12, 0, ZC]), .92, 1.04

# ---------------------------------------------------------------- the section of the hollow
def bez(p, n): t = np.linspace(0, 1, n)[:, None]; p = np.array(p, float); return (1 - t) ** 3 * p[0] + 3 * t * (1 - t) ** 2 * p[1] + 3 * t * t * (1 - t) * p[2] + t ** 3 * p[3]
low = np.vstack([[(-5., -8.)], bez([(-1, -8), (5.6, -8), (10, -4.6), (10, 1)], 40)]); up_ = bez([(10, 1), (10, 6.2), (4.0, 8.9), (-5, 10)], 60)[1:]; half = np.vstack([low, up_]); full = np.vstack([half, (half[1:-1] * [-1, 1] + [-10, 0])[::-1]]); full = np.vstack([full, full[:1]])
LEN = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(full, axis=0), axis=1))]); PER = LEN[-1]; dd = np.gradient(full, axis=0); dd /= np.linalg.norm(dd, axis=1, keepdims=True); NN = np.stack([-dd[:, 1], dd[:, 0]], 1); NN[0] = NN[-1] = (0, 1)     # inward
def on(u, inset=0): u = np.mod(u, PER); q = np.stack([np.interp(u, LEN, full[:, k]) for k in (0, 1)], -1); n = np.stack([np.interp(u, LEN, NN[:, k]) for k in (0, 1)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True); return q + n * np.asarray(inset)[..., None], n
US = np.linspace(0, PER, 240); APEX = LEN[len(half) - 1]
deep = lambda u: .62 + .55 * np.clip(np.abs(np.mod(u, PER) - APEX) / APEX, 0, 1) ** 1.2                                         # ribs are deepest at the foot
sk = on(US)[0]; Vsk = lambda ins, z0, z1, n=2: np.stack([np.column_stack([on(US, ins)[0], np.full(len(US), z)]) for z in np.linspace(z0, z1, n)])
m.part('hollow', (0, 0, 0)); m.add(toward(grid(Vsk(-.10, ZA - .3, ZB + .3, 12)), (-5, 1, ZC)), 'dark'); o = grid(Vsk(-.45, ZA - .6, ZB + .6)); m.add(o if ((o.V - [-5, 1, ZC]) * o.N).sum(1).mean() > 0 else toward(o, (-5, 1, ZC)).__class__(o.V, o.T[:, ::-1], -o.N, o.W, o.U), 'hull')

so_ = on(US, -.45)[0][:-1]
for z, sg in ((ZA - .60, -1), (ZB + .60, 1)): m.add(holed(np.column_stack([so_[:, 0] * sg, so_[:, 1] - 1.1]), soft_rect(1.62, 2.36, .40, 96) * 1.55, .06, .006, 200, back=True), 'hull', (0, 1.1, z), R=facing(Z * sg))
# ---------------------------------------------------------------- ribs
RZ = np.linspace(4.7, 23.7, 7); BAY = 1.0; nb = int(PER / BAY); bay = PER / nb; K = 16; ro = np.array([(-bay / 2, 0), (bay / 2, 0), (bay / 2, 1), (-bay / 2, 1)]); Oq, Aq = polar(ro, K, (0, .5), [math.atan2(y - .5, x) for x, y in ro]); hr = .30
def web(u0, zr, t=.075):
    d = float(deep(u0)); I = np.stack([np.cos(Aq) * hr * bay, .5 + np.sin(Aq) * hr], 1); I2 = np.stack([np.cos(Aq) * hr * bay * 1.05, .5 + np.sin(Aq) * hr * 1.05], 1); at = lambda q, z: np.column_stack([q, np.full(len(q), z)]); b = .014
    p = rings([at(Oq, -t / 2), at(Oq, t / 2), at(I2, t / 2), at(I, t / 2 - b), at(I, -t / 2 + b), at(I2, -t / 2)], [0, 0, 0, 1, 1, 0], True)
    def f(V): q, _ = on(u0 + V[:, 0], .10 + V[:, 1] * np.clip(deep(u0 + V[:, 0]), .3, 2)); return np.column_stack([q, zr + V[:, 2]])
    return warp(p, f)
for zr in RZ:
    m.part(f'hollow_rib_{int(round(zr * 10))}', (-5, 1, zr), parent='hollow')
    for i in range(nb):
        u0 = (i + .5) * bay; y = on(u0)[0][1]
        if y > -6.4: m.add(web(u0, zr), 'graphite')
    c1, c2 = np.column_stack([on(US, .10 + deep(US))[0], np.full(240, zr)]), np.column_stack([on(US, .12)[0], np.full(240, zr)]); Qf, wf = fillet([(-.20, -.026), (.20, -.026), (.20, .026), (-.20, .026)], .012, 2, True); m.add(sweep(Qf, c1[:-1], True, wf), 'steel'); m.add(sweep(Qf * [1.35, 1], c2[:-1], True, wf), 'graphite')
    for off, rr, mt in ((.085, .022, 'brass'), (-.095, .030, 'rubber'), (-.04, .014, 'copper')): k = np.column_stack([on(US, .06 + deep(US) - .02 - rr)[0], np.full(240, zr + off + np.sign(off) * .01)]); s = (US > PER * .09) & (US < PER * .91); m.add(tube(k[s], rr, 7, 0), mt)
    for i in range(nb):        # a pair of bolts in each bay of the flange
        u0 = (i + .5) * bay; q, n = on(u0, .10 + deep(u0) + .026)
        if q[1] > -4.5 and i % 2: m.bolts([(*q, zr + s * .145) for s in (-1, 1)], (*n, 0), .026, .017)
        if q[1] > -5 and i % 2 == 0: q2, n2 = on(u0 + bay / 2, .11 + deep(u0) * .5); m.add(rbox(.05, float(deep(u0)) * .98, .34, .014, 2), 'graphite', (*q2, zr), R=np.column_stack([np.cross((*n2, 0), Z), (*n2, 0), Z]))
# the vault between them: crossed ribs, stringers, faceted plates
m.part('hollow')
for za, zb in zip(RZ, RZ[1:]):
    for u0, u1 in ((PER * .13, APEX), (PER * .87, APEX)):
        for a, b in ((za, zb), (zb, za)): t = np.linspace(0, 1, 34); q = on(u0 + (u1 - u0) * t, .17)[0]; m.add(sweep(circle(.045, 8), np.column_stack([q, a + (b - a) * t])), 'gun')
np_ = 34; pw = PER / np_
for zi, (za, zb) in enumerate(zip([ZA, *RZ], [*RZ, ZB])):
    w = zb - za - .10; m.part(f'hollow_skin_{zi}', (-5, 1, (za + zb) / 2), parent='hollow')
    for i in range(np_):
        q, n = on((i + .5) * pw, .0); y = q[1]
        if y < -7.6: continue
        R = facing((*n, 0), Z); R = np.column_stack([np.cross((*n, 0), Z) * -1, Z * -1, (*n, 0)]); R = R if np.linalg.det(R) > 0 else R * [[-1, 1, 1]]
        for k in range(2 if w > 2 else 1):
            ww = w / (2 if w > 2 else 1); zc = za + .05 + (k + .5) * ww; m.add(plate(pw - .07, ww - .05, .05, g.choice([.03, .12, .22]), .014), g.choice(['hull', 'graphite', 'dark'], p=[.62, .22, .16]), np.array([*q, zc]) + np.array([*n, 0]) * g.uniform(-.02, .03), R=R)
            if y > -4 and g.random() < .10: m.vent(.7, .5, np.array([*q, zc]) + np.array([*n, 0]) * .055, R=R, n=9)
m.part('hollow')
for i, u in enumerate(np.linspace(PER * .15, PER * .85, 15)): q = on(u, .20)[0]; m.add(tube([(*q, ZA), (*q, ZB)], (.05, .03, .08)[i % 3], 10, 0), ('graphite', 'steel', 'foil', 'dark')[i % 4])
ap = on(APEX, .95)[0]; m.add(rail([(ap[0], ap[1], ZA), (ap[0], ap[1], ZB)], .42, .30, .05, 0), 'graphite'); m.add(rail([(ap[0], ap[1] - .18, ZA), (ap[0], ap[1] - .18, ZB)], .16, .08, .02, 0), 'steel')        # the keel over everything
for s in (-1, 1): m.add(tube([(ap[0] + s * .32, ap[1] + .05, ZA), (ap[0] + s * .32, ap[1] + .05, ZB)], .07, 12, 0), 'foil')

# ---------------------------------------------------------------- end walls
TH = soft_rect(1.62, 2.36, .40, 96); TY = 1.10
for zf, sg in ((ZA, 1), (ZB, -1)):
    m.part(f'hollow_end_{"a" if sg > 0 else "b"}', (0, TY, zf), parent='hollow')
    R = facing(Z * sg); Q = np.column_stack([(full[:-1, 0]) * sg, full[:-1, 1] - TY]); m.add(holed(Q, TH, .30, .03, 200), 'dark', (0, TY, zf - sg * .30), R=R)
    for rr, w, h, mt in ((1.75, .30, .22, 'graphite'), (2.5, .22, .14, 'steel'), (4.1, .34, .20, 'graphite'), (6.4, .30, .18, 'graphite')):        # rings that spread from the door
        aa = np.radians(np.linspace(0, 360, 97))[:-1] if rr < 7 else None; P = np.column_stack([np.cos(aa) * rr * sg, np.sin(aa) * rr + TY, np.full(96, 0.)]); ok = [((x + 5) / 14.6) ** 2 + ((y - 1) / 8.6) ** 2 < 1 for x, y, _ in P]
        if all(ok): m.add(sweep(fillet([(-w / 2, 0), (w / 2, 0), (w / 2, h), (-w / 2, h)], .03, 2, True)[0] @ np.array([[1, 0], [0, 1]]), P + [0, 0, zf], True), mt) if False else m.add(loop_lathe([(rr - w / 2, 0), (rr + w / 2, 0), (rr + w / 2, h), (rr - w / 2, h)], 96, .02), mt, (0, TY, zf), R=R @ rotm(90, 0, 0))
        else:
            k = [p for p, q in zip(P, ok) if q]; i0 = ok.index(False); P2 = np.roll(P, -i0, 0); o2 = ok[i0:] + ok[:i0]; run = []
            for p, q in list(zip(P2, o2)) + [(None, False)]:
                if q: run.append(p + [0, 0, zf + sg * h / 2])
                elif len(run) > 4: m.add(rail(run, h, w, .02, 0), mt); run = []
                else: run = []
    for k in range(18):        # spokes
        a = (k + .5) / 18 * tau; d = np.array([math.cos(a), math.sin(a)]); rr = 2.62
        while ((d[0] * (rr + .3) + 5) / 14.4) ** 2 + ((d[1] * (rr + .3) + TY - 1) / 8.5) ** 2 < 1 and rr < 14: rr += .3
        if rr > 3.2: m.add(rbox(rr - 2.6, .14, .26, .02), 'graphite', (d[0] * (rr + 2.6) / 2, TY + d[1] * (rr + 2.6) / 2, zf + sg * .12), rot=(0, 0, math.degrees(a)))
        m.add(lathe([(0, 0), (.055, 0), (.055, .03), (.035, .045), (0, .045)], 14, .006), 'steel', (d[0] * 2.12, TY + d[1] * 2.12, zf), R=look(Z * sg))
    m.add(framed(TH, [(-.02, -.10), (.16, -.10), (.16, .10), (.10, .16), (.02, .16), (-.02, .10)], .02, 3), 'steel', (0, TY, zf), R=R); m.add(framed(TH, [(.17, 0), (.34, 0), (.34, .06), (.17, .06)], .012), 'pale', (0, TY, zf), R=R)
    for a in np.arange(15, 360, 30): c, s = math.cos(math.radians(a)), math.sin(math.radians(a)); m.add(rbox(.30, .045, .004, .001, 1), 'amber', (c * 1.75, TY + s * 1.75, zf + sg * .222), R=R @ rotm(0, 0, (a + 90) * 1))
m.body()

# ---------------------------------------------------------------- the throats, and the leaves that close them
def throat(z0, z1, open_z, sg):
    """Heavy close frames, so the last thing he feels before the hollow is how small the way has been."""
    n = 5; zs = np.linspace(z0 + .22, z1 - .22, n)
    for i, z in enumerate(zs): k = 1 + .06 * abs(i - (0 if sg > 0 else n - 1)) / n; m.add(framed(TH * [1 / k, 1], [(-.03, -.14), (.26, -.14), (.26, .14), (.02, .14), (-.03, .08)], .02, 3), ('graphite', 'pale', 'graphite', 'dark', 'graphite')[i], (0, TY, z)); m.add(framed(TH * [1 / k, 1], [(-.045, -.03), (.0, -.03), (.0, .03), (-.045, .03)], .01), 'steel', (0, TY, z))
    for z in (zs[:-1] + zs[1:]) / 2: m.add(framed(TH * 1.10, [(0, -.16), (.05, -.16), (.05, .16), (0, .16)], .01), 'rubber', (0, TY, z)); [m.add(tube([(math.cos(a) * .92, TY + math.sin(a) * 1.28, z - .2), (math.cos(a) * .92, TY + math.sin(a) * 1.28, z + .2)], .03, 10, 0), 'brass') for a in np.radians([22, 40, 140, 158])]
    for s in (-1, 1): m.add(rbox(.1, 7.4, z1 - z0, .01, 1), 'dark', (s * 1.55, 1.2, (z0 + z1) / 2))
    m.add(rbox(3.2, .1, z1 - z0, .01, 1), 'dark', (0, 2.75, (z0 + z1) / 2)); m.add(rbox(3.2, .1, z1 - z0, .01, 1), 'black', (0, -1.2, (z0 + z1) / 2))
    for s in (-1, 1): m.add(rbox(4.4, 7.4, .1, .01, 1), 'dark', (s * 3.3, 1.2, (z0 + .06) if sg > 0 else (z1 - .06))); 
throat(0, ZA - .32, 0, 1); throat(ZB + .32, L, 0, -1); r.floor('plate', 0, r.z_to_s(ZA - .02)); r.floor('plate', r.z_to_s(ZB + .02))
for i, (zd, sg) in enumerate(((ZA - .22, 1), (ZB + .22, -1))):
    for s, nm in ((-1, 'a'), (1, 'b')):
        m.part(f'mv_leaf_{i + 1}{nm}', (s * .42, TY, zd)); hf = np.array([(0, -1.20), (.86, -1.20), (.86, 1.20), (0, 1.20), (0, .62), (-.09, .52), (-.09, .12), (0, .02)]) if s > 0 else np.array([(0, -1.20), (.86, -1.20), (.86, 1.20), (0, 1.20), (0, .62), (.09, .52), (.09, .12), (0, .02)]); m.add(prism(ccw(hf * [s, 1]), .15, .016, 3), 'graphite', (0, TY, zd))
        for f in (-1, 1):
            m.add(prism(ccw(np.array([(.16, -1.04), (.74, -1.04), (.74, -.12), (.62, .0), (.16, .0)]) * [s, 1]), .03, .010, 2), 'pale', (0, TY, zd + f * .085)); m.add(prism(ccw(np.array([(.20, .14), (.62, .14), (.74, .26), (.74, 1.04), (.20, 1.04)]) * [s, 1]), .03, .010, 2), 'graphite', (0, TY, zd + f * .085)); m.bolts([(s * a, TY + b, zd + f * .10) for a, b in ((.22, -.97), (.68, -.97), (.22, -.07), (.68, -.2), (.26, .2), (.68, .33), (.26, .97), (.68, .97))], Z * f, .014, .010)
            m.add(rbox(.024, .5, .004, .001, 1), 'amber', (s * .10, TY - .7, zd + f * .0765)); m.add(tube([(s * .30, TY + .30, zd + f * .10), (s * .30, TY + .30, zd + f * .15), (s * .30, TY + .80, zd + f * .15), (s * .30, TY + .80, zd + f * .10)], .014, 10, .03), 'steel')
        m.body()
    m.mark(f'door_{i + 1}', (0, 0, zd), out=.90)

# ---------------------------------------------------------------- the walkway, hung from the ribs
m.part('hollow'); zz = np.arange(ZA, ZB, .30); edge = lambda s, z: np.array([px(z) + s * .65, 0, z])
q = ZA
while q < ZB - .1:
    e = min(q + 1.06, ZB); c = (q + e) / 2
    if (abs(c - ZC) > 1.9): m.add(plate(.62, e - q - .02, .03, .07, .006), 'deck', (px(c), -.015, c), rot=(-90, r.yaw(r.z_to_s(c)), 0)); m.bolts([(px(c) + sx * .25, 0, c + sz * .44) for sx in (-1, 1) for sz in (-1, 1)], Y, .011, .003)
    q = e
bar = rbox(.30, .026, .0045, 0, 1)
for z in np.arange(ZA + .02, ZB, .034):
    for s in (-1, 1):
        x = px(z) + s * .475
        if s < 0 and (x - OC[0]) ** 2 + (z - ZC) ** 2 < (OR - .1) ** 2: continue
        m.add(bar, 'steel', (x, -.014, z), wear=0)
for s in (-1, 1):
    ln = [edge(s, z) for z in zz if s > 0 or (edge(s, z)[0] - OC[0]) ** 2 + (z - ZC) ** 2 > (OR - .05) ** 2]; runs = [ln] if s > 0 else [[p for p in ln if p[2] < ZC], [p for p in ln if p[2] > ZC]]
    for k in runs: m.add(rail([p + Y * -.03 for p in k], .045, .11, .012, 0), 'steel'); m.add(tube([p + Y * -.40 + [-s * .16, 0, 0] for p in k], .032, 10, 0), 'graphite')
for z in np.arange(ZA + .5, ZB, .79): a, b = edge(-1, z), edge(1, z); m.add(tube([a + Y * -.05, a + [.16, -.40, 0], b + [-.16, -.40, 0], b + Y * -.05], .016, 8, .05), 'graphite'); m.add(tube([a + [.16, -.40, -.39], a + [.16, -.40, 0], b + [-.16, -.40, .39]], .010, 6, 0), 'steel')
def rod(p, u_z, x_top, y_top):
    """One hanger: a thin steel rod with a turnbuckle where a hand can reach it."""
    p = np.asarray(p, float); t = np.array([x_top, y_top, u_z]); d = unit(t - p); m.add(tube([p, t], .0085, 7, 0), 'steel'); m.add(lathe([(0, 0), (.016, .01), (.022, .04), (.022, .15), (.016, .18), (0, .19)], 12, .003), 'brass', p + d * .30, R=look(d)); m.add(lathe([(0, -.03), (.024, -.03), (.024, .03), (0, .03)], 12, .004), 'gun', p, R=look(X))
def roof(x): u = np.linspace(LEN[41], PER - LEN[41], 200); q = on(u, .12 + deep(u))[0]; return float(np.interp(x, q[::-1, 0], q[::-1, 1]))
for z in RZ:
    for s in (-1, 1):
        if s < 0 and abs(z - ZC) < 2.4: continue
        e = edge(s, z); rod(e, z, e[0] + s * .55, roof(e[0] + s * .55))
for z in (RZ[:-1] + RZ[1:]) / 2:
    for s in (-1, 1): e = edge(s, z); zt = RZ[np.argmin(abs(RZ - z - .1))]; rod(e, zt, e[0] + s * 1.3, roof(e[0] + s * 1.3))
for a in np.radians([118, 150, 210, 242]): p = OC + [math.cos(a) * OR, 0, math.sin(a) * OR]; rod(p, RZ[3], p[0] - .8, roof(p[0] - .8))
def post(p, d, h=1.02): p = np.asarray(p, float); d = np.asarray(d, float); m.add(tube([p + Y * -.05, p + Y * .10 + d * .02, p + Y * h * .72 + d * .055, p + Y * h], .011, 8, .10), 'graphite'); m.add(lathe([(0, 0), (.022, 0), (.022, .02), (0, .02)], 12, .003), 'gun', p + Y * -.01)
for s in (-1, 1):
    keepz = lambda z: s > 0 or (edge(s, z)[0] - OC[0]) ** 2 + (z - ZC) ** 2 > (OR + .02) ** 2; ps = [z for z in np.arange(ZA + .12, ZB, .1) if keepz(z)]
    for run in ([ps] if s > 0 else [[z for z in ps if z < ZC], [z for z in ps if z > ZC]]):
        P = np.array([edge(s, z) + [s * .02, 0, 0] for z in run]); m.add(tube(P + Y * 1.02, .017, 12, 0), 'steel', wear=1); [m.add(tube(P + Y * h, .0035, 5, 0), 'steel') for h in (.24, .50, .76)]
        for z in np.arange(run[0], run[-1] + .01, (run[-1] - run[0]) / max(1, round((run[-1] - run[0]) / 1.45))): post(edge(s, z) + [s * .02, 0, 0], (s, 0, 0))

# ---------------------------------------------------------------- the round overlook
def sector(r0, r1, a0, a1, t, n=10): a = np.linspace(a0, a1, n); return prism(ccw(np.vstack([np.column_stack([np.cos(a) * r1, np.sin(a) * r1]), np.column_stack([np.cos(a[::-1]) * r0, np.sin(a[::-1]) * r0])])), t, .006, 2)
inp = lambda x, z: abs(x - px(z)) < .32
m.add(lathe([(0, -.03), (.56, -.03), (.56, 0), (0, 0)], 64, .006), 'deck', OC); m.add(band(.50, .012, .004, 64, .001), 'brass', OC + Y * .001); m.add(band(.30, .05, .004, 64, .001), 'steel', OC + Y * .001)
for i in range(16): m.add(sector(.575, 1.26, (i + .02) / 16 * tau, (i + .98) / 16 * tau, .03, 6), 'deck_rib' if i % 2 else 'deck', OC + Y * -.016, rot=(90, 0, 0)); a = (i + .5) / 16 * tau; m.bolts([OC + [math.cos(a) * k, 0, math.sin(a) * k] for k in (.66, 1.18)], Y, .010, .003)
for i in range(24): m.add(sector(1.275, 2.10, (i + .012) / 24 * tau, (i + .988) / 24 * tau, .03, 5), 'deck', OC + Y * -.016, rot=(90, 0, 0)); a = (i + .5) / 24 * tau; m.bolts([OC + [math.cos(a) * 2.02, 0, math.sin(a) * 2.02]], Y, .010, .003); m.add(rbox(.13, .003, .022, .001, 1), 'amber', OC + [math.cos(a) * 1.94, .0005, math.sin(a) * 1.94], rot=(0, 90 - math.degrees(a), 0)) if i % 2 else None
m.add(loop_lathe([(2.11, -.12), (2.27, -.12), (2.29, -.06), (2.27, .025), (2.13, .025), (2.11, 0)], 128, .010, n=3), 'steel', OC); m.add(band(2.05, .10, .10, 96, .012), 'graphite', OC + Y * -.12)
for i in range(12): a = i / 12 * tau; d = np.array([math.cos(a), 0, math.sin(a)]); m.add(rail([OC + d * 2.1 + Y * -.12, OC + d * 1.3 + Y * -.20, OC + d * .35 + Y * -.62], .05, .09, .012, .3), 'graphite')
m.add(lathe([(0, -3.3), (.012, -3.2), (.03, -2.3), (.07, -1.4), (.14, -.86), (.26, -.62), (.40, -.55), (.40, -.42), (.22, -.36), (0, -.36)], 40, .01), 'steel', OC); m.add(lathe([(.075, -1.42), (.095, -1.42), (.095, -1.32), (.085, -1.32)], 32, .004), 'brass', OC); m.part('glow_drop', OC + Y * -3.3); m.add(ball(.020, 12, 8), 'glow_amber', OC + Y * -3.32); m.part('hollow')
ra = [a for a in np.linspace(0, tau, 145)[:-1] if not (abs(OC[0] + math.cos(a) * OR - px(ZC + math.sin(a) * OR)) < .72 or OC[0] + math.cos(a) * OR > px(ZC + math.sin(a) * OR))]; ring = lambda h, rr=OR - .06: np.array([OC + [math.cos(a) * rr, h, math.sin(a) * rr] for a in ra])
m.add(tube(ring(1.02), .019, 14, 0), 'leather', wear=1); m.add(tube(ring(1.02), .0165, 8, 0), 'steel'); [m.add(tube(ring(h), .0035, 5, 0), 'steel') for h in (.24, .50, .76)]
for i in range(9): k = int(i / 8 * (len(ra) - 1)); a = ra[k]; post(OC + [math.cos(a) * (OR - .06), 0, math.sin(a) * (OR - .06)], (math.cos(a), 0, math.sin(a))); m.add(lathe([(.0195, -.02), (.024, -.016), (.024, .016), (.0195, .02)], 12, .002), 'brass', OC + [math.cos(a) * (OR - .06), 1.02, math.sin(a) * (OR - .06)], R=look((-math.sin(a), 0, math.cos(a))))

# ---------------------------------------------------------------- growing vessels
POOL, PR_ = np.array([.30, 0, -.30]), .175        # a black mirror of water in the life vessel, on the viewer's side
def soil(R, seed, amp=.05, n=16, k=56, pool=False):
    q = np.concatenate([[0.001], np.linspace(.06, 1, n)]); a = np.linspace(0, tau, k, endpoint=False); V = np.stack([np.column_stack([np.cos(a) * R * s, np.zeros(k), np.sin(a) * R * s]) for s in q]); P = V.reshape(-1, 3); h = noise3(P, 1.7, seed) * amp + noise3(P, 6, seed + 4) * amp * .35 + np.cos(np.linalg.norm(P[:, [0, 2]], axis=1) * tau / .26) * .010; h *= np.clip((1.02 - np.repeat(q, k)) * 8, .15, 1); w_ = np.hypot(P[:, 0] - POOL[0], P[:, 2] - POOL[2]) + noise3(P, 7, 3) * .02 if pool else None; h = h - np.clip(1.28 - w_ / PR_, 0, .60) * .155 if pool else h; P[:, 1] += h + .035 * (1 - np.repeat(q, k) ** 2); return toward(grid(P.reshape(len(q), k, 3), False, True), (0, 9, 0))
def vessel(x, z, R, y, i, fine=False):
    """A lily pad of iron: rolled lip, ribbed belly, a stalk that carries water up and drains it down."""
    c = np.array([x, y, z]); sg = 112 if fine else 56; home = f'hollow_bed_{i}'; m.part(home, c, parent='hollow')
    m.add(lathe([(R - .115, -.17), (R - .10, -.02), (R - .06, .035), (R, .035), (R + .035, .0), (R + .03, -.085), (R - .03, -.13), (R * .84, -.26), (R * .58, -.40), (R * .30, -.49), (.15, -.53), (.13, -.62)], sg, (.016), n=3 if fine else 2), 'pale' if fine else g.choice(['graphite', 'graphite', 'hull', 'dark']), c); m.add(band(R + .040, .014, .024, sg, .004), 'brass' if fine or i % 3 == 0 else 'steel', c + Y * -.045)
    for k in range(20 if fine else 12):
        a = (k + .5) / (20 if fine else 12) * tau; R_ = rotm(0, -math.degrees(a), 0); m.add(prism([(R + .01, -.09), (R - .04, -.145), (R * .84, -.275), (R * .58, -.415), (R * .30, -.505), (.14, -.55), (.14, -.66), (R * .32, -.57), (R * .62, -.47), (R * .88, -.32), (R + .03, -.15)], .022 if fine else .035, .006, 2 if fine else 1), 'graphite' if fine else 'steel', c, R=R_)
    sp = m.add(soil(R - .11, i * 7.7, .030 if fine else .06, 30 if fine else 16, 110 if fine else 56, fine), 'soil.life' if fine else 'soil', c + Y * -.075); ground_.append(sp) if fine else None
    m.add(tube([c + [math.cos(a) * (R - .15), -.015, math.sin(a) * (R - .15)] for a in np.linspace(0, tau, 49)[:-1]], .013, 6, 0, closed=True), 'copper'); [m.add(lathe([(0, 0), (.010, 0), (.012, .02), (.006, .03), (0, .03)], 10, .001), 'brass', c + [math.cos(a) * (R - .17), -.012, math.sin(a) * (R - .17)], R=look((-math.cos(a), .5, -math.sin(a)))) for a in np.arange(12 if not fine else 16) / (12 if not fine else 16) * tau]
    for k in range(int(R * (14 if fine else 5))):        # stones left on the soil
        a, q = g.uniform(0, tau), g.uniform(.1, .86) * (R - .15); s = g.uniform(.02, .07) if not fine else g.uniform(.10, .19) ** 1.9
        if fine and np.hypot(math.cos(a) * q - POOL[0], math.sin(a) * q - POOL[2]) < PR_ + .03: continue
        st_ = m.add(crumple(ball(1, 12, 8, s, s * .6, s * .8), s * .16, 14, k + i * 3), g.choice(['graphite', 'hull', 'soil']), c + [math.cos(a) * q, -.055, math.sin(a) * q], rot=tuple(g.uniform(0, 360, 3))); ground_.append(st_) if fine else None
    if fine: return
    foot = -7.7; m.add(lathe([(0, 0), (.34, 0), (.36, .04), (.30, .16), (.13, .30), (.085, .8), (.085, y - .66 - foot - .5), (.13, y - .66 - foot), (0, y - .66 - foot)], 28, .012), 'graphite', (x, foot, z))
    for k in range(3): a = k / 3 * tau + i; dx, dz = math.cos(a) * .15, math.sin(a) * .15; m.add(tube([(x + dx * 2.4, foot, z + dz * 2.4), (x + dx, foot + .7, z + dz), (x + dx, y - .9, z + dz), (x + dx * 2.4, y - .52, z + dz * 2.4)], (.03, .022, .035)[k], 9, .2), ('brass', 'steel', 'rubber')[k])
    for k in range(4): a = k / 4 * tau + i * .7; m.add(tube([(x, y - 1.25, z), (x + math.cos(a) * R * .62, y - .46, z + math.sin(a) * R * .62)], .024, 9, 0), 'steel')
    sa = math.atan2(z - TC[2], x - TC[0]) + g.choice([-1, 1]) * g.uniform(.9, 1.5); b = c + [math.cos(sa) * (R + .06), -.03, math.sin(sa) * (R + .06)]; tip = c + [math.cos(sa) * R * .15, 1.35, math.sin(sa) * R * .15]; m.add(tube([b + Y * -.12, b + Y * .5, b + Y * 1.2 + (tip - b) * [.2, 0, .2], tip + [math.cos(sa) * .2, .12, math.sin(sa) * .2], tip], .018, 9, .3), 'graphite'); m.add(lathe([(0, .05), (.05, .05), (.13, -.03), (.13, -.05), (.115, -.05), (.04, .02), (0, .02)], 28, .005), 'graphite', tip); m.part('glow_sun_far', (0, 0, 0), parent='hollow'); m.add(lathe([(0, -.012), (.10, -.03)], 24, 0), 'glow_sun', tip); m.part(home)
ground_ = []
BEDS = [(TC[0] + 4.5 * math.cos(a), ZC + 4.5 * math.sin(a), R, y) for a, R, y in ((1.12, 1.55, -3.3), (2.16, 1.7, -3.0), (3.14, 1.75, -2.7), (4.12, 1.7, -3.0), (5.16, 1.55, -3.4))] + [(TC[0] + 7.9 * math.cos(a), ZC + 7.6 * math.sin(a), R, y) for a, R, y in ((.80, 1.75, -2.2), (1.57, 1.95, -1.5), (2.30, 1.9, -.7), (3.14, 1.7, .1), (3.98, 1.9, -.8), (4.71, 1.95, -1.6), (5.48, 1.75, -2.3))] + [(4.7, 8.7, 1.8, -1.7), (5.7, 14.0, 1.95, -.8), (4.7, 19.4, 1.8, -1.9), (7.9, 17.6, .95, .9), (7.7, 10.8, .95, .55)]
for i, (x, z, R, y) in enumerate(BEDS): vessel(x, z, R, y, i + 1)
vessel(LV[0], LV[2], LR, LY, 0, True); m.part('hollow')
# the stalk of the life vessel: three pipes braided round a column, coming up out of the dark
S0 = LY - .60; m.add(lathe([(0, -8.2), (.40, -8.2), (.42, -8.1), (.30, -7.9), (.10, -7.4), (.055, -5.5), (.045, -2.4), (.055, -.5), (.10, -.12), (.17, -.03), (.17, .02), (0, .02)], 36, .012), 'graphite', (LV[0], S0, LV[2]))
for k, (rr, mt) in enumerate(((.021, 'brass'), (.017, 'steel'), (.024, 'copper'))): t = np.linspace(0, 1, 150); a = k / 3 * tau + t * tau * 4.5; w = .085 + .05 * np.exp(-t * 9) + .22 * np.exp(-(1 - t) * 22); m.add(sweep(circle(rr, 9), np.stack([LV[0] + np.cos(a) * w, S0 - .02 - t * 7.9, LV[2] + np.sin(a) * w], 1)), mt)
for y in np.arange(-1.0, -7, -1.1): m.add(lathe([(.10, -.018), (.135, -.018), (.135, .018), (.10, .018)], 28, .005), 'gun', (LV[0], S0 + y, LV[2]))
for a in (0.5, 2.1, 3.7, 5.3): m.add(tube([(LV[0], S0 - .75, LV[2]), (LV[0] + math.cos(a) * .52, LY - .43, LV[2] + math.sin(a) * .52)], .013, 9, 0), 'steel'); m.add(lathe([(0, -.05), (.021, -.05), (.021, .05), (0, .05)], 12, .003), 'brass', (LV[0] + math.cos(a) * .26, (S0 - .75 + LY - .43) / 2, LV[2] + math.sin(a) * .26), R=look((math.cos(a) * .52, .92, math.sin(a) * .52)))
m.add(tube([(OC[0] - OR + .03, -.06, ZC - .22), (LV[0] + .25, S0 - .1, ZC - .05)], .016, 9, 0), 'steel'); m.add(tube([(OC[0] - OR + .03, -.06, ZC + .22), (LV[0] + .25, S0 - .1, ZC + .05)], .016, 9, 0), 'steel')

# ---------------------------------------------------------------- where the tree is thrown from
m.add(lathe([(0, -.4), (2.5, -.4), (2.62, -.3), (2.62, .0), (2.45, .10), (2.30, .10), (2.22, .02), (1.62, .02), (1.56, .10), (1.42, .10), (1.36, .0), (.6, .0), (.55, .06), (.4, .06), (.36, .0), (0, .0)], 120, .012), 'graphite', TC); m.add(band(2.40, .05, .02, 120, .005), 'brass', TC + Y * .105); m.add(band(1.90, .20, .02, 120, .005), 'gun', TC + Y * .025)
for i in range(28):
    a = i / 28 * tau; p = TC + [math.cos(a) * 1.92, .06, math.sin(a) * 1.92]; d = unit([-math.cos(a) * .42, 1, -math.sin(a) * .42]); m.add(lathe([(0, -.05), (.075, -.05), (.075, .05), (.055, .07), (.055, .24), (.066, .25), (.066, .30), (.045, .30), (.045, .26), (0, .26)], 20, .005), 'gun', p, R=look(d)); m.part('glow_archive_ring', (0, 0, 0), parent='hollow'); m.add(face(.043, 16), 'glow_archive', p + d * .275, R=look(d)); m.part('hollow'); m.add(rbox(.05, .03, .30, .008), 'steel', TC + [math.cos(a) * 1.60, .10, math.sin(a) * 1.60], rot=(0, 90 - math.degrees(a), 0))
m.add(lathe([(2.55, -1.75), (2.9, -1.75), (2.9, -.35), (2.62, -.2)], 96, .02), 'dark', TC); [m.add(rbox(.16, 1.5, .34, .02), 'graphite', TC + [math.cos(a) * 2.85, -.95, math.sin(a) * 2.85], rot=(0, 90 - math.degrees(a), 0)) for a in np.arange(20) / 20 * tau]
m.add(rail([TC + [math.cos(a) * 3.05, .0, math.sin(a) * 3.05] for a in np.linspace(0, tau, 97)[:-1]], .10, .14, .02, 0, closed=True), 'steel')        # the rail the arms ride on
for i in range(16): a = g.uniform(0, tau); rr = g.uniform(3.2, 9); m.add(tube([TC + [math.cos(a) * 2.9, -1.4, math.sin(a) * 2.9], TC + [math.cos(a) * rr, -1.7, math.sin(a) * rr], TC + [math.cos(a + .2) * (rr + 3), -1.75, math.sin(a + .2) * (rr + 3)]], g.choice([.05, .08, .12]), 10, .3), g.choice(['graphite', 'dark', 'foil', 'brass']))
# irrigation arms: long booms that turn about the tree like the hands of a clock
for i, (a0, H_, Ln) in enumerate(((1.45, 1.25, 8.3), (3.10, 1.75, 8.9), (4.70, 1.0, 8.4))):
    R = rotm(0, -math.degrees(a0), 0); p = lambda x, y, z=0: np.array([TC[0], 0, ZC]) + R @ np.array([x, y, z], float); m.part(f'mv_boom_{i + 1}', (TC[0], 0, ZC)); base = TC[1] + .10
    m.add(prism(octo(.52, .30, .06), .62, .02), 'pale', p(3.05, base + .12), R=R); [m.add(lathe([(0, -.05), (.09, -.05), (.09, .05), (0, .05)], 18, .008), 'steel', p(3.05, base + .02, s * .30), R=R @ look(Z)) for s in (-1, 1)]; m.add(tube([p(3.05, base + .2), p(3.15, -2.5), p(3.35, H_ - .3), p(3.8, H_)], .058, 14, .5), 'graphite'); m.add(tube([p(3.05, base + .2, .10), p(3.02, -2.5, .10), p(3.2, H_ - .1, .06), p(3.8, H_ + .24)], .024, 10, .4), 'steel')
    m.add(tube([p(3.6, H_), p(Ln, H_ - .16)], .034, 12, 0), 'steel'); m.add(tube([p(3.6, H_ + .22), p(Ln - .3, H_ - .08)], .020, 10, 0), 'steel'); m.add(tube([p(3.6, H_ + .03, .07), p(Ln - .1, H_ - .13, .05)], .022, 9, 0), 'copper'); n = int((Ln - 3.8) / .46)
    for k in range(n): x = 3.8 + (k + .3) * .46; y0 = H_ - .16 * (x - 3.6) / (Ln - 3.6); y1 = H_ + .22 - .30 * (x - 3.6) / (Ln - 3.9); m.add(tube([p(x, y0), p(x + .23, y1), p(x + .46, y0 - .015)], .009, 6, 0), 'graphite')
    for k in range(9): x = 4.3 + k * (Ln - 4.5) / 8; y0 = H_ - .16 * (x - 3.6) / (Ln - 3.6); m.add(tube([p(x, y0, .05), p(x, y0 - .10, .09), p(x, y0 - .26, .09)], .009, 7, .04), 'copper'); m.add(lathe([(0, 0), (.007, .0), (.020, .035), (.020, .06), (0, .06)], 12, .002), 'brass', p(x, y0 - .31, .09)); m.mark(f'drip_{i + 1}_{k + 1}', p(x, y0 - .32, .09), arm=i + 1)
    m.add(ball(.05, 16, 10), 'gun', p(Ln, H_ - .16)); m.part(f'glow_boom_{i + 1}', p(Ln, H_ - .22), parent=f'mv_boom_{i + 1}'); m.add(ball(.014, 10, 6), 'glow_amber', p(Ln + .02, H_ - .23)); m.part('hollow')

# ---------------------------------------------------------------- the lens and the three small suns over the life vessel
LX = np.array([LV[0] + .56, 0, ZC + .41]); top = roof(LX[0] - .1); hub = np.array([LX[0] - .16, 3.05, ZC + .98]); m.add(tube([(hub[0], top + .2, hub[2]), (hub[0], 4.35, hub[2])], .034, 14, 0), 'graphite'); [m.add(tube([(hub[0] + dx, top + .3, hub[2] + dz), (hub[0], 5.1, hub[2])], .010, 6, 0), 'steel') for dx, dz in ((-1.6, 0), (1.6, .3), (0, -1.6), (0, 1.8))]; m.add(lathe([(.034, -.10), (.052, -.10), (.056, -.08), (.056, .10), (.034, .12)], 24, .005), 'brass', (hub[0], 4.40, hub[2]))
m.part('mv_lens', hub); lc = np.array([LX[0], 1.225, LX[2]]); m.add(tube([(hub[0], 5.6, hub[2]), (hub[0], 2.55, hub[2])], .024, 14, 0), 'steel'); m.add(lathe([(0, -.05), (.040, -.05), (.046, -.04), (.046, .06), (.036, .08), (0, .08)], 28, .005), 'brass', (hub[0], 2.55, hub[2])); m.add(tube([(hub[0], 2.52, hub[2]), (hub[0], 2.22, hub[2]), (hub[0] + .02, 1.64, LX[2] + .34), (lc[0], 1.52, LX[2])], .009, 12, .10), 'steel'); m.add(tube([(hub[0] + .03, 2.50, hub[2]), (hub[0] + .06, 2.2, hub[2] + .01), (hub[0] + .08, 1.61, LX[2] + .36), (lc[0] + .03, 1.49, LX[2] + .05)], .006, 8, .10), 'copper')
tilt = np.array([lc[0], 1.52, LX[2]]); m.part('mv_lens_tilt', tilt, parent='mv_lens'); m.add(lathe([(0, -.020), (.013, -.020), (.0155, -.015), (.0155, .015), (.013, .020), (0, .020)], 24, .002), 'brass', tilt, R=look(Z)); m.add(tube([tilt, tilt + Y * -.115], .008, 10, 0), 'brass'); RLn = .172
m.add(loop_lathe([(RLn - .006, -.022), (RLn + .014, -.022), (RLn + .022, -.012), (RLn + .022, .012), (RLn + .014, .022), (RLn - .006, .022), (RLn - .001, 0)], 120, .004, n=3), 'brass', lc, R=look(X)); [m.add(loop_lathe([(RLn - .010, y - .004), (RLn + .006, y - .004), (RLn + .006, y + .004), (RLn - .010, y + .004)], 120, .002), 'steel', lc, R=look(X)) for y in (-.024, .024)]; m.add(loop_lathe([(RLn + .021, -.007), (RLn + .025, -.007), (RLn + .025, .007), (RLn + .021, .007)], 120, .0015), 'leather', lc, R=look(X))
m.add(tube([lc + [0, -.06, RLn + .016], lc + [.015, -.07, RLn + .055], lc + [.02, -.17, RLn + .066]], .006, 10, .02), 'brass'); m.add(lathe([(0, 0), (.009, 0), (.0115, .02), (.0105, .062), (.007, .07), (0, .07)], 16, .002), 'wood', lc + [.02, -.238, RLn + .066])
m.part('lens_glass', lc, parent='mv_lens_tilt'); t = np.linspace(0, 1, 9); m.add(lathe([(0, -.023)] + [(RLn * .99 * s, -.022 * (1 - s * s) - .001) for s in t[1:]], 96, 0), 'lens', lc, R=look(X)); m.add(lathe([(RLn * .99 * s, .022 * (1 - s * s) + .001) for s in t[:0:-1]] + [(0, .023)], 96, 0), 'lens', lc, R=look(X)); m.part('hollow')
for i, (dx, dz) in enumerate(((-.55, -.62), (-.95, .10), (-.42, .74))):
    pv = np.array([LV[0] + dx * 1.02, 2.30, ZC + dz * 1.02]); ro_ = np.array([LV[0] + dx * 1.35, LY - .05, ZC + dz * 1.35]); m.add(tube([ro_ + Y * -.25, ro_ + Y * .3, ro_ + [dx * .1, .9, dz * .1], pv + [dx * .22, .02, dz * .22], pv], .010, 10, .25), 'graphite'); m.part(f'mv_sun_{i + 1}', pv); aimd = unit(np.array([LV[0], LY, ZC]) - pv); R = look(-aimd); m.add(lathe([(0, .09), (.022, .09), (.03, .07), (.045, .045), (.082, .0), (.084, -.012), (.076, -.012), (.04, .03), (0, .034)], 32, .004), 'graphite', pv, R=R)
    for k in range(8): a = k / 8 * tau; m.add(rbox(.003, .05, .016, .001, 1), 'steel', pv + R @ [math.cos(a) * .046, .058, math.sin(a) * .046], R=R @ rotm(0, 90 - math.degrees(a), 0))
    m.part(f'glow_sun_{i + 1}', pv, parent=f'mv_sun_{i + 1}'); m.add(lathe([(0, .006), (.068, -.004)], 28, 0), 'glow_sun', pv, R=R); m.part('hollow'); m.mark(f'sun_{i + 1}', pv - R @ [0, .02, 0] * 1, (math.degrees(math.asin(aimd[1])), math.degrees(math.atan2(-aimd[0], -aimd[2])), 0))

# ---------------------------------------------------------------- where life will take: moss on whatever is there, a vine that finds its way to the rail
m.part('pool', (LV[0] + POOL[0], LY - .092, LV[2] + POOL[2])); m.add(face(PR_ * 1.35, 64), 'pool', (LV[0] + POOL[0], LY - .092, LV[2] + POOL[2])); m.body()
from embreex import rtcore_scene as _rs; from embreex.mesh_construction import TriangleMesh
sc_ = _rs.EmbreeScene(); G_ = join(*ground_); TriangleMesh(sc_, G_.V[G_.T].astype(np.float32)); q = np.random.default_rng(12)
def height(x, z):
    O = np.stack([x, np.full(len(x), LY + .5), z], 1).astype(np.float32); return LY + .5 - sc_.run(O, np.tile(np.array([[0, -1, 0]], np.float32), (len(x), 1)), query='DISTANCE', dists=np.full(len(x), 2, np.float32))
def bed(R, seed0, spread, n=36, k=128):
    q_ = np.linspace(.012, 1, n) ** .85; a = np.linspace(0, tau, k, endpoint=False); X_, Z_ = np.outer(q_, np.cos(a)) * R, np.outer(q_, np.sin(a)) * R; P = np.column_stack([X_.ravel(), X_.ravel() * 0, Z_.ravel()]); y = height(LV[0] + P[:, 0], LV[2] + P[:, 2]); d = np.hypot(P[:, 0] - seed0[0], P[:, 2] - seed0[1]); hump = np.clip(noise3(P, 6.5, 31) * 1.1 + .42, 0, 1) ** 1.4; arr = np.clip(d / spread + noise3(P, 4, 9) * .16, 0, 1); wet_ = np.hypot(P[:, 0] - POOL[0], P[:, 2] - POOL[2]) + noise3(P, 7, 3) * .02; hump = hump * np.clip((wet_ - PR_ * 1.05) / .06, .15, 1) * np.clip((1 - np.repeat(q_, k)) * 9 + .1, 0, 1)
    V = np.stack([LV[0] + X_, y.reshape(X_.shape) + .002, LV[2] + Z_], -1); return toward(grid(V, False, True, U=np.column_stack([hump, arr])), (LV[0], 9, LV[2]))
def scatter(n, rmax, gap, seed0, spread):
    """Points on the soil and stones, thick where they start and ragged at the edge. Gives x, y, z, when it arrives, size, turn."""
    a, rr = q.uniform(0, tau, n * 5), np.sqrt(q.uniform(0, 1, n * 5)) * rmax; x, z = np.cos(a) * rr, np.sin(a) * rr; P = np.column_stack([x, x * 0, z]); d = np.hypot(x - seed0[0], z - seed0[1]); mask = noise3(P, 3.1, 5); ok = (np.hypot(x - POOL[0], z - POOL[2]) > PR_ * 1.12) & ((mask > -.32 + d * .30) | (spread > 5)); keep = []; cell = {}
    for i in np.nonzero(ok)[0]:
        k = (int(x[i] / gap), int(z[i] / gap))
        if any(math.hypot(x[i] - u, z[i] - v) < gap * .72 for a_ in (-1, 0, 1) for b_ in (-1, 0, 1) for u, v in cell.get((k[0] + a_, k[1] + b_), ())): continue
        cell.setdefault(k, []).append((x[i], z[i])); keep.append(i)
        if len(keep) >= n: break
    k = np.array(keep); y = height(LV[0] + x[k], LV[2] + z[k]); arr = np.clip(d[k] / spread + noise3(P[k], 4, 9) * .16, 0, 1); return [[round(float(v), 4) for v in row] for row in np.column_stack([x[k], y - LY + .07, z[k], arr, q.uniform(.65, 1.3, len(k)) * (1 - .35 * arr), q.uniform(0, tau, len(k))])]
m.part('mossbed', (0, 0, 0)); m.add(bed(LR - .125, (.20, .06), 1.05), 'life.bed'); m.body(); m.mark('moss', (LV[0], LY - .07, LV[2]), pts=scatter(300, .76, .040, (.20, .06), 1.05)); m.mark('pool', (LV[0] + POOL[0], LY - .092, LV[2] + POOL[2]), radius=PR_); m.mark('crumbs', (LV[0], LY - .07, LV[2]), pts=[[p[0], p[1], p[2], p[4] * (.42 if q.random() < .84 else 1.25), p[5]] for p in scatter(3600, LR - .135, .0125, (0, 0), 9)]); m.mark('spores', (LV[0], LY - .07, LV[2]), pts=scatter(190, .70, .055, (.20, .06), .95))
RR = OR - .06; rail_ = lambda a: OC + np.array([math.cos(a) * RR, 1.02, math.sin(a) * RR]); V0 = np.array([LV[0], LY - .07, LV[2]])
def helix(cen, a0, a1, turns, rad, n, ph=0):
    t = np.linspace(0, 1, n); C_ = np.array([cen(a0 + (a1 - a0) * s) for s in t]); d_, n_, s_ = frames(C_); an = ph + t * turns * tau; rd = np.asarray(rad if not np.isscalar(rad) else [rad] * 2, float); rr = np.interp(t, np.linspace(0, 1, len(rd)), rd); return C_ + n_ * (np.cos(an) * rr)[:, None] + s_ * (np.sin(an) * rr)[:, None], C_
on_soil = lambda P: [[LV[0] + x, float(height(np.array([LV[0] + x]), np.array([LV[2] + z]))[0]) + .006, LV[2] + z] for x, z in P]
def wander(P, amp=.012, lift=.008):
    P = curve(P, 110); s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]); d_ = np.gradient(P, axis=0); d_ /= np.linalg.norm(d_, axis=1, keepdims=True); sd = np.cross(d_, Y); e = np.clip(s * 14, 0, 1) * np.clip((s[-1] - s) * 10, 0, 1); return P + sd * (np.sin(s * 38 + 1) * amp * e)[:, None] + Y * (np.abs(np.sin(s * 21)) * lift * e)[:, None]
root = lambda x, z: [[LV[0] + x - .02, LY - .13, LV[2] + z - .01], [LV[0] + x - .012, LY - .06, LV[2] + z - .006]]
trunk = root(.14, .24) + on_soil([(.17, .28), (.27, .37), (.41, .40), (.54, .30), (.62, .12), (.68, -.04)]) + [[LV[0] + .79, LY + .012, LV[2] - .13], [LV[0] + .90, LY + .044, LV[2] - .18], [LV[0] + .985, LY + .022, LV[2] - .20]]
VINES = [(np.vstack([wander(trunk), helix(rail_, math.pi + .11, math.pi + .86, 11, (.030, .0245, .0235), 300, 1.2)[0]]), 0.0), (helix(rail_, math.pi + .10, math.pi - .62, 9, (.028, .0245, .0235), 260, 2.6)[0], .40)]
stalk = lambda s: np.array([np.interp(s, [0, .33, .66, 1], v) for v in zip(*[(LV[0] - .567, LY - .02, LV[2] + .999), (LV[0] - .567, LY + .25, LV[2] + .999), (LV[0] - .585, LY + .62, LV[2] + .985), (LV[0] - .53, LY + .98, LV[2] + .92)])])
VINES.append((np.vstack([wander(root(.06, .36) + on_soil([(.05, .40), (-.03, .49), (-.20, .60)]) + [[LV[0] - .40, LY + .020, LV[2] + .74], [LV[0] - .50, LY + .045, LV[2] + .86], [LV[0] - .56, LY + .02, LV[2] + .975]]), helix(stalk, .04, .98, 7, (.026, .016, .014), 240, .5)[0]]), .10))
leaves, TOT = [], 3.1; m.part('vine', (0, 0, 0))
for path, a0 in VINES:
    s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(path, axis=0), axis=1))]); arr = np.clip(a0 + s / TOT, 0, 1); k = len(path); rr = np.interp(s / s[-1], [0, .08, .6, 1], [.0062, .0056, .0040, .0014]); d_, n_, s_ = frames(path); an = np.linspace(0, tau, 8, endpoint=False); wob = 1 + .16 * np.sin(s * 160)[:, None, None] * 0; P = path[:, None] + (np.cos(an)[None, :, None] * n_[:, None] + np.sin(an)[None, :, None] * s_[:, None]) * rr[:, None, None]; p = grid(P, False, True, U=np.stack([np.repeat((rr * 100)[:, None], 8, 1), np.repeat(arr[:, None], 8, 1)], -1).reshape(-1, 2)); p = p if ((p.V - np.repeat(path, 8, 0)) * p.N).sum() > 0 else Piece(p.V, p.T[:, ::-1], -p.N, p.W, p.U); m.add(p, 'life.vine'); u = .05; side = 1
    while u < s[-1] - .015:
        i = int(np.searchsorted(s, u)); c = path[i]; up = Y if c[1] < LY + .05 and np.hypot(c[0] - LV[0], c[2] - LV[2]) < .95 else unit(c - (rail_(math.atan2(c[2] - OC[2], c[0] - OC[0])) if np.hypot(c[0] - OC[0], c[2] - OC[2]) < OR + .1 and c[1] < 1.08 else c - n_[i])); out = unit(np.cross(d_[i], up)) * side; yv = unit(out * q.uniform(.7, 1.1) + up * q.uniform(.35, .9) + d_[i] * q.uniform(.1, .7)); zv = unit(up * 1.0 - yv * (up @ yv) + q.normal(0, .12, 3)); zv = unit(zv - yv * (zv @ yv)); R = np.column_stack([np.cross(yv, zv), yv, zv]); qt = quat(R); leaves.append([round(float(v), 4) for v in (*c, *qt, q.uniform(.030, .052) * (1 - .45 * u / s[-1]), arr[i])]); side = -side; u += q.uniform(.026, .052)
m.body(); m.mark('vine', (0, 0, 0), leaves=leaves)

# ---------------------------------------------------------------- lamps, light, places
def stand(z, s):
    e = edge(s, z); y = r.yaw(r.z_to_s(z)); m.add(prism(octo(.30, .30, .05), .06, .010), 'graphite', e + [s * .055, .12, 0], rot=(0, y - 90 * s, 0)); m.lamp(e + [s * .015, .145, 0], y + (90 if s > 0 else -90), energy=.9)
m.body(); [stand(z, s) for z, s in ((5.6, 1), (9.4, -1), (19.0, -1), (22.8, 1))]; a = math.radians(222); m.lamp(OC + [math.cos(a) * 2.12, .13, math.sin(a) * 2.12], 90 - 222 + 0, energy=.75) if False else None; m.lamp((.0 + .58, .19, 1.5), 90, energy=1.0); m.lamp((-.58, .19, 26.6), -90, energy=1.0)
m.part('hollow')
for i, z in enumerate(RZ):        # small lamps at the feet of the ribs, to show how far up they go
    for s, u in ((1, PER * .205), (-1, PER * .795)):
        q, n = on(u, deep(u) + .16); p = np.array([*q, z]); d = unit([n[0] * .35, 1, 0]); m.add(lathe([(0, -.10), (.08, -.10), (.09, -.06), (.09, .05), (.075, .05), (.06, .0), (0, .0)], 24, .006), 'graphite', p, R=look(d)); m.part('glow_feet', (0, 0, 0), parent='hollow'); m.add(face(.062, 20), 'glow_lamp', p + d * .012, R=look(d)); m.part('hollow'); tgt = np.array([*on(APEX + (u - APEX) * .30, deep(APEX))[0], z]); aim(m, f'spot_rib_{i + 1}{"s" if s > 0 else "p"}', p + d * .06, tgt, energy=5.5, range=14, angle=30, color='#ffc78c', shadow=0, fog=.5)
m.body()
A_ = np.linspace(0, tau, 65); port_edge = [(min(px(z) - .60, OC[0] - math.sqrt(max(0, 2.06 ** 2 - (z - ZC) ** 2)) if abs(z - ZC) < 2.06 else 9), z) for z in np.arange(0, L + .01, .14)]; wallrun(m, port_edge); wallrun(m, [(px(z) + .60, z) for z in np.arange(0, L + .01, .5)]); ground(m, -3.4, 2.2, -.05, L + .05)
m.mark('probe_a', (-5, 1.2, ZC), size=[31, 19, 23], intensity=1.0); m.mark('tree', TC + Y * .1); m.mark('life', (LV[0], LY - .07, LV[2]), radius=LR - .14); m.mark('lens', lc)
m.mark('use_plant', (-2.45, 0, ZC), (0, 90, 0), label='Plant it'); m.mark('hand_plant', (LV[0] + .60, LY + .055, ZC + .06), (-24, 90, 0)); m.mark('use_grove', (-2.35, 0, ZC), (0, 90, 0), label='Look closer'); aim(m, 'view_grove', np.array([-2.74, 1.50, ZC + .06]), (LV[0] + .10, 1.16, ZC - .02)); m.mark('hand_grove', (-3.08, 1.045, ZC - .18), (0, 90, 0)); aim(m, 'view_far', np.array([.75, 1.66, 5.2]), (-7.5, 1.6, 15))
P = lambda z, s: (*(edge(s, z) + [s * .02, 0, 0]), 'floor'); crawlways(m, [P(z, 1) for z in (4.2, 7.0, 10.4, 14.2, 17.8, 21.0, 24.4)]); crawlways(m, [(*on(PER * f, deep(PER * f) + .14)[0], RZ[3], 'wall') for f in (.22, .27, .32, .37, .42, .47)])
m.save()

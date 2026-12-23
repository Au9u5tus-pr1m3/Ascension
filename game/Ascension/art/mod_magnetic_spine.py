"""The magnetic spine: seven great copper coils arch over the path like the ribs of a whale. They hold the ship's field, and they breathe."""
from parts_spine import *
L = 16; m = Mod('magnetic_spine', L, 78); g = m.rng
def ss(a): a = np.clip(a, 0, 1); return a * a * (3 - 2 * a)
r = Route(m, [(.42 * math.sin(tau * z / L) * ss(z / 3.5) * ss((L - z) / 3.5), z) for z in np.linspace(0, L, 33)])
CY, RI, TH, WD, XO = .98, 1.42, .47, .56, .06; NC = 7; QC = np.linspace(1.52, r.L - 1.52, NC); LEAN = -7
def sill(s, q, ln, j):
    """A low rounded bench between two coil feet, with a cover, a vent and a rail."""
    F = Frame(m, r.at(q, s * (r.w / 2 + .055)), r.yaw(q) - 90 * s); F.add(prism([(.0, .28), (.0, .40), (.035, .50), (.11, .575), (.22, .60), (.95, .60), (.95, .28)], ln, .012, 3), ['graphite', 'dark', 'graphite', 'pale'][(j * 2 + (s > 0)) % 4], rot=(0, 90, 0)); F.panel(ln * .56, .10, (-ln * .14, .455, -.020), rot=(-17, 0, 0), mat='pale' if (j + (s > 0)) % 2 else 'graphite', c=.02, t=.014, amber=.6 if j % 2 else 0, br=.008); F.vent(ln * .20, .055, (ln * .32, .452, -.018), rot=(-17, 0, 0), n=3)
    F.add(rail([(-ln * .46, .600, -.09), (-ln * .46, .655, -.09), (ln * .46, .655, -.09), (ln * .46, .600, -.09)], .016, .016, .005, .03), 'steel'); F.add(prism([(-ln / 2 + .02, .60), (ln / 2 - .02, .60), (ln / 2 - .02, .635), (-ln / 2 + .02, .635)], .50, .008), 'dark', (0, 0, -.46))
shell(m, L); portal(m, 0, 1); portal(m, L, -1); r.floor('rib')
gap = list(zip([0] + [q + .47 for q in QC], [q - .47 for q in QC] + [r.L]))
for s in (-1, 1):
    for a, b in gap: r.skirt(s, a, b)
    for q in QC: r.keepout(s, q - .50, q + .50, .3, 3.4)
    for j, (a, b) in enumerate(gap[1:-1]): q = (a + b) / 2; sill(s, q, b - a - .02, j); G = Frame(m, r.at(q, s * (r.w / 2 + .06)), r.yaw(q) - 90 * s); BANKS[[0, 5, 4, 1, 3, 2, 0][(j + 3 * (s > 0)) % 7]](G, b - a - .12, .60, 1.56)
    for z in np.arange(0, r.L - .05, 1.0): m.add(plate(1.04, 4.4, .1, .06, .012), 'dark', r.at(z + .5, s * 2.80, 1.75), rot=(0, r.yaw(z + .5) - 90 * s, 0))
    for i in range(9): y, rr = g.uniform(.5, 3.4), g.choice([.025, .04, .06, .10]); m.add(tube(r.line(.2, r.L - .2, s * g.uniform(2.45, 2.65), y, .4), rr, 12, 0), g.choice(['dark', 'graphite', 'steel', 'brass', 'foil']))
r.lamps([(-1, gap[1][0] + .62), (1, gap[2][0] + .62), (-1, gap[4][0] + .62), (1, gap[6][0] + .62)])

def P(R, a): a = math.radians(a); return np.array([math.cos(a) * R, CY + math.sin(a) * R, 0])
def arc(R, a0, a1, n): return [P(R, a) for a in np.linspace(a0, a1, n)]
def tang(a): """x across the coil's width, y outwards, z along the winding"""; q = math.radians(a); t = np.array([-math.sin(q), math.cos(q), 0]); o = np.array([math.cos(q), math.sin(q), 0]); return np.column_stack([np.cross(o, t), o, t])
@lru_cache(None)
def girdle(hw, hh, w, t, rad=.06): return rail([(-hw, -hh, 0), (hw, -hh, 0), (hw, hh, 0), (-hw, hh, 0)], w, t, min(w, t) * .22, rad, 4, True)
@lru_cache(None)
def pack(a0, a1, w, h): p = rail(arc(RI + TH / 2, a0, a1, 72), w, h, .016, 0); return scale_uv(p, 9.0, 1.0)
A0, A1 = -34, 214; STR = (-3, 33, 70, 110, 147, 183); frames_ = []
@lru_cache(None)
def cheek(a0, a1, r0, r1, t, b): return prism(sector(r0, r1, a0, a1, 9), t, b, 2)
def wrap(sd, seed):
    """Creased foil round the foot of a coil."""
    k = 66; t = np.linspace(0, tau, k, endpoint=False); e = .40; hw, hh = WD / 2 + .040, TH / 2 + .045; prof = np.stack([np.sign(np.cos(t)) * np.abs(np.cos(t)) ** e * hw, np.sign(np.sin(t)) * np.abs(np.sin(t)) ** e * hh], 1); a = (A0 - 1, -11) if sd > 0 else (A1 + 1, 191); p = sweep(prof, arc(RI + TH / 2, *a, 34), cap=False); return foil(p, .026, 12., seed)

for i, q in enumerate(QC):
    F = Frame(m, r.at(q, XO), R=rotm(0, r.yaw(q), 0) @ rotm(LEAN, 0, 0)); frames_.append(F); nw = 5; pt = WD / nw
    for j in range(nw):
        F.add(pack(A0, A1, round(pt - .010, 4), round(TH + g.choice([0, .004, .008]), 4)), 'winding', (0, 0, (j + .5) * pt - WD / 2))
        if j: quiet(F.add(rail(arc(RI + TH / 2, A0, A1, 40), .012, TH - .03, .002, 0), 'dark', (0, 0, j * pt - WD / 2)))
    for sz in (-1,):
        for j in range(7): rr = RI + .045 + (j + .5) * (TH - .09) / 7; quiet(F.add(scale_uv(rail(arc(rr, A0 + 1, A1 - 1, 72), .016, (TH - .09) / 7 - (.004 if j % 3 else .010), .0035, 0), 9.0, 1.0), 'winding' if j != 5 or sz > 0 else 'dark', (0, 0, sz * (WD / 2 + .004))))
    # back iron: a heavy ribbed arch outside the copper
    F.add(rail(arc(RI + TH + .15, -30, 210, 48), .60, .20, .024, 0), 'graphite'); F.add(rail(arc(RI + TH + .03, -30, 210, 48), .66, .05, .012, 0), 'gun')
    for a in np.arange(-24, 206, 11.5): F.add(rbox(.66, .17, .05, .009, 1), 'dark', P(RI + TH + .17, a), R=tang(a))
    # side frames, cut in lengths, some with pale covers
    for sz in (1,):
        for c, (a0, a1) in enumerate(zip(STR[:-1], STR[1:])):
            F.add(cheek(a0 + 3.6, a1 - 3.6, RI + .035, RI + TH + .16, .060, .010), 'graphite', (0, CY, sz * (WD / 2 + .038)))
            if (c + i + (sz > 0)) % 2 == 0: F.add(cheek(a0 + 7, a1 - 7, RI + .13, RI + TH + .02, .022, .007), 'pale', (0, CY, sz * (WD / 2 + .074))); F.bolts([P(RI + .31, a) + [0, 0, sz * (WD / 2 + .085)] for a in (a0 + 9.5, (a0 + a1) / 2, a1 - 9.5)], (0, 0, sz), .013, .009)
            else: F.bolts([P(RI + .31, a) + [0, 0, sz * (WD / 2 + .068)] for a in (a0 + 7, a1 - 7)], (0, 0, sz), .016, .011)
            if (c + i) % 3 == 0: am = (a0 + a1) / 2 + 6; F.add(rbox(.10, .022, .003, .001, 1), 'amber', P(RI + .20, am) + [0, 0, sz * (WD / 2 + (.0865 if (c + i + (sz > 0)) % 2 == 0 else .0695))], rot=(0, 0, am))
    # straps with bolted ears
    for a in STR:
        F.add(rail(arc(RI + TH / 2, a - 3.5, a + 3.5, 6), WD + .085, TH + .070, .020, 0), 'gun' if (i + int(a)) % 3 else 'graphite'); F.add(rail(arc(RI + TH / 2, a - 2.0, a + 2.0, 4), WD + .115, TH - .10, .012, 0), 'graphite'); T = tang(a)
        for sz in (-1, 1):
            c = P(RI + TH - .02, a) + [0, 0, sz * (WD / 2 + .085)]; F.add(prism([(-.115, -.10), (-.08, -.15), (.08, -.15), (.115, -.10), (.115, .12), (.06, .20), (-.06, .20), (-.115, .12)], .080, .014, 3), 'pale' if (i + STR.index(a)) % 2 else 'graphite', c, R=np.column_stack([T[:, 2], T[:, 1], np.array([0, 0, 1.]) * np.sign(np.linalg.det(np.column_stack([T[:, 2], T[:, 1], [0, 0, 1.]])))]))
            F.socks([c + T[:, 1] * o + [0, 0, sz * .040] for o in (-.075, .095)], (0, 0, sz), .024); e = P(RI + .055, a) + [0, 0, sz * (WD / 2 + .070)]; F.add(rail(arc(RI + .055, a - 3.1, a + 3.1, 4), .055, .085, .010, 0), 'steel', (0, 0, sz * (WD / 2 + .045))); F.socks([e], (0, 0, sz), .018)
        F.socks([P(RI - .0375, a) + [0, 0, z] for z in (-.20, .20)], -T[:, 1], .013)
    # feet: foil, hose clamps, a cast shoe, cooling pipes
    for sd in (1, -1):
        quiet(F.add(wrap(sd, i * 3.1 + sd), 'foil'))
        for a in ((-15, -26) if sd > 0 else (195, 206)):
            T = tang(a); c = P(RI + TH / 2, a); quiet(F.add(girdle(WD / 2 + .052, TH / 2 + .058, .030, .007), 'steel', c, R=T)); e = c + T @ np.array([(-.20 if a % 2 else .12), -(TH / 2 + .066), 0]); F.add(prism(octo(.085, .038, .008), .030, .005), 'steel', e, R=T @ rotm(90, 0, 0)); F.add(lathe([(0, -.036), (.0105, -.036), (.0105, .036), (0, .036)], 12, .001), 'brass', e - T[:, 1] * .014, R=look(T[:, 0]))
        F.add(girdle(WD / 2 + .020, TH / 2 + .022, .026, .024), 'brass', P(RI + TH / 2, -10.2 if sd > 0 else 190.2), R=tang(-10.2 if sd > 0 else 190.2))
        G = Frame(m, r.at(q, 0), r.yaw(q)); kx = sd * (.725 + .04); bz = lambda poly, ln, mt, b=.016, z=0: G.add(prism([(kx + sd * x, y) for x, y in poly], ln, b, 3), mt, (0, 0, z))
        bz([(.0, -.08), (.0, .12), (.05, .17), (1.35, .17), (1.35, -.08)], .92, 'graphite'); bz([(.02, .10), (.02, .27), (.085, .37), (.235, .37), (.30, .26), (.30, .10)], .60, 'graphite'); bz([(1.06, .1), (1.06, .74), (1.18, .98), (1.60, .98), (1.60, .1)], .80, 'dark', .02)
        for z in (-.385, .385): bz([(.015, .08), (.015, .33), (.07, .43), (.27, .47), (.40, .40), (.40, .08)], .135, 'pale' if (i + (z > 0)) % 2 else 'graphite', .014, z); G.socks([(kx + sd * .013, .21, z)], (-sd, 0, 0), .017)
        G.panel(.44, .13, (kx + sd * .019, .205, 0), rot=(0, -90 * sd, 0), mat='pale', c=.025, amber=.55 if (i + (sd > 0)) % 2 else 0, t=.014)
        z = .30 * (1 if i % 2 else -1); m.pipe(G.ps([(kx + sd * .36, .15, z * 1.7), (kx + sd * .36, .52, z * 1.7), (kx + sd * .50, .66, z * 1.55), (kx + sd * .52, .98, z * 1.45)]), .019, 'brass', clamps=2); m.pipe(G.ps([(kx + sd * .44, .15, z * 1.95), (kx + sd * .44, .60, z * 1.95), (kx + sd * .60, .80, z * 1.8), (kx + sd * .60, 1.35, z * 1.55)]), .014, 'copper', clamps=2)

# ---------------------------------------------------------------- tie-rods between the coils: they give a little as the field swells
n = 0
for i in range(NC - 1):
    Fa, Fb = frames_[i], frames_[i + 1]
    for a, rr in ((9, RI + TH + .02), (171, RI + TH + .02)):
        p0, p1 = Fa.p(P(rr, a) + [0, 0, WD / 2 + .08]), Fb.p(P(rr, a) - [0, 0, WD / 2 + .08]); d = unit(p1 - p0); ln = np.linalg.norm(p1 - p0); R = look(d); live = True
        for e, sg in ((p0, 1), (p1, -1)): m.add(lathe([(0, 0), (.062, 0), (.062, .022), (.045, .032), (.045, .060), (0, .060)], 26, .004), 'gun', e - d * sg * .02, R=look(d * sg))
        if live: n += 1; nm = f'mv_rod_{n:02d}'; pt = Part(p0, (0, 0, 0)); pt.R = R; m.parts[nm] = pt; m.cur = nm
        m.add(lathe([(0, .01), (.0175, .01), (.0175, ln - .01), (0, ln - .01)], 18, .001), 'steel', p0, R=R)
        for e in (.115, ln - .125): m.add(_hex_ := lathe([(0, 0), (.040, 0), (.040, .036), (.034, .042), (0, .042)], 6, .003), 'brass', p0 + d * e, R=R)
        m.add(lathe([(.018, 0), (.027, .003), (.027, .05), (.018, .053)], 20, .002), 'gun', p0 + d * (ln * .5 - .025), R=R); m.body()
        for e, sg in ((p0, 1), (p1, -1)):
            if live: nm2 = f'mv_spring_{n:02d}{"a" if sg > 0 else "b"}'; pt = Part(e + d * sg * .040, (0, 0, 0)); pt.R = look(d * sg); m.parts[nm2] = pt; m.cur = nm2
            m.add(coil(.033, .0062, 4.6, .0155, 7, 16), 'rubber' if False else 'steel', e + d * sg * .040, R=look(d * sg)); m.body()

# ---------------------------------------------------------------- roof between the coils: a keel with pale covers and slung cable
for a, b in gap[1:-1]:
    q = (a + b) / 2; ln = b - a - .10; F = Frame(m, r.at(q, XO), r.yaw(q)); F.add(prism([(-.30, 2.72), (-.19, 2.60), (.19, 2.60), (.30, 2.72), (.30, 3.02), (-.30, 3.02)], ln, .018, 3), 'graphite', (0, 0, .28)); F.panel(.30, ln * .78, (0, 2.60, .28), rot=(90, 0, 0), mat='pale', c=.05, amber=.12)
    for x in (-.50, -.43, .46): F.add(tube([(x, 2.86, .28 - ln / 2 - .25), (x, 2.86, .28 + ln / 2 + .25)], .020, 10, 0), 'brass' if x < 0 else 'copper')
    F.add(tube(hang((-.62, 2.70, -.5), (-.15, 2.78, 1.0), .16), .012, 8, 0), 'rubber'); F.add(tube(hang((.66, 2.62, -.5), (.60, 2.66, 1.05), .12), .016, 8, 0), 'rubber')
for i in range(8): m.add(tube(r.line(.2, r.L - .2, g.uniform(-1.3, 1.3), g.uniform(3.25, 3.9), .4), g.choice([.04, .07, .12]), 12, 0), g.choice(['dark', 'graphite', 'foil']))
for q in np.arange(.5, r.L, 1.0): m.add(plate(5.2, 1.04, .08, .05, .012), 'dark', r.at(q, 0, 4.0), rot=(90, r.yaw(q), 0))
from parts_shell import coffer; coffer(m, r, 0, r.L, 3.96, 5.2)

# ---------------------------------------------------------------- inspection heads that ride round two of the coils
for h, (ci, a) in enumerate(((2, 24.), (4, 150.)), 1):
    F = frames_[ci]
    for z in (-.10, .10): F.add(rail(arc(RI - .034, -8, 188, 56), .014, .020, .003, 0), 'steel', (0, 0, z))
    for b in np.arange(-6, 190, 9.7): F.add(rbox(.25, .012, .018, .003, 1), 'gun', P(RI - .019, b), R=tang(b))
    F.part(f'mv_head_{h}', (0, CY, 0)); T = tang(a); c = P(RI - .082, a); B = Frame(m, F.p(c), R=F.R @ T @ rotm(90, 0, 0)); F.m.cur = f'mv_head_{h}'   # its z looks into the path
    B.add(prism(octo(.27, .22, .035), .055, .013, 3), 'pale', (0, 0, .010)); B.add(prism(octo(.18, .14, .03), .030, .008), 'graphite', (0, 0, .045)); B.socks([(x, y, .0375) for x in (-.112, .112) for y in (-.075, .075)], r=.010)
    for x in (-.10, .10): [B.add(lathe([(0, -.011), (.021, -.011), (.021, .011), (0, .011)], 18, .003), 'steel', (x, y, -.022), rot=(0, 0, 90)) for y in (-.075, .075)]
    B.add(lathe([(0, 0), (.036, 0), (.036, .018), (.028, .026), (.018, .026), (.018, .014), (0, .014)], 28, .003), 'brass', (-.035, .0, .058), rot=(90, 0, 0)); B.add(rbox(.035, .10, .012, .003), 'gun', (.055, 0, .064)); B.add(tube([(.0, -.10, .02), (.0, -.17, .025), (.02, -.26, -.005)], .009, 8, .05), 'rubber')
    for sg in (-1, 1): B.add(prism([(-.05, 0), (.05, 0), (.035, .055), (-.035, .055)], .10, .008), 'gun', (0, sg * .108, -.005), rot=(0, 0, 0 if sg > 0 else 180))
    F.part(f'glow_head_{h}', P(RI - .10, a), parent=f'mv_head_{h}'); B.add(rbox(.013, .07, .003, .001, 1), 'glow_amber', (.055, 0, .0715)); B.add(lathe([(0, 0), (.014, 0), (.014, .003), (0, .003)], 18, 0), 'glow_lamp', (-.035, 0, .073), rot=(90, 0, 0)); F.body(); m.mark(f'head_{h}', F.p((0, CY, 0)), euler(F.R), a=a)

# ---------------------------------------------------------------- lights and markers
def lit(n, q, x, y, tq, tx, ty, **k):
    a, b = r.at(q, x, y), r.at(tq, tx, ty); d = unit(b - a); m.add(prism(octo(.17, .10, .022), .10, .010), 'graphite', a - d * .055, R=look(d) @ rotm(90, 0, 0)); m.part('glow_' + n, a); m.add(rbox(.11, .004, .045, .001, 1), 'glow_lamp', a - d * .002, R=look(d)); m.body(); aim(m, n, a + d * .02, b, **k)
g0 = [(a + b) / 2 for a, b in gap]
lit('spot_a', g0[1], -.42, 2.60, QC[1] + .1, 1.35, 1.15, energy=5.0, range=5, angle=48, color='#ffdcb2'); lit('spot_b', g0[3], .42, 2.60, QC[3] + .1, -1.30, 1.15, energy=5.0, range=5, angle=48, color='#ffdcb2'); lit('spot_c', g0[5], -.42, 2.60, QC[5] + .1, 1.35, 1.1, energy=5.0, range=5, angle=48, color='#ffd4a4')
m.mark('probe_a', r.at(r.L / 2, 0, 1.6), size=[8, 7, 16.5]); m.mark('use_coil', r.at(QC[2], .2), (0, r.yaw(QC[2]) - 90, 0)); m.mark('hand_coil', r.at(QC[2], 1.12, 1.15), (0, r.yaw(QC[2]) - 90, 0)); m.mark('view_coil', r.at(QC[2] - .9, -.40, 1.6), (4, r.yaw(QC[2]) - 122, 0))
for i, q in enumerate((QC[1], QC[5])): m.mark(f'snd_{i + 1}', r.at(q, .6, 1.6), cue='hum_coil', db=0, range=14)
for k, i in enumerate((1, 4)): F = frames_[i]; T = [(P(RI - .02, a) + [0, 0, .22], -tang(a)[:, 1]) for a in np.linspace(-4, 184, 9)]; ways(m, f'c{k + 1}', [F.p(p) for p, _ in T], 'wall', np.array([F.d(u) for _, u in T]))
[m.mark(f'fx_steam_{i + 1}', frames_[k].p(P(RI + TH / 2, a)), kind='steam') for i, (k, a) in enumerate(((1, -20), (3, 200), (5, -20)))]; ways(m, 'a', [r.at(q, .86, .36) for a, b in gap for q in (a + .1, b - .1)]); m.mark('weld_a', frames_[4].p(P(RI + .2, 52) - [0, 0, .3])); m.mark('perch_a', r.at(g0[4], -1.2, 1.06))
finish(m)

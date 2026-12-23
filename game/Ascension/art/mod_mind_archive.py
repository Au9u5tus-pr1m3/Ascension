"""The mind archive: a curved canyon of thousands of dark cartridges, each one a mind at rest, and the two pickers that tend them."""
from parts_spine import *
L = 22; m = Mod('mind_archive', L, 21); g = m.rng
def ss(a): a = np.clip(a, 0, 1); return a * a * (3 - 2 * a)
r = Route(m, [(-1.2 * math.sin(tau * z / L) * ss(z / 4.5) * ss((L - z) / 4.5), z) for z in np.linspace(0, L, 45)])
r.floor('rib'); r.skirt(1); r.skirt(-1); shell(m, L); portal(m, 0, 1); portal(m, L, -1)
r.lamps([(-1, 1.7), (1, 5.4), (-1, 8.6), (1, 12.6), (-1, 17.6)])

OFF, NB = .725 + .15, 22; qe = np.linspace(.30, r.L - .30, NB + 1); LV = [.42, 1.135, 1.85, 2.565, 3.28]; MH, ROWS = .64, 14; PT = MH / ROWS; SH = [.385] + [y - .0375 for y in LV[1:]] + [3.9575]
ZONE = {1: (1, 5), -1: (12, 16)}; BACK = .44; RAILOFF = .97
def inzone(s, k): return ZONE[s][0] <= k < ZONE[s][1]
def frame_at(s, a, b):
    """A frame facing the path, standing on the chord from a to b."""
    d = unit((b - a) * [1, 0, 1]) * s; z = np.cross(d, Y); return Frame(m, (a + b) / 2, R=np.column_stack([d, Y, z])), np.linalg.norm(b - a)
def ribbed(hw, fl, lo=.33, hi=4.06, jog=0):
    """Outline of an upright that widens where the shelves meet it."""
    a = [(hw, lo)]
    for y in SH[1:]: a += [(hw, y - .13), (fl, y - .085), (fl, y + .06), (hw, y + .105)] if y < hi - .15 else [(hw, y - .13), (fl, y - .085), (fl, hi)]
    return a + [(-x + (jog if .9 < y < 2.2 else 0), y) for x, y in a[::-1]]
stud = lathe([(.0085, 0), (.0085, .004), (.0066, .0062), (0, .0062)], 10, 0)
def shelf(w): h = .027; e = .052; return [(-w / 2, -e), (-w / 2 + .085, -e), (-w / 2 + .125, -h), (w / 2 - .125, -h), (w / 2 - .085, -e), (w / 2, -e), (w / 2, e), (w / 2 - .06, e), (w / 2 - .10, h), (-w / 2 + .10, h), (-w / 2 + .06, e), (-w / 2, e)]

PIP = lathe([(.0019, 0), (.0019, .0006), (0, .0011)], 7, 0)
trays, count, FR = {}, 0, {}
PICKS = {1: [(1, 1, 9, 1), (2, 1, 3, 1), (2, 2, 5, -1), (3, 1, 6, 1), (4, 2, 3, -1), (3, 0, 11, 1)], -1: [(12, 1, 8, -1), (13, 2, 4, 1), (13, 0, 10, -1), (14, 1, 5, 1), (15, 2, 3, 1), (15, 1, 11, -1)]}
for s in (1, -1):
    for k in range(NB):
        off = OFF + (BACK if inzone(s, k) else 0); F, w = frame_at(s, r.at(qe[k], s * off), r.at(qe[k + 1], s * off)); FR[s, k] = F, w; cw = round((w - .095) / 2 - .008, 3)
        F.add(rbox(round(w, 2) + .06, 3.72, .03, .002, 1), 'black', (0, 2.2, -.125)); mt = 'gun' if g.random() < .12 else 'graphite'
        for y in SH:
            F.add(prism(shelf(round(w - .03, 2)), .10, .005, 1), mt, (0, y, -.028)); [F.add(stud, 'steel', (c * (w / 2 - .07), y, .022), rot=(90, 0, 0)) for c in (-1, 1)]
            if g.random() < .16: F.add(flat([(-.022, -.011), (.022, -.011), (.022, .011), (-.022, .011)], .003), 'amber', (g.choice([-1, 1]) * w * g.uniform(.12, .3), y, .0225))
        for iv, lv in enumerate(LV):
            for j in range(ROWS):
                for c in (-1, 1):
                    y = lv + (j + .5) * PT; x = c * (cw / 2 + .008); u = g.random(); zz = g.normal(0, .0016)
                    if (k, iv, j, c) in PICKS[s]: trays[s, k, iv, j, c] = F.p((x, y, 0)); count += 1; continue
                    if u < .010: continue
                    if u < .034: zz += g.uniform(.008, .034)
                    q = g.random(); F.add(slab(cw, .0325, .09, .0032, u < .034), 'dark' if q < .66 else 'graphite', (x, y, zz), rnd=q); count += 1; lx = x + c * (cw / 2 - .040)
                    F.add(slab(.050, .0245, .024, .0035), 'pale', (lx, y, zz + .0215), wear=.8); F.add(dot(.010, .010), 'black', (lx + .010, y, zz + .0219))
                    if iv < 3: F.add(slab(.013, .013, .010, .002), 'steel', (lx - .012, y, zz + .027))
                    if u > .80 and iv < 4: m.part('glow_pips'); p = PIP.moved(F.p((x - c * (cw / 2 - .018), y, zz + .0002)), F.R @ rotm(90, 0, 0)); p.U[:] = (0, qe[k] + g.uniform(0, .5)); m.add(p, 'glow_archive', rnd=g.random()); m.body()
    # uprights, with a heavier pale one every few bays
    for k in range(NB + 1):
        zn = inzone(s, k) and inzone(s, k - 1); edge = (inzone(s, k) or inzone(s, k - 1)) and not zn; off = OFF + (BACK if zn else 0); F = Frame(m, r.at(qe[k], s * off), r.yaw(qe[k]) - 90 * s)
        if edge:   # where the rack steps back for a picker
            F.add(prism(ribbed(.075, .10), .20, .012, 3), 'pale', (0, 0, -.03)); F.add(rbox(.12, 3.72, BACK + .1, .012), 'graphite', (0, 2.2, -.13 - BACK / 2)); F.pipe([(.0, .4, .095), (.0, 1.5, .095), (.03, 1.6, .095), (.03, 2.6, .095), (0, 2.7, .095), (0, 3.9, .095)], .011, 'brass', bend=.05, clamps=5)
            F.panel(.11, .42, (0, .72, .07), mat='graphite', c=.02); F.panel(.12, .34, (0, 2.06, .07), mat='pale', c=.025, amber=.4); F.socks([(0, y, .07) for y in SH[1:5]], r=.013); continue
        if k % 4 == (3 if s > 0 else 2) and not zn:
            F.add(prism(ribbed(.082, .115), .17, .012, 3), 'pale', (0, 0, -.01)); F.add(rbox(.05, 3.5, .06, .008), 'dark', (0, 2.2, .075)); [F.add(tube([(x, .40, .108), (x, 1.02, .108), (x * 2.6, 1.12, .108), (x * 2.6, 1.68, .108), (x, 1.78, .108), (x, 3.95, .108)], .0095, 12, .05), 'brass') for x in (-.013, .013)]
            for y in (.7, 1.40, 2.3, 3.1): F.add(rbox(.10, .036, .034, .007), 'gun', (0, y, .105)); F.bolts([(-.038, y, .122), (.038, y, .122)], r=.007, h=.005)
            F.add(prism(octo(.17, .34, .045), .05, .012, 3), 'pale', (0, 2.72, .125)); F.socks([(0, 2.60, .15), (0, 2.84, .15)], r=.012); F.add(stripe(.17, .034, .9), 'amber', (0, 2.72, .1515))
        else:
            F.add(prism(ribbed(.040, .074), .13, .007, 1), 'graphite' if g.random() < .8 else 'dark', (0, 0, -.018)); F.socks([(0, y, .047) for y in SH[1:5]], r=.0105)
            if g.random() < .45: y = LV[g.integers(1, 4)] + .3; F.add(prism(octo(.085, .30, .022), .03, .007), g.choice(['pale', 'graphite']), (0, y, .058)); F.bolts([(0, y - .12, .073), (0, y + .12, .073)], r=.008)

# ---------------------------------------------------------------- pickers
def picker(tag, s):
    k0, k1 = ZONE[s]; q0, q1 = qe[k0] + .05, qe[k1] - .05
    for y, h, w in ((.315, .10, .06), (4.075, .12, .07)): m.add(rail(r.line(q0, q1, s * RAILOFF, y, .2), w, h, .010, 0), 'steel'); m.add(rail(r.line(q0, q1, s * RAILOFF, y + (-.08 if y < 1 else .10), .2), .16, .07, .012, 0), 'graphite')
    m.add(rail(r.line(q0, q1, s * (RAILOFF + .16), .26, .2), .56, .04, .008, 0), 'dark'); m.add(rail(r.line(q0, q1, s * (RAILOFF + .115), .325, .2), .016, .03, .003, 0), 'copper')
    qq = np.linspace(q0 + .30, q1 - .30, 22); m.mark('rail_' + tag, r.at(qq[0], s * RAILOFF), pts=[[round(float(v), 4) for v in (q, *r.at(q, s * RAILOFF)[[0, 2]], r.yaw(q) - 90 * s)] for q in qq])
    qm = (q0 + q1) / 2; F = Frame(m, r.at(qm, s * RAILOFF), r.yaw(qm) - 90 * s); M = f'mv_{tag}_mast'; F.part(M)
    # mast: a jogged pale plate, a dark channel with guide rails and a lifting chain, and a steel back strip
    F.add(prism([(-.058, .43), (-.058, 3.93), (-.146, 3.93), (-.146, 2.44), (-.184, 2.37), (-.184, 1.66), (-.146, 1.59), (-.146, 1.00), (-.20, .90), (-.20, .43)], .15, .011, 3), 'pale', (0, 0, .015)); F.add(rbox(.20, 3.52, .035, .006), 'dark', (.035, 2.18, -.055))
    for x in (-.040, .088): F.add(rbox(.020, 3.46, .040, .004), 'steel', (x, 2.18, -.018))
    chain(F, .024, .50, 3.86, -.016); F.add(rbox(.046, 3.52, .105, .009), 'graphite', (.134, 2.18, -.010)); F.add(rbox(.012, 3.40, .012, .003), 'brass', (.134, 2.18, .046)); F.add(stripe(.074, .036, .6), 'amber', (-.121, 2.02, .0915))
    F.socks([(-.103, y, .09) for y in (.58, 1.25, 2.62, 3.2, 3.8)], r=.012); F.panel(.085, .46, (-.147, .68, .09), mat='graphite', c=.018); F.bolts([(.134, y, .043) for y in np.arange(.55, 3.9, .42)], r=.008)
    for y, sg in ((.40, 1), (3.99, -1)):
        F.add(prism([(-.30, -.07), (.28, -.07), (.28, .02), (.20, .10), (-.22, .10), (-.30, .02)], .15, .014, 3), 'graphite', (0, y, -.0), rot=(0, 0, 0 if sg > 0 else 180))
        for x in (-.21, .19): F.add(lathe([(0, -.03), (.052, -.03), (.052, -.012), (.043, -.006), (.043, .006), (.052, .012), (.052, .03), (0, .03)], 26, .003), 'steel', (x * sg, y - .055 * sg, .075), rot=(90, 0, 0)); F.socks([(x * sg, y - .055 * sg, .104)], r=.010)
    F.add(lathe([(0, 0), (.062, 0), (.062, .10), (.056, .11), (.056, .24), (.045, .26), (0, .26)], 30, .006), 'gun', (-.262, .52, .0)); F.add(band(.0645, .008, .022, 30, .003), 'brass', (-.262, .58, .0)); [F.add(band(.0605, .010, .008, 30, .002), 'graphite', (-.262, .645 + i * .018, .0)) for i in range(6)]
    F.add(tube([(-.262, .77, .0), (-.262, .90, .0), (-.17, 1.02, -.03), (-.17, 1.5, -.05)], .011, 9, .07), 'rubber'); F.add(tube([(.20, .46, -.03), (.215, 1.2, -.05), (.20, 1.9, -.05), (.17, 2.1, -.05)], .009, 8, .2), 'rubber')
    # carriage
    yc = 1.52; C = f'mv_{tag}_carr'; F.part(C, (0, yc, 0), parent=M)
    F.add(prism([(-.205, -.155), (-.16, -.20), (.10, -.20), (.155, -.145), (.155, .10), (.10, .165), (-.12, .165), (-.205, .09)], .135, .016, 3), 'pale', (0, yc, .150)); F.add(prism(octo(.30, .30, .03), .05, .010), 'graphite', (.01, yc - .01, .065)); F.add(prism(octo(.075, .30, .02), .085, .013, 3), 'pale', (-.045, yc + .30, .135)); F.add(rbox(.045, .16, .05, .006), 'gun', (.03, yc + .235, .11))
    F.panel(.19, .23, (-.062, yc - .02, .2175), mat='pale', c=.03, t=.014, br=.010); F.add(lathe([(0, 0), (.026, 0), (.026, .010), (.018, .014), (0, .014)], 24, .002), 'brass', (.098, yc + .055, .2175), rot=(90, 0, 0)); F.add(rbox(.030, .10, .010, .003), 'graphite', (.098, yc - .075, .2195)); F.add(flat([(-.009, -.03), (.009, -.03), (.009, .03), (-.009, .03)], .002), 'amber', (.098, yc - .075, .2255))
    for x in (-.040, .088):
        for y in (-.13, .12): F.add(lathe([(0, -.012), (.022, -.012), (.022, .012), (0, .012)], 18, .003), 'steel', (x, yc + y, .022), rot=(90, 0, 0))
    F.add(prism([(.13, -.16), (.23, -.085), (.66, -.075), (.66, -.050), (.13, -.050)], .05, .008), 'graphite', (0, yc, .02)); F.add(prism([(.13, -.16), (.23, -.085), (.66, -.075), (.66, -.050), (.13, -.050)], .03, .006), 'graphite', (0, yc, -.19)); F.add(rbox(.455, .012, .29, .003), 'steel', (.43, yc - .042, -.105))
    for x in (.207, .653): F.add(rbox(.018, .040, .32, .005), 'steel', (x, yc - .022, -.10)); F.add(rbox(.024, .022, .34, .004), 'pale', (x, yc + .006, -.09))
    F.add(rail([(.655, yc - .05, .075), (.695, yc - .05, .03), (.695, yc + .17, .03), (.655, yc + .17, -.02), (.43, yc + .17, -.02)], .020, .030, .005, .03), 'pale'); F.add(prism(octo(.22, .060, .014), .075, .008), 'graphite', (.43, yc + .150, -.055)); F.add(rail([(.10, yc + .13, .05), (.22, yc + .165, .0), (.36, yc + .165, -.03)], .022, .03, .005, .05), 'gun'); F.add(rbox(.17, .008, .012, .002), 'black', (.43, yc + .1195, -.055))
    G = f'glow_{tag}_read'; F.part(G, (.43, yc + .117, -.055), parent=C); F.add(rbox(.16, .004, .007, .001, 1), 'glow_archive', (.43, yc + .116, -.055)); F.mark(f'read_{tag}', (.43, yc + .10, -.055), (-90, 0, 0))
    # grab: a sliding block with two steel fingers
    F.part(f'mv_{tag}_grab', (.43, yc, 0), parent=C); F.add(prism(octo(.13, .052, .012), .085, .008), 'pale', (.43, yc + .012, .010)); F.add(rbox(.075, .060, .035, .006), 'gun', (.43, yc + .008, -.045)); F.socks([(.395, yc + .012, .0525), (.465, yc + .012, .0525)], r=.008); F.add(rbox(.18, .012, .03, .003), 'steel', (.43, yc - .018, .01)); [F.add(lathe([(0, 0), (.006, 0), (.006, .12), (0, .12)], 12, .001), 'steel', (x, yc + .012, .05), rot=(90, 0, 0)) for x in (.385, .475)]
    for i, d in ((1, 1), (2, -1)): F.part(f'mv_{tag}_jaw{i}', (.43, yc + d * .020, -.03), parent=f'mv_{tag}_grab'); F.add(prism([(-.017, .0), (.017, .0), (.017, -.075), (.024, -.09), (.024, -.125), (-.024, -.125), (-.024, -.09), (-.017, -.075)], .009, .0025), 'steel', (.43, yc + d * .0195, -.045), rot=(90, 0, 0))
    m.body()
    # trays it knows
    i = 0
    for (s2, k, iv, j, c), T in sorted(trays.items(), key=lambda t: t[0][1:]):
        if s2 != s: continue
        i += 1; B, w = FR[s, k]; cw = round((w - .095) / 2 - .008, 3); H = Frame(m, T, R=B.R); H.part(f'mv_{tag}_tray{i}'); H.add(rbox(cw, .030, .36, .003, 1), 'dark', (0, 0, -.18)); H.add(slab(.05, .0245, .03, .0035), 'pale', (0, 0, .024)); H.add(rbox(.030, .010, .008, .002, 1), 'black', (0, 0, .0215)); H.add(rbox(cw - .03, .004, .05, .001, 1), 'steel', (0, .0155, -.05)); [H.add(rbox(.006, .0015, .16, .0004, 1), 'brass', (x, .0156, -.20)) for x in np.linspace(-cw * .4, cw * .4, 14)]
        H.part(f'glow_{tag}_tray{i}', parent=f'mv_{tag}_tray{i}'); H.add(rbox(cw - .05, .0022, .005, .0006, 1), 'glow_archive', (0, .0168, -.088)); m.body()
        qs = min(np.linspace(q0, q1, 600), key=lambda q: np.linalg.norm((r.at(q, s * (OFF + BACK)) - T)[[0, 2]])); qs = float(np.clip(qs - s * .43, q0 + .30, q1 - .30)); m.mark(f'pick_{tag}{i}', r.at(qs, s * RAILOFF), (0, r.yaw(qs) - 90 * s, 0), q=round(qs, 4), y=round(float(T[1]), 4))
    m.mark(f'perch_{tag}', r.at(qm + 1.4, s * (RAILOFF - .12), .36), (0, r.yaw(qm) - 90 * s, 0)); m.mark(f'snd_{tag}', r.at(qm, s * RAILOFF, 1.4), cue='hum_archive', db=-3, range=14)
picker('a', 1); picker('b', -1)

# ---------------------------------------------------------------- overhead: a spine of slung housings with cable bundles, crossed by beams
q = .5
while q < r.L - 1.0:
    e = min(q + g.uniform(1.3, 2.3), r.L - .35); mid = (q + e) / 2; ln = e - q - .05; F = Frame(m, r.at(mid, .10 * math.sin(q * 1.7)), r.yaw(mid)); y0 = 2.78 + g.uniform(-.05, .10); mt = g.choice(['graphite', 'dark', 'graphite', 'pale'])
    F.add(prism([(-.40, .14), (-.27, 0), (.27, 0), (.40, .14), (.40, .46), (.28, .60), (-.28, .60), (-.40, .46)], ln, .020, 3), mt, (0, y0, 0)); F.panel(.46, ln * .82, (0, y0, 0), rot=(90, 0, 0), mat='pale' if mt != 'pale' else 'graphite', c=.05, inset=.06, amber=.12 if g.random() < .5 else 0)
    for x in (-1, 1): F.panel(.24, .15, (x * .402, y0 + .30, -ln * .25), rot=(0, 90 * x, 0), mat='graphite', c=.025); F.add(rail([(x * .30, y0 + .55, 0), (x * .46, y0 + .75, 0), (x * .46, 4.9, 0)], .05, .035, .008, .06), 'gun')
    q = e
for x, y, rr, mt in ((-.56, 2.86, .022, 'brass'), (-.61, 2.86, .022, 'copper'), (-.66, 2.87, .018, 'brass'), (.57, 2.92, .035, 'steel'), (.66, 2.95, .045, 'dark'), (.60, 3.03, .02, 'brass'), (-.60, 3.05, .06, 'foil')): m.add(tube(r.line(.3, r.L - .3, x, y, .3), rr, 12, 0), mt)
for a in np.arange(1.2, r.L - .8, 1.35): F = Frame(m, r.at(a), r.yaw(a)); F.add(prism(octo(.20, .09, .02), .05, .008), 'pale', (-.61, 2.86, 0)); F.add(prism(octo(.22, .14, .03), .045, .008), 'graphite', (.62, 2.95, 0)); F.bolts([(-.68, 2.86, -.026), (-.54, 2.86, -.026)], (0, 0, -1), .009)
for a in np.arange(3.1, r.L - 1, 4.3):
    F = Frame(m, r.at(a), r.yaw(a)); F.add(rail([(-1.0, 3.10, 0), (-.72, 3.52, 0), (.72, 3.52, 0), (1.0, 3.10, 0)], .16, .20, .018, .06), 'graphite'); F.add(rail([(-.96, 3.02, 0), (-.69, 3.40, 0), (.69, 3.40, 0), (.96, 3.02, 0)], .06, .03, .008, .06), 'steel')
for s in (1, -1):
    m.add(rail(r.line(.3, r.L - .3, s * (OFF + .02), 4.14, .3), .22, .15, .02, 0), 'graphite'); [m.add(tube(r.line(.3, r.L - .3, s * (OFF + .1 + i * .13), 4.36 + .1 * (i % 2), .3), [.05, .08, .035][i], 12, 0), ['foil', 'dark', 'brass'][i]) for i in range(3)]
for i in range(9): a = g.uniform(.6, r.L - 3.2); m.add(tube(hang(r.at(a, g.uniform(-.7, .7), 3.45), r.at(a + g.uniform(1.4, 2.6), g.uniform(-.8, .8), 3.5), g.uniform(.12, .38)), g.choice([.009, .013]), 7, 0), 'rubber')

# ---------------------------------------------------------------- lights, markers
def lit(n, q, x, y, tq, tx, ty, **k):
    a, b = r.at(q, x, y), r.at(tq, tx, ty); d = unit(b - a); m.add(lathe([(0, 0), (.05, 0), (.06, .02), (.06, .10), (.045, .13), (0, .13)], 24, .006), 'graphite', a - d * .14, R=look(d)); m.add(band(.052, .010, .012, 24, .003), 'brass', a - d * .01, R=look(d)); m.part('glow_' + n, a); m.add(lathe([(0, 0), (.036, 0), (.036, .004), (0, .004)], 20, 0), 'glow_lamp', a - d * .012, R=look(d)); m.body(); aim(m, n, a, b, **k)
lit('spot_a', 1.7, -.62, 3.10, 3.3, 1.2, 1.55, energy=4.0, range=6.5, angle=46, color='#ffe2c2'); lit('spot_b', 12.4, .60, 3.10, 14.2, -1.2, 1.45, energy=4.6, range=6.5, angle=44, color='#ffe2c2'); lit('spot_c', 7.6, .45, 4.30, 8.6, -.80, .9, energy=3.4, range=6.5, angle=48, color='#ffd2a0'); lit('spot_d', 18.6, -.45, 4.30, 19.4, .80, .9, energy=3.0, range=6.5, angle=48, color='#ffd2a0')
m.mark('probe_a', r.at(5.5, 0, 1.9), size=[9, 7, 13]); m.mark('probe_b', r.at(r.L - 5.5, 0, 1.9), size=[9, 7, 13])
m.mark('use_archive', r.at(3.1, .1), (0, r.yaw(3.1) - 90, 0)); m.mark('hand_archive', r.at(3.1, .80, 1.25), (0, r.yaw(3.1) - 90, 0)); m.mark('view_archive', r.at(1.9, -.35, 1.62), (-3, r.yaw(1.9) - 138, 0))
[m.mark(f'fx_dust_{i + 1}', r.at(q, 0, 2.1), kind='dust') for i, q in enumerate((4, 11, 18))]; ways(m, 'a', [r.at(q, .70, .36) + [0, 0, 0] for q in np.arange(.8, r.L - .5, 2.2)], 'floor'); ways(m, 'b', [r.at(q, -.70, .36) for q in np.arange(1.6, r.L - .5, 2.4)], 'floor'); ways(m, 'c', [r.at(q, .1 * math.sin(q), 2.76) for q in np.arange(1.5, r.L - 1, 3)], 'ceiling', (0, -1, 0))
print('cartridges', count); finish(m)

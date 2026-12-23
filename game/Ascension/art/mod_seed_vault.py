"""The seed vault: rows of cold pale domes. Every so often one slides a drawer out by itself, looks at its seeds, and puts them back."""
from parts_port import *
L = 16; m = Mod('seed_vault', L, 41); r = Way(m, [(0, 0), (.42, 3.6), (.30, 8), (-.42, 12.2), (0, 16)]); g = m.rng
WZ = 12.95                                                  # the window, between two domes on the port side
r.floor(); r.keepout(-1, WZ - 1.5, WZ + 1.5, .5, 3.4)
VR, OFF = .86, 1.17                                         # dome radius, and how far its middle stands back from the path edge
STEP = 1.98; PORT = [1.15, 3.13, 5.11, 7.09, 9.07, 11.05, 14.85]; STAR = [1.0, 2.98, 4.96, 6.94, 8.92, 10.9, 12.88, 14.86]
DRAW = {(-1, 2): (1, 1.10), (1, 4): (2, .98), (-1, 5): (3, 1.10)}

# ---- the plinths: a stepped ledge of pale and dark blocks, lamp niches, cold lines running through
def plinth(side, q, wd, k):
    pr = [(.0, .02), (.0, .40), (.10, .555), (2.3, .555), (2.3, .02)]; r.housing(side, q, wd - .02, pr, ('graphite', 'pale', 'graphite')[k % 3], x=-.03, b=.016)
for sd, zs in ((-1, PORT), (1, STAR)):
    q = .02; k = 0
    while q < r.L - .3: w = min(g.uniform(.8, 1.25), r.L - q); w = r.L - q if r.L - q - w < .4 else w; plinth(sd, q + w / 2, w, k); q += w; k += 1

# ---- one dome. Shells are arcs with true gaps between them, over a dark core
SHELL = [[(.52, .0), (.66, .05), (.80, .24), (.855, .44)], [(.862, .456), (.875, .66), (.862, .86)], [(.855, .876), (.80, 1.12), (.655, 1.36), (.56, 1.44)], [(.545, 1.455), (.40, 1.56), (.30, 1.585)]]
def skin(pts, th=.028): a, b = pts[0], pts[-1]; return [(a[0] - th, a[1] + .003), *pts, (b[0] - th, b[1] - .003)]   # outside and turned-in edges only
def dome(at, yaw, deep=0, drawer=None, mat='pale'):
    R = rotm(0, yaw, 0); at = np.asarray(at, float); seg = 56 if not deep else 24; core = [(0, .0), (.48, .0), (.62, .06), (.76, .26), (.815, .5), (.82, .8), (.76, 1.1), (.61, 1.34), (.40, 1.5), (0, 1.54)]
    if not drawer: m.add(lathe(core, seg, 0), 'dark', at, R=R)
    else:
        m.add(lathe([(0, .0), (.48, .0), (.62, .06), (.76, .26), (.815, .45), (0, .45)], seg, 0), 'dark', at, R=R); m.add(lathe([(0, .868), (.82, .868), (.76, 1.1), (.61, 1.34), (.40, 1.5), (0, 1.54)], seg, 0), 'dark', at, R=R); m.add(lathe([(.82, .45), (.82, .87)], 48, 0, 248), 'dark', at, R=R @ rotm(0, 56, 0))
    for i, s in enumerate(SHELL):
        cuts = [(-34, 34)] if drawer and i == 1 else []; n = (4, 3, 3, 1)[i]; a0 = (20, 55, 0, 0)[i]
        if deep: m.add(lathe(s, seg, .008), mat, at, R=R); continue
        if cuts: arcs = [(34.5, 150), (150.6, 209.4), (210, 325.5)]
        elif n == 1: arcs = [(0, 360)]
        else: arcs = [(a0 + j * 360 / n + .45, a0 + (j + 1) * 360 / n - .45) for j in range(n)]
        for a, b in arcs: m.add(lathe(skin(s) if n > 1 else s, max(12, int(seg * (b - a) / 360)), .007, b - a), mat, at, R=R @ rotm(0, a, 0))
        for a, b in arcs if n > 1 else []:        # fasteners down each seam
            for e in (a + 3.2, b - 3.2):
                p, q_ = np.array(s[0]), np.array(s[-1])
                for t in (.16, .84): c = p + (q_ - p) * t; rr = np.interp(c[1], [x[1] for x in s], [x[0] for x in s]); d = rotm(0, e, 0) @ np.array([0, 0, 1.]); tl = np.gradient(np.array(s), axis=0)[int(t > .5) * (len(s) - 1)]; nn = unit([d[0] * tl[1], -tl[0], d[2] * tl[1]]); m.add(bolt(.0105, .006), 'steel', at + R @ (d * rr + [0, c[1], 0]), R=look(R @ nn))
    if deep: return
    m.add(band(.872, .02, .05, 72, .008), 'graphite', at + Y * 1.448, R=R, scale=(.65, 1, .65)); m.add(lathe([(.0, 1.57), (.29, 1.57), (.31, 1.59), (.31, 1.66), (.27, 1.69), (.20, 1.69), (.19, 1.73), (.10, 1.76), (0, 1.76)], 48, .008), 'steel', at, R=R)
    for i in range(10): a = i / 10 * tau; m.add(bolt(.013, .009), 'steel', at + [math.cos(a) * .285, 1.688, math.sin(a) * .285])
    m.pipe([at + Y * 1.72, at + Y * 2.05, at + R @ [0, 2.30, -.35], at + R @ [0, 2.30, -1.3]], .055, 'steel', .16, 1, sides=18)
    # amber dashes, a recessed lifting eye, a small cover with a latch
    for a, y, w, h in ((g.uniform(-50, 50), .52, .15, .02), (g.uniform(-20, 40), .515, .05, .02), (g.uniform(-30, 30), 1.0, .025, .10)):
        rr = np.interp(y, [.46, .66, .86, .876, 1.12], [.862, .875, .862, .855, .80]) + .002; ti = 14 if y > .9 else 0
        if not (drawer and y < .6 and abs(a) < 34): m.add(rbox(w, h, .004, .001, 1), 'amber', at + R @ rotm(0, a, 0) @ [0, y, rr], R=R @ rotm(0, a, 0) @ rotm(-ti, 0, 0))
    a = g.choice([-42, 38]) if not drawer else g.choice([-46, 46]); Q = R @ rotm(0, a, 0) @ rotm(-19, 0, 0); p = at + R @ rotm(0, a, 0) @ [0, 1.02, .826]; m.add(plate(.20, .15, .02, .03, .006), 'dark', p, R=Q); m.add(framed(oct_soft(.21, .16, .035), [(0, -.004), (.018, -.004), (.018, .016), (0, .016)], .004), mat, p, R=Q); m.add(handle(.12, .03, .009, .014), 'gun', p + Q @ [0, -.02, .004], R=Q); m.bolts([p + Q @ [x, .045, .012] for x in (-.06, .06)], Q @ Z, .009, .006)
    if not drawer:
        a = -a * .2; Q = R @ rotm(0, a, 0); p = at + Q @ [0, .66, .868]
        if g.random() < .7: m.panel(.34, .24, p, R=Q, t=.018, mat=mat, inset=.03, c=.05, br=.008); m.add(rbox(.12, .02, .02, .006), 'gun', p + Q @ [0, -.075, .03], R=Q)
        else: m.vent(.26, .16, p, R=Q)
    else: opening(at, R, *drawer)

def ampoule(at, R, part, n=6):
    pr = [(.0, 0), (.012, 0), (.0165, .004), (.0165, .078), (.013, .088), (.0058, .096), (.0052, .108), (.0075, .112), (.0075, .116), (0, .1175)]; m.add(lathe(pr, 11, 0), 'glass', at, R=R, part=part); m.add(lathe([(0, .108), (.0082, .108), (.0082, .121), (0, .121)], 10, .002), 'brass', at, R=R, part=part)
    for i in range(n): t = i / n; m.add(ball(1, 7, 5, .0062, .0078, .0055), 'amber', at + R @ [g.uniform(-.005, .005), .010 + t * .062 + g.uniform(-.003, .003), -.008 + (i % 2) * .009], R=rotm(*g.uniform(0, 360, 3)), part=part, wear=0)

def opening(at, R, num, y):
    """A mouth in the middle shell, with a lit steel lip, rails, and the drawer that lives in it."""
    y0, y1 = .455, .868; w = .93; put = lambda p: at + R @ np.asarray(p, float)
    for yy, h in ((y0, .035), (y1 - .015, .05)): m.add(loop_lathe([(.80, yy - h / 2), (.892, yy - h / 2), (.892, yy + h / 2), (.80, yy + h / 2)], 36, .009, 74), 'steel', at, R=R @ rotm(0, -37, 0))
    for s in (-1, 1): Q = R @ rotm(0, s * 35.2, 0); m.add(rbox(.05, y1 - y0 + .02, .10, .012), 'graphite', at + Q @ [0, (y0 + y1) / 2, .845], R=Q); m.bolts([at + Q @ [0, yy, .896] for yy in (y0 + .06, y1 - .06)], Q @ Z, .009, .006)
    m.add(rbox(1.3, .03, 1.25, .004, 1), 'dark', put((0, y0 + .012, .12)), R=R); m.add(rbox(1.0, .44, .03, .004, 1), 'black', put((0, .66, -.48)), R=R)
    for s in (-1, 1): m.add(rbox(.03, .05, 1.1, .006), 'steel', put((s * (w / 2 + .012), y0 + .10, .18)), R=R); m.add(rbox(.012, .4, 1.1, .004, 1), 'dark', put((s * (w / 2 + .05), .66, .18)), R=R)
    n = f'mv_drawer_{num}'; zf = .83; m.part(n, put((0, y0 + .10, zf))); D = .92; bx = y0 + .055
    m.add(plate(w, .27, .045, .03, .009, 3), 'pale', put((0, y0 + .165, zf + .012)), R=R); m.add(plate(w - .10, .15, .012, .03, .005), 'steel', put((0, y0 + .165, zf + .036)), R=R); m.add(handle(.24, .055, .012, .02), 'steel', put((0, y0 + .165, zf + .04)), R=R); m.bolts([put((x, y0 + yy, zf + .036)) for x in (-w / 2 + .035, w / 2 - .035) for yy in (.07, .26)], R @ Z, .010, .007)
    for x in (-.17, .17): m.add(lathe([(0, 0), (.022, 0), (.022, .01), (.014, .014), (0, .014)], 18, .003), 'brass', put((x, y0 + .165, zf + .042)), R=R @ look(Z))
    m.add(rbox(.10, .02, .003, .001, 1), 'amber', put((-w / 2 + .15, y0 + .255, zf + .0365)), R=R)
    m.add(rbox(w - .02, .014, D, .004), 'gun', put((0, bx, zf - D / 2)), R=R)
    for s in (-1, 1): m.add(rbox(.02, .17, D, .006), 'steel', put((s * (w / 2 - .016), bx + .08, zf - D / 2)), R=R); m.add(rbox(.016, .016, D, .004), 'brass', put((s * (w / 2 + .002), bx + .05, zf - D / 2)), R=R)
    m.add(rbox(w - .02, .17, .02, .006), 'steel', put((0, bx + .08, zf - D + .01)), R=R); cols, rows = 7, 6; cw, rw = (w - .07) / cols, (D - .09) / rows
    for i in range(1, rows): m.add(rbox(w - .06, .035, .008, .002, 1), 'dark', put((0, bx + .024, zf - .04 - i * rw)), R=R)
    for i in range(1, cols): m.add(rbox(.006, .028, D - .08, .002, 1), 'dark', put((-w / 2 + .035 + i * cw, bx + .02, zf - D / 2)), R=R)
    for i in range(cols):
        for j in range(rows):
            if g.random() < .06: continue
            tilt = rotm(0, g.uniform(-5, 5), 0); ampoule(put((-w / 2 + .035 + (i + .5) * cw, bx + .030, zf - .05 - j * rw - .118)), R @ tilt @ rotm(78, 0, 0), n, int(g.integers(4, 8)))
    m.body(); d = R @ Z; m.mark(f'drawer_{num}', put((0, y0 + .1, zf)), euler(R @ rotm(0, 180, 0)), out=.60); m.mark(f'fx_frost_{num}' if num > 1 else 'fx_frost', put((0, y0 + .12, zf - .1)), euler(R @ rotm(0, 180, 0)), kind='frost', part=n)
    aim(m, f'omni_vault_{num}', put((0, y0 + .33, .55)), put((0, 0, 1)), energy=.32, range=1.1, color='#dfe9ff', fog=.4)
    m.add(rbox(.5, .012, .03, .003, 1), 'dark', put((0, y1 - .035, .77)), R=R); m.add(rbox(.44, .006, .014, .001, 1), 'glow_white', put((0, y1 - .043, .77)), R=R)

def tower(side, z, tall=1):
    """Between two domes: a dark stepped pillar carrying brass coolant bends and a valve."""
    q = r.z_to_s(z); y = r.yaw(q); R = rotm(0, y, 0) @ rotm(0, -90 * side, 0); p = r.at(q, side * (r.w / 2 + .52)); put = lambda a: p + R @ np.asarray(a, float)
    m.add(prism([(-.15, .5), (.15, .5), (.15, 1.0), (.11, 1.12), (.11, 2.0), (.17, 2.16), (.17, 2.7), (-.17, 2.7), (-.17, 2.16), (-.11, 2.0), (-.11, 1.12), (-.15, 1.0)], .24, .016, 3), 'graphite', p, R=R); m.panel(.17, .30, put((0, .80, .12)), R=R, t=.014, mat='dark', c=.03, br=.008); m.panel(.14, .34, put((0, 1.5, .12)), R=R, t=.012, mat='graphite', c=.02, br=.007, amber=.3 if g.random() < .5 else 0); m.add(prism(octo(.26, .30, .06), .10, .012), 'pale', put((0, 2.42, .14)), R=R); m.bolts([put((x, yy, .192)) for x in (-.09, .09) for yy in (2.32, 2.52)], R @ Z, .01, .007)
    for s in (-1, 1):
        for k, yy in enumerate((1.18, 1.30, 1.42) if s > 0 else (1.22, 1.36)): m.pipe([put((s * .10, yy, .03)), put((s * .20, yy, .06)), put((s * .27, yy - .10, .02)), put((s * .27, yy - .42 + k * .04, -.05)), put((s * .40, yy - .5 + k * .05, -.12))], .023, 'brass', .06, 1, sides=14)
        m.add(lathe([(0, 0), (.07, 0), (.075, .01), (.075, .06), (.055, .075), (.055, .19), (.07, .20), (.07, .235), (0, .235)], 28, .005), 'steel', put((s * .27, .555, .10))); m.add(band(.062, .012, .02, 28, .004), 'brass', put((s * .27, .69, .10)))
    m.pipe([put((-.06, 2.7, 0)), put((-.06, 2.95, 0)), put((-.06, 3.1, -.5))], .03, 'copper', .1); m.pipe([put((.06, 2.7, 0)), put((.06, 3.0, 0)), put((.5, 3.15, -.1))], .03, 'brass', .1)
for sd, zs in ((-1, PORT), (1, STAR)):
    for i, z in enumerate(zs):
        q = r.z_to_s(z); dr = DRAW.get((sd, i)); p = r.at(q, sd * (r.w / 2 + OFF - (0 if dr else .10))); yaw = r.yaw(q) - 90 * sd + (g.uniform(-14, 14) if not dr else 0); dome(p + Y * .56, yaw, 0, dr)
        m.add(lathe([(0, 0), (.60, 0), (.62, .01), (.62, .035), (0, .035)], 48, .006), 'gun', p + Y * .553)
        nxt = zs[i + 1] if i + 1 < len(zs) else None
        if nxt and nxt - z < 2.4: tower(sd, (z + nxt) / 2)
    tower(sd, .12) if False else None
tower(-1, WZ - .98); tower(-1, WZ + .98)

# ---- a second and third row, half seen
for sd in (-1, 1):
    for k, z in enumerate(np.arange(1.2, 15.6, 2.05)):
        if sd < 0 and abs(z - WZ) < 1.75: continue
        dome((sd * 3.75 + g.uniform(-.1, .1), .75, z), g.uniform(0, 360), 1, mat=('pale', 'graphite')[k % 2]); m.add(tube([(sd * 3.75, 2.3, z), (sd * 3.75, 3.2, z), (sd * 3.3, 3.5, z)], .06, 12, .15), 'dark')
    m.add(rbox(2.6, .7, L - .1, .02, 1), 'dark', (sd * 4.0, .35, 8)) if sd > 0 else [m.add(rbox(2.6, .7, b - a, .02, 1), 'dark', (sd * 4.0, .35, (a + b) / 2)) for a, b in ((.05, WZ - 1.6), (WZ + 1.6, L - .05))]
    for k in range(5): y = 2.75 + k * .17; m.add(tube(r.line(0, r.L, sd * (r.w / 2 + .55 + k * .13), y), (.05, .035, .07, .04, .05)[k], 14, 0), ('foil', 'brass', 'dark', 'steel', 'foil')[k])
r.frames(3.96, 2.08, 15.5); r.overhead(n=7); r.lamps([(-1, 2.15), (1, 3.95), (1, 7.95), (-1, 10.05), (-1, 14.0)], y=.17)

# ---- the window
wp = r.edge(-1, WZ) + [-.16, 1.52, 0]; port(m, wp, X, .29, .95, .55, 'steel', 'graphite', 12); S = np.array([wp[0], wp[1], wp[2]]); mouth(m, wp, X, .95, .8, .29 * 1.55); shaft(m, wp, X, .95, .8, 1.35, 4.75 + wp[0] - .95)
m.add(holed(octo(1.62, 1.5, .28), circle(.44, 64), .10, .014, 96), 'graphite', wp - X * .10, R=facing(X)); m.add(prism(octo(1.66, .86, .1), .5, .02), 'graphite', wp + [-.32, -1.05 + .36, 0], R=facing(X))
m.add(framed(oct_soft(1.36, 1.24, .30, .03, 96), [(0, 0), (.05, 0), (.05, .022), (.034, .034), (0, .03)], .006), 'steel', wp, R=facing(X)); m.bolts([wp + [.03, y * .60, z * .66] for y, z in ((-.62, -1), (.62, -1), (-.62, 1), (.62, 1), (0, -1.0), (0, 1.0))], X, .016, .011); m.add(rail([wp + [0, -.56, -.34], wp + [.07, -.56, -.34], wp + [.07, -.56, .34], wp + [0, -.56, .34]], .022, .022, .006, .03), 'steel', wear=1); [m.add(rbox(.07, .02, .004, .001, 1), 'amber', wp + [.003, .52, dz], R=facing(X)) for dz in (-.12, 0, .12)]
for a in (45, 135, 225, 315): c, s = math.cos(math.radians(a)), math.sin(math.radians(a)); m.panel(.24, .17, wp + [.002, s * .555, c * .60], R=facing(X) @ rotm(0, 0, 0), t=.02, mat='pale', c=.05, amber=.4 if a == 45 else 0)
m.add(prism(octo(1.62, .9, .12), .6, .02), 'dark', wp + [-.38, 1.22, 0], R=facing(X))
sealwall(m, 1, 0, L, 5.0); sealwall(m, -1, 0, L, 4.8, holes=[(wp[2], wp[1], 1.42)]); lid(m, 0, L, 4.25)

# ---- light, sound, crawlers
P = lambda z, side, y, x=0: r.at(r.z_to_s(z), side * (r.w / 2 + x), y)
for i, (z, sd, to) in enumerate(((3.6, 1, (-1, 5.1)), (7.6, -1, (1, 8.9)), (10.0, 1, (-1, 11.05)))):
    a = P(z, sd, 2.62, -.25); t = P(to[1], to[0], 1.15, .5); aim(m, f'spot_{"abc"[i]}', a, t, energy=3.2, range=5, angle=42, color='#ffe6c8'); Q = look(t - a); m.add(lathe([(0, -.10), (.05, -.10), (.055, -.08), (.075, .0), (.065, .0), (.05, -.02), (0, -.02)], 24, .004), 'graphite', a - unit(t - a) * .03, R=Q); m.add(face(.05), 'glow_lamp', a - unit(t - a) * .04, R=Q); m.add(tube([a - unit(t - a) * .1, a + [0, .3, 0], a + [0, .9, 0]], .012, 8, .06), 'dark')
m.mark('probe_a', (0, 1.9, 8), size=[10, 6, 16]); m.mark('snd_vault', (-1.6, 1.3, 7.2), cue='hum_vault', db=-3, range=13)
m.mark('use_drawer', P(5.11, -1, 0, -.42), (0, 90, 0), label='Look at the seeds'); m.mark('view_drawer', P(4.75, -1, 1.60, -.30), (-38, 70, 0)); m.mark('hand_drawer', P(5.11, -1, 1.22, .02), (0, 90, 0)); m.mark('use_window', P(WZ, -1, 0, -.4), (0, 90, 0), label='Look out')
crawlways(m, [(*(P(z, 1, .60, .16)), 'wall') for z in (1.2, 3.2, 5.2, 7.6, 9.6, 11.8, 14.6)]); crawlways(m, [(*(P(z, -1, .60, .16)), 'wall') for z in (1.6, 4.1, 6.1, 8.1, 10.1)]); crawlways(m, [(0, 3.35, z, 'ceiling') for z in (1, 5, 9, 13)])
m.save()

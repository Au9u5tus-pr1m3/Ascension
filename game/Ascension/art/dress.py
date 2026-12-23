"""
Fills the sides of a carved path with machinery, floor, lamps and hull frames, so each stop only has to add its own great machine.
    r = Route(m, [(0,0),(.9,5),(-.4,10),(0,14)])       # path centre in x,z
    r.floor(); r.skirt(); r.wall(side=1, s0=0, s1=14); r.lamps([(1,2.5),(-1,6)]); r.frames(3.4); r.overhead()
side is +1 for starboard, -1 for port. Keep-outs stop the filler where your own machine stands.
"""
from kit import *

class Route:
    def __init__(s, m, pts, w=1.45):
        s.m, s.w = m, w; P, _ = fillet([(x, 0, z) for x, z in pts], 1.4, 14); L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]); u = np.arange(0, L[-1] + .05, .1); s.P = np.stack([np.interp(u, L, P[:, k]) for k in range(3)], 1); k = np.ones(9) / 9
        for a in (0, 2): s.P[:, a] = np.convolve(np.pad(s.P[:, a], 4, 'reflect', reflect_type='odd'), k, 'valid')
        s.S, s.L = u, u[-1]; d, _, _ = frames(s.P); s.D = d; s.X = np.stack([d[:, 2], np.zeros(len(d)), -d[:, 0]], 1); s.keep = []; m.path(pts, w)
        m.mark('path', (0, 0, 0), pts=[[float(a) for a in q[[0, 2]]] for q in s.P[::8]])
    def at(s, q, x=0, y=0):
        """World point: q metres along, x out to starboard, y up."""
        c = lambda A: np.array([np.interp(q, s.S, A[:, k]) for k in range(3)]); return c(s.P) + unit(c(s.X)) * x + np.array([0, y, 0])
    def yaw(s, q): d = np.array([np.interp(q, s.S, s.D[:, k]) for k in range(3)]); return math.degrees(math.atan2(d[0], d[2]))
    def z_to_s(s, z): return float(np.interp(z, s.P[:, 2], s.S))
    def keepout(s, side, s0, s1, y0=-9, y1=9): s.keep.append((side, s0, s1, y0, y1)); return s
    def blocked(s, side, a, b, y0, y1): return any(k[0] in (side, 0) and a < k[2] and b > k[1] and y0 < k[4] and y1 > k[3] for k in s.keep)
    def line(s, s0, s1, x, y, step=.35): q = np.linspace(s0, s1, max(2, int((s1 - s0) / step) + 1)); return [s.at(a, x, y) for a in q]

    def floor(s, style='plate', s0=0, s1=None, under=True):
        """Cut deck plates with skewed seams and bolts, sitting a hand above dark machinery."""
        m, g, s1, q, hw = s.m, s.m.rng, s1 or s.L, s0, s.w / 2; skew = 0
        while q < s1 - .05:
            ln = g.uniform(1.15, 2.0) if style != 'rib' else g.uniform(1.0, 1.5); e = min(q + ln, s1); e = s1 if s1 - e < .6 else e; sk = g.uniform(-.35, .35) if style == 'plate' and e < s1 - .1 else 0; kink = g.uniform(-.25, .25) if style == 'plate' else 0
            n = 5; left = [s.at(q + skew / 2 + (e + sk / 2 - q - skew / 2) * t, hw - .012) for t in np.linspace(0, 1, n)]; right = [s.at(q - skew / 2 + (e - sk / 2 - q + skew / 2) * t, -hw + .012) for t in np.linspace(0, 1, n)]; poly = [(p[0], -p[2]) for p in left] + [(p[0], -p[2]) for p in right[::-1]]
            c = np.mean(poly, 0); poly = [tuple(c + (np.array(p) - c) * (1 - .009 / max(.2, np.linalg.norm(np.array(p) - c)))) for p in poly]; ar = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(poly, poly[1:] + poly[:1])); poly = poly if ar > 0 else poly[::-1]
            m.add(prism(poly, .036, .005, 2), 'deck_rib' if style == 'rib' else 'deck', (0, -.018, 0), rot=(-90, 0, 0))
            for a, b in ((.07, 1), (.93, 1), (.07, -1), (.93, -1)): m.bolts([s.at(q + (e - q) * a, b * (hw - .075), 0)], (0, 1, 0), .011, .003)
            if g.random() < .22 and style == 'plate': p = s.at((q + e) / 2 + g.uniform(-.2, .2), g.choice([-1, 1]) * (hw - .18), .0015); m.add(rbox(.035, .003, .15, .001, 1), 'amber', p, rot=(0, s.yaw(q) + g.uniform(-3, 3), 0))
            q, skew = e, sk
        for sd in (-1, 1):
            m.add(rail(s.line(s0, s1, sd * (hw + .02), -.03), .05, .07, .012, 0), 'steel')
            if under:
                m.add(rail(s.line(s0, s1, sd * (hw - .16), -.13), .09, .16, .014, 0), 'graphite')
                for k in range(3): x, y = sd * g.uniform(.1, hw + .5), -g.uniform(.3, .8); m.add(tube(s.line(s0, s1, x, y), g.uniform(.03, .08), 10, 0), g.choice(['dark', 'graphite', 'steel', 'brass']))
        for k in np.arange(s0 + .7, s1, 1.6): m.add(rbox(s.w + .5, .1, .12, .016), 'graphite', s.at(k, 0, -.2), rot=(0, s.yaw(k), 0))
        if under: q = (s0 + s1) / 2; m.add(rbox(8, .1, s1 - s0, .02, 1), 'black', s.at(q, 0, -2.5))

    def skirt(s, side, s0=0, s1=None, h=.34, mat='graphite'):
        """The low kick wall beside the path: long bevelled blocks with a steel lip."""
        m, g, s1, q = s.m, s.m.rng, s1 or s.L, s0
        while q < s1 - .05:
            e = min(q + g.uniform(1.0, 2.1), s1); e = s1 if s1 - e < .5 else e
            if not s.blocked(side, q, e, 0, h):
                mid = (q + e) / 2; y = s.yaw(mid); L = e - q - .012; p = s.at(mid, side * (s.w / 2 + .05)); pr = [(0, -.06), (0, h * .55), (.055, h), (.34, h), (.34, -.06)]; m.add(prism(pr, L, .012, 2), g.choice([mat, mat, 'pale', 'dark']), p, rot=(0, y, 0), scale=(side, 1, 1))
                m.add(rbox(.02, .05, L - .1, .006), 'steel', p + rotm(0, y, 0) @ [side * .0, h * .16, 0], rot=(0, y, 0))
                if L > .8 and g.random() < .6: m.panel(L * g.uniform(.45, .7), h * .42, p + rotm(0, y, 0) @ [-side * .002, h * .29, g.uniform(-.1, .1)], R=rotm(0, y, 0) @ rotm(0, -90 * side, 0), t=.012, mat=g.choice(['pale', 'graphite']), amber=.5 if g.random() < .3 else 0, seam=False, br=.007)
            q = e

    def lamps(s, spots, y=.17, energy=1.0):
        for sd, q in spots: s.m.lamp(s.at(q, sd * (s.w / 2 + .035), y), s.yaw(q) + (90 if sd > 0 else -90), energy=energy)

    # ---- machine housings, by cross-section: x out from the path edge, y up
    LOW = [[(0, .3), (0, .72), (.11, .93), (.30, 1.02), (.82, 1.02), (.82, .3)], [(.02, .3), (.02, .58), (.20, .86), (.86, .92), (.86, .3)], [(.0, .3), (-.03, .46), (.0, .94), (.09, 1.04), (.76, 1.04), (.76, .3)]]
    TALL = [[(.04, .3), (.0, .5), (.0, 1.42), (.13, 1.62), (.74, 1.62), (.74, .3)], [(.10, .3), (.06, .5), (.06, 1.95), (.2, 2.14), (.82, 2.14), (.82, .3)]]
    HIGH = [[(.34, 2.02), (.10, 2.18), (.04, 2.42), (.10, 2.86), (.34, 3.06), (1.0, 3.06), (1.0, 2.02)], [(.42, 2.1), (.18, 2.22), (.16, 2.7), (.30, 2.9), (1.05, 2.9), (1.05, 2.1)]]
    def housing(s, side, q, L, prof, mat, x=0, b=.018, front=True):
        """One bevelled housing with covers, fasteners and a shadow gap."""
        m, g = s.m, s.m.rng; y = s.yaw(q); R = rotm(0, y, 0); p = s.at(q, side * (s.w / 2 + .06 + x)); m.add(prism(prof, L, b, 3), mat, p, rot=(0, y, 0), scale=(side, 1, 1)); face = [(a, c) for a, c in zip(prof, prof[1:]) if np.linalg.norm(np.subtract(a, c)) > .16 and max(a[0], c[0]) < .45]
        if not front: return p, R
        for a, c in face:
            a, c = np.array(a), np.array(c); d = c - a; hgt = np.linalg.norm(d); t = d / hgt; nrm = np.array([-t[1], t[0]]); mid = (a + c) / 2; Rf = R @ np.column_stack([[0, 0, -side], [side * t[0], t[1], 0], [side * nrm[0], nrm[1], 0]]); Rf = Rf if np.linalg.det(Rf) > 0 else Rf * [[-1, 1, 1]]; at = p + R @ [side * mid[0], mid[1], 0]; k = max(1, int(L / g.uniform(.7, 1.1))); wd = L / k
            for i in range(k):
                o = R @ [0, 0, (i + .5) * wd - L / 2]; r = g.random(); w, h = wd - .1, hgt - .08
                if w < .1 or h < .07: continue
                if r < .56: m.panel(w * g.uniform(.86, 1), h * g.uniform(.86, 1), at + o, R=Rf, t=.018, mat=mat if g.random() < .6 else g.choice(['pale', 'graphite', 'steel']), inset=.05 if g.random() < .5 else 0, amber=.42 if g.random() < .28 else 0, c=min(w, h) * g.uniform(.08, .26))
                elif r < .68 and h > .15: m.vent(w * .8, h * .62, at + o, R=Rf)
                elif r < .80 and h > .2: m.panel(w * .94, h * .94, at + o, R=Rf, t=.014, mat='graphite', c=.03); c0 = at + o + Rf @ [0, 0, .04]; m.pipe([c0 + Rf @ [-w * .32, h * .22, 0], c0 + Rf @ [w * .05, h * .22, .02], c0 + Rf @ [w * .12, -h * .2, .02], c0 + Rf @ [w * .36, -h * .2, 0]], .016, 'steel', .05, 1)
                elif r < .9: m.panel(w * .5, h * .7, at + o + Rf @ [-w * .2, 0, 0], R=Rf, t=.05, mat='pale', c=.02); m.add(rbox(.03, h * .5, .05, .01), 'steel', at + o + Rf @ [w * .28, 0, .03], R=Rf)
        return p, R
    def wall(s, side, s0=0, s1=None, dens=1.0, mats=('graphite', 'graphite', 'pale', 'pale', 'dark'), high=True, deep=True):
        """Fill one side with housings, recesses full of pipework, and overhangs."""
        m, g, s1 = s.m, s.m.rng, s1 or s.L; q = s0 + g.uniform(0, .06)
        while q < s1 - .3:
            L = min(g.uniform(.75, 1.9), s1 - q); tall = g.random() < .26; prof = s.TALL[g.integers(2)] if tall else s.LOW[g.integers(3)]; top = max(p[1] for p in prof)
            if not s.blocked(side, q, q + L, .3, top): s.housing(side, q + L / 2, L - .03, prof, g.choice(mats), x=g.uniform(0, .07)); (None if tall else s._nook(side, q, q + L, top))
            q += L
        q = s0
        while high and q < s1 - .3:
            L = min(g.uniform(1.1, 2.6), s1 - q)
            if g.random() < .86 * dens and not s.blocked(side, q, q + L, 2, 3.2): s.housing(side, q + L / 2, L - .05, s.HIGH[g.integers(2)], g.choice(mats), x=g.uniform(-.02, .16)); [m.add(rail([s.at(q + L * k, side * (s.w / 2 + .85), 2.62), s.at(q + L * k, side * (s.w / 2 + 1.44), 2.62)], .09, .16, .014, 0), 'graphite', rnd=.5) for k in (.2, .8)]      # its brackets
            q += L
        if deep:
            for k in range(int(7 * dens)):
                x, y, r = g.uniform(.75, 1.5), g.uniform(.4, 3.5), g.choice([.025, .035, .05, .08, .13]); a, b = sorted(g.uniform(s0, s1, 2)); b = max(b, a + 1.2)
                if b < s1 and not s.blocked(side, a, b, y - .15, y + .15): m.add(tube([s.at(a, side * (s.w / 2 + 1.46), y)] + s.line(a, b, side * (s.w / 2 + x), y) + [s.at(b, side * (s.w / 2 + 1.46), y)], r, 14, min(r * 2.4, (1.46 - x) * .8)), g.choice(['dark', 'graphite', 'steel', 'brass', 'foil'], p=[.3, .25, .2, .15, .1]))
            for z in np.arange(s0, s1, 1.0):
                if not s.blocked(side, z, z + 1, .3, 3.4): m.add(plate(1.32, 4.1, .1, .06, .012), 'dark', s.at(z + .5, side * (s.w / 2 + 1.45), 1.75), rot=(0, s.yaw(z + .5) + (-90 if side > 0 else 90), 0))
    def _nook(s, side, a, b, top):
        """The gap above a low housing: pipes, junction blocks, small pistons."""
        m, g, hw = s.m, s.m.rng, s.w / 2; L = b - a; k = g.integers(0, 4); X = lambda q, x, y: s.at(q, side * (hw + x), y)
        if s.blocked(side, a, b, top, 2.0): return
        if k == 0:
            for i in range(g.integers(2, 5)): x = .5 + i * .075; j = a + L * g.uniform(.25, .75); y0 = top + .12 + i * .09; m.pipe([X(a + .03, 1.44, y0), X(a + .03, x, y0), X(j, x, y0), X(j + .001, x, y0 + .45 + i * .05), X(b - .03, x, y0 + .45 + i * .05), X(b - .03, 1.44, y0 + .45 + i * .05)], .022, g.choice(['steel', 'brass', 'copper']), .07, 1)
        elif k == 1:
            for i in range(max(1, int(L / .55))): q = a + (i + .5) * L / max(1, int(L / .55)); m.piston(X(q, .42, top - .02), X(q + .05, .62, 2.15), .055)
            m.add(rail([X(a + .05, .62, 2.20), X(b - .02, .62, 2.20)], .13, .11, .014, 0), 'graphite', rnd=.4)         # the beam they push against, held to the wall
            for q in (a + .12, b - .10): m.add(rail([X(q, .62, 2.23), X(q, 1.44, 2.44)], .08, .08, .012, 0), 'graphite', rnd=.6); m.add(rail([X(q, .70, 2.16), X(q, 1.44, 1.74)], .05, .05, .010, 0), 'steel', rnd=.6)
        elif k == 2:
            for i in range(g.integers(1, 3)): q = a + L * (i + .5) / 2; w, h = g.uniform(.28, .44), g.uniform(.3, .55); m.add(prism(octo(w, h, .05), .26, .014, 3), g.choice(['pale', 'graphite']), X(q, .55, top + h / 2), rot=(0, s.yaw(q) + (-90 if side > 0 else 90), 0)); m.pipe([X(q, .55, top + h - .02), X(q, .55, top + h + .2), X(q, .9, top + h + .3), X(q, 1.44, top + h + .3)], .028, 'brass', .08)
        else:
            q = (a + b) / 2; m.add(lathe([(0, 0), (.16, 0), (.17, .05), (.17, .42), (.12, .52), (.05, .54), (.05, .62), (0, .62)], 30, .012), 'pale', X(q, .52, top)); m.add(band(.18, .02, .04, 30, .006), 'steel', X(q, .52, top + .12)); m.pipe([X(q, .52, top + .6), X(q, .52, top + .8), X(q + .3, .8, top + .85), X(q + .3, 1.44, top + .85)], .03, 'brass', .09)
    def frames(s, step=3.6, s0=1.8, s1=None, mat='graphite'):
        """Faceted hull frames arching over the path."""
        m, s1, g = s.m, s1 or s.L, s.m.rng
        for q in np.arange(s0, s1, step):
            if any(k[1] - .2 < q < k[2] + .2 and k[4] > 3 for k in s.keep): continue
            hw = s.w / 2; prof = [(-hw - 1.25, -.1), (-hw - 1.22, 1.5), (-hw - .75, 2.75), (-.55, 3.45), (.55, 3.45), (hw + .75, 2.75), (hw + 1.22, 1.5), (hw + 1.25, -.1)]; R = rotm(0, s.yaw(q), 0); m.add(rail([s.at(q) + R @ [x, y, 0] for x, y in prof], .2, .26, .025, .06, 3), mat); m.add(rail([s.at(q) + R @ [x * .955, y * .97, 0] for x, y in prof], .06, .05, .01, .06, 3), 'steel')
            for (x0, y0), (x1, y1) in zip(prof, prof[1:]): m.bolts([s.at(q) + R @ [(x0 + x1) / 2 * .93, (y0 + y1) / 2 * .96, dz] for dz in (-.07, .07)], R @ [-(x0 + x1) / 2, -(y0 + y1) / 2 + 1.4, 0], .016, .012)
    def overhead(s, s0=0, s1=None, n=6):
        """Ducts, trays and cables above, mostly lost in the dark."""
        m, g, s1 = s.m, s.m.rng, s1 or s.L
        for k in range(n):
            x, y = g.uniform(-1, 1), g.uniform(2.75, 3.3); r = g.choice([.04, .06, .1, .16]); a = g.uniform(s0, s0 + (s1 - s0) * .3); b = g.uniform(a + (s1 - s0) * .4, s1); a, b = 0 if s0 < .6 else s0, s.L if s1 > s.L - .6 else s1; m.add(tube(s.line(a, b, x, y), r, 16, 0), g.choice(['dark', 'graphite', 'foil', 'steel', 'brass']))
        for k in range(4):
            a = g.uniform(s0, s1 - 2.5); h = hang(s.at(a, g.uniform(-.7, .7), 3.0), s.at(a + g.uniform(1.5, 3), g.uniform(-.7, .7), 3.05), g.uniform(.1, .35)); m.add(tube(h, .012, 7, 0), 'rubber')
            for q in (h[0], h[-1]): m.add(tube([q - [0, .02, 0], q + [0, .74, 0]], .010, 7, 0), 'steel', rnd=.5); m.add(rbox(.045, .035, .045, .006), 'gun', q, rnd=.5)          # hung from the roof
        for q in np.arange(s0 + .5, s1, 1.0): m.add(plate(3.6, 1.14, .08, .05, .012), 'dark', s.at(q, 0, 3.75), rot=(90, 0, 0) if False else (90, s.yaw(q), 0))
        from parts_shell import coffer; coffer(m, s, s0, s1)

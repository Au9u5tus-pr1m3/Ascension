"""
The door of the launch bay: the ship's own door (mod_doors.py) at ten times the size. Two leaves as thick as a wall meet in a zigzag with a line of light on
either side; three pins as long as a man lock them. mod_hangar.py builds the face the bay sees, ext_bay.py the one that space sees, and src/Ship/Modules/Hangar.cs
moves both together, so the numbers here are the only ones.

All outlines lie in the door's own plane: x along the ship (towards the stern as the bay sees it), y up from the middle of the mouth, which is OY above the floor of the ship.
"""
from parts_starboard import *
from parts_starboard import F
import mod_doors as D
OY = -.90                                   # height of the middle of the mouth
W, H, CUT = 12.4, 7.0, 1.55                 # what stays free when it is open
TRAVEL, PIN = 6.95, .66                     # how far each leaf runs, and how far the pins draw back (Hangar.cs has the same numbers)
SEAM = [(.62, -3.76), (.62, -1.70), (-.62, -.66), (-.62, .74), (.62, 1.78), (.62, 3.76)]      # from the bottom up
PINS = (-2.62, .04, 2.66)
seam_x = lambda y: float(np.interp(y, [p[1] for p in SEAM], [p[0] for p in SEAM]))
def mouth(d=0.0):
    """Outline of the opening, grown by d, anticlockwise."""
    w, h, c = W / 2 + d, H / 2 + d, CUT + d * .586; return [(-w + c, -h), (w - c, -h), (w, -h + c), (w, h - c), (w - c, h), (-w + c, h), (-w, h - c), (-w, -h + c)]
def leafpoly(s):
    """Outline of one leaf, anticlockwise: -1 lies towards the bow, 1 towards the stern."""
    X, Y, C = 6.62, 3.76, 1.50; return [(-X + C, -Y)] + SEAM + [(-X + C, Y), (-X, Y - C), (-X, -Y + C)] if s < 0 else [(X - C, -Y), (X, -Y + C), (X, Y - C), (X - C, Y)] + SEAM[::-1]
def clip(P, x0, x1, y0, y1):
    """The part of an outline inside an upright box."""
    P = [np.asarray(p, float) for p in P]
    for ax, lim, up in ((0, x0, 1), (0, x1, -1), (1, y0, 1), (1, y1, -1)):
        out = []; ins = lambda p: (p[ax] - lim) * up >= -1e-9
        for a, b in zip(P, P[1:] + P[:1]):
            if ins(a): out.append(a)
            if ins(a) != ins(b): out.append(a + (b - a) * ((lim - a[ax]) / (b[ax] - a[ax])))
        P = out
        if len(P) < 3: return []
    Q = [p for i, p in enumerate(P) if np.linalg.norm(p - P[i - 1]) > .02]; return Q if len(Q) > 2 and abs(sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(Q, Q[1:] + Q[:1]))) > .08 else []
def leaf(f, s, thick=.24, back=0.0, space=False, g=None):
    """One face of one leaf. f is a frame in the plane of the leaf that faces whoever looks at it; seen from outside (space) the ship lies the other way round. back is how much deeper the slab goes behind."""
    g = g or np.random.default_rng(12 + s); k = -1 if space else 1; put = lambda q: [(x * k, y) for x, y in (q if k > 0 else list(q)[::-1])]; P = leafpoly(s); n = len(P); run = SEAM if s < 0 else SEAM[::-1]; T = thick / 2
    f.add(prism(put(P), thick + back, .035, 3), 'graphite', (0, 0, -back / 2)); side = np.full(n, .22); side[1:6 if s < 0 else 1] = .80
    if s > 0: side[4:9] = .80
    field = D.inset(P, side); inner = D.inset(field, .30); f.add(D.border(put(field), put(D.inset(field, .26)), .095, .024), 'graphite', (0, 0, T))
    # the edge of polished steel along the seam and the dark channel the light lies in
    f.add(rail([(x * k, y, T + .045) for x, y in D.away(run, .075)], .13, .10, .024, 0), 'steel'); f.add(D.ribbon([(x * k, y) for x, y in D.away(run, .42)], .56), 'dark', (0, 0, T + .006))
    for d in (.185, .68): f.add(rail([(x * k, y, T + .02) for x, y in D.away(run, d)], .05, .05, .012, 0), 'gun')
    # armour in three storeys, cut to the zigzag; heavy beams between them
    xs = (-6.6, -4.52, -2.74, 1.2) if s < 0 else (-1.2, 2.74, 4.52, 6.6); ys = (-3.7, -1.34, 1.34, 3.7); mats = ['graphite', 'pale', 'graphite', 'gun', 'graphite', 'graphite', 'pale', 'graphite', 'gun'] if s < 0 else ['graphite', 'gun', 'pale', 'graphite', 'graphite', 'graphite', 'gun', 'graphite', 'graphite']
    for j in range(3):
        for i in range(3):
            c = clip(inner, xs[i] + .03, xs[i + 1] - .03, ys[j] + (.20 if j else 0), ys[j + 1] - (.20 if j < 2 else 0))
            if not c: continue
            c = D.inset(c, .03); f.add(prism(put(c), .11, .030, 3), mats[j * 3 + i], (0, 0, T + .055)); lo, hi = c.min(0), c.max(0); w, h = hi - lo; m = (lo + hi) / 2
            if w > 1.0 and h > 1.0:
                q = D.inset(c, .19); f.add(prism(put(q), .055, .020, 2), mats[j * 3 + i], (0, 0, T + .125))
                B = D.inset(c, .095); L = np.linalg.norm(np.roll(B, -1, 0) - B, axis=1)
                for a in range(len(B)):
                    z = max(1, int(round(L[a] / .72)))
                    for b in range(z): p = B[a] + (B[(a + 1) % len(B)] - B[a]) * (b + .5) / z; f.add(D._head(.034), 'steel', (p[0] * k, p[1], T + .110), R=LZ, wear=.5)
    for y in (-1.34, 1.34):
        x0, x1 = (-6.30, seam_x(y) - 1.02) if s < 0 else (seam_x(y) + 1.02, 6.30); f.add(rail([(x0 * k, y, T + .115), (x1 * k, y, T + .115)], .34, .25, .045, 0), 'steel'); f.add(rail([(x0 * k, y, T + .25), (x1 * k, y, T + .25)], .12, .035, .010, 0), 'gun')
        for x in np.arange(min(x0, x1) + .4, max(x0, x1), .92): f.add(prism(octo(.20, .46, .05), .30, .022, 2), 'graphite', (x * k, y, T + .125)); [f.add(D._head(.040), 'steel', (x * k, y + d, T + .275), R=LZ) for d in (-.155, .155)]
    # upright posts at the outer end, where the runners pull
    x = 5.62 * s; f.add(rail([(x * k, -2.55, T + .13), (x * k, 2.55, T + .13)], .30, .24, .045, 0), 'graphite'); [f.add(lathe([(0, 0), (.17, 0), (.19, .03), (.19, .10), (.14, .15), (.07, .15), (.06, .10), (0, .10)], 32, .012), 'brass', (x * k, y, T + .25), R=LZ) for y in (-1.95, 0, 1.95)]
    # a ribbed field on the one, a long hatch on the other
    if s < 0:
        q = f.sub((-3.63 * k, 0, T + .150)); q.add(plate(1.22, 1.62, .06, .20, .016), 'dark', (0, 0, .02)); [q.add(rbox(.94, .075, .070, .022), 'gun', (0, y, .06)) for y in np.linspace(-.60, .60, 8)]
    else:
        q = f.sub((3.63 * k, 0, T + .150)); q.add(D.border(octo(1.22, 1.70, .22), octo(.92, 1.40, .16), .085, .022), 'gun', (0, 0, -.004)); q.add(plate(.94, 1.42, .03, .16, .006), 'dark', (0, 0, .010)); [q.add(tube([(d, -.50, .02), (d, -.50, .10), (d, .50, .10), (d, .50, .02)], .032, 14, .08), 'steel') for d in (-.22, .22)]
    # old paint: chevrons at the foot of the seam, high on the broad leaf, and a worn band along the bottom
    for cx, cy, nn, h in ((-1.45, -2.60, 4, .62), (-4.0, 2.62, 5, .62)) if s < 0 else ((2.72, -2.60, 4, .62), (4.35, 2.62, 3, .62)):
        for i in range(nn): f.add(D.stripe(.19, h, k), 'amber', ((cx + (i - (nn - 1) / 2) * .40) * k, cy, T + .1545))
    # what the pins run in
    for y in PINS:
        w = 1.20 if s < 0 else .74; h = f.sub(((seam_x(y) + (-.80 if s < 0 else .62)) * k, y, T + .15)); h.add(plate(w, .60, .30, .12, .040, 3), 'gun', (0, 0, .08)); h.add(plate(w * .72, .34, .05, .06, .014), 'graphite', (0, 0, .245)); [h.add(D._head(.052), 'steel', (a, b, .232), R=LZ) for a in (-w * .40, w * .40) for b in (-.21, .21)]
        h.add(lathe([(.145, -.05), (.215, -.05), (.235, -.02), (.235, .03), (.210, .055), (.145, .055)], 30, .010), 'brass', ((w / 2 + .012) * k * -s, 0, .10), R=LX)
        if s < 0: h.add(rbox(.26, .030, .012, .004, 1), 'amber', (-.10 * k, 0, .272))
def pins(f, thick=.24, space=False):
    k = -1 if space else 1; T = thick / 2
    for y in PINS: x = seam_x(y); f.add(lathe([(0, -.95), (.118, -.95), (.130, -.93), (.130, .78), (.105, .84), (0, .84)], 26, .006), 'steel', ((x - .30) * k, y, T + .25), R=look((k, 0, 0)))
def lines(f, s, thick=.24, space=False):
    """The line of light in the channel and, above the metal, what it throws on both sides."""
    k = -1 if space else 1; T = thick / 2; C = D.away(SEAM, .42 * -s); C[0, 1], C[-1, 1] = -3.70, 3.70; f.add(D.ribbon([(x * k, y) for x, y in C], .070), 'glow_door', (0, 0, T + .022)); f.add(D.ribbon([(x * k, y) for x, y in C], 1.20), 'glow_door_halo', (0, 0, T + .118))

"""Pieces the lead uses for the bridge, chair, crossings and observatory."""
from kit import *

def quad(w, h):
    """A display face with 0..1 uv, facing +z."""
    x, y = w / 2, h / 2; return Piece([(-x, -y, 0), (x, -y, 0), (x, y, 0), (-x, y, 0)], [(0, 1, 2), (0, 2, 3)], [(0, 0, 1)] * 4, None, [(0, 1), (1, 1), (1, 0), (0, 0)])
def pane(P):
    """A flat glass face through 3 or 4 points, drawn once (the glass shader is two-sided)."""
    P = np.asarray(P, float); n = unit(np.cross(P[1] - P[0], P[2] - P[0])); T = [(0, 1, 2)] + ([(0, 2, 3)] if len(P) == 4 else []); return Piece(P, T, [n] * len(P))
def disc(r, seg=48):
    a = np.linspace(0, tau, seg, endpoint=False); V = [(0, 0, 0)] + [(math.cos(t) * r, 0, math.sin(t) * r) for t in a]; T = [(0, (i + 1) % seg + 1, i + 1) for i in range(seg)]; return Piece(V, T, [(0, 1, 0)] * len(V), None, [(.5, .5)] + [(.5 + math.cos(t) / 2, .5 + math.sin(t) / 2) for t in a])
def pillow(w, h, t, puff=.35, nx=14, ny=10, r=.22):
    """A stuffed cushion, facing +z: rounded outline, soft bulge, tucked back."""
    V, T, W, U = [], [], [], []
    for side in (1, -1):
        o = len(V)
        for j in range(ny + 1):
            for i in range(nx + 1):
                u, v = i / nx * 2 - 1, j / ny * 2 - 1; k = lambda a: math.copysign(1 - (1 - abs(a)) ** 1.5, a); u, v = k(u), k(v); m = max(abs(u), abs(v)); cx = u * math.sqrt(1 - r * v * v); cy = v * math.sqrt(1 - r * u * u); d = (1 - abs(u) ** 3.2) * (1 - abs(v) ** 3.2); z = t * .5 * (d ** .34) * (1 if side > 0 else .55) * side; V.append((cx * w / 2, cy * h / 2, z)); W.append(0); U.append((cx * w / 2, cy * h / 2))
        for j in range(ny):
            for i in range(nx): a, b, c, e = o + j * (nx + 1) + i, o + j * (nx + 1) + i + 1, o + (j + 1) * (nx + 1) + i + 1, o + (j + 1) * (nx + 1) + i; T += [(a, b, c), (a, c, e)] if side > 0 else [(a, c, b), (a, e, c)]
    return Piece(V, T, None, W, U)
def knob(r=.022, h=.03): return join(lathe([(0, 0), (r * 1.25, 0), (r * 1.25, h * .18), (r, h * .24), (r * .96, h * .9), (r * .8, h), (0, h)], 28, r * .08), rbox(r * .16, .004, r * 1.1, .001, 1).moved((0, h + .001, -r * .3)))
def aim(m, name, at, to, **k):
    d = unit(np.asarray(to, float) - np.asarray(at, float)); m.mark(name, at, (math.degrees(math.asin(d[1])), math.degrees(math.atan2(-d[0], -d[2])), 0), **k)

def desk_controls(m, put, R, w, d, g, rows=2, amber=True):
    """Knobs, keys, sliders and guarded switches over a panel. put maps local x (across), y (up), z (depth, towards the user) to the world."""
    for j in range(rows):
        z = -d / 2 + (j + .5) * d / rows; x = -w / 2 + .05
        while x < w / 2 - .05:
            k = g.random()
            if k < .34: m.add(knob(g.choice([.016, .021, .027]), g.choice([.022, .03])), g.choice(['steel', 'brass', 'gun']), put((x + .03, 0, z)), R=R); x += .085
            elif k < .62:
                for i in range(g.integers(2, 5)): m.add(rbox(.020, .012, .026, .004), 'pale' if g.random() < .7 else 'graphite', put((x + .015, .005, z)), R=R); (m.add(rbox(.010, .003, .004, .001, 1), 'glow_amber', put((x + .015, .0125, z - .006)), R=R) if g.random() < .5 else None); x += .028
                x += .02
            elif k < .82: m.add(rbox(.018, .004, .11, .002, 1), 'black', put((x + .02, .001, z)), R=R); m.add(rbox(.030, .022, .016, .005), 'steel', put((x + .02, .01, z + g.uniform(-.035, .035))), R=R); x += .06
            else: m.add(rbox(.045, .014, .05, .004), 'graphite', put((x + .03, .004, z)), R=R); m.add(tube([(0, 0, 0), (0, .035, .012)], .006, 10, 0), 'steel', put((x + .03, .01, z)), R=R); m.add(lathe([(0, 0), (.0085, .003), (.0085, .01), (0, .014)], 12, .001), 'amber' if amber else 'steel', put((x + .03, .042, z + .012)), R=R); x += .08

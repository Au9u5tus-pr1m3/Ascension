"""
The lab: a half round hall with five tall windows onto space, built round one table that carries a world.
The path runs straight along the starboard side, past the sealed sample cell. The table itself is mod_lab_table.py; the cell is parts_labcell.py.
"""
import sys
from parts_lab import *
import parts_labcell as lc
L = 16; m = Mod('lab_windows', L, 73); g = m.rng
r = Way(m, [(0, 0), (0, 16)], gaps=[(-1, 3.02, 12.78), (1, 2.96, 12.84)]); BAY = 36 / 180 * math.pi * RH; H = BAY / 2          # one bay is a tenth of a circle; the ribs stand on its edges
NAVE = UA + 3.2; END = UA + 5.6                                              # the ribs beside the doorways, and the starboard end of the wall
DOOR = UA + 4.3                                                              # the middle of each doorway (x = 0)
WIN = arch(2.44, .60, 3.52, .20, .86, 88); SILL = .52; HEAD = 3.70
def R_(u, s): return sit(u, s)
def flat(piece, mat, u, s, d=0, **k): return m.add(piece, mat, pt(u, s, d), R=sit(u, s) @ k.pop('turn', np.eye(3)), **k)

# ---------------------------------------------------------------- floor
def halfplane(P, n, c):
    """Keep what lies on the side where n.p < c."""
    out = []; k = len(P)
    for i in range(k):
        a, b = P[i], P[(i + 1) % k]; da, db = n @ a - c, n @ b - c
        if da <= 0: out.append(a)
        if da * db < 0: out.append(a + (b - a) * da / (da - db))
    return np.array(out)
def lay_plate(P, side, mt):
    """One floor plate, cut where the hall ends and where the path runs."""
    for nn, c in (side, ((0, -1), -2.86), ((0, 1), 12.94), ((1, 0), 1.36)): P = halfplane(P, np.array(nn, float), c) if len(P) > 2 else P
    if len(P) < 3 or abs(np.sum(P[:, 0] * np.roll(P[:, 1], -1) - np.roll(P[:, 0], -1) * P[:, 1])) < .02: return
    q = [P[0]]; [q.append(p) for p in P[1:] if np.linalg.norm(p - q[-1]) > .012]; q = q[:-1] if np.linalg.norm(q[0] - q[-1]) < .012 else q; m.add(prism(ccw(np.array([(x, -z) for x, z in q])), .036, .005, 2), mt, (0, -.018, 0), rot=(-90, 0, 0)); c = P.mean(0)
    if len(P) > 7: m.bolts([(c[0] + (v[0] - c[0]) * .86, 0, c[1] + (v[1] - c[1]) * .86) for v in (P[0], P[len(P) // 2])], Y, .011, .003)
def floor():
    r.floor(under=False)
    # plates laid in rings round the table, on both sides of the path
    for j, (r0, r1, n) in enumerate(((1.375, 2.02, 20), (2.09, 3.02, 20), (3.035, 4.02, 30), (4.035, 5.16, 40), (5.175, 6.3, 40), (6.31, 7.7, 40))):
        for i in range(n):
            a0, a1 = [tau * (i + e + (.5 if j % 2 else 0)) / n for e in (0, 1)]; k = .005; P = np.array([(math.cos(a) * (r1 - k), math.sin(a) * (r1 - k)) for a in np.linspace(a0 + k / r1, a1 - k / r1, 6)] + [(math.cos(a) * (r0 + k), math.sin(a) * (r0 + k)) for a in np.linspace(a1 - k / r0, a0 + k / r0, 6)]) + [CX, CZ]
            if r1 > 5.17 and P[:, 0].mean() < CX: continue
            lay_plate(P, ((1, 0), -.765), 'deck.hall'); (lay_plate(P, ((-1, 0), -.765), 'deck.hall') if P[:, 0].max() > .765 else None)
    # brass let into the floor: a ring that repeats the table's own scale, and one line to the middle window
    m.add(loop_lathe([(2.030, -.02), (2.080, -.02), (2.080, .0015), (2.030, .0015)], 200, .001), 'brass', C0)
    for i in range(72): a = i * 5; m.add(rbox(.004 if i % 6 else .009, .0012, .034 if i % 6 else .044, .0004, 1), 'gun', C0 + rotm(0, a, 0) @ [0, .0018, 2.055], rot=(0, a, 0))
    # the grate the table stands on, with its gutter of light
    m.add(loop_lathe([(1.28, -.03), (1.372, -.03), (1.372, .002), (1.35, .004), (1.30, .004), (1.28, .002)], 160, .003), 'steel', C0); m.add(loop_lathe([(1.245, -.035), (1.277, -.035), (1.277, -.020), (1.245, -.020)], 160, .001), 'glow_lamp', C0); m.add(loop_lathe([(1.205, -.05), (1.243, -.05), (1.243, -.006), (1.205, -.006)], 160, .003), 'gun', C0)
    for i in range(96): a = i * 3.75; m.add(rbox(.016, .030, .485, .003, 1), 'gun', C0 + rotm(0, a, 0) @ [0, -.022, .965], rot=(0, a, 0))
    for q in (.80, .98, 1.12): m.add(band(q, .016, .022, 120, .003), 'gun', C0 - Y * .020)
    m.add(rbox(12.4, .06, 11.2, .01, 1), 'dark', (-3.6, -.34, CZ)); m.add(rbox(1.7, .06, 16, .01, 1), 'dark', (0, -.40, 8)); m.add(loop_lathe([(.5, -.33), (1.3, -.33), (1.3, -.20), (1.26, -.20), (1.26, -.30), (.5, -.30)], 90, .004), 'graphite', C0)
    for i in range(18): a = i * 20 + 6; m.add(tube([C0 + rotm(0, a, 0) @ [0, -.24, .55], C0 + rotm(0, a, 0) @ [0, -.24, 1.24]], (.022, .034, .016)[i % 3], 10, 0), ('copper', 'rubber', 'steel')[i % 3])
    ground(m, -9.45, 1.4, 2.75, 13.05)

# ---------------------------------------------------------------- one bay with its window
def window(k, u):
    G = WIN; W = lambda p: bent(p.moved((u, 0, 0))); edge = np.array([(-H, -.06), (H, -.06), (H, 4.16), (-H, 4.16)])
    m.add(toward(rimmed(off(G, .07) + [u, 0], edge + [u, 0], 0., 8), C0 + Y * 2), 'graphite')
    # the frame: a broad chamfer into the room, a deep throat behind it, a seal, a bead of brass
    m.add(W(framed(G, [(.0, -.05), (.125, -.05), (.125, .035), (.095, .062), (.045, .062), (.0, .012)], .008)), 'steel'); m.add(W(framed(G, [(.115, -.02), (.215, -.02), (.215, .022), (.20, .034), (.13, .034), (.115, .022)], .006)), 'graphite')
    m.add(W(framed(G, [(-.004, -.38), (.07, -.38), (.07, -.03), (-.004, -.03)], .006)), 'graphite'); m.add(W(framed(G, [(-.030, -.215), (.004, -.215), (.004, -.135), (-.022, -.135), (-.030, -.150)], .006)), 'rubber'); m.add(W(framed(G, [(-.014, -.105), (.002, -.105), (.002, -.080), (-.014, -.080)], .004)), 'brass')
    for z in (-.27, -.33): m.add(W(framed(G, [(-.016, z - .014), (.002, z - .014), (.002, z + .014), (-.016, z + .014)], .004)), 'steel')
    m.add(W(framed(G, [(.02, -.38), (.06, -.38), (.32, -.52), (.32, -.56), (.02, -.50)], .010)), 'hull')
    c = G.mean(0); m.add(W(rings([np.column_stack([c + (G - c) * f, np.full(len(G), -.175)]) for f in (.985, .8, .6, .4, .2, .001)])), 'glass')
    # the bar across it, where the pane begins to lean
    y = 2.60; q = 1.205; m.add(bent(loft([np.column_stack([np.full(4, u + x), [y - .017, y + .017, y + .017, y - .017], [-.225, -.225, -.090, -.090]]) for x in np.linspace(-q, q, 14)])), 'steel'); m.add(bent(loft([np.column_stack([np.full(4, u + x), [y - .024, y + .024, y + .024, y - .024], [-.092, -.092, -.078, -.078]]) for x in np.linspace(-q, q, 14)])), 'gun')
    for x in (-q + .03, -.42, .42, q - .03): flat(rbox(.05, .07, .034, .006), 'brass', u + x, y, -.078); m.bolts([pt(u + x, y + e, -.060) for e in (-.022, .022)], sit(u, y)[:, 2], .007, .004)
    N = outw(ccw(G)); L_ = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(np.vstack([G, G[:1]]), axis=0), axis=1))])
    for d in np.arange(.12, L_[-1], .262): i = int(np.searchsorted(L_, d)) % len(G); p = G[i] + N[i] * .070; m.bolts([pt(u + p[0], p[1], .061)], sit(u + p[0], p[1])[:, 2], .0105, .006)
    # outside: the edge of the hull falls away below, and a hood keeps the star off the glass
    m.add(bent(loft([np.column_stack([np.full(5, u + x), [.50, .40, -.5, -1.9, -1.9], [-.60, -1.0, -2.1, -3.0, -.60]]) for x in np.linspace(-H, H, 9)])), 'hull')
    for i, (s0, s1, d0, d1) in enumerate(((.41, -.03, -1.01, -1.52), (-.08, -.50, -1.58, -2.09), (-.55, -1.25, -2.14, -2.57))):
        for j in range(3): a, b = -H + BAY * (j + .02) / 3, -H + BAY * (j + .98) / 3; m.add(bent(loft([np.array([[u + x, s0, d0 + .0], [u + x, s0 + .02, d0 - .05], [u + x, s1 + .02, d1 - .05], [u + x, s1, d1]]) for x in np.linspace(a, b, 4)])), 'hull_pale' if (i + j + k) % 3 else 'hull')

def ledge(u0, u1, seed=0):
    """The low bench under the windows: a warm line at its foot, covers along its front, a worn top."""
    m.add(along([(-.03, -.02), (-.03, .37), (.085, .37), (.10, .455), (.40, .475), (.485, .425), (.505, .36), (.505, .05), (.50, -.02)], u0, u1, .014), 'graphite'); m.add(along([(.488, .30), (.520, .30), (.520, .400), (.508, .418), (.488, .418)], u0, u1, .005), 'steel'); m.add(along([(.058, .371), (.072, .371), (.072, .381), (.058, .381)], u0, u1, .002, caps=False), 'glow_lamp')
    n = max(1, round((u1 - u0) / .80)); w = (u1 - u0) / n; gg = np.random.default_rng(seed + 5)
    for i in range(n):
        c = u0 + (i + .5) * w; k = gg.random(); q = lambda x, y, d: pt(c + x, .25 + y, .462 + d); Q = sit(c, .25) @ rotm(-3.8, 0, 0)
        if k < .28: m.vent(w - .20, .17, q(0, 0, .006), R=Q, n=6)
        else: m.add(plate(w - .07, .262, .018, .035, .006), 'dark' if k < .5 else 'graphite', q(0, 0, .010), R=Q); m.add(plate(w - .17, .165, .012, .02, .004), 'graphite' if k < .5 else 'gun', q(0, 0, .024), R=Q); m.bolts([q(sx * (w / 2 - .062), sy * .098, .019) for sx in (-1, 1) for sy in (-1, 1)], Q[:, 2], .0085, .006)
        if k > .80: m.add(rbox(.10, .010, .004, .001, 1), 'amber', q(w * .28, .055, .032), R=Q)
        m.add(rbox(.012, .30, .02, .004), 'black', pt(c + w / 2, .25, .458), R=Q) if i < n - 1 else None
    # what lies on top of it
    for i in range(n): c = u0 + (i + .5) * w; m.add(bent(big(np.array(plate_outline(w - .05, .27, .03)) + [c, 0], .010, .004, .2).moved().__class__(*lay(big(np.array(plate_outline(w - .05, .27, .03)) + [c, 0], .010, .004, .2)))), ('dark', 'graphite', 'dark')[i % 3])
def plate_outline(w, h, c): return octo(w, h, c)
def lay(p): V = p.V.astype(float); return np.stack([V[:, 0], .505 + V[:, 2], .20 - V[:, 1]], 1), p.T, np.stack([p.N[:, 0], p.N[:, 2], -p.N[:, 1]], 1), p.W, p.U

def rib(u, top, lamp=False):
    """The great ribs: a dark beam, a paler spine, a line of light where it leans over the room."""
    th = lambda s: (np.interp(s, [0, 3.6, 7.0], [1, .92, .50]) if abs(u) <= UA + .01 else 1, np.interp(s, [0, 3.6, 7.0], [1, .95, .80]))
    m.add(up_rib([(-.125, -.05), (.125, -.05), (.125, .19), (.080, .275), (-.080, .275), (-.125, .19)], u, .46, top, .014, .15, th), 'graphite'); m.add(up_rib([(-.050, .26), (.050, .26), (.050, .300), (.034, .316), (-.034, .316), (-.050, .300)], u, .62, top, .006, .15, th), 'steel')
    for sg in (-1, 1): m.add(up_rib([(sg * .124 - .008, .03), (sg * .124 + .008, .03), (sg * .124 + .008, .105), (sg * .124 - .008, .105)], u, .6, top, .004, .20, th), 'gun')
    for s in np.arange(.86, top - .2, .46):
        f = th(s); [m.bolts([pt(u + sg * .103 * f[0], s, .236 * f[1])], sit(u, s) @ unit([sg * .75, 0, 1]), .0125, .008) for sg in (-1, 1)]
    # the foot: a shoe of pale armour that takes the load
    m.add(up_rib([(-.20, -.05), (.20, -.05), (.20, .50), (.15, .575), (-.15, .575), (-.20, .50)], u, -.03, .44, .018, .12), 'graphite'); m.add(up_rib([(-.165, .30), (.165, .30), (.165, .445), (.115, .515), (-.115, .515), (-.165, .445)], u, .43, .70, .016, .10, lambda s: (np.interp(s, [.43, .70], [1, .72]), np.interp(s, [.43, .70], [1, .66]))), 'pale')
    if not lamp: m.panel(.22, .26, pt(u, .22, .575), R=sit(u, .2), t=.018, mat='pale', c=.04, bolts=True)
    # the light in the lean of it
    a, b = 4.42, min(top - .35, 6.15); m.add(up_rib([(-.021, .31), (.021, .31), (.021, .325), (-.021, .325)], u, a - .03, b + .03, .003, .10, th), 'dark'); m.add(up_rib([(-.0085, .3245), (.0085, .3245), (.0085, .3285), (-.0085, .3285)], u, a, b, .001, .10, th), 'glow_lamp')

def cornice(u0, u1):
    """The ring beam over the windows, with a line of light under its lip."""
    m.add(along([(3.70, -.03), (3.70, .085), (3.735, .200), (3.80, .238), (3.96, .238), (4.03, .20), (4.06, .12), (4.06, -.03)], u0, u1, .012), 'graphite'); m.add(along([(3.80, .236), (3.94, .236), (3.94, .252), (3.80, .252)], u0, u1, .004), 'steel'); m.add(along([(3.692, .040), (3.702, .040), (3.702, .058), (3.692, .058)], u0, u1, .002, caps=False), 'glow_lamp'); m.add(along([(4.02, .10), (4.09, .10), (4.09, .135), (4.02, .135)], u0, u1, .006), 'brass')
    for i, d in enumerate((.055, .10)): m.add(bent(sweep_flat(np.column_stack([np.linspace(u0, u1, int((u1 - u0) / .15) + 2), np.full(int((u1 - u0) / .15) + 2, 4.135 + i * .055), np.full(int((u1 - u0) / .15) + 2, d)]), .022 - i * .006)), ('copper', 'steel')[i])
    n = round((u1 - u0) / BAY * 6); [m.bolts([pt(u0 + (i + .5) * (u1 - u0) / n, 3.87, .252)], sit(u0 + (i + .5) * (u1 - u0) / n, 3.87)[:, 2], .013, .008) for i in range(n)]
def sweep_flat(P, r_, k=10): return sweep(circle(r_, k), P)

def coffers(u, w, k=0, top=6.72):
    """The vault between two ribs: a padded field, a graphite one, then dark plates up to the crown."""
    B = lambda ww, hh, c, s, t, mt, z=.0, b=.008: m.add(bent(big(np.array(octo(ww, hh, c)) + [u, s], t, b, .24, z)), mt)
    wd = w - .30; B(wd, 1.02, .10, 4.74, .030, 'graphite', .02); m.add(bent(padded(u, 4.74, wd - .15, .87)), 'cloth'); [flat(rbox(.022, .014, .010, .002, 1), 'brass', u + x * (wd / 2 - .22), 4.74 + y * .40, .075) for x in (-1, 1) for y in (-1, 1)]
    B(wd, .84, .10, 5.70, .030, 'dark', .02); B(wd - .16, .68, .07, 5.70, .022, 'graphite', .045); m.vent(min(.9, wd * .34), .26, pt(u, 5.70, .066), R=sit(u, 5.70), n=7); [flat(rbox(.16, .016, .006, .002, 1), 'glow_amber', u + x * wd * .30, 5.70, .070) for x in ((-1, 1) if k % 2 else ())]
    if top > 6.3: B(wd, .50, .07, 6.42, .030, 'graphite', .02)
    for s, dd in ((5.235, .055), (6.145, .05)): m.add(along([(s - .035, .0), (s + .035, .0), (s + .035, dd), (s - .035, dd)], u - w / 2 + .10, u + w / 2 - .10, .008), 'gun')
def padded(u, s, w, h):
    """A stitched field of cloth, bulging a little."""
    nx, ny = 22, 12; x, y = np.meshgrid(np.linspace(-1, 1, nx), np.linspace(-1, 1, ny)); z = .0535 + .026 * (1 - np.abs(x) ** 8) * (1 - np.abs(y) ** 8); z -= .010 * (np.exp(-((np.abs(x) - .335) / .03) ** 2)); return grid(np.stack([u + x * w / 2, s + y * h / 2, z], -1), flip=False)

def vault():
    """What closes the hall behind everything: a dark skin inside, another outside."""
    S = np.linspace(3.95, SM, 34); U = np.linspace(-END, END, 150); a, b = np.meshgrid(S, U, indexing='ij'); m.add(toward(warp(grid(np.stack([b, a, np.zeros_like(a)], -1)), W3), C0 + Y * 2), 'dark')
    S = np.linspace(-.4, SM, 40); U = np.linspace(-END - .4, END + .4, 170); a, b = np.meshgrid(S, U, indexing='ij'); p = warp(grid(np.stack([b, a, np.full_like(a, -.34)], -1)), W3); q = p.V[p.T].mean(1); un = unroll(q)
    hole = np.zeros(len(q), bool)
    for k in range(-2, 3): x = np.abs(un[:, 0] - k * BAY); hole |= (x < 1.30) & (un[:, 1] > .45) & (un[:, 1] < 3.68)
    hole |= (np.abs(np.abs(un[:, 0]) - DOOR) < 1.0) & (un[:, 1] < 2.6); T = p.T[~hole]; o = toward(Piece(p.V, T), C0 + Y * 2); m.add(Piece(o.V, o.T[:, ::-1], -o.N), 'hull')
def unroll(P):
    x, y, z = P[:, 0] - CX, P[:, 1], P[:, 2] - CZ; ap = x < 0; r_ = np.where(ap, np.hypot(x, z), np.abs(z)); u = np.where(ap, -np.arctan2(z, -x) * RH, np.where(z < 0, UA + x, -UA - x)); G = np.linspace(-.4, SM, 600); q = np.stack([np.where(G < 0, RH, rho(G)) + .34 * np.interp(G, _s_(), _t1_()), np.where(G < 0, G, hy(G)) - .34 * np.interp(G, _s_(), _t0_())], 1); i = np.argmin((r_[:, None] - q[None, :, 0]) ** 2 + (y[:, None] - q[None, :, 1]) ** 2, 1); return np.stack([u, G[i]], 1)
import parts_lab as pl
def _s_(): return pl._s
def _t0_(): return pl._t[:, 0]
def _t1_(): return pl._t[:, 1]

# ---------------------------------------------------------------- the crown over the table
def crown():
    c = C0; m.add(loop_lathe([(1.60, 4.50), (1.84, 4.50), (1.93, 4.58), (1.93, 4.82), (1.60, 4.82)], 120, .016), 'graphite', c); m.add(loop_lathe([(1.585, 4.52), (1.612, 4.52), (1.612, 4.66), (1.585, 4.66)], 120, .004), 'brass', c); m.add(loop_lathe([(1.66, 4.488), (1.78, 4.488), (1.78, 4.504), (1.66, 4.504)], 120, .003), 'steel', c); m.add(loop_lathe([(1.560, 4.655), (1.575, 4.655), (1.575, 4.672), (1.560, 4.672)], 120, .002), 'glow_lamp', c)
    m.add(lathe([(1.62, 4.70), (1.2, 4.80), (.7, 4.86), (0, 4.88)], 90, 0), 'dark', c); [m.bolts([c + rotm(0, a, 0) @ [0, 4.488, 1.72]], -Y, .014, .009) for a in np.arange(7.5, 360, 15)]
    for i in range(30): a = i * 12; m.add(prism([(.42, 4.78), (1.56, 4.70), (1.56, 4.60), (1.30, 4.60), (.42, 4.70)], .022, .004, 1), 'gun' if i % 3 else 'steel', c, rot=(0, a, 0))
    m.add(lathe([(0, 4.36), (.12, 4.36), (.16, 4.40), (.16, 4.46), (.30, 4.50), (.36, 4.58), (.36, 4.72), (.42, 4.76), (.42, 4.84), (0, 4.84)], 64, .010), 'gun', c); m.add(band(.365, .008, .024, 64, .002), 'brass', c + Y * 4.65); m.add(lathe([(0, 4.330), (.085, 4.330), (.10, 4.345), (.10, 4.37), (0, 4.37)], 40, .005), 'brass', c)
    # the ring lamp hangs from three rods and three cables
    y = 3.42; m.add(loop_lathe([(.900, y - .020), (1.030, y - .020), (1.062, y + .006), (1.055, y + .050), (.985, y + .072), (.915, y + .050)], 140, .007), 'gun', c); m.add(loop_lathe([(1.058, y + .012), (1.068, y + .012), (1.068, y + .032), (1.058, y + .032)], 140, .002), 'brass', c); m.part('glow_halo', c + Y * y); m.add(loop_lathe([(.925, y - .026), (1.005, y - .026), (1.005, y - .018), (.925, y - .018)], 140, .002), 'glow_white', c); m.body()
    for i in range(3):
        a = i * 120 + 30; q = lambda r_, yy: c + rotm(0, a, 0) @ [0, yy, r_]; m.piston(q(.20, 4.44), q(.985, y + .05), .020, .5, 'steel', 'gun'); a = i * 120 + 90; m.add(tube([q(.30, 4.60), q(.985, y + .06)], .0045, 7, 0), 'steel'); m.add(lathe([(0, 0), (.016, 0), (.016, .05), (.008, .062), (0, .062)], 18, .003), 'brass', q(.985, y + .052))
        m.add(hose([q(.12, 4.42), q(.30, 4.22), q(.62, 4.02), q(.88, 3.62), q(.96, y + .06)], .009, 26, 8), 'rubber')
    # two thin hoops that turn about the lamp: where the world is on its way round its star
    for i, (rr, tilt, w) in enumerate(((1.20, 13, .010), (1.34, -21, .008))):
        m.part(f'mv_hoop_{i + 1}', c + Y * (y + .02)); T = rotm(tilt, i * 70, 0); m.add(loop_lathe([(rr - w, -.004), (rr + w, -.004), (rr + w, .004), (rr - w, .004)], 160, .002), 'brass', c + Y * (y + .02), R=T); [m.add(rbox(.003, .010, .03 if k % 6 else .05, .0008, 1), 'brass', c + Y * (y + .02) + T @ rotm(0, k * 15, 0) @ [0, 0, rr], R=T @ rotm(0, k * 15, 0)) for k in range(24)]; b = c + Y * (y + .02) + T @ [rr, 0, 0]; m.add(ball((.036, .024)[i], 26, 16), ('steel', 'copper')[i], b); m.add(band((.050, .036)[i], .004, .006, 40, .001), 'brass', b, R=T @ rotm(20, 0, 14)); m.body()
    # its two bearings on the crown
    for s in (-1, 1): m.add(tube([c + [0, 4.52, s * 1.70], c + [0, 4.20, s * 1.62], c + [0, 3.78, s * 1.42]], .012, 10, .06), 'steel'); m.add(lathe([(0, 0), (.028, 0), (.028, .03), (.018, .045), (0, .045)], 20, .003), 'brass', c + [0, 3.77, s * 1.418])

# ---------------------------------------------------------------- the two end walls
def doorway(u):
    """Where the path comes in: an arch through the wall, armoured on both sides."""
    A = arch(1.66, -.02, 2.44, .03, .46, 96); sg = 1 if u > 0 else -1; z = CZ - sg * RH; Q = np.column_stack([X * sg, Y, Z * sg]); W = lambda p, mt, a=(0, 0, 0), **k: m.add(p, mt, np.array([0, 0, z]) + Q @ np.asarray(a, float), R=Q @ k.pop('turn', np.eye(3)), **k)
    x0, x1 = -1.1, 1.3; edge = np.array([(-1.1 if sg > 0 else -1.3, -.06), (1.3 if sg > 0 else 1.1, -.06), (1.3 if sg > 0 else 1.1, 4.16), (-1.1 if sg > 0 else -1.3, 4.16)]); m.add(toward(rimmed(off(A, .08) + [u, 0], edge + [u, 0], 0., 8), C0 + Y * 2), 'graphite')
    W(framed(A, [(-.0, -.44), (.10, -.44), (.10, .055), (.075, .085), (.03, .085), (.0, .050)], .010), 'graphite'); W(framed(A, [(.095, -.02), (.175, -.02), (.175, .050), (.155, .066), (.115, .066), (.095, .05)], .006), 'steel')
    for d in (-.10, -.22, -.34): W(framed(A, [(-.014, d - .02), (.004, d - .02), (.004, d + .02), (-.014, d + .02)], .005), 'steel')
    W(rbox(.62, .020, .05, .004), 'dark', (0, 2.428, -.03)); W(rbox(.56, .010, .022, .002, 1), 'glow_lamp', (0, 2.415, -.03))
    m.add(bent(big(np.array(octo(1.72, .74, .14)) + [u, 3.17], .034, .010, .24, .01)), 'pale'); m.add(bent(big(np.array(octo(1.44, .50, .09)) + [u, 3.17], .016, .006, .24, .042)), 'graphite'); m.bolts([pt(u + x, 3.17 + y, .046) for x in (-.80, .80) for y in (-.20, .20)], sit(u, 3.17)[:, 2], .013, .009); flat(rbox(.34, .022, .006, .002, 1), 'glow_amber', u, 3.17, .062); [flat(rbox(.02, .30, .012, .003, 1), 'dark', u + x, 3.17, .060) for x in np.arange(-.60, .61, .12) if abs(x) > .2]
    # the dark side of it, towards the ship
    xl, xr = (-2.80, 5.5) if sg > 0 else (-5.5, 2.80); B = np.array([(xl, -2.46), (xr, -2.46), (xr, 4.92), (xl, 4.92)]); h = holed(B, off(A, .06), .10, .006, 96, (0, 1.2), back=True); m.add(h, 'dark', np.array([0, 0, z - sg * .44]) + Q @ [0, 0, -.05], R=Q); h2 = holed(B, off(A, .06), .02, .004, 96, (0, 1.2)); m.add(h2, 'dark', np.array([0, 0, z - sg * .52]), R=Q @ rotm(0, 180, 0))
    W(framed(A, [(.0, -.56), (.13, -.56), (.16, -.53), (.16, -.42), (.0, -.42)], .010), 'steel')

def cores(u0):
    """Towards the bow: three tall glasses with what was drilled out of other worlds."""
    kinds = (('ice', 'graphite', 'ice', 'soil', 'ice', 'ceramic', 'ice'), ('soil', 'leather', 'copper', 'soil', 'graphite', 'leather', 'dark'), ('ceramic', 'soil', 'foil', 'ceramic', 'graphite', 'pale', 'soil')); y1 = 2.62; w0 = CZ - RH; z = w0 + .40; x0 = -2.70
    m.add(prism([(.0, -.02), (.60, -.02), (.60, .08), (.66, .12), (.66, .42), (.60, .52), (.0, .52)], 2.86, .016, 3), 'graphite', (x0, 0, w0), R=np.column_stack([Z, Y, -X])); [m.panel(.86, .24, (x0 + (i - 1) * .93, .27, w0 + .66), R=np.eye(3), t=.018, mat=('graphite', 'pale', 'graphite')[i], c=.04, inset=.03) for i in range(3)]; m.add(rbox(2.7, .010, .014, .002, 1), 'glow_lamp', (x0, .092, w0 + .612))
    for i, x in enumerate((-3.58, -2.70, -1.82)):
        p = np.array([x, 0, z]); m.add(lathe([(0, .50), (.195, .50), (.195, .56), (.170, .585), (.170, .63), (.13, .65), (0, .65)], 40, .006), 'gun', p); m.add(band(.197, .008, .014, 40, .002), 'brass', p + Y * .545); m.add(lathe([(.150, .640), (.150, y1)], 40, 0), 'glass', p); m.part(f'glow_core_{i + 1}', p + Y * .65); m.add(loop_lathe([(.118, .650), (.142, .650), (.142, .660), (.118, .660)], 40, .001), 'glow_white', p); m.body()
        m.part(f'mv_core_{i + 1}', p + Y * .66); y = .665; n = 0
        while y < y1 - .10:
            h = min(g.uniform(.10, .46), y1 - .04 - y); mt = kinds[i][n % 7]; q = crumple(lathe([(0, 0), (.098, 0), (.1, .006), (.1, h - .012), (.098, h - .006), (0, h - .006)], 30, 0), .006, 14, n + i * 9); m.add(q, mt, p + Y * y); y += h; n += 1
        m.add(tube([p + [0, .62, 0], p + [0, y1 + .02, 0]], .012, 8, 0), 'steel'); m.body()
        m.add(lathe([(0, y1 - .02), (.155, y1 - .02), (.176, y1), (.176, y1 + .07), (.12, y1 + .12), (.07, y1 + .14), (.07, y1 + .22), (0, y1 + .22)], 40, .006), 'gun', p); m.add(band(.178, .008, .014, 40, .002), 'brass', p + Y * (y1 + .035)); m.add(tube([p + Y * (y1 + .20), p + Y * 3.62], .036, 14, 0), 'copper'); m.add(lathe([(.036, 3.24), (.075, 3.24), (.075, 3.28), (.055, 3.31), (.036, 3.31)], 22, .004), 'gun', p)
        for a in (40, 140, 270): e = p + rotm(0, a, 0) @ [0, 0, .172]; m.add(tube([e + Y * .56, e + Y * (y1 + .02)], .008, 8, 0), 'steel')
        m.add(bent(big(np.array(octo(.80, 2.30, .10)) + [UA + (x - CX), 1.86], .026, .008, .24, .004)), ('pale', 'graphite', 'pale')[i]); m.add(bent(big(np.array(octo(.62, 2.06, .07)) + [UA + (x - CX), 1.86], .014, .005, .24, .030)), ('pale', 'graphite', 'pale')[i])
        for y in np.arange(.9, 2.5, .2): m.add(rbox(.05, .003, .003, .001, 1), 'brass', p + rotm(0, 40, 0) @ [0, 0, .180] + Y * y, rot=(0, 40, 0))
    m.mark('omni_core', (-2.7, 1.8, z + .60), energy=.60, range=2.4, color='#ffe9cf', fog=.2)

def instruments():
    """Towards the stern: a leaning desk of instruments that listens to whatever is down there."""
    z = CZ + RH; x0 = -2.70; Q = rotm(0, 180, 0); P = lambda x, y, d: np.array([x0, y, z]) + Q @ np.array([x, 0, d], float)
    m.add(prism([(.0, .46), (.60, .46), (.64, .60), (.60, .80), (.30, .98), (.24, 1.02), (.18, 1.86), (.10, 1.94), (.0, 1.94)], 2.62, .016, 3), 'graphite', (x0, 0, z), R=Q @ np.column_stack([Z, Y, -X]))
    sl = math.degrees(math.atan2(.30, .18)); U = Q @ rotm(-90 + math.degrees(math.atan2(.18, .30)), 0, 0); s_ = lambda a, t, h=0: P(0, .89, .45) + U @ np.array([a, t, h], float)
    m.panel(2.46, .30, s_(0, 0), R=U, t=.014, mat='dark', c=.04)
    for i in range(3):
        a = (i - 1) * .84; tl = Q @ rotm(-4, 0, 0); c = P(a, 1.46, .215); SR = oct_soft(.72, .52, .06, .02, 60); m.add(framed(SR, [(-.012, -.02), (.034, -.02), (.034, .030), (.020, .044), (-.004, .030), (-.012, .012)], .006), 'steel', c, R=tl); m.add(big(SR * .985, .012, .002, .2), 'screen', c + tl @ [0, 0, -.010], R=tl); m.add(plate(.66, .46, .003, .04, .001, 1), ('scr_wave', 'scr_orbit', 'scr_bars')[i], c + tl @ [0, 0, .0045], R=tl)
        for k in range(4): q = s_(a - .24 + k * .16, .035, .016); m.add(lathe([(0, 0), (.034, 0), (.034, .006), (.024, .012), (.022, .030), (.017, .034), (0, .034)], 28, .002), 'steel' if k % 2 else 'brass', q, R=U @ look(Z)); m.add(rbox(.003, .018, .001, .0003, 1), 'black', q + U @ rotm(0, 0, k * 47 - 60) @ [0, .008, .0345], R=U @ rotm(0, 0, k * 47 - 60))
        for k in range(6): q = s_(a - .25 + k * .10, -.078, .014); m.add(lathe([(0, 0), (.012, 0), (.012, .005), (0, .005)], 12, .001), 'gun', q, R=U @ look(Z)); m.add(tube([q, q + U @ [0, (.006, -.006)[(k + i) % 2], .026]], .0040, 7, 0), 'steel'); m.add(ball(.0060, 9, 6), 'steel', q + U @ [0, (.007, -.007)[(k + i) % 2], .029])
        status(m, s_(a + .32, .035, .014), U, f'desk_{i + 1}', .05, .012)
    for i in range(7): a = -1.14 + i * .38; m.panel(.33, .16, P(a, 1.80, .195), R=Q @ rotm(-4, 0, 0), t=.012, mat=('graphite', 'pale', 'graphite', 'dark')[i % 4], c=.03, bolts=True)
    m.add(rail([P(-1.26, .575, .665), P(1.26, .575, .665)], .034, .026, .010, 0), 'leather')
    uc = -(UA + 1.6)
    for i in range(3): a = (i - 1) * .92; m.add(bent(big(np.array(octo(.84, 1.62, .12)) + [uc + a, 2.80], .026, .008, .24, .004)), ('graphite', 'pale', 'graphite')[i]); m.add(bent(big(np.array(octo(.64, 1.36, .08)) + [uc + a, 2.80], .014, .005, .24, .030)), ('graphite', 'pale', 'graphite')[i]); m.bolts([pt(uc + a + x, 2.80 + y, .032) for x in (-.37, .37) for y in (-.62, .62)], sit(uc + a, 2.8)[:, 2], .011, .008)
    for i, a in enumerate((-.47, -.40, .44, .50)): m.add(line3([(uc + a, 1.78, .06), (uc + a, 2.4, .06), (uc + a, 3.2, .06), (uc + a, 3.74, .06)], (.024, .014, .030, .016)[i], 12), ('copper', 'steel', 'foil', 'brass')[i]); [flat(rbox(.10, .022, .10, .004), 'gun', uc + a, y, .045) for y in (2.3, 2.95, 3.5)]
    m.mark('omni_desk', P(0, 1.55, .85), energy=.30, range=1.9, color='#ffb978', fog=0)

# ---------------------------------------------------------------- the starboard wall: the cell between two racks
XS = 1.30; FS = facing(-X); sp = lambda a, b, c=0: np.array([XS, b, CZ]) + FS @ np.array([a, 0, c], float)          # a towards the stern, b up, c into the room
def rack(a0, seed):
    """Glass-fronted shelves of what earlier crews of machines brought up: soils, ices, cinders. Nothing alive in here."""
    W, y0, y1, D = 2.62, .50, 2.72, .62; q = np.random.default_rng(seed); O = soft_rect(W, y1 - y0, .12, 72) + [0, (y0 + y1) / 2]; p = lambda a, b, c=0: sp(a0 + a, b, c)
    m.add(framed(O, [(-.0, -.30), (.085, -.30), (.085, .055), (.060, .080), (.02, .080), (.0, .045)], .010), 'steel', p(0, 0), R=FS); m.add(framed(O, [(-.012, -.05), (.004, -.05), (.004, -.020), (-.012, -.020)], .004), 'brass', p(0, 0), R=FS); m.add(disc(O * .995 + [0, .0], -.055), 'glass', p(0, 0), R=FS)
    B = [(W + .1, .04, (0, y0 - .032, -D / 2), 'graphite'), (W + .1, .04, (0, y1 + .032, -D / 2), 'graphite')]; [m.add(rbox(w, h, D, .006, 1), mt, p(*c), R=FS) for w, h, c, mt in B]; [m.add(rbox(.04, y1 - y0 + .1, D, .006, 1), 'graphite', p(s * (W / 2 + .032), (y0 + y1) / 2, -D / 2), R=FS) for s in (-1, 1)]; m.add(rbox(W + .2, y1 - y0 + .2, .06, .006, 1), 'dark', p(0, (y0 + y1) / 2, -D - .03), R=FS)
    for i in range(6): m.panel(W / 6 - .03, .98, p(-W / 2 + (i + .5) * W / 6, y0 + .56, -D), R=FS, t=.014, mat='graphite', c=.03, bolts=False, seam=False); m.panel(W / 6 - .03, .98, p(-W / 2 + (i + .5) * W / 6, y0 + 1.62, -D), R=FS, t=.014, mat='dark', c=.03, bolts=False, seam=False)
    for j, y in enumerate((y0 + .03, y0 + .60, y0 + 1.20, y0 + 1.76)):
        if j: m.add(rbox(W - .02, .022, D - .12, .005), 'gun', p(0, y - .011, -D / 2 - .02), R=FS); m.add(rbox(W - .02, .034, .012, .003), 'brass', p(0, y + .004, -.092), R=FS); m.add(rbox(W - .10, .010, .016, .002, 1), 'glow_lamp', p(0, y - .028, -.13), R=FS)
        a = -W / 2 + .14
        while a < W / 2 - .12:
            k = q.random(); c = q.uniform(-.38, -.24); w = .15
            if k < .10: a += .13; continue
            if k < .55:                                                     # a jar with a lump in it
                h = q.uniform(.17, .27); rr = q.uniform(.052, .066); o = p(a, y, c); m.add(lathe([(0, 0), (rr + .006, 0), (rr + .008, .005), (rr + .008, .030), (0, .030)], 18, .003, n=1), 'gun', o); m.add(lathe([(rr, .030), (rr, h), (rr * .74, h + .020), (0, h + .026)], 18, .004, n=1), 'glass', o); m.add(lathe([(0, h + .020), (rr * .44, h + .020), (rr * .44, h + .040), (0, h + .040)], 12, .003, n=1), 'brass', o); mt = q.choice(['soil', 'leather', 'ice', 'graphite', 'copper', 'ceramic']); m.add(crumple(ball(rr * q.uniform(.50, .72), 14, 9), .016, 26, float(q.uniform(0, 40))), mt, o + Y * (.030 + rr * .55)); w = rr * 2 + .035
            elif k < .82:                                                   # short cores standing in a block
                n = int(q.integers(3, 6)); w = n * .062 + .04; m.add(rbox(w - .02, .06, .15, .006), 'graphite', p(a + w / 2 - .06, y + .03, c), R=FS)
                for i in range(n): o = p(a - .06 + .05 + i * .062, y + .035, c); h = q.uniform(.26, .40); m.add(lathe([(.023, 0), (.023, h)], 12, 0), 'glass', o); m.add(crumple(lathe([(0, 0), (.017, 0), (.017, h * .8), (0, h * .8)], 10, .002, n=1), .003, 30, i + a), q.choice(['ice', 'soil', 'leather', 'ceramic', 'copper']), o); m.add(lathe([(0, h), (.026, h), (.026, h + .022), (0, h + .022)], 12, .003, n=1), ('steel', 'brass')[i % 2], o)
            else:                                                           # a case with a small round window
                w = .27; m.add(prism(octo(.24, .20, .035), .22, .010, 3), q.choice(['pale', 'graphite']), p(a + .075, y + .10, c), R=FS); m.add(loop_lathe([(.045, 0), (.066, 0), (.066, .016), (.045, .012)], 30, .003), 'brass', p(a + .075, y + .10, c + .11), R=FS @ look(Z)); m.add(face(.046, 26), 'screen', p(a + .075, y + .10, c + .116), R=FS @ look(Z)); m.add(rbox(.05, .010, .004, .001, 1), 'amber', p(a + .075, y + .030, c + .112), R=FS)
            a += w
    m.mark(f'omni_rack_{seed}', p(0, y1 - .32, -.22), energy=1.0, range=2.1, color='#ffd9ab', fog=0)
    # drawers below
    for i in range(3): a = (i - 1) * W / 3; m.add(plate(W / 3 - .03, .34, .03, .03, .008), 'graphite', p(a, .25, .03), R=FS); m.add(plate(W / 3 - .16, .20, .012, .02, .004), 'dark', p(a, .25, .046), R=FS); m.add(handle(.22, .030, .008, .012), 'steel', p(a, .30, .052), R=FS); m.add(rbox(.12, .026, .006, .002, 1), 'pale', p(a, .20, .054), R=FS)
def starboard():
    with turned(m, rotm(0, 180, 0), (.5, 0, CZ + lc.WZ[0])): lc.bench(m)
    rack(-3.30, 1); rack(3.30, 2)
    for a, w in ((-1.835, .24), (1.835, .24), (-4.80, .34), (4.80, .34)):
        m.add(prism([(-w / 2, -.05), (w / 2, -.05), (w / 2, 3.32), (-w / 2, 3.32)], .50, .016, 3), 'graphite', sp(a, 0, -.17), R=FS); m.panel(w * .72, 1.10, sp(a, 1.95, .082), R=FS, t=.020, mat='pale', c=.05, inset=0); m.panel(w * .72, .74, sp(a, .92, .082), R=FS, t=.020, mat='graphite', c=.05); m.panel(w * .72, .50, sp(a, 2.86, .082), R=FS, t=.020, mat='graphite', c=.05)
    # the band over the racks, and the half moon of wall above it
    for a in (-3.30, 3.30):
        m.add(prism([(-1.42, 2.84), (1.42, 2.84), (1.42, 3.34), (-1.42, 3.34)], .40, .016, 3), 'graphite', sp(a, 0, -.14), R=FS); [m.panel(.84, .34, sp(a + (i - 1) * .92, 3.09, .062), R=FS, t=.022, mat=('pale', 'graphite', 'pale')[i], c=.06, inset=.04) for i in range(3)]; m.add(rbox(2.5, .010, .018, .002, 1), 'glow_lamp', sp(a, 2.835, .045), R=FS)
        m.add(rbox(2.9, .60, .52, .01, 1), 'dark', sp(a, .18, -.29), R=FS)
    Y_ = np.array([(c, float(np.interp(abs(c), pl._q[::-1, 0], pl._q[::-1, 1]))) for c in np.linspace(-5.0, 5.0, 61)]); top = Y_ + [0, .02]; poly = np.vstack([[(-5.0, 3.30)], [(5.0, 3.30)], top[::-1]]); poly = poly[np.concatenate([[True, True], top[::-1][:, 1] > 3.32])]; m.add(prism(ccw(poly), .10, .008, 1), 'graphite', sp(0, 0, -.16), R=FS)
    for a, w, h, y, mt in ((-2.9, 1.30, .62, 3.72, 'graphite'), (2.9, 1.30, .62, 3.72, 'graphite'), (0, 1.9, .84, 3.98, 'dark'), (-1.55, .95, .84, 3.88, 'pale'), (1.55, .95, .84, 3.88, 'pale')): m.panel(w, h, sp(a, y, -.10), R=FS, t=.03, mat=mt, c=.12, inset=.06)
    m.vent(1.5, .46, sp(0, 3.98, -.055), R=FS, n=9)
    for i, (y, c, rr, mt) in enumerate(((3.46, .10, .060, 'foil'), (3.40, .235, .034, 'brass'), (3.62, .06, .026, 'steel'))): m.add(tube([sp(-5.05, y, c), sp(5.05, y, c)], rr, 16, 0), mt); [m.add(lathe([(rr, -.02), (rr + .014, -.02), (rr + .014, .02), (rr, .02)], 18, .003), 'gun', sp(a, y, c), R=look(Z)) for a in np.arange(-4.4, 4.5, 1.1)]; [m.add(rbox(.05, .04, c + .22, .006), 'gun', sp(a + .06, y - rr - .012, c / 2 - .05), R=FS) for a in np.arange(-4.4, 4.5, 1.1)]
    # everything behind it is shut
    m.add(rbox(.10, 7.4, 11.2, .02, 1), 'dark', (4.62, 1.2, CZ)); m.add(rbox(3.6, .10, 11.2, .02, 1), 'dark', (2.95, 4.94, CZ)); m.add(rbox(3.6, .10, 11.2, .02, 1), 'dark', (2.95, -.62, CZ)); [m.add(rbox(3.6, 5.6, .10, .02, 1), 'dark', (2.95, 2.1, z)) for z in (CZ - 5.45, CZ + 5.45)]
    # the case carrier runs along the band
    y, x = 2.80, .84; m.add(rail([(x, y + .07, 3.05), (x, y + .07, 12.75)], .05, .07, .01, 0), 'steel'); [m.add(rbox(.48, .05, .07, .01), 'graphite', (x + .22, y + .115, z)) for z in np.arange(3.6, 12.6, 1.43)]
    cp = np.array([x, y, 5.0]); m.part('mv_carrier', cp); m.add(prism(octo(.20, .10, .025), .11, .010, 3), 'pale', cp - Y * .02, R=FS); [m.add(lathe([(0, -.014), (.026, -.014), (.026, .014), (0, .014)], 20, .003), 'steel', cp + [dx, .055, dz], R=look(X)) for dx in (-.035, .035) for dz in (-.06, .06)]; m.add(tube([cp - Y * .07, cp - Y * .16], .010, 10, 0), 'steel'); m.add(lathe([(0, -.19), (.054, -.19), (.054, -.17), (.052, -.16), (0, -.16)], 26, .003), 'gun', cp); m.add(lathe([(.044, -.29), (.044, -.19)], 26, 0), 'glass', cp); m.add(lathe([(0, -.31), (.050, -.31), (.052, -.30), (.052, -.288), (0, -.288)], 26, .003), 'gun', cp); m.add(crumple(ball(.024, 12, 8), .012, 40, 3), 'leather', cp - Y * .25); m.body(); m.mark('rail_a', cp * [1, 1, 0] + [0, 0, 3.5]); m.mark('rail_b', cp * [1, 1, 0] + [0, 0, 12.3])

# ---------------------------------------------------------------- put together
with fine(m): floor()
vault()
for k in range(-2, 3):
    window(k, k * BAY)
    with fine(m): coffers(k * BAY, BAY, k)
ledge(-UA, UA); ledge(UA, NAVE, 3); ledge(-NAVE, -UA, 4)
for u in (-UA, -1.5 * BAY, -.5 * BAY, .5 * BAY, 1.5 * BAY, UA): rib(u, 7.02, lamp=abs(abs(u) - UA) < .1)
for u in (-NAVE, NAVE): rib(u, SM + .01, lamp=False)
for sg in (-1, 1): rib(sg * (END - .16), SM + .01)
cornice(-END, END)
with fine(m): [coffers(sg * (UA + 1.6), 3.2, 1, 5.9) for sg in (-1, 1)]; [coffers(sg * DOOR, 2.2, 0) for sg in (-1, 1)]
# the ridge
m.add(rail([(-2.45, 4.80, CZ), (1.35, 4.80, CZ)], .34, .18, .016, 0), 'graphite'); m.add(rail([(-2.45, 4.70, CZ), (1.35, 4.70, CZ)], .16, .03, .006, 0), 'steel'); [m.add(tube([(-2.5, 4.74, CZ + s * .24), (1.35, 4.74, CZ + s * .24)], .030, 12, 0), 'copper' if s > 0 else 'foil') for s in (-1, 1)]
crown(); doorway(DOOR); doorway(-DOOR)
def bare(u0, u1, s0=-.06, s1=4.16): a, b = np.meshgrid(np.linspace(s0, s1, 14), np.linspace(u0, u1, 12), indexing='ij'); return toward(bent(grid(np.stack([b, a, np.zeros_like(a)], -1))), C0 + Y * 2)
for sg in (-1, 1): m.add(bare(sg * UA, sg * NAVE), 'graphite')
cores(UA); instruments(); starboard()
# the two short ways in
def overhead(z0, z1):
    for x, y, rr, mt in ((-.86, 2.98, .10, 'foil'), (-.58, 3.10, .05, 'steel'), (-.30, 3.20, .085, 'dark'), (.06, 3.06, .045, 'brass'), (.34, 3.18, .11, 'graphite'), (.74, 3.02, .06, 'copper')): m.add(tube([(x, y, z0), (x, y, z1)], rr, 16, 0), mt); [m.add(lathe([(rr, -.02), (rr + .014, -.02), (rr + .014, .02), (rr, .02)], 18, .003), 'gun', (x, y, z), R=look(Z)) for z in (z0 + .7, z1 - .7)]
    for z in (z0 + .7, z1 - .7): m.add(rbox(2.1, .06, .08, .010), 'graphite', (0, 2.84, z)); [m.add(rbox(.05, .62, .05, .008), 'graphite', (x, 3.14, z)) for x in (-1.02, 1.02)]
    n = 2; [m.add(plate(3.4, (z1 - z0) / n - .02, .08, .05, .012), 'dark', (0, 3.46, z0 + (i + .5) * (z1 - z0) / n), rot=(90, 0, 0)) for i in range(n)]
for s0, s1, e in ((0, 2.28, 0), (13.52, 16, 1)): [r.skirt(s, s0, s1) for s in (-1, 1)]; [r.wall(s, s0, s1) for s in (-1, 1)]; overhead(s0, s1)
r.lamps([(1, 1.45), (-1, 14.75)])
def footlamp(u, e=1.0): R = sit(u, .2); p = pt(u, .20, .60); m.lamp(p, math.degrees(math.atan2(-R[0, 2], -R[2, 2])), energy=e)
for u in (-UA, UA): footlamp(u, .22)
for s in (-1, 1): m.lamp((1.245, .20, CZ + s * 1.90), 90, energy=.55)
# lamps with a body: two over the working side of the table, one over the cell
for i, s in enumerate((-1, 1)):
    p = np.array([-1.32, 4.18, CZ + s * 1.75]); to = C0 + [.80, .95, s * .34]; d = unit(to - p); m.add(lathe([(0, -.16), (.050, -.16), (.062, -.13), (.066, .03), (.078, .06), (.070, .06), (.056, .0), (0, .0)], 32, .004), 'gun', p, R=look(d)); m.add(face(.056), 'glow_lamp', p + d * .012, R=look(d)); m.add(tube([p - d * .10, p + [.04, .22, 0], p + [.12, .46, s * -.02]], .014, 10, .05), 'steel'); m.add(band(.080, .008, .016, 32, .002), 'brass', p + d * .045, R=look(d)); aim(m, f'spot_table_{i + 1}', p + d * .09, to, energy=5.2, range=7.5, angle=19, color='#ffdcb4', fog=.25)
for i, s in enumerate((-1, 1)):
    p = np.array([-.62, 4.30, CZ + s * 3.3]); to = np.array([1.5, 1.45, CZ + s * 3.3]); d = unit(to - p); m.add(lathe([(0, -.12), (.042, -.12), (.052, -.10), (.055, .03), (.064, .05), (.058, .05), (.046, .0), (0, .0)], 30, .004), 'gun', p, R=look(d)); m.add(face(.046), 'glow_lamp', p + d * .010, R=look(d)); m.add(tube([p - d * .08, p + [-.06, .16, 0], p + [-.10, .40, 0]], .012, 10, .04), 'steel'); aim(m, f'spot_rack_{i + 1}', p + d * .08, to, energy=3.4, range=6, angle=42, color='#ffd9ae', fog=.15, shadow=0)
m.mark('spot_halo', C0 + Y * 3.36, (-90, 0, 0), energy=1.9, range=5.2, angle=66, color='#ffe2bf', fog=.5)
for i, (x, y, z, e, rg) in enumerate(((-8.3, 3.55, 4.6, .40, 3.0), (-8.9, 3.6, 7.9, .40, 3.0), (-8.3, 3.55, 11.2, .40, 3.0), (-4.4, 4.05, 4.4, .42, 3.2), (-4.4, 4.05, 11.4, .42, 3.2), (-.4, 3.9, 7.9, .62, 3.8), (.5, 2.9, 3.9, .45, 2.8), (.5, 2.9, 11.9, .45, 2.8))): m.mark(f'omni_cove_{i + 1}', (x, y, z), energy=e, range=rg, color='#ffbe82', fog=.12)
for i, (u, e) in enumerate(((0, .30), (2 * BAY, .30), (-2 * BAY, .30))): m.mark(f'omni_toe_{i + 1}', pt(u, .12, .72), energy=e, range=2.0, color='#ffb066', fog=0)
# where he may walk
A = [math.radians(a) for a in np.arange(-82.5, 83, 7.5)]; hall = [(-.725, 3.0), (-1.05, 3.12), (-1.25, 3.84), (-4.1, 3.84)] + [(CX - 4.46 * math.cos(a), CZ + 4.46 * math.sin(a)) for a in A] + [(-4.1, 11.96), (-1.25, 11.96), (-1.05, 12.68), (-.725, 12.8)]; wallrun(m, hall); wallrun(m, [(.725, 2.96), (1.20, 3.02), (1.20, CZ - 1.70), (.76, CZ - 1.66), (.76, CZ + 1.66), (1.20, CZ + 1.70), (1.20, 12.78), (.725, 12.84)]); wallrun(m, [(CX + 1.20 * math.cos(a), CZ + 1.20 * math.sin(a)) for a in np.linspace(0, tau, 41)])
# marks
m.mark('table', C0, (0, 0, 0)); m.mark('use_table', C0 + [1.56, 0, 0], (0, 90, 0), label='Take hold of the table'); m.mark('hand_table', C0 + [1.262, .893, -.42], (0, 90, 0)); m.mark('view_table', C0 + [3.3, 2.55, 0], (-20, 90, 0))
m.mark('probe_a', (-3.9, 2.30, CZ), size=[11.6, 5.6, 10.8]); m.mark('probe_b', (0, 1.5, 8), size=[7.0, 5.4, 16.4], intensity=1.3); m.mark('snd_lab', (1.4, 1.4, CZ), cue='hum_lab', db=-6, range=11)
crawlways(m, [(-1.1 + .0, 3.55, 3.10, 'wall'), (-4.3, 3.55, 3.10, 'wall'), (-7.2, 3.50, 4.0, 'wall'), (-8.95, 3.42, 7.9, 'wall'), (-7.2, 3.50, 11.8, 'wall'), (-4.3, 3.55, 12.70, 'wall'), (-1.1, 3.55, 12.70, 'wall')]); crawlways(m, [(XS - .10, 2.60, CZ + a, 'wall') for a in (-4.8, -1.84, 1.84, 4.8)])
# shut the ends: hull round both ways in, and the machines cut back from the door frames
hull(m, 2.30, z0=0., seed=31, lamps=False, wide=(2.72, 5.45)); hull(m, L, z0=13.50, seed=32, lamps=False, wide=(2.72, 5.45)); ends(m, L); regroup(m)
if __name__ == '__main__' and '--nosave' not in sys.argv: m.save()

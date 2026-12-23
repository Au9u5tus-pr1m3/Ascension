"""
A viewing room off the side path: a hushed ribbed way through the wall, then a wide shallow bay that is nearly all window, set deep in the thickness of the hull.
A long low seat, lamps at floor height, one brass telescope. Same model to port (yaw -90) and starboard (yaw 90). z runs outboard, the door is at z 0.
"""
from parts_walk import *
from parts_walk import _head
L = 8; m = Walk('gallery', L, 58); g = m.rng; up = np.array([0, 1., 0]); W = Frame(m); at3 = lambda p, y: np.array([p[0], y, p[1]], float)
P = [np.array(p, float) for p in ((-4.10, 3.72), (-3.50, 6.30), (-1.60, 7.66), (1.60, 7.66), (3.50, 6.30), (4.10, 3.72))]; C = np.array([0, 4.0]); T = [C + (p - C) * [1.055, 1.075] for p in P]; Q = [np.array(p, float) for p in ((-2.35, 3.72), (-2.05, 5.15), (-1.02, 5.80), (1.02, 5.80), (2.05, 5.15), (2.35, 3.72))]          # foot of the glass, its head, and the ring of the roof
Y0, Y1, Y2 = .44, 2.86, 3.50; ZT = 3.66

# ---------------------------------------------------------------- the floor
polyfloor(m, [(-.80, .02), (.80, .02), (.80, ZT), (-.80, ZT)], 0, 0, .92, 'deck'); polyfloor(m, [tuple(p + (C - p) * .035) for p in P], 0, 0, .92, 'deck')
for a, b in zip([C + (p - C) * .80 for p in P], [C + (p - C) * .80 for p in P][1:]): m.add(strut(at3(a, .001), at3(b, .001), .022, .006), 'brass')
m.add(rbox(1.5, .008, .05, .002, 1), 'brass', (0, .001, ZT + .02))

# ---------------------------------------------------------------- walls of upright ribs
def ribs(a, b, y0, y1, step=.165, d=.085, mat='graphite', off=.0):
    """A quiet wall: upright ribs on black, from a to b (x, z). They face the left of the way from a to b."""
    a, b = np.asarray(b, float), np.asarray(a, float); Lw = np.linalg.norm(b - a); f = Frame(m, at3(a, 0), R=np.column_stack([at3((b - a) / Lw, 0), up, np.cross(at3((b - a) / Lw, 0), up)])); m_ = max(2, round(Lw / step)); f.add(block(Lw, y1 - y0, .04), 'dark', (Lw / 2, (y0 + y1) / 2, -.10)); s = Lw / m_
    for i in range(m_): f.add(post(s * .58, y1 - y0, d, .008, 7), mat, ((i + .5) * s, y0, 0)); (f.add(rbox(.007, y1 - y0 - .3, .010, .002, 1), 'brass', ((i + .5) * s, (y0 + y1) / 2, .001)) if i % 4 == 2 else None)
    return f, Lw
for s in (-1, 1):
    # the way in: walls draw together a little, the ceiling comes down, then everything opens
    A, B_ = (s * 1.04, .34), (s * .90, ZT); w = [(A, B_)] if s < 0 else [(B_, A)]
    for a, b in w: ribs(a, b, .30, 2.62)
    for z0, z1 in ((.34, 1.42), (1.45, 2.53), (2.56, ZT)): x0, x1 = np.interp([z0, z1], [.34, ZT], [1.04, .90]); f = Frame(m, (s * (x0 + x1) / 2, 0, (z0 + z1) / 2), R=rotm(0, -90 * s, 0)); f.add(prism([(-(z1 - z0) / 2, -.02), ((z1 - z0) / 2, -.02), ((z1 - z0) / 2, .30), (-(z1 - z0) / 2, .30)], .14, .012, 2), 'graphite', (0, 0, -.02)); f.add(rbox(z1 - z0 - .05, .012, .02, .003, 1), 'brass', (0, .29, .052)); f.panel(z1 - z0 - .24, .15, (0, .13, .05), mat='dark', c=.02, t=.010)
    # the back wall of the bay
    a, b = (s * .90, ZT), (s * 4.12, ZT + .02); a, b = (a, b) if s > 0 else (b, a); f, Lw = ribs(b, a, .30, 3.30) if s > 0 else ribs(b, a, .30, 3.30)
    m.add(rbox(3.1, .30, .16, .012, 2), 'graphite', (s * 2.50, .14, ZT + .05)); m.add(rbox(3.05, .012, .02, .003, 1), 'brass', (s * 2.50, .285, ZT + .135));
    m.add(rail([(s * .90, 0, ZT + .02), (s * .90, 2.36, ZT + .02), (s * .62, 2.60, ZT + .02), (0, 2.60, ZT + .02)], .16, .12, .014, .10, 5), 'graphite')
m.add(rbox(8.3, .24, .22, .02, 2), 'graphite', (0, 3.38, ZT + .06)); m.add(rbox(8.2, .012, .02, .003, 1), 'brass', (0, 3.27, ZT + .165)); ribs((-.92, ZT + .01), (.92, ZT + .01), 2.62, 3.30)
for i, z in enumerate(np.arange(.60, ZT, .50)): y = np.interp(z, [.34, ZT], [2.80, 2.62]); m.add(rail([(-1.06, y - .32, z), (-.72, y, z), (.72, y, z), (1.06, y - .32, z)], .10, .12, .014, .08, 4), 'graphite')
m.add(block(2.4, .04, ZT), 'dark', (0, 2.86, ZT / 2)); m.add(block(2.6, .04, ZT), 'black', (0, 3.0, ZT / 2)); [m.add(block(.04, 5.0, ZT - .02), 'black', (s * 1.22, .9, ZT / 2)) for s in (-1, 1)]; m.add(block(9.6, 6, .04), 'black', (0, 6.5, ZT - .14)); [m.add(block(3.7, 6.2, .04), 'black', (s * 3.05, .6, ZT - .14)) for s in (-1, 1)]
m.add(block(9.4, .05, 5.2), 'black', (0, -.50, 5.9)); m.add(block(2.6, .05, ZT), 'black', (0, -.50, ZT / 2))

# ---------------------------------------------------------------- the great window: five leaning panes and five over them, in deep dark frames
inn = lambda i, y: None
for i in range(5):
    a, b, c, d = at3(P[i], Y0), at3(P[i + 1], Y0), at3(T[i + 1], Y1), at3(T[i], Y1); m.part('glass_bay'); m.add(pane([a, b, c, d]), 'glass'); m.add(pane([d, c, at3(Q[i + 1], Y2), at3(Q[i], Y2)]), 'glass'); m.body(); n = unit(np.cross(b - a, d - a)); n = n if n[2] < 0 or abs(n[2]) < .1 and n @ (at3(C, 1.5) - a) > 0 else -n
    # the sill he can lean on, with a thread of light under its lip
    e = unit(b - a); Lp = np.linalg.norm(b - a); f = Frame(m, (a + b) / 2 * [1, 0, 1], R=np.column_stack([np.cross(up, n * [1, 0, 1] / np.linalg.norm(n * [1, 0, 1])), up, n * [1, 0, 1] / np.linalg.norm(n * [1, 0, 1])])); f.add(prism([(-.16, 0), (.20, 0), (.20, .30), (.27, .36), (.27, .425), (-.16, .455)], Lp + .02, .012, 2), 'graphite', rot=(0, -90, 0)); f.add(rbox(Lp - .10, .008, .012, .002, 1), 'glow_amber', (0, .328, .236)); f.add(rbox(Lp - .06, .020, .30, .006, 2), 'gun', (0, .446, .08)); [f.panel(Lp / k - .10, .19, ((j + .5) * Lp / k - Lp / 2, .15, .20), mat='dark', c=.03, t=.010) for k in (max(1, round(Lp / 1.2)),) for j in range(k)]
    m.add(strut(at3(T[i], Y1), at3(T[i + 1], Y1), .17, .20, bev=.02), 'graphite'); m.add(strut(at3(T[i], Y1) + n * .10 - up * .06, at3(T[i + 1], Y1) + n * .10 - up * .06, .030, .030, bev=.006), 'gun'); m.add(strut(at3(Q[i], Y2), at3(Q[i + 1], Y2), .16, .18, bev=.02), 'graphite')
for i in range(6):                                          # uprights and rafters
    a, b, c = at3(P[i], Y0 - .10), at3(T[i], Y1 + .04), at3(Q[i], Y2 + .02); r_ = at3(C, 0) - at3(P[i], 0); r_ /= np.linalg.norm(r_)
    for p, q in ((a, b), (b, c)): m.add(strut(p, q, .13, .26, r_ if p is a else up, .018), 'graphite'); o = r_ * .135 if p is a else np.array([0, -.135, 0]); m.add(strut(p + o, q + o, .045, .022, r_ if p is a else up, .005), 'gun')
    m.add(prism(octo(.30, .30, .07), .07, .012, 2), 'graphite', b + r_ * .10, R=np.column_stack([np.cross(up, r_), up, r_])); [m.add(_head(.017), 'steel', b + r_ * .138 + np.cross(up, r_) * x + up * y, R=look(r_)) for x in (-.09, .09) for y in (-.09, .09)]
m.add(prism([(p[0], -p[1]) for p in Q][::-1], .08, .012, 2), 'dark', (0, Y2 + .10, 0), rot=(-90, 0, 0)); m.add(prism([(p[0], -p[1]) for p in (C + (q - C) * .72 for q in Q)][::-1], .05, .012, 2), 'graphite', (0, Y2 + .04, 0), rot=(-90, 0, 0)); m.add(spin([(.34, 0), (.40, -.03), (.40, .05), (.34, .05)], 40, .008), 'gun', (0, Y2 - .01, 4.65)); m.add(disc(.335, 40), 'dark', (0, Y2 + .016, 4.65), rot=(180, 0, 0)); m.add(spin([(.296, 0), (.310, 0), (.310, .012), (.296, .012)], 48, .001), 'glow_amber', (0, Y2 + .004, 4.65)); m.add(spin([(0, 0), (.10, 0), (.10, .03), (0, .03)][::-1], 30, .004), 'gun', (0, Y2 - .012, 4.65))

# ---------------------------------------------------------------- outside: the thickness of the hull, seen as a flared well of plates
def flare(a0, a1, b0, b1, nu, nv, mats=('hull', 'hull', 'graphite', 'hull_pale'), p=(.5, .2, .2, .1)):
    """Plates over the slanting face a0-a1 (near the glass) to b0-b1 (at the skin)."""
    a0, a1, b0, b1 = (np.asarray(v, float) for v in (a0, a1, b0, b1))
    for i in range(nu):
        for j in range(nv):
            u0, u1, v0, v1 = i / nu, (i + 1) / nu, j / nv, (j + 1) / nv; q = lambda u, v: (a0 + (a1 - a0) * u) * (1 - v) + (b0 + (b1 - b0) * u) * v; V = [q(u0, v0), q(u1, v0), q(u1, v1), q(u0, v1)]; c = np.mean(V, 0); n = unit(np.cross(V[1] - V[0], V[3] - V[0])); n = n if n @ (np.array([0, 1.4, 7]) - c) > 0 else -n; x = unit(V[1] - V[0]); y = np.cross(n, x); R_ = np.column_stack([x, y, n]); O = [((v - c) @ x, (v - c) @ y) for v in V]; O = O if sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(O, O[1:] + O[:1])) > 0 else O[::-1]; O = [tuple(np.array(o) * (1 - .03 / max(.3, np.linalg.norm(o)))) for o in O]; m.add(prism(O, .14, .025, 2), g.choice(mats, p=p), c + n * g.uniform(-.05, .05), R=R_)
            if g.random() < .35: [m.add(_head(.03), 'steel', c + n * .09 + x * a + y * b, R=look(n)) for a in (-.4, .4) for b in (-.35, .35)]
            if g.random() < .16: m.vent(.7, .4, c + n * .08, R=R_, n=6)
    ov = [a0, a1, b1, b0]; k = np.cross(a1 - a0, b0 - a0); k = unit(k) * (1 if k @ (np.array([0, 1.4, 7]) - a0) > 0 else -1); m.add(Piece([v - k * .16 for v in ov] * 2, [(0, 1, 2), (0, 2, 3), (4, 6, 5), (4, 7, 6)], [k] * 4 + [-k] * 4), 'dark')
# the mouth of the well lies in the hull's own slope, so nothing of it stands out through the skin
TOP, FOOT = (7.4, 5.90, 8.30), (9.0, -5.4, 12.85); m.part('recess'); flare((-5.0, 3.95, 5.0), (5.0, 3.95, 5.0), (-TOP[0], *TOP[1:]), TOP, 8, 3); flare((-5.0, -.55, 5.4), (5.0, -.55, 5.4), (-FOOT[0], *FOOT[1:]), FOOT, 8, 4); [flare((s * 4.75, -.8, 3.6), (s * 4.75, 4.2, 3.6), (s * 9.0, -5.6, 12.9), (s * 7.4, 6.1, 8.3), 5, 5) for s in (-1, 1)]
for s in (-1, 1): m.add(rail([(s * TOP[0], *TOP[1:]), (s * FOOT[0], *FOOT[1:])], .5, .4, .06, 0), 'hull_pale')
A_ = [np.array(q, float) for q in ((-4.75, 3.92, 4.7), (4.75, 3.92, 4.7), (4.75, -.55, 4.9), (-4.75, -.55, 4.9))]; B_ = [np.array(q, float) for q in ((-TOP[0], *TOP[1:]), TOP, FOOT, (-FOOT[0], *FOOT[1:]))]; mid_ = np.array([0, 1.0, 8.0])
for v in (.30, .64):
    q = [a * (1 - v) + b * v for a, b in zip(A_, B_)]; c_ = np.mean(q, 0); q = [p + (c_ - p) * .035 for p in q]
    for i in range(4): a, b = q[i], q[(i + 1) % 4]; n = unit(c_ - (a + b) / 2); m.add(strut(a, b, .30, .20, n, .03), 'graphite'); m.add(strut(a + n * .115, b + n * .115, .06, .04, n, .01), 'gun'); [m.add(rbox(.34, .10, .26, .02, 2), 'gun', a + (b - a) * t + n * .02, R=np.column_stack([unit(b - a), np.cross(n, unit(b - a)), n])) for t in np.linspace(.12, .88, 4)]
for s in (-1, 1):
    for k, (r_, mt) in enumerate(((.085, 'gun'), (.055, 'copper'), (.055, 'gun'))): a = A_[2] * [s, 1, 1] + np.array([-s * (.32 + k * .22), .30, .1]); b = B_[2] * [s, 1, 1] + np.array([-s * (.55 + k * .24), .52, -.1]); m.add(tube([a, b], r_, 14, 0), mt); [m.add(tube([a + (b - a) * (t - .012), a + (b - a) * (t + .012)], r_ * 1.35, 12, 0), 'steel') for t in (.14, .46, .80)]
for x_, y, z in (TOP, FOOT): m.add(rail([(-x_ - .1, y, z), (x_ + .1, y, z)], .4, .5, .06, 0), 'hull_pale')
for x, y, z in ((-6.0, 4.55, 7.2), (6.0, 4.55, 7.2), (-6.4, -2.5, 9.0), (6.4, -2.5, 9.0)): m.add(spin([(.05, 0), (.10, .02), (.10, .10), (.0, .13)], 14, .008), 'graphite', (x, y, z), R=look((-np.sign(x), 0, -.2))); m.add(ball(.06, 14, .6, 90, 180), 'glow_amber', np.array([x, y, z]) + unit((-np.sign(x), 0, -.2)) * .11, R=look((-np.sign(x), 0, -.2)))
m.body()

# ---------------------------------------------------------------- the seat: a long low curve that follows the glass
def arcpts(R_, a0, a1, n, c=(0, 1.75)): t = np.radians(np.linspace(a0, a1, n)); return np.column_stack([c[0] + np.sin(t) * R_, np.zeros(n), c[1] + np.cos(t) * R_])
SA = arcpts(3.05, -31, 31, 26); m.add(sweep(fillet([(-.27, .30), (.27, .30), (.27, .375), (.22, .395), (-.22, .395), (-.27, .375)], .012, 2, True)[0] * [-1, 1], SA), 'graphite')
for k in range(3): t0, t1 = -30.2 + k * 20.2, -30.2 + (k + 1) * 20.2 - .4; pr = fillet([(-.245, .395), (.245, .395), (.262, .430), (.235, .468), (.0, .480), (-.235, .468), (-.262, .430)], .020, 3, True)[0] * [-1, 1]; m.add(sweep(pr, arcpts(3.05, t0, t1, 14)), 'leather')
for t in (-25, -8.4, 8.4, 25): a = math.radians(t); c = np.array([math.sin(a) * 3.05, 0, 1.75 + math.cos(a) * 3.05]); m.add(prism([(-.16, 0), (.16, 0), (.10, .06), (.07, .24), (.17, .31), (-.17, .31), (-.07, .24), (-.10, .06)], .08, .010, 2), 'gun', c, rot=(0, t - 90, 0))
m.add(sweep(np.array([(-.012, -.006), (.012, -.006), (.012, .006), (-.012, .006)]), arcpts(3.29, -30, 30, 26) + [0, .325, 0]), 'glow_amber'); m.solid(join(*[rbox(.62, .48, .56, 0).moved((math.sin(math.radians(t)) * 3.05, .24, 1.75 + math.cos(math.radians(t)) * 3.05), rotm(0, t, 0)) for t in np.linspace(-27, 27, 6)]))
m.mark('sit_bench', (0, .48, 4.84), (0, 180, 0)); m.mark('use_bench', (0, 0, 4.15), (0, 180, 0), label='Sit'); m.mark('view_bench', (0, 1.24, 4.92), (-3, 180, 0)); m.mark('hand_bench', (.5, .49, 4.85), (0, 180, 0))

# ---------------------------------------------------------------- the one instrument: a brass telescope on a turned column
SP = np.array([2.28, 0, 5.78]); HS = 1.36; m.add(spin([(0, .09), (.10, .09), (.16, .05), (.24, .03), (.24, 0)][::-1], 40, .008), 'graphite', SP); [m.add(_head(.018), 'steel', SP + [math.sin(a) * .20, .034, math.cos(a) * .20]) for a in np.linspace(0, tau, 6, endpoint=False)]
m.add(spin([(.052, .06), (.052, .30), (.060, .32), (.060, .36), (.046, .38), (.040, .95), (.056, .98), (.056, 1.06), (.034, 1.08), (.034, 1.16)], 36, .004), 'gun', SP); m.add(spin([(.058, .315), (.066, .32), (.066, .36), (.058, .365)], 36, .002), 'brass', SP); aim_y = 180.0
m.part('mv_scope_yaw', SP + [0, HS - .10, 0]); m.add(spin([(.0, -.10), (.075, -.10), (.075, -.045), (.062, -.03), (.0, -.03)], 36, .004), 'brass', SP + [0, HS - .10, 0]); m.add(spin([(.075, -.062), (.115, -.062), (.115, -.052), (.075, -.052)], 60, .001), 'gun', SP + [0, HS - .10, 0]); [m.add(rbox(.0025, .002, .014 if k % 3 == 0 else .008, .0004, 1), 'pale', SP + [math.sin(k / 36 * tau) * .104, HS - .1505, math.cos(k / 36 * tau) * .104], rot=(0, k * 10, 0)) for k in range(36)]
for s in (-1, 1): m.add(prism([(-.045, -.04), (.045, -.04), (.034, .09), (.030, .13), (-.030, .13), (-.034, .09)], .016, .004, 2), 'gun', SP + [s * .098, HS - .10, 0], rot=(0, 90, 0)); m.add(spin([(0, 0), (.026, 0), (.026, .012), (.018, .020), (0, .020)][::-1], 22, .002), 'brass', SP + [s * .106, HS, 0], R=look((s, 0, 0)))
m.add(prism(octo(.17, .05, .01), .09, .006), 'gun', SP + [0, HS - .125, 0]); O_ = SP + [0, HS, 0]; m.part('mv_scope_tube', O_, parent='mv_scope_yaw'); z = lambda P_: P_; ax = look((0, 0, 1)); tb = lambda pr, mt, seg=44, b=.0025: m.add(spin(pr, seg, b), mt, O_, R=ax)
tb([(.056, -.36), (.056, .52)], 'brass'); tb([(.056, .50), (.074, .53), (.078, .56), (.078, .82), (.072, .84), (.066, .84), (.066, .80)], 'gun'); tb([(.0785, .60), (.083, .605), (.083, .635), (.0785, .64)], 'brass'); tb([(.057, -.05), (.066, -.045), (.066, .045), (.057, .05)], 'gun'); tb([(.057, .30), (.063, .305), (.063, .33), (.057, .335)], 'gun'); tb([(.057, -.33), (.064, -.325), (.064, -.29), (.057, -.285)], 'gun'); tb([(.046, -.50), (.046, -.36)], 'steel'); tb([(.034, -.60), (.050, -.595), (.050, -.50), (.034, -.495)], 'gun'); tb([(.022, -.668), (.040, -.664), (.046, -.63), (.040, -.60), (.030, -.595)], 'rubber'); m.add(disc(.066, 40), 'glass', O_ + [0, 0, .81], R=look((0, 0, 1))); m.add(disc(.024, 24), 'screen', O_ + [0, 0, -.655], R=look((0, 0, -1)))
for s in (-1, 1): m.add(spin([(0, 0), (.012, 0), (.012, .03), (.030, .034), (.030, .056), (0, .058)][::-1], 24, .002), 'brass', O_ + [s * .046, -.01, -.43], R=look((s, 0, 0)))
m.add(tube([O_ + [.0, .085, -.24], O_ + [0, .085, .06]], .015, 14, 0), 'gun'); [m.add(rbox(.010, .034, .022, .003, 1), 'brass', O_ + [0, .068, z_]) for z_ in (-.20, .02)]; m.add(spin([(.012, 0), (.020, .002), (.020, .03), (.012, .034)], 16, .001), 'rubber', O_ + [0, .085, -.27], R=look((0, 0, 1))); m.body()
m.mark('scope_eye', O_ + [0, 0, -.70], (0, 180, 0)); m.mark('scope_front', O_ + [0, 0, .86], (0, 180, 0)); m.mark('use_scope', SP + [0, 0, -1.02], (0, 180, 0), label='Look through'); m.mark('hand_scope', O_ + [.075, .02, -.43], (0, 180, 0)); m.solid(lathe([(.16, 0), (.16, 1.5)], 12, 0), SP)

# ---------------------------------------------------------------- lamps, floor, markers
for z, s in ((1.5, -1), (2.9, 1)): m.lamp((s * (1.0 - .02 * z), .165, z), 90 * s, w=.15, h=.055, energy=.65)
for s in (-1, 1): brick(W, (s * 3.70, 0, 4.05), 0, .20, .055); m.lamp((s * 1.30, .165, ZT + .155), 180, w=.15, h=.055, energy=.55)
floor_solid(m, [(-.84, 0, 0), (.84, 0, 0), (.84, 0, ZT + .1), (-.84, 0, ZT + .1)]); floor_solid(m, [at3(p, 0) for p in P]); IN = [C + (p - C) * .915 for p in P]
for s in (-1, 1): guard_wall(m, [(s * .82, 0, 0), (s * .82, 0, ZT + .14), (s * 3.80, 0, ZT + .20)], 2.4)
guard_wall(m, [(-3.80, 0, ZT + .14)] + [at3(p, 0) for p in IN] + [(3.80, 0, ZT + .14)], 2.4)
m.mark('probe_a', (0, 1.7, 5.0), size=[9.0, 4.4, 7.4]); m.mark('path', (0, 0, 0), pts=[[0, float(z_)] for z_ in np.arange(0, 4.3, .5)]); m.mark('window', (0, 1.8, 7.2))
ways(m, 'a', [(-3.6, .47, 6.05), (-2.6, .47, 6.85), (-1.2, .47, 7.55), (.2, .47, 7.55), (1.5, .47, 7.5)]); ways(m, 'b', [(3.75, .47, 4.4), (3.62, .47, 5.2), (3.3, .47, 6.1)])
fine(hush(m, lambda c, d: c[2] > 7.9 or c[1] > 2.9 or c[1] < .02 or (c[1] < .5 and abs(c[0]) > 1.2))).save()

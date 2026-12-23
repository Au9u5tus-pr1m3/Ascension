"""
The walk through a forward hollow: to port from the door in the side of the hull crossing (z 0) to the gap in the rail of the core crossing (z 44).
Steps down between lit racks, a round landing with a bench at y -3, steps up past a machine, and a long bridge between the towers.
The second flight and the bridge are laid out after Praj's picture of Noah on the stairs (concepts/noah/noah_back_stairs.png): stand on the landing and look up.
The same model serves both sides of the ship; to starboard it is turned round: there z 0 is the gap in the rail and z 44 the door. So both ends are made twice,
mv_head_hull and mv_end_core to port, mv_head_core and mv_end_hull to starboard (mv_: nothing may stand on a part that is not always there, and the crawlers keep off those).
"""
from parts_walk import *
from parts_walk import _head
L = 44; m = Walk('stack_walk', L, 73); g = m.rng; sind = lambda a: math.sin(math.radians(a)); cosd = lambda a: math.cos(math.radians(a)); up = np.array([0, 1., 0]); LOW = -3.0; N = 18; RUN = .30; w = 2.1; hw = w / 2 + .065
v2 = lambda p: np.array(p, float); at3 = lambda p, y: (p[0], y, p[1]); deg = lambda d: math.degrees(math.atan2(d[0], d[1]))

# ---------------------------------------------------------------- the line of the walk, seen from above (x, z)
B = v2((0, 1.75)); C = B + (0, (N - 1) * RUN); D = v2((-2.5, 12.75)); R = 3.05; a2 = 30.0; d2 = v2((sind(a2), cosd(a2))); r2 = v2((-d2[1], d2[0])); E = D + d2 * (R + .02); F = E + d2 * (N - 1) * RUN                        # r2: to the right of someone climbing
u1 = unit(D - C); r1 = v2((-u1[1], u1[0])); a1 = deg(u1); C2 = C + u1 * .55; C3 = D - u1 * R
H = F + r2 * .05 + d2 * .62; I = v2((0, 42.7)); H = v2((1.66, 20.62)); ub = unit(I - H); rb = v2((-ub[1], ub[0])); ab = deg(ub); LB = float(np.linalg.norm(I - H))
q = lambda c, r, x: tuple(c + r * x)

# ---------------------------------------------------------------- 1. the head of the steps, at the hull crossing's door
W0 = Frame(m); deck(W0, B[1] - .02, 2.5, .02, False, .86); [edge_run(m, [(s * 1.315, .30), (s * 1.315, B[1])], 0, -s) for s in (-1, 1)]; edge_run(m, [(-1.315, B[1] - .06), (-hw + .06, B[1] - .06)], kick=False); edge_run(m, [(hw - .06, B[1] - .06), (1.315, B[1] - .06)], kick=False)
W1 = Frame(m, (0, 0, B[1])); steps(W1, N, 1 / 6, RUN, w, 2, -1, 1, (3, 11)); step_solids(m, W1, N, 1 / 6, RUN, w)
for s in (-1, 1):                                          # one rail from the door to the foot of the steps and on to the landing
    foot = C + (s * hw, 0); c2 = C2 + r1 * (-s * hw); c3 = C3 + r1 * (-s * hw); P = [(s * 1.315, 0, .42), (s * 1.315, 0, B[1] - .10), (s * hw, 0, B[1] + .02), (s * hw, LOW, foot[1] + .02), at3(c2, LOW), at3(c3 - u1 * .05, LOW)]; railing(W0, P)
    guard_wall(m, [(s * 1.25, 0, 0), (s * 1.25, 0, B[1]), (s * 1.0, 0, B[1]), (s * 1.0, LOW, foot[1]), at3(C2 - r1 * s * 1.0, LOW), at3(C3 - r1 * s * 1.0, LOW)], 2.2); edge_run(m, [tuple(foot), tuple(c2), tuple(c3)], LOW, s)
slab_solid(m, [(-1.3, -.05), (1.3, -.05), (1.3, B[1]), (-1.3, B[1])])
def door_wall(Q, way, spot):
    """The wall the door stands in: it hides the leaves when they slide apart. Q has its z leading away from the door."""
    for s in (-1, 1):                                          # the wall the door stands in: it hides the leaves when they slide apart
        Q.add(prism([(s * 1.05, -1.25), (s * 2.42, -1.25), (s * 2.42, 3.45), (s * 1.05, 3.45)][::s], .10, .014, 2), 'dark', (0, 0, .20)); Q.panel(1.10, 1.02, (s * 1.76, .62, .25), mat='graphite', c=.08, t=.03, inset=.07, br=.014); Q.panel(1.10, .82, (s * 1.76, 1.62, .25), mat='gun', c=.08, t=.03, inset=.07, br=.014); Q.panel(1.10, .62, (s * 1.76, -.42, .25), mat='graphite', c=.06, t=.03); Q.panel(1.10, .70, (s * 1.76, 2.62, .25), mat='graphite', c=.06, t=.03)
        Q.add(rbox(.13, 4.7, .20, .018, 2), 'graphite', (s * 2.40, 1.1, .26)); Q.add(rbox(.10, 2.75, .15, .014, 2), 'graphite', (s * 1.14, 1.30, .26)); [Q.add(_head(.017), 'steel', (s * 1.14, y, .337), R=LZ) for y in np.arange(.15, 2.6, .40)]; ember(Q, (s * 1.76, 2.10, .262), 0, .50, .026, .030); [Q.add(pole(r, 4.6, 12, 6), mt, (s * (2.22 - j * .15), -1.2, .33)) for j, (r, mt) in enumerate(((.05, 'copper'), (.035, 'dark')))]
    Q.add(prism([(-1.05, 2.58), (1.05, 2.58), (1.05, 3.45), (-1.05, 3.45)], .10, .014, 2), 'dark', (0, 0, .20)); Q.panel(1.9, .34, (0, 3.10, .25), mat='graphite', c=.06, t=.03); Q.add(rbox(4.9, .16, .30, .02, 2), 'graphite', (0, 3.40, .30)); Q.add(prism([(-.62, 0), (.62, 0), (.52, .11), (-.52, .11)], .34, .014, 2), 'graphite', (0, 2.72, .42)); Q.add(quad(1.02, .20), 'glow_lamp', (0, 2.716, .44), rot=(90, 0, 0)); m.dots.append((Q.p((0, 2.68, .46)), Q.d((0, -1., .35)), .16, way)); aim(m, 'spot_' + spot, Q.p((0, 2.66, .46)), Q.p((0, 0, 1.25)), energy=2.2, range=5.5, angle=60, color='#ffc68c', fog=.4)
m.either = (('mv_head_hull', 'mv_end_core'), ('mv_head_core', 'mv_end_hull')); m.part('mv_head_hull'); door_wall(W0, 'a', 'c'); m.part('mv_head_core')
for s in (-1, 1): railing(W0, [(s * 1.5, 0, .02), (s * 1.315, 0, .40)], end=False); edge_run(m, [(s * 1.505, .02), (s * 1.315, .32)], 0, -s); polyfloor(m, [(s * 1.25, .012), (s * 1.44, .012), (s * 1.25, .36)][::s], 0, 0)
m.body()
# ---------------------------------------------------------------- 2. the short way to the landing
P = [q(C, v2((1, 0)), -w / 2), q(C, v2((1, 0)), w / 2), q(C2, r1, -w / 2), q(C3, r1, -w / 2), q(C3 + u1 * .35, r1, 0), q(C3, r1, w / 2), q(C2, r1, w / 2)]; polyfloor(m, P, LOW, a1); slab_solid(m, P, LOW); Wa = Frame(m, at3(C2, LOW), a1); La = float(np.linalg.norm(C3 - C2)); truss(Wa, La, w, 0, (.9, .8, 1.3), 1.0)
brick(Wa, (hw - .13, 0, 1.0), 90); brick(Wa, (-hw + .13, 0, 2.2), 90)

# ---------------------------------------------------------------- 3. the landing, the head of a slim tower
O = Frame(m, at3(D, LOW)); ang = lambda a, r, y=0: np.array([sind(a) * r, y, cosd(a) * r])
def ring_floor(r0, r1, n, off=0, mat='deck_rib'):
    for i in range(n): O.add(subdivide(prism(sector(r0 + .005, r1 - .005, 90 - (i + 1) * 360 / n - off + .22, 90 - i * 360 / n - off - .22, 9), .036, .005, 1), 1), mat, (0, -.018, 0), rot=(-90, 0, 0))
ring_floor(.98, 2.02, 8, 11); ring_floor(2.02, R, 14, 4); O.add(spin([(.97, -.04), (.97, -.004), (.90, .006), (.80, .006), (.78, -.002), (.30, -.002), (.28, .010), (.10, .014)], 72, .003), 'gun'); O.add(spin([(.10, .014), (.0, .014)], 24, 0), 'gun'); O.add(spin([(.875, .0075), (.845, .0075)], 72, 0), 'glow_amber'); [O.add(_head(.016), 'steel', ang(a, .925, .004)) for a in np.arange(0, 360, 30)]; [O.add(rbox(.03, .010, .40, .003, 1), 'steel', ang(a, .54, .001), rot=(0, a, 0)) for a in np.arange(15, 360, 45)]
O.add(spin([(R - .02, -.31), (R + .11, -.31), (R + .11, .025), (R + .03, .025), (R + .03, -.02), (R - .02, -.02)], 120, .012), 'graphite'); O.add(spin([(R + .115, -.23), (R + .13, -.23), (R + .13, -.06), (R + .115, -.06)], 120, 0), 'dark'); [O.add(_head(.016), 'steel', ang(a, R + .13, -.145), R=look(ang(a, 1))) for a in np.arange(0, 360, 7.5)]
for a in np.arange(0, 360, 30): O.add(prism([(.7, -1.55), (.7, -.34), (R + .02, -.34), (R + .02, -.50), (1.55, -.78)], .10, .014, 1), 'graphite', rot=(0, a - 90, 0)); O.add(prism([(.9, -.36), (R - .05, -.36), (R - .05, -.034), (.9, -.034)], .09, .006, 1), 'dark', rot=(0, a - 90, 0))
O.add(spin([(.62, -1.68), (.86, -1.68), (.86, -1.46), (.62, -1.46)], 40, .02), 'gun'); O.add(spin([(.90, -.075), (1.06, -.075), (1.06, -.037), (.90, -.037)], 72, .003), 'dark'); O.add(spin([(R - .5, -.55), (R - .34, -.55), (R - .34, -.34), (R - .5, -.34)], 90, .012), 'graphite'); O.add(spin([(1.7, -.60), (1.84, -.60), (1.84, -.34), (1.7, -.34)], 60, .012), 'graphite')
slab_solid(m, [tuple(D + v2((sind(a), cosd(a))) * R) for a in np.arange(0, 360, 15)], LOW)
GAP = math.degrees(1.13 / R); aE = deg(C - D) % 360; AB = -13.0; HB = 19.5                                 # the bench looks out along AB; HB: half the width of its glass, in degrees
arcs = [(a2 + GAP, aE - GAP), (aE + GAP, 360 + AB - HB), (360 + AB + HB, 360 + a2 - GAP)]
for a, b in arcs:
    P = [ang(t, R + .045) for t in np.linspace(a, b, max(2, int((b - a) / 7) + 1))]; Q = [p + up * 1.04 for p in P]; (O.add(sweep(circle(.043, 16), np.array(Q)), 'brass') if len(Q) > 1 else None); [O.add(spin([(.042, -.015), (.0495, -.012), (.0495, .012), (.042, .015)], 16, 0), 'gun', ang(t, R + .045, 1.04), R=look(np.cross(up, ang(t, 1)))) for t in np.linspace(a + .6, b - .6, max(2, int((b - a) / 11)))]
    for h in (.66, .33): O.add(sweep(circle(.019, 9), np.array([p + up * h for p in P])), 'gun')
    for t in np.linspace(a + .8, b - .8, max(2, round((b - a) / 21) + 1)): stanchion(O, ang(t, R + .045), yaw=t + 90)
for a in (aE - GAP, aE + GAP, a2 - GAP, a2 + GAP): pass
guard_wall(m, [O.p(ang(t, R - .10)) for t in np.linspace(a2 + GAP, aE - GAP, 14)], 2.2); guard_wall(m, [O.p(ang(t, R - .10)) for t in np.linspace(aE + GAP, 360 + a2 - GAP, 26)], 2.2)
# the bay of the bench: glass to look down through, a low rail over it
for k in range(3):
    t0, t1 = AB - HB + k * 13, AB - HB + (k + 1) * 13; p0, p1 = ang(t0 + .5, R + .045), ang(t1 - .5, R + .045); V = [p0 + up * .05, p1 + up * .05, p1 + up * .80, p0 + up * .80]; O.add(pane(V), 'glass')
O.add(sweep(circle(.030, 14), np.array([ang(t, R + .045, .82) for t in np.linspace(AB - HB, AB + HB, 13)])), 'brass'); O.add(sweep(np.array([(-.03, -.03), (.03, -.03), (.03, .03), (-.03, .03)]), np.array([ang(t, R + .045, .045) for t in np.linspace(AB - HB, AB + HB, 13)])), 'graphite')
for t in (AB - HB, AB - HB + 13, AB - HB + 26, AB + HB): O.add(rbox(.030, .80, .050, .006, 1), 'graphite', ang(t, R + .045, .40), rot=(0, t, 0))
# the bench: a folded plate on two feet, worn leather on top
S = Frame(m, O.p(ang(AB, 1.92)), R=rotm(0, AB, 0))         # its +z looks out over the edge
S.add(prism([(-.24, .40), (-.24, .435), (.225, .435), (.262, .405), (.262, .33), (.245, .33), (.245, .395), (.215, .415), (-.24, .415)][::-1], 1.62, .004, 2), 'graphite', rot=(0, -90, 0)); S.add(prism([(-.215, .436), (-.21, .468), (-.18, .478), (.17, .478), (.21, .466), (.222, .440)][::-1], 1.50, .012, 3), 'leather', rot=(0, -90, 0)); [S.add(rbox(.006, .044, .40, .002, 1), 'dark', (x, .458, -.005)) for x in (-.25, .25)]
for x in (-.60, .60): S.add(prism([(-.15, .0), (.15, .0), (.11, .05), (.055, .34), (.13, .41), (-.13, .41), (-.055, .34), (-.11, .05)], .07, .010, 2), 'gun', (x, 0, 0), rot=(0, -90, 0)); S.add(rbox(.16, .018, .42, .006, 1), 'graphite', (x, .009, 0)); [S.add(_head(.013), 'steel', (x + a, .018, b)) for a in (-.055, .055) for b in (-.17, .17)]
ember(S, (0, .355, .27), 0, .30, .022, .010); m.solid(rbox(1.62, .46, .46, 0), S.p((0, .23, 0)), R=S.R)
S.mark('sit_bench', (0, .478, .02), (0, 180, 0)); S.mark('use_bench', (0, 0, 0), (0, 180, 0), label='Sit'); S.mark('view_bench', (0, 1.24, .10), (-9, 180, 0))
for t in (75, 112, 205, 250, 292): brick(O, ang(t, R - .10), t) if t not in (112, 250) else block_lamp(O, ang(t, R - .035, .085), t)

# ---------------------------------------------------------------- 4. the steps of his picture
W2 = Frame(m, at3(F, 0), a2 + 180); steps(W2, N, 1 / 6, RUN, w, 2, -1, 1, (5, 13)); step_solids(m, W2, N, 1 / 6, RUN, w)
f = Frame(m, at3(E, LOW), a2); polyfloor(m, [tuple(D + v2((sind(t), cosd(t))) * R) for t in np.linspace(a2 - 20.4, a2 + 20.4, 9)] + [q(E, r2, -w / 2), q(E, r2, w / 2)], LOW - .001, a2)
# the platform at their head, with a bay to stand aside in, and the start of the bridge
K = [q(F, r2, -w / 2), q(F, r2, w / 2), q(H, rb, w / 2), q(H, rb, -w / 2)]; K1 = F - r2 * (w / 2) ; K2 = K1 - r2 * .55 + d2 * .10; K3 = K2 + d2 * 1.75; K4 = H + ub * 1.55 - rb * (w / 2); PF = [K[1], tuple(K2 + r2 * .02), tuple(K3), tuple(K4), q(H + ub * .0, rb, w / 2)]; PF = [q(F, r2, w / 2), tuple(K1), tuple(K2), tuple(K3), tuple(K4), tuple(H + ub * 1.55 + rb * (w / 2)), q(H, rb, w / 2)]; polyfloor(m, PF, 0, ab); slab_solid(m, PF); edge_run(m, [tuple(K1 - r2 * .04), tuple(K2), tuple(K3), tuple(K4 - rb * .065)], 0, 1)
Rr = [at3(E + r2 * hw, LOW), at3(F + r2 * hw, 0), at3(H + rb * hw, 0), at3(I + rb * hw, 0)]; railing(Frame(m), Rr); Rl0 = [at3(E - r2 * hw, LOW), at3(F - r2 * hw, 0)]; railing(Frame(m), Rl0); Rl = [at3(F - r2 * hw + d2 * .02, 0), at3(K2 - r2 * .0, 0), at3(K3, 0), at3(K4 - rb * .065, 0), at3(I - rb * hw, 0)]; railing(Frame(m), Rl, start=False)
m.part('mv_end_core'); [railing(Frame(m), [at3(I - rb * hw * t, 0), (t * 1.5, 0, 43.98)], start=False) for t in (-1, 1)]; m.part('mv_end_hull'); [railing(Frame(m), [at3(I - rb * hw * t, 0), (t * 1.315, 0, 43.60)], start=False) for t in (-1, 1)]; door_wall(Frame(m, (0, 0, 44), 180), 'b', 'd'); m.body()
guard_wall(m, [at3(E + r2, LOW), at3(F + r2, 0), at3(H + rb, 0), at3(I + rb, 0), (-1.42, 0, 44.05)], 2.2); guard_wall(m, [at3(E - r2, LOW), at3(F - r2, 0), at3(K2 + r2 * .1 + d2 * .1, 0), at3(K3 + r2 * .1 - d2 * .1, 0), at3(K4 + rb * .05, 0), at3(I - rb, 0), (1.42, 0, 44.05)], 2.2)

# ---------------------------------------------------------------- 5. the long bridge
W3 = Frame(m, at3(H, 0), ab); deck(W3, LB, w, 0, False); girder(W3, 1, LB - 1.6, w, 1.6); girder(W3, -1, LB, w, 0); truss(W3, LB - .1, w, .05, (2.7, 1.0, 2.2), 1.38); runs(W3, LB, w, boxes=True); slab_solid(m, [q(H, rb, -w / 2 - .05), q(H, rb, w / 2 + .05), q(I, rb, w / 2 + .05), q(I, rb, -w / 2 - .05)])
PE = [q(I, rb, -w / 2), q(I, rb, w / 2), (-1.44, 44), (1.44, 44)]; polyfloor(m, PE, 0, 0); slab_solid(m, [q(I, rb, -w / 2 - .05), q(I, rb, w / 2 + .05), (-1.5, 44.05), (1.5, 44.05)]); edge_run(m, [tuple(I + rb * hw), (-1.505, 43.98)], 0, -1); edge_run(m, [tuple(I - rb * hw), (1.505, 43.98)], 0, 1)
for i, z in enumerate(np.arange(1.0, LB - .6, 2.42)):       # a line of lamps down one side, as in the picture, and every third on the other
    block_lamp(W3, (-hw + .085, .08, z), -90) if i in (1, 4, 7) else brick(W3, (-hw + .13, 0, z), 90)
    if i % 3 == 2: brick(W3, (hw - .13, 0, z + 1.2), 90)
    for sd in (-1, 1): glowblock(W3, (sd * (w / 2 + .160), -.115, z), -90 * sd, .20, .058, .035) if sd < 0 or z > 1.7 else None          # and one on the outside of each girder: seen from the landing they run away in a line

# ---------------------------------------------------------------- 6. the machine on the left of the steps
Md = E + d2 * 2.62 - r2 * (hw + .20); M = Frame(m, at3(Md, 0), R=rotm(0, deg(r2), 0)); X0, X1 = -2.35, 2.35; Y0, Y1 = -5.7, 1.75          # faces the steps: x runs down them, z towards them
M.add(rbox(X1 - X0, Y1 - Y0, 1.7, .05, 2), 'dark', (0, (Y0 + Y1) / 2, -.90)); cols = [(-1.58, 1.42), (0, 1.56), (1.58, 1.42)]
for x, ww in cols:
    for y0, y1 in ((-5.4, -3.2), (-3.05, -1.75), (-1.40, .38), (.72, 1.55)):
        if x == 0 and y0 == -1.40: continue
        M.panel(ww - .06, y1 - y0 - .06, (x, (y0 + y1) / 2, -.03), mat='graphite' if g.random() < .7 else 'gun', c=.05, t=.04, inset=.09, br=.014); [M.add(_head(.016), 'steel', (x + a * (ww / 2 - .09), y, .010), R=LZ) for a in (-1, 1) for y in np.arange(y0 + .22, y1 - .1, .34)]
for y, h, d in ((-3.12, .16, .20), (-1.575, .30, .26), (.55, .30, .26), (1.70, .20, .20)): M.add(prism([(0, -h / 2), (d - .05, -h / 2), (d, -h / 2 + .04), (d, h / 2 - .02), (d - .03, h / 2), (0, h / 2)], X1 - X0 + .06, .012, 2), 'graphite', (0, y, -.05), rot=(0, 90, 0), scale=(-1, 1, 1)); [M.add(_head(.018), 'steel', (x, y, d - .05), R=LZ) for x in np.arange(X0 + .2, X1, .52)] if h > .2 else None
for x in (-.82, .82): M.add(post(.12, Y1 - Y0 - .1, .16, .014, 9), 'graphite', (x, Y0, .10))
M.add(rackq(1.42, 1.66, 5, 3.0), 'stk_rack', (0, -1.36, -.02)); [M.add(rbox(.05, 1.72, .09, .010, 1), 'gun', (x, -.51, .01)) for x in (-.73, .73)]; M.add(rbox(1.5, .05, .09, .010, 1), 'gun', (0, .33, .01)); M.add(rbox(.025, 1.7, .04, .004, 1), 'gun', (0, -.51, .0)); m.mark('omni_rack', M.p((0, -.45, .55)), energy=.45, range=3.2, color='#ff9f50', specular=.8)
for x, z, r, mt, top in ((-2.02, -.42, .115, 'copper', 9.5), (-1.66, -.62, .075, 'dark', 9.5), (-1.36, -.40, .055, 'copper', 9.5), (1.12, -.50, .09, 'dark', 9.5), (1.42, -.36, .045, 'brass', 9.5), (1.98, -.55, .15, 'dark', 9.5)): M.add(pole(r, top - 1.7, 16, 8), mt, (x, 1.70, z)); [M.add(spin([(r, -.05), (r + .022, -.045), (r + .022, .045), (r, .05)], 16, .006), 'gun', (x, y, z)) for y in np.arange(2.1 + r * 3, top, 1.5)]
M.pipe([(.35, 1.72, -.30), (.35, 3.35, -.30), (.35, 3.95, -1.0), (.35, 3.95, -3.2)], .17, 'copper', bend=.62, clamps=3, fit='gun', sides=20); M.flange((.35, 2.35, -.30), (0, 1, 0), .17, mat='gun', bolts=10, w=.06); M.add(rbox(.9, .5, .5, .03, 2), 'graphite', (.35, 1.95, -.42)); M.panel(.6, .3, (.35, 1.95, -.165), mat='gun', c=.04)
M.add(spin([(.55, -.6), (.72, -.5), (.72, .5), (.55, .6)], 40, .02), 'dark', (-.55, 2.35, -.95), rot=(0, 0, 90)); [M.add(spin([(.72, -.03), (.75, -.03), (.75, .03), (.72, .03)], 40, .006), 'gun', (-.55 + x, 2.35, -.95), rot=(0, 0, 90)) for x in (-.35, 0, .35)]
sb.wheel(sb.F(m, M.p((1.58, -.42, .02)), R=M.R), .15, 'steel', 6, 0); sb.gauge(sb.F(m, M.p((-1.58, -.10, .035)), R=M.R), .11, 'mv_gauge') if hasattr(sb, 'gauge') else None
for nm, yaw, off, ww in (('end', 90, X1 + .0, 1.60), ('end2', -90, -X0 + .0, 1.60), ('back', 180, 1.75, 4.6)):      # its other sides: covers, a duct, a run of pipes, a row of windows
    B_ = Frame(m, M.p((0, 0, -.90) if yaw != 180 else (0, 0, 0)), R=M.R @ rotm(0, yaw, 0)); n_ = 1 if ww < 2 else 3; cw = ww / n_
    for i in range(n_):
        x = (i + .5) * cw - ww / 2
        for y0, y1 in ((-5.4, -3.3), (-3.1, -1.3), (-.78, .75), (.95, 1.6)): B_.panel(cw - .10, y1 - y0 - .06, (x, (y0 + y1) / 2, off), mat=g.choice(['graphite', 'dark', 'gun'], p=[.5, .3, .2]), c=.06, t=.05, inset=.08 if y1 - y0 > 1 else 0, br=.014)
        B_.add(winq(cw - .2, .37, max(4, int(cw / .24)), 2, int(g.integers(40))), 'stk_win', (x, -1.24, off + .008)); [B_.add(slab(cw - .06, .07, .10, .012), 'gun', (x, y, off + .10)) for y in (-1.29, -.82)]
    [B_.add(post(.12, Y1 - Y0, .14, .014, 9), 'graphite', (x, Y0, off + .13)) for x in np.linspace(-ww / 2 + .04, ww / 2 - .04, n_ + 1)]
    [B_.add(pole(r, Y1 - Y0 - .06, 12, 9), mt, (ww / 2 - .22 - j * .17, Y0, off + .17)) for j, (r, mt) in enumerate(((.055, 'copper'), (.04, 'dark')))]
    for y in (Y1 - .06, -3.2): B_.add(slab(ww + .1, .16, .22, .02), 'graphite', (0, y, off + .16))
m.solid(rbox(X1 - X0, 8, 1.7, 0), M.p((0, -1, -.90)), R=M.R)

# ---------------------------------------------------------------- what the game reads
path = [(0, 0, 0), at3(B, 0), at3(C, LOW), at3(C2, LOW), at3(D + (.55, -.2), LOW), at3(E, LOW), at3(F, 0), at3(H + ub * .6, 0), at3(I, 0), (0, 0, 44)]; T = []
for a, b in zip(path, path[1:]): n = max(1, round(np.linalg.norm(np.subtract(b, a)) / .8)); T += [np.add(a, np.subtract(b, a) * k / n) for k in range(n)]
T.append(np.array(path[-1])); m.mark('path', (0, 0, 0), pts=[[round(float(p[0]), 3), round(float(p[2]), 3)] for p in T], ys=[round(float(p[1]), 3) for p in T])
for n_, a, b, rg in (('spot_a', (-.9, 2.7, .30), (0, -1.0, 4.2), 7), ('spot_b', M.p((-1.2, 1.9, .22)), at3(E + d2 * 1.7, LOW + .9), 5.5)): aim(m, n_, a, b, energy=1.5, range=rg, angle=50, color='#ffc78e', fog=.4)
m.mark('snd_racks', (-2.6, -.8, 4.5), cue='hum_archive', db=-7, range=10); m.mark('snd_machine', M.p((0, -.4, .3)), cue='hum_heat', db=-8, range=10)
m.mark('probe_a', (-.6, -1.2, 10.5), size=[9, 8, 21]); m.mark('probe_b', (.8, .8, 32.5), size=[8, 7, 24])
hush(m, lambda c, d: c[1] < (LOW - .05 if c[2] < 15.5 and c[2] > C[1] else -4 if c[2] < 20 else -.06) or c[1] > 1.6)
on = lambda P, y: [(p[0], y, p[1]) for p in P]
ways(m, 'a', on([(-1.315, .8), (-1.315, 1.6)], .032)); ways(m, 'c', [O.p(ang(t, R + .07, .03)) for t in np.arange(aE + GAP + 4, 330, 13)]); ways(m, 'd', [W3.p((-hw, .032, z)) for z in np.arange(1.0, LB - .5, 1.9)]); ways(m, 'e', [W3.p((hw, .032, z)) for z in np.arange(2.4, LB - .5, 1.9)]); ways(m, 'u', [W3.p((.45, -.21, z)) for z in np.arange(2, LB - 1, 2.2)], 'ceiling', (0, -1, 0)); ways(m, 'm', [M.p((x, 1.80, -.2)) for x in (-1.9, -.9, .9, 1.9)])
# up and down the racks of the round tower nearest the walk, measured on its surface. Not the same tower on the two sides of the ship: StackWalk.cs keeps the one that is there
for tag, (cx, cz), an in (('tower_p_', (-4.6, 36.6), (112, 130, 148)), ('tower_s_', (-4.5, 4.6), (102, 120, 138))):
    ring = [(an[0], -2.45, 2.046), (an[0], -1.3, 2.046), (an[0], -.15, 2.046), (an[1], -.15, 2.115), (an[2], -.15, 2.046), (an[2], -1.3, 2.046), (an[2], -2.45, 2.046), (an[1], -2.45, 2.115)]; nn = np.array([(sind(t), 0, cosd(t)) for t, _, _ in ring]); ways(m, tag, [(cx + n[0] * r, y, cz + n[2] * r) for n, (_, y, r) in zip(nn, ring)], 'wall', nn, loop=True)
for i, p in enumerate((W3.p((hw + .06, -.14, 6.2)), W3.p((-hw - .06, -.14, 14.6)), M.p((-1.58, .55, .24)))): m.mark(f'weld_{i + 1}', p)
finish(m, 4.4)

"""The gyroscope: three nested rings round a polished rotor the size of a car, slowly holding the ship's idea of level."""
from kit import *; from dress import *; from parts_shell import hull, tidy, burn, kept, cover, _screw
m = Mod('gyroscope', 14, 11); r = Route(m, [(0, 0), (-.35, 3), (-1.0, 7), (-.35, 11), (0, 14)])
C = np.array([2.2, 2.05, 7.0]); X, Y, Z = np.eye(3)
r.keepout(1, 2.6, 11.4, .0, 9)
r.floor(); r.skirt(-1); r.skirt(1, 0, 2.7); r.skirt(1, 11.3); r.wall(-1); r.wall(1, 0, 2.6); r.wall(1, 11.4); r.frames(4.6, 2.2); r.overhead(n=8); hull(m, 14, 5.62, seed=14); tidy(m, 14)

def trunnion(at, d, r0=.13, part=None):
    m.add(lathe([(0, 0), (r0, 0), (r0, .10), (r0 * .78, .12), (r0 * .78, .22), (r0 * 1.12, .24), (r0 * 1.12, .32), (0, .32)], 36, .008), 'brass', at, R=look(d), part=part); m.add(lathe([(r0 * .8, .115), (r0 * .86, .125), (r0 * .86, .205), (r0 * .8, .215)], 36, .004), 'steel', at, R=look(d), part=part)
    for i in range(8): a = i / 8 * tau; m.add(bolt(.011, .008), 'steel', at + look(d) @ [math.cos(a) * r0 * .95, .32, math.sin(a) * r0 * .95], R=look(d), part=part)
def gimbal(name, R, w, h, axis, parent, ticks=0):
    """A machined ring whose face points along axis."""
    M = look(axis); m.part(name, C, parent=parent); m.add(loop_lathe([(R - w, -h * .42), (R - w * .82, -h / 2), (R - w * .18, -h / 2), (R, -h * .36), (R, h * .36), (R - w * .18, h / 2), (R - w * .82, h / 2), (R - w, h * .42)], 128, .012, n=3), 'steel', C, R=M)
    for s in (-1, 1): m.add(band(R - w * .3, w * .42, .012, 128, .004), 'gun', C + M @ [0, s * (h / 2 + .001), 0], R=M)
    m.add(band(R + .004, .012, h * .5, 128, .004), 'graphite', C, R=M)
    for i in range(24): a = (i + .5) / 24 * tau; m.add(bolt(.013, .009), 'steel', C + M @ [math.cos(a) * (R - w * .16), h / 2, math.sin(a) * (R - w * .16)], R=M)
    for i in range(ticks): a = i / ticks * tau; L = .05 if i % 10 == 0 else .03 if i % 5 == 0 else .018; m.add(rbox(L, .003, .0035, .0008, 1), 'black', C + M @ [math.cos(a) * (R - w * .62), h / 2 + .0085, math.sin(a) * (R - w * .62)], R=M @ rotm(0, -math.degrees(a), 0))
    for k in range(4): a = (k + .5) / 4 * tau; m.add(plate(.16, w * .62, .02, .02, .004), 'pale', C + M @ [math.cos(a) * (R - w / 2), h / 2 + .012, math.sin(a) * (R - w / 2)], R=M @ rotm(0, 90 - math.degrees(a), 0) @ rotm(-90, 0, 0)); m.add(rbox(.02, .004, w * .62, .001, 1), 'amber', C + M @ [math.cos(a + .07) * (R - w / 2), h / 2 + .004, math.sin(a + .07) * (R - w / 2)], R=M @ rotm(0, 90 - math.degrees(a + .07), 0))

gimbal('mv_outer', 1.92, .22, .27, X, None, 240)
for s in (-1, 1): trunnion(C + Z * s * 1.90, Z * s, .15)
A2 = unit([.8, .1, .25]); gimbal('mv_middle', 1.60, .17, .20, A2, 'mv_outer', 180); n2 = unit(np.cross(A2, Z))
for s in (-1, 1): trunnion(C + n2 * s * 1.58, n2 * s, .11)
A3 = unit([.45, .75, -.2]); gimbal('mv_inner', 1.34, .14, .17, A3, 'mv_middle', 120); n3 = unit(np.cross(A3, X))
for s in (-1, 1): trunnion(C + n3 * s * 1.32, n3 * s, .10)
# rotor
m.part('mv_rotor', C, parent='mv_inner'); AR = unit([.35, 1, .1]); MR = look(AR); prof = [(math.sin(t) * .86, -math.cos(t) * .86) for t in np.linspace(.12, math.pi - .12, 40)]; m.add(lathe([(0, prof[0][1])] + prof + [(0, prof[-1][1])], 96, 0), 'gun', C, R=MR)
for i in range(144): a = i / 144 * tau; L = .16 if i % 12 == 0 else .09 if i % 6 == 0 else .045; m.add(rbox(.0045, L, .003, .001, 1), 'brass', C + MR @ [math.cos(a) * .861, 0, math.sin(a) * .861], R=MR @ rotm(0, 90 - math.degrees(a), 0), wear=.2)
m.add(band(.8625, .004, .006, 144, .001), 'brass', C, R=MR)
for y, rr in ((.5, .705), (-.5, .705)): m.add(band(rr + .003, .01, .014, 120, .003), 'dark', C + AR * y, R=MR)
for s in (-1, 1):
    m.add(lathe([(.0, .84), (.20, .84), (.20, .87), (.13, .90), (.13, 1.02), (.09, 1.04), (.09, 1.2), (0, 1.2)], 48, .008), 'brass', C, R=look(AR * s)); m.add(lathe([(.135, .915), (.165, .925), (.165, .985), (.135, .995)], 48, .006), 'steel', C, R=look(AR * s))
m.body()
# pylons that carry the outer ring
for s in (-1, 1):
    zc = 7 + s * 2.55; P = [(-.62, 0), (.62, 0), (.40, 1.25), (.26, 2.1), (.2, 2.42), (-.2, 2.42), (-.26, 2.1), (-.40, 1.25)]
    m.add(prism([(x, y) for x, y in P], .52, .035, 3), 'graphite', (C[0], -.05, zc)); m.add(prism([(x * .8, y * .86 + .12) for x, y in P], .60, .025, 3), 'pale', (C[0], -.02, zc)); m.add(lathe([(0, -.38), (.30, -.38), (.33, -.34), (.33, .34), (.30, .38), (0, .38)], 48, .014), 'steel', C + Z * s * 2.52, R=look(Z)); m.add(lathe([(.2, -.42), (.26, -.42), (.26, .42), (.2, .42)], 48, .01), 'brass', C + Z * s * 2.52, R=look(Z))
    for x in (-.36, .36): m.panel(.3, .62, (C[0] + x * .72, .72, zc - s * .31), rot=(0, 180 if s > 0 else 0, x * 14), mat='pale', amber=.4)
    m.panel(.42, .5, (C[0] - .47, .72, zc), rot=(9, -90, 0), mat='pale', amber=.45); m.piston((C[0] - .75, .1, zc + s * .5), (C[0] - .12, 1.75, zc + s * .28), .07); m.piston((C[0] + .75, .1, zc + s * .5), (C[0] + .12, 1.75, zc + s * .28), .07)
    m.pipe([(C[0] - .55, -.06, zc - s * .5), (C[0] - .55, .5, zc - s * .42), (C[0] - .2, 1.5, zc - s * .34), (C[0] - .2, 2.6, zc - s * .3), (C[0] + .3, 3.6, zc), (C[0] + .3, 4.66, zc)], .03, 'brass', .14, 2)
    for x in (-.75, .75): m.add(prism([(-.13, 0), (.13, 0), (.13, .05), (.07, .19), (-.07, .19), (-.13, .05)], .17, .012, 3), 'gun', (C[0] + x, -.056, zc + s * .5), rot=(0, 90, 0), rnd=.4); [m.add(_screw(.015), 'steel', (C[0] + x + a, -.004, zc + s * .5 + b), rnd=.5) for a in (-.06, .06) for b in (-.105, .105)]
# sprung cradle under the rings: two curved beams, bellows, hoses and the cable tray that feeds it
def ringpt(rad, a, y): return np.array([C[0] - math.cos(a) * rad, y, C[2] + math.sin(a) * rad])
aa = np.radians(np.linspace(-62, 62, 40))
for rad, y, w, h, mt in ((2.42, .62, .30, .20, 'steel'), (2.44, .36, .16, .10, 'graphite'), (2.12, .70, .2, .16, 'graphite'), (2.50, .06, .34, .22, 'graphite')): m.add(rail([ringpt(rad, a, y) for a in aa], w, h, .022, 0), mt)
for a in np.radians(np.linspace(-60, 60, 17)): m.bolts([ringpt(2.33, a, .72), ringpt(2.52, a, .72)], Y, .016, .011)
for i, a in enumerate(np.radians([-50, -34, -17, 2, 18, 35, 51])):
    p = ringpt(2.43, a, .17); yw = math.degrees(-a) - 90
    if i % 2 == 0:
        m.add(coil(.105, .02, 4.2, .055, 9), 'rubber', p); m.add(lathe([(0, 0), (.06, 0), (.06, .3), (0, .3)], 20, .004), 'gun', p)
        for y in (-.03, .24): m.add(lathe([(0, 0), (.145, 0), (.145, .045), (.12, .06), (0, .06)], 32, .007), 'brass', p + Y * y)
    else:
        m.add(prism(octo(.52, .26, .05), .24, .014, 3), 'dark' if i % 4 == 1 else 'pale', p + Y * .13, rot=(0, yw + 0, 0)); m.panel(.4, .17, p + Y * .13 + (p * [1, 0, 1] - C * [1, 0, 1]) / 2.43 * .125, rot=(0, yw + 180, 0), t=.012, mat='pale', amber=.5 if i == 3 else 0)
for k in range(3):
    pts = [ringpt(2.46, a, .13 + k * .055) for a in np.radians(np.linspace(-46, -20, 8))]; m.add(tube(pts, .017, 12, 0), 'steel' if k else 'copper'); [m.flange(q, unit(pts[1] - pts[0]), .02, 'brass', 0, .03) for q in (pts[0], pts[-1])]
for a in np.radians(np.linspace(-58, 58, 9)): m.add(rbox(.09, .52, .3, .016), 'graphite', ringpt(2.2, a, .34), rot=(0, math.degrees(-a), 0))
for q, a in enumerate(np.radians([-40, -8, 26])): p = ringpt(2.69, a, .16); m.lamp(p, math.degrees(math.atan2(-(p[0] - C[0]), -(p[2] - C[2]))) + 180, energy=1.0)
sk = [ringpt(2.70, a, 0) for a in aa]; m.add(rail([p + Y * .03 for p in sk], .05, .14, .012, 0), 'steel'); m.add(rail([p + Y * .27 for p in sk], .06, .07, .012, 0), 'graphite')
# a second set, dark, deep in the hull behind
for rad, ax in ((1.5, unit([1, .2, .3])), (1.25, unit([.6, .8, 0]))): m.add(band(rad, .14, .16, 72, .012), 'dark', (4.9, 2.3, 10.4), R=look(ax))
m.add(lathe([(0, -.7)] + [(math.sin(t) * .7, -math.cos(t) * .7) for t in np.linspace(.1, 3.04, 20)] + [(0, .7)], 40, 0), 'dark', (4.9, 2.3, 10.4))
burn(m, 12)
for k in range(9): x, y, rr = m.rng.uniform(3.9, 5.2), m.rng.uniform(.2, 5), m.rng.choice([.06, .1, .16]); m.add(tube([(x, y, 0), (x, y, 14)], rr, 14, 0), m.rng.choice(['dark', 'graphite', 'foil']))
# ---- the bed it all stands on: one great casting from the edge of the path to the hull, so there is no pit under the machine
add = lambda pc, mt, at=(0, 0, 0), k=.5, **kw: m.add(pc, mt, at, rnd=k, **kw); BY = -.055; za, zb = 2.72, 11.28
E0 = [r.at(q, r.w / 2 + .05) for q in np.linspace(r.z_to_s(za), r.z_to_s(zb), 34)]; add(prism([(p[0], -p[2]) for p in E0] + [(5.52, -zb), (5.52, -za)], .34, .014, 3), 'graphite', (0, BY - .17, 0), rot=(-90, 0, 0), k=.35)
for z in (za - .02, zb + .02): add(rail([(r.at(r.z_to_s(z), r.w / 2 + .05)[0], BY - .10, z), (5.5, BY - .10, z)], .10, .26, .016, 0), 'gun')
def on_bed(x, z): return x > np.interp(z, [p[2] for p in E0], [p[0] for p in E0]) + .12
# deck plates laid on it in rings round the rotor, screwed down, with a shadow gap between them
for r0, r1, n, mts in ((1.78, 2.30, 12, ('deck', 'deck_rib')), (2.80, 3.36, 16, ('deck_rib', 'deck')), (3.40, 4.05, 18, ('deck', 'deck', 'graphite'))):
    for i in range(n):
        a0, a1 = i / n * 360 + .35 / r0 * 2, (i + 1) / n * 360 - .35 / r0 * 2; t = np.radians(np.linspace(a0, a1, 6)); Q = [(C[0] + math.cos(v) * q, C[2] + math.sin(v) * q) for q, vs in ((r1, t), (r0, t[::-1])) for v in vs]
        if any(not on_bed(x, z) or x > 5.35 or z < za + .10 or z > zb - .10 for x, z in Q): continue
        P = [(x, -z) for x, z in Q]; ar = sum(p[0] * q[1] - q[0] * p[1] for p, q in zip(P, P[1:] + P[:1])); add(prism(P if ar > 0 else P[::-1], .030, .005, 2), mts[i % len(mts)], (0, BY + .010, 0), rot=(-90, 0, 0), k=(i * .37) % 1)
        for v in (a0 + 2.2, a1 - 2.2): add(_screw(.011), 'steel', (C[0] + math.cos(math.radians(v)) * (r0 + .06), BY + .024, C[2] + math.sin(math.radians(v)) * (r0 + .06)))
for z0_, z1_ in ((za + .10, 4.35), (9.65, zb - .10)):             # the corners between the path and the rings
    for i in range(5):
        x0 = 1.05 + i * .86
        if x0 + .8 < 5.4 and on_bed(x0 - .1, z0_) and on_bed(x0 - .1, z1_): add(cover(.80, abs(z1_ - z0_) - .42, .030, .06), ('deck_rib', 'graphite', 'deck')[i % 3], (x0 + .40, BY + .012, (z0_ + z1_) / 2 + (.12 if z0_ > 7 else -.12)), rot=(-90, 0, 0), k=.2 * i)
# under the rotor: a coaming, vanes, and a ring of light that shines up into the rings
add(loop_lathe([(1.58, -.02), (1.74, -.02), (1.74, .10), (1.70, .15), (1.62, .15), (1.58, .10)], 72, .012), 'steel', (C[0], BY, C[2])); add(lathe([(1.58, .012), (.42, .012), (.36, .05), (.30, .09), (0, .10)][::-1], 64, .008), 'dark', (C[0], BY, C[2])); add(loop_lathe([(1.40, .014), (1.47, .014), (1.47, .030), (1.40, .030)], 72, 0), 'glow_amber', (C[0], BY, C[2]))
for i in range(24): a = i / 24 * tau; add(rbox(.030, .075, 1.02, .008), 'gun', (C[0] + math.sin(a) * .92, BY + .055, C[2] + math.cos(a) * .92), rot=(0, math.degrees(a), 0), k=(i * .31) % 1)
for i in range(16): a = (i + .5) / 16 * tau; add(_screw(.016), 'steel', (C[0] + math.sin(a) * 1.66, BY + .15, C[2] + math.cos(a) * 1.66))
m.mark('omni_bowl', (C[0], .16, C[2]), energy=.55, range=2.6, color='#ffa850', fog=0)
# ---- where the curved beams end: a cast block at each side that takes all four of them, as heavy as the pylon behind it
BEAMS = ((2.42, .62, .30, .20), (2.44, .36, .16, .10), (2.12, .70, .20, .16), (2.50, .06, .34, .22))
for s in (-1, 1):
    a = math.radians(62 * s); t = np.array([math.sin(a), 0, math.cos(a)]) * s; rad = np.array([-math.cos(a), 0, math.sin(a)]); R = np.column_stack([np.cross(Y, t), Y, t]); su = 1 if np.cross(Y, t) @ rad > 0 else -1; at = lambda u, y, d: C * [1, 0, 1] + rad * u + Y * (y + BY) + t * d
    sec = [(-.40, 0), (.40, 0), (.40, .58), (.33, .80), (.22, .90), (-.24, .90), (-.40, .76)]; sec = [(x * su, y) for x, y in sec]; sec = sec if su > 0 else sec[::-1]
    add(prism(sec, .60, .032, 4), 'pale', at(2.36, .05, .30), R=R, k=.3); add(prism(octo(1.04, .84, .10), .085, .018, 3), 'graphite', at(2.36, .040, .31), R=R @ rotm(-90, 0, 0), k=.6); [add(_screw(.030), 'steel', at(2.36 + u, .083, .31 + d)) for u in (-.45, .45) for d in (-.32, .32)]
    for rb, y, w, h in BEAMS: add(plate(w + .10, h + .10, .06, .030, .010, 3), 'gun', at(rb, y - BY, -.012), R=R, k=.4)
    f = at(2.36 + .402, .42, .31); F = np.column_stack([np.cross(Y, rad), Y, rad]); m.rng, keep_rng = np.random.default_rng(3), m.rng; m.panel(.42, .40, f, R=F, mat='graphite', t=.022, c=.07, inset=.04, br=.012); m.rng = keep_rng
    add(rbox(.045, .64, .006, .002, 1), 'amber', at(2.36 + .401, .36, .055), R=F); add(rail([at(2.02, .60, .56), at(2.02, .60, .86)], .16, .16, .02, 0), 'graphite')
    add(lathe([(0, 0), (.10, 0), (.10, .05), (.085, .065), (.085, .11), (.05, .12), (0, .12)], 32, .006), 'brass', at(2.34, .95, .30)); m.pipe([at(2.34, 1.05, .30), at(2.34, 1.32, .30), at(1.95, 1.62, .52)], .028, 'copper', .12, 1) if False else add(tube([at(2.34, 1.05, .30), at(2.34, 1.30, .30), at(1.80, 1.62, .62)], .028, 12, .14), 'copper')
# the second set, deep in the hull, has legs of its own
for dz in (-1.72, 1.72): add(prism([(-.42, 0), (.42, 0), (.20, 2.55), (-.20, 2.55)], .30, .02, 2), 'dark', (4.9, BY, 10.4 + dz), k=.2)
r.lamps([(-1, 2.0), (-1, 5.4), (-1, 9.0), (1, 12.3)]); m.mark('spot_key', (.3, 4.3, 5.2), euler(rotm(0, 0, 0)), energy=0) if False else None
def aim(name, at, to, **k):
    d = unit(np.asarray(to, float) - at); m.mark(name, at, (math.degrees(math.asin(d[1])), math.degrees(math.atan2(-d[0], -d[2])), 0), **k)
aim('spot_a', np.array([.2, 4.5, 4.6]), C, energy=5.5, range=8, angle=46, color='#ffeedc'); aim('spot_b', np.array([1.2, 4.7, 10.4]), C + [0, -.4, -.4], energy=3.5, range=8, angle=44, color='#ffdcb6'); aim('spot_c', np.array([4.2, .5, 7]), C, energy=1.6, range=5, angle=60, color='#ffc890')
m.mark('probe_a', (.6, 1.9, 7), size=[12, 7, 14]); m.mark('use_gyro', (-.75, 0, 7), (0, -90, 0)); m.mark('hand_gyro', (-.05, .78, 7.05), (0, -90, 0)); m.mark('view_gyro', (-1.25, 1.75, 7), (2, -90, 0), fov=72); m.mark('snd_gyro', C, cue='hum_gyro', db=0, range=16); m.save()

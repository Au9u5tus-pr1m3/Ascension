"""The gyroscope: three nested rings round a polished rotor the size of a car, slowly holding the ship's idea of level."""
from kit import *; from dress import *
m = Mod('gyroscope', 14, 11); r = Route(m, [(0, 0), (-.35, 3), (-1.0, 7), (-.35, 11), (0, 14)])
C = np.array([2.2, 2.05, 7.0]); X, Y, Z = np.eye(3)
r.keepout(1, 2.6, 11.4, .0, 9)
r.floor(); r.skirt(-1); r.skirt(1, 0, 2.7); r.skirt(1, 11.3); r.wall(-1); r.wall(1, 0, 2.6); r.wall(1, 11.4); r.frames(4.6, 2.2); r.overhead(n=8)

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
    m.pipe([(C[0] - .55, .05, zc - s * .5), (C[0] - .55, .5, zc - s * .42), (C[0] - .2, 1.5, zc - s * .34), (C[0] - .2, 2.6, zc - s * .3), (C[0] + .3, 3.6, zc)], .03, 'brass', .14, 2)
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
for z in np.arange(1.4, 13, 1.0): m.add(plate(1.02, 6.4, .1, .06, .012), 'dark', (5.6, 1.8, z), rot=(0, -90, 0))
for k in range(9): x, y, rr = m.rng.uniform(3.9, 5.2), m.rng.uniform(.2, 5), m.rng.choice([.06, .1, .16]); m.add(tube([(x, y, .4), (x, y, 13.6)], rr, 14, 0), m.rng.choice(['dark', 'graphite', 'foil']))
r.lamps([(-1, 2.0), (-1, 5.4), (-1, 9.0), (1, 12.3)]); m.mark('spot_key', (.3, 4.3, 5.2), euler(rotm(0, 0, 0)), energy=0) if False else None
def aim(name, at, to, **k):
    d = unit(np.asarray(to, float) - at); m.mark(name, at, (math.degrees(math.asin(d[1])), math.degrees(math.atan2(-d[0], -d[2])), 0), **k)
aim('spot_a', np.array([.2, 4.5, 4.6]), C, energy=5.5, range=8, angle=46, color='#ffeedc'); aim('spot_b', np.array([1.2, 4.7, 10.4]), C + [0, -.4, -.4], energy=3.5, range=8, angle=44, color='#ffdcb6'); aim('spot_c', np.array([4.2, .5, 7]), C, energy=1.6, range=5, angle=60, color='#ffc890')
m.mark('probe_a', (.6, 1.9, 7), size=[12, 7, 14]); m.mark('use_gyro', (-.75, 0, 7), (0, -90, 0)); m.mark('hand_gyro', (-.05, .78, 7.05), (0, -90, 0)); m.mark('view_gyro', (-1.25, 1.75, 7), (2, -90, 0), fov=72); m.mark('snd_gyro', C, cue='hum_gyro', db=0, range=16); m.save()

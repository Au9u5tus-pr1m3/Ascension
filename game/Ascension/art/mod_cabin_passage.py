"""
The passage outside the cabin: one vast machine cover, and a doorway cut through it. Every pipe has been bent out of its way.
The door itself is the ship's own (art/mod_doors.py), hung by Ark in the middle of the wall at x -1.70. Noah's room lies right behind
that wall, so between z 1.1 and 11.2 nothing in here may reach further to port than x -1.76.
"""
from parts_port import *
from parts_cabin import clip
class Pass(Mod):
    def add(s, piece, mat, at=(0, 0, 0), rot=None, R=None, scale=1.0, part=None, **k):
        q = piece.moved(at, rotm(*rot) if rot is not None else R, scale)
        if (part or s.cur) == 'body' and q.V[:, 0].min() < -1.76 and q.V[:, 2].max() > 1.1 and q.V[:, 2].min() < 11.2: q = clip(q, (-1.76, 0, 0), (1, 0, 0))
        return None if q is None else super().add(q, mat, part=part, **k)
L = 14; m = Pass('cabin_passage', L, 29); r = Way(m, [(0, 0), (-.20, 1.9), (-.74, 4.9), (-.74, 9.1), (-.20, 12.1), (0, 14)], gaps=[(-1, 6.20, 7.80)]); g = m.rng
XF, DZ = -1.53, 7.0; F = facing(X); hp = lambda a, b, c=0: np.array([XF, 0, DZ]) + F @ np.array([a, b, c], float)       # a right (bow), b up from the floor, c into the passage
W2 = 12.5
r.floor(); r.keepout(-1, 3.35, 10.65, -.1, 9); r.keepout(-1, W2 - 1.0, W2 + 1.0, .3, 3.4); r.skirt(-1, 0, r.z_to_s(3.5)); r.skirt(-1, r.z_to_s(10.5)); r.skirt(1); r.keepout(1, 5.6, 8.6, .3, 2.0); r.wall(-1, 0, 3.4); r.wall(-1, 10.6); r.wall(1, 0, 5.6); r.wall(1, 8.6)
DO = np.array([(-.86, -1.12), (.86, -1.12), (.86, .66), (.38, 1.16), (-.38, 1.16), (-.86, .66)]); DC = 1.10; db = lambda a, b, c=0: hp(a, b + DC, c)

# ---------------------------------------------------------------- the cover
m.add(holed(np.array(octo(7.1, 4.3, .55)) + [0, .62], DO, .06, .02, 160), 'graphite', db(0, 0, -.06), R=F)
def field(P, t=.06, mat='pale', am=None, ins=.86, br=.024):
    P = ccw(np.array(P, float)); c = P.mean(0); m.add(prism(c + (P - c) * 1.02, .02, .004, 1), 'dark', hp(0, 0, .0), R=F); m.add(prism(P, t, .02, 3), mat, hp(0, 0, t / 2), R=F)
    if ins: m.add(prism(c + (P - c) * ins, .018, .006), mat, hp(0, 0, t + .004), R=F)
    for v, u, w in zip(P, np.roll(P, 1, 0), np.roll(P, -1, 0)): e = v + unit(unit(u - v) + unit(w - v)) * .095; m.add(lathe([(0, 0), (br * 1.7, 0), (br * 1.7, .012), (br * 1.35, .02), (0, .02)], 24, .004), 'steel', hp(*e, t), R=look(X)); m.bolts([hp(*e, t + .019)], X, br, br * .7)
    if am: m.add(rbox(am[2], am[3], .004, .001, 1), 'amber', hp(am[0], am[1], t + .014), R=F)
field([(1.12, .42), (3.25, .42), (3.25, 1.55), (2.95, 1.88), (1.12, 1.88)], am=(2.95, .62, .34, .05)); field([(-1.12, .42), (-2.2, .42), (-2.2, 1.30), (-1.90, 1.60), (-1.12, 1.60)]); field([(-2.36, .42), (-3.25, .42), (-3.25, 2.6), (-2.36, 2.6)], mat='graphite', am=(-2.8, 2.36, .5, .05)); field([(1.12, 2.52), (3.25, 2.52), (3.25, 3.05), (2.9, 3.36), (1.12, 3.36)], mat='pale'); field([(-.98, 2.74), (.98, 2.74), (.98, 3.36), (-.98, 3.36)], mat='graphite', am=(0, 3.28, .7, .035)); field([(-2.2, 2.80), (-1.12, 2.80), (-1.12, 3.36), (-2.2, 3.36)], mat='pale')
for a, b, w, h in ((1.62, 1.16, .80, .74), (2.48, 1.14, .66, .82), (-1.66, .98, .86, .66)): m.panel(w, h, hp(a, b, .072), R=F, t=.035, mat='graphite', c=.12, inset=.06, amber=.22 if a > 2 else 0, br=.015)
m.vent(.66, .34, hp(1.62, 1.20, .112), R=F, n=9); m.vent(.50, .26, hp(-1.66, 1.05, .112), R=F, n=7); m.add(rail([hp(2.25, .92, .11), hp(2.25, .92, .19), hp(2.65, .92, .19), hp(2.65, .92, .11)], .03, .03, .008, .04), 'steel'); m.add(rail([hp(-2.98, .9, .06), hp(-2.98, .9, .15), hp(-2.98, 1.5, .15), hp(-2.98, 1.5, .06)], .035, .035, .009, .05), 'steel')
for a in (1.34, 3.0): m.add(framed(oct_soft(.20, .20, .05, .01), [(-.035, 0), (.02, 0), (.02, .09), (-.035, .09)], .01), 'steel', hp(a, 3.12, .06), R=F)
for a in np.arange(.9, 3.2, .16): m.add(prism([(-.045, -.03), (.02, -.03), (.045, .03), (-.02, .03)], .004, .001, 1), 'amber', hp(a, .52, .076), R=F) if a > 2.0 else None
# pipes that once ran straight across, cut and carried up and over the door
for i, (y, rr, mt) in enumerate(((2.02, .040, 'gun'), (2.11, .030, 'steel'), (2.19, .050, 'brass'), (2.30, .026, 'steel'))):
    c = .10 + i * .012; up = 2.76 + i * .098; m.pipe([hp(3.4, y, c), hp(1.24 + i * .03, y, c), hp(1.12 + i * .02, up, c), hp(-1.12 - i * .02, up, c), hp(-1.24 - i * .03, y - .28, c), hp(-3.4, y - .28, c)], rr, mt, .12, 0); [m.add(lathe([(rr, -.03), (rr * 1.45, -.03), (rr * 1.45, .03), (rr, .03)], 18, .005), 'graphite', hp(a, y - (.28 if a < 0 else 0), c), R=look(Z)) for a in (3.0, 2.2, 1.55, -1.65, -2.2, -3.0)]; m.add(lathe([(rr, -.03), (rr * 1.45, -.03), (rr * 1.45, .03), (rr, .03)], 18, .005), 'graphite', hp(.3 - i * .1, up, c), R=look(Z))
for a, y in ((3.42, 2.16), (-3.42, 1.88)): m.add(prism(octo(.30, .52, .07), .26, .016, 3), 'graphite', hp(a, y, .10), R=F); m.panel(.22, .40, hp(a, y, .23), R=F, t=.016, mat='pale', c=.04, br=.008, amber=.3 if a > 0 else 0)        # where the pipes go back into the machine
for a in (1.8, 2.6, -1.9, -2.6): m.add(prism(octo(.09, .46, .02), .05, .01), 'dark', hp(a, 2.15 - (.28 if a < 0 else 0), .055), R=F)

# ---------------------------------------------------------------- the doorway: a sill, and the cut edge of the cover, which was never meant to have a hole in it
m.add(rbox(.46, .016, 1.56, .004), 'deck_rib', (-1.70, .004, DZ)); m.add(rbox(.030, .010, 1.60, .003), 'brass', (-1.47, .010, DZ))
for s in (-1, 1): m.add(rail([hp(s * 1.09, 2.60, .012), hp(s * 1.09, .06, .012)], .035, .024, .006, 0), 'steel'); m.bolts([hp(s * 1.09, y, .024) for y in np.arange(.25, 2.6, .39)], X, .010, .006)
ground(m, -2.30, -1.35, DZ - .80, DZ + .80); wallrun(m, [(-1.40, DZ - .80), (-1.84, DZ - .80)]); wallrun(m, [(-1.40, DZ + .80), (-1.84, DZ + .80)])

# ---------------------------------------------------------------- opposite: lungs. Three bellows pumps and a fan, breathing
cz = 7.1; ex = r.edge(1, cz)[0]; m.add(prism([(0, .02), (.0, .52), (.10, .62), (1.2, .62), (1.2, .02)], 3.0, .02, 3), 'graphite', (ex + .06, 0, cz)); [m.panel(.86, .30, (ex + .058, .33, cz + a), R=facing(-X), t=.02, mat='pale' if i % 2 else 'graphite', c=.05, amber=.4 if i == 1 else 0) for i, a in enumerate((-.98, 0, .98))]
def bellows(R0, h, n=9):
    P = [(R0 * .9, 0)]
    for i in range(n): y = h * (i + .5) / n; P += [(R0, y), (R0 * .80, h * (i + 1) / n)]
    return lathe(P, 40, .004)
for i, a in enumerate((-.95, 0, .95)):
    c = np.array([ex + .52, .62, cz + a]); m.add(lathe([(0, 0), (.27, 0), (.27, .05), (.23, .08), (0, .08)], 44, .008), 'steel', c); m.part(f'mv_lung_{i + 1}', c + Y * .08); m.add(bellows(.20, .46), 'rubber', c + Y * .08); m.body(); m.part(f'mv_head_{i + 1}', c + Y * .54); m.add(lathe([(0, 0), (.24, 0), (.25, .015), (.25, .05), (.20, .08), (.08, .10), (.06, .14), (0, .14)], 44, .008), 'pale', c + Y * .54); m.add(lathe([(0, .13), (.028, .13), (.028, .62), (0, .62)], 20, .004), 'steel', c + Y * .54); m.bolts([c + [math.cos(t) * .225, .588, math.sin(t) * .225] for t in np.arange(8) / 8 * tau], Y, .012, .009); m.body()
    for s in (-1, 1): m.add(tube([c + [s * .0 + .0, .06, s * .235], c + [0, 1.42, s * .235]], .016, 12, 0), 'steel')
    m.add(prism(octo(.62, .20, .05), .42, .016, 3), 'graphite', c + [0, 1.50, 0], R=facing(-X)); m.add(lathe([(.03, -.04), (.06, -.04), (.06, .04), (.03, .04)], 24, .005), 'brass', c + Y * 1.39); m.pipe([c + [-.12, 1.60, .12], c + [-.12, 1.82, .12], c + [.25, 1.98, .12], c + [.6, 1.98, .12]], .04, 'foil', .12); m.pipe([c + [.0, .04, .30], c + [-.18, .10, .36], c + [-.18, .62, .40], c + [.2, .80, .42]], .018, 'copper', .06, 1)
m.add(rbox(.1, 3.4, 3.3, .02), 'dark', (ex + 1.15, 1.6, cz)); m.panel(1.1, .5, (ex + 1.09, 1.0, cz - .5), R=facing(-X), t=.03, mat='graphite')
fc = np.array([r.edge(1, 3.2)[0] + .05, 2.62, 3.2]); fan = framed(circle(.27, 48), [(-.02, -.14), (.05, -.14), (.05, .02), (-.02, .02)], .008); FX = facing(-X)
m.add(prism(octo(.86, .74, .12), .30, .018, 3), 'graphite', (fc[0] + .20, fc[1], cz), R=FX) if False else None

# ---------------------------------------------------------------- windows at both ends
for wz in (W2,):
    wp = r.edge(-1, wz) + [-.17, 1.52, 0]; port(m, wp, X, .27, .95, .60, 'steel', 'graphite', 12); mouth(m, wp, X, .95, .74, .27 * 1.60); shaft(m, wp, X, .95, .74, 1.15, 4.55 + wp[0] - .95); m.add(holed(octo(1.72, 1.56, .28), circle(.41, 64), .12, .016, 96), 'graphite', wp - X * .12, R=F); m.add(prism(octo(1.76, .70, .1), .5, .02), 'graphite', wp + [-.30, -.98, 0], R=F); m.add(prism(octo(1.76, 1.1, .12), .5, .02), 'dark', wp + [-.30, 1.30, 0], R=F)
    for a in (45, 135, 225, 315): c, s = math.cos(math.radians(a)), math.sin(math.radians(a)); m.panel(.32, .24, wp + [.002, s * .58, c * .62], R=F, t=.02, mat='pale', c=.05, amber=.4 if a == 135 else 0)
    m.panel(1.2, .40, wp + [-.05, -.96, 0], R=F, t=.02, mat='pale', c=.07, inset=.04)
sealwall(m, 1, 0, L, 4.6); sealwall(m, -1, 0, 5.28, 1.72, t=.06); sealwall(m, -1, 8.72, 11.24, 1.72, t=.06); m.add(rbox(.06, 2.0, 3.5, .008, 1), 'dark', (-1.72, 3.66, 7.0)); m.add(rbox(.06, 2.4, 3.5, .008, 1), 'dark', (-1.72, -1.28, 7.0)); sealwall(m, -1, 11.25, L, 4.6, holes=[(wp[2], 1.52, 1.22)]); [m.add(rbox(3.06, 7.2, .1, .01, 1), 'dark', (-3.17, .9, z)) for z in (11.31,)]; m.add(rbox(.10, 7.2, .08, .006, 1), 'dark', (-1.715, .9, 11.252), rnd=.4); m.add(rbox(6.74, .1, L, .02, 1), 'dark', (1.61, 4.1, L / 2)); m.add(rbox(3.4, .1, 2.8, .02, 1), 'dark', (-3.4, 4.1, 12.6)); burn(m, 1); hull(m, 11.28, 4.6, -2.42, 4.0, 0, sides=(), roof=False, wide=(1.70, 4.55), seed=71); hull(m, L, 4.6, -2.42, 4.0, 11.30, sides=(), roof=False, wide=(4.55, 4.55), seed=72, lamps=False); tidy(m, L); m.add(prism([(-2.1, 3.35), (-1.2, 3.35), (-.4, 3.9), (-.4, 4.2), (-2.1, 4.2)], 7.8, .03), 'dark', (0, 0, 7))
r.frames(3.1, 3.2, 3.4); r.frames(3.1, 10.75, 11); r.overhead(n=7)
r.lamps([(1, 1.4), (-1, 3.55), (1, 5.35), (1, 9.0), (-1, 10.7)]); [m.lamp(hp(s * 1.27, .20, .045), -90, energy=.8) for s in (-1, 1)]
aim(m, 'spot_a', (ex - .25, 2.55, 7.1), (ex + .6, .9, 7.1), energy=1.7, range=3.6, angle=50, color='#ffdcb4'); m.add(lathe([(0, .08), (.045, .08), (.055, .0), (.045, .0), (.035, .02), (0, .02)], 24, .004), 'graphite', (ex - .25, 2.57, 7.1)); m.add(face(.04), 'glow_lamp', (ex - .25, 2.58, 7.1), R=look(-Y)); m.add(tube([(ex - .25, 2.62, 7.1), (ex - .25, 3.2, 7.1), (ex, 3.5, 7.1)], .014, 8, .1), 'dark'); aim(m, 'spot_b', (-.3, 3.2, 5.0), hp(1.9, 1.2), energy=1.8, range=5, angle=46, color='#ffe0be'); m.add(lathe([(0, .08), (.05, .08), (.06, .0), (.05, .0), (.04, .02), (0, .02)], 24, .004), 'graphite', (-.3, 3.22, 5.0)); m.add(face(.045), 'glow_lamp', (-.3, 3.23, 5.0), R=look(-Y))
m.mark('probe_a', (-.3, 1.8, 7), size=[7, 6, 14]); m.mark('snd_lungs', (ex + .4, 1, cz), cue='hum_vault', db=-9, range=8); m.mark('door', (-1.70, 0, DZ), (0, 90, 0)); m.mark('use_window', r.edge(-1, W2) + [.42, 0, 0], (0, 90, 0), label='Look out')
P = lambda z, side, y, x=0: r.at(r.z_to_s(z), side * (r.w / 2 + x), y)
crawlways(m, [(*P(z, 1, .36, .12), 'wall') for z in (.9, 2.8, 4.8, 9.2, 11.0, 13.2)]); crawlways(m, [(*hp(a, y, .13), 'wall') for a, y in ((3.1, .30), (1.9, .32), (1.2, 2.0), (0, 2.9), (-1.4, 2.9), (-2.8, 2.7))])
m.save()

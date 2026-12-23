"""Heat exchange: the path bends round a great finned drum. Fat lagged ducts climb over it, and a wall of valves
decides which way the ship's waste heat goes."""
from kit import *; from dress import *; from parts_starboard import *
m = Mod('heat_exchange', 14, 57); g = m.rng; r = Route(m, [(0, 0), (.05, .7), (.62, 3.0), (.98, 5.4), (.98, 8.6), (.62, 11.0), (.05, 13.3), (0, 14)]); s_ = r.z_to_s; W = F(m)
r.keepout(-1, s_(1.65), s_(12.35)); r.keepout(1, s_(.5), s_(9.35)); r.keepout(1, s_(10.1), s_(12.7)); r.floor(); r.skirt(-1, 0, s_(1.8)); r.skirt(-1, s_(12.2)); r.skirt(1); r.wall(-1); r.wall(1); r.overhead(n=6)
seal(m, 14, open_=[(1, 10.15, 12.65, 1.70)]); bulkhead(m, 14)

# ================================================================ the drum, port side
C = np.array([-3.55, 0, 7.0]); RD = 2.86; A0, A1 = -26, 206       # azimuths from +z towards +x
def az(p, rad, y=0): a = math.radians(p); return C + [math.sin(a) * rad, y, math.cos(a) * rad]
def face(p, rad=RD, y=0, part=None): return F(m, az(p, rad, y), rot=(0, p, 0), part=part)      # +z outwards, +x along the rim
def rim(prof, mat, a0=A0, a1=A1, seg=110, b=.01): m.add(loop_lathe(prof, seg, b, a1 - a0), mat, C, R=rotm(0, a0, 0))
def arc(rad, y, a0=A0, a1=A1, n=72): return [az(p, rad, y) for p in np.linspace(a0, a1, n)]
# apron: a brushed steel skirt in facets, with bolted joints
for i, a in enumerate(np.arange(A0, A1 - 1, 17.5)):
    e = a + 17.5 - .35; mt = 'steel' if i % 3 != 2 else 'gun'; rim([(RD - .02, -.06), (RD + .24, -.06), (RD + .24, .10), (RD + .14, .30), (RD + .12, .66), (RD - .02, .86), (RD - .30, .90), (RD - .30, -.06)], mt, a, e, 14, .012); f = face(a + .2, RD + .13, 0)
    f.add(prism([(-.05, .16), (.05, .16), (.05, .70), (-.05, .70)], .05, .012, 3), 'graphite', (0, 0, -.012), rot=(0, 0, 0)); f.bolts([(0, v, .014) for v in (.22, .42, .62)], r=.016)
    f2 = face(a + 8.6, RD + .125, .47)
    if i % 2 == 0: f2.panel(.52, .26, (0, .0, .0), rot=(3, 0, 0), mat='steel', t=.012, seam=True, c=.04)
    if i in (2, 5): f2.add(rbox(.035, .30, .006, .002, 1), 'amber', (-.30, .02, .012), rot=(2, 0, 8))
rim([(RD + .235, .015), (RD + .26, .015), (RD + .26, .07), (RD + .235, .07)], 'steel'); rim([(RD - .06, .885), (RD + .015, .875), (RD + .015, .925), (RD - .06, .94)], 'steel')
# finned body: thin plates standing on end, wrapped in rails
R1 = RD - .30; m.add(lathe([(0, .7), (R1 - .20, .7), (R1 - .20, 3.9), (0, 3.9)], 96, .01), 'dark', C)
fin = prism([(-.11, 0), (0, 0), (.012, .02), (.012, 2.86), (0, 2.90), (-.11, 2.90)], .0045, .0012, 1)
for i, p in enumerate(np.arange(A0, A1, .86)): m.add(fin, 'gun' if i % 9 else 'steel', az(p, R1 - .01, .94), rot=(0, p - 90, 0), wear=.7)
def rail_set(y, n=2, rad=R1 + .045): [m.add(tube(arc(rad + (.0 if k % 2 == 0 else .012), y + k * .052), .020, 10, 0), 'steel') for k in range(n)]
for y in (1.02, 1.42, 1.86, 2.30, 2.74, 3.18): rail_set(y, 3 if y in (1.86, 2.74) else 2)
for k, p in enumerate(np.arange(A0 + 5, A1, 17.5)):     # standards that clamp the rails, brass and pale by turns
    f = face(p, R1 + .03, 0); f.add(rbox(.085, 3.0, .06, .012), 'graphite', (0, 2.42, -.02))
    for y in (1.05, 1.45, 1.91, 2.33, 2.79, 3.21): f.add(prism(octo(.17, .16, .03), .10, .014, 3), 'pale' if (k + int(y * 3)) % 3 else 'graphite', (0, y, .05)); f.bolts([(0, y + .04, .10)], r=.013); f.add(rbox(.19, .035, .06, .006), 'brass', (0, y - .10, .04))
f_top = rim([(R1 - .2, 3.84), (R1 + .16, 3.84), (R1 + .20, 3.90), (R1 + .20, 4.15), (R1 - .2, 4.15)], 'graphite')
# manifold blocks with brass unions, and swan-necked pipes running into them
def manifold(p, y, n=3, flip_=1):
    f = face(p, R1 + .08, y); f.add(prism(octo(.17, .13 * n + .06, .025), .16, .016, 3), 'pale', (flip_ * .13, 0, .06)); f.bolts([(flip_ * .165, v, .14) for v in (-.05 * n, .05 * n)], r=.014)
    for i in range(n): v = (i - (n - 1) / 2) * .115; f.add(prism(octo(.16, .098, .018), .17, .012, 3), 'steel', (-.02 * flip_, v, .07)); f.add(rbox(.004, .09, .172, .001, 1), 'black', (-.05 * flip_, v, .07)); union(f, (-flip_ * .10, v, .08), (-flip_, 0, 0), .024, L=2.8)
    L = [face(p - flip_ * a, R1 + .10, 0) for a in (3.4, 7.2, 10.2, 24)]
    for i in range(n):
        v = y + (i - (n - 1) / 2) * .115; d = -.26 + i * .015; P = [f(-flip_ * .16, v - y, .08), L[0](0, v, .06), L[1](0, v + d, .04), L[2](0, v + d, .03)] + [face(p - flip_ * a, R1 + .12, v + d)(0, 0, 0) for a in np.linspace(12, 34, 10)]; m.add(tube(P, .022, 12, .10), 'steel')
        union(F(m), P[-1], P[-1] - P[-2], .024, L=2.0)
    f.add(prism(octo(.20, .17, .03), .15, .016, 3), 'pale', (flip_ * .10, -.40, .05)); f.bolts([(flip_ * .13, -.42, .125)], r=.018); f.add(prism(octo(.24, .20, .04), .14, .018, 3), 'pale', (flip_ * .06, .46, .06)); f.bolts([(flip_ * .02, .50, .13), (flip_ * .10, .42, .13)], r=.013)
manifold(66, 1.66, 3, 1); manifold(118, 1.62, 3, 1); manifold(47, 2.52, 2, -1); manifold(132, 2.50, 3, -1); manifold(92, 2.95, 3, 1)
# circulation pumps in the two pockets where the drum curves away from the path
def pump(at, yw, k=1.0, mt='pale'):
    f = F(m, at, rot=(0, yw, 0)); f.add(prism(octo(1.30, .62, .08), .14, .018, 3), 'graphite', (0, .02, 0), rot=(-90, 0, 0)); f.bolts([(x, .09, z) for x in (-.56, .56) for z in (-.22, .22)], Y, .018, .012)
    f.add(lathe([(0, -.15), (.26, -.15), (.32, -.10), (.34, 0), (.32, .10), (.26, .15), (0, .15)], 56, .02), mt, (-.34, .50, 0), R=LX); f.add(loop_lathe([(.335, -.035), (.375, -.035), (.375, .035), (.335, .035)], 56, .008), 'steel', (-.34, .50, 0), R=LX); [f.add(bolt(.015, .012), 'steel', (-.305, .50 + math.cos(a) * .355, math.sin(a) * .355), R=LX) for a in np.linspace(0, tau, 14, endpoint=False)]
    f.add(lathe([(.10, 0), (.13, 0), (.13, .30), (.17, .32), (.17, .37), (.10, .37)], 36, .006), 'steel', (-.34, .80, .10)); f.add(tube([(-.34, 1.14, .10), (-.34, 1.42, .10), (-.34, 1.42, -.9)], .085, 20, .22, 12), 'steel'); f.flange((-.34, 1.19, .10), (0, 1, 0), .085, 'steel', 8, .04); f.flange((-.34, 1.42, -.28), (0, 0, 1), .085, 'steel', 8, .05); f.add(lathe([(0, 0), (.16, 0), (.19, .03), (.19, .05), (.13, .08), (.13, .28), (0, .28)], 40, .008), 'brass', (-.49, .50, 0), R=look(-X)); f.add(tube([(-.76, .50, 0), (-1.0, .50, 0), (-1.0, .50, -.8)], .085, 20, .2, 12), 'steel'); f.flange((-.80, .50, 0), (1, 0, 0), .085, 'brass', 8, .04)
    f.add(lathe([(0, .16), (.12, .16), (.14, .20), (.14, .26), (.20, .28), (.215, .31), (.215, .80), (.19, .85), (0, .86)], 48, .010), 'graphite', (-.34, .50, 0), R=LX); [f.add(rbox(.46, .010, .040, .003, 1), 'graphite', (.215, .50 + math.cos(a) * .225, math.sin(a) * .225), rot=(math.degrees(a) + 90, 0, 0)) for a in np.linspace(0, tau, 26, endpoint=False)]; f.add(band(.224, .012, .03, 48, .004), 'brass', (-.03, .50, 0), R=LX); f.add(prism(octo(.26, .16, .03), .12, .012, 3), 'pale' if mt != 'pale' else 'graphite', (.18, .74, 0), rot=(-90, 0, 0)); [f.add(prism([(-.13, 0), (.13, 0), (.08, .22), (-.08, .22)], .16, .012), 'graphite', (x, .08, 0), R=SIDE) for x in (-.02, .38)]
    return f
pump(r.at(s_(2.95), -(r.w / 2 + .52)), r.yaw(s_(2.95)) + 90 + 8); pump(r.at(s_(11.05), -(r.w / 2 + .52)), r.yaw(s_(11.05)) + 90 - 8, 1, 'graphite')
for z0, z1 in ((1.7, 4.3), (9.7, 12.3)):     # and a gutter of pipes between path and apron
    for k in range(4): m.add(tube([r.at(s_(z), -(r.w / 2 + .16 + k * .15 + (abs(z - 7) - 2.6) * .55 * (k > 1)), -.10 - .05 * (k % 2)) for z in np.linspace(z0, z1, 9)], (.045, .06, .035, .07)[k], 12, 0), ('steel', 'brass', 'steel', 'foil')[k])
    m.add(rbox(3.4, .04, z1 - z0 + .4, .01), 'deck_rib', (-1.6, -.30, (z0 + z1) / 2))
# the pump that turns inside: a slow shuttered ring seen through the fins, and a fan above the rim
PR = W.mover('mv_drum', C + [0, 1.2, 0]); [PR.add(rbox(.05, 2.5, .18, .012), 'copper', (math.sin(a) * (R1 - .23), 1.2, math.cos(a) * (R1 - .23)), rot=(0, math.degrees(a), 0)) for a in np.linspace(0, tau, 40, endpoint=False)]
for z in np.arange(1.0, 13.1, 1.02): m.add(plate(1.0, 6.4, .1, .06, .012), 'dark', (-5.3, 1.6, z), rot=(0, 90, 0))

# ================================================================ the valve board, starboard, facing the drum
Z0 = 7.35; B = F(m, (1.98, 0, Z0), rot=(0, -90, 0)); BL = 3.7         # +x runs aft along the path, +z faces it
B.add(prism([(-.08, .30), (-.08, .52), (-.16, .64), (-.50, .64), (-.50, .30)], BL - .02, .016, 3), 'graphite', R=SIDE); [B.panel(.78, .16, (x, .43, -.079), mat=mt, amber=a, t=.014) for x, mt, a in ((-1.4, 'pale', .5), (-.45, 'graphite', 0), (.5, 'pale', 0), (1.42, 'graphite', .5))]
for i, (x, w, mt) in enumerate(((-1.36, .96, 'graphite'), (-.42, .88, 'dark'), (.50, .92, 'graphite'), (1.40, .84, 'dark'))): B.add(prism(octo(w - .02, 1.72, .07), .08, .016, 3), mt, (x, 1.50, -.40)); B.bolts([(x + a * (w / 2 - .07), 1.50 + b * .76, -.36) for a in (-1, 1) for b in (-1, 1)], r=.014)
B.add(prism([(-.02, 2.40), (.03, 2.52), (.0, 2.80), (-.18, 2.98), (-.62, 2.98), (-.62, 2.40)], BL, .018, 3), 'pale', R=SIDE); [B.panel(.95, .20, (x, 2.65, .018), rot=(-6, 0, 0), mat='graphite', amber=a, inset=.03) for x, a in ((-1.2, .5), (0, 0), (1.2, 0))]
gl = F(m, B(0, 2.385, -.10), rot=(0, -90, 0), part='glow_board'); gl.add(rbox(2.6, .012, .035, .004), 'glow_lamp'); B.add(rbox(2.8, .05, .11, .010), 'steel', (0, 2.415, -.10))
for sx in (-1, 1): B.add(prism([(-.12, .28), (.12, .28), (.12, 3.0), (-.12, 3.0)], .60, .022, 3), 'graphite' if sx < 0 else 'pale', (sx * (BL / 2 + .08), 0, -.24)); B.panel(.15, .8, (sx * (BL / 2 + .08), 1.5, .061), mat='pale' if sx < 0 else 'graphite', amber=.3); flank(B, sx * (BL / 2 + .201), sx, .32, 2.9, -.52, .03, 'pale' if sx < 0 else 'graphite')
B.add(rbox(BL + .6, 3.2, .06, .01), 'dark', (0, 1.6, -.60))
# five loops of copper between a feed along the top and a return along the bottom. Each has a coil that shows its heat, a dial and a wheel, all within
# reach of a man who stands in front: his own arms get to every one of them
U = lambda x, y, z=-.20: np.array([x, y, z]); XL = (-.64, -.32, 0., .32, .64); YV = (1.20, 1.00, 1.20, 1.00, 1.20); YT, YB = 2.08, .775; RC, RH = .034, .060; XV = np.array([1., 0, 0])
def dp(n, runs):
    f = B.sub(part=f'mv_duct_{n}'); f.m.parts[f'mv_duct_{n}'] = Part(B(0, 1.4, -.2), euler(B.R)); f = F(m, B.p, R=B.R, part=f'mv_duct_{n}')
    for path, rr, bend in runs: P = resample([U(*q) for q in path], .022, bend, 10); f.add(vtube(P, rr, 18, False), 'copper', wear=.6)
    return f
def tee(f, x, y, rr): f.add(ball(rr * 1.42, 26), 'brass', U(x, y))
def collar(f, x, y, d, rr, w=.024): Q = look(d); f.add(lathe([(rr * .98, -w), (rr * 1.5, -w), (rr * 1.5, w), (rr * .98, w)], 26, .004), 'brass', U(x, y), R=Q); [f.add(bolt(.007, .006), 'steel', U(x, y) + Q @ [math.cos(q) * rr * 1.24, w, math.sin(q) * rr * 1.24], R=Q) for q in np.linspace(0, tau, 6, endpoint=False)]
hd = dp(6, [([(-1.98, YT), (1.24, YT), (1.24, 1.66)], RH, .11), ([(-.64, YB), (1.24, YB), (1.24, 1.02)], RH, .11), ([(-1.42, YT), (-1.42, 1.50)], .040, .05), ([(-1.42, 1.22), (-1.42, .60)], .040, .05)])
for x in (-1.70, -.96, .94): collar(hd, x, YT, XV, RH)
for x in (-.16, .94): collar(hd, x, YB, XV, RH)
tee(hd, -1.42, YT, RH); tee(hd, -.64, YB, RH)
for n, (x, yv) in enumerate(zip(XL, YV)):
    A = .098; ys = (1.93, 1.835, 1.74, 1.645); sg = 1 if n % 2 == 0 else -1
    path = [(x, YT), (x, ys[0]), (x + sg * A, ys[0]), (x + sg * A, ys[1]), (x - sg * A, ys[1]), (x - sg * A, ys[2]), (x + sg * A, ys[2]), (x + sg * A, ys[3]), (x, ys[3]), (x, yv + .10)]; f = dp(n + 1, [(path, RC, .042), ([(x, yv - .10), (x, YB)], RC, .02)])
    tee(hd, x, YT, RH); collar(f, x, 1.995, Y, RC, .016); collar(f, x, 1.585, Y, RC, .016); tee(hd, x, YB, RH) if n else None
    # what holds the coil: a dark plate with two straps
    B.add(prism(octo(.292, .44, .035), .035, .008, 3), 'gun', (x, 1.79, -.315)); B.bolts([(x + u * .118, 1.79 + v * .192, -.297) for u in (-1, 1) for v in (-1, 1)], r=.008)
    for u in (-.060, .060): B.add(rail([U(x + u, 1.985, -.29), U(x + u, 1.972, -.158), U(x + u, 1.603, -.158), U(x + u, 1.590, -.29)], .016, .006, .002, .022), 'steel')
    # the valve: flanged body, bonnet, stem and wheel
    f = B.sub(U(x, yv)); f.add(lathe([(0, -.095), (.058, -.095), (.064, -.082), (.064, -.045), (.080, -.026), (.080, .026), (.064, .045), (.064, .082), (.058, .095), (0, .095)], 36, .005), 'gun'); [f.add(lathe([(.036, -.010), (.086, -.010), (.086, .010), (.036, .010)], 32, .003), 'steel', (0, s * .096, 0)) for s in (-1, 1)]; [f.add(bolt(.007, .007), 'steel', (math.cos(q) * .070, s * .107, math.sin(q) * .070), R=look(Y * s)) for s in (-1, 1) for q in np.linspace(.3, tau + .3, 6, endpoint=False)]
    f.add(prism(octo(.140, .140, .03), .05, .009, 3), 'pale', (0, 0, .070)); f.bolts([(u * .050, v * .050, .095) for u in (-1, 1) for v in (-1, 1)], r=.007); f.add(lathe([(0, 0), (.026, 0), (.026, .035), (.017, .045), (.017, .145), (0, .145)], 22, .003), 'brass', (0, 0, .095), R=LZ); f.add(coil(.021, .003, 5, .014, 6, 14), 'steel', (0, 0, .150), R=LZ)
    w = f.mover(f'mv_valve_{n + 1}', (0, 0, .245)); wheel(w, .115, 'steel' if n % 2 == 0 else 'gun', 5, 10); f.mark(f'hand_valve_{n + 1}', (0, 0, .270))
    dg = B.sub(U(x, 1.445 if n % 2 == 0 else 1.275, -.118)); gauge(dg, .066, f'mv_heat_needle_{n + 1}'); dg.add(tube(resample([(0, 0, -.05), (0, .03, -.075), (0, .06, -.085)], .02, .04), .007, 8, 0), 'brass')
# beside them: the vessel that takes up the swelling of the water, a big dial for the whole board, and a relief valve on its own pipe
f = B.sub(U(1.24, 1.34)); f.add(lathe([(0, -.32), (.05, -.32), (.09, -.30), (.122, -.25), (.13, -.20), (.13, .20), (.122, .25), (.09, .30), (.05, .32), (0, .32)], 44, .006), 'steel'); [f.add(lathe([(.128, -.016), (.142, -.016), (.142, .016), (.128, .016)], 44, .004), 'brass', (0, y, 0)) for y in (-.17, 0, .17)]
for y in (-.085, .085): f.add(prism(octo(.10, .05, .012), .05, .006), 'graphite', (0, y, .135)); f.bolts([(u * .03, y, .162) for u in (-1, 1)], r=.007)
dg = B.sub(U(.945, 1.44, -.112)); gauge(dg, .110, 'mv_heat_needle_6'); dg.add(tube(resample([(0, 0, -.05), (0, .20, -.085), (0, YT - 1.44 - RH, -.088)], .02, .08), .010, 10, 0), 'brass')
f = B.sub(U(-1.42, 1.36)); f.add(lathe([(0, -.14), (.055, -.14), (.062, -.125), (.062, -.06), (.085, -.03), (.085, .05), (.05, .09), (.05, .14), (0, .14)], 36, .005), 'gun'); f.add(prism(octo(.12, .12, .025), .07, .008, 3), 'pale', (0, .01, .085)); f.add(rail([(0, .02, .125), (.05, .04, .150), (.21, .10, .155)], .022, .010, .003, .03), 'brass'); f.add(ball(.022, 18), 'rubber', (.222, .105, .155))
B.add(prism(octo(.40, .62, .04), .022, .006, 3), 'pale', (-1.02, 1.42, -.345)); B.bolts([(-1.02 + u * .165, 1.42 + v * .275, -.333) for u in (-1, 1) for v in (-1, 1)], r=.008)
for k in range(5): B.add(rbox(.012, .34, .004, .001, 1), 'amber' if k == 2 else 'graphite', (-1.14 + k * .06, 1.43, -.332)); B.add(disc(.013, .005, 20, .001), 'graphite', (-1.14 + k * .06, 1.22 if k % 2 else 1.255, -.331), R=LZ)
for y in (1.62, 1.225): B.add(rbox(.30, .010, .004, .001, 1), 'graphite', (-1.02, y, -.332))
for x in (-1.12, -.80, -.48, -.16, .16, .48, .80): B.add(rail([U(x, YT - .10, -.33), U(x, YT - .085, -.128), U(x, YT + .085, -.128), U(x, YT + .10, -.33)], .030, .012, .004, .05), 'steel')
for x in (-.48, .16, .48, .80): B.add(rail([U(x, YB - .09, -.33), U(x, YB - .078, -.130), U(x, YB + .078, -.130), U(x, YB + .09, -.33)], .030, .012, .004, .05), 'steel')
g.bit_generator.state = {'bit_generator': 'PCG64', 'state': {'state': 142045324289974154414243202432893582812, 'inc': 103383364936357617232830043403980227967}, 'has_uint32': 1, 'uinteger': 972721053}      # so nothing after this moves
for k in range(3): B.pipe([(1.50 + k * .07, .64, -.30), (1.50 + k * .07, 1.1 + k * .1, -.30), (1.60 + k * .07, 1.4 + k * .1, -.30), (1.60 + k * .07, 2.4, -.30)], .014, ('brass', 'steel', 'steel')[k], .06, 4)

# ================================================================ fat lagged ducts, starboard bow quarter, one climbing over the path to the drum
def E(z, x, y): return r.at(s_(z), r.w / 2 + x, y)
duct(W, [E(.55, .62, 1.52), E(2.2, .60, 1.50), E(3.9, .58, 1.52), E(5.15, .60, 1.50)], .36, dent=.013, bands=.95); duct(W, [E(.5, .40, .66), E(2.2, .40, .66), E(3.9, .40, .66), E(5.3, .42, .66)], .215, dent=.010, bands=1.1)
P = [E(1.0, 1.25, 2.55), E(2.5, .95, 2.62), E(3.45, .80, 2.70), np.array([.55, 3.30, 4.55]), np.array([-.9, 3.42, 5.35]), az(70, R1 + .30, 3.45), az(70, R1 - .3, 3.45)]; duct(W, P, .30, bend=.55, dent=.012, bands=.85)
duct(W, [E(3.0, .52, 1.70), E(3.0, .56, 2.2), E(3.35, .62, 2.75), np.array([1.2, 3.75, 4.6]), np.array([.9, 3.9, 7.5]), np.array([.8, 3.85, 11.0]), np.array([.6, 3.8, 13.6])], .24, bend=.5, dent=.011, bands=1.0)
duct(W, [E(9.35, .50, 2.62), E(9.75, .42, 2.95), np.array([.6, 3.35, 9.8]), az(112, R1 + .25, 3.5), az(112, R1 - .3, 3.5)], .20, bend=.4, dent=.010, bands=.8)
for z in (.95, 2.55, 4.15): p = E(z, .55, 0); yw = r.yaw(s_(z)); f = F(m, p, rot=(0, yw - 90, 0)); f.add(prism([(-.15, .3), (.15, .3), (.15, .40), (.08, .46), (.08, .92), (.16, 1.02), (-.16, 1.02), (-.08, .92), (-.08, .46), (-.15, .40)], .50, .018, 3), 'graphite', (0, 0, 0)); f.add(rail([(0, 1.02, .30), (0, 1.40, .42), (0, 1.86, .34), (0, 2.02, .05), (0, 2.02, -.3)], .10, .05, .012, .12), 'pale'); f.bolts([(0, 1.30, .43), (0, 1.76, .39)], r=.015)
for z, w_, mt, y1 in ((1.75, 1.15, 'pale', .52), (3.35, 1.2, 'graphite', .50)): p = E(z, .02, 0); f = F(m, p, rot=(0, r.yaw(s_(z)) - 90, 0)); f.add(prism([(0, .32), (0, y1 - .06), (-.05, y1), (-.22, y1), (-.22, .32)], w_, .014, 3), mt, R=SIDE); f.panel(w_ * .6, .11, (0, .41, .001), mat='graphite' if mt == 'pale' else 'pale', t=.01, amber=.5)
f = F(m, E(.42, .05, 0), rot=(0, r.yaw(s_(.4)) - 90, 0)); f.add(prism([(-.2, .3), (.24, .3), (.24, 1.05), (.16, 1.2), (.16, 2.2), (.24, 2.4), (.24, 3.0), (-.2, 3.0)], .5, .022, 3), 'pale', (0, 0, -.22)); f.panel(.24, .5, (.02, .68, .031), mat='graphite', inset=.04); f.panel(.24, .7, (.0, 1.7, .031), mat='graphite', amber=.3); f.add(rbox(.03, .52, .006, .002, 1), 'amber', (.12, .70, .05))
for k in range(5): y = .95 + k * .42; m.add(tube([E(z, 1.18, y) for z in np.linspace(.4, 5.3, 12)], g.choice([.03, .045, .06]), 12, 0), g.choice(['steel', 'brass', 'graphite', 'copper']))
for z in np.arange(.5, 10.1, 1.0): m.add(plate(1.03, 5.6, .08, .06, .012), 'dark', E(z, 1.52, 1.35), rot=(0, r.yaw(s_(z)) - 90, 0))
for z in (9.75,): f = F(m, E(z, .06, 0), rot=(0, r.yaw(s_(z)) - 90, 0)); f.add(prism([(-.24, .3), (.24, .3), (.24, 2.1), (.12, 2.3), (.12, 3.0), (-.24, 3.0)], .55, .022, 3), 'graphite', (0, 0, -.25)); f.panel(.30, .9, (0, 1.5, .026), mat='pale', inset=.05, amber=.3); f.panel(.30, .3, (0, .62, .026), mat='steel')
window_bay(m, r, 11.4, 1, 2.45, .42, 1.6)

# hull frames where they do not cut the drum
for z in (.95, 12.95): 
    q = s_(z); f = F(m, r.at(q), rot=(0, r.yaw(q), 0)); m.add(rail([f(x, y, 0) for x, y in ((-1.98, -.1), (-1.95, 1.5), (-1.48, 2.75), (-.55, 3.45), (.55, 3.45), (1.48, 2.75), (1.95, 1.5), (1.98, -.1))], .2, .24, .025, .06, 3), 'graphite')

# ---- lamps, lights, markers
r.lamps([(1, s_(1.2)), (1, s_(4.9)), (1, s_(9.75)), (-1, s_(13.0))]); q = face(66, RD + .255, .17); m.lamp(face(74, RD + .262, .16).p, 74 + 180)
aim(m, 'spot_board', B(0, 2.72, .62), B(0, 1.25, -.2), energy=2.6, range=3.4, angle=54, color='#ffdcb4'); aim(m, 'spot_drum', (.55, 3.45, 3.0), az(66, R1, 1.5), energy=6.0, range=6, angle=40, color='#ffe6cc', fog=.18); aim(m, 'spot_drum2', (.6, 3.5, 11.0), az(118, R1, 1.6), energy=4.5, range=6, angle=38, color='#ffd2a0', fog=.18); aim(m, 'spot_foil', (-.35, 3.3, .7), E(2.4, .5, 1.5), energy=4.5, range=5, angle=44, color='#ffe2c0', fog=.2)
for z, x, tgt in ((3.0, .55, az(66, R1, 1.5)), (11.0, .6, az(118, R1, 1.6))): f = F(m, (x, 3.52, z), R=look(np.asarray(tgt) - [x, 3.5, z])); f.add(lathe([(0, -.14), (.07, -.14), (.10, -.05), (.12, .05), (.10, .05), (.08, -.0), (0, -.02)], 28, .005), 'graphite'); q = F(m, f.p, R=f.R, part=f'glow_drum_{int(z)}'); q.add(disc(.078, .01, 28), 'glow_lamp', (0, .0, 0))
m.mark('probe_a', (-.4, 1.8, 7), size=[10, 5.4, 14]); m.mark('snd_heat', (-1.6, 1.4, 7), cue='hum_heat', db=1, range=15)
m.mark('use_heat', (1.22, 0, Z0), (0, -90, 0)); aim(m, 'view_heat', B(0, 1.58, .90), B(0, 1.36, -.12), fov=68); m.mark('fx_steam_1', B(-1.30, 1.52, -.05), kind='steam'); m.mark('fx_steam_2', az(92, R1 + .2, 3.3), kind='steam')
m.mark('weld_a', az(80, R1 + .15, 1.2), euler(look(az(80, 1) - C))); m.mark('weld_b', B(-1.3, 1.3, -.33)); m.mark('perch_01', az(150, RD + .1, .93))
ways(m, 'a', [(-.5, .02, .4), (.05, .02, 2.2), (.55, .02, 4.6), (.58, .02, 7), (.50, .02, 9.4), (.1, .02, 11.8), (-.5, .02, 13.6)]); ways(m, 'b', [az(50, RD + .16, .5), az(75, RD + .16, .5), az(100, RD + .16, .5), az(128, RD + .16, .5)], 'wall', np.array([az(p, 1) - C for p in (50, 75, 100, 128)]))
chunk(m); m.save()

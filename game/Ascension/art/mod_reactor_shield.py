"""The reactor shield: the end of the path. A great round bulkhead, ten dogs clamped round it, and something bright a long way behind a small thick port."""
from parts_spine import *
L = 8; m = Mod('reactor_shield', L, 98); g = m.rng; END = 6.05
r = Route(m, [(0, 0), (0, END)]); m.marks = [k for k in m.marks if k['name'] != 'path']; m.mark('path', (0, 0, 0), pts=[[0, float(z)] for z in np.arange(0, END, .8)])
shell(m, L, ends=(1, 2)); portal(m, 0, 1); r.floor('rib'); r.skirt(1, 0, 4.5); r.skirt(-1, 0, 4.5); lining(r, 1, .30, 2.98, order=[0, 1]); lining(r, -1, .30, 2.98, order=[4, 5]); r.overhead(0, 5.2, n=5); m.solid(rbox(4, 3, .3, 0), (0, 1.5, END + .12))

CYD, ZD = 1.52, 7.02; D = Frame(m, (0, CYD, ZD), 180)   # seen from the path: x right, y up, z towards you, 0 at the door's middle
def disc(prof, mt, seg=128, b=.006, at=(0, 0, 0), **k): D.add(lathe(prof, seg, b, **k), mt, at, rot=(90, 0, 0))
def hoop(prof, mt, seg=128, b=.010, n=2): D.add(loop_lathe(prof, seg, b, n=n), mt, rot=(90, 0, 0))
# ---------------------------------------------------------------- the door
P = [(1.295, -.32), (1.295, -.055), (1.262, -.022), (1.175, -.022), (1.165, -.045), (1.140, -.045), (1.130, -.018)]
for i in range(13): a = 1.122 - i * .0225; P += [(a, -.018 + i * .001), (a - .010, -.018 + i * .001), (a - .0118, -.0265 + i * .001), (a - .0205, -.0265 + i * .001)]
disc(P + [(.822, .002), (.822, -.02), (.80, -.02)], 'steel', 144, .0016, n=1); disc([(.806, -.05), (.806, .030), (.780, .052), (.540, .052), (.528, .036), (.508, .036)], 'steel', 128, .006)
disc([(.515, -.05), (.515, .046), (.498, .060), (.262, .060), (.250, .048), (.250, -.10)], 'gun', 112, .005); hoop([(.812, -.02), (.822, -.02), (.822, .010), (.812, .010)], 'brass', 128, .002)
for i in range(8):
    a = (i + .5) / 8 * tau; c = np.array([math.cos(a) * .660, math.sin(a) * .660, .052]); D.add(lathe([(.078, 0), (.078, .003), (.060, .003), (.057, -.012), (.0, -.012)], 32, .001), 'gun', c, rot=(90, 0, 0)); D.add(lathe([(.047, -.012), (.047, .010), (.043, .015), (.027, .015), (.026, -.006), (0, -.006)], 26, .001), 'graphite', c, rot=(90, 0, 0)); D.add(lathe([(0, 0), (.0262, 0), (.0262, .0005), (0, .0005)], 6, 0), 'black', c + [0, 0, -.0055], rot=(90, 0, 0))
for i in range(24): a = (i + .5) / 24 * tau; D.bolts([(math.cos(a) * 1.218, math.sin(a) * 1.218, -.022)], r=.015, h=.010)
for i in range(16): a = i / 16 * tau; D.add(rbox(.030, .0045, .0025, .0006, 1), 'pale' if i % 4 else 'amber', (math.cos(a) * .475, math.sin(a) * .475, .061), rot=(0, 0, math.degrees(a)))
# a warning sign: three blades in a triangle, no words
tri = lambda k, y=0: [(0, .118 * k + y), (-.104 * k, -.062 * k + y), (.104 * k, -.062 * k + y)]
T = Frame(m, D.p((0, -.385, .0605)), R=D.R); T.add(flat(tri(1.0), .0035), 'amber'); T.add(flat(tri(.84), .002), 'dark', (0, 0, .0022)); T.add(flat(tri(.80), .002), 'amber', (0, 0, .0030)); T.add(lathe([(0, 0), (.011, 0), (.011, .002), (0, .002)], 18, 0), 'dark', (0, 0, .0036), rot=(90, 0, 0)); [T.add(flat(sector(.0165, .052, a - 28, a + 28, 7), .002), 'dark', (0, 0, .0040)) for a in (90, 210, 330)]
# ---------------------------------------------------------------- the port: thick glass, a baffled throat, a light far down it
hoop([(.158, .02), (.236, .02), (.244, .06), (.236, .098), (.205, .108), (.176, .098), (.158, .070)], 'brass', 72, .007); D.bolts([(math.cos(a) * .216, math.sin(a) * .216, .1045) for a in np.arange(0, tau, tau / 12)], r=.0115, h=.009)
disc([(.0, .075), (.150, .075), (.160, .066), (.160, .045)], 'glass', 48, .003); disc([(0, -.045), (.158, -.045)], 'glass', 48, 0)
k = [(.162, .06), (.162, -.10), (.150, -.16), (.150, -.60), (.10, -.86)]; V = lathe(k, 48, .004); D.add(Piece(V.V, V.T[:, ::-1], -V.N, V.W, V.U), 'dark', rot=(90, 0, 0))
for i in range(5): z = -.17 - i * .115; hoop([(.112 - i * .004, z - .010), (.151, z - .014), (.151, z + .014), (.112 - i * .004, z + .010)], 'gun', 48, .003)
D.part('glow_core', (0, 0, -.80)); disc([(0, -.80), (.118, -.80), (.118, -.795), (0, -.795)], 'glow_blue', 40, 0); D.body()
# ---------------------------------------------------------------- the seat it closes on
hoop([(1.322, -.34), (1.86, -.34), (1.86, .035), (1.80, .100), (1.585, .100), (1.560, .060), (1.475, .060), (1.450, .115), (1.375, .115), (1.322, .062)], 'graphite', 144, .013, 3); hoop([(1.480, .058), (1.555, .058), (1.555, .072), (1.480, .072)], 'steel', 144, .003); hoop([(1.300, -.30), (1.330, -.30), (1.330, -.14), (1.300, -.14)], 'rubber', 96, .006)
for i in range(40): a = (i + .5) / 40 * tau; (D.socks([(math.cos(a) * 1.70, math.sin(a) * 1.70, .100)], r=.022) if min(abs((math.degrees(a) - 90 - 36 * k + 180) % 360 - 180) for k in range(10)) > 8 else None)
def dog(i, a):
    """One clamp: a bracket on the seat, a rocking arm, a sprung stud that pulls it down on the door's rim."""
    q = math.radians(a); o = np.array([math.cos(q), math.sin(q), 0]); G = Frame(m, D.p(o * 1.40), R=D.R @ np.column_stack([np.cross(o, Z), o, Z])); ex = lambda poly, t, mt, x=0, b=.010: G.add(prism([(-z, y) for y, z in poly], t, b, 3), mt, (x, 0, 0), rot=(0, 90, 0))
    G.add(prism(octo(.35, .46, .05), .05, .012, 3), 'gun', (0, .215, .118)); G.socks([(x, y, .143) for x in (-.135, .135) for y in (.05, .385)], r=.019)
    for s in (-1, 1): ex([(.0, .13), (.40, .13), (.40, .21), (.31, .305), (.12, .305), (.0, .20)], .042, 'graphite', s * .102, .011)
    G.add(lathe([(0, -.140), (.036, -.140), (.036, .140), (0, .140)], 26, .003), 'steel', (0, .165, .245), rot=(0, 0, 90)); [G.add(lathe([(0, 0), (.052, 0), (.052, .012), (.042, .020), (.022, .020), (.022, .010), (0, .010)], 28, .003), 'brass', (s * .124, .165, .245), rot=(0, 0, -90 * s)) for s in (-1, 1)]
    G.add(lathe([(0, .10), (.018, .10), (.018, .345), (0, .345)], 16, .001), 'steel', (0, .345, 0), rot=(90, 0, 0)); G.add(coil(.032, .006, 3.6, .020, 7, 16), 'steel', (0, .345, .255), rot=(90, 0, 0)); nut(m, G.p((0, .345, .322)), G.d((0, 0, 1)), .026)
    N = f'mv_dog_{i:02d}'; G.part(N, (0, .165, .245)); ex([(.425, .185), (.425, .245), (.38, .272), (.27, .285), (.10, .315), (-.06, .285), (-.175, .190), (-.195, .110), (-.185, .040), (-.125, .040), (-.095, .115), (.02, .185), (.28, .195)], .150, 'steel', 0, .013); G.add(prism(octo(.105, .25, .03), .018, .006), 'pale', (0, .115, .3105), rot=(-6.5, 0, 0)); G.socks([(0, .185, .3175), (0, .03, .305)], (0, -.08, 1), .012)
    G.add(rbox(.135, .062, .062, .008), 'brass', (0, -.155, .012)); G.add(rbox(.162, .022, .05, .005), 'gun', (0, -.09, .185), rot=(35, 0, 0)); G.body()
for i in range(10): dog(i + 1, 90 + 36 * i)
# ---------------------------------------------------------------- the wall it sits in: closed all round
[m.add(rbox(w, h, .10, .01), 'dark', (x, y, 7.20)) for x, y, w, h in ((-3.35, 1.24, 4.2, 7.3), (3.35, 1.24, 4.2, 7.3), (0, 3.83, 2.6, 2.1), (0, -.99, 2.6, 2.5))]; m.add(rbox(10.8, 7.3, .04, .01), 'black', (0, 1.24, 7.95))
for a in range(0, 360, 45):
    q = math.radians(a + 22.5); o = np.array([math.cos(q), math.sin(q), 0]); G = Frame(m, D.p(o * 2.16), R=D.R @ np.column_stack([np.cross(o, Z), o, Z])); G.add(prism([(-.80, -.22), (.80, -.22), (1.02, .34), (-1.02, .34)], .34, .026, 3), 'graphite', (0, 0, -.02)); G.panel(.95, .26, (0, .03, .15), mat=['pale', 'graphite'][a // 45 % 2], c=.05, inset=.04, amber=.3 if a % 90 == 0 else 0)
def block(s, poly, y0, y1, mt, b=.028): m.add(prism([(s * x, -z) for x, z in poly], y1 - y0, b, 3), mt, (0, (y0 + y1) / 2, 0), rot=(-90, 0, 0))
def face(s, p0, p1, y, w, h, **k):
    """A cover on an upright face that runs from p0 to p1 in plan."""
    a, b = np.array([s * p0[0], 0, p0[1]]), np.array([s * p1[0], 0, p1[1]]); d = unit(b - a); nn = np.cross(d, Y); nn = nn if nn[0] * s < 0 else -nn; c = (a + b) / 2 + [0, y, 0]; m.panel(w, h, c + nn * .001, R=np.column_stack([np.cross(Y, nn), Y, nn]), **k); return Frame(m, c, R=np.column_stack([np.cross(Y, nn), Y, nn]))
def ribs(s):
    """Uprights, conduits and junctions on the slanted wall that leads to the door."""
    a, b = np.array([s * 1.20, 0, 4.56]), np.array([s * 1.94, 0, 6.55]); d = unit(b - a); nn = np.cross(d, Y); nn = nn if nn[0] * s < 0 else -nn; R = np.column_stack([np.cross(Y, nn), Y, nn]); ln = np.linalg.norm(b - a); H = Frame(m, (a + b) / 2, R=R)
    for x in np.linspace(-ln / 2 + .10, ln / 2 - .10, 7): H.add(prism([(-.028, 1.0), (.028, 1.0), (.028, 1.90), (.05, 1.98), (-.05, 1.98), (-.028, 1.90)], .09, .008), 'graphite', (x, 0, .03)); H.bolts([(x, y, .075) for y in (1.55, 1.92)], r=.011)
    for i, (y, rr, mt) in enumerate(((1.62, .020, 'copper'), (1.685, .014, 'brass'), (1.745, .024, 'steel'), (1.84, .030, 'rubber'))): H.add(tube([(-ln / 2, y, .10), (ln / 2, y, .10)], rr, 12, 0), mt)
    for x in (-ln * .22, ln * .20): H.add(prism(octo(.10, .30, .022), .11, .010, 3), 'pale', (x, 1.72, .115)); H.socks([(x, 1.60, .170), (x, 1.84, .170)], r=.012)
for s in (1, -1):
    lo = [(.80, 3.02), (.80, 4.30), (1.02, 4.72), (1.62, 6.62), (2.9, 6.62), (2.9, 3.02)]; up = [(1.06, 3.05), (.98, 3.60), (1.02, 4.60), (1.78, 6.55), (2.9, 6.55), (2.9, 3.05)]
    block(s, lo, .30, 1.02, 'graphite'); block(s, [(x - .02 * (x < 2), z) for x, z in lo], -.06, .33, 'dark'); block(s, up, 1.98, 3.05, 'graphite'); block(s, [(1.20, 4.56), (1.94, 6.55), (2.9, 6.55), (2.9, 4.56)], 1.0, 2.0, 'dark', .02); m.add(rbox(.06, 1.1, 1.6, .01), 'dark', (s * 1.86, 1.5, 3.80)); K = Frame(m, (s * .95, 0, 3.76), -90 * s); (b_manifold if s < 0 else b_fins)(K, 1.36, 1.03, 1.93); [m.add(prism([(-.04, 1.0), (.04, 1.0), (.04, 2.0), (-.04, 2.0)], .52, .010), 'graphite', (s * 1.42, 0, z), rot=(0, 90, 0)) for z in (3.05, 4.50)]; ribs(s)
    f = face(s, (1.02, 4.72), (1.62, 6.62), .66, 1.30, .46, mat='pale', c=.06, inset=.06, t=.03, br=.017); f.add(stripe(.10, .46, .0), 'amber', (-.42 * s, 0, .046)); face(s, (.80, 3.02), (.80, 4.30), .66, 1.02, .48, mat='pale' if s > 0 else 'graphite', c=.06, inset=.05, t=.026, br=.015); face(s, (1.02, 4.60), (1.78, 6.55), 2.46, 1.5, .62, mat='graphite', c=.09, inset=.07, t=.03, br=.017); f = face(s, (.98, 3.60), (1.02, 4.60), 2.40, .80, .60, mat='pale', c=.08, inset=.05, t=.028, br=.015); f.add(stripe(.42, .075, .9), 'amber', (.05, -.10, .044))
    for i, (o, rr, mt) in enumerate(((.02, .024, 'brass'), (.085, .024, 'brass'), (.15, .017, 'copper'), (.215, .030, 'steel'))): m.pipe([(s * (1.07 + o), .98 + 0 * i, 3.18 + i * .09), (s * (1.07 + o), 1.20 + i * .055, 3.18 + i * .09), (s * (1.09 + o), 1.20 + i * .055, 4.58), (s * (1.80 + o), 1.20 + i * .055, 6.42)], rr, mt, clamps=5, bend=.09)
    f = Frame(m, (s * 1.42, 1.62, 5.35), R=face(s, (1.18, 4.6), (1.94, 6.55), 1.70, .72, .34, mat='graphite', c=.04, t=.03).R)
# apron and the striped sill
for s in (-1, 1): m.add(prism([(s * .765, -4.45), (s * .765, -6.30), (s * 1.55, -6.30), (s * 1.02, -4.72), (s * .80, -4.45)], .04, .006), 'deck', (0, -.02, 0), rot=(-90, 0, 0))
sill = [(5.98, -.05), (6.06, .035), (6.42, .125), (6.62, .125), (6.62, -.30), (5.98, -.30)]; m.add(prism([(-z, y) for z, y in sill], 3.3, .012, 3), 'graphite', rot=(0, 90, 0)); sl = math.degrees(math.atan2(.09, .36))
for i in range(-7, 8): m.add(stripe(.100, .30, .85), 'amber', (i * .205, .0815, 6.24), rot=(-90 + -sl, 0, 0) if False else None, R=np.column_stack([X, unit([0, .09, .36]), unit(np.cross(X, [0, .09, .36]))])) if abs(i * .205) < 1.52 else None
m.bolts([(x, .1255, 6.52) for x in np.arange(-1.4, 1.5, .35)], (0, 1, 0), .017, .010); m.add(rail([(-1.62, .128, 6.60), (1.62, .128, 6.60)], .05, .05, .010, 0), 'steel')
# ---------------------------------------------------------------- the lever, on the right as you face the door
V = Frame(m, (-1.02, 1.32, 4.86), 90 + 32); V.add(prism(octo(.46, .70, .06), .20, .018, 3), 'pale', (0, 0, -.10)); V.add(prism(octo(.54, .78, .07), .10, .014, 3), 'graphite', (0, 0, -.17)); V.socks([(x, y, .0) for x in (-.18, .18) for y in (-.29, .29)], r=.015)
V.add(rail([(-.125, -.225, .0), (.125, -.225, .0), (.125, .225, .0), (-.125, .225, .0)], .045, .036, .008, .03, 4, True), 'gun', (0, 0, .012)); V.add(rbox(.22, .42, .01, .002, 1), 'black', (0, 0, .001)); V.add(prism(octo(.20, .40, .02), .012, .003), 'dark', (0, 0, .006)); [V.add(rbox(.035, .006, .004, .001, 1), 'amber', (.070, y, .0135)) for y in (-.14, .0, .14)]
for s in (-1, 1): V.add(prism([(-.0, -.055), (.055, -.045), (.075, 0), (.055, .045), (0, .055)], .024, .006), 'steel', (s * .066, .06, .010), rot=(0, -90, 0))
V.part('mv_lever', (0, .06, .052)); V.add(lathe([(0, -.092), (.022, -.092), (.022, .092), (0, .092)], 22, .002), 'brass', (0, .06, .052), rot=(0, 0, 90)); V.add(lathe([(0, -.050), (.043, -.050), (.043, .050), (0, .050)], 28, .006), 'steel', (0, .06, .052), rot=(0, 0, 90)); V.add(prism([(-.030, .03), (.030, .03), (.026, -.10), (.036, -.14), (.036, -.30), (.022, -.325), (-.022, -.325), (-.036, -.30), (-.036, -.14), (-.026, -.10)], .040, .012, 3), 'pale', (0, .06, .098), rot=(-14, 0, 0)); V.add(rbox(.052, .020, .046, .006), 'amber', (0, -.066, .130), rot=(-14, 0, 0)); V.body()
V.mark('hand_lever', (0, -.16, .19)); m.mark('use_lever', (-.30, 0, 4.45), (0, 142, 0)); V.pipe([(.0, .36, -.12), (.0, .52, -.12), (-.02, .74, -.16)], .020, 'brass'); V.pipe([(.10, -.36, -.12), (.10, -.55, -.12)], .016, 'steel')
# a pressure gauge that never sits quite still, and a lead seal on a wire
W = Frame(m, (1.00, 1.50, 4.72), -90 - 30); W.add(prism(octo(.34, .38, .05), .12, .014, 3), 'graphite', (0, 0, -.09)); W.add(lathe([(0, -.03), (.118, -.03), (.118, .012), (.106, .024), (.096, .024), (.094, .006), (0, .006)], 48, .004), 'brass', rot=(90, 0, 0)); W.add(lathe([(0, .0062), (.093, .0062), (.093, .007), (0, .007)], 40, 0), 'ceramic', rot=(90, 0, 0))
for i in range(25): a = math.radians(225 - i * 11.25); W.add(rbox(.016 if i % 4 == 0 else .009, .0018 if i % 4 else .003, .0006, .0002, 1), 'black' if i < 19 else 'amber', (math.cos(a) * .078, math.sin(a) * .078, .0075), rot=(0, 0, math.degrees(a)))
W.part('mv_needle', (0, 0, .012)); W.add(prism([(-.0032, -.022), (.0032, -.022), (.0011, .072), (-.0011, .072)], .0014, .0004, 1), 'black', (0, 0, .012)); W.add(lathe([(0, 0), (.009, 0), (.009, .004), (0, .004)], 18, .001), 'gun', (0, 0, .011), rot=(90, 0, 0)); W.body(); W.add(lathe([(0, .021), (.095, .021)], 36, 0), 'glass', rot=(90, 0, 0)); W.socks([(x, y, -.03) for x in (-.135, .135) for y in (-.155, .155)], r=.010); W.pipe([(0, -.12, -.03), (0, -.26, -.03), (0, -.42, -.10)], .014, 'brass')
TG = V.p((.17, -.20, .03)); m.parts['mv_tag'] = Part(TG); m.cur = 'mv_tag'; m.add(tube([TG, TG - [0, .10, 0]], .0014, 5, 0), 'steel'); m.add(lathe([(0, 0), (.017, 0), (.017, .005), (0, .005)], 18, .0015), 'pale', TG - [0, .115, 0], R=look(V.d((0, 0, 1)))); m.add(lathe([(0, 0), (.011, 0), (.011, .0056), (0, .0056)], 18, .0005), 'amber', TG - [0, .115, 0], R=look(V.d((0, 0, 1)))); m.body()

# ---------------------------------------------------------------- lights and markers
for s in (-1, 1): m.lamp((s * 1.085, .185, 5.22), s * 108, energy=1.0)
r.lamps([(1, 2.0)]); D.aim('spot_a', (-1.05, -1.18, 1.10), (-.35, .05, 0), energy=3.4, range=4.2, angle=62, color='#ffc68a', shadow=1); D.aim('spot_b', (1.05, -1.18, 1.10), (.35, .05, 0), energy=3.4, range=4.2, angle=62, color='#ffc68a', shadow=1); D.aim('spot_c', (0, 1.50, 2.9), (0, -.1, 0), energy=2.6, range=5.0, angle=44, color='#ffe2c0')
G = Frame(m, D.p((0, 1.56, 2.98)), R=D.R); G.add(prism(octo(.24, .12, .03), .16, .012, 3), 'graphite'); D.part('glow_spot_c', (0, 1.50, 2.9)); D.add(rbox(.14, .004, .05, .001, 1), 'glow_lamp', (0, 1.497, 2.94)); D.body()
D.aim('spot_core', (0, 0, -.70), (0, .03, 3.0), energy=1.2, range=7.5, angle=13, color='#7db4ff', shadow=0, fog=3.0); D.mark('omni_core', (0, 0, -.45), energy=.35, range=1.1, color='#6aa8ff'); m.mark('probe_a', (0, 1.6, 4.2), size=[8, 7, 8.4])
m.mark('use_reactor', (0, 0, 5.35), (0, 180, 0)); m.mark('hand_reactor', (.0, 1.30, 6.90), (0, 180, 0)); m.mark('view_reactor', (0, 1.58, 5.75), (-1.5, 180, 0)); m.mark('snd_reactor', (0, 1.5, 6.8), cue='hum_reactor', db=1, range=13)
ways(m, 'a', [(s * .86, .36, z) for s, zs in ((1, (.8, 2.2, 3.6, 4.3)), (-1, (4.3, 3.6, 2.2, .8))) for z in zs]); ways(m, 'b', [D.p((math.cos(a) * 1.62, math.sin(a) * 1.62, .12)) for a in np.radians(np.arange(8, 368, 36))], 'wall', (0, 0, -1), loop=True); m.mark('weld_a', D.p((1.31 * .8, -1.31 * .6, 0))); m.mark('perch_a', (1.3, 1.03, 5.0))
finish(m, 4)

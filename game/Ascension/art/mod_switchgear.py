"""The switchgear: fat copper on white ceramic, and three great knife breakers that send the spare power to the engines, the sensors or the lab."""
from parts_spine import *
L = 14; m = Mod('switchgear', L, 64); g = m.rng
def ss(a): a = np.clip(a, 0, 1); return a * a * (3 - 2 * a)
XP = .78; r = Route(m, [(XP * ss(z / 4.2) * ss((L - z) / 4.0), z) for z in np.linspace(0, L, 29)])
sh = lambda z: r.z_to_s(z)
r.keepout(-1, sh(3.55), sh(10.75), .36, 9); r.floor(); r.skirt(1); r.skirt(-1); lining(r, 1, .30, r.L - .30, order=[5, 1, 0, 3, 2, 4, 1, 5, 0, 2]); lining(r, -1, .30, sh(3.72), cowl=False, order=[2, 1, 0]); lining(r, -1, sh(10.72), r.L - .30, order=[4, 0, 5]); r.overhead(n=5); shell(m, L); portal(m, 0, 1); portal(m, L, -1)
r.lamps([(-1, sh(3.0)), (-1, sh(5.9)), (-1, sh(8.7)), (1, sh(11.6))])

F = Frame(m, (XP - .725 - .35, 0, 7.0), 90)   # facing the bay: x right (towards the bow), y up, z towards the path
BX = (-.62, .30, 1.22); HY, HZ = 1.50, -.70; X0, X1 = -3.2, 2.72
def ext(poly, ln, mat, x, b=.014, seg=3, **k): F.add(prism([(-z, y) for z, y in poly], ln, b, seg), mat, (x, 0, 0), rot=(0, 90, 0), **k)

# ---------------------------------------------------------------- the bench: leaning pale covers, a sloped fascia, a steel lip
x = X0
while x < X1 - .1:
    e = min(x + g.uniform(1.0, 1.5), X1); e = X1 if X1 - e < .6 else e; ln = e - x - .012; c = (x + e) / 2
    ext([(0, .30), (0, .37), (-.055, .615), (-.195, .785), (-.33, .785), (-.33, .30)], ln, 'graphite', c)
    pw = ln * g.uniform(.72, .86); F.panel(pw, .205, (c + g.uniform(-.04, .04), .492, -.027), rot=(-12.6, 0, 0), mat='pale' if g.random() < .72 else 'graphite', c=.035, t=.020, inset=.0, b=.009, amber=.0, br=.011)
    if ln - pw > .2: F.add(flat([(-.012, -.06), (.012, -.06), (.012, .06), (-.012, .06)]), 'amber', (e - .055, .49, -.024), rot=(-12.6, 0, 0))
    x = e
F.add(rail([(X0, .792, -.255), (X1, .792, -.255)], .150, .016, .005, 0), 'steel'); F.bolts([(q, .800, -.215) for q in np.arange(X0 + .15, X1, .31)], (0, 1, 0), .010, .006)
F.add(rbox(X1 - X0, .05, 1.35, .01), 'dark', ((X0 + X1) / 2, .735, -.98)); F.add(rbox(X1 - X0 + .5, 3.4, .06, .01), 'dark', ((X0 + X1) / 2, 1.9, -1.78))
for i in range(14): q = X0 + .2 + i * (X1 - X0) / 14; F.add(plate(.36, 1.05, .05, .05, .010), g.choice(['dark', 'graphite']), (q, g.uniform(1.1, 2.6), -1.72))
for i in range(9): y = .95 + i * .24; F.add(tube([(X0, y, -1.58), (X1, y, -1.58)], g.choice([.02, .035, .055]), 12, 0), g.choice(['dark', 'graphite', 'brass', 'steel']))

# ---------------------------------------------------------------- three breakers. Modelled closed; the game lifts them to OPEN
def icon(k, at, G=None, sc=1.0):
    """What each breaker feeds, cut into a plate: a thruster bell, a listening dish, a flask."""
    G0 = G or F; G = Frame(m, G0.p(at), R=G0.R); _ad = G.add; G.add = lambda p, mt, q=(0, 0, 0), **kw: _ad(p.moved(scale=(sc, sc, 1)), mt, np.array(q) * [sc, sc, 1], **kw); G.add(plate(.150, .150, .010, .022, .003), 'dark', (0, 0, .003)); a = lambda p, mt='amber': G.add(p, mt, (0, 0, .0095))
    if k == 0: a(flat([(-.018, .046), (.018, .046), (.018, .026), (.044, -.018), (-.044, -.018), (-.018, .026)])); [a(flat([(x - .005, -.026), (x + .005, -.026), (x + .003, -.026 - h), (x - .003, -.026 - h)])) for x, h in ((-.026, .022), (0, .032), (.026, .022))]
    elif k == 1:
        for r0, r1 in ((.016, .024), (.034, .042), (.052, .060)): a(flat(sector(r0, r1, -38, 38, 8)).moved((-.026, -.004, 0), rotm(0, 0, 18)))
        a(lathe([(0, 0), (.011, 0), (.011, .004), (0, .004)], 14, 0).moved((-.030, -.006, -.002), look(Z))); a(flat([(-.046, -.052), (-.012, -.052), (-.026, -.014), (-.034, -.014)]))
    else: a(flat([(-.012, .050), (.012, .050), (.012, .014), (.046, -.046), (-.046, -.046), (-.012, .014)])); G.add(flat([(-.008, .008), (.008, .008), (.024, -.018), (-.024, -.018)]), 'dark', (0, 0, .012)); a(flat([(-.020, .049), (.020, .049), (.020, .058), (-.020, .058)]))
BL = [(-.085, .078), (.19, .108), (.285, .085), (.362, .0), (.368, -.42), (.335, -.49), (.255, -.49), (.232, -.45), (.232, -.115), (.185, -.050), (-.06, -.072), (-.105, -.035), (-.112, .040)]
for i, bx in enumerate(BX, 1):
    H = np.array([bx, HY, HZ]); P = f'mv_breaker_{i}'; B = lambda v: H + np.asarray(v, float)
    # bed: a machined block on the bench with its interlock
    ext([(-.36, .755), (-.36, .815), (-.40, .865), (-.98, .865), (-1.02, .82), (-1.02, .755)], .70, 'steel', bx, .010); ext([(-.345, .775), (-.345, .835), (-.36, .850), (-.47, .850), (-.47, .775)], .30, 'gun', bx + .12, .008); F.socks([(bx + s * .30, .866, z) for s in (-1, 1) for z in (-.46, -.92)], (0, 1, 0), .017)
    F.add(rbox(.05, .045, .10, .006), 'graphite', (bx - .23, .885, -.42)); F.add(lathe([(0, -.09), (.010, -.09), (.010, .09), (0, .09)], 14, .001), 'brass', (bx - .23, .892, -.40), rot=(0, 0, 90)); F.add(rbox(.024, .06, .06, .005), 'steel', (bx - .30, .893, -.405)); F.add(rbox(.024, .06, .06, .005), 'steel', (bx - .16, .893, -.405))
    # fixed contacts: copper leaves in dark jaws, on ceramic
    for s in (-1, 1):
        cx = bx + s * .112; F.add(lathe([(0, 0), (.080, 0), (.080, .010), (.060, .014), (.060, .022), (.080, .026), (.080, .040), (.056, .044), (0, .044)], 36, .004), 'ceramic', (cx, .864, -.400)); F.add(prism(octo(.155, .034, .008), .19, .006), 'copper', (cx, .923, -.405)); F.bolts([(cx + a, .940, -.405 + b) for a in (-.06, .06) for b in (-.07, .07)], (0, 1, 0), .009, .007, mat='brass')
        for t in (-1, 1):
            for n in range(3): F.add(prism([(-z, y) for z, y in [(-.075, .0), (.055, .0), (.062, .060), (.045, .098), (.010, .112), (-.045, .108), (-.072, .07)]], .0055, .002, 1), 'copper', (cx + t * (.0275 + n * .0078), .938, -.400), rot=(0, 90, 0))
            ext([(-.485, .930), (-.335, .930), (-.332, .965), (-.352, 1.012), (-.40, 1.022), (-.47, 1.0)], .016, 'graphite', cx + t * .058, .005)
        F.add(lathe([(0, -.088), (.012, -.088), (.012, .088), (0, .088)], 16, .001), 'steel', (cx, .982, -.440), rot=(0, 0, 90)); [F.add(lathe([(0, 0), (.021, 0), (.021, .012), (.014, .016), (0, .016)], 20, .002), 'brass', (cx + t * .072, .982, -.440), rot=(0, 0, -90 * t)) for t in (-1, 1)]
    F.mark(f'fx_arc_{i}', (bx, 1.02, -.36), kind='arc')
    # arc chute: a stack of thin dark fins behind the contacts
    for n in range(9): F.add(rbox(.40, .0045, .13, .0015, 1), 'dark', (bx, .965 + n * .019, -.565))
    for s in (-1, 1): F.add(plate(.15, .24, .014, .025, .004), 'ceramic', (bx + s * .207, 1.035, -.565), rot=(0, 90, 0))
    # hinge head
    F.add(prism(octo(.50, .46, .06), .20, .018, 3), 'gun', (bx, 1.625, -.925)); F.panel(.27, .20, (bx, 1.735, -.825), mat='pale', c=.03, t=.014, bolts=False); F.add(prism(octo(.58, .13, .025), .16, .012, 3), 'gun', (bx, 1.40, -.90)); F.socks([(bx + sx * .19, 1.625 + sy * .165, -.825) for sx in (-1, 1) for sy in (-1, 1)], r=.018); icon(i - 1, (bx, 1.735, -.809))
    for s in (-1, 1): ext([(-.86, 1.36), (-.86, 1.60), (-.72, 1.585), (-.635, 1.535), (-.635, 1.465), (-.70, 1.41)], .042, 'steel', bx + s * .215, .008); ext([(-.86, 1.42), (-.86, 1.58), (-.71, 1.555), (-.665, 1.50), (-.71, 1.445)], .040, 'gun', bx, .006)
    F.add(lathe([(0, -.262), (.030, -.262), (.030, .262), (0, .262)], 26, .003), 'steel', H, rot=(0, 0, 90)); [F.add(lathe([(0, 0), (.052, 0), (.052, .014), (.040, .022), (.022, .022), (.022, .012), (0, .012)], 30, .003), 'brass', H + [s * .238, 0, 0], rot=(0, 0, -90 * s)) for s in (-1, 1)]
    # over-centre ram: it follows the lever
    A = np.array([bx, .895, -.975]); F.add(prism(octo(.11, .09, .02), .10, .008), 'graphite', A + [0, -.015, 0]); PIN = B((0, -.028, .115))
    F.part(f'mv_cyl_{i}', A); d = PIN - A; Lc = np.linalg.norm(d); Rr = look(d); F.add(lathe([(0, -.03), (.034, -.03), (.040, 0), (.040, .36), (.046, .365), (.046, .395), (.026, .405), (0, .405)], 30, .004), 'graphite', A, R=Rr); F.add(band(.0435, .006, .03, 30, .003), 'brass', A + unit(d) * .07, R=Rr); F.add(lathe([(0, -.030), (.026, -.030), (.026, .030), (0, .030)], 22, .003), 'steel', A, rot=(0, 0, 90)); F.body()
    # the lever itself
    F.part(P, H)
    for s in (-1, 1):
        cx = bx + s * .112; ext([(z + HZ, y + HY) for z, y in BL], .072, 'graphite', cx, .010); F.add(lathe([(0, -.043), (.062, -.043), (.062, .043), (0, .043)], 34, .005), 'steel', B((s * .112, 0, 0)), rot=(0, 0, 90))
        ext([(.262 + HZ, -.44 + HY), (.336 + HZ, -.44 + HY), (.336 + HZ, -.555 + HY), (.318 + HZ, -.580 + HY), (.280 + HZ, -.580 + HY), (.262 + HZ, -.555 + HY)], .044, 'copper', cx, .006); [F.add(prism(octo(.060, .20, .016), .012, .004), 'steel', B((s * .112, -.20, .3725)), R=np.eye(3)), F.socks([B((s * .112, y, .379)) for y in (-.13, -.27)], r=.0115)]
        F.add(prism([(-z, y) for z, y in [(.30, -.30), (.38, -.30), (.480, -.345), (.505, -.385), (.485, -.425), (.44, -.425), (.36, -.38), (.30, -.38)]], .026, .006), 'steel', B((s * .163, 0, 0)), rot=(0, 90, 0))
    F.add(rbox(.152, .075, .075, .010), 'graphite', B((0, -.085, .285))); F.add(rbox(.152, .05, .06, .008), 'steel', B((0, -.42, .305))); F.socks([B((x, -.085, .3225)) for x in (-.045, .045)], r=.010)
    F.add(lathe([(0, -.176), (.013, -.176), (.013, .176), (0, .176)], 20, .001), 'steel', B((0, -.388, .470)), rot=(0, 0, 90)); F.add(lathe([(.014, -.118), (.024, -.114), (.026, -.07), (.0245, 0), (.026, .07), (.024, .114), (.014, .118)], 30, .003), 'rubber', B((0, -.388, .470)), rot=(0, 0, 90)); [F.add(band(.0262, .012, .012, 30, .003), 'amber', B((x, -.388, .470)), rot=(0, 0, 90)) for x in (-.128, .128)]
    F.add(lathe([(0, -.062), (.013, -.062), (.013, .062), (0, .062)], 16, .001), 'steel', PIN, rot=(0, 0, 90)); F.body(); F.part(f'mv_ram_{i}', PIN, parent=P); F.add(lathe([(0, .0), (.0165, .0), (.0165, .46), (0, .46)], 20, .001), 'steel', PIN, R=look(-d)); F.add(lathe([(0, -.022), (.030, -.022), (.030, .022), (0, .022)], 22, .004), 'steel', PIN, rot=(0, 0, 90)); F.body()
    F.mark(f'hand_breaker_{i}', B((0, -.388, .480)), (-10, 0, 0)); F.mark(f'pin_{i}', PIN); F.mark(f'cyl_{i}', A)
    # gauge on the fascia below
    G = Frame(m, F.p((bx, .702, -.127)), R=F.R @ rotm(-50.5, 0, 0)); G.add(lathe([(0, 0), (.074, 0), (.074, .012), (.066, .020), (.060, .020), (.058, .008), (0, .008)], 44, .003), 'brass', rot=(90, 0, 0)); G.add(lathe([(0, .0082), (.057, .0082), (.057, .009), (0, .009)], 40, 0), 'ceramic', rot=(90, 0, 0))
    for t in range(13): a = math.radians(150 - t * 10); k = .010 if t % 3 == 0 else .006; G.add(rbox(k, .0014 if t % 3 else .0022, .0006, .0002, 1), 'black' if t < 10 else 'amber', (math.cos(a) * .046, math.sin(a) * .046 - .012, .0095), rot=(0, 0, math.degrees(a)))
    G.part(f'mv_needle_{i}', (0, -.012, .0125)); G.add(prism([(-.0022, -.010), (.0022, -.010), (.0009, .046), (-.0009, .046)], .0012, .0003, 1), 'black', (0, -.012, .0125)); G.add(lathe([(0, 0), (.0065, 0), (.0065, .003), (0, .003)], 16, .0006), 'gun', (0, -.012, .0118), rot=(90, 0, 0)); G.body(); G.add(lathe([(0, .0168), (.058, .0168)], 32, 0), 'glass', rot=(90, 0, 0))
    G.part(f'glow_stat_{i}', (.105, 0, .008)); G.add(lathe([(0, 0), (.0085, 0), (.0085, .004), (.005, .007), (0, .007)], 18, .001), 'glow_amber', (.105, 0, .008), rot=(90, 0, 0)); G.body(); G.add(lathe([(.009, 0), (.0135, 0), (.0135, .010), (.009, .011)], 20, .001), 'steel', (.105, 0, 0), rot=(90, 0, 0)); G.socks([(-.105, 0, 0)], r=.010); icon(i - 1, (-.235, 0, .0), G, .88)

# ---------------------------------------------------------------- main isolator, on the right
ix = 2.06; F.add(prism(octo(.52, .66, .07), .34, .020, 3), 'pale', (ix, 1.115, -.66)); F.add(prism(octo(.60, .16, .03), .42, .014, 3), 'gun', (ix, .86, -.64)); F.socks([(ix + a * .21, 1.115 + b * .27, -.49) for a in (-1, 1) for b in (-1, 1)], r=.018); F.panel(.34, .40, (ix, 1.12, -.49), mat='graphite', c=.05, bolts=False)
F.add(lathe([(0, 0), (.135, 0), (.135, .022), (.122, .032), (.092, .032), (.088, .022), (0, .022)], 48, .004), 'steel', (ix, 1.13, -.46), rot=(90, 0, 0))
for a in range(0, 100, 10): q = math.radians(90 + a); F.add(rbox(.013, .0035, .002, .0006, 1), 'black', (ix + math.cos(q) * .107, 1.13 + math.sin(q) * .107, -.427), rot=(0, 0, 90 + a))
for a in (90, 180): q = math.radians(a); F.add(lathe([(0, 0), (.017, 0), (.017, .03), (.012, .036), (0, .036)], 20, .002), 'brass', (ix + math.cos(q) * .165, 1.13 + math.sin(q) * .165, -.462), rot=(90, 0, 0))
F.part('mv_isolator', (ix, 1.13, -.44)); F.add(lathe([(0, 0), (.080, 0), (.080, .030), (.066, .046), (.034, .050), (0, .050)], 40, .005), 'gun', (ix, 1.13, -.436), rot=(90, 0, 0)); F.add(prism([(-.030, -.055), (.030, -.055), (.026, .13), (.020, .235), (-.020, .235), (-.026, .13)], .034, .008, 3), 'steel', (ix, 1.13, -.382)); F.socks([(ix, 1.13, -.365)], r=.020)
F.add(lathe([(0, 0), (.014, 0), (.014, .03), (.026, .034), (.029, .06), (.029, .13), (.024, .155), (0, .160)], 30, .003), 'rubber', (ix, 1.335, -.375), rot=(90, 0, 0)); F.add(band(.0302, .010, .014, 30, .003), 'amber', (ix, 1.335, -.325), rot=(90, 0, 0)); F.body()
F.mark('hand_isolator', (ix, 1.335, -.26)); F.mark('fx_isolator', (ix, 1.45, -.6), kind='arc')

m.part('copper_v', (0, 0, 0)); m.parts['copper_v'].R = np.column_stack([X, -Z, Y]); m.body()   # upright bars: turned, so their brushing runs along them
# ---------------------------------------------------------------- copper: nested bars with big bends, ceramic everywhere it is held
for n, (y, xe) in enumerate(((1.62, -1.26), (1.455, -1.44), (1.29, -1.62))):
    z = -.455 - n * .0; bar(F, [(X0 - .5, y, z), (xe, y, z), (xe, 1.075, z)], .115, .046, .105, n=12); t = insulator(F, (xe, .762, z), r=.078, h=.225, n=3); F.add(lathe([(0, 0), (.024, 0), (.024, .07), (0, .07)], 20, .002), 'brass', t - [0, .02, 0])
    for q in (-2.15, -2.86): t = insulator(F, (q, y, -.80), (0, 0, 1), r=.048, h=.20, n=3); F.socks([(q - .02, y + .026, z + .024), (q - .02, y - .026, z + .024)], r=.0105, mat='gun')
for n, (y, xe) in enumerate(((2.33, -.10), (2.13, -.34))):   # the heavy pair behind, turning up into the dark
    bar(F, [(X0 - .5, y, -.98), (xe, y, -.98), (xe, 4.3, -.98)], .155, .055, .16, n=14); [insulator(F, (q, y, -1.42), (0, 0, 1), r=.066, h=.30, n=4) for q in (-2.4, -1.15)]; splice(F, (-1.78, y, -.952), .20, .145)
for n, (y, x0, x1) in enumerate(((2.14, 2.02, -.76), (2.31, 2.19, -.60))):   # the common bus from the isolator across all three
    xe = x0; bar(F, [(xe, 1.36, -.80 - .0 * n), (xe, y, -.80), (.52 if False else x1 + .0, y, -.80)], .13, .05, .13, n=12)
for bx in BX: bar(F, [(bx, 2.36, -.755), (bx, 1.80, -.755)], .125, .036, 0, part='copper_v'); splice(F, (bx, 2.225, -.738), .125, .30, .018, r=.014); insulator(F, (bx + .46, 2.78, -.80), (0, -1, 0), r=.072, h=.30, n=4)
for n, bx in enumerate(BX):   # outgoing: down through the bed, up the back, away overhead
    q = bx + .44; bar(F, [(q, .72, -1.28), (q, 2.5 + n * .16, -1.28), (X1 + .6, 2.5 + n * .16, -1.28)], .13, .05, .13, n=10, part='copper_v'); F.add(prism(octo(.215, .055, .015), .13, .010), 'ceramic', (q, .800, -1.28)); F.add(prism(octo(.26, .030, .008), .17, .008), 'gun', (q, .772, -1.28)); F.socks([(q + a, .788, -1.215) for a in (-.105, .105)], (0, 1, 0), .010); insulator(F, (q, 1.20, -1.62), (0, 0, 1), r=.058, h=.26, n=3); F.add(prism(octo(.17, .10, .02), .07, .008), 'graphite', (q, 1.20, -1.28))
for q in (-2.62, -1.95, -.95): t = insulator(F, (q, .762, -.98), r=.085, h=.34, n=5); bar(F, [(q, t[1] - .02, -.98), (q, 2.06, -.98)], .075, .05, 0, part='copper_v'); splice(F, (q, 2.085, -.950), .13, .10, .016, r=.010)
F.piston((-2.62, .8, -.62), (-2.42, 1.10, -.98), .045); F.add(prism(octo(.60, .16, .04), .22, .014, 3), 'graphite', (-2.35, .84, -.60)); F.panel(.42, .10, (-2.35, .84, -.49), mat='pale', c=.02, amber=.5)

# a cam drum that times the relays: it steps round now and then
dx = -2.62; F.add(prism(octo(.44, .06, .015), .22, .010), 'gun', (dx + .98, .79, -.655)); DC = np.array([dx + .98, .915, -.665]); [F.add(prism([(-z, y) for z, y in [(-.05, -.12), (.05, -.12), (.05, .02), (.025, .052), (-.025, .052), (-.05, .02)]], .02, .006), 'graphite', DC + [s * .19, 0, 0], rot=(0, 90, 0)) for s in (-1, 1)]
F.part('mv_drum', DC); F.add(lathe([(0, -.165), (.055, -.165), (.055, .165), (0, .165)], 36, .003), 'rubber', DC, rot=(0, 0, 90)); F.add(lathe([(0, -.23), (.012, -.23), (.012, .23), (0, .23)], 14, .001), 'steel', DC, rot=(0, 0, 90))
for n in range(7): xq = -.135 + n * .045; [F.add(loop_lathe([(.054, -.013), (.0605, -.013), (.0605, .013), (.054, .013)], 20, .002, arc=a1), 'copper', DC + [xq, 0, 0], R=rotm(a0, 0, 0) @ rotm(0, 0, 90)) for a0, a1 in ((g.uniform(0, 360), g.uniform(60, 150)), (g.uniform(0, 360), g.uniform(40, 90)))]
F.body()
for n in range(7): F.add(rail([DC + [-.135 + n * .045, .10, -.05], DC + [-.135 + n * .045, .10, .02], DC + [-.135 + n * .045, .062, .015]], .014, .004, .001, .012), 'brass')
F.add(rbox(.34, .03, .03, .005), 'ceramic', DC + [0, .105, -.05])

# ---------------------------------------------------------------- the heavy frame round the bay
def post(xa, xb, xc, xd, sg):
    F.add(prism([(xa, .30), (xb, .30), (xd, 3.02), (xc, 3.02)], .46, .026, 3), 'graphite', (0, 0, -.19)); k = lambda t, u: (xa + (xb - xa) * u) * (1 - t) + (xc + (xd - xc) * u) * t
    F.add(prism([(k(.10, .16), .57), (k(.10, .84), .57), (k(.93, .84), 2.83), (k(.93, .16), 2.83)], .03, .010, 3), 'graphite', (0, 0, .045)); F.socks([(k(t, .5), .30 + 2.72 * t, .060) for t in (.14, .36, .62, .89)], r=.019)
    F.add(rbox(.022, 2.6, .05, .006), 'steel', ((xa + xc) / 2 if sg > 0 else (xb + xd) / 2, 1.66, -.02), rot=(0, 0, -math.degrees(math.atan2((xc if sg > 0 else xd) - (xa if sg > 0 else xb), 2.72)))); F.add(flat([(-.013, -.08), (.013, -.08), (.013, .08), (-.013, .08)]), 'amber', (k(.24, .3), .30 + 2.72 * .24, .0615), rot=(0, 0, -4))
post(2.50, 2.86, 2.80, 3.06, 1); post(-3.36, -3.0, -3.56, -3.30, -1)
x = -3.5
while x < 2.95: e = min(x + 1.32, 3.0); ext([(-.50, 2.72), (-.10, 2.66), (.045, 2.76), (.045, 2.96), (-.12, 3.10), (-.50, 3.10)], e - x - .012, 'graphite', (x + e) / 2, .018); F.panel((e - x) * .8, .15, ((x + e) / 2, 2.86, .045), mat='pale' if g.random() < .7 else 'graphite', c=.03, amber=.5 if g.random() < .5 else 0); x = e
F.add(rbox(6.2, .06, 1.5, .01), 'dark', (-.25, 3.12, -1.2)); [F.add(rbox(.06, 3.0, 1.75, .01), 'dark', (q, 1.6, -.95)) for q in (-3.72, 3.10)]
for q in np.arange(-3.0, 2.9, .9): F.add(tube([(q, 3.0, -1.15), (q, 2.86, -1.15), (q + .18, 2.72, -1.2), (q + .18, 2.4, -1.5)], .022, 10, .07), g.choice(['rubber', 'brass']))

# ---------------------------------------------------------------- lights and markers
def down(n, at, to, **k):
    a, t = np.array(at, float), np.array(to, float); d = unit(t - a); F.add(prism(octo(.20, .085, .02), .10, .010), 'graphite', a - d * .05, R=look(d) @ rotm(90, 0, 0)); F.part('glow_' + n, a); F.add(rbox(.13, .004, .035, .001, 1), 'glow_lamp', a + d * .002, R=look(d)); F.body(); F.aim(n, a + d * .03, t, **k)
down('spot_a', (.34, 2.62, .02), (.32, .95, -.52), energy=5.0, range=4.4, angle=43, color='#ffe6c8'); down('spot_b', (-1.55, 2.60, .02), (-1.98, 1.15, -.55), energy=4.4, range=4.4, angle=46, color='#ffdcb4'); F.aim('spot_c', (-.15, .83, -1.40), (.3, 2.1, -.85), energy=1.9, range=3.4, angle=64, color='#ffb870', shadow=0); F.mark('omni_a', (-1.35, 1.92, -.10), energy=.55, range=2.3, color='#ffd2a0', specular=1.0); F.mark('omni_b', (.75, 2.02, -.22), energy=.42, range=2.0, color='#ffd2a0', specular=.9)
m.mark('probe_a', (.5, 1.75, 7), size=[9, 7, 14.5]); F.mark('use_switchgear', (.30, 0, 1.02)); F.mark('hand_switchgear', (.30, 1.10, -.2)); F.aim('view_switchgear', (1.02, 1.60, 1.36), (.20, 1.205, -.55), fov=54); F.mark('snd_switchgear', (.3, 1.4, -.8), cue='hum_switchgear', db=0, range=15)
ways(m, 'a', [r.at(q, -.86, .36) for q in np.arange(.8, sh(3.4), 1.3)] + [F.p((x, .81, -.255)) for x in (2.5, 1.6, .7, -.2, -1.1, -2.0, -2.9)] + [r.at(q, -.86, .36) for q in np.arange(sh(10.9), r.L - .3, 1.3)]); ways(m, 'b', [r.at(q, .86, .36) for q in np.arange(1.2, r.L - .6, 2.2)]); ways(m, 'c', [F.p((x, 2.90, .06)) for x in (-3.0, -1.6, 0, 1.4, 2.7)], 'wall', F.d((0, 0, 1))); F.mark('weld_a', (-1.78, 2.13, -.90)); F.mark('weld_b', (2.6, 1.9, .06))
finish(m)

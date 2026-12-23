"""
Noah's cabin: the only room made for a person. Padded walls, bent ribs, a slanted window with the bunk pushed up against it,
a desk of real wood, and Mira's shelf. Nothing in here has a hard corner.
Surfaces named wood.x, cloth.x and leather.x are given their own shaders by src/Ship/Modules/Cabin.cs.
"""
from parts_port import *
L = 14; m = Mod('cabin', L, 95); g = m.rng
XI, Z0, Z1, DZ = -2.24, 4.0, 11.0, 7.0; ZM, ZL = (Z0 + Z1) / 2, Z1 - Z0; MID = np.array([-5.2, 1.3, ZM])
A, B = np.array([-8.62, .46, 0]), np.array([-6.90, 2.66, 0]); SL = np.linalg.norm(B - A); sb = unit(B - A); sn = np.array([sb[1], -sb[0], 0]); RS = np.column_stack([[0, 0, -1], sb, sn])
sp = lambda a, b, c=0: A + [0, 0, ZM] + RS @ np.array([a, b, c], float)      # on the sloping hull: a towards the bow, b up the slope, c into the room
hz = lambda a, b, c=0: sp(ZM - a, b, c)                                       # the same, with a as a plain z

# ---------------------------------------------------------------- the skin of the room
prof, _ = fillet([(XI, 2.12), (XI - .42, 2.60), (-4.7, 2.74), (B[0], B[1])], .55, 8); zs = np.linspace(Z0, Z1, 15); m.add(toward(grid(np.stack([np.column_stack([prof, np.full(len(prof), z)]) for z in zs])), MID), 'cloth.wall')
m.add(rbox(5.2, .1, ZL + .3, .02, 1), 'dark', (-4.6, 2.92, ZM)); m.add(rbox(.1, 1.0, ZL + .3, .02, 1), 'dark', (XI + .02, 2.72, ZM))
DW, DH = .94, 2.04; DO = soft_rect(DW, DH, .27, 128); DC = DH / 2 + .012; FI = facing(-X); ip = lambda a, b, c=0: np.array([XI, 0, DZ]) + FI @ np.array([a, b, c], float)        # inner wall: a towards the stern, b up, c into the room
m.add(holed([(-ZL / 2 - (DZ - ZM), -DC - .1), (ZL / 2 - (DZ - ZM), -DC - .1), (ZL / 2 - (DZ - ZM), 2.3 - DC), (-ZL / 2 - (DZ - ZM), 2.3 - DC)], DO, .05, .006, 128), 'cloth.wall', ip(0, DC, -.05), R=FI)
m.add(framed(DO, [(-.012, -.10), (.075, -.10), (.075, .030), (.05, .055), (.015, .055), (-.012, .03)], .014, 3), 'wood.ry', ip(0, DC), R=FI)
end = [(XI + .05, -.1), (XI + .05, 2.5), (-4.6, 2.9), (B[0] - .1, B[1] + .12), (A[0] - .18, A[1]), (A[0] - .1, -.1)]
for z, s in ((Z0 - .05, 1), (Z1 + .05, -1)): m.add(prism(end, .10, .01, 1), 'cloth.wall', (0, 0, z)); m.add(prism(end, .06, .01, 1), 'dark', (0, 0, z - s * .10))
m.add(rbox(7.2, .12, ZL + .3, .02, 1), 'dark', (-5.6, -.12, ZM)); m.add(prism([(0, -.06), (0, .46), (-.1, .46), (-.1, -.06)], ZL, .01), 'dark', (A[0] - .02, 0, ZM))

# ---------------------------------------------------------------- the window
WW, WH, WB = 4.05, 1.66, 1.44; WO = superell(WW, WH, 5.2, 160); wa = ZM - 6.62                                # its middle, towards the bow of the room's middle
m.add(holed(np.array([(-ZL / 2 - wa, -WB), (ZL / 2 - wa, -WB), (ZL / 2 - wa, SL - WB + .04), (-ZL / 2 - wa, SL - WB + .04)]), WO, .06, .008, 160), 'cloth.wall', sp(wa, WB, -.06), R=RS); m.add(holed(np.array([(-3.8, -1.9), (3.8, -1.9), (3.8, 1.9), (-3.8, 1.9)]), WO * 1.03, .10, .01, 160, back=True), 'hull', sp(wa, WB, -.52), R=RS)
m.add(framed(WO, [(-.05, -.20), (.10, -.20), (.13, .0), (.12, .050), (.07, .075), (.01, .06), (-.03, -.02)], .022, 4), 'leather.pad', sp(wa, WB), R=RS); m.add(framed(WO, [(-.075, -.27), (.05, -.27), (.05, -.19), (-.075, -.19)], .010, 3), 'steel', sp(wa, WB), R=RS); m.add(framed(WO, [(-.085, -.44), (.06, -.44), (.06, -.27), (-.06, -.27)], .010, 3), 'graphite', sp(wa, WB), R=RS); m.add(framed(WO, [(-.066, -.225), (-.05, -.225), (-.05, -.20), (-.066, -.20)], .004), 'rubber', sp(wa, WB), R=RS)
for c in (-.225, -.36): m.add(disc(WO + outw(WO) * -.05, 0), 'glass', sp(wa, WB, c), R=RS)
for p in polar(WO, 30)[0]: n = outw(WO)[np.argmin(np.linalg.norm(WO - p, axis=1))]; m.bolts([sp(wa + p[0] - n[0] * .060, WB + p[1] - n[1] * .060, -.19)], sn, .010, .007)
for a in (-.70, .70): m.add(rail([sp(wa + a, WB + b, -.10 + .02 * math.cos(b * 1.7)) for b in np.linspace(-WH / 2 - .02, WH / 2 + .02, 14)], .085, .13, .03, 0), 'leather.pad')        # two bent ribs cross the glass

# ---------------------------------------------------------------- ribs, pads, rails
RQ = fillet([(-.055, -.05), (.055, -.05), (.055, .035), (-.055, .035)], .028, 4, True)[0]
for z in (Z0 + .10, 5.62, 8.38, Z1 - .10): m.add(sweep(RQ, fillet([(XI + .02, .0, z), (XI, 2.05, z), (XI - .42, 2.56, z), (-4.7, 2.70, z), (B[0] + .03, B[1] - .03, z)], .5, 8)[0]), 'leather.pad')
for z in (Z0 + .10, Z1 - .10): m.add(sweep(RQ, [hz(z, b, .02) for b in np.linspace(0, SL, 10)]), 'leather.pad')
def pad(put, R, a0, a1, b0, b1, t=.055, tuft=0, mat='cloth.pad', r=.10, gap=.012):
    """One stuffed panel between two corners of a wall, with buttons if asked."""
    w, h = a1 - a0 - gap, b1 - b0 - gap; T = [((i + .5) / tuft * w - w / 2, 0) for i in range(tuft)] if tuft and w > h else [(0, (i + .5) / tuft * h - h / 2) for i in range(tuft)] if tuft else None; o = put((a0 + a1) / 2, (b0 + b1) / 2, .004); n = lambda v: int(np.clip(v * 34, 12, 34)); m.add(cushion(w, h, t, r, n(w), n(h), T, seed=g.uniform(0, 50)), mat, o, R=R)
    for x, y in T or []: m.add(ball(.010, 10, 6, sz=.6), 'leather.pad', o + R @ [x, y, t * .36], R=R)
for s in (-1, 1):        # inner wall: upright bolsters either side of the door, low kick pads, a rail of wood between
    xs = np.linspace(.62, 2.90, 5) if s < 0 else np.linspace(.62, 3.88, 7)
    for a, b in zip(xs, xs[1:]): u, v = sorted((s * a, s * b)); pad(ip, FI, u, v, .98, 2.04, .06, 3); pad(ip, FI, u, v, .16, .86, .05)
    m.add(rail([ip(s * .60, .92, .03), ip(s * xs[-1], .92, .03)], .05, .075, .018, 0), 'wood.rz', wear=1)
xs = np.linspace(XI - .62, B[0] + .22, 5)
for za, zb in ((Z0 + .18, 5.55), (5.69, 8.31), (8.45, Z1 - .18)):
    for x0, x1 in zip(xs, xs[1:]):
        y0, y1 = np.interp([(x0 + x1) / 2 - .01, (x0 + x1) / 2 + .01], prof[::-1, 0], prof[::-1, 1]); a = math.atan2(y1 - y0, .02); R = np.column_stack([[0, 0, -1], [math.cos(a), math.sin(a), 0], [math.sin(a), -math.cos(a), 0]]); m.add(cushion(zb - za - .02, abs(x1 - x0) - .02, .045, .1, 30, 14, None, seed=g.uniform(0, 50)), 'cloth.pad', np.array([(x0 + x1) / 2, (y0 + y1) / 2, (za + zb) / 2]) + R @ [0, 0, .002], R=R)
FS, FB = facing(Z), facing(-Z); bw = lambda a, b, c=0: np.array([a, b, Z0 + c]); sw = lambda a, b, c=0: np.array([-a, b, Z1 - c])            # bow wall: a is x. stern wall: a is -x
for put, R, sg, skip in ((bw, FS, 1, (-6.45, -4.75)), (sw, FB, -1, (-9, -9))):
    xe = np.linspace(-7.35 if sg > 0 else -7.0, XI - .12, 7)
    for x0, x1 in zip(xe, xe[1:]):
        u, v = sorted((sg * x0, sg * x1)); over = x0 < skip[1] and x1 > skip[0]; pad(put, R, u, v, .16, .86, .05)
        if over: pad(put, R, u, v, 1.96, 2.44, .05)
        else: pad(put, R, u, v, .98, 1.72, .055, 2); pad(put, R, u, v, 1.80, 2.42 if x1 < -2.9 else 2.18, .05)
    m.add(rail([put(sg * xe[0], .92, .03), put(sg * xe[-1], .92, .03)], .05, .075, .018, 0), 'wood.rx', wear=1)

# ---------------------------------------------------------------- the deck: quilted mats and a rug
nx, nz = 7, 7; px, pz = (XI - .05 - (A[0] + .02)) / nx, ZL / nz
for i in range(nx):
    for j in range(nz): m.add(cushion(px - .006, pz - .006, .016, .03, 13, 13, None, seed=g.uniform(0, 90), lump=.002), 'cloth.deck', (A[0] + .02 + (i + .5) * px, -.012, Z0 + (j + .5) * pz), rot=(-90, 0, 0))
rug = superell(2.9, 1.95, 2.6, 120); rk = [np.column_stack([rug * k, np.full(120, z)]) for k, z in ((1.0, .0), (1.0, .010), (.985, .017), (.93, .019), (.90, .021), (.70, .020), (.45, .020), (.20, .020), (.02, .020), (.0001, .020))]; m.add(warp(rings(rk, [0, .5, .6, 0, 0, 0, 0, 0, 0, 0]), lambda V: V + np.column_stack([np.zeros((len(V), 2)), (noise3(V, 2.4, 5) * .006 + noise3(V, 9, 8) * .002) * (V[:, 2] > .005)])), 'cloth.rug', (-5.15, .004, 7.25), rot=(-90, 0, 4))
for p, n in zip(rug, outw(rug)): a = g.uniform(-.3, .3); d = np.array([n[0] * math.cos(a) - n[1] * math.sin(a), n[0] * math.sin(a) + n[1] * math.cos(a)]); m.add(tube([(*(p + d * t), h) for t, h in ((-.01, .012), (.03, .012), (.06, .004))], .0028, 5, 0), 'cloth.rug', (-5.15, .004, 7.25), rot=(-90, 0, 4))

# ---------------------------------------------------------------- the bunk
BX0, BX1, BZ0, BZ1, BY = -8.52, -7.50, 4.18, 6.50, .46; BC = np.array([(BX0 + BX1) / 2, 0, (BZ0 + BZ1) / 2]); flat = rotm(-90, 0, 0)
m.add(prism(soft_rect(BX1 - BX0, BZ1 - BZ0, .16, 48), .34, .03, 3), 'cloth.pad', BC + Y * .25, R=flat); fb = [(BX1 + .015, .33, BZ0 + .02), (BX1 + .015, .33, BZ1 - .14), (BX1 - .13, .33, BZ1 + .015), (BX0 + .2, .33, BZ1 + .015)]; m.add(rail(fb, .035, .17, .016, .15, 8), 'wood.rz', wear=1); m.add(rail([np.array(p) + [0, -.27, 0] for p in fb], .03, .05, .010, .15, 8), 'graphite')
mt = warp(subdivide(prism(soft_rect(BX1 - BX0 - .04, BZ1 - BZ0 - .04, .17, 40), .17, .055, 4), 1), lambda V: V + np.column_stack([noise3(V, 1.8, 2) * .006, noise3(V, 1.7, 7) * .006, -np.exp(-((V[:, 0] / .36) ** 2 + ((V[:, 1] + .05) / .75) ** 2)) * .022 * (V[:, 2] > .02) + noise3(V, 3.2, 1) * .004])); m.add(mt, 'cloth.sheet', BC + Y * (BY + .055), R=flat); TOP = BY + .055 + .085
def pillow(w, h, t, at, rot, mat, seed): [m.add(cushion(w, h, t * k, .12, 26, 22, None, seed=seed + k, lump=.012), mat, at, R=rotm(*rot) @ rotm(q, 0, 0)) for k, q in ((1, -90), (.8, 90))]
pillow(.66, .42, .085, (BC[0] + .03, TOP + .055, BZ0 + .34), (-10, 3, 2), 'cloth.sheet', 3); pillow(.52, .34, .06, (BC[0] - .06, TOP + .150, BZ0 + .24), (-42, -8, 3), 'cloth.blanket', 11)
def lie(V):          # the blanket follows the mattress and the shape of someone who got up in a hurry
    V = V.copy(); V[:, 1] += (noise3(np.column_stack([V[:, 0] * 1.2, V[:, 2] * .8, V[:, 2] * 0]), 3.4, 21) * .020 + np.exp(-((V[:, 0] - .50 + .05 * np.sin(V[:, 2] * 7)) / .075) ** 2) * .055 + np.exp(-((V[:, 0] - .36 + .04 * np.sin(V[:, 2] * 5 + 1)) / .06) ** 2) * .030 + .012) * np.clip((1.02 - V[:, 2]) * 12, 0, 1); return V
m.add(warp(drape((0, 0, 0), 1.30, 1.012, .27, 7, .014, 4, 78, 48, .035), lie), 'cloth.blanket', (BX0 + .055, TOP + .004, 5.72), rot=(0, 90, 0))
# the niche at the head: soft walls, a small shelf, a reading light on a stalk
m.add(rail([hz(4.64, b, .035) for b in np.linspace(.12, SL - .08, 12)], .07, .10, .03, 0), 'leather.pad')
for b0, b1 in ((.10, .92), (.96, 1.78), (1.82, 2.66)): pad(hz, RS, 4.18, 4.60, b0, b1, .06, 1)
m.add(prism(soft_rect(.36, .40, .06, 40), .024, .009, 3), 'wood.shelf', (-7.50, 1.10, Z0 + .22), R=flat, wear=1); RL = np.array([-7.79, 1.33, Z0 + .33]); m.add(tube([(-7.66, 1.115, Z0 + .10), (-7.66, 1.26, Z0 + .11), (-7.72, 1.36, Z0 + .22), (-7.78, 1.34, Z0 + .31)], .007, 10, .05), 'brass'); RD = look((-.35, -.8, .35)); m.add(lathe([(.012, -.03), (.034, .03), (.036, .032), (.030, .032), (.008, -.022)], 28, .002), 'brass', RL, R=RD); m.part('glow_reading', RL); m.add(ball(.016, 14, 8), 'glow_lamp', RL + RD @ [0, .012, 0]); m.body()
m.add(prism(soft_rect(.15, .11, .008, 28), .024, .005), 'leather.book', (-7.48, 1.125, Z0 + .22), rot=(-90, 12, 0)); m.add(prism(soft_rect(.14, .10, .008, 28), .018, .004), 'cloth.blanket', (-7.475, 1.146, Z0 + .215), rot=(-90, -6, 0))
for z0, z1 in ((8.72, 9.72), (9.76, 10.78)):        # hull pads towards the stern, past the glass
    for b0, b1 in ((1.0, 1.82), (1.86, 2.68)): pad(hz, RS, z0, z1, b0, b1, .06, 2)
for z0, z1 in ((4.72, 5.99), (6.03, 7.30), (7.34, 8.66)): pad(hz, RS, z0, z1, .06, .44, .045); pad(hz, RS, z0, z1, 2.46, 2.76, .04)
for z0, z1 in ((6.6, 7.6), (7.64, 8.94), (8.98, 10.78)): pad(lambda a, b, c=0: np.array([A[0] + c, b, a]), facing(X), z0, z1, .10, .44, .04)

# ---------------------------------------------------------------- the desk
DX, DY, DZ0, DZ1 = -7.86, .745, 7.72, 9.70; zz = np.linspace(DZ0, DZ1, 40); q3 = np.column_stack([zz * 0, zz * 0, zz]); live = DX + .39 + noise3(q3, 1.5, 9) * .030 + noise3(q3, 5, 4) * .007; slab = [(live[i], -zz[i]) for i in range(40)] + [(DX - .42, -DZ1), (DX - .42, -DZ0)]; m.add(prism(ccw(np.array(slab)), .052, .013, 4), 'wood.desk', (0, DY, 0), R=flat, wear=1)
for z, a in ((8.30, 8), (8.62, -5)): m.add(prism([(-.030, -.013), (0, -.006), (.030, -.013), (.030, .013), (0, .006), (-.030, .013)], .003, .0008, 1), 'brass', (DX + .10, DY + .0265, z), rot=(-90, a, 0))
ck = curve([(DX + .385, 0, 8.16), (DX + .25, 0, 8.235), (DX + .12, 0, 8.30), (DX + .06, 0, 8.47), (DX + .10, 0, 8.62), (DX - .02, 0, 8.80), (DX - .16, 0, 8.93)], 90); ck[:, 0] += noise3(ck, 24, 2) * .010; ck[:, 2] += noise3(ck, 31, 6) * .008; m.add(sweep(circle(1, 5) * [.0011, .0006], ck + Y * (DY + .0262)), 'black')
m.add(prism(soft_rect(.52, .56, .06, 40), .58, .02, 3), 'wood.desk', (DX - .06, .43, 9.38), rot=(0, 90, 0))        # drawers on one side, a bent brass leg on the other
for i in range(3): y = .60 - i * .178; m.add(prism(soft_rect(.50, .160, .025, 32), .024, .008, 3), 'wood.shelf', (DX + .245, y, 9.38), rot=(0, 90, 0), wear=1); m.add(lathe([(0, 0), (.007, 0), (.006, .014), (.013, .020), (.014, .026), (0, .031)], 18, .001), 'brass', (DX + .257, y, 9.38), R=look(X))
for s in (0, 1): m.add(tube([(DX - .30 + s * .56, .0, 7.84), (DX - .30 + s * .56, .55, 7.84), (DX - .30 + s * .50, .725, 7.98)], .0155, 12, .10), 'brass')
m.add(tube([(DX - .30, .16, 7.84), (DX + .26, .16, 7.84)], .010, 10, 0), 'brass'); m.add(rbox(.62, .11, .04, .012), 'wood.desk', (DX - .06, .665, 7.90)); m.add(rbox(.03, .09, 1.4, .010), 'wood.desk', (DX - .30, .67, 8.5))
T = DY + .026
# lamp: a turned brass stem, a cloth shade, a warm bulb
lp = np.array([DX - .20, T, 9.44]); m.add(lathe([(0, 0), (.072, 0), (.076, .006), (.070, .016), (.028, .026), (.011, .036), (.0085, .14), (.013, .15), (.013, .158), (.0085, .166), (.0085, .29), (0, .29)], 36, .003), 'brass', lp); m.part('glow_shade', lp); m.add(lathe([(.112, .213), (.0705, .357)], 44, 0), 'cloth.shade', lp); m.add(lathe([(.0685, .357), (.110, .213)], 44, 0), 'cloth.shade', lp); m.body(); [m.add(loop_lathe([(a - .0015, b - .002), (a + .0015, b - .002), (a + .0015, b + .002), (a - .0015, b + .002)], 44, .0006), 'brass', lp) for a, b in ((.070, .355), (.112, .215))]; m.part('glow_bulb', lp); m.add(ball(.021, 16, 10, sy=1.2), 'glow_lamp', lp + Y * .275); m.body()
# a cup that has been mended, on a folded cloth, and the rings an older cup left behind
CUP = [(0, .004), (.024, .004), (.026, 0), (.030, 0), (.033, .006), (.040, .030), (.0415, .060), (.0405, .080), (.0385, .0815), (.0372, .080), (.0382, .058), (.0365, .030), (.028, .012), (0, .010)]
cp = np.array([DX + .16, T, 8.02]); m.add(crumple(prism(soft_rect(.17, .15, .02, 32), .008, .003), .002, 20, 2), 'cloth.blanket', cp + Y * .004, rot=(-90, 17, 0)); cq = cp + Y * .008; m.part('mv_cup', cq); m.add(lathe(CUP, 48, .0012), 'ceramic', cq); m.add(sweep(np.array(circle(1, 10)) * [.0052, .0036], curve([cq + [.0395, .066, 0], cq + [.060, .070, 0], cq + [.068, .050, 0], cq + [.058, .028, 0], cq + [.038, .024, 0]], 22)), 'ceramic'); m.add(tube([cq + [math.cos(t) * r_, h, math.sin(t) * r_] for t, h, r_ in ((2.0, .0815, .0400), (2.2, .066, .0420), (2.05, .050, .0418), (2.3, .034, .0412), (2.25, .016, .037))], .0009, 5, .01), 'brass'); m.body()
m.add(band(.041, .003, .0006, 40, .0001), 'soil', (DX + .20, T + .0006, 8.86)); m.add(band(.041, .003, .0006, 40, .0001, 250), 'soil', (DX + .245, T + .0006, 8.80))
def book(at, yaw):
    R = rotm(0, yaw, 0); w, h = .155, .215; m.add(prism(soft_rect(2 * w + .012, h + .010, .008, 32), .004, .0014), 'leather.book', at + Y * .002, R=R @ flat)
    for s in (-1, 1): u = np.linspace(0, 1, 16); hh = .016 * np.sin(np.clip(u * 3.0, 0, math.pi / 2)) * (1 - u * .35) + .002; m.add(toward(grid(np.stack([np.column_stack([s * u * w, hh, np.full(16, v)]) for v in np.linspace(-h / 2, h / 2, 6)])), (0, 9, 0)), 'cloth.paper', at + Y * .003, R=R); m.add(toward(grid(np.stack([np.column_stack([np.full(6, s * w), np.full(6, y), np.linspace(-h / 2, h / 2, 6)]) for y in (0, hh[-1])])), (s * 9, 0, 0)), 'cloth.paper', at + Y * .003, R=R)
    return R
def sketch(o, R, scale, seed):
    """A tree, drawn from memory by someone who has not seen one for a very long time."""
    q = np.random.default_rng(seed); segs = []
    def grow(p, a, ln, w, d):
        if d == 0: return
        pts = [p]
        for _ in range(4): a += q.normal(0, .13); p = p + np.array([math.sin(a), math.cos(a)]) * ln / 4; pts.append(p)
        segs.append((np.array(pts), w))
        for i in range(2 if d > 1 else 3): grow(p, a + q.uniform(.22, .62) * (1 if i % 2 else -1), ln * q.uniform(.62, .80), w * .66, d - 1)
    grow(np.array([0., 0.]), 0, .30, .0085, 6)
    for pts, w in segs: P = np.column_stack([pts * scale, np.zeros(len(pts))]); d = np.gradient(P, axis=0); d /= np.linalg.norm(d, axis=1, keepdims=True) + 1e-9; s = np.column_stack([-d[:, 1], d[:, 0], d[:, 2] * 0]) * w * scale * .5; m.add(toward(grid(np.stack([P - s, P + s], 1)), (0, 0, 9)), 'black', o, R=R)
bk = np.array([DX + .10, T, 8.52]); Rb = book(bk, 96); sketch(bk + Rb @ [.078, .0222, .070], Rb @ flat, .155, 5)
m.add(lathe([(0, 0), (.0014, .006), (.0034, .016), (.0034, .150), (0, .150)], 8, .0004), 'amber', (DX + .30, T + .0036, 8.44), R=look((-.25, .0, 1)))
bw_ = np.array([DX - .22, T, 8.30]); m.add(lathe([(0, .008), (.030, .008), (.034, 0), (.040, 0), (.060, .022), (.071, .046), (.0695, .049), (.066, .046), (.054, .026), (.030, .014), (0, .013)], 40, .002), 'wood.shelf', bw_, wear=1); [m.add(crumple(ball(1, 14, 9, *(g.uniform(.011, .019, 3) * [1, .6, 1])), .003, 40, i * 5), ('ceramic', 'graphite', 'soil', 'hull_pale')[i % 4], bw_ + [math.cos(i * 1.7) * .024, .024 + .006 * (i % 3), math.sin(i * 1.7) * .026], rot=tuple(g.uniform(0, 360, 3))) for i in range(6)]
dv = np.array([DX + .28, T + .004, 9.02]); [m.add(tube([dv, dv + [s * .018 - .10, 0, .060 + s * .02]], .0022, 8, 0), 'brass') for s in (-1, 1)]; m.add(ball(.006, 12, 8), 'brass', dv)
m.add(rbox(.13, .062, .20, .010, 3), 'wood.rz', (DX - .26, T + .032, 8.92), rot=(0, 6, 0), wear=1); m.add(rbox(.134, .003, .204, .001, 1), 'black', (DX - .26, T + .044, 8.92), rot=(0, 6, 0)); m.add(rbox(.004, .020, .022, .002), 'brass', (DX - .194, T + .040, 8.915), rot=(0, 6, 0))
pp = hz(9.42, 1.52, .070); PR = RS @ rotm(0, 0, -3); m.add(grid(np.stack([np.column_stack([np.linspace(-.15, .15, 14), np.full(14, y), .004 + .012 * np.linspace(-1, 1, 14) ** 4 * (1 + y)]) for y in np.linspace(-.20, .20, 14)])), 'cloth.paper', pp, R=PR); sketch(pp + PR @ [-.01, -.15, .0065], PR, .235, 12); [m.add(ball(.0055, 12, 6), 'brass', pp + PR @ [sx * .135, sy * .185, .014]) for sx in (-1, 1) for sy in (-1, 1)]

# ---------------------------------------------------------------- the chair: bent wood, a worn seat
CH = np.array([-7.02, 0, 8.55]); RC = rotm(0, 258, 0); cw_ = lambda *v: CH + RC @ np.array(v, float)              # local +z is the way the sitter faces, away from the back
m.add(prism(superell(.46, .44, 3, 48), .036, .013, 4), 'wood.chair', cw_(0, .445, 0), R=RC @ flat, wear=1); m.add(cushion(.40, .38, .032, .12, 20, 20, None, seed=6, lump=.006), 'leather.seat', cw_(0, .461, 0), R=RC @ flat)
for sx in (-1, 1):
    for sz in (-1, 1): a, b = cw_(sx * .165, .43, sz * .155), cw_(sx * .225, .0, sz * .215); ln = np.linalg.norm(b - a); m.add(lathe([(0, 0), (.0125, 0), (.0165, ln * .35), (.0155, ln * .6), (.0105, ln), (0, ln)], 16, .002), 'wood.chair', a, R=look(b - a))
    m.add(tube([cw_(sx * .205, .19, -.185), cw_(sx * .205, .19, .185)], .0085, 10, 0), 'wood.chair')
m.add(tube([cw_(-.205, .20, 0), cw_(.205, .20, 0)], .0085, 10, 0), 'wood.chair'); hoop = curve([cw_(-.195, .455, -.165), cw_(-.215, .66, -.215), cw_(-.165, .86, -.262), cw_(0, .925, -.280), cw_(.165, .86, -.262), cw_(.215, .66, -.215), cw_(.195, .455, -.165)], 48); m.add(sweep(np.array(circle(1, 14)) * [.0135, .0115], hoop), 'wood.chair', wear=1)
for i in range(6): t = (i + .5) / 6; x = -.15 + t * .30; m.add(tube([cw_(x * .82, .455, -.178), cw_(x * .95, .66, -.226), hoop[int(len(hoop) * (.27 + t * .46))]], .0058, 9, .1), 'wood.chair')
m.add(drape((0, 0, 0), .34, .10, .30, 3, .016, 8, 30, 26, .02), 'cloth.blanket', cw_(-.05, .935, -.245), R=RC @ rotm(0, 180, 0))

# ---------------------------------------------------------------- Mira's shelf
SX, SY, SW, SH = -5.60, 1.36, 1.10, .66; sc = lambda a, b, c=0: np.array([SX + a, SY + b, Z0 + .005 + c]); D = .125
m.add(prism(soft_rect(SW + .10, SH + .10, .07, 64), .02, .006), 'leather.pad', sc(0, 0, .008)); m.add(framed(soft_rect(SW, SH, .05, 96), [(-.022, 0), (.006, 0), (.006, D), (-.022, D)], .007, 3), 'wood.shelf', sc(0, 0, .012), wear=1); m.add(prism(soft_rect(SW - .02, SH - .02, .04, 64), .010, .002), 'wood.shelf', sc(0, 0, .018))
rows, cols, cw, rh = 3, 16, (SW - .09) / 16, (SH - .05) / 3; n = 0
for i in range(rows):
    y = SH / 2 - .025 - (i + 1) * rh; m.add(rbox(SW - .05, .014, D - .02, .004), 'wood.shelf', sc(0, y + .006, .012 + D / 2), wear=1); m.add(rail([sc(-SW / 2 + .03, y + .085, D - .006), sc(SW / 2 - .03, y + .085, D - .006)], .006, .010, .002, 0), 'brass')
    for j in range(cols):
        n += 1; c = sc(-SW / 2 + .045 + (j + .5) * cw, y + .014, .012 + D * .56); m.part(f'cyl_{n:02d}', c); rr, hh = .0205, .135
        m.add(lathe([(0, 0), (rr, 0), (rr, .012), (rr * .93, .014), (rr * .93, hh - .014), (rr, hh - .012), (rr, hh), (rr * .8, hh + .003), (0, hh + .003)], 26, .0012), 'gun', c); m.add(lathe([(rr * .94, .030), (rr * .97, .031), (rr * .97, hh - .036), (rr * .94, hh - .035)], 26, .0005), 'screen', c)
        for h in (.006, hh - .006): m.add(band(rr * 1.03, .0022, .0065, 26, .0008), 'brass', c + Y * h)
        for q in range(3): m.add(band(rr * .985, .001, .0011, 26, .0002), 'brass', c + Y * (.044 + q * .0045))
        m.add(prism([(-.0065, -.011), (.0065, -.011), (.0065, .007), (0, .012), (-.0065, .007)], .006, .0014), 'steel', c + [0, .090, rr * 1.02]); m.add(face(.0021, 10), 'black', c + [0, .090, rr * 1.02 + .0032], R=look(Z)); m.body()
        if n == 1: m.part('glow_mira', c); m.add(lathe([(rr * .985, .058), (rr * .985, .076)], 26, 0), 'glow_mira', c); m.add(face(rr * .5, 20), 'glow_mira', c + Y * (hh + .0036)); m.body(); m.mark('mira', c + [0, .06, .05])
for s in (-1, 1): m.add(tube([sc(s * (SW / 2 - .10), -SH / 2 - .01, .03), sc(s * (SW / 2 - .10), -SH / 2 - .10, .03), sc(s * (SW / 2 - .10), -SH / 2 - .01, D)], .007, 10, .05), 'brass')
m.add(prism(soft_rect(1.50, .40, .10, 48), .30, .03, 3), 'cloth.pad', (SX, .22, Z0 + .27), R=flat); m.add(cushion(1.46, .40, .075, .12, 40, 18, [(-.45, 0), (0, 0), (.45, 0)], seed=33), 'leather.seat', (SX, .37, Z0 + .27), R=flat); m.add(rail([(SX - .74, .345, Z0 + .475), (SX + .74, .345, Z0 + .475)], .022, .06, .009, 0), 'wood.rx', wear=1)        # a bench to sit on and not be able to listen

# ---------------------------------------------------------------- odds and ends of a life
m.add(rbox(.62, .085, .028, .012, 3), 'wood.shelf', ip(1.35, 1.80, .070), R=FI, wear=1)
for a in (-.22, 0, .22): m.add(lathe([(0, 0), (.011, 0), (.009, .05), (.015, .062), (.013, .072), (0, .075)], 16, .002), 'wood.rail', ip(1.35 + a, 1.795, .082), R=look(FI @ [0, .25, 1]))
def coat(at, R):
    u = np.linspace(-1, 1, 44); v = np.linspace(0, 1, 40); Vv, U = np.meshgrid(v, u, indexing='ij'); w = .05 + .17 * np.clip(Vv * 4, 0, 1) ** .6 + .05 * Vv; x = U * w; z = .02 + .055 * np.sqrt(np.clip(1 - U ** 2, 0, 1)) + .022 * np.sin(U * 9 + np.sin(Vv * 3) * .8) * np.clip(Vv * 2, 0, 1); y = -Vv * 1.02 - .05 * U ** 2 * np.clip(1 - Vv * 3, 0, 1) + .012 * np.sin(U * 5); P = np.stack([x, y, z], -1); m.add(grid(P, flip=True), 'cloth.coat', at, R=R); m.add(grid(P * [1, 1, .1]), 'cloth.coat', at, R=R)
coat(ip(1.35, 1.835, .085), FI); m.add(drape((0, 0, 0), .20, .02, .52, 3, .013, 6, 22, 30, .0), 'cloth.blanket', ip(1.35 - .22, 1.84, .10), R=FI)
m.add(prism(soft_rect(1.30, .24, .05, 48), .030, .010, 3), 'wood.shelf', (-4.55, 1.26, Z1 - .15), R=flat, wear=1); [m.add(tube([(-4.55 + s * .5, 1.245, Z1 - .02), (-4.55 + s * .5, 1.12, Z1 - .03), (-4.55 + s * .5, 1.245, Z1 - .22)], .008, 10, .06), 'brass') for s in (-1, 1)]        # a low shelf on the stern wall: kettle, folded cloths, a second cup nobody uses
kt = np.array([-4.92, 1.275, Z1 - .15]); m.add(lathe([(0, 0), (.060, 0), (.074, .012), (.080, .045), (.070, .085), (.044, .108), (.040, .112), (.042, .116), (.030, .124), (.008, .130), (.011, .142), (0, .146)], 40, .002), 'copper', kt); m.add(sweep(circle(.0085, 10), curve([kt + [.070, .040, 0], kt + [.105, .060, 0], kt + [.115, .100, 0]], 16)), 'copper'); m.add(tube([kt + [-.052, .100, 0], kt + [-.055, .175, 0], kt + [.050, .175, 0], kt + [.050, .100, 0]], .0045, 8, .05), 'brass'); m.add(lathe([(0, -.03), (.008, -.03), (.009, .03), (0, .03)], 12, .002), 'wood.rail', kt + [0, .176, 0], R=look(X))
m.add(lathe(CUP, 40, .0012), 'ceramic', (-4.66, 1.275, Z1 - .14))
for i in range(4): m.add(crumple(prism(soft_rect(.26 - i * .006, .17, .03, 36), .022, .009, 3), .003, 14, i * 3), ('cloth.blanket', 'cloth.sheet', 'cloth.coat', 'cloth.sheet')[i], (-4.22, 1.288 + i * .022, Z1 - .145), rot=(-90, i * 3 - 4, 0))
LN = np.array([-4.75, 2.12, 7.0]); m.add(tube([(LN[0], 2.72, LN[2]), LN + Y * .17], .0035, 6, 0), 'rubber'); m.part('mv_lantern', (LN[0], 2.70, LN[2])); gl = [(.045 + .13 * math.sin(t) ** .8, -.155 * math.cos(t)) for t in np.linspace(.22, math.pi - .22, 26)]; m.add(lathe(gl, 56, 0), 'cloth.lantern', LN); m.add(lathe([(a - .002, b) for a, b in gl][::-1], 56, 0), 'cloth.lantern', LN)        # the lantern: a cloth globe hung from the middle rib
for a, b, k in [(*gl[0], .003), (*gl[-1], .003), *[(.0455 + .13 * math.sin(t) ** .8, -.155 * math.cos(t), .0011) for t in np.linspace(.45, math.pi - .45, 9)]]: m.add(loop_lathe([(a - k, b - k), (a + k, b - k), (a + k, b + k), (a - k, b + k)], 48, k * .3), 'wood.rail', LN)
m.part('glow_lantern', LN); m.add(ball(.024, 14, 9), 'glow_lamp', LN); m.body()

# ---------------------------------------------------------------- floor and walls to stand on
ground(m, A[0], XI + .5, Z0, Z1); wallrun(m, [(XI - .06, 6.50), (XI - .06, Z0 + .52), (SX + .80, Z0 + .52), (SX - .80, Z0 + .52), (BX1 + .10, Z0 + .3), (BX1 + .10, BZ1 + .10), (-8.05, BZ1 + .16), (-8.05, 7.62), (DX + .50, 7.62), (DX + .50, 9.78), (-8.0, 9.80), (-8.0, Z1 - .10), (-5.3, Z1 - .10), (-5.3, Z1 - .30), (-3.8, Z1 - .30), (-3.8, Z1 - .10), (XI - .06, Z1 - .10), (XI - .06, 7.50)]); wallrun(m, [(CH[0] + math.cos(t) * .27, CH[2] + math.sin(t) * .27) for t in np.linspace(0, tau, 9)], 1.0)

# ---------------------------------------------------------------- light, places to be
m.mark('omni_desk', lp + [.02, .30, 0], energy=.62, range=3.2, color='#ffb878', shadow=1, fog=.25, specular=.25); aim(m, 'spot_desk', lp + [.0, .30, 0], lp + [.22, 0, -.42], energy=.55, range=2.2, angle=66, color='#ffbe80', fog=.2)
m.mark('omni_lantern', LN, energy=1.7, range=6.0, color='#ffb46e', shadow=1, fog=.2); m.mark('omni_reading', (-7.80, 1.27, Z0 + .38), energy=.5, range=2.0, color='#ffb070', shadow=0, fog=0); m.mark('omni_mira', sc(-SW / 2 + .06, .22, .22), energy=.0, range=.9, color='#ffd9a6', fog=0)
aim(m, 'spot_window', sp(wa, WB + .4, -.9), (-6.2, .2, 7.2), energy=.55, range=7, angle=44, color='#9db4d6', fog=.5)
m.mark('probe_a', (-5.4, 1.35, 7.5), size=[7.4, 3.2, 7.4]); m.mark('fog_out', (-13.4, 2.6, 7.0), size=[8.6, 11, 26]); m.mark('snd_quiet', LN, cue='bed_cabin', db=-6, range=9)
m.mark('use_bunk', (BX1 + .42, 0, 5.35), (0, 90, 0), label='Lie down'); aim(m, 'view_bunk', np.array([-7.70, .98, 5.22]), (-10.6, 2.55, 7.25)); m.mark('hand_bunk', (BX1 - .05, TOP + .03, 5.35), (0, 90, 0))
m.mark('use_shelf', (SX + .10, 0, Z0 + .95), (0, 0, 0), label='Mira'); aim(m, 'view_shelf', np.array([SX - .22, 1.48, Z0 + .92]), sc(-.20, .06, .05)); m.mark('hand_shelf', sc(-SW / 2 + .07, .17, .16), (0, 0, 0))
m.mark('use_desk', (-7.02, 0, 8.10), (0, 90, 0), label='Sit at the desk'); aim(m, 'view_desk', np.array([-6.98, 1.24, 8.48]), (DX - .25, T + .12, 8.62)); m.mark('hand_desk', (DX + .26, T + .02, 8.30), (0, 90, 0))
m.mark('use_window', (-7.55, 0, 7.10), (0, 90, 0), label='Look out'); aim(m, 'view_window', np.array([-7.60, 1.58, 7.05]), hz(7.2, 1.55)); m.mark('hand_window', hz(7.0, .60, .06), (0, 90, 0))
m.save()

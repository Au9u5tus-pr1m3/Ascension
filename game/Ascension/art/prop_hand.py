"""Noah's right hand and forearm. Built in millimetres in the flat pose; HandRig.cs bends it.
Origin at the wrist, fingers along -Z, back of the hand +Y, thumb on -X. Joint x is the bending axis: flex is a negative turn about it."""
from kit import *; from parts_ext import *
m = ModX('hand', reach=.028, lift=.0004, one=True); MM = .001
X, Y, Z = np.eye(3); RX = rotm(0, 0, -90)      # turns a +y piece to +x

class J:
    """A joint: place and turn in the hand's own space, millimetres."""
    def __init__(s, name, o, R=np.eye(3), parent=None): s.name, s.o, s.R = name, np.asarray(o, float), np.asarray(R); m.part(name, s.o * MM, euler(s.R), parent.name if parent else None)
    def put(s, piece, mat, at=(0, 0, 0), R=None, scale=1.0, wear=1.0, rnd=None): return m.add(piece, mat, (s.o + s.R @ np.asarray(at, float)) * MM, R=s.R if R is None else s.R @ R, scale=np.asarray(scale) * MM, part=s.name, wear=wear, rnd=rnd)
    def on(s, sk, a, v, piece, mat, lift=0.0, turn=0, wear=.6, base=(0, 0, 0)):
        """Sit a +y piece on a skin."""
        p, F = sk.at(a, v, lift); return s.put(piece, mat, p + np.asarray(base), F @ rotm(90, 0, 0) @ rotm(0, turn, 0), wear=wear)

def stadium(r, l, n=14):
    """Outline of a cheek: round at the joint, running back l."""
    a = np.linspace(-90, 90, n); return [(r * math.cos(math.radians(t)), r * math.sin(math.radians(t))) for t in a] + [(-l, r * .80), (-l - r * .25, r * .5), (-l - r * .25, -r * .5), (-l, -r * .80)]
def cheeks(j, z, r, w, l, t, mat='graphite', cap='steel', capr=.52):
    """Two fork plates that hold the next joint, with turned pins. They reach back towards +z."""
    P = prism(stadium(r, l, 9), t, t * .28, 2)
    for sx in (-1, 1):
        j.put(P, mat, (sx * (w / 2 - t / 2), 0, z), rotm(0, 90, 0)); j.put(pin(r * capr, t * .62), cap, (sx * (w / 2 - t * .1), 0, z), rotm(0, 0, -90 * sx)); j.put(lathe([(r * capr * 1.24, 0), (r * capr * 1.24, t * .22), (r * capr * 1.0, t * .22)], 20, 0), 'dark', (sx * (w / 2 - t * .05), 0, z), rotm(0, 0, -90 * sx))
def arch(w, h, low=-.18, sh=.30, top=.5, side=.22):
    """Cross-section of a finger plate: flat top, sloping shoulders, upright sides."""
    return [(-w / 2, h * low), (-w / 2 * 1.0, h * side), (-w * sh, h * top), (w * sh, h * top), (w / 2, h * side), (w / 2, h * low)]

def segment(j, L, w0, w1, h0, h1, r0, r1, screws=2, long=False):
    """One finger bone between two joints: dark core, pale cover, rubber pad, pull rods and the fork for the next joint."""
    W, H = (lambda d: w0 + (w1 - w0) * np.clip(np.asarray(d) / L, 0, 1)), (lambda d: h0 + (h1 - h0) * np.clip(np.asarray(d) / L, 0, 1)); wm = (w0 + w1) / 2; hm = (h0 + h1) / 2
    j.put(gear(r0 * 1.0, w0 * .60, 13, .17, .8), 'rubber'); j.put(lathe([(0, -w0 * .335), (r0 * .74, -w0 * .335), (r0 * .74, w0 * .335), (0, w0 * .335)], 18, 0), 'gun', R=RX)
    a, b = r0 * .45, L - r1 * .55
    j.put(limb(b - a, lambda d: W(d) * .72, lambda d: H(d) * .74, osec, b0=1.4, b1=1.2, nz=2, seg=2, n=2, z0=-a, y=-.2, ct=.34, cb=.30), 'dark')
    cheeks(j, -L, r1 * .90, w1 * .90, r1 * 1.15, w1 * .125)
    # the cover
    v0, v1 = r0 * .62, L - r1 * .74; kx = [(0, 1.02), (L * .35, 1.03), (L, w1 / w0 * 1.0)]; ky = [(0, 1.0), (L * .3, 1.03), (L, h1 / h0 * 1.0)]
    sk = wrap(arch(w0 * 1.02, h0 * 1.06), h0 * .15, v1 - v0, 1.7, .62, kx=kx, ky=ky, v0=v0, cut=(h0 * .17,) * 4, start=lambda q: 1.9 * (1 - q * q) if abs(q) < 1 else 0, end=lambda q: -1.2 * (1 - q ** 2), nv=4, seg=2, step=2.6, rn=2, nc=3, lip=0, back=True); j.put(sk.piece, 'pale'); s = sk.half
    for k in range(screws): sx = (-1, 1)[k % 2]; j.on(sk, sx * w0 * .20 * (.8 if k > 1 else 1), v0 + (v1 - v0) * (.30 if k < 1 else .74), screw(1.15, .10), 'steel', .02, 20 * k)
    # a raised line round the cover near the joint, and a small slot
    g = wrap(arch(w0 * 1.02 + .5, h0 * 1.06 + .5), h0 * .15, 1.0, .9, .22, kx=kx, ky=ky, v0=v1 - 2.6, nv=1, seg=1, step=4, rn=2); j.put(g.piece, 'graphite')
    # pad and rods underneath
    n = max(3, int((b - a) / 4.2)); j.put(limb((b - a) * .92, lambda d: wm * .74 * (1 - .10 * (2 * d / (b - a) - 1) ** 2), lambda d: hm * .40 + .55 * np.cos(np.asarray(d) / (b - a) * tau * n), rsec, y=-hm * .33, b0=2.0, b1=2.0, nz=n * 5, seg=3, z0=-a - (b - a) * .04, r=.42, n=2), 'rubber')
    for sx in (-1, 1): j.put(tube([(sx * w0 * .37, -h0 * .10, -a - .5), (sx * w0 * .43, -h0 * .20, -a - 3), (sx * w1 * .43, -h1 * .20, -b + 3), (sx * w1 * .38, -h1 * .08, -b)], .72, 6, 2, 2), 'steel')
    return sk

def tip(j, L, w0, h0, r0):
    """The last bone: a rubber fingertip under a two-piece pale cap."""
    j.put(gear(r0 * 1.0, w0 * .60, 13, .17, .8), 'rubber'); j.put(lathe([(0, -w0 * .335), (r0 * .74, -w0 * .335), (r0 * .74, w0 * .335), (0, w0 * .335)], 18, 0), 'gun', R=RX); a = r0 * .4; B = L - a
    j.put(limb(B, [(0, w0 * .72), (B * .35, w0 * .84), (B * .7, w0 * .78), (B, w0 * .62)], [(0, h0 * .74), (B * .3, h0 * .80), (B * .68, h0 * .74), (B, h0 * .52)], rsec, y=[(0, -.2), (B * .5, -h0 * .06), (B, -h0 * .13)], b0=1.2, b1=h0 * .27, nz=10, seg=6, z0=-a, r=.46, n=4), 'rubber', wear=.2)
    for i in range(6): d = B * (.36 + i * .085); j.put(rail([(-w0 * .25, -h0 * .435 - .3 * math.sin((i + 1) / 7 * math.pi) * h0 * .1, -a - d), (w0 * .25, -h0 * .435 - .3 * math.sin((i + 1) / 7 * math.pi) * h0 * .1, -a - d)], .55, .9, .2, 0), 'rubber')
    v0 = r0 * .62; mid = L * .56; kx = [(0, 1.0), (L * .4, 1.02), (L * .75, .93), (L * .95, .72), (L, .62)]; ky = [(0, 1.0), (L * .4, 1.02), (L * .72, .90), (L * .93, .58), (L, .42)]; pr = arch(w0 * 1.02, h0 * 1.06, -.12)
    c1 = wrap(pr, h0 * .16, mid - v0, 1.5, .55, kx=kx, ky=ky, v0=v0, cut=(h0 * .16, h0 * .16, .9, .9), start=lambda q: 1.7 * (1 - q * q), nv=3, seg=2, step=2.4, rn=2, nc=3, lip=0, back=True); j.put(c1.piece, 'pale'); c2 = wrap(pr, h0 * .16, L - .4 - mid - .8, 1.5, .55, kx=kx, ky=ky, v0=mid + .8, cut=(.9, .9, h0 * .30, h0 * .30), nv=6, seg=2, step=2.0, rn=2, nc=4, lip=0, back=True); j.put(c2.piece, 'pale'); j.put(wrap(arch(w0 * .97, h0 * 1.0, -.10), h0 * .16, L * .3, .8, .2, kx=kx, ky=ky, v0=mid - L * .12, nv=2, seg=1, step=3, rn=2).piece, 'dark')
    j.on(c1, 0, v0 + (mid - v0) * .52, screw(1.05, .10), 'steel', .02)

# ------------------------------------------------ the palm
hand = J('mv_hand', (0, 0, 0))
F = {1: dict(o=(-29.5, 9.5, -92), yaw=3.5, L=(43, 26.5, 23.5), w=(18.6, 17.0, 15.6), h=(18.2, 16.0, 14.2), r=(9.0, 7.6, 6.6)),
     2: dict(o=(-8.5, 12.2, -97), yaw=.6, L=(47, 30.5, 24.5), w=(19.2, 17.6, 16.0), h=(18.8, 16.6, 14.6), r=(9.2, 7.8, 6.8)),
     3: dict(o=(12.6, 10.2, -92.5), yaw=-2.6, L=(44, 28.5, 24), w=(18.4, 16.8, 15.4), h=(18.0, 15.8, 14.0), r=(9.0, 7.5, 6.5)),
     4: dict(o=(32.0, 5.0, -83), yaw=-7.0, L=(34, 21, 21), w=(16.4, 15.0, 13.8), h=(16.0, 14.2, 12.6), r=(8.0, 6.7, 5.8))}
kn = lambda x: spline([(-44, 8), (-29.5, 9.5), (-8.5, 12.2), (12.6, 10.2), (32, 5), (44, 1)], x)
# core: a stack of plates, seen in the gaps
hand.put(limb(78, [(0, 47), (18, 62), (45, 76), (70, 78), (78, 74)], [(0, 32), (20, 31), (50, 26), (78, 19)], osec, x=[(0, 0), (40, 0), (78, 1.5)], y=[(0, 0), (40, 1.5), (78, 3.5)], b0=4, b1=3, nz=14, z0=-8, ct=.32, cb=.36, sl=.04), 'dark')
for k, f in F.items():
    o = np.array(f['o']); R = rotm(0, f['yaw'], 0); w, r = f['w'][0], f['r'][0]
    P = prism(stadium(r * .92, r * 1.9, 9), w * .12, .55, 2)
    for sx in (-1, 1): hand.put(P, 'graphite', o + R @ [sx * w * .405, 0, 0], R @ rotm(0, 90, 0)); hand.put(pin(r * .5, 1.5), 'steel', o + R @ [sx * w * .455, 0, 0], R @ rotm(0, 0, -90 * sx))
    # tendons over each knuckle: three ribs that vanish under the back plate
    for q in (-.21, 0, .21): c = o + R @ [q * w, r * .84, 0]; hand.put(tube([c + R @ [0, -r * .10, -r * .30], c + R @ [0, r * .06, r * .35], c + R @ [0, r * .02, r * 1.5], c + R @ [0, -r * .2, r * 2.6]], 1.55, 8, 5, 3), 'rubber')
    hand.put(limb(r * 2.6, w * .60, r * 1.25, osec, z0=0, b0=1.5, b1=1.5, nz=1, seg=2, n=2), 'gun', o + R @ [0, -r * .05, r * 2.9], R)
# back plate: one broad curved cover, tapering to the wrist
top = [(-38.5, 1.5), (-36.8, 9.5), (-28, 16.2), (-9, 19.4), (9, 18.6), (20.5, 15.2), (23.5, 13.2)]; tw = [(0, .74), (22, .86), (48, .985), (66, 1.0)]; bend = [(0, -.2), (20, 1.3), (45, 1.7), (66, .7)]
arcx = lambda v: spline([(0, 1.5), (66, 0)], v)
bp = wrap(top, 7, 60, 2.6, 1.0, kx=lambda v: spline(tw, v - 18), ky=lambda v: spline([(0, .98), (66, 1.0)], v - 18), ox=lambda v: arcx(v - 18), oy=lambda v: spline(bend, v - 18) + 1.7, v0=20, cut=(6.5, 3.2, 5.5, 3.5), start=lambda q: -3.2 * (1 - q * q) + 1.8, end=lambda q: 4.4 * (1 - (q - .02) ** 2) - 1.2, nv=20, seg=4, step=1.6); hand.put(bp.piece, 'pale')
hand.put(wrap(top, 7, 63, 1.6, .5, kx=lambda v: spline(tw, v - 18) * 1.0, ky=1, ox=lambda v: arcx(v - 18), oy=lambda v: spline(bend, v - 18) - .4, v0=18.6, cut=(6, 3, 5, 3), start=lambda q: -3.2 * (1 - q * q) + 1.8, end=lambda q: 4.4 * (1 - q ** 2) - 1.2, nv=12, seg=2, step=2.4).piece, 'dark')
for a, v in ((-19, 74), (17.5, 72.5), (-15.5, 27.5), (17, 29)): p, Fr = bp.at(a, v); hand.on(bp, a, v, lathe([(3.5, -.2), (3.5, .16), (3.3, .22), (2.6, .22)], 18, 0), 'graphite', 0); hand.on(bp, a, v, screw(2.5, .12), 'steel', .02, 17 * v)
# an inlaid line and two small slots break the big plate
for a, v, w, l in ((3, 68.5, 6.5, 1.5), (3, 65.4, 6.5, 1.5), (-1, 33, 1.6, 9)): p, Fr = bp.at(a, v, -.1); hand.put(prism(octo(w, l, min(w, l) * .45), .5, .12, 1), 'dark', p, Fr)
seam = [bp.at(a, 50 + (a + 30) * .10, .02)[0] for a in np.linspace(-bp.half * .97, bp.half * .97, 30)]
# outer plate over the little finger's side
op_ = [(25.6, 15.2), (33, 11.8), (39.8, 5.2), (41.2, -3.5), (39.6, -8)]
op = wrap(op_, 5, 53, 2.3, .9, kx=lambda v: spline([(0, .73), (22, .88), (50, 1.0)], v - 22), ky=lambda v: spline([(0, 1.02), (50, 1.0)], v - 22), oy=lambda v: spline([(0, 1.4), (20, 2.4), (50, .8)], v - 22), v0=22, cut=(3, 5, 3, 5), start=lambda q: 2.5 * q + 1, end=lambda q: -3.5 * (q + 1) * .7, nv=14, seg=3, step=1.5); hand.put(op.piece, 'pale'); hand.on(op, 1, 64, screw(1.7, .12), 'steel', .02); hand.on(op, 1, 30, screw(1.7, .12), 'steel', .02)
# thumb-side cheek between index knuckle and thumb
ip = [(-37.2, 9), (-41.6, 2), (-40.8, -7), (-34, -13)]
sp = wrap(ip, 4, 42, 2.2, .8, kx=lambda v: spline([(0, .86), (20, .97), (46, .98)], v - 42), v0=42, cut=(4, 4, 4, 4), start=lambda q: 5 * q + 2, nv=10, seg=3, step=1.4); hand.put(sp.piece, 'graphite'); hand.on(sp, 0, 74, screw(1.6, .12), 'steel', .02); hand.on(sp, 0, 56, screw(1.6, .12), 'steel', .02)
# palm: gripping pads over a metal plate
hand.put(limb(58, [(0, 52), (30, 68), (58, 70)], 4, osec, x=1, y=[(0, -14.5), (30, -13.0), (58, -9.5)], b0=1, b1=1, nz=8, z0=-22, ct=.2, cb=.4), 'gun')
hand.put(limb(50, [(0, 22), (22, 27), (50, 19)], [(0, 9), (20, 12), (50, 8)], rsec, x=[(0, 20), (50, 27)], y=[(0, -15), (25, -15), (50, -10.5)], b0=5, b1=4.5, nz=16, seg=6, z0=-18, r=.46), 'rubber', wear=.2)
hand.put(limb(40, [(0, 20), (18, 25), (40, 17)], [(0, 9), (20, 12), (40, 8)], rsec, x=[(0, -17), (40, -22)], y=[(0, -14), (20, -15), (40, -12)], b0=5, b1=4.5, nz=14, seg=6, z0=-18, r=.46), 'rubber', wear=.2)
for k, f in F.items():
    o = np.array(f['o']); R = rotm(0, f['yaw'], 0); hand.put(limb(17, f['w'][0] * .9, lambda d: 7.5 + .5 * np.cos(np.asarray(d) * 1.45), rsec, b0=3, b1=3, nz=16, seg=4, z0=0, r=.44, n=3), 'rubber', o + R @ [0, -f['r'][0] * .98, 20.5], R, wear=.2)
for i in range(5): hand.put(rail([(-6 - i * .8, -17.0 + i * .55, -27 - i * 7.2), (9 - i * .5, -17.0 + i * .55, -27 - i * 7.2)], 4.6, 2.4, 1.0, 0), 'rubber', wear=.2)
hand.put(lathe([(4.6, 0), (4.6, 1.0), (4.0, 1.5), (2.6, 1.5), (2.2, .6), (0, .6)], 24, 0), 'steel', (0, -13.2, -67), rotm(188, 0, 0))
# wrist: ball, tendons into the cuff
hand.put(lathe([(0, -23)] + [(math.sin(t) * 23, -math.cos(t) * 23) for t in np.linspace(.12, math.pi - .12, 14)] + [(0, 23)], 32, 0), 'gun', scale=(1.12, .82, 1))
for i in range(20):
    a = (i + .5) / 20 * tau; ca, sa = math.cos(a), math.sin(a); q = lambda x, y, z: (ca * x, sa * y, z); hand.put(tube([q(23, 13.6, -17), q(27.4, 17.6, -8), q(28.6, 19.4, 2), q(26.8, 18.4, 12), q(23, 15, 19)], 2.55 if i % 2 else 2.0, 8, 6, 3), 'rubber' if i % 2 else 'graphite')
hand.put(lathe([(26.5, 0), (30.5, 0), (31.2, 2.2), (30.2, 5.0), (26.5, 5.4)], 56, .5, n=1), 'graphite', (0, .4, -14), rotm(-90, 0, 0), scale=(1.03, 1, .70))

# ------------------------------------------------ fingers
for k, f in F.items():
    R = rotm(0, f['yaw'], 0); L, w, h, r = f['L'], f['w'], f['h'], f['r']; a = J(f'mv_f{k}_1', f['o'], R, hand); b = J(f'mv_f{k}_2', a.o + R @ [0, 0, -L[0]], R, a); c = J(f'mv_f{k}_3', b.o + R @ [0, 0, -L[1]], R, b)
    segment(a, L[0], w[0], w[1] * 1.02, h[0], h[1] * 1.02, r[0], r[1], 2); segment(b, L[1], w[1], w[2] * 1.02, h[1], h[2] * 1.02, r[1], r[2], 1); tip(c, L[2], w[2], h[2], r[2])

# ------------------------------------------------ thumb
d0 = unit([-.60, -.30, -.74]); up0 = unit([-.56, .82, -.10]); up0 = unit(up0 - d0 * (up0 @ d0)); R0 = np.column_stack([np.cross(up0, -d0), up0, -d0]); t1 = J('mv_f0_1', (-22, -6, -20), R0, hand); L = (45, 34, 28)
t2 = J('mv_f0_2', t1.o + R0 @ [0, 0, -L[0]], R0, t1); t3 = J('mv_f0_3', t2.o + R0 @ [0, 0, -L[1]], R0, t2)
hand.put(lathe([(0, -13)] + [(math.sin(t) * 13, -math.cos(t) * 13) for t in np.linspace(.15, math.pi - .15, 12)] + [(0, 13)], 26, 0), 'gun', t1.o)
hand.put(lathe([(10.5, -2), (12.8, -2), (13.6, 0), (13.0, 3), (10.5, 3)], 32, .5, n=1), 'graphite', t1.o + R0 @ [0, 0, -1.5], R0 @ rotm(-90, 0, 0))
t1.put(limb(37, [(0, 18), (10, 24), (26, 23.5), (37, 18)], [(0, 17), (12, 22), (28, 20), (37, 16)], osec, b0=3.0, b1=2.6, nz=12, z0=-2, ct=.36, cb=.36, r=.10), 'graphite')
hz = wrap([(-12.6, -5), (-12.6, 4), (-6.5, 11.3), (6.5, 11.3), (12.6, 4), (12.6, -5)], 1.2, 26, 2.0, .8, kx=[(0, .86), (12, 1.02), (32, .94)], ky=[(0, .90), (12, 1.05), (32, .95)], v0=7, cut=(4.5, 4.5, 4.5, 4.5), nv=8, step=1.3, roundcut=False); t1.put(hz.piece, 'graphite')
for a, v in ((-4, 12), (4.2, 28)): t1.on(hz, a, v, screw(1.5, .12), 'steel', .02)
t1.put(limb(30, 17, lambda d: 8 + .5 * np.cos(np.asarray(d) * 1.4), rsec, y=-8.5, b0=4, b1=4, nz=22, seg=4, z0=-5, r=.45, n=3), 'rubber', wear=.2)
cheeks(t1, -L[0], 8.4, 18.6, 9.5, 2.5)
segment(t2, L[1], 19.6, 18.0, 18.6, 16.6, 9.0, 7.8, 2); tip(t3, L[2], 17.8, 15.6, 7.4)

# ------------------------------------------------ cuff and forearm
arm = J('mv_arm', (0, 0, 0)); el = lambda a, r: (r * 1.13 * .93 * math.cos(math.radians(a)), r * .93 * .93 * math.sin(math.radians(a)))
RB = rotm(90, 0, 0)     # +y to +z
KA = .93; cs = (1.13 * KA, 1, .93 * KA)
def ring(prof, mat, z, seg=64, b=.5, **k): arm.put(lathe(prof, seg, b, n=1 if mat != 'amber' else 2), mat, (0, 0, z), RB, scale=cs, **k)
ring([(26.6, 0), (30.4, 0), (31.8, 1.8), (31.8, 4.6), (30.6, 6.4), (26.6, 6.4)], 'rubber', 7); ring([(27, 0), (32.6, 0), (33.2, .8), (33.2, 2.4), (32.2, 3.2), (27, 3.2)], 'steel', 13.2)
ring([(30, 0), (34.2, 0), (35.6, 1.5), (36.0, 10), (35.8, 19.5), (34.6, 21.4), (30, 21.4)], 'amber', 16.6, b=.9); ring([(28, 0), (33.6, 0), (34.0, .8), (33.8, 3.2), (28, 3.2)], 'steel', 38.2); ring([(26, 0), (32.6, 0), (32.6, 5), (26, 5)], 'rubber', 41)
for a in (28, 152, 208, 332): x, y = el(a, 35.85); arm.put(screw(2.0, .2), 'steel', (x, y, 27), look((x / 1.13 ** 2, y / .93 ** 2, 0)))
arm.put(lathe([(27.5, 0), (0, 0)], 40, 0), 'black', (0, 0, 13), RB, scale=cs)
# clasp on the outer side of the cuff
x, y = el(-14, 35.9); Rc = rotm(0, 90, 0) @ rotm(0, 0, 0); arm.put(prism(octo(17, 9, 2), 2.6, .7, 3), 'steel', (x + .2, y, 27), rotm(0, 0, -10) @ Rc); arm.put(prism(octo(6, 5, 1), 3.4, .6, 2), 'graphite', (x + 1.0, y, 27), rotm(0, 0, -10) @ Rc)
gr = lambda v: spline([(0, .93), (40, 1.02), (110, 1.20), (190, 1.30), (260, 1.27)], v)      # the arm thickens towards the elbow
arm.put(limb(262, lambda d: 54 * gr(d), lambda d: 44.6 * gr(d), rsec, b0=2, b1=8, nz=24, z0=0, r=.48), 'dark', (0, 0, 41), rotm(0, 180, 0))
def panel(a0, a1, v0, L, mat, r=33.2, t=2.6, cut=(4, 4, 4, 4), n=10, **k):
    pr = [el(a, r) for a in np.linspace(a1, a0, n)]; sk = wrap(pr, 0, L, t, .95, kx=gr, ky=gr, v0=v0, cut=cut, nv=max(4, int(L / 14)), seg=3, step=3.2, place=lambda x, y, v: np.stack([x, y, 46 + v], -1), **k); arm.put(sk.piece, mat); return sk
P1 = panel(56, 116, 2, 88, 'pale', 34.0, 3.0, (5, 5, 3, 9)); P2 = panel(56, 116, 93, 150, 'graphite', 33.6)
arm.on(P1, 0, 10, screw(2.3, .15), 'steel', .02); arm.on(P1, -11, 78, screw(2.3, .15), 'steel', .02); arm.on(P1, 11, 74, screw(2.3, .15), 'steel', .02)
for v in (30, 34, 38): p, Fr = P1.at(8, v, -.1); arm.put(prism(octo(11, 1.6, .7), .6, .12, 1), 'dark', p, Fr)
p, Fr = P1.at(-9, 34, -.35); arm.put(prism(octo(4.2, 16, 1.2), 1.0, .2, 2), 'dark', p, Fr); old = m.cur; m.part('glow_arm', p * MM, (0, 0, 0), 'mv_arm'); m.add(prism(octo(1.5, 12, .6), .5, .1, 1), 'glow_amber', (p + Fr @ [0, 0, .42]) * MM, R=Fr, scale=MM, part='glow_arm'); m.cur = old
for a0, a1, mt, cuts in ((126, 178, 'graphite', ((0, 60), (63, 92), (158, 85))), (188, 262, 'graphite', ((0, 105), (108, 135))), (272, 344, 'graphite', ((0, 84), (87, 156))), (-8, 46, 'graphite', ((0, 40), (43, 110), (156, 87)))):
    for i, (v0, L_) in enumerate(cuts): sk = panel(a0, a1, 2 + v0, L_, 'pale' if (a0 == -8 and i == 1) else mt); arm.on(sk, -sk.half * .7, 2 + v0 + 7, screw(1.9, .15), 'steel', .02); arm.on(sk, sk.half * .7, 2 + v0 + L_ - 7, screw(1.9, .15), 'steel', .02)
# working parts in the gaps between the plates
for a, rr, mt in ((121, 31.6, 'steel'), (183, 31.4, 'brass'), (267, 31.2, 'rubber'), (348, 31.4, 'steel'), (51, 31.6, 'rubber')): pts = [(*[c * float(gr(v)) for c in el(a, rr)], 44 + v) for v in np.linspace(0, 240, 18)]; arm.put(tube(pts, 1.9, 10, 0), mt)
for a in (121, 348):
    for v in (18, 74, 130): x, y = [c * float(gr(v)) for c in el(a, 31.6)]; arm.put(lathe([(1.9, -4), (2.9, -4), (2.9, 4), (1.9, 4)], 16, .3), 'brass', (x, y, 46 + v), RB)
m.save()

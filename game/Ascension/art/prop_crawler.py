"""The spider crawler (about 0.9 m across the feet) and the small carrier. Built in millimetres.
Crawler space: origin on the ground under the body, forward -Z, +Y away from the surface it stands on.
Legs 1 2 3 are port, front to back; 4 5 6 starboard. In each leg bone -Z runs along the bone and X is the bending axis."""
from kit import *; from parts_ext import *
X, Y, Z = np.eye(3); RX = rotm(0, 0, -90)
HIP, COXA, FEMUR, TIBIA, RIDE = 118, 58, 172, 226, 205      # kept in step with Crawler.cs

def coffin(l, h0, h1, belly=.0):
    """Side outline of a leg cover: long, six-sided, deeper at one end."""
    return [(-l / 2, -h0 * .22), (-l / 2 + h0 * .30, -h0 / 2), (l * .30, -h1 / 2 - belly), (l / 2, -h1 * .16), (l / 2, h1 * .20), (l / 2 - h1 * .42, h1 / 2), (-l * .24, h0 / 2), (-l / 2, h0 * .26)]
def boss(j, z, r, w, y=0, cap='steel'):
    """A turned joint cap on both sides."""
    for sx in (-1, 1): j.put(lathe([(r, 0), (r, 3.4), (r * .90, 5.0), (r * .80, 5.0), (r * .76, 3.2), (r * .66, 3.2), (r * .62, 4.4), (r * .22, 4.4), (r * .16, 2.0), (0, 2.0)], 20, 0), cap, (sx * (w / 2 - .6), y, z), rotm(0, 0, -90 * sx))
def shank(j, L, w, h0, h1, z0, z1, mat='pale', dash=False, seed=0):
    """Armoured cover for a leg bone: two faceted cheeks over a dark strut, a ridge plate, bolts and pull rods."""
    l = z1 - z0; zc = -(z0 + z1) / 2
    j.put(limb(L * .94, w * .50, [(0, h0 * .62), (L * .5, h0 * .50), (L * .94, h1 * .60)], osec, b0=4, b1=4, nz=2, seg=1, n=1, z0=-L * .03, ct=.3, cb=.3), 'dark')
    P = prism(coffin(l, h0, h1), w * .26, w * .085, 2)
    for sx in (-1, 1): j.put(P, mat, (sx * w * .36, 0, zc), rotm(0, 90, 0))
    # the ridge: a raised spine plate with a shadow gap on both sides
    j.put(limb(l * .80, w * .34, [(0, 8), (l * .3, 13), (l * .8, 9)], osec, y=[(0, h0 * .44), (l * .3, h0 * .47), (l * .8, h1 * .46)], b0=2.4, b1=2.4, nz=3, seg=1, n=1, z0=-(z0 + l * .10), ct=.4, cb=.1), 'graphite')
    # pull rods under the bone
    for sx in (-1, 1): j.put(tube([(sx * w * .13, -h0 * .30, -L * .08), (sx * w * .16, -h0 * .50, -L * .20), (sx * w * .16, -h1 * .56, -L * .80), (sx * w * .13, -h1 * .28, -L * .93)], 2.6, 6, 8, 2), 'steel')
    j.put(tube([(0, -h0 * .34, -L * .16), (0, -h0 * .60, -L * .36), (0, -h1 * .58, -L * .74), (0, -h1 * .3, -L * .88)], 3.6, 7, 14, 3), 'rubber')
    for sx in (-1, 1):
        for z, y in ((z0 + l * .16, h0 * .05), (z0 + l * .84, h1 * .02)): j.put(screw(3.4, .5, 7), 'steel', (sx * w * .487, y, -z), rotm(0, 0, -90 * sx), wear=.6)
        if dash: j.put(prism([(-7, -h0 * .22), (2, -h0 * .22), (8, h0 * .22), (-1, h0 * .22)], .7, .15, 1), 'amber', (sx * w * .488, 1, zc + l * .16), rotm(0, 90, 0))
def leg(m, body, i, hip, yaw):
    """Turret at the hip, thigh, shin and a rounded magnetic foot."""
    R = rotm(0, yaw, 0); a = Joint(m, f'mv_leg{i}_a', hip, R, body)
    a.put(lathe([(0, -30), (24, -30), (30, -26), (30, -8), (33, -6), (33, 4), (30, 6), (30, 18), (25, 24), (0, 24)], 20, 0), 'graphite'); a.put(lathe([(33.2, -4), (34.4, -3.4), (34.4, 1.4), (33.2, 2)], 30, 0), 'brass')
    for k in range(5): q = (k + .5) / 5 * tau; a.put(screw(3.6, 1.4, 6), 'steel', (math.cos(q) * 20, 23.6, math.sin(q) * 20))
    a.put(limb(COXA - 8, 32, [(0, 44), (COXA - 8, 38)], osec, b0=3, b1=3, nz=1, seg=1, n=1, z0=-14, ct=.3, cb=.3), 'dark'); a.fork(-COXA, 25, 60, 24, 9, 'graphite', 'steel', .50)
    b = a.sub(f'mv_leg{i}_b', (0, 0, -COXA)); b.put(gear(22.5, 40, 11, .15, 2.4, 4), 'rubber'); shank(b, FEMUR, 44, 54, 44, 22, FEMUR - 24, 'pale', i in (1, 4, 6)); boss(b, 0, 15, 40); b.fork(-FEMUR, 22, 50, 20, 8, 'graphite', 'steel', .52)
    c = b.sub(f'mv_leg{i}_c', (0, 0, -FEMUR)); c.put(gear(20, 33, 11, .15, 2.2, 4), 'rubber'); shank(c, TIBIA - 34, 38, 46, 30, 18, TIBIA - 66, 'pale', False)
    # the foot: ferrule, neck, ball toe
    F = rotm(-90, 0, 0); c.put(lathe([(0, 0), (12, 0), (15.5, 3), (15.5, 16), (12, 20), (9, 22), (9, 34), (0, 34)], 18, 0), 'gun', (0, 0, -(TIBIA - 60)), F); c.put(lathe([(12.4, 5.5), (16.4, 6.2), (16.4, 9.4), (12.4, 10)], 24, 0), 'brass', (0, 0, -(TIBIA - 60)), F)
    c.put(lathe([(0, -14)] + [(math.sin(t) * 17, -math.cos(t) * 14) for t in np.linspace(.3, math.pi - .45, 7)] + [(0, 13)], 18, 0), 'rubber', (0, 0, -(TIBIA - 14)), F, scale=(.9, 1, .9), wear=.2); c.put(lathe([(13.6, -3), (16.2, -2.2), (16.2, 2.2), (13.6, 3)], 22, 0), 'steel', (0, 0, -(TIBIA - 20)), F)

def crawler():
    m = ModX('crawler', reach=.16, lift=.0016, one=True); body = Joint(m, 'mv_body', (0, RIDE, 0)); up = lambda x, y, v: np.stack([x, y, v], -1)
    # ---- frame: a dark spine with bays, tanks and pipes
    body.put(limb(400, [(0, 74), (70, 118), (200, 150), (320, 128), (400, 70)], [(0, 46), (80, 66), (200, 78), (330, 66), (400, 40)], osec, y=[(0, -6), (200, -6), (400, 2)], b0=8, b1=8, nz=14, seg=3, z0=200, ct=.34, cb=.42), 'dark')
    for sx in (-1, 1):
        body.put(rail([(sx * 62, -44, 150), (sx * 74, -48, 60), (sx * 74, -48, -70), (sx * 52, -40, -160)], 16, 12, 3, 30, 4), 'graphite'); body.put(tube([(sx * 60, 26, 178), (sx * 96, 24, 110), (sx * 100, 26, -60), (sx * 70, 18, -150)], 7, 10, 40, 4), 'steel'); body.put(tube([(sx * 52, 34, 176), (sx * 84, 38, 110), (sx * 88, 38, -60), (sx * 58, 28, -150)], 5, 8, 40, 4), 'brass')
        for z in (-66, 66): body.put(lathe([(0, -34), (15, -34), (18, -30), (18, 26), (14, 32), (0, 32)], 22, 1.6, n=1), 'steel', (sx * 40, -46, z), rotm(90, 0, 0)); body.put(lathe([(18.2, -8), (20, -7), (20, 7), (18.2, 8)], 22, 0), 'graphite', (sx * 40, -46, z), rotm(90, 0, 0))
    body.put(prism(octo(96, 150, 24), 10, 3, 2), 'graphite', (0, -50, 0), rotm(90, 0, 0)); body.put(prism(octo(60, 60, 14), 8, 2, 2), 'steel', (0, -57, 0), rotm(90, 0, 0)); body.put(lathe([(19, 0), (19, 5), (15, 8), (8, 8), (7, 3), (0, 3)], 26, 0), 'brass', (0, -60, 0), rotm(180, 0, 0))
    # ---- the shell: three curved plates down the back, two skirts, a tail
    arc_ = [(-142, -14), (-139, 20), (-116, 50), (-58, 80), (0, 86), (58, 80), (116, 50), (139, 20), (142, -14)]; KX = [(-215, .46), (-150, .72), (-60, .98), (30, 1.02), (120, .90), (200, .60), (238, .40)]; KY = [(-215, .40), (-160, .72), (-70, .97), (10, 1.03), (90, .98), (180, .70), (238, .36)]; OY = [(-215, 2), (-60, 4), (60, 4), (238, 8)]
    sh = lambda v0, L, t=5, b=2.2, grow=0, **k: wrap([(x * (1 + grow / 142), y + grow * (y > 0)) for x, y in arc_], 11, L, t, b, kx=KX, ky=KY, oy=OY, v0=v0, place=up, **k)
    wave = lambda a, p=2: (lambda q: a * abs(q) ** p)
    main = sh(-86, 186, cut=(22, 22, 26, 26), start=wave(26), end=wave(-46, 1.6), nv=11, step=16); body.put(main.piece, 'pale')
    hood = sh(-206, 112, cut=(16, 16, 10, 10), start=wave(30), end=wave(26), nv=8, step=16, back=True); body.put(hood.piece, 'pale')
    rear = sh(108, 122, cut=(10, 10, 20, 20), start=wave(-46, 1.6), end=wave(-36), nv=8, step=16, back=True); body.put(rear.piece, 'pale')
    body.put(sh(-196, 416, 3, 1, -7, nv=14, step=30, seg=1, cut=(20, 20, 20, 20), nc=3, start=wave(20), end=wave(-24)).piece, 'dark')     # what shows in the gaps
    # the amber flash runs over one shoulder and down both flanks
    for s0, s1, k in ((.20, .66, 1), (-.66, -.20, -1)): fl = sh(-6, 52, 1.2, .5, .5, span=(s0, s1), start=lambda q, k=k: -34 * q * k, end=lambda q, k=k: -34 * q * k, nv=4, step=14, seg=1); body.put(fl.piece, 'amber')
    for sk, pts in ((main, ((-120, -30), (120, -30), (-122, 44), (122, 44), (-26, 78), (26, 78), (-30, -72), (30, -72))), (hood, ((-60, -120), (60, -120), (-40, -186), (40, -186))), (rear, ((-60, 130), (60, 130), (-34, 206), (34, 206)))):
        for a, v in pts: body.on(sk, a, v, lathe([(7.4, -.6), (7.4, .7), (5.4, .7)], 16, 0), 'graphite'); body.on(sk, a, v, screw(5.2, .9, 12), 'steel', 0, 13 * v)
    # vent in the hood, hatch in the back, two docking sockets
    p, F = hood.at(0, -142, .2); body.put(prism(octo(62, 58, 12), 2.4, .8, 2), 'graphite', p, F); body.put(prism(octo(52, 48, 9), 2.8, .4, 1), 'black', p, F)
    for i in range(6): q, G = hood.at(0, -162 + i * 8.2, 2.0); body.put(rbox(48, 3.2, 4.4, .9, 1), 'dark', q, G @ rotm(34, 0, 0))
    p, F = main.at(-6, 26, .2); body.put(prism(octo(54, 74, 9), 1.6, .6, 2), 'pale', p, F); body.put(prism(octo(58, 78, 10), .8, .2, 1), 'dark', p, F); p, F = main.at(-6, 50, 1.4); body.put(prism(octo(26, 5, 2), 1.4, .4, 1), 'dark', p, F)
    for z in (-26, 84): p, F = main.at(0, z); body.put(lathe([(0, -8), (0, -6), (9, -6), (9.4, 3), (13.6, 3), (15, 1.6), (15, -6)][::-1], 26, 0), 'brass', p, F @ rotm(90, 0, 0)); body.put(lathe([(20, -1), (20, 1.4), (15.2, 1.8)], 26, 0), 'graphite', p, F @ rotm(90, 0, 0))
    # skirts in front of the first legs
    for sx in (-1, 1):
        sk = prism([(-46, 22), (-40, -16), (-14, -42), (10, -34), (44, 18), (40, 30), (-38, 32)], 7, 2.4, 3); body.put(sk, 'pale', (sx * 100, 4, -142), rotm(0, 90 + sx * 28, 0) @ rotm(0, 0, 0)); body.put(screw(5.0, .8), 'steel', (sx * 104.5, -18, -143), rotm(0, sx * 28, 0) @ rotm(0, 0, -90 * sx))
        body.put(prism([(-34, 20), (34, 20), (26, -14), (-20, -22)], 6, 2, 2), 'pale', (sx * 92, 6, 150), rotm(0, 90 - sx * 24, 0))
    # tail: heat sink, lamp and two whips
    for i in range(7): body.put(rbox(56 - i * 2, 34 - i * 1.4, 2.6, 1, 1), 'gun', (0, 10, 196 + i * 6))
    old = m.cur; m.part('glow_tail', np.array([0, RIDE + 24, 243]) * .001, (0, 0, 0), 'mv_body'); m.add(prism(octo(26, 4.5, 2), 3, .8, 1), 'glow_amber', np.array([0, RIDE + 30, 238.5]) * .001, scale=.001, part='glow_tail'); m.cur = old; body.put(prism(octo(38, 13, 4), 7, 1.6, 2), 'graphite', (0, 30, 235))
    for sx in (-1, 1): body.put(tube([(sx * 34, 34, 200), (sx * 40, 60, 214), (sx * 46, 128, 262)], 1.5, 6, 20, 4), 'steel'); body.put(lathe([(0, 0), (5, 0), (5, 14), (3, 18), (0, 18)], 14, .6, n=1), 'rubber', (sx * 34, 32, 200), look((sx * 6, 26, 14)))
    # ---- eyes: one great lens with four small ones packed round it
    eye = Joint(m, 'mv_eye', (0, RIDE - 4, -196), None, body); L_ = lambda r, d: [(r, 0), (r, d * .72), (r * .97, d), (r * .84, d), (r * .80, d * .80), (r * .70, d * .74), (r * .66, d * .50), (r * .50, d * .42), (r * .46, d * .22), (0, d * .22)]
    eye.put(limb(44, [(0, 92), (26, 96), (44, 82)], [(0, 60), (24, 66), (44, 54)], osec, b0=4, b1=5, nz=4, seg=3, z0=14, y=-4, ct=.32, cb=.34), 'graphite'); FW = rotm(-90, 0, 0)
    for x, y, z, r, d in ((-19, 2, -26, 27, 34), (22, 17, -26, 13.5, 24), (27, -11, -25, 12, 22), (3, -26, -24, 9.5, 18), (-20, -30, -20, 8, 16)):
        eye.put(lathe(L_(r, d), 34 if r > 20 else 22, 0), 'gun', (x, y, z), FW); eye.put(lathe([(r * 1.16, -3), (r * 1.16, d * .34), (r * 1.02, d * .42)], 34 if r > 20 else 22, 0), 'dark', (x, y, z), FW); eye.put(lathe([(r * .82, d * .82), (r * .86, d * 1.01), (r * .80, d * 1.01), (r * .78, d * .84)], 34 if r > 20 else 22, 0), 'brass', (x, y, z), FW)
        eye.put(lathe([(r * .69, d * .70)] + [(r * .69 * math.cos(t), d * .70 + r * .20 * math.sin(t)) for t in np.linspace(.2, 1.35, 5)] + [(0, d * .70 + r * .20)], 24, 0), 'screen', (x, y, z), FW)
    for i in range(16): q = i / 16 * tau; eye.put(rbox(2.4, 2.4, 9, .7, 1), 'dark', (-19 + math.cos(q) * 27.6, 2 + math.sin(q) * 27.6, -46), rotm(0, 0, math.degrees(q)))
    m.part('glow_eye', eye.o * .001, (0, 0, 0), 'mv_eye')
    for x, y, z, r, d in ((-19, 2, -26, 27, 34), (22, 17, -26, 13.5, 24), (27, -11, -25, 12, 22)): m.add(lathe([(r * .50, d * .44), (r * .60, d * .52), (r * .57, d * .54), (r * .47, d * .46)], 26, 0), 'glow_amber', (eye.o + np.array([x, y, z])) * .001, R=FW, scale=.001, part='glow_eye')
    m.body(); body.put(lathe([(0, 0), (30, 0), (34, 4), (34, 12), (28, 18), (28, 26), (0, 26)], 28, 1.4, n=1), 'rubber', (0, -4, -178), FW)
    body.put(limb(84, [(0, 150), (50, 122), (84, 98)], [(0, 92), (50, 74), (84, 50)], osec, y=[(0, 6), (84, 3)], b0=4, b1=7, nz=6, seg=3, z0=-112, ct=.42, cb=.36), 'dark')
    for sx in (-1, 1): body.put(tube([(sx * 34, 12, -170), (sx * 40, 16, -196), (sx * 30, 14, -206)], 4.5, 8, 10, 4), 'rubber')
    # ---- legs
    for i, (sx, z, yaw) in enumerate(((-1, -118, 58), (-1, 2, 90), (-1, 122, 124), (1, -118, -58), (1, 2, -90), (1, 122, -124))): leg(m, body, i + 1, body.o + np.array([sx * HIP * (.86 if z else 1), -14, z]), yaw)
    # ---- the tool arm, folded under the chin
    t1 = Joint(m, 'mv_tool_1', body.o + np.array([44, -46, -128]), None, body); t1.put(lathe([(0, -17), (15, -17), (17, -14), (17, 14), (15, 17), (0, 17)], 24, 1, n=1), 'steel', R=RX); t1.put(limb(120, [(0, 24), (120, 17)], [(0, 28), (40, 30), (120, 19)], osec, b0=3, b1=3, nz=4, seg=2, n=2, z0=-8, ct=.36, cb=.36), 'graphite'); t1.put(prism(coffin(78, 24, 17), 5, 1.4, 2), 'pale', (14, 1, -66), rotm(0, 90, 0)); t1.put(prism(coffin(78, 24, 17), 5, 1.4, 2), 'pale', (-14, 1, -66), rotm(0, 90, 0)); t1.fork(-130, 13, 26, 14, 5)
    t1.put(tube([(5, 14, -4), (5, 24, -30), (4, 20, -90), (3, 12, -124)], 2.6, 8, 16, 4), 'rubber'); t1.put(tube([(-5, 14, -4), (-5, 22, -30), (-4, 18, -90), (-3, 12, -124)], 2.0, 8, 16, 4), 'copper')
    t2 = t1.sub('mv_tool_2', (0, 0, -130)); t2.put(gear(11.5, 15, 12, .14, 1.2), 'rubber'); t2.put(limb(50, [(0, 13), (30, 18), (50, 15)], [(0, 15), (30, 19), (50, 15)], osec, b0=2, b1=2, nz=3, seg=2, n=2, z0=-7, ct=.36, cb=.36), 'pale')
    t2.put(lathe([(0, 0), (8.5, 0), (8.5, 9), (7, 11), (7, 24), (8.2, 25), (8.2, 30), (5.4, 33), (4.2, 46), (3.2, 47), (0, 47)], 20, .5, n=1), 'brass', (0, 0, -56), FW); t2.put(lathe([(7.2, 12.5), (9.4, 13), (9.4, 22), (7.2, 22.5)], 20, 0), 'ceramic', (0, 0, -56), FW); t2.put(lathe([(0, 0), (1.3, 0), (1.1, 9), (0, 10)], 8, 0), 'steel', (0, 0, -102), FW)
    t2.put(tube([(0, 11, -10), (0, 18, -30), (0, 14, -58), (0, 7, -66)], 2.2, 8, 10, 4), 'copper'); t2.put(prism(octo(8, 14, 2), 9, 1.2, 2), 'graphite', (0, -11, -40), rotm(0, 90, 0))
    m.mark('tip', (t2.o + np.array([0, 0, -112])) * .001); m.mark('dock_front', (body.o + np.array([0, 92, -26])) * .001); m.save()

def carrier():
    """A low tray-runner, 0.4 m long, that grips an edge or a rail with four rollers."""
    m = ModX('carrier', reach=.12, lift=.0014, seed=12, one=True); b = Joint(m, 'mv_body', (0, 58, 0)); FW = rotm(-90, 0, 0)
    b.put(limb(330, [(0, 60), (40, 96), (160, 108), (290, 92), (330, 58)], [(0, 24), (60, 40), (270, 40), (330, 26)], osec, b0=5, b1=5, nz=8, seg=2, z0=165, ct=.34, cb=.30), 'dark')
    pr = [(-62, -8), (-60, 14), (-44, 26), (44, 26), (60, 14), (62, -8)]; kx = [(-190, .60), (-120, .92), (0, 1.0), (120, .94), (185, .62)]; up = lambda x, y, v: np.stack([x, y, v], -1)
    for v0, L in ((-188, 78), (104, 82)):
        sk = wrap(pr, 7, L, 4, 1.7, kx=kx, ky=[(-190, .62), (-120, 1), (120, 1), (188, .66)], v0=v0, place=up, cut=(12, 12, 6, 6) if v0 < 0 else (6, 6, 14, 14), nv=6, step=9, seg=2); b.put(sk.piece, 'pale')
        for a in (-26, 26): b.on(sk, a, v0 + L * .5, screw(4, .6), 'steel')
    for sx in (-1, 1):
        b.put(rail([(sx * 56, 4, -108), (sx * 58, 8, -60), (sx * 58, 8, 60), (sx * 56, 4, 108)], 10, 22, 2.4, 12, 3), 'graphite'); b.put(prism(octo(120, 14, 4), 3, .8, 2), 'pale', (sx * 64.5, 8, 0), rotm(0, 90, 0)); b.put(prism([(-6, -5), (2, -5), (7, 5), (-1, 5)], .8, .2, 1), 'amber', (sx * 66.2, 8, 34), rotm(0, 90, 0))
    old = m.cur
    for i, (sx, z) in enumerate(((-1, -112), (1, -112), (-1, 112), (1, 112))):
        w = Joint(m, f'mv_wheel{i + 1}', b.o + np.array([sx * 54, -30, z]), None, b); w.put(lathe([(0, -9), (17, -9), (24, -8), (26, -5), (26, 5), (24, 8), (17, 9), (0, 9)], 30, 1.2, n=1), 'rubber', R=RX, wear=.2); w.put(lathe([(0, -10), (15, -10), (16, -8), (16, 8), (15, 10), (0, 10)], 26, 1, n=1), 'steel', R=RX)
        for k in range(5): q = k / 5 * tau; w.put(bolt(2.2, 1.6), 'steel', (sx * 9.8, math.cos(q) * 10, math.sin(q) * 10), rotm(0, 0, -90 * sx))
        b.put(prism(stadium(19, 30), 6, 1.6, 2), 'graphite', (sx * 40, -28, z), rotm(0, 0, 90) @ rotm(0, 90, 0)); b.put(tube([(sx * 34, -30, z), (sx * 54, -30, z)], 5, 10, 0), 'gun')
        g = Joint(m, f'mv_grip{i + 1}', b.o + np.array([sx * 26, -44, z]), None, b); g.put(lathe([(0, -7), (10, -7), (11, -5), (11, 5), (10, 7), (0, 7)], 20, .8, n=1), 'rubber'); g.put(tube([(0, -2, 0), (0, 22, 0)], 3, 8, 0), 'steel')
    # the tray and its slabs of written glass
    t = Joint(m, 'mv_tray', b.o + np.array([0, 26, 0]), None, b); t.put(prism(octo(104, 168, 10), 7, 2, 2), 'steel', (0, 4, 0), rotm(90, 0, 0)); t.put(prism(octo(92, 156, 8), 3, .6, 1), 'dark', (0, 8, 0), rotm(90, 0, 0))
    for sx in (-1, 1): t.put(rail([(sx * 50, 10, -80), (sx * 50, 10, 80)], 5, 14, 1.6, 0), 'graphite')
    for z in (-82, 82): t.put(rail([(-50, 10, z), (50, 10, z)], 5, 14, 1.6, 0), 'graphite')
    for i in range(9):
        z = -64 + i * 16; t.put(prism(octo(82, 44, 5), 5.6, 1.0, 2), 'gun' if i % 3 else 'ceramic', (0, 30, z)); m.part('glow_slab', t.o * .001, (0, 0, 0), 'mv_tray')
        for q in range(3): m.add(rbox(60 - q * 14, 1.3, 1.0, .3, 1), 'glow_archive', (t.o + np.array([-6 + q * 5, 22 + q * 9, z - 3.1])) * .001, scale=.001, part='glow_slab')
    m.cur = old; b.put(lathe([(0, 0), (15, 0), (17, 3), (17, 10), (0, 10)], 24, 1, n=1), 'rubber', (0, 10, -160), FW)
    e = Joint(m, 'mv_eye', b.o + np.array([0, 10, -176]), None, b); e.put(limb(26, [(0, 40), (26, 34)], [(0, 26), (26, 22)], osec, b0=3, b1=3, nz=2, seg=2, z0=6, ct=.34, cb=.34), 'graphite')
    for x, r in ((-7, 11), (12, 6)): e.put(lathe([(r, 0), (r, 9), (r * .9, 12), (r * .78, 12), (r * .7, 8), (r * .5, 5), (0, 5)], 24, 0), 'gun', (x, 0, -18), FW); e.put(lathe([(r * .72, 9)] + [(r * .72 * math.cos(q), 9 + r * .22 * math.sin(q)) for q in np.linspace(.2, 1.3, 4)] + [(0, 9 + r * .22)], 20, 0), 'screen', (x, 0, -18), FW)
    m.part('glow_eye', e.o * .001, (0, 0, 0), 'mv_eye'); m.add(lathe([(6.0, 5.2), (7.2, 6.4), (6.7, 6.8), (5.5, 5.6)], 22, 0), 'glow_amber', (e.o + np.array([-7, 0, -18])) * .001, R=FW, scale=.001, part='glow_eye')
    m.save()

if __name__ == '__main__':
    which = [a for a in sys.argv[1:] if a in ('crawler', 'carrier')] or ['crawler', 'carrier']
    for w in which: globals()[w]()

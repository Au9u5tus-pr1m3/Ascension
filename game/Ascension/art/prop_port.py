"""The crawl port: a burrow for one crawler, sunk into a wall, a ceiling or a machine. Built in millimetres.
Its own space: +Y points out of the wall, y = 0 is the skin it is set into, the robot leaves towards -Z, the lid is hinged on the +Z side (mv_lid, turns about X).
Clear mouth 0.69 m, flange 0.87 m, 0.39 m deep. Kept in step with crawl ports in ext_crawl_fit.py and CrawlerPort.cs."""
from kit import *; from parts_ext import *
MOUTH, DEEP, FL = 345, 385, 434
def at(r, a, y=0): a = math.radians(a); return np.array([math.sin(a) * r, y, math.cos(a) * r])
def ring(r0, r1, y0, y1, seg=96, b=1.6, arc=360): return loop_lathe([(r0, y0), (r1, y0), (r1, y1), (r0, y1)], seg, b, arc)
def port():
    m = ModX('crawler_port', reach=.30, lift=.0022, seed=31, one=True); o = Joint(m, 'port', (0, 0, 0)); Y = np.array([0, 1., 0])
    # ---- the drum: a wall with rungs, a plate at the bottom with contacts and a ring of light
    o.put(ring(MOUTH, MOUTH + 20, -DEEP - 8, -4, 72, 3), 'dark'); o.put(lathe([(0, -DEEP - 14), (MOUTH + 16, -DEEP - 14), (MOUTH + 16, -DEEP), (0, -DEEP)], 72, 3), 'graphite')
    for y in (-92, -190, -288): o.put(loop_lathe([(MOUTH - 7, y - 7), (MOUTH + 4, y - 9), (MOUTH + 4, y + 9), (MOUTH - 7, y + 7)], 72, 2.2), 'gun')
    for k in range(12): a = k * 30 + 15; o.put(rbox(16, DEEP - 26, 5, 1.8, 2), 'graphite', at(MOUTH - 1, a, -DEEP / 2 - 6), rotm(0, a, 0)); [o.put(screw(4.2, 1.0, 8), 'steel', at(MOUTH - 4, a, y), rotm(0, a, 0) @ rotm(-90, 0, 0)) for y in (-50, -140, -240, -335)]
    o.put(ring(300, 330, -DEEP - 2, -DEEP + 3, 72, 1.2), 'gun'); o.put(ring(120, 180, -DEEP - 2, -DEEP + 4, 60, 1.5), 'steel'); o.put(lathe([(0, -DEEP), (84, -DEEP), (84, -DEEP + 7), (66, -DEEP + 11), (0, -DEEP + 11)], 48, 1.5), 'gun')
    for k in range(6): a = k * 60; o.put(rbox(26, 5, 96, 1.6, 2), 'graphite', at(238, a, -DEEP + 1), rotm(0, a, 0)); o.put(lathe([(0, 0), (9, 0), (9, 6), (6, 9), (0, 9)], 20, 1), 'brass', at(40, a, -DEEP + 10))
    m.part('glow_ring', (0, 0, 0)); m.add(ring(276, 288, -DEEP - 1, -DEEP + 2.5, 72, .8), 'glow_amber', scale=.001, part='glow_ring'); m.body()
    for sx in (-1, 1): o.put(tube([at(MOUTH - 12, 90 * sx - 12, -DEEP + 4), at(MOUTH - 14, 90 * sx - 12, -210), at(MOUTH - 14, 90 * sx + 6, -120), at(MOUTH - 12, 90 * sx + 6, -20)], 6, 9, 24, 4), 'copper' if sx > 0 else 'rubber')
    # ---- the flange: what the feet find when they reach over the edge
    o.put(loop_lathe([(MOUTH - 3, -12), (FL - 10, -12), (FL, -4), (FL - 5, 8), (FL - 14, 13), (MOUTH + 12, 13), (MOUTH - 3, 6)], 120, 2.4), 'graphite'); o.put(loop_lathe([(MOUTH - 7, -3), (MOUTH + 4, -3), (MOUTH + 4, 8), (MOUTH - 1, 12), (MOUTH - 7, 8)], 96, 1.8), 'rubber', wear=.2); o.put(ring(FL - 26, FL - 20, 12, 15, 120, .8), 'steel')
    for k in range(4):                                             # four pale segments with the bolts between them
        a = k * 90 + 45; seg_ = loop_lathe([(MOUTH + 19, 12), (FL - 32, 12), (FL - 34, 16.5), (MOUTH + 21, 16.5)], 90, 1.5, 58); o.put(seg_, 'pale', R=rotm(0, a - 29, 0)); [o.put(screw(4.6, 1.2, 10), 'steel', at(MOUTH + 40, a + d, 16), rotm(0, a + d, 0)) for d in (-22, 22)]
        o.put(prism([(-13, -4), (6, -4), (13, 4), (-6, 4)], 1.0, .2, 1), 'amber', at(MOUTH + 38, a, 16.6), rotm(0, a, 0) @ rotm(-90, 0, 0))
        for d in (-7, 7): o.put(bolt(8.5, 7), 'steel', at(MOUTH + 42, k * 90 + d, 12.5), rotm(-90, 0, 0))
    m.part('glow_sign', (0, 0, 0)); m.add(prism(octo(52, 7, 2.5), 3.4, .9, 1), 'glow_amber', at(MOUTH + 42, 180, 14.5) * .001, R=rotm(-90, 0, 0), scale=.001, part='glow_sign'); m.body(); o.put(prism(octo(66, 17, 5), 4, 1.2, 2), 'gun', at(MOUTH + 42, 180, 12.6), rotm(-90, 0, 0))
    # ---- the hinge
    H = np.array([0, 30., MOUTH + 46])
    for sx in (-1, 1): o.put(prism([(-26, -18), (26, -18), (20, 6), (9, 15), (-9, 15), (-20, 6)], 30, 3, 3), 'gun', H + [sx * 128, -1, 0], rotm(0, 90, 0)); o.put(lathe([(0, -19), (12, -19), (14, -16), (14, 16), (12, 19), (0, 19)], 24, 1.2, n=1), 'steel', H + [sx * 128, 0, 0], rotm(0, 0, 90))
    o.put(tube([H + [-150, 0, 0], H + [150, 0, 0]], 7.5, 16, 0), 'chrome')
    l = Joint(m, 'mv_lid', H); C = -H + [0, 0, 0]; R_ = MOUTH - 10
    l.put(lathe([(0, -9), (R_ - 6, -9), (R_, -4), (R_, 4), (R_ - 5, 9), (0, 9)], 96, 2.4), 'graphite', C); l.put(lathe([(0, 8), (R_ - 34, 8), (R_ - 44, 15), (0, 17.5)], 96, 1.6), 'pale', C); l.put(ring(R_ - 92, R_ - 84, 13, 17.2, 96, .8), 'dark', C)
    l.put(lathe([(0, 16), (64, 16), (64, 20), (54, 23.5), (0, 23.5)], 56, 1.6), 'gun', C); l.put(ring(40, 47, 22, 25, 48, .7), 'brass', C); l.put(rbox(12, 5, 78, 1.6, 2), 'steel', C + [0, 24, 0])
    for k in range(3): a = k * 120 + 60; l.put(prism(octo(66, 116, 16), 5, 1.4, 2), 'graphite', C + at(178, a, 16), rotm(0, a, 0) @ rotm(-90, 0, 0)); [l.put(screw(4.6, 1.1, 10), 'steel', C + at(178 + q, a, 18.6), rotm(0, a, 0)) for q in (-44, 44)]
    for k in range(3): a = k * 120; l.put(prism([(-30, -9), (12, -9), (30, 9), (-12, 9)], 1.0, .25, 1), 'amber', C + at(210, a, 17.0), rotm(0, a, 0) @ rotm(-90, 0, 0))
    for k in range(6): a = k * 60 + 30; l.put(rbox(20, 8, R_ - 70, 2, 2), 'gun', C + at((R_ - 20) / 2, a, -11), rotm(0, a, 0))                     # ribs on the inside, where the robot sees them
    l.put(lathe([(0, -17), (46, -17), (50, -13), (50, -8), (0, -8)], 40, 1.4), 'steel', C); l.put(ring(R_ - 40, R_ - 30, -13, -8, 90, 1), 'rubber', C, wear=.2)
    for sx in (-1, 1): l.put(limb(150, [(0, 34), (150, 24)], [(0, 24), (150, 12)], osec, y=[(0, -2), (60, -12), (150, -14)], b0=6, b1=4, nz=6, seg=2, z0=14, ct=.3, cb=.3), 'graphite', [sx * 86, 0, 0]); l.put(lathe([(0, -17), (15, -17), (17, -14), (17, 14), (15, 17), (0, 17)], 24, 1.4, n=1), 'steel', [sx * 86, 0, 0], rotm(0, 0, 90))
    m.save()
if __name__ == '__main__': port()

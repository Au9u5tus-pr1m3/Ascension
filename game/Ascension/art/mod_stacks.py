"""
The Stacks: which pieces there are, and where each one stands. Everything here is in ship space (metres, bow -z, starboard +x).
Writes assets/models/ark/stacks.glb (the pieces) and stacks.json (the places). src/Ship/Stacks.cs builds the hollows from them.

    $BPY art/mod_stacks.py            pieces and places
    $BPY art/mod_stacks.py places     places only (quick)

Sets: main = seen from every hollow, p and s = the port and starboard canyon, stern = behind the aft corners, prow = inside the port prow,
fore = the open wells before the hull crossings at the bow: they face space, so they have no haze.
"""
from parts_stacks import *
import sys
SPINE, SIDE = 6.0, 19.95                                     # where the casings of the paths begin
place, links = [], []                                        # [piece, x, y, z, yaw, set]
def put(n, x, y, z, yaw=0.0, st='main'): place.append([n, round(x, 3), round(y, 3), round(z, 3), round(yaw % 360, 2), st])
g = np.random.default_rng(11)

# ---------------------------------------------------------------- the great towers, one line for each hull
GREAT = [(0, 8), (0, 28.5), (0, 48), (0, 69.5), (0, 90), (-26, 20.5), (-26, 48), (-26, 70), (-26, 91), (26, 14), (26, 48), (26, 69), (26, 90)]
KIND = dict(a='great_shaft_a', b='great_shaft_b', d='great_drum', s='great_step', c='great_cage')
UPW = {(0, 8): 'dasbd', (0, 28.5): 'sbcad', (0, 48): 'dcasb', (0, 69.5): 'bdacs', (0, 90): 'sabdb', (-26, 20.5): 'cadbs', (-26, 48): 'dbsac', (-26, 70): 'xxsbd', (-26, 91): 'xxadb', (26, 14): 'sbadc', (26, 48): 'dasbc', (26, 69): 'cdabs', (26, 90): 'dbsab'}
DNW = {(0, 8): 'bdcas', (0, 28.5): 'adbsc', (0, 48): 'sbdac', (0, 69.5): 'dabcs', (0, 90): 'bsdab', (-26, 20.5): 'dabsb', (-26, 48): 'bdcsa', (-26, 70): 'xxdab', (-26, 91): 'xxbsa', (26, 14): 'adbcs', (26, 48): 'sbdab', (26, 69): 'bcsda', (26, 90): 'adcbs'}
for k, (x, z) in enumerate(GREAT):
    for i, c in enumerate(UPW[x, z]): (put(KIND[c], x, HI + i * 8, z, 40 * k + 130 * i) if c != 'x' else None)
    for i, c in enumerate(DNW[x, z]): (put(KIND[c], x, LO - (i + 1) * 8, z, 40 * k + 70 + 130 * i) if c != 'x' else None)

# ---------------------------------------------------------------- the sides of the canyon at the height of the paths
def wall(side, x, yaw, zs, first=0):
    for i, z in enumerate(zs): put(f'casing_{(i + first) % 3}', x, 0, z, yaw, side)
FW, AF = [7.5, 18.5, 29.5, 40.5], [55.5, 66.5, 77.5, 88.5]
wall('p', -SPINE, -90, FW, 0); wall('p', -SPINE, -90, AF, 1); wall('p', -SIDE, 90, FW, 2); wall('p', -SIDE, 90, AF[:1], 0)
wall('s', SPINE, 90, FW, 1); wall('s', SPINE, 90, AF, 2); wall('s', SIDE, -90, FW, 0); wall('s', SIDE, -90, AF, 1)
for x, z in GREAT:
    for sd, sx in (('p', -1), ('s', 1)):
        if x and np.sign(x) != sx: continue
        if x == -26 and z > 60: continue                     # the closed hull lies here
        put('gate' if z == 48 else 'bulge', sx * SPINE if x == 0 else sx * SIDE, 0, z, (90 * sx) if x == 0 else -90 * sx, sd)
put('seed', -31, 1, 80.2, 0, 'p')
# the walls that close the canyon towards the bow and the stern
for sd, sx in (('p', -1), ('s', 1)):
    for x in (9.5, 16.5):
        for i in range(5): put(f'bulkhead_{(i + (x > 10)) % 2}', sx * x, 3.4 + 8 * i, 2.0, 0, sd); put(f'bulkhead_{(i + (x < 10)) % 2}', sx * x, -1.2 - 8 * (i + 1), 2.0, 0, sd)
for sx in (-1, 1):                                          # the wells before the forward crossings, open to the stars above and ahead
    # the flank's wall ends where the crossing passes through it (z -1.7 .. 2 belongs to the crossing's own collar); ahead lies the back of the prow, inboard the outside of the bow rooms
    put('bulkhead_0', sx * 20.0, -2.3, -5.2, -90 * sx, 'fore'); put('fore_side', sx * 20.0, 5.7, -3.3, -90 * sx, 'fore'); put('fore_side', sx * 20.0, -10.3, -3.3, -90 * sx, 'fore'); put('yard', sx * 13, -9.4, -3.4, 0 if sx > 0 else 180, 'fore'); put('cheek', sx * 4.45, -2.6, -4.85, 90 * sx, 'fore')
    for y in (-9.6, -1.6): put('fore_back', sx * 15.6, y, -8.25, 0, 'fore')
    for x in (9.5, 16.5): put(f'bulkhead_{int(x > 10)}', sx * x, 3.4, 1.95, 180, 'fore'); put(f'bulkhead_{int(x < 10)}', sx * x, -9.2, 1.95, 180, 'fore')
# towards the stern nothing closes them: the painted forest of stacks_back goes on

# ---------------------------------------------------------------- slimmer towers standing free in the canyon
MK = dict(a='mid_shaft', d='mid_drum', c='mid_cage', r='mid_racks', l='slim')
def mid(x, z, seq, y0=0.0, st='p', yaw=0):
    """seq runs from the bottom up; y0 is where the length marked with a capital begins."""
    k = next(i for i, c in enumerate(seq) if c.isupper())
    for i, c in enumerate(seq.lower()): put(MK[c], x, y0 + (i - k) * 8, z, yaw + 77 * i, st)
MID = [(-17.35, 6.4, 'adcadRadacd', -3.6, 'p', 20), (-17.3, 29.6, 'dacdaDcadac', -9.0, 'p', 0), (-17.6, 38.6, 'cadacRdaacd', -3.2, 'p', 60), (-8.3, 39.4, 'lllllLlllll', 0, 'p', 0),
       (-9.3, 60.8, 'acdadCadacd', -4.0, 'p', 40), (-16.6, 58.0, 'dcadaRdacad', -5.0, 'p', 10), (-10.2, 77.5, 'adacdDacdac', -8.5, 'p', 0), (-13.4, 67.3, 'lllllLlllll', 0, 'p', 0),
       (17.5, 41.4, 'cadcaRdadac', -3.4, 's', 30), (17.3, 22.6, 'dacdaDacdca', -10.0, 's', 0), (17.4, 5.8, 'acdadCadcad', -4.0, 's', 50), (8.5, 36.6, 'lllllLlllll', 0, 's', 0),
       (16.4, 58.8, 'dacadDcadac', -7.0, 's', 25), (9.4, 63.0, 'adcdaRadcda', -4.4, 's', 0), (16.9, 76.0, 'cadacCdacad', -4.0, 's', 0), (9.8, 80.6, 'dacdaDcadac', -9.0, 's', 0), (12.6, 71.0, 'lllllLlllll', 0, 's', 0)]
for t in MID: mid(*t)
# what carries the walks: a slim tower under each landing, a stouter one under the machine beside the steps, and a bundle of pipes over it
for sd, W_ in (('p', lambda x, z: (-13 + x, 2 + z)), ('s', lambda x, z: (13 - x, 46 - z))):
    x, z = W_(-2.5, 12.75); [put('slim', x, -4.7 - 8 * (i + 1), z, 40 * i, sd) for i in range(6)]
    x, z = W_(2.42, 16.21); [put(MK[c], x, -5.7 - 8 * (i + 1), z, 77 * i, sd) for i, c in enumerate('adcad')]; [put('slim', x, 9.3 + 8 * i, z, 40 * i, sd) for i in range(5)]

# ---------------------------------------------------------------- bridges from tower to tower, built to the length they need
def span(a, ra, b, rb, y, st='main'):
    a, b = np.asarray(a, float), np.asarray(b, float); d = b - a; D = np.linalg.norm(d); d /= D; p = a + d * ra; L = round(D - ra - rb, 2); n = next((k for k, (l, _) in enumerate(links) if abs(l - L) < .12), None)
    if n is None: n = len(links); links.append((L, 0))
    put(f'gantry_{n}', p[0], y, p[1], math.degrees(math.atan2(-d[1], d[0])), st)
RG, RM = 7.2, 2.6
for a, ra, b, rb, y, st in [((0, 28.5), RG, (-26, 20.5), RG, 12.6, 'main'), ((0, 28.5), RG, (-17.3, 29.6), RM, -7.4, 'p'), ((-17.6, 38.6), RM, (0, 48), RG, 9.4, 'p'), ((0, 8), RG, (-26, 20.5), RG, -13.2, 'main'), ((0, 48), RG, (-26, 48), RG, -17.6, 'main'), ((0, 48), RG, (-26, 48), RG, 20.6, 'main'), ((0, 8), RG, (-17.35, 6.4), RM, 10.8, 'p'),
                            ((-9.3, 60.8), RM, (-16.6, 58), RM, 5.4, 'p'), ((0, 69.5), RG, (-10.2, 77.5), RM, -9.6, 'p'), ((-16.6, 58), RM, (-26, 48), RG, -8.2, 'p'), ((0, 69.5), RG, (-26, 70), RG, 26.8, 'main'), ((0, 69.5), RG, (-26, 70), RG, -24.4, 'main'), ((-9.3, 60.8), RM, (0, 48), RG, 14.8, 'p'),
                            ((0, 8), RG, (26, 14), RG, 14.4, 'main'), ((0, 28.5), RG, (17.3, 22.6), RM, -7.8, 's'), ((17.5, 41.4), RM, (0, 48), RG, 8.8, 's'), ((0, 28.5), RG, (26, 14), RG, -15.6, 'main'), ((0, 48), RG, (26, 48), RG, 17.2, 'main'), ((0, 48), RG, (26, 48), RG, -14.4, 'main'), ((16.4, 58.8), RM, (9.4, 63), RM, 5.0, 's'), ((0, 69.5), RG, (26, 69), RG, 12.4, 'main'), ((0, 69.5), RG, (26, 69), RG, -19.0, 'main'), ((9.8, 80.6), RM, (26, 90), RG, -6.8, 's')]: span(a, ra, b, rb, y, st)

# ---------------------------------------------------------------- two pockets behind round windows
for i, (x, z) in enumerate([(-21.5, 112), (-9, 120), (-32, 126), (6, 113), (21.5, 116), (33, 124), (14, 131), (-20, 136)]): seq = ['adbas', 'sbdab', 'bcdas', 'dabsb'][i % 4]; [put(KIND[c], x, -20 + j * 8 - 3 * (i % 3), z, 50 * i + 130 * j, 'stern') for j, c in enumerate(seq)]
for i, (x, z) in enumerate([(-28.4, -12.6), (-23.1, -16.4), (-28.2, -21.8), (-24.2, -23.0)]): [put(MK[c], x, -14 + j * 8 - 2 * i, z, 40 * i + 77 * j, 'prow') for j, c in enumerate(['dar', 'cda', 'dac', 'adc'][i])]          # no higher: their heads would stand over the wall of the open well, against the stars

for x, yw in ((-6.0, -90), (-19.95, 90)): put('casing_2', x, 0, 103.6, yw, 'stern')          # the reactor's outside and what lies across from it, behind the aft crossing

if __name__ == '__main__':
    d = os.path.join(OUT, 'ark'); os.makedirs(d, exist_ok=True); json.dump(dict(pieces=place, lengths=[l for l, _ in links]), open(os.path.join(d, 'stacks.json'), 'w')); print(f'{len(place)} pieces set out, {len(links)} bridges')
    if 'places' not in sys.argv[1:]:
        m = Kit('stacks', 7)
        for q in (0, 1):
            great(m, q); medium(m, q); bulge(m, 'bulge', q); bulge(m, 'gate', q, 6.6, True); [casing(m, f'casing_{k}', q, k, 11.0) for k in range(3)]; [bulkhead(m, f'bulkhead_{k}', q) for k in range(2)]; bulkhead(m, 'fore_side', q, 10.7); bulkhead(m, 'fore_back', q, 9.4); bulkhead(m, 'cheek', q, 6.2); yard(m, 'yard', q); seed_hull(m, 'seed', q); [gantry(m, f'gantry_{n}', l, q) for n, (l, _) in enumerate(links)]
        m.write(rays=20)

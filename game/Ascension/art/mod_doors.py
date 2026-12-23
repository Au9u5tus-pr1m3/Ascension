"""
The ship's door, one model for every opening between two stops (src/Ship/Door.cs puts it together).
Two leaves meet in a zigzag seam with a thin line of light on either side of it, after the door in concepts/cabin/noahs_room.png.

The door stands in the plane z = 0, middle of the opening at x = 0, floor at y = 0. Parts, each shown or left out by the game:
    mv_leaf_l, mv_leaf_r   the leaves; they slide out along x by TRAVEL (Door.cs has the same number)
    mv_pins                six locking pins in the left leaf; they draw back by PIN before the leaves part
    line_l, line_r         the lines along the seam (ride on the leaves); line_frame is the bar over the door and the one beside it
    sill                   the threshold with its track
    frame                  the heavy frame on the +z face; the game turns a copy round for the other face
    wall                   the bulkhead round it on the +z face, out to the edges of a stop
    node                   a flat lining for a face that already has a frame of its own: behind the arch of a junction, or the pod's doorway
Room it needs, from the middle of the opening: leaves 1.70 to each side when open, frame 1.03 to each side and 2.52 high, 0.30 deep (0.36 over the door).
"""
from parts_bow import *
from parts_bow import _head, _scr
TRAVEL, PIN = .892, .075
ARCH = [(-.80, 0), (-.80, 1.715), (-.505, 2.185), (.505, 2.185), (.80, 1.715), (.80, 0)]          # outline of the leaves together
OPEN = [(-.765, 0), (-.765, 1.70), (-.488, 2.138), (.488, 2.138), (.765, 1.70), (.765, 0)]        # what stays free when they are open
SEAM = [(.125, 0), (.125, .640), (-.125, .900), (-.125, 1.300), (.125, 1.560), (.125, 2.185)]     # from the floor up
PINS = (.330, 1.100, 1.870)
seam_x = lambda y: float(np.interp(y, [p[1] for p in SEAM], [p[0] for p in SEAM]))

# ---------------------------------------------------------------- outlines
def away(P, d):
    """An open outline moved sideways by d, corners kept sharp. Positive d is to the left of the way it runs."""
    P = np.asarray(P, float); n = len(P); D = np.diff(P, axis=0); D = D / np.linalg.norm(D, axis=1, keepdims=True); N = np.stack([-D[:, 1], D[:, 0]], 1); out = []
    for i in range(n): m = N[max(i - 1, 0)] + N[min(i, n - 2)]; out.append(P[i] + m / (m @ m) * 2 * d)
    return np.array(out)
def inset(P, d):
    """A closed outline shrunk by d, or by its own amount per side."""
    P = np.asarray(P, float); n = len(P); ar = .5 * np.sum(P[:, 0] * np.roll(P[:, 1], -1) - np.roll(P[:, 0], -1) * P[:, 1]); d = np.full(n, d) if np.isscalar(d) else np.asarray(d, float); D = np.roll(P, -1, 0) - P; D = D / np.linalg.norm(D, axis=1, keepdims=True); N = np.stack([-D[:, 1], D[:, 0]], 1) * (1 if ar > 0 else -1); out = []
    for i in range(n):
        a, b = P[i - 1] + N[i - 1] * d[i - 1], P[i] + N[i] * d[i]; u, v = D[i - 1], D[i]; k = u[0] * v[1] - u[1] * v[0]
        out.append(a if abs(k) < 1e-6 else a + u * (((b - a)[0] * v[1] - (b - a)[1] * v[0]) / k))
    return np.array(out)
def ribbon(P, w, uv0=0.):
    """A flat strip along a polyline in x,y, facing +z. Its uv runs in metres along the line."""
    P, _ = fillet(P, .012, 2); L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]) + uv0; A, B = away(P, w / 2), away(P, -w / 2); k = len(P); V = np.vstack([np.column_stack([A, np.zeros(k)]), np.column_stack([B, np.zeros(k)])]); T = [q for i in range(k - 1) for q in ((i + k, i + k + 1, i + 1), (i + k, i + 1, i))]
    return Piece(V, T, [(0, 0, 1)] * (2 * k), None, np.column_stack([np.concatenate([L, L]), np.repeat([1., 0.], k)]))
def moulding(P, prof, r=.022, n=3):
    """A frame round an opening. P is its open outline, up the left side and down the right; prof lists (outwards, z) from the inside round to the back. Short steps are bevels and carry the wear."""
    q, W = [np.array(prof[0], float)], [0.]
    for a, b in zip(np.array(prof, float)[:-1], np.array(prof, float)[1:]):
        l = np.linalg.norm(b - a)
        if l < .016: W[-1] = 1.; q.append(b); W.append(1.); continue
        d = (b - a) / l * min(.004, l * .2); q += [a + d, b - d, b]; W += [0., 0., 0.]
    P, _ = fillet(P, r, n); prof = q; m, k = len(prof), len(P); V = np.vstack([np.column_stack([away(P, o), np.full(k, z)]) for o, z in prof]); T = []
    for i in range(m - 1):
        for j in range(k - 1): a, b, c, d = i * k + j, i * k + j + 1, (i + 1) * k + j + 1, (i + 1) * k + j; T += [(a, b, c), (a, c, d)]
    return Piece(V, T, None, np.repeat(W, k))
def border(O, I, t, b):
    """A flat picture frame between two outlines that match point for point (anticlockwise), with worn edges. Faces +z."""
    O, I = np.asarray(O, float), np.asarray(I, float); k = len(O); rings = [(O, 0), (O, t - b), (inset(O, b), t), (inset(O, b * 2), t), (inset(I, -b * 2), t), (inset(I, -b), t), (I, t - b), (I, 0)]; V = np.vstack([np.column_stack([p, np.full(k, z)]) for p, z in rings]); T = []
    for i in range(7):
        for j in range(k): q = (j + 1) % k; a, c, d, e = i * k + j, i * k + q, (i + 1) * k + q, (i + 1) * k + j; T += [(a, c, d), (a, d, e)]
    return Piece(V, T, None, np.repeat([0, 1., 1., 0, 0, 1., 1., 0], k))
def leafpoly(s):
    """Outline of one leaf, anticlockwise. s is -1 for the left, 1 for the right."""
    return [(-.80, 0)] + SEAM + [(-.505, 2.185), (-.80, 1.715)] if s < 0 else [(.80, 0), (.80, 1.715), (.505, 2.185)] + SEAM[::-1]

# ---------------------------------------------------------------- the leaves
def leaf(m, s):
    name = 'mv_leaf_' + 'lr'[s > 0]; m.part(name, (0, 0, 0)); P = leafpoly(s); n = len(P); m.add(prism(P, .066, .009, 3), 'graphite'); run = SEAM if s < 0 else SEAM[::-1]
    side = np.full(n, .034); side[1:6 if s < 0 else 1] = .074         # sides of the outline: along the seam a channel stays free for its strip of steel and its line
    if s > 0: side[3:8] = .074
    side[0 if s < 0 else n - 1] = .030; field = inset(P, side); inner = inset(field, .046)
    for f in (1, -1):
        put = lambda q, f=f: [(x * f, y) for x, y in (q if f > 0 else q[::-1])]; g = F(m, (0, 0, 0), rot=(0, 0 if f > 0 else 180, 0), part=name)
        # the armour: an outer border, a shadow gap, and a slightly prouder field inside it
        g.add(border(put(field), put(inset(field, .040)), .011, .0035), 'graphite', (0, 0, .033)); g.add(prism(put(inner), .017, .005, 3), 'graphite', (0, 0, .0415)); z = .050
        # polished edge along the seam, and the dark channel the light lies in
        g.add(rail([(x * f, min(max(y, .012), 2.172), .0375) for x, y in away(run, .0105)], .019, .013, .0032, 0), 'steel'); g.add(ribbon([(x * f, min(max(y, .02), 2.165)) for x, y in away(run, .046)], .036), 'dark', (0, 0, .0345))
        # screws along the border
        B = inset(field, .020); L = np.linalg.norm(np.roll(B, -1, 0) - B, axis=1)
        for i in range(n):
            k = max(1, int(round(L[i] / .34)))
            for j in range(k): c = B[i] + (B[(i + 1) % n] - B[i]) * (j + .5) / k; g.add(_head(.0085), 'steel', (c[0] * f, c[1], .0438), R=LZ, wear=.5)
        x0, x1 = (-.700, .000) if s < 0 else (.255, .700); g.add(plate(x1 - x0, .165, .006, .018, .0025), 'steel', ((x0 + x1) / 2 * f, .165, z + .002)); [g.add(_head(.0075), 'gun', ((x0 + (x1 - x0) * a) * f, .165 + b, z + .005), R=LZ) for a in (.05, .5, .95) for b in (-.062, .062)]
        # hazard chevrons, old paint: high on the wide leaf, low beside the seam on both
        for cx, cy, k, h in ((-.36, 1.905, 4, .135), (-.205, .425, 4, .110)) if s < 0 else ((.455, .425, 3, .110),):
            for i in range(k): g.add(stripe(.040, h, f), 'amber', ((cx + (i - (k - 1) / 2) * .078) * f, cy, z + .0012))
        if s < 0:                                                      # a ribbed field on the broad leaf
            q = g.sub((-.43 * f, 1.10, z)); q.add(plate(.36, .62, .008, .060, .003), 'dark', (0, 0, .001)); [q.add(rbox(.270, .018, .012, .005), 'gun', (0, y, .008)) for y in np.linspace(-.225, .225, 9)]; [q.add(_head(.0080), 'steel', (x, y, .005), R=LZ) for x in (-.155, .155) for y in (-.235, .235)]
        else:                                                          # and a grip on the narrow one, for hands that no longer exist
            q = g.sub((.480 * f, 1.10, z)); q.add(border(octo(.120, .420, .040), octo(.078, .372, .028), .016, .005), 'gun', (0, 0, -.001)); q.add(plate(.084, .378, .002, .030, .0005, 1), 'black', (0, 0, .0010)); q.add(tube([(0, -.150, .002), (0, -.150, .019), (0, .150, .019), (0, .150, .002)], .0095, 12, .022), 'chrome_in'); [q.add(_head(.0065), 'steel', (0, y, .015), R=LZ) for y in (-.198, .198)]
            q = g.sub((.455 * f, 1.720, z)); q.add(plate(.250, .150, .008, .030, .003), 'dark', (0, 0, .001)); [q.add(rbox(.170, .011, .010, .004), 'gun', (0, y, .007)) for y in np.linspace(-.042, .042, 4)]
        # what the pins run in: a housing on the left leaf, a socket on the right
        for y in PINS:
            w = .118 if s < 0 else .076; h = g.sub(((seam_x(y) + (-.105 if s < 0 else .084)) * f, y, .0445)); h.add(plate(w, .074, .034, .014, .006, 3), 'gun', (0, 0, .013)); [h.add(_head(.0068), 'steel', (a, b, .030), R=LZ) for a in (-w * .36, w * .36) for b in (-.025, .025)]
            h.add(lathe([(.0150, -.004), (.0215, -.004), (.0235, 0), (.0215, .005), (.0150, .005)], 22, .0010), 'brass', ((w / 2 + .001) * f * -s, 0, .014), R=LX)
    m.body()
def pins(m):
    m.part('mv_pins', (0, 0, 0), parent='mv_leaf_l')
    for f in (1, -1):
        g = F(m, (0, 0, 0), rot=(0, 0 if f > 0 else 180, 0), part='mv_pins'); [g.add(lathe([(0, -.060), (.0115, -.060), (.0128, -.057), (.0128, .057), (.0100, .063), (0, .063)], 18, .0008), 'chrome_in', ((seam_x(y) - .004) * f, y, .0585), R=look((f, 0, 0))) for y in PINS]
    m.body()
def lines(m):
    for s in (-1, 1):
        nm = 'line_' + 'lr'[s > 0]; m.part(nm, (0, 0, 0), parent='mv_leaf_' + 'lr'[s > 0]); C = away(SEAM, .046 * -s); C[0, 1], C[-1, 1] = .050, 2.120
        for f in (1, -1): F(m, (0, 0, 0), rot=(0, 0 if f > 0 else 180, 0), part=nm).add(ribbon([(x * f, y) for x, y in C], .0066), 'glow_door', (0, 0, .0362)); F(m, (0, 0, 0), rot=(0, 0 if f > 0 else 180, 0), part=nm).add(ribbon([(x * f, y) for x, y in C], .110), 'glow_door_halo', (0, 0, .0455))
    m.body()

# ---------------------------------------------------------------- the frame on one face
def frame(m):
    m.part('frame', (0, 0, 0)); f = F(m, (0, 0, 0), part='frame')
    # lining of the opening, a brush seal behind it, a splayed reveal, and the broad face with a groove run round it
    f.add(moulding(OPEN, [(.034, .086), (.006, .086), (.000, .092), (.000, .112), (.006, .118), (.034, .118)]), 'steel'); f.add(moulding(OPEN, [(.040, .0325), (.012, .0325), (.012, .090)], .02), 'rubber')
    f.add(moulding(OPEN, [(.022, .100), (.022, .128), (.030, .137), (.098, .216), (.108, .222), (.150, .222), (.156, .216), (.156, .205), (.176, .205), (.176, .216), (.182, .222), (.252, .222), (.264, .210), (.264, .060)], .03, 4), 'graphite')
    f.add(moulding(OPEN, [(.0465, .1500), (.0440, .1560), (.0590, .1735), (.0650, .1715)], .03, 4), 'gun')
    for s in (-1, 1):
        # the guide rods: turned steel held by clamps, as heavy as the leaves they carry
        x = s * .987; f.add(plate(.074, 1.50, .010, .014, .003), 'dark', (x, .900, .2225)); f.add(tube([(x, .155, .258), (x, 1.645, .258)], .0165, 18, 0), 'steel')
        for y, u in ((.155, 1), (1.645, -1)): f.add(lathe([(0, 0), (.026, 0), (.030, .005), (.030, .040), (.024, .048), (.0165, .052)], 22, .002), 'brass', (x, y, .258), R=look((0, u, 0)))
        for y in (.420, .800, 1.180, 1.500):
            if s > 0 and 1.0 < y < 1.45: continue
            f.add(prism(octo(.088, .060, .014), .046, .006, 3), 'gun', (x, y, .250)); f.add(prism([(-.032, -.021), (.032, -.021), (.032, .012), (.018, .024), (-.018, .024), (-.032, .012)], .046, .004), 'graphite', (x, y, .270), R=rotm(90, 0, 0)); [f.add(_head(.0085), 'steel', (x + d, y, .2735), R=LZ) for d in (-.033, .033)]
        # foot, knee plate and the big screws that hold the frame to the hull
        f.add(prism([(-.128, 0), (.128, 0), (.128, .105), (.098, .140), (-.098, .140), (-.128, .105)], .062, .009, 3), 'graphite', (s * .900, .0, .222)); [f.add(_head(.0125), 'steel', (s * .900 + d, .066, .253), R=LZ) for d in (-.086, .086)]; f.add(rbox(.110, .010, .004, .002, 1), 'amber', (s * .900, .116, .2535))
        K = away(OPEN, .143); a, b = K[1 if s < 0 else 4], K[2 if s < 0 else 3]; c = (a + b) / 2; an = math.degrees(math.atan2(b[1] - a[1], b[0] - a[0])) + (0 if s < 0 else 180); k = f.sub((c[0], c[1], .222), rot=(0, 0, an)); k.add(plate(.330, .088, .020, .022, .006, 3), 'gun', (0, 0, .008)); [k.add(_head(.0120), 'steel', (d, 0, .0175), R=LZ) for d in (-.120, .120)]; k.add(plate(.130, .044, .008, .010, .002), 'pale', (0, 0, .020))
    # over the door: the drive, with its bar of light underneath and a small eye that sees him coming
    h = f.sub((0, 2.366, .222)); z = .110; h.add(prism([(-.440, -.142), (.440, -.142), (.560, .030), (.560, .110), (.520, .150), (-.520, .150), (-.560, .110), (-.560, .030)], .170, .014, 3), 'graphite', (0, 0, .025))
    h.add(prism([(-.330, -.092), (.330, -.092), (.395, -.004), (.395, .084), (.365, .112), (-.365, .112), (-.395, .084), (-.395, -.004)], .012, .004), 'gun', (0, 0, z + .003)); [h.add(_head(.0120), 'steel', (s * .475, y, z), R=LZ) for s in (-1, 1) for y in (.018, .098)]
    for s in (-1, 1): h.panel(.200, .120, (s * .255, .036, z + .008), mat='graphite', t=.009, c=.024, br=.0065); v = h.sub((s * .255, .036, z + .017)); [v.add(rbox(.130, .010, .008, .003), 'dark', (0, y, .001)) for y in (-.027, -.009, .009, .027)]
    h.add(lathe([(.030, 0), (.056, 0), (.060, .005), (.060, .016), (.054, .024), (.040, .024), (.034, .014), (.030, .006)], 40, .002), 'steel', (0, .036, z + .008), R=LZ); h.add(lathe([(.0335, .0), (.0335, .008), (0, .008)], 32, 0), 'black', (0, .036, z + .008), R=LZ); h.add(lens(.0335, .34), 'glass_warm', (0, .036, z + .020), R=LZ); [h.add(_head(.0050), 'gun', (math.cos(a) * .050, .036 + math.sin(a) * .050, z + .031), R=LZ) for a in np.radians([45, 135, 225, 315])]
    h.add(rail([(-.300, -.1135, z + .010), (.300, -.1135, z + .010)], .030, .026, .006, 0), 'gun')
    for s in (-1, 1): h.add(tube([(s * .57, .07, -.02), (s * .66, .07, .030), (s * .70, .02, .030), (s * .86, -.235, .030), (s * .86, -.235, -.01)], .0125, 12, .05), 'copper' if s > 0 else 'brass')
    # beside it: a plate with a bar that shows the state of the door
    c = f.sub((.987, 1.240, .259)); c.add(plate(.094, .330, .064, .020, .008, 3), 'gun', (0, 0, -.002)); c.add(plate(.066, .288, .008, .014, .003), 'dark', (0, 0, .031)); [c.add(_head(.0058), 'steel', (a, b, .0295), R=LZ) for a in (-.036, .036) for b in (-.142, .142)]; c.add(plate(.022, .176, .006, .006, .002), 'black', (0, .034, .0345)); [c.add(rbox(.018, .015, .009, .003), 'pale' if i == 0 else 'graphite', (a, -.095, .036)) for i, a in enumerate((-.015, .015))]
    m.part('line_frame', (0, 0, 0)); q = F(m, (0, 0, 0), part='line_frame'); q.add(ribbon([(-.285, 0), (0, 0), (.285, 0)], .0120, 2.2), 'glow_door', (0, 2.2385, .342), R=rotm(90, 0, 0)); q.add(ribbon([(-.285, 0), (0, 0), (.285, 0)], .0070, 2.2), 'glow_door', (0, 2.2535, .3578)); q.add(ribbon([(0, -.080), (0, 0), (0, .080)], .0095, 1.0), 'glow_door', (.987, 1.274, .2972)); q.add(disc(.012, 20), 'glow_door', (0, 2.402, .3490), R=LZ)
    m.body()
def sill(m):
    """The threshold: a steel plate with the track let into it. Flat enough that nobody trips over it."""
    m.part('sill', (0, 0, 0)); f = F(m, (0, 0, 0), part='sill')
    for s in (-1, 1): f.add(rbox(1.60, .030, .148, .004), 'steel', (0, -.0095, s * .0905)); f.add(rbox(1.42, .003, .052, .001, 1), 'deck_rib', (0, .0058, s * .108)); [f.add(rbox(.090, .0022, .016, .0008, 1), 'amber', (x, .0060, s * .048)) for x in (-.55, -.18, .18, .55)]; [f.add(_head(.0085), 'gun', (x, .0050, s * .150)) for x in (-.71, -.36, 0, .36, .71)]
    f.add(rbox(1.60, .010, .034, .001, 1), 'black', (0, -.016, 0)); [f.add(rail([(-.80, .0010, s * .0145), (.80, .0010, s * .0145)], .005, .010, .001, 0), 'brass') for s in (-1, 1)]; m.body()

# ---------------------------------------------------------------- the bulkhead round it
def wall(m, X0=5.52, Y0=-2.52, Y1=5.0):
    """The wall between two stops, seen from one: heavy ribs, covers, capped ports, and a rise of cable."""
    m.part('wall', (0, 0, 0)); f = F(m, (0, 0, 0), part='wall'); g = m.rng; z = .096; f.add(holeplate(X0, Y0, Y1, away(OPEN, .17)), 'dark', (0, 0, z)); f.add(rbox(2 * X0, .16, .05, .01, 1), 'graphite', (0, -.115, z + .010))
    # a collar round the opening, then ribs standing off the wall like the frames of a hull
    O = [(-1.13, -.06), (-1.13, 1.86), (-.70, 2.58), (.70, 2.58), (1.13, 1.86), (1.13, -.06)]; f.add(moulding(O, [(-.115, 0), (-.115, .040), (-.107, .048), (.060, .048), (.070, .038), (.070, 0)], .17, 7), 'graphite', (0, 0, z)); [f.add(_head(.0125), 'steel', (s * 1.155, y, z + .048), R=LZ) for s in (-1, 1) for y in np.arange(.22, 1.8, .30)]
    for s in (-1, 1):
        for i, x in enumerate((1.62, 2.52, 3.42, 4.32, 5.22)):
            f.add(rbox(.050, Y1 - Y0, .110, .012), 'graphite', (s * x, (Y0 + Y1) / 2, z + .050)); f.add(rbox(.130, Y1 - Y0, .022, .006), 'graphite' if i % 2 else 'dark', (s * x, (Y0 + Y1) / 2, z + .108)); [f.add(_head(.0120), 'steel', (s * x + d, y, z + .119), R=LZ, wear=.5) for y in np.arange(Y0 + .3, Y1, .42) for d in (-.045, .045) if i < 3]
        for y in (-1.25, 1.06, 2.76, 3.90): f.add(rbox(X0 - 1.20, .046, .075, .010), 'graphite', (s * (X0 + 1.20) / 2, y, z + .034)); f.add(rbox(X0 - 1.20, .100, .016, .005), 'dark', (s * (X0 + 1.20) / 2, y, z + .074))
        # covers in the bays nearest the door
        for (xa, xb), rows in (((1.24, 1.58), ((.10, 1.00), (1.14, 1.72), (1.80, 2.68))), ((1.70, 2.44), ((.06, 1.00), (1.12, 1.90), (1.98, 2.70))), ((2.60, 3.34), ((.06, 1.00), (1.12, 2.70)))):
            for j, (ya, yb) in enumerate(rows): f.panel((xb - xa) * .94, (yb - ya) * .95, (s * (xa + xb) / 2, (ya + yb) / 2, z), mat=g.choice(['graphite', 'dark', 'pale'], p=[.6, .2, .2]), t=.018, c=.045, inset=.035 if j % 2 == 0 else 0, amber=.3 if g.random() < .3 else 0)
        # capped ports above, where another duct could go through one day
        for x, y, r in ((.42, 3.16, .150), (1.18, 3.32, .100), (2.05, 3.32, .130), (2.95, 3.32, .090), (.55, 4.35, .19), (1.95, 4.40, .15)): f.add(lathe([(0, 0), (r * 1.42, 0), (r * 1.42, .026), (r * 1.34, .034), (r * 1.10, .036), (r * 1.06, .058), (r * .80, .078), (r * .26, .090), (r * .24, .104), (0, .104)], 36, .004), 'gun', (s * x, y, z), R=LZ); [f.add(_head(.0110), 'steel', (s * x + math.cos(a) * r * 1.25, y + math.sin(a) * r * 1.25, z + .034), R=LZ) for a in np.linspace(0, tau, 8, endpoint=False)]
        if s > 0:
            for i, mt in enumerate(('rubber', 'copper', 'rubber', 'brass', 'rubber')): x = 1.32 + i * .044; f.add(tube([(x, 2.90, z + .02), (x, 2.84, z + .050), (x, .16, z + .050), (x, .08, z + .02)], .0130, 9, .03), mt)
            [f.add(prism(octo(.260, .046, .010), .044, .006), 'gun', (1.408, y, z + .050)) for y in (.40, .92, 1.44, 1.96, 2.48)]
    m.body()
def holeplate(X0, Y0, Y1, H):
    """A flat wall with the doorway left open; the doorway stands on y = 0 and the wall goes on below."""
    H = [tuple(p) for p in H]; V = [(-X0, Y0), (X0, Y0), (X0, 0), (H[5][0], 0), H[4], H[3], (H[3][0], Y1), (X0, Y1), (H[2][0], Y1), H[2], H[1], (H[0][0], 0), (-X0, 0), (-X0, Y1), (X0, H[4][1]), (-X0, H[1][1])]; T = []
    for q in [(0, 1, 2, 12), (3, 2, 14, 4), (4, 14, 7, 6), (4, 6, 5), (9, 5, 6, 8), (11, 10, 15, 12), (10, 9, 8), (10, 8, 13, 15)]:
        P = np.array([V[i] for i in q]); q = q if np.sum(P[:, 0] * np.roll(P[:, 1], -1) - np.roll(P[:, 0], -1) * P[:, 1]) > 0 else q[::-1]; T += [(q[0], q[i], q[i + 1]) for i in range(1, len(q) - 1)]
    return Piece([(x, y, 0) for x, y in V], T, [(0, 0, 1)] * len(V))
def nodeside(m):
    """Behind a junction's arch: a slot for the leaves and the flat casings they slide into."""
    m.part('node', (0, 0, 0)); f = F(m, (0, 0, 0), part='node'); f.add(moulding(OPEN, [(.040, .0325), (.012, .0325), (.012, .090)], .02), 'rubber'); f.add(moulding(OPEN, [(.034, .083), (.000, .083), (.000, .094), (.034, .094)]), 'steel'); f.add(moulding(OPEN, [(.028, .0935), (.400, .0935)], .24, 8), 'dark')
    for s in (-1, 1): Q = [(-.42, -.05), (.42, -.05), (.42, 1.90), (.20, 2.26), (-.42, 2.26)]; f.add(prism([(x * s, y) for x, y in (Q if s > 0 else Q[::-1])], .018, .005), 'graphite', (s * 1.30, 0, .094)); [f.add(rbox(.050, 2.10, .018, .005), 'gun', (s * (1.30 + d), 1.03, .106)) for d in (-.18, .14)]
    f.add(rbox(1.9, .40, .018, .005), 'dark', (0, 2.42, .092)); m.body()

if __name__ == '__main__':
    m = Mod('door', 0, 77); leaf(m, -1); leaf(m, 1); pins(m); lines(m); frame(m); sill(m); wall(m); nodeside(m); m.mark('wash', (0, 2.205, .335), (-90, 0, 0)); m.save()

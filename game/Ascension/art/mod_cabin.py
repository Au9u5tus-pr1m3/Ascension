"""
Noah's room, after concepts/cabin/noahs_room.png: a penthouse at the edge of space.
He comes in facing the view. The books run along his left, three great leaning windows cross the room from near left to far right,
the wash room door and the bed in its niche stand on his right. Surfaces named kind.name get their shaders from src/Ship/Modules/Cabin.cs.

Two frames of reference:
  module     x to starboard, z to the stern; the passage door is at (-1.7, 0, 7)
  window     W(a, y, s): a along the window wall (0 at the far right corner, negative to the left), s into the room
Run: bl.sh mod_cabin.py [quick]      quick bakes hardly any light
"""
from parts_cabin import *
import sys
QUICK = 'quick' in sys.argv
L = 14; m = Room('cabin', L, 95); g = m.rng
AL = math.radians(35); AW = np.array([-11.4, 0, 3.6]); E1 = np.array([-math.sin(AL), 0, -math.cos(AL)]); NI = np.array([math.cos(AL), 0, -math.sin(AL)]); RW = np.column_stack([E1, Y, NI]); PITCH = 2.75; POST = [-.17 - PITCH * i for i in range(4)]
W = lambda a, y=0, s=0: AW + RW @ np.array([a, y, s], float)
def addw(piece, mat, a=0, y=0, s=0, R=None, **k): return m.add(piece, mat, W(a, y, s), R=RW if R is None else RW @ R, **k)
RS = np.column_stack([NI, Y, np.cross(NI, Y)])                                   # silhouettes drawn in (s, y), pushed out along the wall
def sil(poly, wide, mat, a, b=.010, seg=2, fine=.16, **k): return m.add(gprism(np.array(poly, float), wide, b, .38, cap=.38), mat, W(a), R=RS, **k)
XE, ZR = -1.80, 1.80                                                              # entry wall, bed wall
LEAN = math.radians(21); cL, sL = math.cos(LEAN), math.sin(LEAN); GY, GS, GH, GW = .56, -.36, 3.04, 2.30    # the glass: foot (y, s), height along the slope, width
RG = np.column_stack([[1, 0, 0], [0, cL, sL], [0, -sL, cL]]); gl = lambda a, u, n=0: np.array([a, GY + cL * u - sL * n, GS + sL * u + cL * n])      # a, up the slope, into the room -> window frame
FAB0, FAB1, FLAT, BEAM_S, LOW = np.array([1.08, 3.56]), np.array([1.93, 4.06]), 4.12, 4.35, 3.42

# ---------------------------------------------------------------- the window wall
def windows():
    OW = sub(oct_soft(GW, GH, (.09, .09, .17, .17), .085), .34); mid = [(POST[i] + POST[i + 1]) / 2 for i in range(3)]; put = lambda a: W(*gl(a, GH / 2)); R = RW @ RG
    for i, a in enumerate(mid):
        o = put(a); m.add(holed([(-PITCH / 2, -GH / 2 - .10), (PITCH / 2, -GH / 2 - .10), (PITCH / 2, GH / 2 + .30), (-PITCH / 2, GH / 2 + .30)], OW + outw(OW) * .10, .06, .004, 88), 'graphite.frame', o + R @ [0, 0, .04], R=R)
        P = lambda pr, mat, b=.008, n=2, **k: m.add(framed(OW, pr, b, n), mat, o, R=R, **k)
        P([(-.012, -.030), (.022, -.030), (.022, .016), (.004, .022), (-.012, .012)], 'rubber', .005); P([(-.004, .010), (.060, .010), (.060, .062), (.030, .070), (-.004, .044)], 'steel.frame', .007); P([(.036, .050), (.112, .050), (.112, .132), (.064, .138), (.036, .108)], 'graphite.frame', .008)
        P([(.086, .10), (.196, .10), (.196, .232), (.150, .240), (.086, .176)], 'steel.frame', .010); P([(.128, .160), (.150, .160), (.150, .226), (.128, .206)], 'copper', .003, 1)
        # outside the pane: the hull's own thickness, stepped, and the far edge
        P([(-.008, -.135), (.060, -.135), (.060, -.028), (-.008, -.028)], 'graphite.frame', .006); P([(.052, -.26), (.070, -.26), (.070, -.12), (.052, -.12)], 'dark', .003); P([(-.004, -.40), (.075, -.40), (.075, -.245), (-.004, -.245)], 'graphite.frame', .008); P([(.02, -.56), (.13, -.56), (.13, -.39), (.02, -.39)], 'steel.frame', .008); P([(.075, -.80), (.20, -.80), (.20, -.54), (.075, -.54)], 'hull', .010)
        m.add(holed([(-PITCH / 2, -GH / 2 - .6), (PITCH / 2, -GH / 2 - .6), (PITCH / 2, GH / 2 + .6), (-PITCH / 2, GH / 2 + .6)], OW + outw(OW) * .17, .06, .004, 120, back=True), 'hull', o + R @ [0, 0, -.80], R=R)
        old = m.cur; m.part(f'glass_{i + 1}', o, euler(R)); m.add(disc(OW * .999, 0), 'glass', o, R=R); m.cur = old; m.pane(o + R @ [0, 0, -.02], R @ [GW / 2, 0, 0], R @ [0, GH / 2, 0], R @ [0, 0, 1], 6, 7)
        for u in np.linspace(-.40, .40, 5): m.bolts([o + R @ [s * (GW / 2 + .172), u * GH, .236] for s in (-1, 1)], R @ [0, 0, 1], .013, .008, 'brass')
        # the shutters run outside the glass and rest above it, out of sight
        for k in range(19): c = gl(a, GH + .055 + k * .012, -.188); m.part(f'mv_blind_{i + 1}_{k + 1:02d}', W(*c), euler(R)); m.add(prism([(-.086, -.004), (.080, -.004), (.086, .006), (-.080, .006)], GW + .05, .003, 1), 'graphite.slat', W(*c), R=R @ np.column_stack([Y, Z, X])); m.part('by_window')
        # the ledge: one deep step of metal under the glass, with grilles let into it
        ab = a; sil([(.02, .515), (-.40, .535), (-.40, .40), (.02, .40)], PITCH - .006, 'steel.ledge', ab, .012, fine=.12); sil([(.035, .505), (.035, .452), (-.02, .440), (-.02, .505)], PITCH - .010, 'graphite.beam', ab, .008)
        for s in (-1, 1): R2 = RW @ facing(Y, up=(0, 0, -1)); m.vent(.52, .085, W(ab + s * .60, .531, -.20), R=R2, n=11, mat='dark', frame='graphite.beam')
        addw(plate(.30, .10, .012, .03, .004), 'graphite.beam', ab, .534, -.20, R=facing(Y, up=(0, 0, -1)))
    # the cabinets below, a run of covers with a proud kick board and one long line of copper
    x = POST[3] - .25
    while x < -.02:
        w = min(g.uniform(.72, 1.12), -.0 - x); w = -x if -x - w < .4 else w; c = x + w / 2; sil([(.0, .085), (.0, .452), (-.30, .452), (-.30, .085)], w - .008, 'graphite.beam', c, .010); F = Face(m, W(c, .27, .001), NI); F.add(plate(w - .10, .30, .012, .018, .005), 'graphite.panel', 0, 0, .004)
        [F.bolts([(sx * (w / 2 - .085), sy * .115, .011) for sx in (-1, 1) for sy in (-1, 1)], .009, .006)]
        k = g.random()
        if k < .34: F.add(framed(oct_soft(.34, .12, .025, .006), [(-.004, 0), (.016, 0), (.016, .016), (-.004, .010)], .004), 'brass.dull', 0, .02, .008); F.add(prism(octo(.33, .11, .022), .004, .001, 1), 'black.mesh', 0, .02, .010)
        elif k < .6: F.add(rbox(.012, .24, .004, .001, 1), 'dark', g.uniform(-.2, .2), 0, .010)
        sil([(.028, .0), (.028, .075), (.016, .088), (-.06, .088), (-.06, .0)], w - .006, 'graphite.frame', c, .008); x += w
    addw(gbox(-POST[3] + .2, .010, .006, .002, .36), 'copper', POST[3] / 2, .446, .036)
    # ribs: a bent girder with a wide inner flange, one between every two windows and at both ends
    pt = lambda u, n: gl(0, u, n)[[2, 1]]; RIB = np.array([pt(-.14, .235), pt(GH + .06, .235), FAB1 + [.05, -.17], [BEAM_S - .16, FLAT - .20]])
    for i, a in enumerate(POST + [POST[3] - PITCH]):
        P = RIB if i < 4 else np.array([RIB[1], RIB[2], RIB[3]]); w = .20 if i else .26
        sil(strip2(P, .0, .24), w * .56, 'graphite.beam', a, .008); sil(strip2(P, -.052, .004), w + .05, 'graphite.frame', a, .013, 3); sil(strip2(P, .058, .082), w * .80, 'dark', a, .006); sil(strip2(P[-3:], .19, .235), w + .10, 'graphite.beam', a, .010)
        for p, q in zip(P, P[1:]):
            d = q - p; ln = np.linalg.norm(d); t = d / ln; nrm = np.array([t[1], -t[0]]); k = max(2, int(ln / .62))
            for j in range(k): c = p + d * ((j + .5) / k) + nrm * .053; [m.bolts([W(a + sx * (w * .5 - .004), c[1], c[0])], RW @ [0, nrm[1], nrm[0]], .014, .009, 'brass') for sx in (-1, 1)]
            for j in range(1, k): c = p + d * (j / k) + nrm * .026; m.add(rbox(w + .056, .008, .062, .002, 1), 'dark', W(a, c[1], c[0]), R=RW @ np.column_stack([X, [0, t[1], t[0]], [0, nrm[1], nrm[0]]]))
        for c0, ln in ((P[-3], .30), (P[-2], .34)):       # knuckles over the bends
            j = [k for k in range(len(P)) if np.allclose(P[k], c0)][0]; A = P[j] - unit(P[j] - P[j - 1]) * ln / 2 if j else P[j]; B = P[j] + unit(P[j + 1] - P[j]) * ln / 2; K = np.array([A, P[j], B]) if j else np.array([P[j], B]); sil(strip2(K, -.078, -.040), w + .035, 'graphite.beam', a, .012, 3); sil(strip2(K, -.03, .10), w * .56 + .045, 'steel.frame', a, .010)
            [m.bolts([W(a + sx * w * .36, y_, s_)], RW @ [0, *(-unit(offset(K, 1)[1 if j else 0] - K[1 if j else 0]))[[1, 0]]], .021, .014, 'brass') for sx in (-1, 1) for s_, y_ in [(K[1 if j else 0] - unit(offset(K, 1)[1 if j else 0] - K[1 if j else 0]) * .078)]]
    # lintels, sloping cloth panels with a line of light above each, and the purlin that closes them
    for i in range(4):
        a = POST[i] - PITCH / 2; clear = PITCH - .22; p0 = gl(0, GH + .13, .235)[[2, 1]]; sil([p0 + [0, -.03], p0 + [-.26, .02], p0 + [-.10, .34], FAB0 + [-.02, .06], FAB0 + [.05, -.02], p0 + [.045, .015]], clear, 'graphite.beam', a, .012, 3)
        d = unit(np.array(FAB0 + [.05, -.02]) - (p0 + [.045, .015])); c = (p0 + [.045, .015]) + d * .045; fr = Face(m, W(a, c[1], c[0]), RW @ [0, -d[0] * -1 if False else -d[0], d[1]])
        for sx in (-1, 1): fr.add(plate(.36, .030, .012, .006, .003), 'copper', sx * (clear / 2 - .28), .0, .003); fr.bolts([(sx * (clear / 2 - .05), .0, .004)], .017, .012); fr.add(rbox(.004, .075, .010, .001, 1), 'dark', sx * .44, .0, .002)
        t = unit(FAB1 - FAB0); n = np.array([t[1], -t[0]]); c = (FAB0 + FAB1) / 2; lnf = np.linalg.norm(FAB1 - FAB0); F = Face(m, W(a, c[1], c[0]), RW @ [0, n[1], n[0]]); F.cloth(clear - .04, lnf - .03, 0, 0, -.012, frame=.050, cut=.03, seed=i * 7, depth=.05)
        top = FAB1 - t * .030 + n * .050; m.strip(W(a - clear / 2 + .16, top[1], top[0]), W(a + clear / 2 - .16, top[1], top[0]), RW @ [0, *(-t * .93 + n * -.30)[[1, 0]]], 0, .22, w=.020, reach=3.2, face=RW @ [0, *(-t * .45 + n * .9)[[1, 0]]]); sil([FAB1 + n * .075 - t * .008, FAB1 + n * .070 + t * .10, FAB1 + t * .12 - n * .03, FAB1 - t * .012 - n * .02], clear, 'graphite.beam', a, .010)
        # flat bays: boards of walnut between the ribs, a grille by the beam
        s0, s1 = FAB1[0] + .10, BEAM_S - .16; nb = 11; bw = (s1 - s0) / nb
        for j in range(nb):
            s = s0 + (j + .5) * bw; split = j in (7, 8); xs = [(-clear / 2, clear / 2)] if not split else [(-clear / 2, clear / 2 - .92)]
            for u0, u1 in xs: addw(gbox(u1 - u0 - .004, .022, bw - .005, .003, 0.36, 0, g), 'wood.ceil', a + (u0 + u1) / 2, FLAT + .011 + g.uniform(-.001, .001), s)
        vs = s0 + 8 * bw; addw(plate(.90, bw * 2 - .01, .016, .02, .004), 'graphite.beam', a + clear / 2 - .46, FLAT + .006, vs, R=facing(-Y, up=(0, 0, 1))); m.vent(.70, bw * 2 - .12, W(a + clear / 2 - .46, FLAT - .004, vs), R=RW @ facing(-Y, up=(0, 0, 1)), n=9, mat='dark', frame='graphite.frame')
    addw(rbox(12.6, .10, 3.6, .02, 1), 'dark', -5.4, FLAT + .10, 2.95)

# ---------------------------------------------------------------- the ceiling on this side of the great beam: lower, warmer
def low_ceiling():
    keep = lambda p: clip(clip(p, (XE - .02, 0, 0), (-1, 0, 0)), (0, 0, ZR - .10), (0, 0, 1)) if p is not None else None
    def cut(piece, mat, a, y, s, R=None):
        q = piece.moved(W(a, y, s), RW if R is None else RW @ R); q = keep(q)
        if q is not None and len(q.T): m.add(q, mat)
    A0, A1 = -11.6, .9; n = int((A1 - A0) / .5)
    for y0, y1, w, mt in ((LOW - .13, FLAT + .02, .20, 'graphite.beam'), (LOW - .175, LOW - .125, .34, 'graphite.frame'), (FLAT - .19, FLAT - .13, .34, 'graphite.beam')): cut(gbox(A1 - A0, y1 - y0, w, .014, 0.36), mt, (A0 + A1) / 2, (y0 + y1) / 2, BEAM_S)
    for k in range(n): a = A0 + (k + .5) * (A1 - A0) / n; p = W(a, 0, BEAM_S); (m.bolts([W(a, LOW - .176, BEAM_S + sx * .13) for sx in (-1, 1)], -Y, .014, .009, 'brass') if p[0] < XE - .2 and p[2] > ZR + .1 else None)
    S0, S1 = BEAM_S + .17, 9.4; bw = .172; k0 = int(math.floor(A0 / bw)); rib = [POST[0] - PITCH * i for i in range(5)]
    for k in range(k0, int(A1 / bw) + 1):
        a = (k + .5) * bw
        if any(abs(a - r) < .20 for r in rib): continue
        cut(gbox(S1 - S0, .020, bw - .005, .003, 0.36, 0, g), 'wood.ceil', a, LOW + .010 + g.uniform(-.001, .001), (S0 + S1) / 2, R=np.column_stack([Z, Y, -X]))
    for i, r in enumerate(rib):
        # walnut-clad girders carry on where the ribs stop; three of them hold a line of light
        cut(gbox(S1 - S0, .15, .30, .012, 0.36, 0, g), 'wood.beam', r, LOW - .045, (S0 + S1) / 2, R=np.column_stack([Z, Y, -X])); cut(gbox(.40, .022, S1 - S0, .006, 0.4), 'graphite.beam', r, LOW + .004, (S0 + S1) / 2)
        ends = {1: (.35, 1.55), 2: (.35, 1.75), 3: (.45, 1.75)}.get(i)
        if ends: s0, s1 = BEAM_S + .17 + ends[0], BEAM_S + .17 + ends[1]; y = LOW - .121; m.strip(W(r, y, s0), W(r, y, s1), -Y, 0, 1.7, w=.030, reach=4.5, h=.010); addw(framed(soft_rect(s1 - s0 + .07, .075, .034, 60), [(-.012, -.004), (.010, -.004), (.010, .006), (-.012, .004)], .002), 'brass.dull', r, y, (s0 + s1) / 2, R=facing(-Y, up=(1, 0, 0)))
    m.add(rbox(8.2, .08, 9.2, .02, 1), 'dark', (XE - 4.0, LOW + .12, ZR + 4.3)) if False else None
    q = keep(gbox(13, .05, 5.4, .01, 1.0).moved(W(-5.4, LOW + .06, BEAM_S + 2.75), RW)); m.add(q, 'dark')

# ---------------------------------------------------------------- pieces of wall
def column(F, a, b0, b1, w=.24, c=0):
    """A recess with a pipe standing in it, clamped, as beside the door in his picture."""
    h = b1 - b0; F.add(gbox(w, h, .02, .004, 0.4), 'black.room', a, (b0 + b1) / 2, c - .13)
    for s in (-1, 1): F.add(gbox(.045, h, .16, .010, 0.4), 'graphite.beam', a + s * (w / 2 + .012), (b0 + b1) / 2, c - .055)
    y = b0; RR = np.eye(3)
    while y < b1 - .12:
        ln = min(g.uniform(.22, .55), b1 - y); r = g.choice([.030, .036, .042]); F.add(lathe([(0, 0), (r, 0), (r, ln - .012), (r * .84, ln - .006), (r * .84, ln), (0, ln)], 22, .003), g.choice(['gun', 'steel.room', 'graphite.frame']), a - .015, y, c - .068); y += ln
    F.add(tube([(a + .062, b0, c - .085), (a + .062, b1, c - .085)], .011, 10, 0).moved(), 'brass.dull') if False else F.add(tube([(0, b0, 0), (0, b1, 0)], .0105, 10, 0), 'copper', a + .066, 0, c - .088)
    for y in np.linspace(b0 + .16, b1 - .16, max(2, int(h / .62))):
        F.add(prism(octo(w * .82, .15, .028), .060, .008), 'graphite.beam', a, y, c - .050); F.add(rbox(w * .30, .055, .02, .004), 'steel.room', a - .012, y + .012, c - .016); F.bolts([(a + s * w * .30, y + t, c - .020) for s in (-1, 1) for t in (-.045, .045)], .008, .006); (F.add(rbox(.010, .018, .004, .001, 1), 'amber', a + .034, y - .04, c - .018) if g.random() < .5 else None)
def plates(F, a0, a1, b0, b1, n=1, c=0, mat='graphite.beam', t=.03, cut=.03, r=.010):
    w = (a1 - a0) / n
    for i in range(n): F.add(gprism(octo(w - .008, b1 - b0 - .008, cut), t, .008, 0.36, cap=0.36), mat, a0 + (i + .5) * w, (b0 + b1) / 2, c - t / 2 + .012); F.bolts([(a0 + (i + .5) * w + sx * (w / 2 - .035), y, c + .012) for sx in (-1, 1) for y in (b0 + .045, b1 - .045)], r, r * .7)

def gable():
    """The far wall with the wash room door, closed above by the last rib."""
    F = Face(m, AW, -E1); D = 1.80; F.add(tess(holed([(-.25, -.05), (3.35, -.05), (3.35, 4.3), (-.25, 4.3)], [(D - .80, .0), (D + .80, .0), (D + .80, 1.72), (D + .32, 2.20), (D - .32, 2.20), (D - .80, 1.72)], .035, .004, 64, c=(D, 1.1)), .34), 'graphite.panel', 0, 0, -.06)
    # outer face of the same wall, so that no star shows round the leaves
    m.add(holed([(-3.35, -.05), (.25, -.05), (.25, 4.3), (-3.35, 4.3)], [(-D - .80, .0), (-D + .80, .0), (-D + .80, 1.72), (-D + .32, 2.20), (-D - .32, 2.20), (-D - .80, 1.72)], .035, .004, 64, c=(-D, 1.1)), 'dark', AW + E1 * .22, R=facing(E1))
    # beside the glass: a wedge with a sound grille, then a narrow cloth panel over two covers
    P = np.array([(.03, .53), (.40, .53), (.40, .98), (.335, 1.10), (.205, 1.10)]); F.add(gprism(P, .12, .012, 0.36, cap=0.36), 'graphite.frame', 0, 0, .05); c0 = P.mean(0); F.add(prism(c0 + (P - c0) * .72, .006, .002, 1), 'black.mesh', 0, 0, .112); F.add(rail([(.03, .54, .10), (.205, 1.11, .10), (.52, 2.42, .10)], .020, .026, .004, 0), 'copper')
    F.cloth(.36, 1.42, .565, 1.72, .0, frame=.034, cut=.03, seed=3); plates(F, .40, .745, .52, .98, 1); plates(F, .02, .745, .10, .50, 1, .004, 'graphite.panel'); plates(F, .56, .745, 2.46, 2.74, 1); F.add(gbox(.76, .09, .05, .010, 0.36), 'graphite.frame', .38, .045, .015)
    plates(F, .76, 2.84, 2.66, 3.06, 2, .02, 'graphite.beam', .05, .06, .014); plates(F, 1.10, 2.84, 3.09, 3.50, 1, .0, 'graphite.panel', .03, .10); F.add(rbox(.64, .016, .034, .004), 'graphite.beam', D, 2.756, .056)
    m.strip(F(D - .26, 2.735, .062), F(D + .26, 2.735, .062), RW @ [-.62, -.78, 0], 0, 2.6, w=.022, reach=4.2)
    column(F, 2.985, .10, 3.36, .20); F.add(gbox(.33, .09, .05, .010, 0.36), 'graphite.frame', 2.98, .045, .015)

def bed_wall():
    F = Face(m, (0, 0, ZR), Z); xa, xb = -8.86, XE; N0, N1, NB, NT, ND = -7.90, -5.60, .40, 2.02, .36       # the niche: x from, x to, floor, top, depth
    F.add(gbox(xb - xa + .3, .72, .04, .004, 0.36), 'graphite.panel', (xa + xb) / 2, 3.74, -.04); F.add(gbox(xb - xa + .3, .30, .30, .014, 0.36), 'graphite.beam', (xa + xb) / 2, 3.30, .11); F.add(gbox(xb - xa + .3, .05, .34, .010, 0.36), 'graphite.frame', (xa + xb) / 2, 3.15, .13)
    m.strip(F(-5.35, 3.122, .22), F(-2.3, 3.122, .22), (0, -1, .15), 0, .55, w=.014, reach=3.0)
    # the niche: chamfered portal, soft back in six fields, light under its lintel, a shelf either side of the pillow
    mid = ((N0 + N1) / 2, (NB + NT) / 2); Q = oct_soft(N1 - N0, NT - NB, (.05, .05, .24, .24), .030, 220); at = (mid[0], mid[1], 0)
    for pr, mt, b in (([(0, -ND), (.045, -ND), (.045, -.02), (0, -.02)], 'graphite.beam', .006), ([(-.004, -.05), (.165, -.05), (.165, .060), (.130, .082), (.040, .082), (-.004, .046)], 'graphite.frame', .013), ([(.150, -.05), (.215, -.05), (.215, .030), (.150, .040)], 'graphite.beam', .009), ([(-.010, -.03), (.0, -.03), (.0, .020), (-.010, .020)], 'copper', .002)): F.add(tess(framed(Q, pr, b, 3), .14), mt, *at)
    F.bolts([(mid[0] + sx * (N1 - N0) / 2 * .97 + sx * .075, NT - .30, .081) for sx in (-1, 1)] + [(mid[0] + sx * .62, NT + .085, .081) for sx in (-1, 1)] + [(mid[0] + sx * ((N1 - N0) / 2 + .085), NB + .25, .081) for sx in (-1, 1)], .019, .012)
    cw, ch = (N1 - N0) / 3, (NT - NB - .02) / 2; F.add(gbox(N1 - N0 + .05, NT - NB + .05, .02, .003, 0.4), 'dark', mid[0], mid[1], -ND - .03)
    for i in range(3):
        for j in range(2): u, v = N0 + (i + .5) * cw, NB + .01 + (j + .5) * ch; e = .10 if j and i != 1 else .02; o = cushion(cw - .012, ch - .012, .055, .045, 26, 24, None, seed=i + j * 5, lump=.006, pinch=.30); F.add(grain(o, 0, g), 'cloth.head', u, v, -ND + .002)
    m.strip(F(N0 + .30, NT - .030, -.055), F(N1 - .30, NT - .030, -.055), (0, -.90, -.44), 2, 2.3, w=.018, reach=3.4); F.add(gbox(N1 - N0 - .5, .028, .05, .006, 0.36), 'graphite.beam', mid[0], NT - .012, -.020)
    # above it a wide cloth panel with cut corners; to the right the wall runs on towards the door
    F.cloth(N1 - N0 + .34, .78, mid[0], 2.70, .0, frame=.075, cut=(.03, .03, .20, .20), seed=9); F.bolts([(mid[0] + sx * 1.27, 2.70 + sy * .33, .046) for sx in (-1, 1) for sy in (-1, 1)], .014, .010)
    column(F, -8.27, .10, 3.14, .22); plates(F, -8.86, -8.42, .10, 1.0, 1); plates(F, -8.86, -8.42, 1.01, 2.1, 1, .0, 'graphite.panel'); plates(F, -8.86, -8.42, 2.11, 3.13, 1); plates(F, N0 - .20, N1 + .20, .02, .36, 3, -.01, 'graphite.panel')
    column(F, -5.20, .10, 3.14, .20)
    for i in range(2): w = 1.52; u = -5.06 + (i + .5) * w; F.cloth(w - .06, 1.86, u, 2.12, .0, frame=.050, cut=.05, seed=20 + i); plates(F, u - w / 2 + .03, u + w / 2 - .03, .12, 1.14, 1, .006, 'graphite.panel', .03, .05, .012)
    plates(F, -2.0, XE, .12, 3.13, 1); F.add(gbox(xb - xa + .2, .10, .06, .010, 0.36), 'graphite.frame', (xa + xb) / 2, .05, .02); F.add(gbox(3.2, .035, .05, .008, 0.36), 'graphite.frame', -3.5, 1.165, .018); m.add(rbox(xb - xa + .6, 4.4, .08, .01, 1), 'dark', ((xa + xb) / 2, 2.1, ZR - .46))
    m.add(rbox(.06, 4.4, 1.0, .01, 1), 'dark', (XE - .05, 2.1, ZR - .35))

def entry_wall():
    """Seen when he turns round: the way out, cloth panels, and a long low cabinet with the few things he shows."""
    F = Face(m, (XE, 0, 7), -X); a0, a1 = ZR - 7, 3.45; F.add(tess(holed([(a0, -.05), (a1, -.05), (a1, 3.6), (a0, 3.6)], [(-.80, .0), (.80, .0), (.80, 1.72), (.32, 2.20), (-.32, 2.20), (-.80, 1.72)], .035, .004, 64, c=(0, 1.1)), .34), 'graphite.panel', 0, 0, -.06)
    F.add(gbox(a1 - a0, .30, .26, .014, 0.36), 'graphite.beam', (a0 + a1) / 2, 3.30, .10); F.add(gbox(a1 - a0, .05, .30, .010, 0.36), 'graphite.frame', (a0 + a1) / 2, 3.15, .12)
    plates(F, -1.06, 1.06, 2.62, 3.12, 2, .02, 'graphite.beam', .05, .07, .014); F.add(rbox(.64, .016, .034, .004), 'graphite.beam', 0, 2.756, .056); m.strip(F(-.26, 2.735, .062), F(.26, 2.735, .062), (-.62, -.78, 0), 0, 2.2, w=.022, reach=4.0)
    for s in (-1, 1): column(F, s * 1.25, .10, 3.12, .22); F.add(gbox(.33, .09, .05, .010, 0.36), 'graphite.frame', s * 1.25, .045, .015)
    w = 1.225
    for i in range(3): u = -1.42 - (i + .5) * w; F.cloth(w - .05, 2.02, u, 2.08, .0, frame=.050, cut=.05, seed=30 + i); plates(F, u - w / 2 + .025, u + w / 2 - .025, .10, 1.03, 1, .0, 'graphite.panel')
    F.cloth(1.28, 2.02, 2.10, 2.08, .0, frame=.050, cut=.05, seed=40); plates(F, 1.44, 2.76, .10, 1.03, 1, .0, 'graphite.panel', .03, .05); F.add(gbox(1.40, .09, .05, .010, 0.36), 'graphite.frame', 2.1, .045, .015); m.add(rbox(.08, 3.7, 8.9, .01, 1), 'dark', (XE + .10, 1.8, 6.2)) if False else None

# ---------------------------------------------------------------- the floor
def floor():
    """Great slabs of dark satin metal, laid square to the windows."""
    lx, lz = 1.16, .83; poly = np.array([(XE, 1.6), (XE, 10.6), (-6.2, 11.1), W(-8.9, 0, -.1)[[0, 2]], W(.2, 0, -.1)[[0, 2]], W(.2, 0, 3.3)[[0, 2]]]); q = ccw(poly * [1, -1]) * [1, -1]
    def inside(p, grow=.75):
        for a, b in zip(q, np.roll(q, -1, 0)):
            e = b - a; n = np.array([-e[1], e[0]]) / np.linalg.norm(e)
            if (p - a) @ n > grow: return False
        return True
    if not inside(np.array([-6., 6.])): q = q[::-1]
    for j in range(-1, 13):
        for i in range(-12, 2):
            a, s = (i + .5) * lx + (.5 * lx if j % 2 else 0), (j + .5) * lz - .12; c = W(a, 0, s)[[0, 2]]
            if not inside(c): continue
            p = gbox(lx - .006, .03, lz - .006, .0035, (.15, 9, .15)); q3 = p.moved(W(a, -.015 + g.uniform(-.0008, .0004), s), RW); q3 = clip(q3, (XE + .02, 0, 0), (-1, 0, 0)); q3 = clip(q3, (0, 0, ZR - .4), (0, 0, 1)) if q3 is not None else None
            if q3 is not None: m.add(q3, 'deck.slab')
    m.add(clip(rbox(10.9, .05, 11.2, .01, 1).moved((-7.25, -.075, 6.4)), W(0, 0, -.32), NI), 'black.room')

# ---------------------------------------------------------------- the corner behind the books, and the shell that keeps the light in
def shell():
    F = Face(m, W(-8.62), E1); F.add(gbox(1.24, 4.2, .05, .004, .36), 'graphite.panel', -.40, 2.1, -.03); F.cloth(.80, 1.9, -.50, 1.62, .0, frame=.045, cut=.05, seed=50); plates(F, -.98, -.02, .10, .60, 1); plates(F, -.98, -.02, 2.64, 3.30, 1)
    # thin dark boxes behind everything: nothing outside may shine in except through glass
    m.add(clip(rbox(10.2, .06, 13.2, .01, 1).moved((-7.0, 4.34, 6.6)), W(0, 0, .30), NI), 'dark'); addw(rbox(9.2, .56, .05, .01, 1), 'dark', -4.3, .24, -.42); addw(rbox(9.4, .7, .06, .01, 1), 'dark', -3.95, 4.0, .72, R=rotm(-38, 0, 0)); m.add(rbox(5.4, 4.6, .06, .01, 1), 'dark', (-4.35, 2.1, 11.16)); sil([(-.40, .0), (1.04, .0), (1.04, 4.3), (.98, 4.3), (.76, 3.46), (-.32, .60)], .06, 'dark', -8.70)

# ---------------------------------------------------------------- the wash room behind the second door: small, dark stone, one warm line of light
def wash():
    S0, S1, D0, D1, H = .62, 2.98, .20, 1.46, 2.46; mid = (S0 + S1) / 2; B = Face(m, W(D1), -E1); g2 = np.random.default_rng(77); m.shut.append(gbox(.04, 2.2, 1.6, .003, 9).moved(W(.10, 1.1, 1.80), RW))
    for i in range(4):
        for j in range(3): w, h = (S1 - S0) / 4, H / 3; B.add(gbox(w - .006, h - .006, .03, .004, .3), 'ceramic.wall', S0 + (i + .5) * w, (j + .5) * h, -.015 + g2.uniform(-.0015, .0015))
    for s, n in ((S0, NI), (S1, -NI)):
        F = Face(m, W((D0 + D1) / 2, 0, s), n)
        for j in range(3): F.add(gbox(D1 - D0 + .04, H / 3 - .006, .03, .004, .3), 'ceramic.wall', 0, (j + .5) * H / 3, -.015)
    I = Face(m, W(D0 + .02), E1); [I.add(gbox(w, H, .03, .004, .3), 'graphite.panel', a, H / 2, -.015) for a, w in ((-(S0 + .19), .38), (-(S1 - .19), .38))]; I.add(gbox(S1 - S0, .28, .03, .004, .3), 'graphite.panel', -mid, H - .12, -.015)
    for i in range(7): addw(gbox((D1 - D0) + .02, .02, (S1 - S0) / 7 - .005, .003, (.3, 9, .3), 0, g2), 'wood.ceil', (D0 + D1) / 2, H + .01, S0 + (i + .5) * (S1 - S0) / 7)
    addw(gbox(D1 - D0 + .1, .06, S1 - S0 + .1, .006, .4), 'dark', (D0 + D1) / 2, H + .06, mid); m.strip(W(D1 - .07, H - .012, S0 + .12), W(D1 - .07, H - .012, S1 - .12), RW @ [-.25, -.97, 0], 0, .95, w=.022, reach=3.2)
    for a_, y_, s_, w_, h_, d_ in ((D1 + .05, H / 2, mid, .05, H + .3, S1 - S0 + .3), ((D0 + D1) / 2, H / 2, S0 - .05, D1 - D0 + .2, H + .3, .05), ((D0 + D1) / 2, H / 2, S1 + .05, D1 - D0 + .2, H + .3, .05), ((D0 + D1) / 2, -.09, mid, D1 - D0 + .2, .05, S1 - S0 + .3)): addw(gbox(w_, h_, d_, .004, .8), 'dark', a_, y_, s_)        # no light through the joints
    # floor: one slab, and a grate where the water goes
    addw(gbox(D1 - D0, .03, 1.22, .004, .2), 'ceramic.wall', (D0 + D1) / 2, -.017, S0 + .61); addw(gbox(D1 - D0, .02, S1 - S0 - 1.22, .003, .4), 'black.room', (D0 + D1) / 2, -.05, (S0 + 1.22 + S1) / 2); [addw(gbox(D1 - D0 - .02, .018, .022, .004, .3), 'brass.dull', (D0 + D1) / 2, -.011, S0 + 1.245 + i * .0385) for i in range(30)]
    # a walnut slab with a stone bowl, a spout from the wall, polished steel to look into
    addw(gbox(.44, .055, 1.02, .012, (.12, 9, .12), 2, g2), 'wood.case', D1 - .235, .80, S0 + .54); [addw(gbox(.36, .022, .94, .006, (.12, 9, .12), 2, g2), 'wood.case', D1 - .215, .36, S0 + .54)]; [addw(gbox(.03, .44, .03, .004, .3), 'brass.dull', D1 - a, .58, S0 + b) for a in (.05, .40) for b in (.09, .99)]
    c = W(D1 - .235, .828, S0 + .54); m.add(lathe([(0, .012), (.10, 0), (.13, .004), (.172, .060), (.192, .118), (.190, .124), (.182, .120), (.160, .064), (.115, .022), (0, .016)], 64, .004), 'ceramic.stone', c); m.add(tube([W(D1, 1.12, S0 + .54), W(D1 - .185, 1.12, S0 + .54), W(D1 - .185, 1.075, S0 + .54)], .0105, 16, .03), 'brass.rail'); m.add(lathe([(0, 0), (.030, 0), (.030, .008), (.016, .012), (0, .012)], 32, .002), 'brass.rail', W(D1, 1.12, S0 + .54), R=look(-E1)); [(m.add(lathe([(0, 0), (.017, 0), (.017, .03), (.022, .034), (.022, .044), (0, .046)], 28, .002), 'brass.rail', W(D1, 1.12, S0 + .54 + q), R=look(-E1))) for q in (-.13, .13)]
    B.add(gprism(soft_rect(.66, .86, .05, 48), .012, .004, .4), 'steel.mirror', S0 + .54, 1.66, .010); B.add(framed(soft_rect(.66, .86, .05, 48), [(-.004, 0), (.010, 0), (.010, .020), (-.004, .020)], .003), 'brass.dull', S0 + .54, 1.66, .0)
    [m.strip(B(S0 + .54 + q * .40, 1.30, .030), B(S0 + .54 + q * .40, 2.02, .030), RW @ [-1, 0, -q * .3], 0, .55, w=.014, reach=2.2) for q in (-1, 1)]
    # rolled and folded cloths
    for i in range(3): m.add(lathe([(.012, 0), (.055, 0), (.058, .02), (.058, .30), (.055, .32), (.012, .32), (.012, .30), (0, .30)], 26, .010), 'cloth.towel', W(D1 - .37, .43, S0 + .28 + i * .125), R=look(E1))
    m.add(tube([W(D0 + .36, 1.18, S1), W(D0 + .36, 1.18, S1 - .07), W(D1 - .22, 1.18, S1 - .07), W(D1 - .22, 1.18, S1)], .0085, 12, .02), 'brass.rail'); m.add(warp(drape((0, 0, 0), .40, .02, .52, 3, .010, 5, 26, 30, .0), lambda V: V), 'cloth.towel', W((D0 + D1) / 2 + .07, 1.19, S1 - .075), R=RW @ facing(-Z)); m.add(warp(drape((0, 0, 0), .40, .02, .40, 3, .008, 9, 26, 26, .0), lambda V: V), 'cloth.towel', W((D0 + D1) / 2 + .07, 1.19, S1 - .068), R=RW)
    # the rain: a wide rose on a bent pipe, two wheels under it
    x, z = (D0 + D1) / 2 + .10, S1 - .62; m.add(tube([W(D1, 1.00, z), W(D1 - .06, 1.00, z), W(D1 - .06, 2.18, z), W(x, 2.18, z), W(x, 2.09, z)], .0115, 16, .07), 'brass.rail'); m.add(lathe([(0, -.016), (.128, -.016), (.132, -.008), (.126, .002), (.03, .016), (.016, .034), (0, .034)], 56, .003), 'brass.rail', W(x, 2.07, z)); m.add(face(.120, 40), 'black.mesh', W(x, 2.0535, z), R=look(-Y))
    for q in (-.10, .10): m.add(lathe([(0, 0), (.026, 0), (.026, .010), (.011, .014), (.011, .040), (0, .040)], 28, .002), 'brass.rail', W(D1, 1.16, z + q), R=look(-E1)); m.add(loop_lathe([(.030, -.005), (.040, -.005), (.040, .005), (.030, .005)], 36, .003), 'brass.rail', W(D1 - .046, 1.16, z + q), R=look(-E1)); [m.add(tube([W(D1 - .046, 1.16, z + q), W(D1 - .046, 1.16 + math.sin(t) * .034, z + q + math.cos(t) * .034)], .0036, 8, 0), 'brass.rail') for t in np.arange(5) / 5 * tau]
    [m.bolts([W(D1, 1.00 + y, z + q) for y in (-.018, .018) for q in (-.018, .018)], -E1, .006, .004, 'brass')]

m.part('by_window'); windows(); floor(); m.body(); low_ceiling(); gable(); bed_wall(); entry_wall(); shell(); wash()
import cabin_things as things
things.build(m, W, RW, E1, NI, XE, ZR, QUICK)
m.save(rays=16 if QUICK else 72, bounces=1 if QUICK else 2, still=('body', 'by_window'), block=('mv_chair',))

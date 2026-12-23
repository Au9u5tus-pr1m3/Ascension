"""The lab windows: two thick amber panes into bright sealed cells. Noah's hands stay out here; the steel ones are in there."""
from parts_port import *
L = 16; m = Mod('lab_windows', L, 73); r = Way(m, [(0, 0), (.28, 2.4), (.48, 5), (.48, 11), (.26, 13.6), (0, 16)]); g = m.rng
XF = -.80; WY = 1.50; WZ = (5.0, 11.0); F = facing(X); hp = lambda k, a, b, c=0: np.array([XF, WY, WZ[k]]) + F @ np.array([a, b, c], float)     # a right (bow), b up, c into the room
r.floor(); r.keepout(-1, 2.0, 14.0, -.1, 9); r.skirt(-1, 0, 2.1); r.skirt(-1, r.z_to_s(13.95)); r.skirt(1); r.wall(-1, 0, 2.0); r.wall(-1, 14.05); r.wall(1); r.frames(3.4, 1.4, 1.6); r.frames(3.4, 14.5); r.overhead(n=8)
WW, WH = 1.84, .98; GL = oct_soft(WW, WH, .17, .05, 96)

def cell(k):
    """One sealed room: rounded pale walls, a gutter floor, four mouths in the back wall, a stage under a ring of light."""
    D, W, T, B = 2.35, 3.0, 1.18, -.92; c0 = -.56; R = F; p = lambda a, b, c=0: hp(k, a, b, c)
    # side walls, roof and back as one coved skin
    sec, _ = fillet([(-W / 2, c0 + .02), (-W / 2, c0 - D), (W / 2, c0 - D), (W / 2, c0 + .02)], .34, 8); hs = np.linspace(B, T, 2)
    for i in range(7): b0, b1 = B + (T - B) * i / 7, B + (T - B) * (i + 1) / 7 - .006; m.add(toward(grid(np.stack([np.column_stack([sec[:, 0], np.full(len(sec), b), sec[:, 1]]) for b in (b0, b0 + .004, b1 - .004, b1)]), W=np.repeat([[1.], [0], [0], [1]], len(sec), 1)), (0, .1, c0 - .9)), 'ceramic' if i % 7 not in (0,) else 'steel', p(0, 0), R=R)
    m.add(rbox(W + .3, 3.0, .10, .01, 1), 'dark', p(0, .3, c0 - D - .10), R=R); [m.add(rbox(.10, 3.0, D + .2, .01, 1), 'dark', p(s * (W / 2 + .08), .3, c0 - D / 2), R=R) for s in (-1, 1)]; m.add(rbox(W + .3, .1, D + .3, .01, 1), 'dark', p(0, T + .16, c0 - D / 2), R=R); m.add(rbox(W + .3, .1, D + .3, .01, 1), 'dark', p(0, B - .14, c0 - D / 2), R=R)
    m.add(plate(W, D, .05, .02, .008), 'ceramic', p(0, T + .04, c0 - D / 2), R=R @ rotm(90, 0, 0)); m.add(plate(W - .02, D, .04, .02, .01), 'steel', p(0, B - .03, c0 - D / 2), R=R @ rotm(-90, 0, 0))
    for a in np.arange(-1.3, 1.31, .13): m.add(rbox(.018, .010, D - .3, .004, 1), 'gun', p(a, B, c0 - D / 2), R=R)
    # ribs in the corners, light coves
    for s in (-1, 1): m.add(rbox(.05, T - B, .05, .014), 'steel', p(s * (W / 2 - .04), (T + B) / 2, c0 - 1.15), R=R); m.add(rbox(.03, .05, D - .5, .01), 'gun', p(s * (W / 2 - .03), .55, c0 - D / 2), R=R)
    # back wall: two cradle hatches, the archive slot, the furnace
    bz = c0 - D + .03; names = ('cradle_a', 'cradle_b', 'archive', 'furnace')
    for i, a in enumerate((-1.02, -.36, .36, 1.02)):
        q = p(a, -.02, bz)
        if i < 2:
            m.add(loop_lathe([(.17, 0), (.27, 0), (.27, .05), (.24, .085), (.19, .085), (.17, .05)], 56, .008), 'steel', q, R=look(X)); m.add(lathe([(0, .02), (.165, .02), (.175, .03), (.175, .06), (.12, .085), (0, .10)], 48, .006), 'pale', q, R=look(X)); m.add(handle(.16, .05, .011, .02), 'steel', q + X * .09, R=R)
            for j in range(8): t = (j + .5) / 8 * tau; m.add(bolt(.013, .009), 'steel', q + R @ [math.cos(t) * .255, math.sin(t) * .255, .07], R=look(X))
        elif i == 2:
            m.add(framed(oct_soft(.44, .16, .03, .01), [(0, -.05), (.05, -.05), (.05, .05), (.03, .07), (0, .04)], .006), 'steel', q, R=R); m.add(rbox(.44, .16, .02, .004, 1), 'black', q + X * -.02, R=R); [m.add(lathe([(0, -.21), (.018, -.21), (.018, .21), (0, .21)], 16, .003), 'gun', q + R @ [0, -.055 + e * .037, .01], R=R @ look(X)) for e in range(4)]
        else:
            m.add(loop_lathe([(.15, 0), (.26, 0), (.26, .06), (.22, .10), (.17, .10), (.15, .06)], 56, .008), 'gun', q, R=look(X)); m.part(f'mv_fire_{k + 1}', q); m.add(face(.15, 40), 'gun', q + X * .012, R=look(X)); m.body(); [m.add(rbox(.014, .30, .02, .004), 'dark', q + R @ [e * .045, 0, .05], R=R) for e in range(-3, 4)]
        m.mark(f'port_{names[i]}' + ('' if k == 0 else '_2'), q + X * .10, (0, -90, 0)); status(m, p(a, .34, bz + .01), R, f'port_{k + 1}_{i + 1}', .09, .014)
        m.panel(.40, .22, p(a, .62, bz), R=R, t=.016, mat='pale', c=.03, bolts=True); m.panel(.40, .30, p(a, -.56, bz), R=R, t=.016, mat='ceramic', c=.03)
        m.pipe([p(a + .26, -.62, bz + .05), p(a + .26, -.2, bz + .05), p(a + .26, .5, bz + .05), p(a + .26, 1.0, bz + .05)], .014, ('brass', 'steel', 'copper', 'steel')[i], .05, 2) if i < 3 else None
    # the stage
    st = p(0, -.46, c0 - .74); m.add(lathe([(0, 0), (.26, 0), (.26, .03), (.16, .06), (.11, .12), (.11, .24), (.15, .28), (.19, .29), (.19, .33), (0, .33)], 56, .008), 'steel', [st[0], WY + B, st[2]]); m.add(band(.20, .02, .03, 56, .005), 'brass', [st[0], WY + B + .31, st[2]])
    m.part('mv_stage' if k == 0 else 'mv_stage_2', st); m.add(lathe([(0, -.10), (.13, -.10), (.13, -.03), (.235, -.03), (.245, -.022), (.245, -.004), (.235, .002), (.19, .002), (.186, -.004), (.18, -.004), (.176, .002), (.06, .002), (.055, -.006), (0, -.006)], 72, .003), 'ceramic', st); m.add(band(.2455, .004, .014, 72, .002), 'brass', st - Y * .013)
    for i in range(36): t = i / 36 * tau; m.add(rbox(.0025, .001, .022 if i % 3 == 0 else .012, .0004, 1), 'black', st + [math.cos(t) * .215, .0022, math.sin(t) * .215], rot=(0, 90 - math.degrees(t), 0))
    for i in range(3): t = i / 3 * tau + .3; q = st + [math.cos(t) * .165, .012, math.sin(t) * .165]; m.add(prism(octo(.05, .02, .005), .022, .004), 'steel', q, rot=(0, -math.degrees(t), 0)); m.add(tube([q + Y * .008, q + [-math.cos(t) * .03, .03, -math.sin(t) * .03], q + [-math.cos(t) * .055, .018, -math.sin(t) * .055]], .004, 8, .015), 'brass')
    m.body(); m.mark('sample_stage' if k == 0 else 'sample_stage_2', st + Y * .004, (0, -90, 0))
    # ring lamp and the three tools above the stage
    top = st + Y * 1.18; m.add(loop_lathe([(.24, -.02), (.33, -.02), (.33, .03), (.24, .03)], 64, .010), 'steel', top); m.part(f'glow_cell_{k + 1}', top); m.add(lathe([(.25, -.0225), (.32, -.0225)], 64, 0), 'glow_white', top); m.body()
    for i in range(3): t = i / 3 * tau + .5; m.add(tube([top + [math.cos(t) * .29, .03, math.sin(t) * .29], top + [math.cos(t) * .22, .30, math.sin(t) * .22]], .012, 10, 0), 'steel')
    m.add(lathe([(0, .26), (.15, .26), (.15, .46), (0, .46)], 40, .01), 'pale', top); m.part('mv_turret' if k == 0 else 'mv_turret_2', top + Y * .22); m.add(lathe([(0, .16), (.12, .16), (.12, .22), (0, .22)], 36, .006), 'gun', top)
    for i in range(3):
        t = i / 3 * tau; q = top + [math.cos(t) * .075, .16, math.sin(t) * .075]
        if i == 0: m.add(lathe([(0, 0), (.028, 0), (.028, -.14), (.02, -.17), (0, -.17)][::-1], 24, .004), 'copper', q); m.add(coil(.024, .004, 5, .018, 6), 'winding', q - Y * .13)
        elif i == 1: m.add(lathe([(0, -.16), (.034, -.16), (.036, -.10), (.02, -.05), (.02, 0), (0, 0)], 28, .004), 'steel', q); m.add(lathe([(0, 0), (.03, 0)], 28, 0), 'glass', q - Y * .158)
        else: m.add(lathe([(0, -.20), (.026, -.20), (.026, -.185), (.012, -.18), (.012, 0), (0, 0)], 24, .003), 'gun', q)
    m.body()
    aim(m, f'spot_cell_{k + 1}', top - Y * .03, st, energy=(5.0, 3.0)[k], range=3.2, angle=62, color=('#fff1dd', '#ffd9a8')[k], fog=.3); m.mark(f'omni_cell_{k + 1}', p(0, .55, c0 - 1.0), energy=(.55, .28)[k], range=2.6, color='#ffe9d0', fog=.2)
    # shelves of cases on both sides
    for s in (-1, 1):
        for j, b in enumerate((-.62, -.28)):
            m.add(rbox(.30, .018, 1.0, .005), 'steel', p(s * (W / 2 - .20), b, c0 - 1.35), R=R); m.add(rbox(.012, .05, 1.0, .004), 'brass', p(s * (W / 2 - .36), b + .02, c0 - 1.35), R=R)
            for i in range(5):
                if g.random() < .22: continue
                q = p(s * (W / 2 - .20) + g.uniform(-.02, .02), b + .009, c0 - .98 - i * .185); hh = g.uniform(.12, .17); m.add(lathe([(0, 0), (.060, 0), (.062, .004), (.062, .028), (0, .028)], 26, .003), 'gun', q); m.add(lathe([(.052, .028), (.052, hh), (.04, hh + .022), (0, hh + .03)], 26, .004), 'glass', q); m.add(lathe([(0, hh + .024), (.02, hh + .024), (.02, hh + .044), (0, hh + .044)], 18, .003), 'brass', q)
                if g.random() < .8: m.add(crumple(ball(g.uniform(.016, .03), 12, 8), .012, 40, i + j * 9), g.choice(['leather', 'foil', 'soil', 'copper']), q + Y * g.uniform(.05, .07))

def frame(k):
    """The shield wall and the stepped, bolted throat round the glass."""
    p = lambda a, b, c=0: hp(k, a, b, c); R = F; W0 = 3.02 if k == 0 else 3.02
    m.add(holed(octo(5.96, 3.6, .02), np.array(GL) * 1.0, .16, .02, 128), 'graphite', p(0, .22, -.16), R=R) if False else None
    m.add(holed(octo(3.36, 3.5, .30), GL * 1.05, .16, .02, 128), 'graphite', p(0, .06, -.16), R=R)
    m.add(framed(GL, [(-.055, -.56), (.16, -.56), (.16, .0), (.15, .050), (.085, .050), (.06, .012), (.045, .012), (.03, -.05), (.012, -.05), (-.002, -.12), (-.018, -.12), (-.03, -.20), (-.045, -.20)], .010), 'steel', p(0, 0), R=R)
    m.add(framed(GL, [(-.018, -.125), (.006, -.125), (.006, -.085), (-.018, -.085)], .008), 'rubber', p(0, 0), R=R); m.add(framed(GL, [(-.052, -.35), (-.02, -.35), (-.02, -.31), (-.052, -.31)], .008), 'brass', p(0, 0), R=R)
    m.add(disc(GL * .985, 0), 'glass_warm', p(0, 0, -.115), R=R); m.add(disc(GL * .97, 0), 'glass', p(0, 0, -.33), R=R); m.add(disc(GL * .955, 0), 'glass_warm', p(0, 0, -.52), R=R)
    Q = polar(GL, 26)[0]
    for q in Q: n = q / np.linalg.norm(q); m.add(lathe([(0, 0), (.024, 0), (.024, .010), (.017, .016), (0, .016)], 16, .003), 'gun', p(*(q + n * .118), .049), R=look(X)); m.bolts([p(*(q + n * .118), .063)], X, .0125, .009)
    # shields round the collar
    def shield(P, t=.045, mat='pale', am=None):
        P = ccw(np.array(P, float)); c = P.mean(0); m.add(prism(c + (P - c) * 1.03, .02, .004, 1), 'dark', p(0, 0, .0), R=R); m.add(prism(P, t, .014, 3), mat, p(0, 0, t / 2), R=R); m.add(prism(c + (P - c) * .82, .012, .004), mat, p(0, 0, t + .002), R=R)
        for v in P: e = v + (c - v) / np.linalg.norm(c - v) * .062; m.bolts([p(*e, t)], X, .012, .008)
        if am is not None: m.add(rbox(am[2], .022, .004, .001, 1), 'amber', p(am[0], am[1], t + .0085), R=R)
    for s in (-1, 1):
        shield([(s * 1.14, -.60), (s * 1.60, -.60), (s * 1.60, -.02), (s * 1.50, .10), (s * 1.14, .10)], am=(s * 1.37, -.54, .22) if s > 0 else None)
        shield([(s * 1.14, .72), (s * 1.60, .72), (s * 1.60, 1.42), (s * 1.36, 1.66), (s * 1.14, 1.66)], mat='graphite')
    # the shutter housing over the window, its rails, and the shutter itself
    m.add(prism([(-1.06, .62), (1.06, .62), (1.06, 1.70), (-1.06, 1.70)], .05, .016, 3), 'graphite', p(0, 0, .115), R=R); [m.panel(.62, .74, p(a, 1.18, .14), R=R, t=.022, mat='pale' if i != 1 else 'graphite', c=.09, inset=.05, amber=.0) for i, a in enumerate((-.68, 0, .68))]
    for s in (-1, 1): m.add(prism([(-.045, -.56), (.045, -.56), (.045, 1.74), (-.045, 1.74)], .13, .010), 'steel', p(s * 1.02, 0, .085), R=R); m.add(rbox(.012, 1.1, .05, .003, 1), 'black', p(s * .975, .0, .085), R=R)
    for i in range(9): a = -.96 + i * .24; m.add(prism([(-.06, -.016), (.06, -.016), (.03, .016), (-.09, .016)], .004, .001, 1), 'amber' if i % 1 == 0 else 'dark', p(a, .655, .143), R=R)
    m.part(f'mv_shutter_{k + 1}', p(0, 1.19, .07)); 
    for i in range(9): b = .70 + i * .118; m.add(prism([(-.028, -.057), (.012, -.057), (.026, -.03), (.026, .03), (.012, .057), (-.028, .057)], 1.95, .008, 2), 'pale' if i % 3 else 'graphite', p(0, b, .068), R=facing(Z)) if False else m.add(prism([(-.057, -.024), (.057, -.024), (.057, .010), (.034, .026), (-.034, .026), (-.057, .010)], 1.94, .007, 2), ('graphite', 'pale', 'pale')[i % 3], p(0, b, .07), R=R @ np.column_stack([Y, Z, X]))
    m.add(rbox(1.94, .05, .06, .014), 'rubber', p(0, .635, .07), R=R); m.body(); status(m, p(0, .585, .125), R, f'seal_{k + 1}', .60, .016, 'glow_red')
    # the console ledge
    dp = .52 - .002; m.add(prism([(-.10, -1.50), (dp - .08, -1.50), (dp, -1.42), (dp, -.86), (dp - .05, -.78), (.05, -.62), (-.10, -.62)], 3.30, .016, 3), 'graphite', p(0, 0, 0), R=R @ np.column_stack([Z, Y, -X])); sl = math.degrees(math.atan2(.16, dp - .10)); U = R @ rotm(-90 + sl, 0, 0); s_ = lambda a, t, h=0: p(a, -.70, (.05 + dp - .05) / 2) + U @ np.array([a * 0, t, h], float) + R @ [0, 0, 0]
    m.panel(1.02, .30, s_(0, 0), R=U, t=.014, mat='dark', c=.04, bolts=True); m.add(rbox(.40, .17, .012, .006), 'gun', s_(0, .01, .016), R=U); m.add(rbox(.37, .145, .004, .002, 1), 'screen', s_(0, .01, .022), R=U)
    if k == 0: m.mark('screen_lab', s_(0, .01, .0265), euler(U), w=.36, h=.14)
    for s in (-1, 1):
        m.panel(.44, .30, s_(s * .80, 0), R=U, t=.014, mat='pale', c=.05, amber=.0)
        for i in range(3): q = s_(s * (.66 + i * .13), .03, .014); m.add(lathe([(0, 0), (.036, 0), (.036, .006), (.030, .012), (.028, .012), (.026, .006), (0, .006)], 30, .002), 'steel', q, R=U @ look(Z)); m.add(face(.027, 24), 'screen', q + U @ [0, 0, .0065], R=U @ look(Z)); m.add(rbox(.003, .022, .001, .0004, 1), 'glow_amber', q + U @ [.004 * (i - 1), .004, .0075], R=U @ rotm(0, 0, (30, -40, 12)[i]))
        for i in range(4): q = s_(s * (.65 + i * .095), -.075, .014); m.add(lathe([(0, 0), (.013, 0), (.013, .006), (0, .006)], 14, .002), 'gun', q, R=U @ look(Z)); m.add(tube([q, q + U @ [0, .006 if i % 2 else -.006, .028]], .0042, 8, 0), 'steel'); m.add(ball(.0062, 10, 6), 'steel', q + U @ [0, .007 if i % 2 else -.007, .031])
        status(m, s_(s * .45, .10, .012), U, f'lab_{k + 1}_{"a" if s < 0 else "b"}', .05, .012)
    for a in (-1.22, -.41, .41, 1.22): m.panel(.70, .42, p(a, -1.14, dp), R=R, t=.02, mat='pale' if abs(a) > 1 else 'graphite', c=.07, amber=.35 if a > 1 else 0, inset=.04)
    m.add(rail([p(-1.62, -.70, dp + .012), p(1.62, -.70, dp + .012)], .03, .022, .008, 0), 'steel', wear=1); m.bolts([p(a, -.755, dp + .0) for a in np.arange(-1.5, 1.51, .5)], X, .012, .009)

def master(k, s, names):
    """Noah's end: a ball in the wall, a counterweight, a bent steel arm and a grip with a trigger."""
    p = lambda a, b, c=0: hp(k, a, b, c); q = p(s * 1.30, .42, .05); m.add(lathe([(0, -.06), (.15, -.06), (.15, .02), (.125, .05), (.085, .06), (.075, .03), (0, .03)], 44, .008), 'steel', q, R=look(X)); [m.bolts([q + F @ [math.cos(t) * .128, math.sin(t) * .128, .03]], X, .012, .009) for t in np.arange(8) / 8 * tau]
    n = f'mv_handle_{names}'; m.part(n, q + X * .05); m.add(ball(.072, 28, 16), 'gun', q + X * .05); a0, a1, a2, a3 = q + X * .05, q + F @ [s * .02, .02, .22], p(s * .98, -.04, .36), p(s * .60, -.30, .40)
    m.add(tube([a0, a1, a2, a3], .019, 14, .10, 8), 'steel'); m.add(tube([a1 + F @ [0, .0, -.05], a1, a2 + (a1 - a2) * .1], .027, 14, .08), 'pale'); m.add(lathe([(0, -.05), (.05, -.05), (.055, -.04), (.055, .04), (.05, .05), (0, .05)], 28, .006), 'dark', a1 + F @ [0, .09, .0], R=look(F @ [s, 0, 0])); m.add(tube([a1, a1 + F @ [0, .09, 0]], .014, 10, 0), 'steel')
    m.add(lathe([(0, -.03), (.034, -.03), (.034, .03), (0, .03)], 24, .005), 'brass', a3, R=look(F @ [0, .25, 1])); gd = unit(F @ np.array([-s * .10, .97, .22])); gp = a3 + F @ [-s * .035, -.02, .005]; Q = look(gd)
    m.add(warp(lathe([(0, -.075), (.016, -.075), (.021, -.066), (.019, -.035), (.0225, -.012), (.0195, .012), (.022, .036), (.017, .062), (.012, .072), (0, .072)], 22, .004), lambda V: V * [1, 1, 1.22]), 'rubber', gp, R=Q); m.add(lathe([(.0, -.086), (.024, -.086), (.026, -.078), (.024, -.072), (0, -.072)], 22, .003), 'steel', gp, R=Q)
    m.add(tube([gp + Q @ [0, .055, .012], gp + Q @ [0, .05, .052], gp + Q @ [0, -.02, .055], gp + Q @ [0, -.05, .02]], .0045, 8, .02), 'steel'); m.add(prism([(-.006, -.02), (.006, -.02), (.008, .02), (-.004, .02)], .012, .003), 'brass', gp + Q @ [0, .016, .034], R=Q @ rotm(0, 90, 0)); m.add(lathe([(0, 0), (.008, 0), (.008, .006), (0, .006)], 14, .002), 'amber', gp + Q @ [0, .074, 0], R=Q); m.body()
    m.add(hose([q + F @ [s * .05, -.10, .02], q + F @ [s * .16, -.24, .10], q + F @ [s * .10, -.52, .06], p(s * 1.34, -.60, .06)], .012, 40), 'rubber'); return gp, Q

def slave(k, s, tag, S, E, W0, tip):
    """The cell's end: shoulder, elbow, wrist, two jaws. Each joint is its own part so the game can pose it."""
    p = lambda v: hp(k, v[0] * s, v[1], v[2]); S, E, W0, tip = map(p, (S, E, W0, tip)); n = lambda i: f'mv_arm{"" if k == 0 else "2"}_{tag}_{i}'; m.add(lathe([(0, 0), (.13, 0), (.13, .02), (.09, .05), (.08, .11), (0, .11)], 40, .007), 'steel', S + X * .10, R=look(-X))
    def limb(a, b, r0, r1, mat):
        d = unit(b - a); ln = np.linalg.norm(b - a); Q = look(d); m.add(lathe([(0, .04), (r0, .04), (r0 * 1.12, .06), (r0 * 1.12, .10), (r0, .12), (r0 * .92, ln * .55), (r0 * 1.02, ln * .56), (r0 * 1.02, ln * .60), (r1, ln * .62), (r1, ln - .05), (0, ln - .05)], 28, .004), mat, a, R=Q); m.add(band(r0 * 1.03, .006, .012, 28, .002), 'brass', a + d * ln * .30, R=Q)
        side = Q @ [1, 0, 0]; m.add(tube([a + side * r0 * 1.5 + d * .10, a + side * r0 * 1.7 + d * ln * .3, a + side * r1 * 1.9 + d * ln * .7, a + side * r1 * 1.5 + d * (ln - .06)], .0065, 8, .05), 'steel'); m.add(tube([a - side * r0 * 1.4 + d * .12, a - side * r0 * 1.5 + d * ln * .5, a - side * r1 * 1.4 + d * (ln - .07)], .005, 7, .05), 'copper')
    def joint(c, ax, rr, w): Q = look(ax); m.add(lathe([(0, -w), (rr * .8, -w), (rr, -w * .8), (rr, w * .8), (rr * .8, w), (0, w)], 32, .005), 'gun', c, R=Q); [m.add(lathe([(0, 0), (rr * .55, 0), (rr * .5, .008), (0, .008)], 24, .002), 'brass', c + ax * w * e, R=look(ax * e)) for e in (-1, 1)]
    ax1 = unit(np.cross(E - S, W0 - E)); m.part(n(1), S); m.add(ball(.062, 28, 16), 'gun', S); limb(S, E, .036, .030, 'steel'); joint(E, ax1, .046, .036); m.part(n(2), E, parent=n(1)); limb(E, W0, .030, .022, 'steel'); joint(W0, ax1, .034, .028)
    m.part(n(3), W0, parent=n(2)); d = unit(tip - W0); Q = look(d, ax1); ln = np.linalg.norm(tip - W0); m.add(lathe([(0, .02), (.026, .02), (.028, .03), (.028, .075), (.02, .085), (0, .085)], 24, .003), 'graphite', W0, R=Q); m.add(prism(octo(.070, .026, .006), .034, .004), 'steel', W0 + d * .095, R=Q)
    for e, jn in ((-1, 'a'), (1, 'b')):
        jp = W0 + Q @ np.array([e * .024, .100, 0]); m.part(f'mv_jaw{"" if k == 0 else "2"}_{tag}_{jn}', jp, parent=n(3)); pr = [(0, 0), (e * .016, .012), (e * .020, .045), (e * .004, ln - .118), (-e * .006, ln - .100), (-e * .006, ln - .13), (e * .006, .05), (-e * .002, .02)]; m.add(prism(pr if e < 0 else pr, .016, .003, 2), 'steel', jp, R=Q); m.add(prism([(-e * .0065, ln - .135), (-e * .002, ln - .135), (-e * .002, ln - .102), (-e * .0065, ln - .102)], .014, .001, 1), 'rubber', jp, R=Q); m.add(lathe([(0, -.012), (.007, -.012), (.007, .012), (0, .012)], 14, .002), 'brass', jp, R=Q @ look(Z))
    m.body()
    for nm, v in (('s', S), ('e', E), ('w', W0), ('t', tip)): m.mark(f'arm{"" if k == 0 else "2"}_{tag}_{nm}', v)

for k in range(2):
    cell(k); frame(k)
    for s, tag in ((-1, 'l'), (1, 'r')):                  # his left hand is towards the stern
        gp, Q = master(k, s, tag if k == 0 else tag + '2')
        if k == 0: m.mark(f'hand_lab_{tag}', gp + F @ [0, 0, .045], (20, 90, s * 8))
    if k == 0: slave(0, -1, 'l', (1.30, .42, -.66), (.94, .62, -1.14), (.40, .04, -1.22), (.17, -.24, -1.28)); slave(0, 1, 'r', (1.30, .42, -.66), (.98, .48, -1.20), (.46, -.02, -1.34), (.20, -.26, -1.31))
    else: slave(1, -1, 'l', (1.30, .42, -.66), (1.10, -.02, -1.04), (.62, .40, -1.30), (.50, .14, -1.34)); slave(1, 1, 'r', (1.30, .42, -.66), (.96, .60, -1.16), (.52, .20, -1.42), (.42, -.10, -1.44))
# a bell jar with something under it, in the second cell
st = hp(1, 0, -.46, -1.30); m.add(lathe([(.150, 0), (.156, 0), (.156, .20), (.12, .29), (.06, .325), (0, .333)], 48, .006), 'glass', st); m.add(ball(.016, 14, 8), 'brass', st + Y * .345); m.add(crumple(subdivide(rbox(.13, .10, .11, .03, 3), 1), .035, 9, 4), 'soil', st + Y * .055); [m.add(crumple(ball(1, 14, 10, .02 + i * .006, .035 + i * .012, .02 + i * .005), .012, 30, i), 'foil', st + [math.cos(i * 2.2) * .045, .085 + i * .012, math.sin(i * 2.2) * .04], rot=(i * 21, i * 60, 20)) for i in range(4)]
# pilasters between and beside the windows, lamps in their feet, pipes over the top
for z in (2.02, 8.0, 13.98):
    q = np.array([XF, 0, z]); wd = .92 if z == 8 else .5; m.add(prism([(-wd / 2, 0), (wd / 2, 0), (wd / 2, 3.3), (-wd / 2, 3.3)], .36, .02, 3), 'graphite', q + X * .06, R=F); m.panel(wd * .78, .86, q + [.24, 1.62, 0], R=F, t=.03, mat='pale', c=.10, inset=.05, amber=.35 if z == 8 else 0); m.panel(wd * .78, .60, q + [.24, .78, 0], R=F, t=.026, mat='graphite', c=.08); m.panel(wd * .78, .50, q + [.24, 2.44, 0], R=F, t=.026, mat='graphite', c=.08); m.add(prism(octo(wd, .30, .05), .42, .014), 'dark', q + [.12, .16, 0], R=F); m.lamp(q + [.36, .19, 0], -90)
    for i, a in enumerate((-.05, .05)): m.pipe([q + [.26, 2.7, a], q + [.26, 3.0, a], q + [-.2, 3.15 + i * .1, a], q + [-1.2, 3.2 + i * .1, a]], .026, 'brass' if i else 'steel', .09, 1)
for k_, (y, x, rr, mt) in enumerate(((3.20, .10, .06, 'foil'), (3.22, .28, .035, 'brass'), (3.10, .22, .025, 'steel'), (3.42, .20, .09, 'foil'))): m.add(tube([(XF + x, y, .1), (XF + x, y, 15.9)], rr, 16, 0), mt)
m.add(rbox(1.2, .1, 12.3, .02), 'dark', (XF - .40, 3.4, 8)); m.add(rbox(.1, 1.0, 12.3, .02), 'dark', (XF - .2, 3.5, 8))
# the case carrier on its rail
m.add(rail([(XF + .36, 2.93, .3), (XF + .36, 2.93, 15.7)], .05, .07, .01, 0), 'steel'); [m.add(rbox(.32, .05, .07, .01), 'graphite', (XF + .20, 2.97, z)) for z in np.arange(1.0, 15.5, 1.4)]
cp = np.array([XF + .36, 2.86, 8.0]); m.part('mv_carrier', cp); m.add(prism(octo(.20, .10, .025), .11, .010, 3), 'pale', cp - Y * .02, R=F); [m.add(lathe([(0, -.014), (.026, -.014), (.026, .014), (0, .014)], 20, .003), 'steel', cp + [dx, .055, dz], R=look(X)) for dx in (-.035, .035) for dz in (-.06, .06)]; m.add(tube([cp - Y * .07, cp - Y * .16], .010, 10, 0), 'steel'); m.add(lathe([(0, -.16), (.052, -.16), (.054, -.17), (.054, -.19), (0, -.19)][::-1], 26, .003), 'gun', cp); m.add(lathe([(.044, -.19), (.044, -.29)][::-1], 26, 0), 'glass', cp); m.add(lathe([(0, -.31), (.050, -.31), (.052, -.30), (.052, -.288), (0, -.288)], 26, .003), 'gun', cp); m.add(crumple(ball(.024, 12, 8), .012, 40, 3), 'leather', cp - Y * .25); m.body(); m.mark('rail_a', cp * [1, 1, 0] + [0, 0, 1.2]); m.mark('rail_b', cp * [1, 1, 0] + [0, 0, 14.8])
sealwall(m, 1, 0, L, 4.6); sealwall(m, -1, 0, L, 4.6); lid(m, 0, L, 4.2); [m.add(rbox(3.2, 6, .1, .02), 'dark', (XF - 1.9, .8, z)) for z in (3.38, 6.62, 9.38, 12.62)]
r.lamps([(1, 1.7), (1, 6.4), (1, 9.8), (1, 14.2)])
aim(m, 'spot_a', (.55, 2.62, 3.6), hp(0, -.55, .3), energy=1.6, range=4, angle=40, color='#ffdcb4'); aim(m, 'spot_b', (.55, 2.62, 12.4), hp(1, 0, -.4, .3), energy=1.3, range=4, angle=40, color='#ffdcb4')
for z in (3.6, 12.4): m.add(lathe([(0, .10), (.05, .10), (.06, .0), (.05, .0), (.04, .02), (0, .02)], 24, .004), 'graphite', (.55, 2.62, z)); m.add(face(.045), 'glow_lamp', (.55, 2.632, z), R=look(-Y)); m.add(tube([(.55, 2.7, z), (.55, 3.0, z), (.8, 3.3, z)], .014, 8, .06), 'dark')
m.mark('probe_a', (0, 1.8, 8), size=[8, 6, 16]); m.mark('snd_lab', hp(0, 0, -.3, -.6), cue='hum_lab', db=-4, range=13)
m.mark('use_lab', (XF + 1.02, 0, WZ[0]), (0, 90, 0), label='Work at the window'); m.mark('view_lab', hp(0, 0, .10, .93), (-9, 90, 0)); m.mark('hand_lab', hp(0, .5, -.36, .42), (0, 90, 0)); m.mark('use_lab_2', (XF + 1.02, 0, WZ[1]), (0, 90, 0), label='Look in')
P = lambda z, side, y, x=0: r.at(r.z_to_s(z), side * (r.w / 2 + x), y)
crawlways(m, [(*P(z, 1, .36, .12), 'wall') for z in (.8, 3.4, 6.2, 9.0, 11.8, 14.8)]); crawlways(m, [(XF + .30, 3.02, z, 'ceiling') for z in (2.2, 5.0, 8.0, 11.0, 13.8)])
m.save()

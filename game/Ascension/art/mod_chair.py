"""Noah's chair. It rides a rail, turns to face the glass, and folds its controls in around him. Faces -z; origin on the rail."""
from parts_bow import *
from parts_bow import _head, _scr
from parts_lead import knob
m = Mod('chair', 0, 77); g = m.rng; Y = np.array([0, 1., 0])
# ---- carriage on the rail
m.add(prism(octo(.98, 1.16, .20), .10, .018, 3), 'graphite', (0, .13, 0), rot=(-90, 0, 0)); m.add(prism(octo(.86, 1.02, .18), .05, .012, 3), 'pale', (0, .195, 0), rot=(-90, 0, 0)); m.add(prism(octo(.60, .74, .14), .03, .008, 2), 'graphite', (0, .23, 0), rot=(-90, 0, 0))
for sx in (-1, 1):
    m.add(rail([(sx * .47, .13, -.44), (sx * .47, .13, .44)], .05, .07, .014, 0), 'steel'); m.add(rbox(.012, .012, .62, .003), 'glow_amber', (sx * .497, .13, 0))
    for sz in (-1, 1):
        p = np.array([sx * .36, .062, sz * .40]); m.add(prism(octo(.17, .10, .025), .24, .014, 3), 'gun', p + [0, .03, 0]); m.add(lathe([(0, -.05), (.040, -.05), (.046, -.044), (.046, .044), (.040, .05), (0, .05)], 28, .004), 'steel', p + [0, -.010, sz * .06], R=look((1, 0, 0))); m.add(lathe([(0, 0), (.026, 0), (.026, .02), (0, .02)], 20, .004), 'brass', p + [sx * .083, .03, 0], R=look((sx, 0, 0))); m.bolts([p + [sx * .083, .03, d] for d in (-.075, .075)], (sx, 0, 0), .010, .006)
        m.panel(.24, .20, (sx * .27, .222, sz * .34), rot=(-90, 0, 0), mat='graphite', t=.012, c=.04, amber=.4 if sx * sz > 0 else 0)
for sz in (-1, 1): m.vent(.34, .08, (0, .13, sz * .582), rot=(0, 0 if sz > 0 else 180, 0)); m.pipe([(-.30, .20, sz * .50), (-.30, .26, sz * .40), (-.16, .27, sz * .30)], .016, 'brass', .04)
# turning ring, column and bellows
m.add(lathe([(0, .22), (.30, .22), (.32, .235), (.32, .285), (.30, .30), (0, .30)], 72, .008), 'steel'); m.add(band(.325, .02, .02, 72, .005), 'gun', (0, .262, 0)); m.bolts([(math.cos(a) * .275, .30, math.sin(a) * .275) for a in np.linspace(0, tau, 16, endpoint=False)], Y, .011, .007); m.add(band(.24, .012, .008, 72, .002), 'glow_amber', (0, .302, 0))
m.part('mv_seat', (0, .30, 0)); m.add(lathe([(0, .30), (.21, .30), (.22, .315), (.22, .33), (.12, .345), (.12, .50), (0, .50)], 56, .008), 'gun')
for i in range(6): m.add(band(.165 - i * .002, .04, .022, 48, .010), 'rubber', (0, .345 + i * .021, 0))
m.add(prism(octo(.42, .46, .08), .05, .014, 3), 'graphite', (0, .478, .02), rot=(-90, 0, 0))
# ---- shell, swept along the line of the body
B = [(-.36, .43), (-.30, .465), (-.10, .475), (.12, .468), (.25, .50), (.33, .64), (.385, .86), (.425, 1.10), (.445, 1.30), (.44, 1.47), (.405, 1.57)]; P, _ = fillet([(0, y, z) for z, y in B], .12, 5); d, n, s = frames(P); L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]); LT = L[-1]
def on(q, x=0, up=0): i = np.clip(np.searchsorted(L, q) - 1, 0, len(P) - 2); t = (q - L[i]) / (L[i + 1] - L[i] + 1e-9); p = P[i] * (1 - t) + P[i + 1] * t; nn = unit(n[i] * (1 - t) + n[i + 1] * t); return p + np.array([1, 0, 0]) * x + nn * up, nn, unit(d[i] * (1 - t) + d[i + 1] * t)
def shellpart(q0, q1, pr, mat, k=40, b=.012): Q = [on(q)[0] for q in np.linspace(q0, q1, k)]; O, ow = fillet(pr, b, 3, True); d0 = unit(np.gradient(np.array(Q), axis=0)[0]); O = np.stack([-O[:, 1], O[:, 0]], 1) if abs(d0[1]) >= .9 else O; m.add(sweep(O, Q, False, ow), mat)      # a path that starts upright gets its outline turned a quarter
shellpart(.02, LT, [(-.335, .115), (-.355, .115), (-.375, -.01), (-.31, -.075), (-.20, -.10), (.20, -.10), (.31, -.075), (.375, -.01), (.355, .115), (.335, .115), (.325, .02), (.26, -.03), (-.26, -.03), (-.325, .02)], 'pale', 60, .014)
for sx in (-1, 1): m.add(tube([on(q, sx * .347, .118)[0] for q in np.linspace(.03, LT - .02, 60)], .013, 12, 0), 'steel')
for q0, q1, w in ((.10, .52, .40), (.60, .98, .44), (1.02, 1.36, .40), (1.40, LT - .06, .30)): shellpart(q0, q1, [(-w / 2 - .03, -.085), (-w / 2, -.125), (w / 2, -.125), (w / 2 + .03, -.085)], 'graphite', 24, .010); [m.bolts([on(q, x, -.126)[0]], -on(q)[1], .011, .007) for q in (q0 + .035, q1 - .035) for x in (-w / 2 + .04, w / 2 - .04)]
m.add(rail([on(q, 0, -.145)[0] for q in np.linspace(.14, .985, 36)], .10, .05, .014, 0), 'gun'); [m.add(prism(octo(.125, .075, .018), .060, .008, 2), 'graphite', on(q, 0, -.142)[0], R=np.column_stack([[1., 0, 0], on(q)[2], -on(q)[1]]) if np.linalg.det(np.column_stack([[1., 0, 0], on(q)[2], -on(q)[1]])) > 0 else np.column_stack([[-1., 0, 0], on(q)[2], -on(q)[1]])) for q in (.985,)]; m.pipe([on(q, .16, -.140)[0] for q in np.linspace(.62, LT - .25, 9)], .012, 'brass', .05); m.pipe([on(q, -.16, -.140)[0] for q in np.linspace(.62, LT - .25, 9)], .012, 'steel', .05)
def rear(q, x=0, up=-.127): p, nn, dd = on(q, x, up); return F(m, p, R=np.column_stack([unit(np.cross(dd, -nn)), dd, -nn]))
f = rear(1.19); t = tray(f, .27, .20, (0, .02, -.001), c=.018); display(t, .12, .075, 'rows', (-.045, .026, .006), 'gun'); [dial(t, .024, (.072, .050 - i * .058, .006)) for i in range(2)]; [jewel(t, (-.092 + i * .022, -.050, .006), .0052, i != 3, 'glow_amber' if i != 4 else 'glow_white') for i in range(5)]; [toggle(t, (.010 + i * .022, -.052, .006), i % 2 == 0, .8) for i in range(3)]
f = rear(.79); f.vent(.24, .12, (0, .03, .002)); [f.add(_head(.009), 'steel', (x * .165, y, .0), R=LZ) for x in (-1, 1) for y in (-.10, .12)]
f = rear(LT - .115, 0, -.104); f.add(tube([(-.105, 0, 0), (-.105, 0, .055), (.105, 0, .055), (.105, 0, 0)], .0095, 14, .03), 'chrome'); [f.add(lathe([(.0095, 0), (.022, 0), (.022, .006), (.014, .012), (.0095, .012)], 22, .001), 'gun', (x, 0, .001), R=LZ) for x in (-.105, .105)]
for sx in (-1, 1):
    m.add(rail([on(q, sx * .247, -.0905)[0] for q in np.linspace(.66, LT - .22, 40)], .005, .007, .001, 0), 'glow_amber'); m.add(rail([on(q, sx * .247, -.0890)[0] for q in np.linspace(.65, LT - .21, 40)], .006, .016, .001, 0), 'gun')
    for q in (.56, 1.00, 1.38): f = rear(q, sx * .285, -.081); f.R = f.R @ rotm(0, -sx * 14, 0); f.add(prism(octo(.030, .075, .006), .014, .003), 'gun'); f.add(rbox(.012, .046, .012, .003), 'steel', (0, .004, .010), rot=(9, 0, 0)); [f.add(_scr(.0050), 'steel', (0, y, .008), R=LZ) for y in (-.030, .031)]
    m.add(tube([on(q, sx * .335, .02 + .06 * math.sin((q - .3) * 2.6))[0] + [sx * .036, 0, 0] for q in np.linspace(.42, LT - .30, 26)], .0065, 8, 0), 'rubber'); [m.add(prism(octo(.022, .030, .005), .018, .003), 'gun', on(q, sx * .335, .02 + .06 * math.sin((q - .3) * 2.6))[0] + [sx * .038, 0, 0], rot=(0, 90, 0)) for q in (.62, .95, 1.26)]
for sx in (-1, 1):
    for q in (.75, 1.12): p, nn, dd = on(q, sx * .372, .03); m.add(lathe([(0, 0), (.05, 0), (.05, .012), (.036, .022), (0, .022)], 32, .004), 'brass', p, R=look((sx, 0, 0))); m.add(lathe([(0, .02), (.020, .02), (.020, .030), (0, .030)], 20, .003), 'steel', p, R=look((sx, 0, 0)))
# ---- upholstery: ribbed leather, thick at the edges, stitched between the ribs
def cush(q, w, h, t, x=0, up=.01, puff=.3, tilt=0): p, nn, dd = on(q, x, up); R = np.column_stack([unit(np.cross(dd, nn)), dd, nn]) @ rotm(0, tilt, 0); pw = pillow(w, h, t, puff); pw.W = np.clip((pw.V[:, 2] / max(1e-6, pw.V[:, 2].max()) - .62) / .38, 0, 1).astype(np.float32) * .85; m.add(pw, 'leather', p, R=R)
stitch = rbox(.0026, .0115, .0024, .0008, 1); thread = lambda q, x, up, along=True: (lambda e: m.add(stitch, 'cloth', e[0], R=np.column_stack([unit(np.cross(e[2], e[1])), e[2], e[1]]) @ (np.eye(3) if along else rotm(0, 0, 90)), rnd=.9))(on(q, x, up))
q = .07
while q < LT - .36: cush(q + .052, .46, .112, .105, 0, .012); (m.add(tube([on(q + .108, x, .012)[0] for x in np.linspace(-.20, .20, 5)], .0035, 6, 0), 'cloth')); q += .105
q = .07
while q < LT - .36:                                      # two rows of stitches along every furrow
    [thread(q + .108 + d, x, .0345 - abs(x) * .012, False) for d in (-.0125, .0125) for x in np.arange(-.186, .187, .0186)]; q += .105
cush(LT - .19, .36, .22, .13, 0, .03); cush(LT - .19, .22, .15, .10, 0, .07)
for sx in (-1, 1):
    pr = [(-.045, -.03), (.03, -.04), (.055, .03), (.045, .10), (.0, .125), (-.04, .08)]; Q = [on(q, sx * .275, .0)[0] for q in np.linspace(.05, LT - .33, 46)]; O, _ = fillet([(x * sx, y) for x, y in pr], .03, 5, True); bl = sweep(O, Q); bl.W = np.tile(np.clip((O[:, 1] - .07) / .05, 0, 1) * .8, len(Q)).astype(np.float32) if len(bl.V) == len(O) * len(Q) else np.concatenate([np.tile(np.clip((O[:, 1] - .07) / .05, 0, 1) * .8, len(Q)), np.zeros(len(bl.V) - len(O) * len(Q))]).astype(np.float32); m.add(bl, 'leather'); [thread(q, sx * x, u) for x, u in ((.2545, .1035), (.2985, .1130)) for q in np.arange(.08, LT - .36, .0190)]; m.add(tube([on(q, sx * .240, .085)[0] for q in np.linspace(.07, LT - .36, 46)], .004, 6, 0), 'cloth')
# headrest wings with small lamps
for sx in (-1, 1): p, nn, dd = on(LT - .16, sx * .30, .10); R = np.column_stack([unit(np.cross(dd, nn)), dd, nn]) @ rotm(0, -sx * 26, 0); m.add(prism(octo(.10, .30, .03), .05, .012, 3), 'pale', p, R=R); m.add(pillow(.085, .24, .06), 'leather', p + R @ [-.0, 0, .025], R=R); m.add(rbox(.006, .14, .010, .002), 'glow_amber', p + R @ [sx * .052, 0, .0], R=R)
# legs and foot plate
for sx in (-1, 1): m.add(rail([(sx * .24, .42, -.30), (sx * .25, .30, -.46), (sx * .24, .20, -.60), (sx * .22, .17, -.80)], .05, .06, .012, .08), 'graphite')
m.add(pillow(.42, .20, .09), 'leather', (0, .335, -.425), R=np.column_stack([[1, 0, 0], unit([0, -.62, -.78]), unit([0, .78, -.62])])); m.add(plate(.52, .30, .035, .05, .008), 'gun', (0, .185, -.72), rot=(-78, 0, 0)); [m.add(rbox(.44, .008, .016, .003), 'steel', (0, .206 + i * .006, -.62 - i * .042)) for i in range(6)]; m.add(tube([(-.24, .235, -.86), (.24, .235, -.86)], .018, 14, 0), 'steel')
# ---- arm rests
for sx in (-1, 1):
    m.part('mv_seat'); m.add(rail([(sx * .40, .56, .22), (sx * .42, .70, .20), (sx * .42, .745, .10), (sx * .42, .745, -.18)], .07, .07, .016, .07), 'graphite'); m.add(pillow(.10, .36, .06), 'leather', (sx * .42, .785, -.02), R=np.column_stack([[1, 0, 0], [0, 0, -1], [0, 1, 0]])); m.add(lathe([(0, -.05), (.05, -.05), (.055, -.045), (.055, .045), (.05, .05), (0, .05)], 32, .005), 'steel', (sx * .42, .72, -.24)); m.add(lathe([(0, .05), (.03, .05), (.03, .062), (0, .062)], 24, .004), 'brass', (sx * .42, .72, -.24)); m.bolts([(sx * .461, .66, .205), (sx * .461, .60, .215)], (sx, 0, 0), .010, .006)
    m.part(f'mv_arm_{"r" if sx > 0 else "l"}', (sx * .42, .72, -.24), parent='mv_seat')
    m.add(rail([(sx * .42, .70, -.24), (sx * .43, .70, -.34), (sx * .36, .72, -.46), (sx * .34, .74, -.62)], .055, .07, .014, .07), 'gun'); T = rotm(0, sx * 8, 0) @ rotm(16, 0, 0); c = np.array([sx * .335, .785, -.52]); put = lambda x, y, z, T=T, c=c: c + T @ np.array([x, y, z], float)
    m.add(prism([(-.105, -.03), (.105, -.03), (.12, .0), (.112, .024), (-.112, .024), (-.12, .0)], .40, .008, 3), 'graphite', c, R=T); m.add(prism(octo(.20, .37, .02), .008, .003), 'dark', put(0, .025, 0), R=T @ rotm(-90, 0, 0)); [m.add(rail([put(x, .030, -.19), put(x, .030, .19)], .010, .014, .003, 0), 'steel') for x in (-.108, .108)]; m.add(rbox(.20, .006, .006, .002), 'glow_amber', put(0, .012, .202), R=T); m.pipe([put(-sx * .06, -.03, .12), put(-sx * .06, -.08, .16), (sx * .42, .66, -.30)], .010, 'rubber', .05, ends=False)
    pf = F(m, put(0, .0292, 0), R=T @ rotm(-90, 0, 0), part=m.cur); [pf.add(_scr(.0048), 'steel', (x * .088, y * .172, 0), R=LZ) for x in (-1, 1) for y in (-1, 1)]; pf.add(tick(.17, .0016), 'pale', (0, .1605, .0004), wear=0)
    m.add(extrude(np.array([(-.012, 0), (.012, 0), (.012, .005), (.006, .010), (-.006, .010), (-.012, .005)]), put(-.102, .004, .206), put(.102, .004, .206), T @ [0, 0, 1.]), 'leather'); [m.add(_scr(.0060), 'brass', put(e * .1165, .010, z), R=T @ look((e, 0, 0))) for e in (-1, 1) for z in (-.15, 0, .15)]
    if sx > 0: display(pf, .110, .026, 'level', (-.020, .146, 0), 'gun'); [jewel(pf, (.066, .158 - i * .020, 0), .0050, i != 1, 'glow_amber' if i else 'glow_white') for i in range(3)]; [pf.add(tick(.0014, .012), 'pale', (-.072 + i * .013, -.012, .0002), wear=0) for i in range(9)]
    if sx < 0:                                          # left: speed lever, two displays, keys
        m.add(rbox(.016, .004, .20, .002, 1), 'black', put(.055, .030, .02), R=T); m.add(prism(octo(.055, .24, .01), .006, .002), 'gun', put(.055, .028, .02), R=T @ rotm(-90, 0, 0)); [m.add(rbox(.012, .002, .0025, .0008, 1), 'glow_amber' if i % 4 == 0 else 'pale', put(.078, .031, .115 - i * .012), R=T) for i in range(17)]
        m.add(quad(.10, .085), 'scr_wave', put(-.045, .0302, -.115), R=T @ rotm(-90, 0, 0)); m.add(quad(.10, .085), 'scr_bars', put(-.045, .0302, -.012), R=T @ rotm(-90, 0, 0)); [m.add(prism(octo(.112, .097, .006), .004, .0015), 'steel', put(-.045, .0275, z), R=T @ rotm(-90, 0, 0)) for z in (-.115, -.012)]
        for i in range(3):
            for j in range(3): m.add(rbox(.022, .010, .020, .003), 'pale' if (i + j) % 3 else 'amber', put(-.078 + i * .032, .033, .075 + j * .032), R=T)
        m.part('mv_lever', put(.055, .0, .09), parent='mv_arm_l'); m.add(tube([put(.055, .02, .09), put(.055, .10, .085)], .008, 12, 0), 'steel'); m.add(prism(octo(.085, .032, .008), .034, .008, 3), 'gun', put(.055, .108, .085), R=T); m.add(rbox(.088, .006, .008, .002), 'glow_amber', put(.055, .118, .068), R=T); m.mark('hand_lever', put(.055, .13, .085), (0, 0, 0))
    else:                                               # right: the two guarded switches
        for k, (z, nm) in enumerate(((.085, 'a'), (-.07, 'b'))):
            m.part('mv_arm_r'); m.add(prism(octo(.105, .115, .014), .012, .004), 'gun', put(-.02, .030, z), R=T @ rotm(-90, 0, 0)); m.add(band(.030, .006, .006, 36, .0015), 'glow_amber' if k == 0 else 'glow_white', put(-.02, .038, z), R=T); m.add(lathe([(0, 0), (.018, 0), (.018, .010), (.011, .014), (0, .014)], 24, .002), 'steel', put(-.02, .036, z), R=T); [m.add(rbox(.105, .002, .010, .001, 1), 'amber', put(-.02, .0365, z + e), R=T) for e in (-.049, .049)]
            m.part('mv_switch_' + nm, put(-.02, .044, z), parent='mv_arm_r'); m.add(tube([put(-.02, .044, z), put(-.02, .078, z + .010)], .0055, 12, 0), 'steel'); m.add(lathe([(0, 0), (.009, .003), (.0095, .012), (0, .017)], 16, .002), 'amber', put(-.02, .074, z + .0095), R=T)
            m.part('mv_guard_' + nm, put(-.02, .042, z - .052), parent='mv_arm_r'); w = .094; pr = [(-.050, 0), (.052, 0), (.054, .012), (.046, .052), (.030, .062), (-.034, .062), (-.050, .044)]
            for e in (-1, 1): m.add(prism([(zz, y) for zz, y in pr], .004, .0015), 'amber' if k == 0 else 'steel', put(-.02 + e * w / 2, .042, z), R=T @ rotm(0, -90, 0))
            for i in range(7): t = i / 6; zz, yy = np.interp(t, [0, .25, .8, 1], [.054, .044, -.036, -.050]), np.interp(t, [0, .25, .8, 1], [.014, .056, .062, .046]); m.add(rbox(w, .005, .008, .002), 'amber' if k == 0 else 'steel', put(-.02, .042 + yy, z + zz), R=T)
            m.add(lathe([(0, -.054), (.007, -.054), (.007, .054), (0, .054)], 14, .002), 'steel', put(-.02, .046, z - .052), R=T @ look((1, 0, 0)))
            m.mark('hand_' + ('launch' if k == 0 else 'cross'), put(-.02, .10, z), (0, 0, 0)); aim(m, 'view_' + ('launch' if k == 0 else 'cross'), put(-.10, .36, z + .30), put(-.02, .05, z))
        m.part('mv_arm_r'); [m.add(knob(.012, .018), 'brass', put(.068, .029, .13 - i * .045), R=T) for i in range(6)]
# ---- the low dash: three displays on a curved bar that rises in front of the knees
m.part('mv_dash', (0, .26, -.62), parent='mv_seat'); [m.add(rail([(sx * .20, .26, -.62), (sx * .25, .48, -.74), (sx * .24, .70, -.80)], .035, .05, .010, .08), 'gun') for sx in (-1, 1)]; bar = [(x, .70 - .10 * (x / .42) ** 2 * 0 + .0, -.88 + .22 * (x / .46) ** 2) for x in np.linspace(-.46, .46, 25)]; m.add(rail(bar, .05, .035, .010, 0), 'graphite'); m.add(tube([(x, y + .022, z + .02) for x, y, z in bar], .004, 8, 0), 'glow_amber')
for x, w, kind in ((-.30, .22, 'scr_bars'), (0, .32, 'scr_orbit'), (.30, .22, 'scr_wave')):
    z = -.88 + .22 * (x / .46) ** 2; R = rotm(0, -x * 62, 0) @ rotm(-34, 0, 0); p = np.array([x, .765, z + .01]); m.add(prism(octo(w + .022, .145, .02), .018, .005, 3), 'graphite', p - R @ [0, 0, .010], R=R); m.add(quad(w, .12), kind, p + R @ [0, 0, .0002], R=R); m.add(prism(octo(w * .6, .08, .012), .02, .005), 'gun', p - R @ [0, 0, .026], R=R); m.bolts([p + R @ [e * (w / 2 + .004), -.064, 0] for e in (-1, 1)], R @ [0, 0, 1], .004, .002)
m.body(); m.mark('eye', (0, 1.33, .10)); m.mark('stand', (0, 0, -1.05)); m.mark('omni_dash', (0, .86, -.62), energy=.16, range=1.3, color='#ffb060'); m.save(rays=32)

"""The Descender: a rugged lander about 7 m long. Forward -Z, origin on the ground under its middle, legs down.
Fit variants are parts to switch: mv_fit_armour, mv_fit_drill, mv_fit_tanks. Moving: mv_leg1..4 (fold up about their hinge), mv_wing_p, mv_wing_s, mv_ramp, mv_dish."""
from ext_lib import *
m = ModX('descender', 'props', 4, reach=1.1, lift=.01); Y0 = 1.32; B = 'body'
def keys(k): return lambda z: spline(k, z)
W = keys([(-3.5, .60), (-3.0, 1.10), (-2.0, 1.66), (-.6, 2.02), (1.2, 2.14), (2.6, 1.96), (3.4, 1.62)]); HT = keys([(-3.5, .16), (-3.0, .44), (-2.0, .86), (-.8, 1.12), (1.2, 1.18), (2.6, 1.06), (3.4, .78)]); HB = keys([(-3.5, -.34), (-2.8, -.60), (-1.6, -.78), (0, -.84), (2.0, -.82), (3.4, -.56)])
SEC = [(-.50, -1.0), (.50, -1.0), (.86, -.62), (1.0, -.06), (.90, .42), (.56, .88), (.26, 1.0), (-.26, 1.0), (-.56, .88), (-.90, .42), (-1.0, -.06), (-.86, -.62)]     # x share, y share (up from the belt line, down to the belly)
def pt(i, z, off=0.):
    x, y = SEC[i % 12]; p = np.array([x * float(W(z)), Y0 + (y * float(HT(z)) if y > 0 else -y * float(HB(z))), z]); 
    return p
def face(i, z0, z1, u0=0., u1=1.): a, b, c, d = pt(i, z0), pt(i, z1), pt(i + 1, z1), pt(i + 1, z0); return np.array([a + (d - a) * u0, b + (c - b) * u0, b + (c - b) * u1, a + (d - a) * u1])
def out(q): n = np.cross(q[2] - q[0], q[3] - q[1]); c = q.mean(0) - [0, Y0, q.mean(0)[2]]; return q if n @ c > 0 else q[::-1]
zs = [-3.5, -3.05, -2.35, -1.55, -.75, .05, .95, 1.85, 2.65, 3.4]
# inner skin and armour: heavy tiles below, painted plates above
S = np.array([[pt(i, z) * [1, 1, 1] - np.array([0, 0, 0]) for i in range(12)] for z in np.linspace(-3.45, 3.36, 16)]); c = np.array([0, Y0, 0]); S2 = (S - c) * [.955, .955, 1] + c; m.add(loft(S2), 'dark')
for a, b in zip(zs, zs[1:]):
    for i in range(12):
        up = 3 <= i <= 9 and i not in (9,); belly = i in (0, 1, 11); n = 1 if (not belly) else 2; mid = i in (6,)
        if i == 6 and -2.4 < a < -1.0: continue          # the canopy sits here
        for u in range(n if not belly else 3):
            k = n if not belly else 3; q = out(face(i, a + .008, b - .008, u / k + .012, (u + 1) / k - .012)); mt = 'ceramic' if False else ('dark' if belly else 'graphite' if i in (2, 10) else 'pale'); mt = 'hull' if belly else mt
            if mt == 'pale' and m.rng.random() < .14: mt = 'graphite'
            many(m, mt, q[None], .045 if not belly else .06, .016, .03)
            if up and m.rng.random() < .4: cc = q.mean(0); nn = unit(np.cross(q[2] - q[0], q[3] - q[1])); many(m, mt, (cc + (q - cc) * [.72, .72, .72] + nn * .045)[None], .018, .008, .01)
            if up and i in (4, 8) and .9 < (a + b) / 2 < 1.5: nn = unit(np.cross(q[2] - q[0], q[3] - q[1])); cc = q.mean(0); qa = np.array([q[0] + (q[1] - q[0]) * .30, q[0] + (q[1] - q[0]) * .62, q[3] + (q[2] - q[3]) * .86, q[3] + (q[2] - q[3]) * .54]) + nn * .047; qa = qa if np.cross(qa[2] - qa[0], qa[3] - qa[1]) @ nn > 0 else qa[::-1]; many(m, 'amber', qa[None], .006, .003, .01)
# belt rail, nose, frames
for sx in (3, 10): m.add(rail([pt(sx, z) * [1.02, 1, 1] for z in np.linspace(-3.3, 3.3, 12)], .16, .12, .03, 0), 'graphite')
for z in (-2.35, -.75, .95, 2.65): P = [c + (pt(i, z) - c) * [1.02, 1.03, 1] for i in range(1, 12)]; m.add(rail(P, .10, .07, .02, .06, 2), 'steel')
m.add(lathe([(0, -.02), (.34, 0), (.42, .06), (.42, .20), (.36, .26), (0, .28)], 36, .02), 'graphite', (0, Y0 - .06, -3.42), rot=(-90, 0, 0), scale=(1.35, 1, .72)); m.add(lathe([(.16, 0), (.22, .04), (.22, .12), (.15, .14), (.12, .05), (0, .05)], 28, .008), 'steel', (0, Y0 - .06, -3.68), rot=(-90, 0, 0))
for x in (-.30, .30): m.add(lathe([(.05, 0), (.085, .02), (.085, .09), (.06, .10), (.05, .06), (0, .06)], 20, 0)if False else lathe([(.085, 0), (.085, .09), (.06, .10), (.05, .05), (0, .05)], 20, 0), 'gun', (x, Y0 - .06, -3.66), rot=(-90, 0, 0))
# canopy: a narrow slit window under a brow
z0, z1 = -2.42, -1.05; q = [pt(6, z0), pt(6, z1), pt(7, z1), pt(7, z0)]; cn = np.mean(q, 0)
P = [(-.62, 0), (.62, 0), (.50, .16), (-.50, .16)]; m.add(prism(P, 1.25, .03, 2), 'graphite', cn + [0, -.04, 0], rot=(18, 0, 0)); m.add(prism([(-.50, 0), (.50, 0), (.42, .05), (-.42, .05)], .86, .012, 1), 'screen', cn + [0, .10, -.02], rot=(18, 0, 0)); m.add(prism([(-.62, 0), (.62, 0), (.54, .10), (-.54, .10)], .34, .025, 2), 'pale', cn + [0, .24, .48], rot=(10, 0, 0))
for x in (-.18, .18): m.add(rail([cn + [x, .245, -.46], cn + [x, .12, .40]] if False else [cn + [x, .02, -.44], cn + [x, .29, .40]], .035, .03, .006, 0), 'steel')
# four engine pods on stub wings that fold
for s, nm in ((-1, 'p'), (1, 's')):
    p = 'mv_wing_' + nm; h = np.array([s * 1.98, Y0 + .16, 1.3]); m.part(p, h)
    w = prism([(-1.15, -.10), (.95, -.12), (1.05, .02), (.70, .15), (-.75, .15), (-1.2, .02)], 1.05, .035, 2); m.add(w, 'pale', h + [s * .62, 0, 0], rot=(0, 90, 0)); m.add(prism([(-.9, .02), (.7, .02), (.5, .09), (-.6, .09)], .7, .02, 1), 'graphite', h + [s * .62, .13, 0], rot=(0, 90, 0)); m.add(lathe([(.17, -1.0), (.17, 1.0)], 22, 0), 'steel', h, rot=(90, 0, 0)); [m.add(lathe([(.16, -.12), (.24, -.12), (.24, .12), (.16, .12)], 22, .02), 'graphite', h + [0, 0, q], rot=(90, 0, 0)) for q in (-.75, 0, .75)]
    for zz in (-.72, .74):
        o = h + [s * 1.36, -.04, zz]; m.add(lathe([(.22, -.62), (.36, -.58), (.40, -.40), (.42, .10), (.38, .42), (.30, .52), (.20, .54), (0, .54)], 36, .02), 'pale', o); m.add(lathe([(.425, -.16), (.45, -.14), (.45, -.02), (.425, 0)], 36, 0), 'amber' if zz < 0 else 'graphite', o); m.add(lathe([(0, -.50), (.12, -.50), (.27, -.62), (.32, -.88), (.36, -.86), (.33, -.58)], 36, .008), 'gun', o); m.add(lathe([(.365, -.74), (.385, -.73), (.385, -.68), (.35, -.67)], 36, 0), 'steel', o); [m.add(rbox(.05, .5, .09, .012, 1), 'graphite', o + [math.cos(a) * .41, -.05, math.sin(a) * .41], rot=(0, -math.degrees(a), 0)) for a in np.arange(6) / 6 * tau]
        m.part('glow_pod_' + nm + ('1' if zz < 0 else '2'), o, parent=p); m.add(lathe([(0, -.61), (.255, -.63)], 28, 0), 'glow_blue', o); m.part(p)
    m.pipe([h + [s * .1, .22, -.5], h + [s * .7, .24, -.5], h + [s * 1.1, .30, -.62]], .035, 'brass', .1, 1); m.body()
# stern: two main nozzles, a ramp, radiator slats
for x in (-.62, .62): o = np.array([x, Y0 + .28, 3.38]); m.add(lathe([(.30, -.1), (.42, 0), (.44, .30), (.40, .46), (.35, .46), (.30, .16), (.16, .08), (0, .08)], 40, .015), 'gun', o, rot=(90, 0, 0)); m.add(lathe([(.45, .04), (.49, .06), (.49, .16), (.45, .18)], 40, 0), 'brass', o, rot=(90, 0, 0)); m.part('glow_main' + ('1' if x < 0 else '2'), o); m.add(lathe([(.29, .10), (0, .10)], 32, 0), 'glow_blue', o, rot=(90, 0, 0)); m.body()
m.part('mv_ramp', (0, Y0 - .48, 3.30)); m.add(plate(1.35, .92, .08, .12, .02), 'pale', (0, Y0 - .08, 3.42), rot=(-12, 0, 0)); m.add(plate(1.0, .5, .04, .08, .012), 'graphite', (0, Y0 - .08, 3.475), rot=(-12, 0, 0)); [m.add(rbox(.9, .02, .03, .006, 1), 'dark', (0, Y0 - .24 + i * .10, 3.50 - (i * .1 - .16) * .2)) for i in range(4)]; m.body()
# backbone details
P = [(m.rng.uniform(-.5, .5), 0, z) for z in np.linspace(-.6, 2.9, 14)]; P = [(x, Y0 + float(HT(z)) + .04, z) for x, _, z in P]; dress_up(m, P, np.repeat(np.eye(3)[1][None], len(P), 0), (0, 0, 1), ['hatch', 'vent', 'box', 'valve', 'pipes', 'fins'], (.20, .34))
for s in (-1, 1):
    for y, r, mt in ((.62, .045, 'steel'), (.70, .03, 'brass'), (-.30, .05, 'graphite')): z = np.linspace(-2.2, 2.8, 7); m.add(tube([(s * float(W(q)) * (.93 if y > 0 else 1.0) * (.90 if y > .5 else 1), Y0 + y * float(HT(q)) if y > 0 else Y0 + y, q) for q in z], r, 9, 0), mt)
m.part('mv_dish', (.42, Y0 + 1.16, 1.9)); [m.add(p, k, (.42, Y0 + 1.16, 1.9), scale=.42) for p, k in fittings()['dish']]; m.body()
# legs: strut, shock absorber, splayed foot
for i, (sx, z) in enumerate(((-1, -1.7), (1, -1.7), (-1, 2.15), (1, 2.15))):
    h = np.array([sx * float(W(z)) * .72, Y0 - .52, z]); p = f'mv_leg{i + 1}'; m.part(p, h); f = h + [sx * .72, -(Y0 - .52) + .09, (-.18 if z < 0 else .18)]; k = h + [sx * .52, -.28, (f[2] - h[2]) * .5]
    m.add(lathe([(0, -.16), (.13, -.16), (.15, -.12), (.15, .12), (.13, .16), (0, .16)], 24, .012), 'graphite', h, rot=(90, 0, 0)); m.piston(h, f + [0, .10, 0], .085, .56, 'steel', 'pale', p); m.piston(h + [-sx * .16, -.02, .26 if z < 0 else -.26], h + (f - h) * .62, .042, .5, 'steel', 'graphite', p); m.add(lathe([(0, 0), (.26, 0), (.30, .03), (.30, .055), (.16, .10), (.10, .14), (0, .15)], 28, .01), 'graphite', f - [0, .09, 0]); [m.add(prism([(0, 0), (.20, 0), (.16, .05), (0, .08)], .09, .012, 1), 'steel', f - [0, .085, 0] + rotm(0, a, 0) @ [.17, 0, 0], rot=(0, a, 0)) for a in (30, 150, 270)]
    m.add(prism([(-.30, -.16), (.30, -.16), (.22, .16), (-.22, .16)], .05, .014, 2), 'pale', h + [sx * .20, -.06, 0], rot=(0, 90, 0) if sx > 0 else (0, -90, 0)); m.body()
# ---- the three fits
m.part('mv_fit_armour', (0, Y0, 0))
for i in (2, 3, 4, 8, 9, 10):
    for a, b in ((-2.75, -1.65), (-1.55, -.30), (-.20, .55)): q = out(face(i, a, b, .06, .94)); n = unit(np.cross(q[2] - q[0], q[3] - q[1])); many(m, 'graphite', (q + n * .10)[None], .10, .035, .12)
for s in (-1, 1): m.add(prism([(-1.0, -.42), (.8, -.42), (1.0, 0), (.6, .44), (-.8, .44), (-1.15, .05)], .12, .035, 2), 'hull_pale', (s * 1.42, Y0 - .62, -1.6), rot=(0, 90, -s * 26)); m.add(prism([(-.9, -.05), (.7, -.05), (.7, .05), (-.9, .05)], .13, .01, 1), 'amber', (s * 1.42, Y0 - .62, -1.6), rot=(0, 90, -s * 26), scale=(.5, 1, 1.02))
m.add(prism([(-.95, 0), (.95, 0), (.62, .34), (-.62, .34)], .14, .035, 2), 'graphite', (0, Y0 - .36, -3.32), rot=(-28, 0, 0))
m.part('mv_fit_drill', (0, Y0 - .7, -2.2)); o = np.array([0, Y0 - .66, -2.35]); m.add(prism(octo(1.0, .5, .12), .9, .04, 2), 'graphite', o); m.piston(o + [-.38, 0, .2], o + [-.30, -.30, -.95], .07); m.piston(o + [.38, 0, .2], o + [.30, -.30, -.95], .07); D = look((0, -.45, -1)); m.add(lathe([(0, 0), (.22, 0), (.26, .05), (.26, .55), (.20, .62), (.14, .64), (.14, .9)], 32, .015), 'pale', o + [0, -.02, -.35], R=D); m.add(lathe([(.265, .2), (.285, .21), (.285, .3), (.265, .31)], 32, 0), 'amber', o + [0, -.02, -.35], R=D)
a = np.linspace(0, tau * 5, 100); hx = np.stack([np.cos(a) * (.17 - .13 * a / a[-1]), .9 + a / a[-1] * .75, np.sin(a) * (.17 - .13 * a / a[-1])], 1) @ D.T + o + [0, -.02, -.35]; m.add(sweep([(-.045, -.012), (.045, -.012), (.045, .012), (-.045, .012)], hx), 'steel'); m.add(lathe([(.10, .85), (.075, 1.2), (.02, 1.72), (0, 1.75)], 18, 0), 'gun', o + [0, -.02, -.35], R=D)
m.part('mv_fit_tanks', (0, Y0 + .4, 1.0))
for s in (-1, 1):
    for y, z in ((.86, .55), (.86, 1.75)): c = np.array([s * 1.16, Y0 + y, z]); m.add(lathe([(0, -.62), (.20, -.58), (.30, -.44), (.30, .44), (.20, .58), (0, .62)], 32, .03), 'foil' if z < 1 else 'pale', c, rot=(90, 0, 0)); [m.add(band(.32, .03, .07, 32, .008), 'steel', c + [0, 0, q], rot=(90, 0, 0)) for q in (-.3, .3)]; m.pipe([c + [0, .0, -.6], c + [0, .1, -.74], c + [-s * .5, .12, -.74]], .028, 'brass', .08)
    m.add(rail([(s * .9, Y0 + .70, -.2), (s * .9, Y0 + .70, 2.5)], .10, .14, .02, 0), 'graphite')
m.body(); m.mark('nozzle_main', (0, Y0 + .28, 3.86)); m.mark('hatch', (0, Y0 - .5, 3.5), (0, 180, 0)); m.save()
# the same craft seen from outside: gear up, no fits, one surface a part, main engines named as Exterior.Ship expects them
for k in [k for k in m.parts if k.startswith(('mv_leg', 'mv_fit'))]: m.parts.pop(k)
for k in (1, 2): p = m.parts.pop(f'glow_main{k}'); p.by['glow_engine'] = p.by.pop('glow_blue'); m.parts[f'glow_engine{k}'] = p
m.marks = []; m.folder, m.one = 'ext', True; m.save()

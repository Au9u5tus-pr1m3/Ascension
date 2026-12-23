"""
Pieces for the glass bow, the crossings and the crown: polished glazing bars, lit instruments, wedge desks, round consoles, lamp posts.
Instruments are built in a panel's own space: x to the user's right, y up the slope, z out of the panel towards the eye.
"""
from parts_spine import *
from parts_spine import _wash, _hex
import parts_starboard as sb
from parts_starboard import F, LZ, LX, torus, ball, barrel, loft, flip
from parts_lead import quad, pane, disc, pillow, aim

# ---------------------------------------------------------------- light and glass
def scr_disc(r, k=.93, seg=56):
    """A round display. The picture's outer ring lands just inside the rim."""
    a = np.linspace(0, tau, seg, endpoint=False); V = [(0, 0, 0)] + [(math.cos(t) * r, math.sin(t) * r, 0) for t in a]; U = [(.5, .5)] + [(.5 + math.cos(t) * k / 2.5, .5 - math.sin(t) * k / 2) for t in a]
    return Piece(V, [(0, i + 1, (i + 1) % seg + 1) for i in range(seg)], [(0, 0, 1)] * len(V), None, U)
@lru_cache(None)
def lens(r, h=.10): return lathe([(r, 0), (r * .92, r * h * .45), (r * .6, r * h * .85), (0, r * h)], 24 if r < .06 else 40, 0)
def keycap(w, h, d=.010, b=.003): return rbox(w, h, d, b, 1)
@lru_cache(None)
def _scr(r): return lathe([(r, 0), (r * .94, r * .55), (r * .56, r * .70), (r * .50, r * .25), (0, r * .25)], 9, 0)
def hoop(R, w, h, seg=96, b=0): return loop_lathe([(R - w, -h / 2), (R, -h / 2), (R, h / 2), (R - w, h / 2)], seg, b, n=1)
@lru_cache(None)
def _head(r): return lathe([(r, 0), (r, r * .62), (r * .86, r * .78), (r * .56, r * .78), (r * .52, r * .28), (0, r * .28)], 10, 0)      # socket head, a third of the triangles of the spine's
def tick(w, h): return dot(round(w, 4), round(h, 4))        # an engraved, filled mark: one flat face

def hush(m, where):
    """Take the shadow from every still piece whose middle passes the test: things the lamps never throw onto anything. Call before finish() or fine()."""
    for n, p in m.parts.items():
        if n.startswith(('mv_', 'glow_')) or n.endswith('-colonly'): continue
        for mt, l in p.by.items():
            for t in l:
                lo, hi = t[0].V.min(0), t[0].V.max(0); d = np.sort(hi - lo)
                if mt == 'black' or (len(t[0].T) < 500 and d[1] > .5): continue        # walls, floors and roofs keep their shadow, or the sun leaks in
                if where((lo + hi) / 2, d): quiet(t[0])
    return m
def fine(m):
    """Move small fittings of the still parts into parts called fine_glass_*: nothing with 'glass' in its name gets a shadow, so the lamps skip them (as finish() does for the long stops)."""
    big = small = 0
    for n in [k for k in m.parts if not k.startswith(('mv_', 'glow_')) and not k.endswith('-colonly') and 'glass' not in k]:
        p, q = m.parts[n], Part()
        for mt in list(p.by):
            keep = []
            for t in p.by[mt]:
                d = np.sort(t[0].V.max(0) - t[0].V.min(0)); f_ = mt != 'black' and (id(t[0]) in QUIET or len(t[0].T) <= 18 or d[2] < .075 or (d[1] < .042 and d[2] < .5) or (d[0] < .031 and mt != 'dark')); (q.by.setdefault(mt, []) if f_ else keep).append(t); small += len(t[0].T) * f_; big += len(t[0].T) * (not f_)
            if keep: p.by[mt] = keep
            else: p.by.pop(mt)
        if q.by: m.parts['fine_glass_' + n] = q
    print(f'  shadow casters {big:,}, small fittings {small:,}'); return m
def indoors(m):
    """For rooms without glass: polished metal there shows lamps, never the world outside. Call just before saving."""
    for q in m.parts.values():
        if 'chrome' in q.by: q.by.setdefault('chrome_in', []).extend(q.by.pop('chrome'))
    return m
# ---------------------------------------------------------------- polished glazing bars
def barprof(k=1.0):
    """Section of a glazing bar: a flange on the glass, a thin web, and a round nose towards the room. Light runs along the nose and the flange as two clean lines."""
    P = [(-.034, .000), (.034, .000), (.036, .006), (.030, .013), (.014, .018), (.0085, .026), (.0085, .044)]; c = np.array([0, .060]); R = .0185; a = np.radians(np.linspace(-62, 242, 17)); nose = [tuple(c + [math.cos(t) * R, math.sin(t) * R]) for t in a]
    return np.array(P + nose + [(-x, y) for x, y in P[::-1][:-2]]) * k
def extrude(Q, a, b, inn, w=None):
    """Push a section from a to b. Its y points along inn (towards the room)."""
    a, b = np.asarray(a, float), np.asarray(b, float); d = unit(b - a); n = unit(np.asarray(inn, float) - d * (np.asarray(inn, float) @ d)); R = np.column_stack([np.cross(n, d), n, d]); L = np.linalg.norm(b - a)
    p = sweep(Q, [(0, 0, 0), (0, 0, L * .5), (0, 0, L)], prof_w=w); return p.moved(a, R)
def bar_at(m, a, b, inn, k=1.0, mat='chrome', trim=.045, fast=0, part=None):
    """A bar between two hubs, with turned sleeves at its ends and, if asked, clamp screws along the flange."""
    a, b = np.asarray(a, float), np.asarray(b, float); d = unit(b - a); n = unit(np.asarray(inn, float) - d * (np.asarray(inn, float) @ d)); m.add(extrude(barprof(k), a + d * trim * k, b - d * trim * k, n), mat, part=part)
    for p, e in ((a, d), (b, -d)): m.add(lathe([(.019 * k, .05 * k), (.0265 * k, .05 * k), (.0285 * k, .054 * k), (.0285 * k, .118 * k), (.0265 * k, .122 * k), (.019 * k, .122 * k)], 14, 0), 'gun', p + n * .060 * k, R=look(e), part=part)
    if fast:
        s = np.cross(n, d); L = np.linalg.norm(b - a)
        for i in range(int(L / fast)): q = a + d * (i + .5) * fast; [m.add(_scr(.0052 * k), 'gun', q + s * x * .025 * k + n * .0135 * k, R=look(n), part=part) for x in (-1, 1)]
def hub_at(m, p, inn, k=1.0, mat='chrome', part=None):
    """The polished joint where bars meet: a ball with a pressed cap facing the room."""
    p, n = np.asarray(p, float), unit(inn); m.add(ball(.052 * k, 20), mat, p + n * .052 * k, part=part); m.add(lathe([(.030, .040), (.034, .044), (.034, .052), (.029, .057), (.012, .057), (.010, .052), (0, .052)], 20, 0), 'gun', p + n * .046 * k, R=look(n), scale=k, part=part); m.add(lathe([(.050, -.012), (.060, -.008), (.060, .008), (.050, .012)], 20, 0), mat, p + n * .010 * k, R=look(n), scale=k, part=part)

# ---------------------------------------------------------------- instruments. f is a panel frame (F)
def tray(f, w, h, at=(0, 0, 0), mat='dark', rim='gun', line=True, c=.022):
    """A sunk instrument plate with a machined rim, corner screws, and a thin amber line along its far edge."""
    g = f.sub(at); g.add(plate(w, h, .012, c, .003), mat, (0, 0, .000)); O, _ = fillet([(x, y) for x, y in octo(w + .012, h + .012, c)], .004, 2, True); P = np.column_stack([O, np.full(len(O), .006)]); g.add(sweep(fillet([(-.006, -.008), (.006, -.008), (.006, .006), (-.006, .006)], .002, 2, True)[0], P, True), rim)
    if line: g.add(rbox(w - c * 2 - .03, .0042, .004, .0012, 1), 'glow_amber', (0, h / 2 - .013, .0072)); g.add(rbox(w - c * 2 - .02, .010, .004, .001, 1), 'gun', (0, h / 2 - .013, .0055))
    for x in (-1, 1):
        for y in (-1, 1): g.add(_scr(.0048), 'steel', (x * (w / 2 - .012 - c * .25), y * (h / 2 - .012 - c * .25), .006), R=LZ)
    return g
def display(f, w, h, kind, at=(0, 0, 0), mat='graphite', hood=.0, tilt=0):
    """A small square display in a thick bevelled frame."""
    g = f.sub(at, rot=(tilt, 0, 0) if tilt else None); e = .012; O, ow = fillet([(-e, 0), (e * .9, 0), (e * .9, .010), (e * .1, .017), (-e, .006)], .002, 2, True); P, _ = fillet([(-w / 2 - e * .4, -h / 2 - e * .4), (w / 2 + e * .4, -h / 2 - e * .4), (w / 2 + e * .4, h / 2 + e * .4), (-w / 2 - e * .4, h / 2 + e * .4)], .010, 3, True)
    g.add(sweep(np.array([(-x, y) for x, y in O])[::-1], np.column_stack([P, np.zeros(len(P))]), True), mat); g.add(quad(w, h), 'scr_' + kind, (0, 0, .0045)); g.add(quad(w, h), 'glass', (0, 0, .0085))
    [g.add(_scr(.0036), 'steel', (x * (w / 2 + e * .55), y * (h / 2 + e * .55), .0145), R=LZ) for x in (-1, 1) for y in (-1, 1)]
    if hood: g.add(prism([(0, .002), (0, .020), (-hood, .034), (-hood * 1.02, .029), (-.008, .014), (-.008, .002)], w + .03, .002, 2), mat, (0, h / 2 + .012, 0), rot=(0, 90, 0))
    return g
def scope(f, r, kind='radar', at=(0, 0, 0), rim='chrome', ticks=True):
    """The round radar: polished rim, engraved ring with lit marks, domed glass."""
    g = f.sub(at); g.add(lathe([(r * .985, .001), (r * 1.0, .012), (r * 1.05, .018), (r * 1.12, .018), (r * 1.17, .012), (r * 1.17, .0)][::1], 60, .0025, n=1), rim, R=LZ); g.add(lathe([(r * 1.16, .0), (r * 1.17, .006), (r * 1.36, .004), (r * 1.38, .0)][::-1], 60, 0), 'gun', R=LZ); g.add(scr_disc(r), 'scr_' + kind, (0, 0, .002)); g.add(lens(r, .11), 'glass', (0, 0, .010), R=LZ)
    if ticks:
        for i in range(36): a = i / 36 * tau; big = i % 9 == 0; g.add(tick(.020 if big else .011, .0030 if big else .0016), 'glow_amber' if big else 'pale', (math.cos(a) * r * 1.265, math.sin(a) * r * 1.265, .0068), rot=(0, 0, math.degrees(a)), wear=0)
        for a in (45, 135, 225, 315): a = math.radians(a); g.add(_scr(.0050), 'steel', (math.cos(a) * r * 1.31, math.sin(a) * r * 1.31, .005), R=LZ)
    return g
def dial(f, r, at=(0, 0, 0), rot=None, rim='brass', turn_=0):
    """A small needle gauge, lit from inside."""
    g = f.sub(at, rot=rot); g.add(lathe([(r * .95, .002), (r * .97, .013), (r * 1.03, .017), (r * 1.13, .015), (r * 1.18, .008), (r * 1.18, -.006)][::-1], 30, .0014, n=1), rim, R=LZ); g.add(scr_disc(r * .97, .97, 28), 'scr_dial', (0, 0, .003), rot=(0, 0, turn_)); g.add(lens(r * .97, .10), 'glass', (0, 0, .010), R=LZ); return g
@lru_cache(None)
def _grip(r, h, n):
    """The fluted barrel of a knob, standing along +Y."""
    a = np.linspace(0, tau, n * 3, endpoint=False); k = np.tile([1, 1, .92], n); lo = np.stack([np.cos(a) * r * k, np.sin(a) * r * k], 1); return prism(lo, h, 0, 1).moved((0, h / 2, 0), rotm(-90, 0, 0))
def bigknob(f, r, h, at, ang=0, mat='chrome', cap='gun', ring=True):
    """A turned knob: skirt, fluted barrel, dished cap, a lit pointer, and a scale of small marks round it."""
    g = f.sub(at, rot=(0, 0, ang)); g.add(lathe([(0, 0), (r * 1.42, 0), (r * 1.42, .004), (r * 1.22, .009), (r * 1.10, .011), (r * .8, .011)], 28, 0), 'gun', R=LZ); g.add(_grip(round(r, 4), round(h * .72, 4), 20), mat, (0, 0, .010), R=LZ); z = .010 + h * .72
    g.add(lathe([(r * 1.0, 0), (r * 1.02, .002), (r * 1.0, h * .16), (r * .90, h * .26), (r * .74, h * .27), (r * .62, h * .20), (0, h * .18)], 28, .0010, n=1), mat, (0, 0, z), R=LZ); g.add(tick(.0034, r * .62), 'glow_amber', (0, r * .60, z + h * .285))
    if ring: q = f.sub(at); [q.add(tick(.0072 if i % 5 == 0 else .0048, .0021), 'glow_amber' if i % 5 == 0 else 'pale', (math.cos(a) * r * 1.68, math.sin(a) * r * 1.68, .0068), rot=(0, 0, math.degrees(a)), wear=0) for i, a in enumerate(np.radians(np.linspace(-45, 225, 16)))]
    return g
@lru_cache(None)
def _nutty(r): return lathe([(0, 0), (r, 0), (r, r * .5), (r * .85, r * .65), (r * .62, r * .65), (r * .62, r * 1.0), (0, r * 1.0)], 6, r * .05, n=1)
def toggle(f, at, up=True, k=1.0, tip='steel'):
    g = f.sub(at); g.add(lathe([(0, 0), (.0125 * k, 0), (.0125 * k, .0015), (.004, .0015)], 14, 0), 'gun', R=LZ); g.add(_nutty(.0098 * k), 'steel', (0, 0, .0012), R=LZ); a = 24 if up else -24; h = g.sub((0, 0, .006 * k), rot=(-a, 0, 0)); h.add(lathe([(.0022 * k, 0), (.0030 * k, .010 * k), (.0044 * k, .026 * k), (.0048 * k, .031 * k), (.0030 * k, .0345 * k), (0, .0350 * k)], 9, 0), tip, R=LZ)
def jewel(f, at, r=.0075, lit=True, col='glow_amber'):
    f.add(lathe([(r * .92, .0045), (r * 1.10, .0055), (r * 1.42, .0035), (r * 1.46, 0)][::-1], 9, 0), 'chrome', at, R=LZ); f.add(ball(r, 9, .7, 90, 180), col if lit else 'amber', np.asarray(at, float) + [0, 0, .001], R=LZ)
def keys(f, nx, ny, at, w=.026, h=.020, gap=.006, lit=True):
    """A block of keys with lit faces."""
    cx, cy = (nx - 1) / 2, (ny - 1) / 2; f.add(plate(nx * (w + gap) + gap, ny * (h + gap) + gap, .004, .003, .001, 1), 'black', np.asarray(at, float) + [0, 0, .0005])
    for i in range(nx):
        for j in range(ny): p = np.asarray(at, float) + [(i - cx) * (w + gap), (j - cy) * (h + gap), .006]; f.add(keycap(w, h), 'graphite', p); (f.add(quad(w - .008, h - .007), 'scr_key', p + [0, 0, .0053]) if lit else None)
def slider(f, L, at, v=.5, rot=0, cap='steel'):
    g = f.sub(at, rot=(0, 0, rot)); g.add(plate(.026, L + .024, .004, .004, .001, 1), 'gun', (0, 0, .001)); g.add(rbox(.005, L, .002, .0005, 1), 'black', (0, 0, .0032)); y = (v - .5) * L; g.add(rbox(.024, .0135, .014, .003), cap, (0, y, .011)); g.add(rbox(.0245, .0022, .002, .0005, 1), 'glow_amber', (0, y, .0182))
    for i in range(9): g.add(tick(.005 if i % 4 else .008, .0014), 'pale', (.0185, (i / 8 - .5) * L, .0036), wear=0)
def lever(f, at, tilt=20, L=.105, mat='chrome'):
    """A throttle in a slotted quadrant."""
    g = f.sub(at); g.add(prism([(-.075, 0), (.075, 0), (.062, .024), (.030, .038), (-.030, .038), (-.062, .024)], .046, .004, 3), 'gun', R=np.column_stack([[0, 1, 0], [0, 0, 1], [1, 0, 0]])); g.add(rbox(.007, .118, .003, .001, 1), 'black', (0, 0, .0375)); h = g.sub((0, 0, .010), rot=(-tilt, 0, 0))
    h.add(plate(.006, .018, L, 0, .0015, 1), 'steel', (0, 0, L / 2)); h.add(lathe([(0, -.030), (.0095, -.030), (.0125, -.026), (.0135, 0), (.0125, .026), (.0095, .030), (0, .030)], 18, .0015, n=1), mat, (0, 0, L + .006), R=LX); [h.add(lathe([(.0128, -.002), (.0142, -.002), (.0142, .002), (.0128, .002)], 18, 0), 'gun', (x, 0, L + .006), R=LX) for x in (-.018, 0, .018)]
    for i in range(7): g.add(tick(.007, .0016), 'glow_amber' if i in (0, 6) else 'pale', (.0275, (i / 6 - .5) * .11, .0022), wear=0)
def guard(f, at, k=1.0, open_=False):
    """A guarded switch: hinged cage over a toggle."""
    g = f.sub(at); g.add(plate(.044 * k, .062 * k, .005, .005, .0015, 1), 'gun', (0, 0, .0015)); toggle(g, (0, -.006 * k, .003), True, .8 * k); h = g.sub((0, .026 * k, .006), rot=(-100 if open_ else 0, 0, 0))
    for x in (-1, 1): h.add(prism([(0, 0), (-.050 * k, 0), (-.052 * k, .012 * k), (-.040 * k, .034 * k), (-.006 * k, .036 * k)], .0025, .0007, 1), 'amber', (x * .018 * k, 0, 0), R=np.column_stack([[0, 1, 0], [0, 0, 1], [1, 0, 0]]))
    for y, z in ((-.010, .036), (-.022, .036), (-.034, .035), (-.047, .023)): h.add(rbox(.036 * k, .0055 * k, .0025, .0007, 1), 'amber', (0, y * k, z * k))
    h.add(lathe([(0, -.022 * k), (.0032, -.022 * k), (.0032, .022 * k), (0, .022 * k)], 10, .0005), 'steel', R=LX)

# ---------------------------------------------------------------- four panels that fill a desk's slope, about .68 wide and .66 deep
def fill_nav(f, w, h, g):
    """The big radar with its lamps, level lights and keys."""
    t = tray(f, w, h); r = min(w * .27, h * .30); cx, cy = -w * .16, h * .085; scope(t, r, 'radar', (cx, cy, .006)); x0 = w * .325; bw = w * .23
    for i in range(3): display(t, bw, .040, 'level', (x0, h * .36 - i * .062, .006), 'gun')
    display(t, bw, .110, 'rows', (x0, h * .36 - .235, .006), 'gun')
    [jewel(t, (x0 - bw * .4 + i * bw * .2, -h * .185, .006), .0065, g.random() < .7, 'glow_amber' if i % 5 else 'glow_white') for i in range(5)]
    keys(t, 9, 2, (-w * .16, -h * .385, .006), .030, .023); [toggle(t, (x0 - bw * .36 + i * bw * .24, -h * .30, .006), g.random() < .6) for i in range(4)]; [toggle(t, (x0 - bw * .36 + i * bw * .24, -h * .41, .006), g.random() < .6) for i in range(4)]
def fill_knobs(f, w, h, g):
    """Turned knobs over their scales, a bar display and a guarded pair."""
    t = tray(f, w, h); display(t, w * .46, .135, 'bars', (-w * .20, h * .30, .006), hood=.022); [dial(t, .036, (w * .145 + i * .098, h * .315, .010), rim='brass') for i in range(3 if w > .62 else 2)]
    for j, (y, n, r) in enumerate(((h * .035, 5, .025), (-h * .215, 4, .0315))):
        for i in range(n): x = (i - (n - 1) / 2) * w * .86 / n; bigknob(t, r, r * 1.35, (x, y, .006), g.uniform(-120, 120), 'chrome' if (i + j) % 3 else 'brass')
    for i in range(12): x = (i - 5.5) * w * .070; (toggle(t, (x, -h * .415, .006), g.random() < .6) if i not in (4, 5, 6, 7) else None)
    keys(t, 4, 1, (0, -h * .415, .006), .030, .022)
def fill_screens(f, w, h, g):
    """Two hooded displays over a bank of sliders and a keypad."""
    t = tray(f, w, h); display(t, w * .41, .200, 'wave', (-w * .235, h * .235, .006), hood=.026); display(t, w * .41, .200, 'orbit', (w * .235, h * .235, .006), hood=.026)
    [slider(t, .150, (-w * .42 + i * .046, -h * .235, .006), g.uniform(.1, .9)) for i in range(7)]; keys(t, 4, 5, (w * .16, -h * .235, .006), .029, .026, .006); [jewel(t, (w * .36, -h * .10 - i * .034, .006), .0070, g.random() < .7, 'glow_amber' if i % 3 else 'glow_white') for i in range(5)]
    [bigknob(t, .017, .024, (w * .425, -h * .13 - i * .080, .006), g.uniform(-120, 120), 'chrome', ring=False) for i in range(3)]
def fill_drive(f, w, h, g):
    """Throttles, a trackball and two small scopes."""
    t = tray(f, w, h); scope(t, .078, 'orbit', (-w * .30, h * .24, .006)); scope(t, .078, 'radar', (-w * .30 + .235, h * .24, .006)); display(t, w * .25, .150, 'bars', (w * .335, h * .24, .006), hood=.02)
    [lever(t, (-w * .36 + i * .078, -h * .165, .006), g.uniform(-28, 28)) for i in range(4)]; t.add(lathe([(.050, .004), (.056, .012), (.066, .012), (.074, .004), (.074, 0)][::-1], 40, .0015, n=1), 'brass', (w * .17, -h * .16, .006), R=LZ); t.add(ball(.049, 28, 1, 60, 180), 'chrome', (w * .17, -h * .16, .004), R=LZ); guard(t, (w * .36, -h * .10, .006)); guard(t, (w * .36, -h * .29, .006), open_=False)
    keys(t, 12, 1, (-w * .06, -h * .415, .006), .030, .022); [toggle(t, (w * .30 + i * .034, -h * .415, .006), g.random() < .6) for i in range(4)]
FILL = dict(nav=fill_nav, knobs=fill_knobs, screens=fill_screens, drive=fill_drive)

# ---------------------------------------------------------------- the desks by the door
DESK = [(-.44, .64), (-.478, .68), (-.478, .735), (-.445, .768), (.27, 1.085), (.292, 1.190), (.360, 1.200), (.41, 1.14), (.41, .70), (.34, .58), (.30, .17), (.37, .11), (.37, .02), (-.03, .02), (-.03, .10), (.05, .17), (.09, .40), (.0, .53), (-.28, .60)]
def wedge(m, c, s, a0, a1, Rm, fills, seedy=0):
    """A desk of flat wedge segments bent round the person standing at c. s is +1 for the starboard side."""
    g = m.rng; n = len(fills); da = (a1 - a0) / n; h = math.radians(da / 2); th = math.atan2(1.085 - .768, .27 + .445); out = []
    for i, kind in enumerate(fills):
        a = math.radians(a0 + (i + .5) * da); o = np.array([s * math.sin(a), 0, -math.cos(a)]); up = np.array([0, 1., 0]); ex = np.cross(o, up); base = np.asarray(c, float) + o * Rm; Rb = np.column_stack([o, up, ex]); L = 2 * Rm * math.tan(h)
        p = prism(DESK, L - .005, .010, 3); V = p.V.copy(); V[:, 2] += np.sign(V[:, 2]) * V[:, 0] * math.tan(h); p = Piece(V, p.T, p.N, p.W, p.U); m.add(p, 'graphite', base, R=Rb)
        ey = o * math.cos(th) + up * math.sin(th); ez = -o * math.sin(th) + up * math.cos(th); f = F(m, base + o * -.0875 + up * .9265, R=np.column_stack([ex, ey, ez])); wm = 2 * (Rm - .0875) * math.tan(h); FILL[kind](f.sub((0, .010, .003)), wm - .075, .640, g)
        # the brow: a rail of small gauges and level lights, leaning back a little
        tb = math.atan2(.022, .105); by = up * math.cos(tb) + o * math.sin(tb); bz = -o * math.cos(tb) + up * math.sin(tb); b = F(m, base + o * .2805 + up * 1.137, R=np.column_stack([ex, by, bz])); wb = 2 * (Rm + .28) * math.tan(h) - .05; k = 5
        b.add(plate(wb, .084, .010, .012, .003), 'dark', (0, 0, .001))
        for j in range(k):
            x = (j - (k - 1) / 2) * wb * .93 / k
            if (j + i) % 2 == 0: dial(b, .031, (x, 0, .008), rim='brass' if j % 4 else 'chrome')
            else: display(b, wb / k * .62, .040, 'level', (x, .010, .006), 'gun'); [jewel(b, (x + q * .026, -.028, .006), .0055, g.random() < .65) for q in (-1, 0, 1)]
        # nose: thick rolled lip, screws, and the line of light under it
        nz = F(m, base + o * -.478 + up * .7075, R=np.column_stack([ex, up, -o])); wn = 2 * (Rm - .478) * math.tan(h); nz.add(rail([(-wn / 2 + .02, 0, .004), (wn / 2 - .02, 0, .004)], .034, .014, .004, 0), 'gun', R=rotm(0, 0, 0)); [nz.add(_head(.0085), 'steel', (x * wn * .40, 0, .010), R=LZ) for x in (-1, 0, 1)]
        m.add(rail([base + o * -.385 + up * .611 + ex * x for x in (-wn / 2 + .03, wn / 2 - .03)], .030, .016, .003, 0), 'gun'); m.add(rail([base + o * -.385 + up * .602 + ex * x for x in (-wn / 2 + .05, wn / 2 - .05)], .012, .008, .002, 0), 'glow_amber')
        # the leg: raked front with a cover, cooling slots, a cable run, and a lit foot
        q0, q1 = np.array([.05, .17]), np.array([.09, .40]); lw = 2 * (Rm + .07) * math.tan(h); tl = unit(o * (q1 - q0)[0] + up * (q1 - q0)[1]); zl = unit(np.cross(ex, tl)); lg = F(m, base + o * .07 + up * .285, R=np.column_stack([ex, tl, zl])); lg.panel(lw * .52, .185, (-lw * .16, 0, .002), mat='pale' if (i + seedy) % 3 == 0 else 'graphite', t=.012, c=.03, amber=.42 if (i + seedy) % 3 == 1 else 0); lg.vent(lw * .22, .13, (lw * .30, 0, .004))
        m.add(rail([base + o * -.036 + up * .062 + ex * x for x in (-lw / 2 + .05, lw / 2 - .05)], .010, .012, .002, 0), 'glow_amber')
        [m.add(tube([base + o * (-.05 + d * .03) + up * (.560 - d * .012) + ex * (-lw * .5 + .01), base + o * (-.05 + d * .03) + up * (.560 - d * .012) + ex * (lw * .5 - .01)], .009, 8, 0), mt) for d, mt in enumerate(('rubber', 'brass', 'rubber'))]
        # its back, for whoever walks round it
        bk = F(m, base + o * .41 + up * .92, R=np.column_stack([-ex, up, o])); w2 = 2 * (Rm + .41) * math.tan(h); bk.panel(w2 * .56, .34, (-w2 * .15, 0, .002), mat='graphite' if i % 2 else 'pale', inset=.03, t=.014, amber=.35 if i == 2 else 0); bk.vent(w2 * .22, .26, (w2 * .31, 0, .003)); lo = F(m, base + o * .32 + up * .38, R=np.column_stack([-ex, up, o])); lo.pipe([(-w2 * .42, .12, .03), (-w2 * .1, .12, .03), (0, -.05, .03), (w2 * .42, -.05, .03)], .014, 'brass', .05, 1, ends=False, sides=9); lo.pipe([(-w2 * .42, .06, .03), (-w2 * .15, .06, .03), (-w2 * .05, -.11, .03), (w2 * .42, -.11, .03)], .011, 'copper', .05, 1, ends=False, sides=8)
        out.append((base, o, ex, f))
        m.solid(rbox(L * .96, 1.25, .82, 0), base + up * .62, R=np.column_stack([ex, up, -o]))
    # shaped ends with a slot of light
    for a, e in ((math.radians(a0), -1), (math.radians(a1), 1)):
        o = np.array([s * math.sin(a), 0, -math.cos(a)]); up = np.array([0, 1., 0]); ex = np.cross(o, up); sg = e * (1 if (np.cross(o, up) @ (np.array([s * math.cos(a), 0, math.sin(a)]))) > 0 else -1); P = np.array(DESK); ctr = np.array([.0, .60]); P = ctr + (P - ctr) * [1.035, 1.02]; m.add(prism(P, .030, .008, 3), 'gun', np.asarray(c, float) + o * Rm + ex * sg * .016, R=np.column_stack([o, up, ex]))
        k = F(m, np.asarray(c, float) + o * Rm + ex * sg * .031, R=np.column_stack([o * -sg, up, ex * sg])); k.panel(.34, .15, (sg * -.10, .985 - .04, 0), rot=(0, 0, -sg * math.degrees(th) * 1), mat='pale', t=.012, c=.03) ; k.add(rbox(.012, .24, .008, .002), 'glow_amber', (sg * -.20, .40, .004)); k.add(rbox(.030, .27, .008, .003), 'graphite', (sg * -.20, .40, .001)); [k.add(_head(.011), 'steel', (sg * -x, y, 0), R=LZ) for x, y in ((-.40, .70), (.36, .76), (.36, 1.10), (.30, .08), (.03, .08), (.12, .50))]
    return out

def lightbar(m, foot, at, to, along, L=.50, name=None, **k):
    """A slim picture lamp held over a panel on one bent arm: a polished tube with its lit side towards the panel."""
    foot, at, to, x = np.asarray(foot, float), np.asarray(at, float), np.asarray(to, float), unit(along); d = unit(to - at); d = unit(d - x * (d @ x)); m.add(lathe([(0, 0), (.026, 0), (.028, .005), (.018, .012), (.010, .018), (.010, .040), (0, .040)], 24, .0012), 'gun', foot); m.add(tube([foot + [0, .03, 0], np.array([foot[0], at[1] - .02, foot[2]]) * [1, 1, 1], at - d * .012], .0060, 12, .10, 9), 'chrome'); m.add(ball(.0125, 16), 'gun', at - d * .010)
    Q = [(math.cos(a) * .0145, math.sin(a) * .0145) for a in np.radians(np.linspace(-35, 215, 18))]; m.add(extrude(np.array(Q), at - x * L / 2, at + x * L / 2, -d), 'chrome'); m.add(extrude(np.array([(-.0105, -.0092), (.0105, -.0092), (.0085, -.0060), (-.0085, -.0060)]), at - x * (L / 2 - .02), at + x * (L / 2 - .02), -d), 'glow_amber'); [m.add(lathe([(0, 0), (.0165, 0), (.0165, .016), (.0135, .022), (0, .022)], 20, .001), 'gun', at + x * e * (L / 2 - .004), R=look(x * e)) for e in (-1, 1)]
    if name: aim(m, name, at + d * .02, to, **k)

# ---------------------------------------------------------------- round consoles
def ringconsole(m, c, R, face=180, tag='', h=.80):
    """A round console sunk like an amphitheatre: the instruments line the inside of the ring and glow across the well. face is where its raised back stands, in degrees from +z."""
    g = m.rng; c = np.asarray(c, float); up = np.array([0, 1., 0]); at = lambda r, a, y=0: c + [math.sin(a) * r, y, math.cos(a) * r]; n = 10 if R > 1 else 7; hs = h / .80; S = 88 if R > 1 else 64
    # foot: a broad plate lying on the glass, with a ring of light let into it
    m.add(loop_lathe([(R * .80, .0), (R * 1.335, .0), (R * 1.350, .008), (R * 1.350, .022), (R * 1.325, .034), (R * .80, .034)], S, .004, n=1), 'graphite', c); m.add(hoop(R * 1.366, .012, .018, S, .004), 'chrome', c + up * .012); m.add(hoop(R * 1.205, .020, .008, S, .002), 'gun', c + up * .035); m.add(hoop(R * 1.200, .010, .008, S, .002), 'glow_amber', c + up * .037)
    for i in range(n * 2): a = (i + .5) / (n * 2) * tau; m.add(_head(.0095), 'steel', at(R * 1.285, a, .034))
    # drum: separate cast segments with shadow gaps between them
    m.add(lathe([(R * .97, .03), (R * .97, .60 * hs), (R * .90, .76 * hs), (R * .84, .76 * hs)], 48, 0), 'black', c); ga = 1.1 if R > 1 else 1.6; seg = 360 / n
    for i in range(n):
        a0 = (i + .5) * seg + ga / 2; am = math.radians((i + 1) * seg); mt = 'graphite' if i % 4 else 'pale'
        q = lathe([(R * .985, .05), (R * .985, .30 * hs), (R * 1.055, .385 * hs), (R * 1.075, .42 * hs), (R * 1.075, .545 * hs), (R * 1.055, .585 * hs), (R * .945, .770 * hs), (R * .920, .80 * hs), (R * .862, .80 * hs), (R * .845, .790 * hs)], 9, .009, arc=seg - ga, n=2); m.add(q, 'graphite', c, rot=(0, a0, 0))
        k = F(m, at(R * .985, am, .175 * hs), rot=(0, math.degrees(am), 0)); w = tau * R / n * .94; k.panel(w * .62, .150 * hs, (-w * .10, 0, .002), mat=mt, t=.012, c=.025, amber=.40 if i % 5 == 1 else 0); k.vent(w * .16, .10 * hs, (w * .33, 0, .003))
        th = math.atan2(.185 * hs, .110 * R); sl = F(m, at(R * 1.0, am, .678 * hs), R=rotm(0, math.degrees(am), 0) @ rotm(-math.degrees(math.pi / 2 - th), 0, 0)); sl.add(plate(w * .52, .105 * hs, .010, .018, .003), 'gun', (0, 0, .004)); [sl.add(rbox(w * .34, .0050, .004, .0014, 1), 'glow_amber', (0, .022 * hs, .009)) if i % 2 == 0 else display(sl, w * .30, .036, 'level', (0, 0, .008), 'gun')]
        k2 = F(m, at(R * 1.075, am, .4825 * hs), rot=(0, math.degrees(am), 0)); [k2.add(_head(.0085), 'steel', (x * w * .43, 0, 0), R=LZ) for x in (-1, 1)]; k2.add(rbox(w * .70, .010, .006, .002, 1), 'gun', (0, 0, .001))
    m.add(hoop(R * .895, .010, .012, S, .003), 'chrome', c + up * (.803 * hs))
    # the lit bowl inside
    r0, y0, r1, y1 = R * .845, .785 * hs, R * .50, .500 * hs; m.add(lathe([(r0, y0), (r1, y1), (r1 - .012, y1 - .01), (r1 - .012, .30 * hs)], S, .006, n=1), 'graphite', c); m.add(hoop(r0 - .004, .008, .006, S, .0015), 'glow_amber', c + up * (y0 - .004)); m.add(hoop(r1 + .012, .010, .008, S, .002), 'glow_amber', c + up * (y1 + .010)); th = math.atan2(y0 - y1, r0 - r1); Ls = math.hypot(y0 - y1, r0 - r1); rm = (r0 + r1) / 2; ym = (y0 + y1) / 2
    for i in range(n):
        a = (i + .5) / n * tau; o = np.array([math.sin(a), 0, math.cos(a)]); ex = np.cross(o, up); ey = o * math.cos(th) + up * math.sin(th); ez = -o * math.sin(th) + up * math.cos(th); f = F(m, c + o * rm + up * ym, R=np.column_stack([ex, ey, ez])); wi = tau * (r1 + .05) / n * .92; wo = tau * r0 / n * .92; hh = Ls * .84
        P = [(-wi / 2, -hh / 2), (wi / 2, -hh / 2), (wo / 2, hh / 2), (-wo / 2, hh / 2)]; f.add(prism(P, .012, .003), 'dark', (0, 0, .003)); t = f.sub((0, 0, .009)); kd = i % 4; w = (wi + wo) / 2 * .80
        if kd == 0: scope(t, hh * .30, 'radar' if i % 8 == 0 else 'orbit', (0, hh * .06, 0)); keys(t, 5, 1, (0, -hh * .40, 0), .024, .016)
        elif kd == 1: display(t, w * .80, hh * .40, g.choice(['bars', 'wave', 'rows']), (0, hh * .19, 0)); keys(t, 6, 2, (0, -hh * .25, 0), .024, .019)
        elif kd == 2: [bigknob(t, .018, .026, (x * w * .25, hh * .24, 0), g.uniform(-120, 120), 'chrome' if x else 'brass') for x in (-1, 0, 1)]; [slider(t, hh * .30, (x * .040, -hh * .16, 0), g.uniform(.1, .9)) for x in np.arange(-2, 2.1)]
        else: [dial(t, min(.040, w * .15), (x * w * .24, hh * .22, .002)) for x in (-1, 1)]; [toggle(t, (x * .030, -hh * .06, 0), g.random() < .6) for x in np.arange(-3, 3.1)]; [jewel(t, (x * .030, -hh * .24, 0), .0065, g.random() < .7) for x in np.arange(-3, 3.1)]
        m.add(rbox(.010, .010, Ls * .96, .002, 1), 'gun', c + np.array([math.sin(i / n * tau), 0, math.cos(i / n * tau)]) * rm + up * (ym + .006), R=np.column_stack([np.cross(up, [math.sin(i / n * tau), 0, math.cos(i / n * tau)]), np.cross(np.array([math.sin(i / n * tau), 0, math.cos(i / n * tau)]) * math.cos(th) + up * math.sin(th), np.cross(up, [math.sin(i / n * tau), 0, math.cos(i / n * tau)])), np.array([math.sin(i / n * tau), 0, math.cos(i / n * tau)]) * math.cos(th) + up * math.sin(th)]))
    # well: grille over light, and a lamp standing in the middle
    m.add(lathe([(r1 - .01, .30 * hs), (0, .30 * hs)], 64, 0), 'dark', c); [m.add(hoop(r1 * q, .016, .02, 48, .004), 'gun', c + up * (.325 * hs)) for q in (.92, .76, .60, .44)]; m.add(hoop(r1 * .84, .012, .008, 48, .002), 'glow_amber', c + up * (.312 * hs)); [m.add(rbox(.018, .018, r1 * .62, .004), 'gun', at(r1 * .62, a, .328 * hs), rot=(0, math.degrees(a), 0)) for a in np.linspace(0, tau, 8, endpoint=False)]
    m.add(lathe([(0, .30 * hs), (r1 * .34, .30 * hs), (r1 * .34, .345 * hs), (r1 * .22, .40 * hs), (.046, .44 * hs), (.036, .50 * hs), (0, .50 * hs)], 48, .006), 'gun', c); lampglass(m, c + up * (.50 * hs), .36 if R > 1 else .30)
    # raised back: a taller arc of displays facing across the well
    if R > .5:
        A0, A1 = face - 50, face + 50; k = 4 if R > 1 else 3; da = (A1 - A0) / k
        pr = [(R * .965, .735 * hs), (R * .985, .79 * hs), (R * .975, .985 * hs), (R * .945, 1.030 * hs), (R * .885, 1.035 * hs), (R * .860, 1.015 * hs), (R * .775, .775 * hs), (R * .775, .735 * hs)]
        for i in range(k):
            m.add(lathe(pr, 9, .008, arc=da - ga, n=2), 'graphite', c, rot=(0, A0 + i * da + ga / 2, 0)); a = math.radians(A0 + (i + .5) * da); o = np.array([math.sin(a), 0, math.cos(a)]); ex = np.cross(o, up); d = unit(np.array([R * .085, .240 * hs])); ey = o * d[0] + up * d[1]; ez = -o * d[1] + up * d[0]; f = F(m, c + o * R * .8175 + up * .895 * hs, R=np.column_stack([ex, ey, ez])); w = math.radians(da) * R * .8175 - .05
            display(f, w * .84, .150 * hs, ['radar', 'bars', 'orbit', 'wave'][(i + (R > 1)) % 4], (0, .018, .004), 'gun'); [jewel(f, (x * w * .13, -.082 * hs, .003), .0058, g.random() < .7) for x in np.arange(-3, 3.1)]
            for e in ((A0 + i * da + ga / 2, -1), (A0 + (i + 1) * da - ga / 2, 1)): aa = math.radians(e[0]); oo = np.array([math.sin(aa), 0, math.cos(aa)]); m.add(prism(pr, .006, .002, 1), 'gun', c, R=np.column_stack([oo, up, np.cross(oo, up)]))
            b = F(m, at(R * .982, a, .89 * hs), rot=(0, math.degrees(a), 0)); b.panel(w * .66, .12 * hs, (0, 0, .001), mat='pale' if i % 2 else 'graphite', t=.010, c=.02)
def lampglass(m, at, h=.30, r=.026):
    """A glass lamp on a collar: a bright core in a clear tube, capped in dark metal."""
    at = np.asarray(at, float); m.add(lathe([(0, 0), (r * 1.35, 0), (r * 1.45, .006), (r * 1.45, .022), (r * 1.2, .030), (r * 1.05, .034), (0, .034)], 24, 0), 'chrome', at); m.add(lathe([(r, .03), (r, h - .03)], 32, 0), 'glass_warm', at); m.add(lathe([(0, .034), (r * .34, .036), (r * .40, .05), (r * .40, h - .05), (r * .34, h - .036), (0, h - .034)], 18, .002), 'glow_lamp', at); m.add(lathe([(0, h - .034), (r * 1.12, h - .034), (r * 1.22, h - .028), (r * 1.22, h - .010), (r * 1.0, h), (0, h + .003)], 24, 0), 'gun', at)
    for a in np.linspace(0, tau, 3, endpoint=False): m.add(tube([at + [math.cos(a) * r * 1.12, .03, math.sin(a) * r * 1.12], at + [math.cos(a) * r * 1.12, h - .03, math.sin(a) * r * 1.12]], .0022, 6, 0), 'chrome')
def lamppost(m, x, z, h=1.02, y=0, light=True, energy=.55, reach=3.4):
    """A fluted post with a glass lamp, standing on the floor."""
    p = np.array([x, y, z], float); m.add(lathe([(0, 0), (.098, 0), (.104, .004), (.104, .012), (.090, .020), (.060, .026), (.046, .040), (.040, .060), (0, .060)], 40, .002), 'gun', p); [m.add(_head(.0080), 'steel', p + [math.cos(a) * .078, .0215, math.sin(a) * .078]) for a in np.linspace(0, tau, 6, endpoint=False)]; m.add(band(.112, .006, .005, 40, .0012), 'glow_amber', p + [0, .006, 0])
    a = np.linspace(0, tau, 64, endpoint=False); k = np.tile([1, 1, .90, .90], 16); m.add(prism(np.stack([np.cos(a) * .033 * k, np.sin(a) * .033 * k], 1), h - .34, 0, 1), 'gun', p + [0, .06 + (h - .34) / 2, 0], rot=(-90, 0, 0)); [m.add(lathe([(.030, -.012), (.039, -.012), (.041, -.008), (.041, .008), (.039, .012), (.030, .012)], 32, .0015), 'chrome', p + [0, q, 0]) for q in (.085, h - .30)]; lampglass(m, p + [0, h - .285, 0], .285, .030)
    if light: m.mark(f'omni_post{len(m.marks)}', (x, y + h - .14, z), energy=energy, range=reach, color='#ffb468')

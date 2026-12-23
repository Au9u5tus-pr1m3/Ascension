"""
The hand rails in the two throats of the Grove. mod_grove.py puts four short brass bars between every two frames; the upper ones hang ten centimetres clear of everything.
Here each row becomes one rail from the first frame to the last, turned into the frame at both ends and held by a bracket at every frame between.
Written beside the Grove as grove_ends.glb, which ArkModule hangs in like the pipe ends of the other stops.
    $BPY art/grove_rails.py
"""
from kit import *; from parts_port import *
m = Mod('grove_ends', 28, 7); TY = 1.10
def leave(x, y, o, k):
    """How far from the rail to the edge of the frame's opening, going outwards."""
    def inside(p): a = max(0, abs(p[0] * k) - .41); b = max(0, abs(p[1] - TY) - .78); return math.hypot(a, b) < .40
    lo, hi = 0, .6
    for _ in range(40): t = (lo + hi) / 2; lo, hi = (t, hi) if inside((x + o[0] * t, y + o[1] * t)) else (lo, t)
    return lo
for z0, z1, first in ((0, 3.18, 0), (25.22, 28, 4)):
    zs = np.linspace(z0 + .22, z1 - .22, 5)
    for deg in (22, 158): a = math.radians(deg); x, y = math.cos(a) * .92, TY + math.sin(a) * 1.28; m.add(tube([(x, y, zs[0]), (x, y, zs[-1])], .0318, 12, 0), 'brass')
    for deg in (40, 140):
        a = math.radians(deg); x, y = math.cos(a) * .92, TY + math.sin(a) * 1.28; s = 1 if x > 0 else -1; o = np.array([s * .99, .141, 0]); o /= np.linalg.norm(o); c = np.array([x, y, 0])
        m.add(tube([c + o * .20 + [0, 0, zs[0]], c + [0, 0, zs[0]], c + [0, 0, zs[-1]], c + o * .20 + [0, 0, zs[-1]]], .0318, 14, .065, 8), 'brass')
        for i, z in enumerate(zs):
            t = leave(x, y, o, 1 + .06 * abs(i - first) / 5) - .045; at = c + [0, 0, z]
            if i in (0, 4): m.add(lathe([(.030, 0), (.052, 0), (.052, .008), (.044, .014), (.030, .014)], 24, .003), 'gun', at + o * (t + .002), R=look(-o)); continue
            m.add(lathe([(.030, -.026), (.0395, -.026), (.0425, -.020), (.0425, .020), (.0395, .026), (.030, .026)], 28, .003), 'gun', at, R=look(Z)); m.add(tube([at + o * .030, at + o * (t + .02)], .0135, 12, 0), 'gun'); m.add(lathe([(0, 0), (.030, 0), (.030, .007), (.022, .013), (0, .013)], 24, .003), 'gun', at + o * (t + .002), R=look(-o))
m.marks = []; print(m.save(bake=False)); import os; j = os.path.join(OUT, 'ark', 'grove_ends.json'); os.path.exists(j) and os.remove(j)

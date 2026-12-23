"""
The cross bar at the foot of the last frame of the glass bow. The four long bars of the glass floor used to end there in the air, right in front of him when he
sits at the glass. Written beside the bridge as glass_bridge_ends.glb, which ArkModule hangs in like the pipe ends of the other stops.
    $BPY art/bow_sill.py
"""
from kit import *; from dress import *; from parts_bow import _scr
m = Mod('glass_bridge_ends', 28, 5); XL = (-2.15, -.62, .62, 2.15); Z = -27.975
m.add(rail([(-2.985, -.006, Z), (2.985, -.006, Z)], .030, .022, .004, 0), 'chrome', rnd=.4); m.add(rail([(-2.93, .0062, Z), (2.93, .0062, Z)], .010, .004, .001, 0), 'gun', rnd=.4)
for x in XL: m.add(prism(octo(.060, .072, .014), .020, .004), 'gun', (x, -.004, Z + .030), rot=(-90, 0, 0), rnd=.5); m.add(_scr(.0085), 'steel', (x, .0065, Z + .046))      # a shoe where each long bar meets it
for s in (-1, 1): m.add(prism(octo(.12, .090, .022), .024, .004), 'gun', (s * 2.93, -.004, Z + .018), rot=(-90, 0, 0), rnd=.5); [m.add(_scr(.0085), 'steel', (s * 2.93 + d, .0085, Z + .030)) for d in (-.036, .036)]
m.marks = []; print(m.save(bake=False)); import os; j = os.path.join(OUT, 'ark', 'glass_bridge_ends.json'); os.path.exists(j) and os.remove(j)

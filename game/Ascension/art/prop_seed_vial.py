"""
What he brings home to the Grove: a small glass vial with something alive in it, on a grip that fits his fist. Origin in the middle of the grip, glass up.
glow_seed is the living part: src/Expedition/GroveEnding.cs lets it sink down through the grip into the soil.
    $BPY art/prop_seed_vial.py
"""
from kit import *; from dress import *; from parts_starboard import ball
m = Mod('seed_vial', 0, 7, folder='props')
m.add(lathe([(0, -.052), (.0100, -.052), (.0130, -.048), (.0130, -.041), (.0116, -.038), (.0116, .031), (.0130, .034), (.0130, .040), (0, .040)], 40, .0010), 'gun', rnd=.4)
for y in np.arange(-.032, .028, .0075): m.add(lathe([(.0113, y - .0021), (.0125, y - .0012), (.0125, y + .0012), (.0113, y + .0021)], 40, .0003), 'rubber', rnd=.5)
m.add(lathe([(0, -.100), (.0014, -.099), (.0034, -.088), (.0050, -.070), (.0062, -.055), (.0092, -.0515), (0, -.0515)], 28, .0004), 'brass', rnd=.4)      # the point that goes into the soil
m.add(lathe([(0, .0395), (.0178, .0415), (.0196, .0450), (.0196, .0475), (.0180, .0505), (0, .0505)], 48, .0008), 'brass', rnd=.4)
P = [(.0186, .0500), (.0194, .0570), (.0194, .0870), (.0168, .0985), (.0098, .1058)]      # three ribs that guard the glass
for i in range(3): a = i * tau / 3 + .5; m.add(tube([(math.cos(a) * r, y, math.sin(a) * r) for r, y in P], .0011, 8, .008), 'brass', rnd=.4)
m.add(lathe([(0, .1035), (.0098, .1035), (.0108, .1065), (.0082, .1115), (.0040, .1130), (.0040, .1165), (0, .1175)], 32, .0006), 'brass', rnd=.4)
m.add(lathe([(0, .0505), (.0150, .0505), (.0130, .0545), (.0070, .0570), (0, .0578)], 36, .0006), 'dark', rnd=.5)      # a pinch of its own ground
m.part('glass_bulb'); m.add(lathe([(.0166, .0500), (.0176, .0560), (.0176, .0865), (.0152, .0970), (.0090, .1035)], 48, .0005), 'glass')
m.part('glow_seed', (0, .066, 0)); m.add(ball(.0046, 22), 'glow_life', (0, .0660, 0)); m.add(tube([(0, .057, 0), (.0008, .062, .0004), (0, .066, 0), (-.0006, .0745, .0003), (.0006, .0815, 0)], .0009, 7, .004), 'glow_life')
for s, y, l in ((-1, .0745, .0085), (1, .0790, .0070)): m.add(tube([(0, y, 0), (s * l * .5, y + l * .42, .0010), (s * l, y + l * .36, .0020)], .0013, 7, .003), 'glow_life')
m.marks = []; print(m.save(bake=True))

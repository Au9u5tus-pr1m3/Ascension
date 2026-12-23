"""The four landing craft as pieces for the lab table, each standing on its own origin, bow towards -z. Real size: about as long as a hand."""
from parts_lab import *
m = Mod('lab_windows_craft', 0, 23)
for name, make in CRAFTS: m.part('mv_craft_' + name, (0, 0, 0)); make(m)
m.save()

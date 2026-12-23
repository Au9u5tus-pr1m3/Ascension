"""
Builds every sound in the game.
  python art/audio_build.py                 all cues, then data/cues.md
  python art/audio_build.py step_ hum_arch  only cues whose names start so
  python art/audio_build.py mus_cruise=     exactly that cue
  python art/audio_build.py 0/4 step_ ui_   a quarter of the work, to share it between processes
  python art/audio_build.py --doc           only rewrite data/cues.md from the finished files
engine_loop and brake_loop are made before the cues that must join them.
"""
import sys, time, os
from audio_lib import *
import importlib
for m in ("audio_move", "audio_beds", "audio_machines", "audio_doors", "audio_controls", "audio_crawlers", "audio_ui", "audio_flight", "audio_gate", "audio_jump", "audio_lift", "audio_survey", "audio_grove", "audio_music", "audio_dark", "audio_table"):
    if os.path.exists(os.path.join(HERE, m + ".py")): importlib.import_module(m)
import audio_calm        # last: it goes over everything that runs all the time

def build(c):
    t = time.time(); x = master(c["fn"](c), c); write(c["name"], x, c["q"]); return x, time.time() - t

if __name__ == "__main__":
    a = sys.argv[1:]
    if a[:1] != ["--doc"]:
        part = None
        if a and "/" in a[0]: i, k = map(int, a.pop(0).split("/")); part = (i, k)
        todo = [c for n, c in CUES.items() if not a or any(n == p[:-1] if p.endswith("=") else n.startswith(p) for p in a)]
        if part: todo = todo[part[0]::part[1]]
        t0 = time.time()
        for c in todo:
            x, s = build(c); print(f"{c['name']:18s} {x.shape[-1]/SR:6.2f}s  pk {20*np.log10(np.abs(x).max()+1e-9):6.1f}  {loud(x, None if c['loop'] or c['role']=='music' else c['win'], c['loop']):6.1f} LU  ({s:.1f}s)", flush=True)
        print(f"{len(todo)} cues in {time.time()-t0:.0f}s")
    if not a or a[:1] == ["--doc"]:
        if os.path.exists(os.path.join(HERE, "audio_doc.py")): import audio_doc; audio_doc.main()

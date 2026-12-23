"""Builds many models at once: python build_all.py "mod_links.py node" mod_gyroscope.py ...  (three at a time; on Praj's PC through bl2.py)"""
import subprocess, sys, time
from concurrent.futures import ThreadPoolExecutor
def go(a):
    t = time.time(); r = subprocess.run([sys.executable] + a.split(), capture_output=True, text=True); o = [l.strip() for l in (r.stdout + r.stderr).splitlines() if 'triangles' in l or 'ends:' in l]
    return f'[{a} {time.time() - t:.0f}s exit {r.returncode}] ' + ' | '.join(o[-4:]) + ('' if r.returncode == 0 else '\n' + r.stderr[-1100:])
if __name__ == '__main__':
    with ThreadPoolExecutor(3) as ex:
        for l in ex.map(go, sys.argv[1:]): print(l, flush=True)

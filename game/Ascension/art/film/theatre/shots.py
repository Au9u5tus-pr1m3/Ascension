import sys, time, cv2, numpy as np
from sand import film
def still(sc, args, name, W=960, H=402, S=8, cols=2, **k):
    """python sN.py 75 76.5 ... : those moments as one sheet."""
    out = []; big = '--big' in args; args = [a for a in args if a != '--big']
    if big: W, H, S, cols = 1920, 804, 14, 1
    for a in args:
        t = float(a); t1 = time.time(); x = film(sc.frame(t, W, H, S), expo=getattr(sc, 'expo', .9), **k); print(f'{t:7.2f}  {time.time() - t1:.1f}s', flush=True); cv2.putText(x, f'{t:.2f}', (8, 18), 0, .5, (200, 200, 200), 1, 16); out.append(x)
    while len(out) % cols: out.append(np.zeros_like(out[0]))
    cv2.imwrite(f'/home/claude/work/{name}.jpg', np.vstack([np.hstack(out[i:i + cols]) for i in range(0, len(out), cols)]), [1, 90])
def lit(sc, args, name, look, W=960, H=402, S=8, cols=2):
    """The same, in the light of the shadow theatre."""
    import lantern as LA; out = []; big = '--big' in args; args = [a for a in args if a != '--big']
    if big: W, H, S, cols = 1920, 804, 14, 1
    for a in args:
        t = float(a); t1 = time.time(); r = sc.layers(t, W, H, S); x = film(LA.show(*r, t, **look(t)), glow=.28, expo=1., sat=1., vign=0); print(f'{t:7.2f}  {time.time() - t1:.1f}s', flush=True)
        if not big: cv2.putText(x, f'{t:.2f}', (8, 18), 0, .5, (200, 200, 200), 1, 16)
        out.append(x)
    while len(out) % cols: out.append(np.zeros_like(out[0]))
    cv2.imwrite(f'/home/claude/work/{name}.jpg', np.vstack([np.hstack(out[i:i + cols]) for i in range(0, len(out), cols)]), [1, 91])

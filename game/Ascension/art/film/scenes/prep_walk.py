"""The small figure that walks: her shape in nine poses and the way between them."""
import cv2, numpy as np
from rife import between
from mask2 import walker, K
HEAD = {0: (106, 78, 5.6, 9.0), 1: (107, 74, 6.0, 9.6), 2: (106, 62, 6.4, 10.5), 3: (106, 54, 6.8, 11.0)}       # where the glare had eaten the head (x, y, half width, half height at .48)
o = []
for i in range(9):
    g, _ = walker(i); h, w = g.shape; g = cv2.GaussianBlur(g, (0, 0), .9).astype(np.float32); m = np.clip((248 - g) / 14, 0, 1); q = np.ones_like(m)
    ys = np.arange(h) / .48 ** 0; foot = {0: 196, 1: 200, 2: 202, 3: 210, 4: 231, 5: 238, 6: 242, 7: 244, 8: 229}[i] / .48; m[int(foot):] = 0; hd = {0: 66, 1: 61, 2: 50, 3: 41, 4: 33, 5: 29, 6: 21, 7: 14, 8: 14}[i] / .48; m[:int(hd)] = 0; m[:, :int(68 / .48)] = 0; m[:, int(142 / .48):] = 0
    m = (m * 255).astype(np.uint8)
    if i in HEAD: x, y, a, b = [v / .48 for v in HEAD[i]]; cv2.ellipse(m, (int(x), int(y)), (int(a), int(b)), 0, 0, 360, 255, -1, cv2.LINE_AA)
    # BUN: her hair is up, as in the close shots
    tx, ty, hw, hh = {0: (106, 69, 5.6, 9), 1: (107, 64.5, 6, 9.6), 2: (106, 51.5, 6.4, 10.5), 3: (106, 43, 6.9, 11), 4: (107.5, 35.5, 7.6, 12), 5: (105, 31, 8.2, 12.6), 6: (106.5, 22.5, 9, 13.4), 7: (108, 15.5, 9, 14), 8: (106, 16.5, 8.4, 13)}[i]; cv2.ellipse(m, (int(tx / .48), int((ty - hh * .10) / .48)), (int(hw * .74 / .48), int(hh * .42 / .48)), 0, 0, 360, 255, -1, cv2.LINE_AA)
    m = cv2.morphologyEx(m, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (3, 3))); f = (m > 120).astype(np.uint8); n, lab, st, _ = cv2.connectedComponentsWithStats(f); f = (lab == 1 + np.argmax(st[1:, 4])).astype(np.uint8) * 255
    inv = 255 - f; n, lab, st, _ = cv2.connectedComponentsWithStats((inv > 0).astype(np.uint8)); hole = np.isin(lab, [k for k in range(1, n) if st[k, 4] < 90]); f[hole] = 255; f = cv2.GaussianBlur(f, (0, 0), 1.7); f = np.clip((f.astype(np.float32) - 118) / 70 + .5, 0, 1); o.append((f * 255).astype(np.uint8))
S = np.stack(o); np.save(K + 'walk.npy', S); T = np.arange(1, 8) / 8; F, G, M = [], [], []
for i in range(8):
    a, b = (cv2.cvtColor(255 - cv2.GaussianBlur(q, (0, 0), 1.0), cv2.COLOR_GRAY2RGB) for q in (S[i], S[i + 1])); r = [between(a, b, t) for t in T]; F.append(np.stack([x[0] for x in r])); G.append(np.stack([x[1] for x in r])); M.append(np.stack([x[2] for x in r])); print(i, flush=True)
np.savez(K + 'walkflow.npz', F=np.stack(F).astype(np.float16), G=np.stack(G).astype(np.float16), M=np.stack(M).astype(np.float16)); cv2.imwrite('/home/claude/work/walker.jpg', np.hstack([cv2.resize(q, None, fx=.48, fy=.48, interpolation=cv2.INTER_AREA) for q in S]), [1, 92])

"""Reader for the CMU motion capture clips (BVH). Free to use, also in things that are sold; credit: "The data used in this project was obtained
from mocap.cs.cmu.edu. The database was created with funding from NSF EIA-0196217."
    from bvh import load
    c = load('137_28')            # /home/claude/mocap/bvh/137_28.bvh, or a path; get.sh fetches files that are not there yet
    c.names, c.parent             # joints in order, parents first; ends of chains are called <joint>_end
    c.offset  (J,3)               # rest offsets from the parent, in metres. Rest pose: T, facing +Z, +X is his left, Y up
    c.pos     (F,J,3)             # world position of every joint in metres
    c.rot     (F,J,3,3)           # world rotation of every joint: turns a rest direction into the direction it has now (identity in the T pose)
    c.local   (F,J,3,3)           # the same, relative to the parent
    c.fps                         # true rate of the file, 120 as a rule
Frame 0 is a T pose in many files: skip it with c.cut(seconds, seconds)."""
import numpy as np, os
HERE = os.path.dirname(os.path.abspath(__file__)); M = 0.0254 / 0.45   # the old ASF unit in metres
def _axis(a, k):
    c, s = np.cos(a), np.sin(a); r = np.zeros(a.shape + (3, 3)); i, j = [(1, 2), (2, 0), (0, 1)][k]; r[..., k, k] = 1; r[..., i, i] = c; r[..., j, j] = c; r[..., i, j] = -s; r[..., j, i] = s; return r
def quat(r):
    """Matrix to quaternion (x, y, z, w), without jumps of sign along the first axis."""
    m = np.asarray(r, float); q = np.empty(m.shape[:-2] + (4,)); t = m[..., 0, 0] + m[..., 1, 1] + m[..., 2, 2]
    c = np.stack([1 + 2 * m[..., 0, 0] - t, 1 + 2 * m[..., 1, 1] - t, 1 + 2 * m[..., 2, 2] - t, 1 + t], -1); k = c.argmax(-1); s = np.sqrt(np.maximum(np.take_along_axis(c, k[..., None], -1)[..., 0], 1e-12)) * 2
    a = lambda i, j: m[..., i, j]
    v = [np.stack([s / 4, (a(0, 1) + a(1, 0)) / s, (a(0, 2) + a(2, 0)) / s, (a(2, 1) - a(1, 2)) / s], -1), np.stack([(a(0, 1) + a(1, 0)) / s, s / 4, (a(1, 2) + a(2, 1)) / s, (a(0, 2) - a(2, 0)) / s], -1),
         np.stack([(a(0, 2) + a(2, 0)) / s, (a(1, 2) + a(2, 1)) / s, s / 4, (a(1, 0) - a(0, 1)) / s], -1), np.stack([(a(2, 1) - a(1, 2)) / s, (a(0, 2) - a(2, 0)) / s, (a(1, 0) - a(0, 1)) / s, s / 4], -1)]
    for i in range(4): q = np.where((k == i)[..., None], v[i], q)
    if q.ndim > 1:
        f = np.sign((q[1:] * q[:-1]).sum(-1)); f[f == 0] = 1; f = np.cumprod(f, 0); q[1:] *= f[..., None]
    return q
def mat(q):
    x, y, z, w = np.moveaxis(np.asarray(q, float) / np.maximum(np.linalg.norm(q, axis=-1, keepdims=True), 1e-12), -1, 0)
    return np.stack([np.stack([1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], -1), np.stack([2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], -1), np.stack([2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)], -1)], -2)
class Clip:
    def __init__(s, names, parent, offset, root, local, fps, name=''):
        s.names, s.parent, s.offset, s.root, s.local, s.fps, s.name = names, parent, offset, root, local, fps, name; s.i = {n: k for k, n in enumerate(names)}; F, J = local.shape[:2]; s.rot = np.empty((F, J, 3, 3)); s.pos = np.empty((F, J, 3))
        for j in range(J):
            p = parent[j]
            if p < 0: s.rot[:, j] = local[:, j]; s.pos[:, j] = root
            else: s.rot[:, j] = s.rot[:, p] @ local[:, j]; s.pos[:, j] = s.pos[:, p] + np.einsum('fab,b->fa', s.rot[:, p], offset[j])
    def __len__(s): return len(s.local)
    @property
    def seconds(s): return len(s.local) / s.fps
    def _new(s, root, local, fps=None): return Clip(s.names, s.parent, s.offset, root, local, fps or s.fps, s.name)
    def cut(s, a, b=None): a = int(round(a * s.fps)); b = len(s) if b is None else int(round(b * s.fps)); return s._new(s.root[a:b], s.local[a:b])
    def at(s, fps):
        """The same clip at another frame rate."""
        n = max(2, int(round((len(s) - 1) * fps / s.fps)) + 1); t = np.linspace(0, len(s) - 1, n); i = np.minimum(t.astype(int), len(s) - 2); k = (t - i); q = quat(s.local); q = q[i] * (1 - k)[:, None, None] + q[i + 1] * k[:, None, None]
        return s._new(s.root[i] * (1 - k)[:, None] + s.root[i + 1] * k[:, None], mat(q), fps)
    def smooth(s, seconds):
        """Take the tremble out: a running average over that many seconds."""
        n = max(1, int(round(seconds * s.fps)) | 1); w = np.hanning(n + 2)[1:-1]; w /= w.sum(); f = lambda x: np.apply_along_axis(lambda v: np.convolve(np.pad(v, n // 2, 'edge'), w, 'valid'), 0, x); return s._new(f(s.root), mat(f(quat(s.local))))
    def loop(s, seconds=0.4, travel=True):
        """Make the end run into the beginning over the last part. travel: the walk across the floor is left out of the join and kept as c.stride (metres in one round)."""
        n = int(round(seconds * s.fps)); F = len(s) - n; w = 0.5 - 0.5 * np.cos(np.pi * (np.arange(n) + .5) / n); q = quat(s.local); r = s.root.copy(); step = np.zeros(3)
        if travel: step = (r[F:].mean(0) - r[:n].mean(0)) * [1, 0, 1]
        a, b = q[:n].copy(), q[F:F + n]; sg = np.sign((a * b).sum(-1, keepdims=True)); q = q[:F].copy(); q[:n] = b * sg * (1 - w)[:, None, None] + a * w[:, None, None]; o = r[:F].copy(); o[:n] = (r[F:F + n] - step) * (1 - w)[:, None] + r[:n] * w[:, None]
        c = s._new(o, mat(q)); c.stride = step; return c
    def turned(s, degrees=None):
        """Turn the whole clip about the vertical and put its first frame at the origin. Without a number: so that he faces +Z on average."""
        if degrees is None: f = s.rot[:, 0] @ [0, 0, 1.0]; f = f.mean(0); a = -np.arctan2(f[0], f[2])
        else: a = np.radians(degrees)
        R = _axis(np.array(a), 1); l = s.local.copy(); l[:, 0] = R @ l[:, 0]; o = s.root[0] * [1, 0, 1]; return s._new((s.root - o) @ R.T, l)
def load(name, scale=M):
    p = name if os.path.sep in name else os.path.join(HERE, 'bvh', name + '.bvh')
    if not os.path.exists(p): os.system(f'{HERE}/get.sh {name}')
    names, parent, off, chan, st, cur = [], [], [], [], [], -1; f = open(p)
    for l in f:
        w = l.split()
        if not w: continue
        if w[0] in ('ROOT', 'JOINT'): names.append(w[1]); parent.append(cur); st.append(cur); cur = len(names) - 1; chan.append([]); off.append([0, 0, 0])
        elif w[0] == 'End': names.append(names[cur] + '_end'); parent.append(cur); st.append(cur); cur = len(names) - 1; chan.append([]); off.append([0, 0, 0])
        elif w[0] == 'OFFSET': off[cur] = [float(x) for x in w[1:4]]
        elif w[0] == 'CHANNELS': chan[cur] = w[2:]
        elif w[0] == '}': cur = st.pop()
        elif w[0] == 'Frames:': n = int(w[1])
        elif w[0] == 'Frame': dt = float(w[2]); break
    d = np.array(f.read().split(), float).reshape(n, -1); J = len(names); local = np.tile(np.eye(3), (n, J, 1, 1)); root = np.zeros((n, 3)); k = 0
    for j, c in enumerate(chan):
        for x in c:
            i = 'XYZ'.index(x[0])
            if x.endswith('position'): root[:, i] = d[:, k]
            else: local[:, j] = local[:, j] @ _axis(np.radians(d[:, k]), i)
            k += 1
    return Clip(names, parent, np.array(off) * scale, root * scale, local, round(1 / dt, 3), os.path.basename(p)[:-4])
if __name__ == '__main__':
    import sys, glob
    for p in sorted(glob.glob(HERE + '/bvh/*.bvh')) if len(sys.argv) < 2 else sys.argv[1:]:
        c = load(p if '/' in p else p); h = c.pos[len(c) // 3:, 0, 1]; print(f"{c.name:8s} {c.seconds:6.1f} s at {c.fps:.0f}  hips {np.median(h):.2f} m ({h.min():.2f} to {h.max():.2f})  travel {np.linalg.norm((c.pos[-1, 0] - c.pos[len(c) // 10, 0]) * [1, 0, 1]):.1f} m")

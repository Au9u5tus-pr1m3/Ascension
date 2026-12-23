"""
Finds things that hang in the air. Every piece of a model must touch the rest of it, within a centimetre.
Runs a model script as it is, but looks at what it made instead of saving it:
    $BPY art/float_check.py mod_stack_walk.py            a stop
    $BPY art/float_check.py mod_crossings.py core_bridge  with its own arguments
    options: --reach .012  how near counts as touching, --all  also things smaller than 2 cm
A piece touches another if one of its edges goes through it, or if it lies against it. A bolt that is wholly inside something is listed too, but nobody sees it.
"""
import sys, os, runpy, numpy as np, kit
from embreex import rtcore_scene as rs; from embreex.mesh_construction import TriangleMesh
A = sys.argv[1:]; REACH = float(A.pop(A.index('--reach') + 1)) if '--reach' in A else .012; ALL = '--all' in A; A = [a for a in A if not a.startswith('--')]

def joined(P):
    """P: list of (part, material, Piece). Gives for each piece the number of the group it hangs together with."""
    n = len(P); V = np.vstack([q.V for _, _, q in P]).astype(np.float32); o = np.cumsum([0] + [len(q.V) for _, _, q in P]); T = np.vstack([q.T + k for (_, _, q), k in zip(P, o)]); own = np.repeat(np.arange(n), [len(q.T) for _, _, q in P]); vo = np.repeat(np.arange(n), np.diff(o)); N = np.vstack([q.N for _, _, q in P]).astype(np.float32)
    sc = rs.EmbreeScene(); TriangleMesh(sc, V[T]); up = np.arange(n)
    def root(i):
        while up[i] != i: up[i] = up[up[i]]; i = up[i]
        return i
    E = np.unique(np.sort(np.vstack([T[:, [0, 1]], T[:, [1, 2]], T[:, [2, 0]]]), axis=1), axis=0); d = V[E[:, 1]] - V[E[:, 0]]; L = np.linalg.norm(d, axis=1); k = L > 2e-4; E, d, L = E[k], d[k], L[k]; d /= L[:, None]
    for org, dr, ln, who in ((V[E[:, 0]], d, L, vo[E[:, 0]]), (V, N, np.full(len(V), REACH, np.float32), vo), (V, -N, np.full(len(V), REACH, np.float32), vo)):
        at = np.full(len(org), 5e-5, np.float32); live = np.arange(len(org))
        for _ in range(9):
            if not len(live): break
            r = sc.run((org[live] + dr[live] * at[live, None]).astype(np.float32), dr[live].astype(np.float32), dists=(ln[live] - at[live]).astype(np.float32), output=1); h = r['primID'] >= 0; live, t, f = live[h], r['tfar'][h], own[r['primID'][h]]; other = f != who[live]
            for a, b in np.unique(np.stack([who[live][other], f[other]], 1), axis=0): a, b = root(a), root(b); up[max(a, b)] = min(a, b)
            at[live] += t + 2e-4; live = live[~other & (at[live] < ln[live])]
    return np.array([root(i) for i in range(n)])
def look(name, P):
    if not P: return
    g = joined(P); ids, cnt = np.unique(g, return_counts=True); tri = np.array([len(q.T) for _, _, q in P]); main = ids[np.argmax([tri[g == i].sum() for i in ids])]; out = []
    for i in ids:
        if i == main: continue
        k = np.flatnonzero(g == i); lo = np.min([P[j][2].V.min(0) for j in k], 0); hi = np.max([P[j][2].V.max(0) for j in k], 0); s = float(np.linalg.norm(hi - lo))
        if s > .02 or ALL: out.append((s, len(k), (lo + hi) / 2, hi - lo, sorted({P[j][0] for j in k}), sorted({P[j][1] for j in k})))
    print(f'{name}: {len(P)} pieces, {len(out)} groups in the air')
    for s, n, c, e, p, m in sorted(out, key=lambda x: -x[0])[:60]: print(f'   {s:5.2f} m across, {n:3d} pieces, middle ({c[0]:.2f}, {c[1]:.2f}, {c[2]:.2f}), size ({e[0]:.2f}, {e[1]:.2f}, {e[2]:.2f}), {" ".join(p)}: {" ".join(m)}')
def pieces(p, name): return [(name, m, t[0]) for m, l in p.by.items() for t in l if len(t[0].T)]
def check(m, *a, **k): look(m.id, [x for n, p in m.parts.items() if not n.endswith('-colonly') for x in pieces(p, n)]); return 0
def kits(m, *a, **k): [look(f'{m.id} {n}', pieces(p, n)) for n, p in m.parts.items()]; return {}
if __name__ == '__main__':
    kit.Mod.save = check
    try: import parts_stacks; parts_stacks.Kit.write = kits
    except ImportError: pass
    sys.argv = A; sys.path.insert(0, os.path.dirname(os.path.abspath(A[0]))); runpy.run_path(A[0], run_name='__main__')

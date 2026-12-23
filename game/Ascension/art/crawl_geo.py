"""The triangles of a stop, and exact questions about them. Reads the GLB itself, so nothing has to be imported first.
The C part (crawl_geo.c) is compiled on first use and kept in the system's temporary folder."""
import os, sys, json, struct, ctypes as ct, subprocess, hashlib, tempfile
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); GAME = os.environ.get('GAME_DIR') or os.path.normpath(os.path.join(HERE, '..')); ARK = os.path.join(GAME, 'assets', 'models', 'ark'); PROPS = os.path.join(GAME, 'assets', 'models', 'props')

def _lib():
    c = os.path.join(HERE, 'crawl_geo.c'); k = hashlib.md5(open(c, 'rb').read()).hexdigest()[:10]; so = os.path.join(tempfile.gettempdir(), f'crawl_geo_{k}.so')
    if not os.path.exists(so): subprocess.run(['gcc', '-O3', '-march=native', '-ffast-math', '-fopenmp', '-shared', '-fPIC', '-o', so + str(os.getpid()), c, '-lm'], check=True); os.replace(so + str(os.getpid()), so)
    L = ct.CDLL(so); L.bvh_new.restype = ct.c_void_p; L.bvh_new.argtypes = [ct.c_void_p, ct.c_int32]; L.bvh_free.argtypes = [ct.c_void_p]; return L
L = _lib(); F = np.float32; P = lambda a: None if a is None else a.ctypes.data_as(ct.c_void_p); f32 = lambda a: np.ascontiguousarray(a, F)
unit = lambda v: v / (np.linalg.norm(v, axis=-1, keepdims=True) + 1e-12)

class Tris:
    """A soup of triangles (n, 3, 3) that can be asked about."""
    def __init__(s, tri):
        s.t = f32(tri).reshape(-1, 3, 3); s.h = L.bvh_new(P(s.t), len(s.t)); e = np.cross(s.t[:, 1] - s.t[:, 0], s.t[:, 2] - s.t[:, 0]); s.n = f32(unit(e))
    def __del__(s):
        if getattr(s, 'h', None): L.bvh_free(ct.c_void_p(s.h)); s.h = None
    def rays(s, o, d, far=1.):
        """Distance along each ray (far when nothing is hit) and the triangle, -1 for none."""
        o, d = np.broadcast_arrays(f32(o), f32(d)); q = o.shape[:-1]; o, d = f32(o.reshape(-1, 3)), f32(d.reshape(-1, 3)); n = len(o); r = f32(np.broadcast_to(far, q).reshape(-1)); t = np.empty(n, F); i = np.empty(n, np.int32)
        L.bvh_rays(ct.c_void_p(s.h), ct.c_int64(n), P(o), P(d), P(r), P(t), P(i)); return t.reshape(q), i.reshape(q)
    def near(s, p, most=1.):
        """Distance to the nearest triangle, the point on it, and which."""
        p = f32(p); q = p.shape[:-1]; p = f32(p.reshape(-1, 3)); n = len(p); r = f32(np.broadcast_to(most, q).reshape(-1)); d = np.empty(n, F); w = np.empty((n, 3), F); i = np.empty(n, np.int32); L.bvh_near(ct.c_void_p(s.h), ct.c_int64(n), P(p), P(r), P(d), P(w), P(i)); return d.reshape(q), w.reshape(q + (3,)), i.reshape(q)
    def bars(s, a, b, most=.2):
        """Distance from each straight bar to the nearest triangle, and which."""
        a, b = np.broadcast_arrays(f32(a), f32(b)); q = a.shape[:-1]; a, b = f32(a.reshape(-1, 3)), f32(b.reshape(-1, 3)); n = len(a); r = f32(np.broadcast_to(most, q).reshape(-1)); d = np.empty(n, F); i = np.empty(n, np.int32); L.bvh_bars(ct.c_void_p(s.h), ct.c_int64(n), P(a), P(b), P(r), P(d), P(i)); return d.reshape(q), i.reshape(q)

class Grid:
    """Cells of size h over a box, for distance fields. Index order [z, y, x]."""
    def __init__(s, lo, hi, h): s.h = h; s.o = f32(lo); s.n = np.array(np.ceil((np.asarray(hi) - lo) / h), np.int32); s.g = np.zeros(s.n[::-1], np.uint8)
    def mark(s, tri, val=1, M=None): t = f32(tri); L.mark(P(t), ct.c_int64(len(t)), P(None if M is None else f32(M)), P(s.o), ct.c_float(s.h), P(s.n), P(s.g), ct.c_uint8(val))
    def field(s, g, val=1): g = np.ascontiguousarray(g, np.uint8); d = np.empty(g.shape, F); L.field(P(g), ct.c_uint8(val), P(s.n), ct.c_float(s.h), P(d)); return d
    def centre(s, i): """[z, y, x] to metres."""; return s.o + (np.asarray(i)[..., ::-1] + .5) * s.h
    def cell(s, p): return np.floor((np.asarray(p) - s.o) / s.h).astype(int)[..., ::-1]
    def at(s, d, p):
        """The value of a field at any point, drawn straight between cells."""
        q = (np.asarray(p, float) - s.o) / s.h - .5; i = np.clip(np.floor(q).astype(int), 0, s.n - 2); f = np.clip(q - i, 0, 1); v = 0.
        for a in (0, 1):
            for b in (0, 1):
                for c in (0, 1): v = v + d[i[..., 2] + c, i[..., 1] + b, i[..., 0] + a] * (f[..., 0] if a else 1 - f[..., 0]) * (f[..., 1] if b else 1 - f[..., 1]) * (f[..., 2] if c else 1 - f[..., 2])
        return v
    def slope(s, d, p, e=None):
        e = e or s.h; p = np.asarray(p, float); return np.stack([s.at(d, p + np.eye(3)[k] * e) - s.at(d, p - np.eye(3)[k] * e) for k in range(3)], -1) / (2 * e)

def rot(x, y, z):
    """Godot's Euler order (YXZ), degrees."""
    a, b, c = np.radians([x, y, z]); X = np.array([[1, 0, 0], [0, np.cos(a), -np.sin(a)], [0, np.sin(a), np.cos(a)]]); Y = np.array([[np.cos(b), 0, np.sin(b)], [0, 1, 0], [-np.sin(b), 0, np.cos(b)]]); Z = np.array([[np.cos(c), -np.sin(c), 0], [np.sin(c), np.cos(c), 0], [0, 0, 1]]); return Y @ X @ Z
_CT = {5126: np.float32, 5125: np.uint32, 5123: np.uint16, 5121: np.uint8}
def read(path):
    """Every mesh in a GLB: list of dict(name, chain of names above it, mat, tri (n,3,3) in the file's own space)."""
    b = open(path, 'rb').read(); jl = struct.unpack('<I', b[12:16])[0]; g = json.loads(b[20:20 + jl]); bn = memoryview(b)[28 + jl:]; out = []
    def acc(i):
        a = g['accessors'][i]; v = g['bufferViews'][a['bufferView']]; n = {'VEC3': 3, 'SCALAR': 1, 'VEC2': 2, 'VEC4': 4}[a['type']]; return np.frombuffer(bn, _CT[a['componentType']], a['count'] * n, v.get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(a['count'], n)
    def qm(q): x, y, z, w = q; return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
    def walk(i, R, t, up):
        n = g['nodes'][i]; R2 = R @ (qm(n['rotation']) if 'rotation' in n else np.eye(3)) @ np.diag(n.get('scale', [1, 1, 1])); t2 = t + R @ np.array(n.get('translation', [0, 0, 0]), float); up = up + [n.get('name', '')]
        if 'mesh' in n:
            for p in g['meshes'][n['mesh']]['primitives']:
                v = acc(p['attributes']['POSITION']) @ R2.T + t2; f = acc(p['indices']).reshape(-1, 3).astype(np.int64) if 'indices' in p else np.arange(len(v)).reshape(-1, 3); out.append(dict(name=n.get('name', ''), chain=up, mat=g['materials'][p['material']]['name'] if 'material' in p else '', tri=f32(v[f]), R=R2, t=t2))
        for c in n.get('children', []): walk(c, R2, t2, up)
    for r in g['scenes'][g.get('scene', 0)]['nodes']: walk(r, np.eye(3), np.zeros(3), [])
    return out

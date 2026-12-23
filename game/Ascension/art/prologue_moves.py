"""Real movement for the film's people. Clips from the CMU library (mocap.cs.cmu.edu, free to use; "The database was created with funding from NSF EIA-0196217") are put
on our bodies: every joint turns as the actor's did, planted feet stay where they are, and hands that should touch something reach it. Written to moves.json for the game.
   python3 prologue_moves.py <folder of .bvh files> <out folder>"""
import sys, os, json, base64, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from prologue_body import *
import prologue_bvh as bvh
N = len(JOINTS); PAR = [JI[j[1]] if j[1] else -1 for j in JOINTS]
def _order():
    o = []; [o.append(i) for i in range(N) if PAR[i] < 0]
    while len(o) < N: o += [i for i in range(N) if i not in o and PAR[i] in o]
    return o
ORD = _order()
FROM = {'hips': 'Hips', 'spine': 'Spine', 'chest': 'Spine1', 'neck': 'Neck1', 'head': 'Head'}
for s, l in (('L', 'Left'), ('R', 'Right')): FROM.update({f'clav_{s}': l + 'Shoulder', f'arm_{s}': l + 'Arm', f'fore_{s}': l + 'ForeArm', f'hand_{s}': l + 'Hand', f'thigh_{s}': l + 'UpLeg', f'shin_{s}': l + 'Leg', f'foot_{s}': l + 'Foot', f'toe_{s}': l + 'ToeBase'})
def frame(x, z): x = unit(x); z = unit(np.asarray(z, float) - x * (np.asarray(z, float) @ x)); return np.stack([x, np.cross(z, x), z], 1)
class Figure:
    """The bones of one of our people at ease, and how each lines up with the actor's T pose."""
    def __init__(s, n):
        """n: a Human in its resting pose."""
        J = s.J = n.J; s.n = n; s.R = [np.eye(3)] * N; Z = np.array([0, 0, 1.]); X = np.array([1., 0, 0])
        for q, k in (('L', 1), ('R', -1)):
            i = lambda b: J[JI[b + '_' + q]]; l = q.lower(); K = lambda f, c: n.V[np.unique(GROUP[f'joint-{l}-finger-{f}-{c}'])].mean(0); w = i('hand'); back = unit(np.cross(K(2, 1) - w, K(5, 1) - w)) * k; mid = unit((K(3, 1) + K(4, 1)) / 2 - w); toe = n.V[np.unique(GROUP[f'joint-{l}-foot-1'])].mean(0) - i('foot'); out = np.arctan2(toe[0], toe[2]); fw = np.array([np.sin(out), 0, np.cos(out)])
            T = frame(k * X, Z)
            for b, d in (('arm', i('fore') - i('arm')), ('fore', i('hand') - i('fore'))): s.R[JI[f'{b}_{q}']] = T @ frame(d, Z).T
            H = lambda x, y: np.stack([unit(x), unit(y - unit(x) * (y @ unit(x))), np.cross(unit(x), unit(y - unit(x) * (y @ unit(x))))], 1)
            s.R[JI[f'hand_{q}']] = H(k * X, np.array([0, 1., 0])) @ H(mid, back).T
            D = {'thigh': (i('shin') - i('thigh'), (.342 * k, -.94, 0)), 'shin': (i('foot') - i('shin'), (.342 * k, -.94, 0))}
            for b, (d, e) in D.items(): s.R[JI[f'{b}_{q}']] = frame(e, Z) @ frame(d, fw).T
            for b in ('foot', 'toe'): s.R[JI[f'{b}_{q}']] = rot(0, np.degrees(k * .094 - out), 0)
        s.leg = np.linalg.norm(J[JI['shin_L']] - J[JI['thigh_L']]) + np.linalg.norm(J[JI['foot_L']] - J[JI['shin_L']]); s.sole = {q: [J[JI['foot_' + q]] * [1, 0, 1] + [0, 0, -.045], J[JI['toe_' + q]] * [1, 0, 1], J[JI['toe_' + q]] * [1, 0, 1] + [0, 0, .07]] for q in 'LR'}
    def fk(s, G, root):
        """World turns (F,N,3,3) and hip positions (F,3) to joint positions."""
        P = np.zeros((len(G), N, 3)); P[:, 0] = root
        for i in ORD[1:]: p = PAR[i]; P[:, i] = P[:, p] + np.einsum('fab,b->fa', G[:, p], s.J[i] - s.J[p])
        return P
    def point(s, G, P, joint, at): return P[:, JI[joint]] + np.einsum('fab,b->fa', G[:, JI[joint]], np.asarray(at) - s.J[JI[joint]])
def twist_split(G, fig):
    """The turn of the hand is shared by the lower half of the forearm, that of the upper arm fades towards the shoulder."""
    for q in 'LR':
        a, f, h, c = (JI[f'{b}_{q}'] for b in ('arm', 'fore', 'hand', 'clav')); ax = unit(fig.J[h] - fig.J[f]); G[:, JI['foret_' + q]] = G[:, f] @ part_twist(np.swapaxes(G[:, f], 1, 2) @ G[:, h], ax, .5); ax = unit(fig.J[f] - fig.J[a]); L = np.swapaxes(G[:, c], 1, 2) @ G[:, a]; G[:, JI['armt_' + q]] = G[:, a] @ np.swapaxes(part_twist(L, ax, .55), 1, 2)
    return G
def part_twist(L, ax, k):
    q = bvh.quat(L); d = q[:, :3] @ ax; a = 2 * np.arctan2(d, q[:, 3]); a = (a + np.pi) % (2 * np.pi) - np.pi; a *= k; K = np.array([[0, -ax[2], ax[1]], [ax[2], 0, -ax[0]], [-ax[1], ax[0], 0]]); return np.eye(3) + np.sin(a)[:, None, None] * K + (1 - np.cos(a))[:, None, None] * (K @ K)
def onto(c, fig, scale=None):
    """A clip on one of our people: world turns and hip path, feet on the floor."""
    B = c.rot; G = np.tile(np.eye(3), (len(c), N, 1, 1))
    for j, b in FROM.items(): G[:, JI[j]] = B[:, c.i[b]] @ fig.R[JI[j]]
    leg = np.linalg.norm(c.offset[c.i['LeftLeg']]) + np.linalg.norm(c.offset[c.i['LeftFoot']]); k = scale or fig.leg / leg; root = c.pos[:, 0] * k; P = fig.fk(G, root); low = np.min([fig.point(G, P, j, p)[:, 1] for q in 'LR' for j, p in zip(('foot_' + q, 'toe_' + q, 'toe_' + q), fig.sole[q])], 0); root[:, 1] -= np.percentile(low, 20); return G, root, k
def smoothstep(x): x = np.clip(x, 0, 1); return x * x * (3 - 2 * x)
def two_bone(fig, G, root, up, mid, end, target, w, turn=None):
    """Bend a limb so that its end is at target (F,3), by weight w (F). turn: world turn of the last joint, or None to keep it."""
    P = fig.fk(G, root); a, b, e = JI[up], JI[mid], JI[end]; A, M, E = P[:, a], P[:, b], P[:, e]; T = E + (target - E) * w[:, None]; l1 = np.linalg.norm(fig.J[b] - fig.J[a]); l2 = np.linalg.norm(fig.J[e] - fig.J[b]); d = T - A; D = np.linalg.norm(d, axis=1); D2 = np.clip(D, abs(l1 - l2) + .01, (l1 + l2) * .9985); u = d / D[:, None]; pole = M - A; pole = unit(pole - u * (pole * u).sum(1, keepdims=True)); x = (l1 ** 2 - l2 ** 2 + D2 ** 2) / (2 * D2); h = np.sqrt(np.maximum(l1 ** 2 - x ** 2, 0)); M2 = A + u * x[:, None] + pole * h[:, None]; E2 = A + u * D2[:, None]
    Q1 = aligns(M - A, M2 - A); Q2 = aligns(np.einsum('fab,fb->fa', Q1, E - M), E2 - M2); old = G.copy(); G[:, a] = Q1 @ G[:, a]; G[:, b] = Q2 @ Q1 @ G[:, b]
    if turn is not None: q0 = bvh.quat(old[:, e]); q1 = bvh.quat(turn); s = np.sign((q0 * q1).sum(1, keepdims=True)); G[:, e] = bvh.mat(q0 * (1 - w)[:, None] + q1 * s * w[:, None])
    return G
def aligns(a, b):
    a, b = unit(a), unit(b); v = np.cross(a, b); c = (a * b).sum(1); K = np.zeros((len(a), 3, 3)); K[:, 0, 1], K[:, 0, 2], K[:, 1, 0], K[:, 1, 2], K[:, 2, 0], K[:, 2, 1] = -v[:, 2], v[:, 1], v[:, 2], -v[:, 0], -v[:, 1], v[:, 0]; return np.eye(3) + K + K @ K / np.maximum(1 + c, 1e-6)[:, None, None]
def lock_feet(fig, G, root, fps, speed=.22, high=.055, ease=.12):
    """A foot that stands still in the recording stands still here."""
    n = max(1, int(ease * fps)); P = fig.fk(G, root); F = len(G)
    for q in 'LR':
        t = fig.point(G, P, 'toe_' + q, fig.sole[q][1]); v = np.linalg.norm(np.gradient(t, 1 / fps, axis=0) * [1, .5, 1], axis=1); v = np.convolve(np.pad(v, 3, 'edge'), np.ones(7) / 7, 'valid'); on = (v < speed) & (t[:, 1] < high); an = P[:, JI['foot_' + q]]; tgt = an.copy(); w = np.zeros(F); i = 0
        while i < F:
            if not on[i]: i += 1; continue
            j = i
            while j < F and on[j]: j += 1
            if j - i > .10 * fps:
                off = t[i:j].mean(0) - t[i:j]; off[:, 1] = -t[i:j, 1] * .8; tgt[i:j] = an[i:j] + off; w[i:j] = 1
                for k in range(1, n):
                    f = smoothstep(1 - k / n)
                    if i - k >= 0 and not on[i - k]: tgt[i - k] = an[i - k] + off[0]; w[i - k] = max(w[i - k], f)
                    if j - 1 + k < F and not on[j - 1 + k]: tgt[j - 1 + k] = an[j - 1 + k] + off[-1]; w[j - 1 + k] = max(w[j - 1 + k], f)
            i = j
        G = two_bone(fig, G, root, 'thigh_' + q, 'shin_' + q, 'foot_' + q, tgt, w)
    return G
def pack(fig, G, root, fps, stride=(0, 0, 0), loop=False):
    """What the game reads: turns relative to the parent as 16 bit quaternions, hip path relative to standing, for a hip height of one."""
    L = G.copy(); 
    for i in range(N):
        if PAR[i] >= 0: L[:, i] = np.swapaxes(G[:, PAR[i]], 1, 2) @ G[:, i]
    q = np.round(bvh.quat(L) * 32767).astype('<i2'); r = ((root - fig.J[0]) / fig.J[0, 1]).astype('<f4'); return dict(fps=fps, n=len(G), loop=bool(loop), stride=[float(x / fig.J[0, 1]) for x in stride], q=base64.b64encode(q.tobytes()).decode(), r=base64.b64encode(r.tobytes()).decode())

# ---- choosing and finishing clips ----
def look_up(G, fig, want, part=.4):
    """Every actor holds the head a little differently in the recordings. want: how far up or down this one should look on average, in degrees."""
    h, n = JI['head'], JI['neck']; z = G[:, h] @ [0, 0, 1.]; now = np.median(np.degrees(np.arcsin(np.clip(z[:, 1], -1, 1)))); d = want - now
    for j, k in ((n, part), (h, 1.)):
        side = unit(np.cross(np.repeat([[0, 1., 0]], len(G), 0), G[:, j] @ [0, 0, 1.])); a = np.radians(-d * k); K = np.zeros((len(G), 3, 3)); K[:, 0, 1], K[:, 0, 2], K[:, 1, 0], K[:, 1, 2], K[:, 2, 0], K[:, 2, 1] = -side[:, 2], side[:, 1], side[:, 2], -side[:, 0], -side[:, 1], side[:, 0]; G[:, j] = (np.eye(3) + np.sin(a) * K + (1 - np.cos(a)) * K @ K) @ G[:, j]
    return G
def cycle(c, least, most, a=.12, blend=.12, moving=.5):
    """The stretch of a walk or run that repeats best."""
    q = c.pos - c.pos[:, :1] * [1, 0, 1]; f = c.fps; best = (1e9, 0, 0); s0 = int(a * f)
    for L in range(int(least * f), int(most * f)):
        for s in range(s0, len(c) - L - int(blend * f), 2):
            d = np.abs(q[s] - q[s + L]).mean() + .5 * np.abs((q[s + 1] - q[s]) - (q[min(s + L + 1, len(q) - 1)] - q[s + L])).mean() * 8
            if d < best[0] and np.linalg.norm((c.pos[s + L, 0] - c.pos[s, 0]) * [1, 0, 1]) > moving * L / f: best = (d, s, L)
    d, s, L = best; x = c.cut(s / f, (s + L) / f + blend).loop(blend); print(f'  {c.name}: {L / f:.2f} s a round, {np.linalg.norm(x.stride) / (L / f):.2f} m a second, misfit {d * 100:.1f} cm'); return x
def hold(G, root, fig, side, at, joint='chest', turn=None, w=1., pole=None):
    """Keep a hand at a place that belongs to another joint. at: that place on the resting body. turn: how the hand is turned from rest, relative to that joint."""
    P = fig.fk(G, root); t = fig.point(G, P, joint, at); W_ = np.broadcast_to(np.asarray(w, float), len(G)); T = None if turn is None else G[:, JI[joint]] @ turn; return two_bone(fig, G, root, 'arm_' + side, 'fore_' + side, 'hand_' + side, t, W_, T)
def grip(back, fingers, fig, side):
    """The turn of a hand whose back looks one way and whose fingers point another."""
    n = fig.n; l = side.lower(); k = 1 if side == 'L' else -1; K = lambda f, c: n.V[np.unique(GROUP[f'joint-{l}-finger-{f}-{c}'])].mean(0); w = fig.J[JI['hand_' + side]]; b0 = unit(np.cross(K(2, 1) - w, K(5, 1) - w)) * k; f0 = unit((K(3, 1) + K(4, 1)) / 2 - w); return frame_yx(back, fingers) @ frame_yx(b0, f0).T
def frame_yx(y, x): x = unit(np.asarray(x, float)); y = np.asarray(y, float); y = unit(y - x * (x @ y)); return np.stack([x, y, np.cross(x, y)], 1)
class Reel:
    def __init__(s, fig, fps=30): s.fig, s.fps, s.out = fig, fps, {}
    def add(s, name, G, root, stride=(0, 0, 0), loop=False, fps=None, fig=None):
        fig = fig or s.fig; G = twist_split(G, fig); s.out[name] = pack(fig, G, root, fps or s.fps, stride, loop); s.last = (fig, G, root); return s
    def idle(s, name, clip, a, b, want=-4, blend=.8, after=None, fps=None, pace=1.0, drift=.5):
        """Somebody standing: a loop that never travels."""
        c = bvh.load(clip).cut(a, b).turned().smooth(.06).loop(blend, False).at(fps or s.fps); G, root, _ = onto(c, s.fig); m = root.mean(0) * [1, 0, 1]; root = root - m; G = look_up(G, s.fig, want); G = lock_feet(s.fig, G, root, c.fps)
        if after: G = after(G, root)
        return s.add(name, G, root, loop=True, fps=(fps or s.fps) * pace)
    def walk(s, name, c, want=-3, after=None, fps=None):
        """A walk or run on the spot, with the ground it covers in one round."""
        st = c.stride; a = -np.degrees(np.arctan2(st[0], st[2])); c2 = c.turned(a); L = np.linalg.norm(st * [1, 0, 1]); c2 = c2.at(fps or s.fps); G, root, k = onto(c2, s.fig); n = len(c2); root[:, 2] -= L * k * np.arange(n) / n; root -= root.mean(0) * [1, 0, 1]; G = look_up(G, s.fig, want)
        if after: G = after(G, root)
        return s.add(name, G, root, (0, 0, L * k), True, fps)
    def save(s, path): json.dump(dict(joints=[j[0] for j in JOINTS], parent=PAR, clips=s.out), open(path, 'w'), separators=(',', ':')); print(len(s.out), 'clips,', os.path.getsize(path) // 1024, 'KB')

def pair(a, b, t0, t1, fa, fb, fps=30, flip=False, smooth=.05):
    """Two people from one recording, kept as far apart as they were. b stands on the left (-X), a on the right, both turned as in life."""
    A, B = bvh.load(a), bvh.load(b); A, B = A.cut(t0, t1).smooth(smooth), B.cut(t0, t1).smooth(smooth); m = (A.pos[:, 0].mean(0) + B.pos[:, 0].mean(0)) / 2 * [1, 0, 1]; d = (A.pos[:, 0].mean(0) - B.pos[:, 0].mean(0)) * [1, 0, 1]; ang = -np.degrees(np.arctan2(-d[2], d[0])) + (180 if flip else 0); R = rot(0, ang, 0); out = []
    for c, f in ((A, fa), (B, fb)):
        l = c.local.copy(); l[:, 0] = R @ l[:, 0]; q = bvh.Clip(c.names, c.parent, c.offset, (c.root - m) @ R.T, l, c.fps, c.name).at(fps); G, r, k = onto(q, f); out.append([f, G, r, k, q])
    k = (out[0][3] + out[1][3]) / 2
    for o in out: o[2][:, [0, 2]] = o[4].pos[:, 0][:, [0, 2]] * k
    return out
def main(src, out):
    os.makedirs(out, exist_ok=True); bvh.HERE = os.path.dirname(os.path.abspath(src.rstrip('/')))
    import prologue_people as PP
    he = PP.body('m', 1.82, .30); he = Figure(he.bend(natural(he))); she = PP.body('f', 1.68); she = Figure(she.bend(natural(she))); R = Reel(he); Z, Y, X = np.eye(3)[::-1]
    # ---- two voices ----
    a, b = pair('18_08', '19_08', 1.0, 8.6, she, he)   # she listens, he explains
    for (f, G, r, k, q), nm, w in ((a, 'talk_she', -2), (b, 'talk_he', -9)): G = look_up(G, f, w); G = lock_feet(f, G, r, 30); R.add(nm, G, r, fig=f)
    a, b = pair('22_04', '23_04', .9, 4.3, she, he)   # his hand on her shoulder
    (f, G, r, k, q), (fb, Gb, rb, kb, qb) = a, b; G = lock_feet(f, look_up(G, f, -16), r, 30); Gb = lock_feet(fb, look_up(Gb, fb, -14), rb, 30); P = f.fk(G, r); hands = {s: P0(qb, 'Left' if s == 'L' else 'Right') for s in 'LR'}; near_s = min('LR', key=lambda s: min(np.linalg.norm(hands[s] - q.pos[:, q.i[x + 'Arm']], axis=1).min() for x in ('Left', 'Right'))); sh = min('LR', key=lambda s: np.linalg.norm(hands[near_s] - q.pos[:, q.i[('Left' if s == 'L' else 'Right') + 'Arm']], axis=1).min()); d = np.linalg.norm(hands[near_s] - q.pos[:, q.i[('Left' if sh == 'L' else 'Right') + 'Arm']], axis=1); w = smoothstep((.30 - d) / .12); Gb = rest_on(fb, Gb, rb, near_s, f, G, r, sh, w); R.add('touch_she', G, r, fig=f); R.add('touch_he', Gb, rb, fig=fb); print('  touch: his', near_s, 'hand on her', sh, 'shoulder, from', round(np.argmax(w > .5) / 30, 2), 'to', round((len(w) - np.argmax(w[::-1] > .5)) / 30, 2))
    a, b = pair('22_05', '23_05', 1.7, 4.4, she, he)   # both her hands on his shoulders
    (f, G, r, k, q), (fb, Gb, rb, kb, qb) = a, b; G = lock_feet(f, look_up(G, f, 6), r, 30); Gb = lock_feet(fb, look_up(Gb, fb, -17), rb, 30)
    for s, o in (('L', 'R'), ('R', 'L')): d = np.linalg.norm(P0(q, 'Left' if s == 'L' else 'Right') - qb.pos[:, qb.i[('Left' if o == 'L' else 'Right') + 'Arm']], axis=1); G = rest_on(f, G, r, s, fb, Gb, rb, o, np.ones(len(d)))
    R.add('hold_she', G, r, fig=f); R.add('hold_he', Gb, rb, fig=fb)
    R.idle('still_he', '77_02', .9, 7.6, -12); R.fig = she; R.idle('still_she', '18_08', 9.4, 16.0, -5); R.walk('walk_she', cycle(bvh.load('137_24'), .9, 1.6)); R.fig = he
    # ---- the street and the queue ----
    F = 20
    R.idle('wait_a', '77_02', .9, 7.6, -14, fps=F); R.idle('wait_b', '113_21', 1.2, 10.8, -9, fps=F); R.idle('wait_c', '40_10', 3.6, 11.0, -8, fps=F); R.idle('wait_d', '137_28', 2.4, 9.0, -6, fps=F); R.idle('wait_e', '137_23', 2.6, 10.0, -6, fps=F)
    def umb(G, r): G = hold(G, r, he, 'R', [-.10, 1.18, .27], turn=grip([-.75, .1, .65], [.55, .25, .45], he, 'R')); return G
    R.idle('umb_a', '77_02', .9, 7.6, -10, after=umb, fps=F); R.idle('umb_b', '113_21', 1.2, 10.8, -6, after=umb, fps=F)
    R.idle('arms_a', '13_26', 1.6, 6.4, 8, fps=F, pace=1.15); R.idle('arms_b', '13_26', 8.4, 13.2, 8, fps=F, pace=1.15); R.idle('arms_c', '13_26', 15.2, 21.6, 8, fps=F, pace=1.15); R.idle('shout_a', '80_48', 4.9, 8.6, 6, fps=F, pace=1.2); R.idle('shout_b', '56_03', 8.6, 14.0, 6, fps=F, pace=1.3)
    R.walk('run_a', cycle(bvh.load('09_01'), .6, .85), 2, fps=30); R.walk('run_b', cycle(bvh.load('127_06'), .5, .85), 0, fps=30); R.walk('walk_a', cycle(bvh.load('07_04'), .9, 1.5), -7, fps=30); R.walk('walk_b', cycle(bvh.load('08_04'), .9, 1.5), -7, fps=30)
    R.walk('torch', cycle(bvh.load('08_04'), .9, 1.5), -9, after=lambda G, r: hold(G, r, he, 'R', [-.21, 1.10, .27], turn=grip([-.35, .9, .1], [.10, -.12, 1], he, 'R')), fps=30)
    # megaphone at the mouth, the other fist up; shields held; cameras raised
    def horn(G, r): G = hold(G, r, he, 'R', [-.055, 1.595, .300], 'head', grip([-.95, .1, -.2], [.1, .75, .65], he, 'R')); return hold(G, r, he, 'L', [.36, 1.93, .20], 'chest', grip([.2, .1, -1], [-.05, 1, .05], he, 'L'))
    def shield(G, r): G = hold(G, r, he, 'L', [.16, 1.12, .36], turn=grip([.2, .1, 1], [-1, .05, .1], he, 'L')); return hold(G, r, he, 'R', [-.27, 1.06, .20], turn=grip([-.6, .7, .1], [.2, .45, .8], he, 'R'))
    def camera(up): return lambda G, r: hold(hold(G, r, he, 'R', [-.115, 1.605 + up, .185], 'chest' if up else 'head', grip([-.55, -.1, -.8], [.45, .85, .1], he, 'R')), r, he, 'L', [.055, 1.555 + up, .235], 'chest' if up else 'head', grip([.25, -.85, .15], [-.35, .15, .95], he, 'L'))
    R.idle('horn', '80_48', 4.9, 8.6, 10, after=horn, fps=F); R.idle('shield', '140_07', 1.2, 9.6, -6, after=shield, fps=F); R.idle('press_a', '77_02', .9, 7.6, 2, after=camera(0), fps=F); R.idle('press_b', '113_21', 1.2, 10.8, 12, after=camera(.34), fps=F); R.idle('press_c', '137_28', 2.4, 9.0, 2, after=camera(0), fps=F)
    R.idle('desk', '77_02', .9, 7.6, -4, after=lambda G, r: hold(hold(G, r, he, 'L', [.24, 1.10, .30], turn=grip([.15, 1, -.1], [-.15, -.1, 1], he, 'L')), r, he, 'R', [-.24, 1.10, .30], turn=grip([-.15, 1, -.1], [.15, -.1, 1], he, 'R')), fps=30)
    R.save(os.path.join(out, 'moves.json')); return R, he, she
def P0(c, side): return c.pos[:, c.i[side + 'Hand']] * .4 + c.pos[:, c.i[side + 'HandIndex1']] * .6
def rest_on(f, G, r, side, fo, Go, ro, osh, w, up=.074, inn=.030):
    """Lay a palm on somebody's shoulder."""
    Po = fo.fk(Go, ro); k = 1 if osh == 'L' else -1; top = fo.point(Go, Po, 'clav_' + osh, fo.J[JI['arm_' + osh]] + [-k * inn, up, -.005]); P = f.fk(G, r); go = unit((top - P[:, JI['arm_' + side]]) * [1, .2, 1]); T = np.stack([grip([0, 1, 0], [g[0], -.22, g[2]], f, side) for g in go]); return two_bone(f, G, r, 'arm_' + side, 'fore_' + side, 'hand_' + side, top - go * .088 + [0, .030, 0], w, T)
if __name__ == '__main__': main(sys.argv[1], sys.argv[2])

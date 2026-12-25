"""Her outline in every pose, as a distance to the edge, so that one can flow into the next. Where the glare had eaten the face the line is drawn on by hand."""
import cv2, numpy as np
F32 = np.float32; K = '/home/claude/work/keys/'; W, H = 1104, 614
def sdf(m): m = (m > 127).astype(np.uint8); return (cv2.distanceTransform(m, cv2.DIST_L2, 5) - cv2.distanceTransform(1 - m, cv2.DIST_L2, 5)).astype(F32)
def smooth(m, s): return ((cv2.GaussianBlur(m, (0, 0), s) > 127) * 255).astype(np.uint8)
def curve(P, n=16):
    P = np.asarray(P, float); m = len(P); o = []
    for i in range(m - 1): a, b, c, d = P[max(i - 1, 0)], P[i], P[i + 1], P[min(i + 2, m - 1)]; t = np.linspace(0, 1, n, endpoint=False)[:, None]; o.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.concatenate(o + [P[-1:]])
# the right edge of the face from the brow down to under the chin, looking at us and turned away; the left edge from the temple to the jaw
_R0 = [(.560, .115), (.574, .160), (.578, .200), (.576, .245), (.570, .288), (.560, .325), (.547, .356), (.531, .381), (.514, .394), (.497, .398), (.490, .44)]
R8 = [(.577, .105), (.593, .148), (.6015, .188), (.6035, .211), (.5995, .235), (.6100, .262), (.6215, .288), (.6170, .299), (.6065, .305), (.6115, .321), (.6045, .333), (.6095, .346), (.6020, .362), (.6065, .381), (.5985, .397), (.5780, .406), (.5540, .413)]
def _front():
    c = curve(_R0); o = [(float(np.interp(y, c[:, 1], c[:, 0])), y) for _, y in R8[:13]]; return o + [(.5400, .369), (.5290, .383), (.5120, .3945), (.4950, .400)]
L0 = [(.424, .120), (.418, .170), (.4175, .215), (.421, .260), (.427, .300), (.437, .336), (.450, .368), (.464, .392), (.476, .44)]
L8 = [(.430, .150), (.424, .190), (.4225, .235), (.426, .275), (.432, .312), (.446, .348), (.464, .374), (.474, .395), (.482, .44)]
R0 = _front()
KK = [0, .05, .12, .20, .45, .58, .78, .94, 1.]
PAD = 62        # room above the head, which the pictures do not have
HAIR = [[(.452, .030), (.440, .085), (.428, .130), (.4185, .175)], [(.450, .030), (.437, .085), (.426, .130), (.418, .175)], [(.440, .030), (.418, .085), (.4155, .125), (.4165, .175)], [(.432, .030), (.4105, .085), (.4105, .118), (.4165, .175)]]
CAP = [(.4925, .037, .050, .062), (.4905, .038, .052, .063), (.4835, .041, .057, .066), (.4765, .046, .061, .069), (.4690, .051, .0635, .073), (.4680, .052, .064, .074), (.4680, .052, .064, .074), (.4680, .053, .064, .075), (.4680, .053, .064, .075)]
def her(i):
    s = cv2.resize(cv2.imread(f'{K}sam_turn_{i}.png', 0), (W, H), interpolation=cv2.INTER_AREA); m = ((s > 110) * 255).astype(np.uint8); m = cv2.morphologyEx(m, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (31, 31))); k = KK[i]; r = np.array(R0) * (1 - k) + np.array(R8) * k; l = np.array(L0) * (1 - k) + np.array(L8) * k; F = lambda q, P: cv2.fillPoly(q, [np.round(np.asarray(P, float) * [W, H] * 16).astype(np.int32)], 255, cv2.LINE_AA, 4)
    y = np.arange(H) / H; X = np.arange(W)[None]; cr, cl = curve(r), curve(l); xr, xl = np.interp(y, cr[:, 1], cr[:, 0]) * W, np.interp(y, cl[:, 1], cl[:, 0]) * W
    # nothing of the glare or the loose hair may stick to the head; the neck is drawn whole
    ok = np.ones((H, W), bool); q = (y > .115) & (y < .40); ok[q] &= (X <= xr[q][:, None] + 1.5); q = (y > .175) & (y < .455); ok[q] &= X >= xl[q][:, None] - 1.5
    if i < 4: c = curve(HAIR[i]); xh = np.interp(y, c[:, 1], c[:, 0]) * W; q = (y > .03) & (y < .178); ok[q] &= X >= xh[q][:, None]
    n = np.array([(.4545, .33), (.4565, .40), (.4575, .432), (.4500, .456), (.4330, .474), (.40, .487), (.40, .56), (.60, .56), (.60, .4935), (.5790, .474), (.5630, .452), (.5555, .425), (.5535, .395), (.5560, .33)]); n[8:, 0] += np.array([0, .4, .8, 1, 1.1, 1.1]) * .012 * k; q = (y > .395) & (y < .47); ok[q] &= (X >= np.interp(y[q], [.395, .432, .456, .474], [.4560, .4575, .4500, .4330])[:, None] * W) & (X <= np.interp(y[q], [.395, .425, .452, .474], n[[12, 11, 10, 9], 0])[:, None] * W)
    m = np.where(ok, m, 0).astype(np.uint8); F(m, np.concatenate([cr, cl[::-1]])); F(m, np.concatenate([curve(n[:6]), n[6:8], curve(n[8:])]))
    m = np.pad(m, ((PAD, 0), (0, 0))); x, yy, rx, ry = CAP[i]; cv2.ellipse(m, (int(x * W * 16), int((yy * H + PAD) * 16)), (int(rx * W * 16), int(ry * H * 16)), 0, 0, 360, 255, -1, cv2.LINE_AA, 4)
    h = H + PAD; ys = int(H * .70) + PAD; c = np.nonzero(m[ys] > 127)[0]; a, b = c.min(), c.max(); cv2.fillPoly(m, [np.array([[a, ys - 6], [b, ys - 6], [b + 30, h + 4], [a - 34, h + 4]], np.int32)], 255); n, lab, st, _ = cv2.connectedComponentsWithStats((m > 127).astype(np.uint8)); m = ((lab == 1 + np.argmax(st[1:, 4])) * 255).astype(np.uint8); m = cv2.copyMakeBorder(m, 12, 12, 12, 12, cv2.BORDER_REPLICATE); return smooth(smooth(m, 5.5), 3.0)[12:-12, 12:-12]
MIC = [[(225, 140, 47), (190, 178, 38), (150, 215, 27), (92, 262, 15), (30, 332, 11)], [(265, 224, 34), (238, 285, 26), (212, 336, 22)], [(342, 184, 40), (330, 250, 27), (308, 336, 24)], [(463, 98, 55), (463, 170, 27), (465, 250, 32), (468, 336, 28)], [(465, 285, 20), (516, 290, 18), (524, 336, 12)], [(598, 212, 43), (615, 270, 30), (640, 336, 27)], [(655, 236, 16), (690, 290, 16), (735, 336, 16)], [(722, 233, 34), (752, 280, 24), (795, 336, 22)]]
def mics():
    """The microphones and their stands stay black in front of her. They do not move, so one outline does for all poses."""
    g = cv2.imread(f'{K}anim_turn_0.png'); g = cv2.cvtColor(g, cv2.COLOR_BGR2GRAY); g = cv2.GaussianBlur(cv2.resize(g, (W * 2, H * 2), interpolation=cv2.INTER_AREA), (0, 0), 1.); near, core = np.zeros_like(g), np.zeros_like(g); C = lambda x, y: ((.2 + x / 900 * .6) * W * 2, (.6 + y / 334 * .4) * H * 2); s = .6 * W * 2 / 900
    for L in MIC:
        P = np.array([[*C(x, y), r * s] for x, y, r in L]); q = np.concatenate([np.linspace(P[j], P[j + 1], 24) for j in range(len(P) - 1)])
        for x, y, r in q: cv2.circle(near, (int(x), int(y)), int(r + 9), 255, -1); cv2.circle(core, (int(x), int(y)), int(r * .80), 255, -1)
        x, y, r = P[0]; cv2.circle(core, (int(x), int(y)), int(r * .97), 255, -1) if r > 33 * s else None
    d = ((g < 74) & (near > 0)) * 255; m = np.maximum(d.astype(np.uint8), core); m = cv2.morphologyEx(m, cv2.MORPH_OPEN, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (13, 13))); m = cv2.morphologyEx(m, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (17, 17))); m = cv2.GaussianBlur(m, (0, 0), 5); m = (np.clip((m.astype(F32) - 127) / 40 + .5, 0, 1) * 255).astype(np.uint8); return np.pad(m, ((PAD * 2, 0), (0, 0)))
def walker(i):
    """The small figure in front of the big screen."""
    a = cv2.imread(f'{K}anim_walk_{i}.png'); h, w = a.shape[:2]; x0, x1, y0, y1 = int(.40 * w), int(.60 * w), int(.20 * h), int(.72 * h); g = cv2.cvtColor(a[y0:y1, x0:x1], cv2.COLOR_BGR2GRAY); return g, (x0, y0, w, h)
if __name__ == '__main__':
    S = [her(i) for i in range(9)]; M = mics(); np.save(K + 'her.npy', np.stack([sdf(m) for m in S]).astype(np.float16)); cv2.imwrite(K + 'mics.png', M); R = []
    for i in range(9): q = cv2.resize(cv2.imread(f'{K}anim_turn_{i}.png'), (W, H)); q = cv2.copyMakeBorder(q, PAD, 0, 0, 0, cv2.BORDER_REFLECT_101).astype(float) * .3; m = S[i][..., None] / 255.; k = cv2.resize(M, (W, H + PAD), interpolation=cv2.INTER_AREA)[..., None] / 255.; q = q * (1 - m) + m * 255; q = q * (1 - k) + k * np.array([20, 12, 8.]); R.append(cv2.resize(q.astype(np.uint8), (640, 392), interpolation=cv2.INTER_AREA))
    cv2.imwrite('/home/claude/work/her.jpg', np.vstack([np.hstack(R[j:j + 3]) for j in (0, 3, 6)]), [1, 90])

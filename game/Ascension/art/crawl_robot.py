"""The crawler as numbers: where its joints go for a given body and six feet, the bars that enclose it, and its real triangles.
Kept in step with Crawler.cs and prop_crawler.py. Body space: +Y away from the surface, -Z forward, origin in the middle of the body, RIDE above the ground."""
from crawl_geo import *
RIDE, COXA, FEMUR, TIBIA, BALL = .205, .058, .172, .212, .0145         # TIBIA ends in the middle of the round foot; BALL is how far that is from the surface
YAW = np.radians([58, 90, 124, -58, -90, -124]); HIP = np.array([[s * .118 * .86, -.014, z] for s, z in ((-1, -.118), (-1, .002), (-1, .122), (1, -.118), (1, .002), (1, .122))])
OUT = np.stack([-np.sin(YAW), 0 * YAW, -np.cos(YAW)], 1); SIDE = np.stack([np.cos(YAW), 0 * YAW, -np.sin(YAW)], 1)      # along each leg, and across it
SET = np.array([0, 1, 0, 1, 0, 1])                                      # legs 1 3 5 step together, then 2 4 6
def home(stance=.86): h = HIP + OUT * (COXA + .195); h = h * [stance, 0, 1 + (stance - 1) * .4]; return h                 # where the feet like to be, seen from the point on the ground under the body
HOME = home()
# what encloses it: (from, to, radius) in body space for the shell, along each bone for the legs
SHELL = [((-w, y, z), (w, y, z), r) for z, w, y, r in ((-.165, .060, .015, .063), (-.12, .055, .010, .0791), (-.07, .065, .010, .0801), (-.02, .070, .010, .0818), (.03, .070, .010, .0818), (.08, .065, .010, .0818), (.125, .075, .025, .067), (.17, .055, .010, .067), (.205, .050, .015, .0469))]
SHELL += [((-.018, -.007, -.222), (.016, -.007, -.222), .0492), ((-.036, .05, .207), (-.046, .128, .262), .003), ((.036, .05, .207), (.046, .128, .262), .003)]      # eyes, two whips
SHELL += [((.044, -.044, -.128), (.044, -.088, -.250), .023), ((.044, -.090, -.250), (.044, -.030, -.242), .019), ((.044, -.026, -.241), (.044, .012, -.236), .010), ((0, .070, -.05), (0, .070, .09), .026)]      # the arm folded under the chin, and the sockets on the back
SA, SB, SR = (np.array([s[i] for s in SHELL], float) for i in range(3)); R_COXA, R_THIGH, R_SHIN, R_ANKLE = .0407, .0345, .0308, .0205

def frame(up, fwd):
    """Columns: right, up, back."""
    up = unit(up); f = unit(fwd - up * (fwd * up).sum(-1, keepdims=True)); return np.stack([np.cross(f, up), up, -f], -1)
def ik(R, p, foot):
    """R (..., 3, 3) and p (..., 3) of the body, foot centres (..., 6, 3). Gives the joints (..., 6, 4, 3): hip, thigh top, knee, foot, and how far each foot is out of reach."""
    q = np.einsum('...ji,...kj->...ki', R, foot - p[..., None, :]) - HIP; x, z, y = (q * SIDE).sum(-1), (q * OUT).sum(-1), q[..., 1]; yaw = np.clip(np.arctan2(-x, z), -1.05, 1.05); r = np.maximum(-.045, np.hypot(x, z) - COXA); d0 = np.hypot(r, y); d = np.clip(d0, TIBIA - FEMUR + .012, FEMUR + TIBIA - .003)
    a = np.arctan2(y, r) + np.arccos(np.clip((FEMUR ** 2 + d * d - TIBIA ** 2) / (2 * FEMUR * d), -1, 1)); c = np.arccos(np.clip((FEMUR ** 2 + TIBIA ** 2 - d * d) / (2 * FEMUR * TIBIA), -1, 1)) - np.pi
    o = OUT * np.cos(yaw)[..., None] - SIDE * np.sin(yaw)[..., None]; Y = np.array([0, 1., 0]); h = np.broadcast_to(HIP, o.shape); t = h + o * COXA; k = t + o * (FEMUR * np.cos(a))[..., None] + Y * (FEMUR * np.sin(a))[..., None]; f = k + o * (TIBIA * np.cos(a + c))[..., None] + Y * (TIBIA * np.sin(a + c))[..., None]
    J = np.stack([h, t, k, f], -2); miss = np.maximum(np.maximum(np.abs(d0 - d), np.abs(np.arctan2(-x, z) - yaw) * np.hypot(x, z)), r - (np.hypot(x, z) - COXA)); return np.einsum('...ij,...klj->...kli', R, J) + p[..., None, None, :], miss
def shell_bars(R, p): A = np.einsum('...ij,kj->...ki', R, SA) + p[..., None, :]; B = np.einsum('...ij,kj->...ki', R, SB) + p[..., None, :]; return A, B, SR
def leg_bars(J):
    """Three bars a leg: hip, thigh, shin down to just above the ankle. The ankle is a bar of its own, so that the foot may touch what it stands on."""
    h, t, k, f = (J[..., i, :] for i in range(4)); u = unit(f - k); A = np.stack([h, t, k, f - u * .070], -2); B = np.stack([t - unit(t - h) * .003, k, k + u * .130, f - u * .006], -2); return A, B, np.array([R_COXA, R_THIGH, R_SHIN, .0165])
_M = None
def mesh(R, p, J, keep=None):
    """The real triangles of one robot in this pose, tool folded away."""
    global _M
    if _M is None: _M = [(([c for c in m['chain'] if c.startswith('mv_')] or ['mv_body'])[-1], (m['tri'] - m['t']) @ m['R'], m['t'], m['R']) for m in read(PROPS + '/crawler.glb')]
    out = []; Ry = lambda o, u: np.stack([np.cross(u, -o), u, -o], -1)
    for k, t, at, R0 in _M:
        if k.startswith('mv_leg'):
            i = int(k[6]) - 1; j = 'abc'.index(k[8]); h, a, b, f = J[i]; up = R[:, 1]; o = unit(a - h); x = np.cross(up, -o)
            Q = [np.stack([x, np.cross(-o, x), -o], -1), None, None]
            for n, (s, e) in ((1, (a, b)), (2, (b, f))): z = -unit(e - s); Q[n] = np.stack([x, np.cross(z, x), z], -1)
            out.append(t @ Q[j].T + (h, a, b)[j])
        elif k == 'mv_tool_1': out.append(t @ (R @ rot(-20, 0, 0)).T + R @ (at - [0, RIDE, 0]) + p)
        elif k == 'mv_tool_2': T1 = R @ rot(-20, 0, 0); out.append(t @ (T1 @ rot(np.degrees(2.1), 0, 0)).T + T1 @ [0, 0, -.13] + R @ (np.array([.044, .159, -.128]) - [0, RIDE, 0]) + p)
        else: out.append(t @ R.T + R @ (at - [0, RIDE, 0]) + p)
    return np.concatenate(out)

import cv2, numpy as np
P = '/home/claude/gpt/game/ProloguePreview/film/'
def poses(n):
    im = cv2.imread(P + n + '.png'); h, w = im.shape[:2]; g = 3 if n.startswith('anim_') else 2 if n.startswith('move_') else 1; o = []
    for j in range(g):
        for i in range(g): y0, y1, x0, x1 = round(j * h / g), round((j + 1) * h / g), round(i * w / g), round((i + 1) * w / g); e = 0 if g == 1 else 3; o.append(im[y0 + e:y1 - e, x0 + e:x1 - e])
    s = min(q.shape[0] for q in o), min(q.shape[1] for q in o); return [q[:s[0], :s[1]] for q in o]
def warp(im, f): h, w = f.shape[:2]; Y, X = np.mgrid[0:h, 0:w].astype(np.float32); return cv2.remap(im, X + f[..., 0], Y + f[..., 1], cv2.INTER_CUBIC, borderMode=cv2.BORDER_REPLICATE)

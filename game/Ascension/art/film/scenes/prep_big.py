import cv2, time, os
from esr import larger
P = '/home/claude/gpt/game/ProloguePreview/film/'
for n in ('stage', 'control', 'line', 'street', 'platform', 'alley'):
    f = f'/home/claude/work/keys/{n}_big.png'
    if os.path.exists(f): continue
    t = time.time(); a = cv2.imread(P + n + '.png'); x = larger(a); x = cv2.resize(x, (3344, round(3344 * a.shape[0] / a.shape[1])), interpolation=cv2.INTER_AREA); cv2.imwrite(f, x, [16, 1]); print(n, x.shape, round(time.time() - t), flush=True)
print('done')

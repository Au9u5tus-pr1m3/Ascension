import numpy as np, cv2, time
from cutout import cut, K
O = '/home/claude/work/keys/'
for i in range(9):
    im, m, s = cut(f'{K}anim_turn_{i}.png', [(.50, .72), (.49, .40), (.49, .10), (.36, .62), (.66, .62)], [1, 1, 1, 1, 1], (.24, .0, .76, 1.)); k = int(np.argmax(s[:2])); cv2.imwrite(f'{O}sam_turn_{i}.png', (255 / (1 + np.exp(-np.clip(m[k], -20, 20)))).astype(np.uint8)); print('turn', i, s, flush=True)
R = []
for i in range(4):
    im, m, s = cut(f'{K}move_podium_{i}.png', [(.08, .50), (.12, .70), (.36, .62), (.50, .66), (.27, .62)], [1, 1, 1, 1, 1]); print('podium', i, s, flush=True); r = [cv2.resize(im[..., ::-1], (480, 268), interpolation=cv2.INTER_AREA)]; np.save(f'{O}sam_podium_{i}.npy', m.astype(np.float16)[:, ::2, ::2])
    for k in range(3): a = cv2.resize(1 / (1 + np.exp(-np.clip(m[k], -20, 20))), (480, 268), interpolation=cv2.INTER_AREA)[..., None]; r.append((r[0] * .5 * (1 - a) + a * np.array([80, 80, 255.])).astype(np.uint8))
    R.append(np.hstack(r))
cv2.imwrite('/home/claude/work/sam2.jpg', np.vstack(R), [1, 90]); print('done')

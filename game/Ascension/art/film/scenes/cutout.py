"""Cuts one thing out of a picture where a few points say what it is (Segment Anything, Apache licence). python3 cutout.py"""
import torch, numpy as np, cv2, time, sys
torch.set_grad_enabled(False); torch.set_num_threads(2)
from transformers import SamModel, SamProcessor
M = SamModel.from_pretrained('/home/claude/work/nets/sam').eval(); Pr = SamProcessor.from_pretrained('/home/claude/work/nets/sam'); K = '/home/claude/work/keys/'
def cut(f, pts, labels, box=None):
    im = cv2.imread(f)[..., ::-1].copy(); h, w = im.shape[:2]; p = [[[[x * w, y * h] for x, y in pts]]]; kw = dict(input_points=p, input_labels=[[labels]])
    if box: kw['input_boxes'] = [[[box[0] * w, box[1] * h, box[2] * w, box[3] * h]]]
    i = Pr(im, return_tensors='pt', **kw); o = M(**i, multimask_output=True); m = Pr.image_processor.post_process_masks(o.pred_masks, i['original_sizes'], i['reshaped_input_sizes'], binarize=False)[0][0]; s = o.iou_scores[0, 0]; return im, m.numpy(), s.numpy()
if __name__ == '__main__':
    R = []
    for i in (0, 4, 8):
        t = time.time(); im, m, s = cut(f'{K}anim_turn_{i}.png', [(.50, .72), (.49, .40), (.49, .10), (.36, .62), (.66, .62)], [1, 1, 1, 1, 1], (.24, .0, .76, 1.)); print(i, s, round(time.time() - t, 1), flush=True); r = [cv2.resize(im[..., ::-1], (480, 267), interpolation=cv2.INTER_AREA)]
        for k in range(3): q = cv2.resize(im[..., ::-1], (480, 267), interpolation=cv2.INTER_AREA).astype(float); a = cv2.resize(1 / (1 + np.exp(-m[k])), (480, 267), interpolation=cv2.INTER_AREA)[..., None]; r.append((q * .5 * (1 - a) + a * np.array([80, 80, 255.])).astype(np.uint8))
        R.append(np.hstack(r))
    cv2.imwrite('/home/claude/work/sam1.jpg', np.vstack(R), [1, 90])

"""Four times larger, with clean edges (Real-ESRGAN, BSD licence, made small here)."""
import torch, torch.nn as nn, torch.nn.functional as F, numpy as np
torch.set_grad_enabled(False); torch.set_num_threads(2)
class Small(nn.Module):
    def __init__(s, nf=64, n=32):
        super().__init__(); b = [nn.Conv2d(3, nf, 3, 1, 1), nn.PReLU(nf)]
        for _ in range(n): b += [nn.Conv2d(nf, nf, 3, 1, 1), nn.PReLU(nf)]
        s.body = nn.ModuleList(b + [nn.Conv2d(nf, 48, 3, 1, 1)]); s.up = nn.PixelShuffle(4)
    def forward(s, x):
        o = x
        for l in s.body: o = l(o)
        return s.up(o) + F.interpolate(x, scale_factor=4, mode='nearest')
class RDB(nn.Module):
    def __init__(s, nf=64, g=32): super().__init__(); s.conv1, s.conv2, s.conv3, s.conv4, s.conv5 = [nn.Conv2d(nf + i * g, g if i < 4 else nf, 3, 1, 1) for i in range(5)]; s.r = nn.LeakyReLU(.2, True)
    def forward(s, x): a = s.r(s.conv1(x)); b = s.r(s.conv2(torch.cat((x, a), 1))); c = s.r(s.conv3(torch.cat((x, a, b), 1))); d = s.r(s.conv4(torch.cat((x, a, b, c), 1))); return s.conv5(torch.cat((x, a, b, c, d), 1)) * .2 + x
class RR(nn.Module):
    def __init__(s): super().__init__(); s.rdb1, s.rdb2, s.rdb3 = RDB(), RDB(), RDB()
    def forward(s, x): return s.rdb3(s.rdb2(s.rdb1(x))) * .2 + x
class Big(nn.Module):
    def __init__(s, nf=64): super().__init__(); C = lambda i, o: nn.Conv2d(i, o, 3, 1, 1); s.conv_first = C(3, nf); s.body = nn.Sequential(*[RR() for _ in range(23)]); s.conv_body, s.conv_up1, s.conv_up2, s.conv_hr, s.conv_last = C(nf, nf), C(nf, nf), C(nf, nf), C(nf, nf), C(nf, 3); s.r = nn.LeakyReLU(.2, True)
    def forward(s, x): f = s.conv_first(x); f = f + s.conv_body(s.body(f)); up = lambda q: F.interpolate(q, scale_factor=2, mode='nearest'); f = s.r(s.conv_up1(up(f))); f = s.r(s.conv_up2(up(f))); return s.conv_last(s.r(s.conv_hr(f)))
_m = {}
def model(k):
    if k not in _m:
        d = torch.load(f'/home/claude/work/nets/esr_{k}.pth', map_location='cpu', weights_only=True); d = d.get('params_ema', d.get('params', d)); _m[k] = (Small() if k == 'small' else Big()).eval(); _m[k].load_state_dict(d)
    return _m[k]
def larger(im, k='small', tile=192):
    x = torch.from_numpy(im[..., ::-1].copy()).permute(2, 0, 1)[None].float() / 255; h, w = im.shape[:2]; m = model(k); o = torch.zeros(1, 3, h * 4, w * 4); p = 12
    for y in range(0, h, tile):
        for z in range(0, w, tile): y0, z0 = max(y - p, 0), max(z - p, 0); y1, z1 = min(y + tile + p, h), min(z + tile + p, w); q = m(x[..., y0:y1, z0:z1]); ye, ze = min(y + tile, h), min(z + tile, w); o[..., y * 4:ye * 4, z * 4:ze * 4] = q[..., (y - y0) * 4:(ye - y0) * 4, (z - z0) * 4:(ze - z0) * 4]
    return (o[0].permute(1, 2, 0).clamp(0, 1).numpy()[..., ::-1] * 255 + .5).astype(np.uint8)

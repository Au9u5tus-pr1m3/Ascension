"""In-between pictures: how every point of one pose moves to the next (RIFE 4.9, MIT licence, made small here)."""
import torch, torch.nn as nn, torch.nn.functional as F, numpy as np
torch.set_grad_enabled(False); torch.set_num_threads(2)
conv = lambda i, o, k=3, s=1, p=1: nn.Sequential(nn.Conv2d(i, o, k, s, p), nn.LeakyReLU(.2, True))
class Res(nn.Module):
    def __init__(s, c): super().__init__(); s.conv = nn.Conv2d(c, c, 3, 1, 1); s.beta = nn.Parameter(torch.ones(1, c, 1, 1)); s.relu = nn.LeakyReLU(.2, True)
    def forward(s, x): return s.relu(s.conv(x) * s.beta + x)
class Block(nn.Module):
    def __init__(s, i, c): super().__init__(); s.conv0 = nn.Sequential(conv(i, c // 2, 3, 2), conv(c // 2, c, 3, 2)); s.convblock = nn.Sequential(*[Res(c) for _ in range(8)]); s.lastconv = nn.Sequential(nn.ConvTranspose2d(c, 24, 4, 2, 1), nn.PixelShuffle(2))
    def forward(s, x, flow, k):
        r = lambda q, a: F.interpolate(q, scale_factor=a, mode='bilinear', align_corners=False); x = r(x, 1 / k)
        if flow is not None: x = torch.cat((x, r(flow, 1 / k) / k), 1)
        t = r(s.lastconv(s.convblock(s.conv0(x))), k); return t[:, :4] * k, t[:, 4:5]
_g = {}
def warp(x, f):
    h, w = x.shape[2:]
    if (h, w) not in _g: _g[(h, w)] = torch.stack(torch.meshgrid(torch.linspace(-1, 1, w), torch.linspace(-1, 1, h), indexing='xy'), 0)[None]
    g = _g[(h, w)] + torch.cat([f[:, :1] / ((w - 1) / 2), f[:, 1:2] / ((h - 1) / 2)], 1); return F.grid_sample(x, g.permute(0, 2, 3, 1), mode='bilinear', padding_mode='border', align_corners=True)
class Net(nn.Module):
    def __init__(s): super().__init__(); s.block0, s.block1, s.block2, s.block3 = Block(15, 192), Block(20, 128), Block(20, 96), Block(20, 64); s.encode = nn.Sequential(nn.Conv2d(3, 16, 3, 2, 1), nn.ConvTranspose2d(16, 4, 4, 2, 1))
    def forward(s, a, b, t, K=(8, 4, 2, 1)):
        t = torch.full_like(a[:, :1], t); fa, fb = s.encode(a), s.encode(b); flow, mask = s.block0(torch.cat((a, b, fa, fb, t), 1), None, K[0]); A, B = warp(a, flow[:, :2]), warp(b, flow[:, 2:])
        for bl, k in zip((s.block1, s.block2, s.block3), K[1:]): d, mask = bl(torch.cat((A, B, warp(fa, flow[:, :2]), warp(fb, flow[:, 2:]), t, mask), 1), flow, k); flow = flow + d; A, B = warp(a, flow[:, :2]), warp(b, flow[:, 2:])
        return flow, torch.sigmoid(mask)
_n = None
def net():
    global _n
    if _n is None:
        d = torch.load('/home/claude/work/nets/rife49.pth', map_location='cpu', weights_only=True); d = {k.replace('module.', ''): v for k, v in d.items()}; _n = Net().eval(); r = _n.load_state_dict(d, strict=False); assert not r.missing_keys, r.missing_keys[:5]
    return _n
def between(a, b, t, K=(8, 4, 2, 1)):
    """a, b: RGB or BGR pictures 0..255. Gives flow to look up in a, flow to look up in b, and how much of a."""
    h, w = a.shape[:2]; H, W = -(-h // 64) * 64, -(-w // 64) * 64; T = lambda x: F.pad(torch.from_numpy(np.ascontiguousarray(x[..., :3])).permute(2, 0, 1)[None].float() / 255, (0, W - w, 0, H - h), mode='replicate'); f, m = net()(T(a), T(b), float(t), K); f = f[0, :, :h, :w].permute(1, 2, 0).numpy(); return f[..., :2], f[..., 2:], m[0, 0, :h, :w].numpy()

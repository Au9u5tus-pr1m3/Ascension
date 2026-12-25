"""93.8 - 99.9  We wanted time. So we took it from everything else. The hourglass, in front of the lamp."""
from s4 import *; import s4
class Glass(Hourglass):
    def __init__(s, k=1.):
        super().__init__(k); s.li = Light(key=(.45, .35, -.82), kc=np.array([1.0, .62, .30]) * .30, rim=(-.5, .5, .6), rc=np.array([.045, .028, .015]), up=(.004, .003, .002), down=(.002, .0014, .001), reach=.07, ao=1.9, spark=.4, gloss=.04)
        g = s.life; leaf = s.kind == 1; g.e = np.zeros_like(g.p); s.leaf = leaf; s.glow = (np.array([.062, .084, .012]) * (.30 + 1.3 * hash01(np.floor(g.p[:, 0] * 45), np.floor(g.p[:, 1] * 45), np.floor(g.p[:, 2] * 45))[:, None]) * (.7 + .6 * g.u[:, None]) * (.66 + 1.75 * np.exp(-(((g.p[:, :1] - .08) / .46) ** 2 + ((g.p[:, 1:2] - 1.16) / .30) ** 2))) * (1 + np.array([.55, .10, .0]) * np.exp(-(((g.p[:, :1] - .08) / .36) ** 2 + ((g.p[:, 1:2] - 1.14) / .24) ** 2)))).astype(F32)     # lampglow: thin leaves, brightest where the lamp is behind them
        s.at = Path((93.7, (-.50, 1.30, 4.3)), (96.0, (-.62, 1.26, 4.9)), (97.6, (-1.0, .80, 7.6)), (99.2, (-1.7, .35, 14.4)), (100.4, (-1.9, .25, 17.0))); s.to = Path((93.7, (.02, 1.27, 0)), (96.0, (.02, 1.20, 0)), (97.6, (0, .62, 0)), (99.2, (0, .02, 0)), (100.4, (0, .0, 0)))
    def layers(s, t, W, H, S): s.frame(t, W, H, S); return s.last
def pane(g, eye, li):
    v = unit(np.asarray(eye) - g.p); f = 1 - np.abs((g.n * v).sum(1)); e = f ** 9; g.r = (.0024 * np.sqrt(np.clip(e * 1.3, 0, 1)) * (e > .02)).astype(F32); g.a[:] = 0; g.e = (e[:, None] * np.array([1.15, .80, .46]) * (.5 + .9 * g.u[:, None])).astype(F32); return g
s4.glass = pane
_l = Hourglass.lives
if __name__ == '__main__':
    from shots import lit; lit(Glass(), sys.argv[1:], 'n4', lambda t: dict(lamp=(.52, .36), size=.80, power=lerp(.80, .60, float(ss(96.5, 99.2, t))), near=3.4, thick=26))

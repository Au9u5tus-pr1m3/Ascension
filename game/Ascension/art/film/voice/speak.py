import sys, os, time, json, torch, numpy as np, soundfile as sf
torch.jit.script = lambda f=None, *a, **k: f if f is not None else (lambda g: g)
torch.set_num_threads(2)
from voxcpm.model import voxcpm2 as M; from voxcpm import VoxCPM
_i = M.VoxCPM2Model.__init__
def init(s, *a, **k):
    torch.set_default_dtype(torch.bfloat16)
    try: _i(s, *a, **k)
    finally: torch.set_default_dtype(torch.float32)
M.VoxCPM2Model.__init__ = init
cfg = json.load(open('vox2/config.json')); cfg['max_length'] = 1024; cfg['device'] = 'cpu'; json.dump(cfg, open('vox2/config.json', 'w'))
t = time.time(); m = VoxCPM.from_pretrained('vox2', load_denoiser=False, optimize=False, device='cpu', local_files_only=True); sr = m.tts_model.sample_rate; print('loaded', round(time.time() - t, 1), 's, rate', sr, flush=True)
N = "A man in his late thirties, deep warm voice, American, close to the microphone, "; W = "A woman in her early thirties, warm low voice, close to the microphone, "
L = [('noah_1', N + "speaking quietly and urgently, pleading, on the edge of breaking", "You can't do that. It's not right."),
     ('mira_2', W + "completely calm, resolved, a little sad", "I chose this."),
     ('noah_3', N + "exhausted, bitter, almost a whisper", "Choice is an illusion."),
     ('mira_4', W + "very gentle, fighting back tears, smiling", "Just meet me when I wake up. And tell me if I'm still me."),
     ('crowd', "A furious man in a crowd, shouting at the top of his lungs, hoarse with rage", "They are not people!")]
want = sys.argv[1].split(',') if len(sys.argv) > 1 else [x[0] for x in L]; seeds = [int(x) for x in sys.argv[2].split(',')] if len(sys.argv) > 2 else [1]
os.makedirs('out', exist_ok=True)
for sd in seeds:
  for n, how, text in L:
    if n not in want or os.path.exists(f"out/{n}_{sd}.wav"): continue
    if True:
        torch.manual_seed(sd); t = time.time()
        with torch.inference_mode(): w = m.generate(text=f'({how}){text}', cfg_value=2.0, inference_timesteps=10, retry_badcase=False, max_len=200)
        sf.write(f'out/{n}_{sd}.wav', w, sr); print(n, sd, f'{len(w) / sr:.2f}s of voice in {time.time() - t:.0f}s, peak {np.abs(w).max():.2f}', flush=True)
print('ALL DONE', flush=True)

import glob, numpy as np, soundfile as sf, torch, scipy.signal as dsp
from transformers import WhisperProcessor, WhisperForConditionalGeneration
torch.set_num_threads(2); n = 'openai/whisper-base.en'; P = WhisperProcessor.from_pretrained(n); M = WhisperForConditionalGeneration.from_pretrained(n).eval()
for f in sorted(glob.glob('out/*.wav')):
    x, sr = sf.read(f); x = dsp.resample_poly(x, 1, sr // 16000); x = x / max(np.abs(x).max(), 1e-3) * .7; i = P(x, sampling_rate=16000, return_tensors='pt').input_features
    with torch.no_grad(): o = M.generate(i, max_new_tokens=40)
    print(f[4:-4], '|', P.batch_decode(o, skip_special_tokens=True)[0].strip(), flush=True)

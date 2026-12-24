"""ears.py FOLDER OUT.png : loudness and spectrum of every ear_*.wav (see src/Test/EarTest.cs)"""
import wave,numpy as np,glob,sys,math,os
from scipy.signal import spectrogram,welch,lfilter
from PIL import Image,ImageDraw
rows=[]
def lufs(x,fs):
    b1=[1.53512485958697,-2.69169618940638,1.19839281085285];a1=[1,-1.69065929318241,0.73248077421585]
    b2=[1,-2,1];a2=[1,-1.99004745483398,0.99007225036621]
    y=lfilter(b2,a2,lfilter(b1,a1,x,axis=0),axis=0); return -0.691+10*math.log10((y**2).mean(0).sum()+1e-12)
W=900;H=200;ims=[]
for f in sorted(glob.glob(sys.argv[1]+'/ear_*.wav')):
    w=wave.open(f);fs=w.getframerate();x=np.frombuffer(w.readframes(w.getnframes()),np.int16).reshape(-1,w.getnchannels())/32768;n=os.path.basename(f)[4:-4]
    m=x.mean(1);fr,P=welch(m,fs,nperseg=8192)
    def band(a,b):
        k=(fr>=a)&(fr<b);return 10*math.log10(P[k].sum()*(fr[1]-fr[0])+1e-14)
    s=[lufs(x[i:i+fs],fs) for i in range(0,len(x)-fs,fs)]
    rows.append((n,lufs(x,fs),min(s),max(s),band(20,120),band(120,500),band(500,2000),band(2000,6000),band(6000,16000)))
    fq,t,S=spectrogram(m,fs,nperseg=2048,noverlap=1024);S=10*np.log10(S+1e-14);k=np.geomspace(30,16000,H);idx=np.searchsorted(fq,k).clip(0,len(fq)-1);G=S[idx][::-1];G=(G+120)/80;G=(G.clip(0,1)*255).astype(np.uint8)
    im=Image.fromarray(G).resize((W,H));d=ImageDraw.Draw(im);d.text((6,4),f'{n}  {rows[-1][1]:.1f} LUFS',fill=255);ims.append(im)
print('%-16s %6s %6s %6s | %6s %6s %6s %6s %6s'%('stop','LUFS','min','max','20-120','-500','-2k','-6k','-16k'))
for r in rows: print('%-16s %6.1f %6.1f %6.1f | %6.1f %6.1f %6.1f %6.1f %6.1f'%r)
o=Image.new('L',(W*2,H*((len(ims)+1)//2)))
for i,im in enumerate(ims): o.paste(im,((i%2)*W,(i//2)*H))
o.save(sys.argv[2])

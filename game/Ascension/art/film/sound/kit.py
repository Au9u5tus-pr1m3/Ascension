import numpy as np, scipy.signal as dsp, soundfile as sf
import os, subprocess, tempfile, sys
from pathlib import Path
edit=Path('/home/claude/work/sound/game/ProloguePreview/edit')
os.chdir(edit)
film=Path(sys.argv[1]).resolve() if len(sys.argv)>1 else edit.parent / 'film'
original=Path(sys.argv[2]).resolve() if len(sys.argv)>2 else edit.parents[2] / 'Audio Ascension'
workspace=tempfile.TemporaryDirectory()
temp=Path(workspace.name)
def ff(*args):
    subprocess.run(['ffmpeg','-nostdin','-loglevel','error','-y',*args],check=True)
files={**{f'{actor}{i}':(2,f'{actor} {i}') for actor in ('Noah','Mira') for i in range(1,5)},
       'report':(3,'new reporter 1'), 'second':(3,'news reporter 2'),
       'crowd':(3,'a voice in the crowd'),'last':(3,'last voice'),
       '1B':(4,'ElevenLabs_2026-12-19T01_38_29_Cornelius_pvc_s50_sim75_v4'),
       '2B':(4,'ElevenLabs_2026-12-19T01_40_18_Cornelius_pvc_s50_sim75_v4'),
       **{i:(4,f'Narration {i}') for i in range(1,4)}}
for keyname,(part,stem) in files.items():
    ff('-i',original / f'Prologue {part}' / f'{stem}.mp3','-ac','1','-ar','48000',temp / f'{keyname}.wav')
R=48000
S=133.0
dst=np.zeros((int(R*S),2),dtype='float32')
rng=np.random.default_rng(95)
tau=2*np.pi
def t(d):return np.arange(round(R*d))/R
def fade(x,a=.008,b=.03):
    f=np.linspace(0,1,max(1,min(int(a*R),len(x))))**1.6
    g=np.linspace(1,0,max(1,min(int(b*R),len(x))))**1.6
    x=x.copy()
    x[:len(f)]*=f
    x[-len(g):]*=g
    return x
def filt(x,lo,hi):
    return dsp.sosfilt(dsp.butter(3,[lo,hi],fs=R,btype='band',output='sos'),x)
def gain(x,db):
    return x*(10**(db/20)/(np.mean(x**2)**.5+1e-8))
def put(s,x,pan=0):
    i=round(R*s);sl=dst[i:i+len(x)]
    sl[:,0]+=x[:len(sl)]*np.sqrt(1-pan)
    sl[:,1]+=x[:len(sl)]*np.sqrt(1+pan)
def snd(name):
    return sf.read(temp / f'{name}.wav')[0]
def noise(d,lo,hi):
    return gain(filt(rng.normal(size=len(t(d))),lo,hi),0)
def room(s,x,level,sz):
    for pan in (-.89,.89):
        u=t(sz)
        ir=noise(sz,110,3500)*np.exp(-u*5/sz)
        ir/=np.linalg.norm(ir)
        put(s+.029,dsp.fftconvolve(x,ir)*level,pan)
def speak(s,n,pan=0,db=-21,kind='narrator'):
    x=snd(n)
    if n in ('1B','2B'):
        # Bring the closer microphone on these takes into the room of the first three.
        x=x-.14*bandpass_zero_phase(x,165,430)+.17*bandpass_zero_phase(x,2350,6600)
    if kind=='radio':
        x=np.tanh(1.75*filt(x,138,7100))+.05*filt(x,5600,9000)
    if kind=='crowd':
        x=np.tanh(filt(x,154,5200)*2.2)
    x=gain(x,db) if kind in ('radio','crowd') else fade(gain(x,db),.005,.016)
    if kind=='crowd':room(s,x,.33,.76)
    put(s,x,pan)

def memory(s,n,windows=(),start=0,end=None,db=-30.5,tail=0):
    # Keep the original delivery and phrasing. Diffuse the consonants through
    # a short room response. Even the foreground lines pass through a veil.
    x=snd(n)[round(start*R):None if end is None else round(end*R)]
    u=np.arange(len(x))/R
    clear=np.zeros_like(u)
    for a,b in windows:
        blend=np.clip(np.minimum(u+start-a+.11,b-u-start+.11)/.11,0,1)
        clear=np.maximum(clear,blend*blend*(3-2*blend))
    filt_voice=dsp.sosfilt(dsp.butter(6,[100,465],fs=R,btype='band',output='sos'),x)
    ir=noise(.32,95,500)*np.exp(-t(.32)*10.)
    spread=dsp.fftconvolve(filt_voice,ir)[:len(x)]
    # A diffuse midrange layer keeps the speaker's timbre behind the wall.
    mids=dsp.fftconvolve(filt(x,440,875),ir)[:len(x)]
    muted=gain(spread,db-2.3)+gain(filt_voice,db-5.2)+gain(mids,db-12)
    if windows:
        # Preserve the consonant attacks at a distance behind the low pass.
        warm=bandpass_zero_phase(x,92,1390)
        mid=bandpass_zero_phase(x,1390,4600)
        filtered=warm+.20*mid
        early=np.zeros_like(x)
        for delay,level in [(.027,.14),(.074,.105),(.118,.065)]:
            samples=round(R*delay)
            early[samples:]+=warm[:-samples]*level
        filtered+=early
        active=filtered[clear>.95]
        normal=filtered*(10**(-21/20)/(np.mean(active**2)**.5+1e-7))
        muted=muted*(1-.74*clear)+clear*normal
    voice=fade(muted,.025,tail or .08)
    room(s,voice,.184 if windows else .09,.56)
    put(s,voice,-.12 if n.startswith('N') else .12)
def key(s,i,db=-39,speed=1):
    # Soft mechanical edge and a damped glass body. Small variations in resonance.
    u=t(.105)
    tone=[211,178,235,202,196,186,228,193,215,201,189,240][i%12]*speed
    strike=noise(.105,340,2300)*np.exp(-255*u)
    body=np.sin(tau*tone*u)*np.exp(-113*u)+.23*np.sin(tau*2.58*tone*u)*np.exp(-80*u)
    x=fade(gain((.58*body+.81*strike),db),.0016,.02)
    put(s,x,-.24 +.012*(i%12))
    put(s+.036,x*.11,.3)
def date(s):
    for i,c in enumerate('EARTH · 2052'):
        if c!=' ':key(s+.119*i,i,-39.5 if i!=6 else -43)

# Place original stereo cues and locally designed practical effects.
# Prefer replacements supplied in Audio Ascension, then use our effects library.
def stem(key):
    if key=='mus_p4_horizon':
        # Align the first string accent and the final downbeat, preserving pitch.
        source=edit/'The_Last_Horizon_2026-12-19T005801.mp3'
        raw=subprocess.check_output(['ffmpeg','-v','error','-nostdin','-i',source,
            '-af','atrim=start=42.32:end=103,asetpts=PTS-STARTPTS,atempo=1.0101',
            '-ar',str(R),'-ac','2','-f','f32le','-'])
        return np.frombuffer(raw,dtype=np.float32).reshape(-1,2)
    path=original/('Prologue '+key.split('_')[1][1])/(key+'.mp3')
    if not path.is_file():path=edit/'effects'/(key+'.mp3')
    b=subprocess.check_output(['ffmpeg','-v','error','-nostdin','-i',path,'-ar',str(R),'-ac','2','-f','f32le','-'])
    return np.frombuffer(b,dtype=np.float32).reshape(-1,2)
def layer(name,s,d,db,attack=.03,release=.12,offset=0,points=None,score=False):
    x=stem(('mus_' if score else 'sfx_')+name)
    a=round(offset*R);length=round(R*d)
    if len(x)<a+length:
        if score:
            raise ValueError('Score too short for the requested edit: '+name)
        x=np.tile(x,((length+a)//len(x)+1,1))
    x=x[a:a+length].copy()
    if score:
        # Leave room for articulation in the center of the stereo field.
        mid=x.mean(axis=1)
        if name=='p2_two_voices':
            x+=.39*bandpass_zero_phase(mid,260,920)[:,None]
        elif name=='p4_horizon':
            x-=.27*bandpass_zero_phase(mid,410,3250)[:,None]
        else:
            x-=.34*bandpass_zero_phase(mid,310,3400)[:,None]
    x=gain(x,db)
    u=t(d)
    if points:
        tx,vol=zip(*points)
        x*=10**(np.interp(u+s,tx,vol)[:,None]/20.)
    start=round(s*R)
    dst[start:start+length]+=x*fade(np.ones(length),attack,release)[:,None]
def bandpass_zero_phase(x,lo,hi):
    return dsp.sosfiltfilt(dsp.butter(2,[lo,hi],fs=R,btype='band',output='sos'),x)
def fracture(at,d,level,strength):
    # Rhythmic buffer repeats, short packet dropouts and a low electrical knock.
    u=t(d)
    tap=round(at*R)
    n=int((.009+.004*(int(at*100)%6))*R)
    seed=dst[tap-n:tap].copy()
    repeats=np.tile(seed,(1+len(u)//n,1))[:len(u)]
    gate=(np.sin(tau*(29+strength*12)*u)>.2).astype(float)[:,None]
    env=(1.-u/d)[:,None]**.61
    section=dst[tap:tap+len(u)]
    section[:]=section*(1.-.78*strength*env*gate)+.46*strength*repeats*env*(1-gate)
    hold=6+int(at*10)%18
    decimated=noise(d,240,4800)[::hold].repeat(hold)[:len(u)]
    fragments=np.round(decimated*4)/4.
    rasp=fragments*(.04+.96*gate[:,0])
    if at<36.:
        center=(at*17.2)%1.
        rasp+=.09*np.sin(tau*(u*(162.+center*540.)+1500.*(center-.5)*u*u))
        envelope=np.exp(-abs(u/d-center)*4.)
        level-=5.1
    else:
        envelope=.8+.2*np.sin(122*u)
        rasp+=.5*np.sin(tau*(u*256+11*np.floor(u*36)/8.))*(1.-gate[:,0])
    put(at,fade(gain(rasp*envelope,level),.005,.018),.32*np.sin(11*at))


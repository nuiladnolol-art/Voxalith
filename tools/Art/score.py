"""Material Dawn: four original miniatures, rendered offline. No input audio.
Run from repository root with NumPy, scipy and FFmpeg (libvorbis)."""
from pathlib import Path
import math,subprocess
import numpy as np
from scipy.signal import fftconvolve

RATE=44100
PI=np.pi
out=Path('assets/music')
out.mkdir(parents=True,exist_ok=True)
# A chord gives bass, then four voiced notes. Each phrase is eight bars.
pieces=[
 ('01_lanterns_on_the_lake',76,4,
  [[38,50,57,61,66],[37,49,57,61,64],[35,50,54,57,61],[31,47,54,57,62],
   [40,52,55,59,66],[42,50,57,61,64],[31,50,55,59,66],[33,49,55,59,64]],
  [69,73,74,78,76,73,71,69,66,69,73,76,74,71,64,66]),
 ('02_glasshouse',61,3,
  [[36,51,55,58,62],[32,48,55,58,63],[39,50,55,58,65],[34,50,56,60,65],
   [41,48,56,60,63],[36,51,55,60,62],[32,51,55,58,63],[31,50,55,58,65]],
  [75,74,72,67,70,75,77,74,72,70,65,67,68,72,70,67]),
 ('03_wind_at_the_trestle',88,4,
  [[35,50,54,59,62],[40,52,55,59,62],[36,52,55,59,64],[43,50,55,59,62],
   [33,48,55,59,64],[38,50,54,57,64],[31,47,54,57,62],[31,50,55,59,62]],
  [71,74,78,76,74,71,67,69,72,76,74,69,67,71,69,67]),
 ('disc_solar_arcade',109,4,
  [[33,52,55,60,64],[38,50,54,60,64],[41,52,57,60,65],[40,50,55,59,62],
   [33,48,55,60,64],[36,52,55,59,62],[38,53,57,60,64],[40,52,56,59,62]],
  [76,72,69,67,69,74,78,76,77,76,72,69,71,74,76,68])
]
def render(index,piece):
    name,bpm,meter,chords,melody=piece
    rng=np.random.default_rng(190731+index)
    beat=60/bpm
    bars=[32,40,40,40][index]
    a=np.zeros((int((bars*meter*beat+5)*RATE),2),np.float32)
    voice_cache={}
    def voice(inst,n,beats):
        key=(inst,n,beats)
        if key in voice_cache:return voice_cache[key]
        f=440*2**((n-69)/12)
        length=beats*beat
        t=np.arange(int((length+.15)*RATE),dtype=np.float64)/RATE
        p=2*PI*f*t
        if inst=='reed':
            v=(np.sin(p+.18*np.sin(t*25))+.14*np.sin(p*2.002)+.055*np.sin(3*p))*(1-np.exp(-6*t))*np.exp(-.62*t)
        elif inst=='pad':
            v=(np.sin(p*1.0021)+np.sin(p*.9987)+.21*np.sin(p*2+.4*np.sin(3*t)))*.47*(1-np.exp(-2.3*t))*np.exp(-.24*t)
        elif inst=='felt':
            v=sum(np.sin(p*r)*(g*np.exp(-d*t)) for r,g,d in [(1,1,1.7),(2.001,.29,2.5),(3.003,.19,4.6),(4.01,.09,6),(6.02,.04,11)])*(1-np.exp(-120*t))
        elif inst=='bell':
            v=(np.sin(p)*np.exp(-1.9*t)+.22*np.sin(2.74*p)*np.exp(-5*t)+.082*np.sin(4.14*p)*np.exp(-9*t))*(1-np.exp(-210*t))
        elif inst=='bass':
            v=(np.sin(p+.16*np.sin(p*2))+.18*np.sin(2*p))*np.exp(-1.23*t)*(1-np.exp(-45*t))
        elif inst=='pluck':
            v=np.sin(p+.87*np.sin(p*2)*np.exp(-5*t))*np.exp(-3.6*t)*(1-np.exp(-145*t))
        elif inst=='kick':
            v=np.sin(2*PI*(49*t+2.8*(1-np.exp(-37*t))))*np.exp(-12*t)*(1-np.exp(-480*t))
        else:
            # Metallic, pitched percussion with independent partials, not a noise sample.
            v=sum(np.sin(p*r) for r in [1,1.17,1.47,1.94,2.57,3.72,4.09])/4*np.exp(-38*t)*(1-np.exp(-780*t))
        v*=np.minimum(1,np.maximum(0,(length+.15-t)/min(.48,length*.33+.13)))**2
        voice_cache[key]=v.astype(np.float32)
        return voice_cache[key]
    def add(b,n,inst,dur,vol,pan=0):
        start=int(RATE*(.12+beat*b+rng.uniform(-.009,.009)))
        v=voice(inst,n,dur)
        end=min(len(a),start+len(v))
        if end<=start:return
        a[start:end,0]+=v[:end-start]*(vol*math.sqrt((1-pan)*.5))
        a[start:end,1]+=v[:end-start]*(vol*math.sqrt((1+pan)*.5))
    for bar in range(bars):
        b=bar*meter
        phrase=bar//8
        i=(bar+([0,0,4,0,4][phrase] if index!=3 else 0))%8
        if bar==bars-1:i=[0,0,7,0][index]
        bass,*ch=chords[i]
        opening=bar<4
        tail=bar>=bars-4
        if index!=3 or phrase in (0,2,4):
            for j,n in enumerate(ch):
                add(b+.026*j,n,'pad' if index in (0,1) else 'felt',meter+.48,.080 if index!=1 else .113,(j-1.5)*.37)
        if index!=3:
            add(b,bass,'bass',meter-.04,.20 if index!=1 else .15)
            if bar%4!=3 and not tail:
                arp=([1,2,3,2,1],[0,1,3],[0,2,1,3,2,1])[index]
                for j,k in enumerate(arp):
                    if opening and j%2 or index==1 and j>1 and i%2: continue
                    at=([0,.5,1.5,2.5,3],[0,1.5,2],[0,.75,1.5,2,2.75,3.5])[index][j]
                    add(b+at,ch[k]+(12 if phrase==2 and j%2 else 0),['felt','bell','pluck'][index],1.85,.085+(j%2)*.014,(-1)**j*.37)
            if not opening and not tail and bar%8!=7:
                for j in range(2):
                    if j and i in (2,6):continue
                    pitch=melody[2*i+j]
                    add(b+[.28,meter*.55][j],pitch,['bell','reed','felt'][index],meter*.69,.095 if index==1 else .126,.17)
                if phrase>=2 and i%2==0:add(b+meter-.48,ch[-1]+12,'bell',1.45,.052,-.35)
            if bar==bars-1:
                for j,n in enumerate(ch):add(b+j*.36,n+12,'felt',4,.084,-.24+j*.16)
        else:
            for at in (0,1.5,2,3.5):add(b+at,bass+(12 if at%1 else 0),'bass',.56,.205)
            for j,offset in enumerate([.5,1.75,2.5,3.25]):
                for n in ch[1:]:add(b+offset,n,'pluck',.22,.086,(-1)**j*.31)
            if bar%8!=7:
                for j,offset in enumerate([0,.72,1.5,2,2.75,3.25]):
                    n=melody[2*i+(j%2)] if j in (0,3) else ch[[0,2,3,2,1,2][j]]+12
                    add(b+offset,n,'bell' if phrase==2 else 'pluck',.54,.159 if j in (0,3) else .099,-.12)
            if not opening and not tail and not 16<=bar<20:
                for off in [0,1.5,2]:add(b+off,34,'kick',.45,.32)
                for off in [1,3]:add(b+off,68,'metal',.36,.13)
                for off in [.5,1.5,2.5,3.5]:add(b+off,99,'metal',.14,.044,.21)
    # Stereo reflections; all tails are derived from the score itself.
    d=a.copy()
    for sec,g in [(.037,.16),(.059,.12),(.113,.09),(beat*.75,.16),(beat*1.5,.084)]:
        delay=round(RATE*sec);a[delay:]+=d[:-delay,::-1]*g
    for channel in range(2):
        taps=np.zeros(int(2.6*RATE),np.float32)
        positions=rng.integers(int(.04*RATE),len(taps),3200)
        taps[positions]=rng.uniform(-1,1,len(positions))*np.exp(-positions/(RATE*.64))*.016
        a[:,channel]+=fftconvolve(d[:,channel],taps)[:len(a)]
    a[-RATE*5:]*=np.linspace(1,0,RATE*5)[:,None]
    a=np.tanh(a*1.15);a*=min(.81/abs(a).max(),.084/np.sqrt((a**2).mean()))
    print(name,len(a)/RATE,float(abs(a).max()),float(np.sqrt((a**2).mean())),flush=True)
    subprocess.run(['ffmpeg','-v','error','-y','-f','f32le','-ac','2','-ar',str(RATE),'-i','-','-metadata','title='+name.replace('_',' '),'-metadata','artist=Voxalith','-c:a','libvorbis','-q:a','4',str(out/(name+'.ogg'))],input=a.astype('<f4').tobytes(),check=True)
if __name__=='__main__':
    for i,p in enumerate(pieces):render(i,p)

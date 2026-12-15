"""Offline recording preparation. Accepts a local directory of <Freesound ID>.mp3 files;
see assets/sounds/SOURCES.tsv for links and SHA-256. No network or code generation."""
from pathlib import Path
import hashlib,json,subprocess,sys,math,wave
from scipy.signal import butter, sosfilt
import numpy as np

# filename, original clip, cut-in, seconds, speed, linear peak
cuts=[
('stepGrass',149233,32.99,.31,1,.32),('stepStone',813622,2.16,.31,1,.35),
('stepWood',253090,8.01,.37,1,.31),('stepSand',705744,17.69,.34,1,.29),
('stepGravel',352870,8.69,.32,.97,.34),('stepWater',210428,.42,.42,1.13,.35),
('digGrass',149233,27.52,.44,.77,.44),('digStone',853555,10.31,.40,.96,.49),
('digWood',475414,9.28,.53,1.08,.40),('digSand',705744,34.18,.41,.77,.36),
('place',594389,.15,.28,.84,.42),('breakTool',475414,16.44,.55,.87,.62),
('hit',486396,3.96,.46,.95,.5),('crit',486396,6.95,.49,.67,.58),
('bowShoot',495390,.12,.5,1.21,.46),('arrowHit',594389,1.16,.32,1.14,.48),
('explosion',613276,1.49,2.36,1.34,.65),('shieldBlock',402384,.62,.56,.81,.49),
('creeperHiss',367684,.25,.64,.47,.39),('eat',867611,.33,.69,1.04,.4),
('splash',210428,.21,1.56,.96,.53),('pop',565699,.56,.63,1.32,.4),
('chest',573654,.11,1.52,1,.43),('doorOpen',814857,3.82,1.27,1,.39),
('doorClose',814857,8.91,.81,1,.45),('dupePolice',868263,.12,.89,1,.37),
('totem',336664,30.62,4.1,.94,.62),('thunder',613276,1.35,7.6,.8,.66),
('fertilize',149233,32.39,.83,1.28,.35),('hurt',486396,2.97,.61,.77,.46),
('strong',486396,7.97,.61,.71,.54),('weak',486396,1.97,.49,1.24,.36)]
sr=32000
folder=Path('assets/sounds')
def run(root):
    manifest=folder/'SOURCES.tsv'
    expected={}
    if manifest.exists():
        for row in manifest.read_text().splitlines()[1:]:
            f,url,author,license,mp,sha,*_=row.split('\t')
            expected[url.split('/')[-2]]=(url,author,license,mp,sha)
    rows=['eventFile\tSource\tAuthor\tLicense\tCC0Preview\tOriginalSHA256\tCutStartSec\tCutLengthSec\tSpeed\tTargetPeak\tProcessing']
    for name,src,start,duration,speed,peak in cuts:
        p=root/f'{src}.mp3'
        sha=hashlib.sha256(p.read_bytes()).hexdigest()
        if str(src) in expected:
            u,author,license,mp,hash0=expected[str(src)]
            assert hash0==sha
        else:
            r=json.loads(p.with_suffix('.json').read_text())
            u,author,license,mp=r['source'],r['author'],r['licence'],r['original']
        assert license=='https://creativecommons.org/publicdomain/zero/1.0/'
        data=subprocess.check_output(['ffmpeg','-v','error','-ss',str(start),'-t',str(duration),'-i',str(p),'-f','f32le','-ar',str(round(sr/speed)),'-ac','1','-'])
        a=np.frombuffer(data,np.float32)
        a=sosfilt(butter(2,35 if name in ('thunder','explosion') else 86,'highpass',fs=sr,output='sos'),a)
        assert len(a)>2000 and abs(a).max()>.00004
        a[:96]*=np.linspace(0,1,96)
        n=min(len(a)//3,round(sr*(.55 if len(a)>2*sr else .061)))
        a[-n:]*=np.linspace(1,0,n)**2
        a*=peak/abs(a).max()
        with wave.open(str(folder/(name+'.wav')),'wb') as f:
            f.setparams((1,2,sr,len(a),'NONE','not compressed'))
            f.writeframes((a*32767).astype('<i2').tobytes())
        rows.append('\t'.join(map(str,(name+'.wav',u,author,license,mp,sha,start,duration,speed,peak,'mono 32kHz PCM16; high-pass; cut; speed/pitch; level; fades'))))
    manifest.write_text('\n'.join(rows)+'\n')
    print(len(cuts),'cues from',len(set(row[1] for row in cuts)),'CC0 recordings')
if __name__=='__main__':run(Path(sys.argv[1]))

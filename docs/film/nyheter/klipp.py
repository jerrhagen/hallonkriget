"""Klipper ihop tagningarna i klipp.json: skyltar, bild, gårdens ljud och en låt under."""
import json,re,subprocess,sys
from pathlib import Path
import numpy as np, imageio_ffmpeg
S=Path('/tmp/claude-0/s/939721030900/scratchpad'); R=S/'film'; sys.path.insert(0,str(R/'art'))
from film import skyltar
from PIL import Image, ImageDraw
FF=imageio_ffmpeg.get_ffmpeg_exe(); FPS=30; HZ=48000
K=json.loads((S/'klipp.json').read_text()); UT=S/'ut'; UT.mkdir(exist_ok=True)
def kor(*a):
    r=subprocess.run([FF,'-hide_banner','-y',*map(str,a)],capture_output=True,text=True)
    if r.returncode: sys.exit(r.stderr[-3000:])
    return r.stderr
def ljud(fil,fran,langd):
    r=subprocess.run([FF,'-v','error','-ss',f'{max(fran,0):.4f}','-t',f'{langd:.4f}','-i',str(fil),'-f','f32le','-ac','2','-ar',str(HZ),'-'],capture_output=True)
    return np.frombuffer(r.stdout,dtype=np.float32).reshape(-1,2).astype(float)
def tona(b,i,u):
    b=b.copy(); i,u=int(i*HZ),int(u*HZ)
    if i: b[:i]*=np.linspace(0,1,len(b[:i]))[:,None]
    if u: b[-u:]*=np.linspace(1,0,len(b[-u:]))[:,None]
    return b
def skylt(i,text,blek):
    bild=Image.new('RGBA',(1280,720),'#2b2a1f')
    r,_=skyltar.remsa(text,(1640,922),fro=7+i,blek=blek)
    if r.width>1240: r=r.resize((1240,round(r.height*1240/r.width)))
    bild.alpha_composite(r,((1280-r.width)//2,(720-r.height)//2)); f=UT/f'skylt{i}.png'; bild.convert('RGB').save(f); return f
bitar=[];inn=[];graf=[];n=0;ruta=0;overlagg=[];gard=[];lugn=[]
for i,d in enumerate(K['delar']):
    langd=round(d.get('skylt_s',2.2)*FPS)
    f=skylt(i,d['skylt'],d.get('blek','')); inn+=['-loop',1,'-framerate',FPS,'-t',f'{langd/FPS:.4f}','-i',f]
    graf.append(f"[{n}:v]fps={FPS},scale=1280:720,format=yuv420p,setsar=1,trim=end_frame={langd},setpts=PTS-STARTPTS,fade=in:0:6,fade=out:{langd-6}:6[b{n}]"); n+=1
    print(f'{ruta/FPS:6.1f} s  skylt: {d["skylt"]}'); ruta+=langd
    fore=ruta
    for j,t in enumerate(d['tag']):
        fil=S/'tag'/f"{t['fil']}.avi"; a,b=t['fran'],t['till']; inn+=['-i',fil]
        sist=j==len(d['tag'])-1
        graf.append(f"[{n}:v]trim=start_frame={a}:end_frame={b},setpts=PTS-STARTPTS,fps={FPS},scale=1280:720:in_range=pc:out_range=tv,format=yuv420p,setsar=1"+(',fade=in:0:6' if j==0 else '')+(f',fade=out:{b-a-6}:6' if sist else '')+f'[b{n}]'); n+=1
        # ljudet börjar strax före bilden
        f0=min(.4,a/FPS); gard.append((tona(ljud(fil,a/FPS-f0,(b-a)/FPS+f0),f0+.05,.25)*t.get('ljud',1),ruta/FPS-f0))
        for text,x,y,*topp in t.get('texter',[]): overlagg.append((text,(ruta+x-a)/FPS,(ruta+y-a)/FPS,topp[0] if topp else None))
        print(f'{ruta/FPS:6.1f} s    {t["fil"]} {a}–{b}'); ruta+=b-a
    if 'musik' in d: lugn.append((fore/FPS-.8,ruta/FPS,d['musik']))
tot=ruta/FPS; print(f'{tot:6.1f} s  slut')
graf.append(''.join(f'[b{i}]' for i in range(n))+f'concat=n={n}:v=1:a=0[v0]'); nu='v0'
for j,(text,a,b,topp) in enumerate(overlagg):
    r,_=skyltar.remsa(text,(1280,720),fro=40+j); f=UT/f'text{j}.png'; r.save(f)
    inn+=['-loop',1,'-framerate',FPS,'-t',f'{b-a:.3f}','-i',f]
    graf.append(f'[{n}:v]format=rgba,fade=in:st=0:d=0.15:alpha=1,fade=out:st={b-a-.2:.3f}:d=0.2:alpha=1,setpts=PTS-STARTPTS+{a:.4f}/TB[t{j}];[{nu}][t{j}]overlay={286+(994-r.width)//2}:{topp or 704-r.height}:eof_action=pass[v{j+1}]'); nu=f'v{j+1}'; n+=1
N=round(tot*HZ); g=np.zeros((N,2)); 
for b,vid in gard:
    s=max(0,round(vid*HZ)); e=min(N,s+len(b)); g[s:e]+=b[:e-s]
m=np.zeros((N,2)); pos=0
for fil in K['musik']:
    b=ljud(R/'game/Audio/music'/fil,0,tot-pos/HZ); b=tona(b,.5,1.5); e=min(N,pos+len(b)); m[pos:e]+=b[:e-pos]; pos=e
    if pos>=N: break
niva=np.full(N,K['musikniva']); t=np.arange(N)/HZ
for a,b,k in lugn: niva*=1-(1-k)*np.clip(np.minimum((t-a)/.8,(b+.6-t)/.8),0,1)
m=tona(m[:N],.8,2.5)*niva[:,None]; blandat=g*K['gardsniva']+m
db=lambda x:20*np.log10(np.sqrt((x**2).mean())+1e-9)
for b,vid in gard:
    s=max(0,round(vid*HZ)); e=min(N,s+len(b)); print(f'   gård {db(g[s:e]*K["gardsniva"]):.0f} dB, musik {db(m[s:e]):.0f} dB vid {vid:.1f}')
raw=UT/'ljud.f32'; blandat.astype(np.float32).tofile(raw); L=['-f','f32le','-ar',HZ,'-ac',2,'-i',raw]
lufs=float(re.findall(r'I:\s+(-?[\d.]+) LUFS',kor(*L,'-af','ebur128=framelog=quiet','-f','null','-'))[-1]); lyft=-15-lufs; print('LUFS',lufs)
kor(*inn,*L,'-filter_complex',';'.join(graf),'-map',f'[{nu}]','-map',f'{n}:a','-af',f'volume={lyft:.2f}dB,alimiter=limit=0.68:level=false','-r',FPS,'-c:v','libx264','-preset','medium','-profile:v','high','-crf',21,'-maxrate',f'{min(1400,int(18.2e3*8/tot-165))}k','-bufsize','3000k','-pix_fmt','yuv420p','-c:a','aac','-b:a','160k','-movflags','+faststart','-t',f'{tot:.3f}',S/'nyheter-0.9.2.mp4')
print((S/'nyheter-0.9.2.mp4').stat().st_size/1e6,'MB')

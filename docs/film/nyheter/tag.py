"""tag.py namn bildrutor [--ark N] -- argument…   spelar in namn.avi, och lägger ett ark med bilder."""
import os,subprocess,sys,time
from pathlib import Path
S=Path('/tmp/claude-0/s/939721030900/scratchpad'); import imageio_ffmpeg
FF=imageio_ffmpeg.get_ffmpeg_exe()
i=sys.argv.index('--'); namn,rutor=sys.argv[1],int(sys.argv[2]); args=sys.argv[i+1:]
var=int(sys.argv[sys.argv.index('--ark')+1]) if '--ark' in sys.argv[:i] else 30
hem=S/'anv'/namn; hem.mkdir(parents=True,exist_ok=True); ut=S/'tag'; ut.mkdir(exist_ok=True)
env=os.environ|{'XDG_DATA_HOME':str(hem),'XDG_CONFIG_HOME':str(hem)}
scen=[a for a in args if a.startswith('res://')]; args=[a for a in args if not a.startswith('res://')]
t=time.time()
r=subprocess.run(['xvfb-run','-a','-s','-screen 0 1280x720x24',os.environ['GODOT'],'--path',str(S/os.environ.get('SPEL','film2')/'game'),'--rendering-driver','opengl3','--audio-driver','Dummy','--resolution','1280x720','--fixed-fps','30','--write-movie',str(ut/f'{namn}.avi'),'--quit-after',str(rutor),*scen,'--','--utan-gomt','--ljudlista','--ljudfro=58','--utan-musik',*([] if '--film' in args else ['--pekare']),*args],env=env,capture_output=True,text=True)
(ut/f'{namn}.txt').write_text(r.stdout+r.stderr)
print(namn,'kod',r.returncode,f'{time.time()-t:.0f} s',ut/f'{namn}.avi')
subprocess.run([FF,'-v','error','-y','-i',str(ut/f'{namn}.avi'),'-vf',f"select='not(mod(n,{var}))',drawtext=text='%{{n}}x{var}':x=8:y=8:fontsize=40:fontcolor=white:box=1:boxcolor=black,scale=560:-1,tile=3x4",'-fps_mode','vfr','-q:v','4',str(ut/f'{namn}_ark%d.jpg')])

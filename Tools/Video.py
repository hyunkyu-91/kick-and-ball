"""Encode Unity QA frames and the exact dry FX sample and cue log from the same run."""
from pathlib import Path
import subprocess, sys, wave, array, shutil
root=Path(__file__).resolve().parent.parent
# --review KB11/run-id records to that isolated Editor test only.
# Keep the original KB09 packaging command working unchanged.
review=len(sys.argv)==3 and sys.argv[1]=='--review'
if review:
    import re
    if not re.fullmatch(r'KB[0-9]+/[a-zA-Z0-9_-]+',sys.argv[2]):
        raise ValueError("Use KBnn/run-id")
    qa=(root/"QA"/sys.argv[2]).resolve(strict=True)
    if not qa.is_relative_to((root/"QA").resolve()) or not (qa/"editor.log").is_file():
        raise ValueError("Not an Editor QA run")
    log=(qa/"editor.log").read_text(encoding="utf-8",errors='replace')
    if 'KB EDITOR Play Mode result 0' not in log:
        raise ValueError("The Editor run has not finished cleanly")
else:
    qa=root/"QA"/"KB09"/sys.argv[1]
short_mode=len(sys.argv)>2 and sys.argv[2] in ("rally","gain","touch","course","fence","five","mound","protect","contact","resume","armlast","series","signing")
benefit=short_mode and sys.argv[2]=="gain"
film=root/"Build"/("Growth.mp4" if benefit else "Rallies.mp4" if short_mode else "KickAndBall.mp4")
if len(sys.argv)>2 and sys.argv[2] in ("touch","course","fence","five","mound","protect","contact","resume","armlast","series","signing"): film=root/"Build"/(sys.argv[2].title()+".mp4")
if review:
    short_mode=True
    film=qa/'KickAndBall-Editor.mp4'
    if film.exists():raise FileExistsError(film)
packed=(qa/'render.kbr').is_file() or (qa/'render.mkv').is_file()
ffmpeg=next((root.parent/".capture_tools"/"imageio_ffmpeg"/"binaries").glob("ffmpeg*exe"),"ffmpeg")
if packed:
    sys.path.insert(0,str(root/'Tools'))
    from RenderStream import RenderFile
    from PackMovie import PackedMovie
    frames=RenderFile(qa/'render.kbr') if (qa/'render.kbr').exists() else PackedMovie(qa,ffmpeg)
else:
    frames=sorted((qa/'frames').glob('frame*.png'))
    assert frames[0].stem=='frame00002'
    assert int(frames[-1].stem[5:])==len(frames)+1
    assert all(f.stat().st_size>8000 for f in frames)
fps=int((qa/'fps.txt').read_text(encoding="utf-8-sig")) if (qa/'fps.txt').exists() else 30
assert fps in (15,20,30,60)
length=24000*len(frames)//fps
samples=array.array('f',[0.])*length
stops=[int(s) for s in (qa/'film-end.tsv').read_text().splitlines()] if (qa/'film-end.tsv').is_file() else []
for event in (qa/'events.tsv').read_text().splitlines():
    fr,fx,gain=map(int,event.split())
    start=max(0,(fr-2)*24000//fps)
    pcm=array.array('f')
    pcm.frombytes((qa/f'cue{fx}.raw').read_bytes())
    end=next(((s-2)*24000//fps for s in stops if s>fr),length)
    limit=min(end,length)
    for i,v in enumerate(pcm):
        if start+i>=limit:break
        samples[start+i]+=v*(gain*.00078)
# Match the gameplay crowd bed and its frame gain envelope, including the
# full duck under the contact freeze and the separate home run roar.
if (qa/'bed.tsv').exists():
    loop=array.array('f')
    loop.frombytes((qa/'bed.raw').read_bytes())
    levels={int(f):int(v)*.0001 for f,v in (s.split() for s in (qa/'bed.tsv').read_text().splitlines())}
    assert len(loop)>24000 and max(loop)>.05 and levels
    # The crowd stays silent in a roster-only Editor preview.
    if review and 'KB03 PASS debutStudio ' in log:
        # This take skips the stadium early and goes directly to player editing.
        assert stops and 0<stops[0]<fps and max(levels.values())>0
        assert all(v==0 for f,v in levels.items() if f>fps*2)
    else:
        assert max(levels.values())>.08 or (review and 'KB03 PASS lockerreel ' in log and all(v==0 for v in levels.values()))
    span=24000//fps
    offset=None
    last=0.
    for i in range(len(frames)):
        value=levels.get(i+2,last)
        if offset is None and value>0: offset=i*span
        if offset is not None and (value>0 or last>0):
            for j in range(span):
                idx=i*span+j
                samples[idx]+=loop[(idx-offset)%len(loop)]*(last+(value-last)*(j+1)/span)
        last=value
with wave.open(str(qa/'mix.wav'),'wb') as out:
    out.setparams((1,2,24000,0,'NONE',''))
    peak=max(map(abs,samples))
    print("dry FX peak",round(peak,4))
    assert peak>0
    gain=min(1,.966/peak)
    out.writeframes(array.array("h",[int(s*gain*32767) for s in samples]).tobytes())
# The prologue and the tunnel use the pressure pulse in the dramatic mix.
# Only a pulse inside a live match denotes a home-run freeze.
import re
debut=re.search(r'^KB18 SCENE (\d+(?:\.\d+)?) Career$',log,re.M) if review else None
intro_end=int(float(debut.group(1))*fps) if debut else (len(frames)+2 if review and 'KB18 SCENE ' in log else 0)
encode=['-vcodec','libx264','-threads','3','-preset','veryfast','-profile:v','main','-crf','18','-pix_fmt','yuv420p','-acodec','aac','-ar','48000','-b:a','128k','-movflags','+faststart',str(film)]
if packed:
    assert frames.rate==fps
    mark=next((int(r.split()[0]) for r in (qa/'events.tsv').read_text().splitlines() if int(r.split()[1])==8 and int(r.split()[0])>=intro_end),None)
    frames.convert(ffmpeg,qa/'mix.wav',encode,None if mark is None else mark-2+round(fps*1.05))
else:
    subprocess.run([str(ffmpeg),'-loglevel','error','-y','-framerate',str(fps),'-start_number','2','-i',str(qa/'frames'/'frame%05d.png'),'-i',str(qa/'mix.wav')]+encode,check=True)
subprocess.run([str(ffmpeg),'-loglevel','error','-xerror','-i',str(film),'-f','null','-'],check=True)
print(len(frames),len(frames)/fps,film.stat().st_size)

# A single uninterrupted excerpt from the actual pitch. No retiming or overlay.
events=[tuple(map(int,r.split())) for r in (qa/'events.tsv').read_text().splitlines()]
contacts=[f for f,i,v in events if i==8 and f>=intro_end]
if not contacts and short_mode:
    (qa/'sync.txt').write_text(f'{fps} fps, {len(frames)} frames, {len(frames)/fps:.3f} s, {len(events)} game cues, peak {peak:.4f}\n',encoding='utf-8')
if contacts:
    anchor=contacts[0]
    cues=[(f,i) for f,i,v in events if anchor<=f<=anchor+2*fps and 8<=i<=14]
    assert [i for f,i in cues]==[8,9,10,11,12,13,14], cues
    def frame_key(i):return frames.checks[i] if packed else frames[i].read_bytes()
    strike=frame_key(anchor-2)
    end=next(f for f,i in cues if i==9)
    assert all(frame_key(n-2)==strike for n in range(anchor,end))
    assert frame_key(anchor-3)!=strike
    first_visual=next(frame for frame in range(end,end+fps//4) if frame_key(frame-2)!=strike)
    report=[f'{fps} fps, {len(frames)} frames, {len(frames)/fps:.3f} s',
            f'First home run frame {anchor}, first transition sound frame {end}, unscaled audio peak {peak:.4f}',
            f'First changed frame {first_visual}, {first_visual-anchor} identical frames ({(first_visual-anchor)/fps:.3f} s)']
    for frame,key in cues:
        report.append(f'frame {frame}, cue {key}, delta {(frame-anchor)/fps:.3f} s')
    (qa/'sync.txt').write_text('\n'.join(report)+'\n',encoding='utf-8')
    print('\n'.join(report))
    if short_mode:
        subprocess.run([str(ffmpeg),'-loglevel','error','-xerror','-i',str(film),'-f','null','-'],check=True)
        sys.exit(0)
    if packed:frames.snapshot(ffmpeg,film.parent/'ThreeCuts.png')
    else:shutil.copyfile(frames[anchor-2+round(fps*1.05)],film.parent/'ThreeCuts.png')
    start=max(0,anchor-2-round(fps*2.9))
    length=min(len(frames)-start,round(fps*10.4))
    clip=film.parent/'HomeRun.mp4'
    subprocess.run([str(ffmpeg),'-loglevel','error','-y','-ss',str(start/fps),'-i',str(film),
        '-t',str(length/fps),'-c:v','libx264','-threads','3','-preset','fast','-crf','17',
        '-profile:v','main','-pix_fmt','yuv420p','-c:a','aac','-b:a','128k',
        '-movflags','+faststart',str(clip)],check=True)
    subprocess.run([str(ffmpeg),'-loglevel','error','-xerror','-i',str(clip),'-f','null','-'],check=True)
    # Silent, short chat preview. Keep game time and the real order of the frames.
    preview=film.parent/'Impact.gif'
    subprocess.run([str(ffmpeg),'-loglevel','error','-y','-ss','2.15','-t','3.35','-i',str(clip),
        '-filter_complex','fps=20,scale=324:-2:flags=lanczos,setsar=1,split[colors][frames];[colors]palettegen=stats_mode=diff[p];[frames][p]paletteuse=dither=bayer:bayer_scale=3:diff_mode=rectangle',
        '-an','-loop','0',str(preview)],check=True)
    subprocess.run([str(ffmpeg),'-loglevel','error','-xerror','-i',str(preview),'-f','null','-'],check=True)

"""Verify one 30 Hz Unity recording and one customisation reel in QA/KB20."""
import re, sys, json, math, wave, hashlib
from pathlib import Path

qa=Path(__file__).resolve().parents[1]/'QA'/'KB20'

def take(name,expected):
    assert re.fullmatch(r'[A-Za-z][A-Za-z0-9_-]*',name)
    run=(qa/name).resolve(strict=True)
    assert run.parent==qa
    log=(run/'editor.log').read_text(encoding='utf-8',errors='replace')
    for key in ['KB03 PASS '+expected+' ','KB EDITOR Play Mode result 0','KB20 SCORE samples=504000 length=21.000 muted=False']:
        assert key in log,key
    assert not re.search(r'(?:Shader error|error CS\d+|\w+Exception:|KB03 ASSERT|KB03 FAIL|KB20 missing|KB20 score missing)',log)
    assert int((run/'fps.txt').read_text(encoding='utf-8-sig'))==30
    events=[tuple(map(int,row.split())) for row in (run/'events.tsv').read_text().splitlines()]
    stops=list(map(int,(run/'film-end.tsv').read_text().splitlines()))
    ids=[i for f,i,v in events if f<stops[0]]
    assert len(stops)==1 and ids[0]==15 and sum(i==15 for f,i,v in events)==1
    assert (run/'cue15.raw').stat().st_size==504000*4
    assert 'stopped=True skippedCues=0' in log
    return run,log,stops[0],events

run,log,stop,events=take(sys.argv[1],'debut')
assert abs(stop-630)<=1
assert 'KB18 SCENE 21.00 Title' in log and 'KB18 FINISH' in log
assert re.search(r'KB18 GAME #1 .*inning=9\b',log)
track=[(f,i) for f,i,v in events if f<stop]
targets=[(0,15),(2.58,9),(4.94,10),(5.10,3),(5.45,14),(8.65,16),(9.33,17),
         (10.76,8),(11.53,8),(12.86,7),(13.70,4),(14.22,13),(16.24,11),(16.60,10),(17.02,9)]
assert len(track)==len(targets)
for (frame,cue),(t,key) in zip(track,targets):
    assert cue==key and abs(frame-30*t)<1.1,(frame,cue,t,key)
levels={int(s.split()[0]):int(s.split()[1]) for s in (run/'bed.tsv').read_text().splitlines()}
assert all(levels[i]==0 for i in range(320,410))
assert all(levels[i]==0 for i in range(500,625))
with wave.open(str(run/'mix.wav')) as mix:
    assert mix.getframerate()==24000 and mix.getnchannels()==1 and mix.getsampwidth()==2
    # Compare energy against the silent beat. This does not grade subjective quality.
    from array import array
    def rms(lo,hi):
        mix.setpos(round(24000*lo))
        a=array('h',mix.readframes(round(24000*(hi-lo))))
        return round(20*math.log10(max(1e-8,(sum(n*n for n in a)/len(a))**.5/32768)),2)
    db={'stands':rms(6.0,7.2),'quiet':rms(11.88,12.65),'strike':rms(13.66,14.02),'rewind':rms(16.32,17.18),'dawn':rms(18.18,19.06)}
    assert db['quiet']+18<min(db['strike'],db['stands']),db

studio,skinlog,cut,clicks=take(sys.argv[2],'debutStudio')
assert 10<=cut<=15 and 'KB20 STUDIO' in skinlog
photos=re.findall(r'KB20 PHOTO cell=(\d) face=(\d) skin=(\d) hair=(\d) eyes=(\d) club=(-?\d) key=(\d+)',skinlog)
for i in range(6):
    assert any(tuple(map(int,row[:5]))==(i,i%3,i%4,i,5-i) for row in photos), i
switches=[f for f,i,v in clicks if i==0]
assert len(set(switches))==len(switches),'doubled UI clicks'
assert not any(i==15 and f>=cut for f,i,v in clicks),'score restarted'
movie_hash={}
for r in (run,studio):
    movie=r/'KickAndBall-Editor.mp4'
    assert (r/'sync.txt').is_file() and movie.stat().st_size>700000
    movie_hash[r.name]=hashlib.sha256(movie.read_bytes()).hexdigest()
out=dict(result='PASS',fps=30,frames_to_title=stop,impact_seconds=13.70,rewind_seconds=16.24,
         impact_to_rewind_seconds=2.54,cues=track,mono_24khz_rms_dbfs=db,
         studio_skip_frame=cut,portrait_keys=photos,sha256=movie_hash,
         note='Isolated automated input. Frames, audio cues and disk identity, not human gameplay.')
dest=qa/'opening-test.json'
dest.write_text(json.dumps(out,indent=2)+'\n',encoding='utf-8')
print('PASS',stop,'frames',db,'studio skip',cut,'photos',len(photos))

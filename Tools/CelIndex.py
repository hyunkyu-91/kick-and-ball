"""Read art measurements only. Actual sprite separation runs in PackCels.ps1."""
from pathlib import Path
import json, shutil
stage=Path(__file__).resolve().parents[1]
src=stage.parent/'art'/'motion'/'KB15'
dest=stage/'Assets'/'Resources'/'C15'
dest.mkdir(parents=True,exist_ok=True)
def read(name):
    return json.loads((src/name).read_text('utf-8-sig'))
rows=[]
def add(track,file,n,bbox,foot,hand,ref):
    assert len(bbox)==4 and max(bbox[2:])<407
    # Coordinates are absolute sheet pixels with the top-left origin.
    x,y,w,h=bbox
    px=(416-w)//2
    py=(416-h)//2
    ox=px+foot[0]-x
    oy=py+foot[1]-y
    rows.append([track,file,n,x,y,w,h,px,py,ox,oy,hand[0]-foot[0],hand[1]-foot[1],ref])
def offset(r,point): return [r[i]+point[i] for i in (0,1)]
for task in ('Catch','Extra'):
    for team,group in read('Catch/'+task+'.json')['teams'].items():
        for f in group['frames']:
            add('Save'+team,'Catch/'+group['file'],f['id'],f['bbox'],f['root'],f['ball'],group['referenceHeight'])
for task in ('run-slide','run-extra'):
    for team in read('Run/'+task+'.json')['sprites']:
        for f in team['frames']:
            r=f['rect']
            add('Move'+Path(team['file']).stem,'Run/'+team['file'],f['index'],r,offset(r,f['pivot_local']),offset(r,f.get('front_sole_local',[80,145])),team['nominal_standing_height'])
for task,clip in (('manifest','StrikeRed'),('manifest-B','StrikeRedBoy'),('manifest-M','StrikeMint'),('manifest-F','StrikeMintGirl')):
    group=read('Kick/'+task+'.json')
    for f in group['frames']:
        add(clip,'Kick/'+group['source'],f['index'],f['bbox'],f['support'],f.get('instep',f['support']),group['referenceHeight'])
# Right foot and left foot track the step into the pitch.
outline=[[114,3,153,348],[469,8,165,345],[810,15,187,338],[1167,21,225,337],
         [54,379,290,324],[433,383,272,313],[781,388,285,309],[1149,395,276,302],
         [88,748,245,329],[448,736,242,341],[812,732,235,345],[1146,733,257,343]]
plant=[(248,350),(614,352),(975,352),(1309,357),(236,702),(619,695),(989,696),(1351,696),
       (263,1076),(606,1076),(966,1076),(1348,1075)]
grip=[(201,176),(554,128),(821,204),(1177,149),(70,455),(452,586),(804,630),(1177,654),
      (139,892),(514,854),(891,867),(1162,918)]
for i,rect in enumerate(outline):
    add('Bowl','Stage/Underhand.png',i,rect,plant[i],grip[i],348)
for f in read('Between/Between.json')['frames']:
    add('Bridge','Between/Between.png',f['index'],f['bbox'],f['foot'],f['ball'],round(348/f['scale']))
assert len(rows)==168
for photo in ['Harbour','Plate','Clay']:
    shutil.copyfile(src/'Stage'/(photo+'.png'),dest/(photo+'.png'))
(dest/'Contact.csv').write_text(''.join(','.join(map(str,r))+'\n' for r in rows),encoding="ascii")
print(len(rows),'full-body frame records')

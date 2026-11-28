from pathlib import Path
from PIL import Image,ImageDraw
import json
r=Path(__file__).parent;d=json.loads((r/'source-audit.json').read_text());rows={}
for key in ['original','rn','react','flutter']:
 pics=[]
 if key=='flutter':pics=[{'path':p,'slide':0} for p in d[key]['images']]
 else:
  for sl in d[key]['slides']:
   for p in sl['images']:
    if p['size'] and p['size'][0]>200:pics.append(dict(p,slide=sl['slide']))
 rows[key]=pics
 for off in range(0,len(pics),12):
  sh=Image.new('RGB',(1200,1650),'#dddddd')
  for j,p in enumerate(pics[off:off+12]):
   im=Image.open(p['path']).convert('RGB');im.thumbnail((290,510));x=j%4*300;y=j//4*550;sh.paste(im,(x,y));ImageDraw.Draw(sh).text((x+4,y+514),f'{key} #{off+j} slide {p["slide"]}',fill='black')
  sh.save(r/f'{key}-sheet-{off//12}.jpg')
(r/'image-list.json').write_text(json.dumps(rows,indent=2))
print({k:len(v) for k,v in rows.items()})

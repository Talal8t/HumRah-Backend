from PIL import Image,ImageDraw
from pathlib import Path
import json
r=Path(__file__).parent;files=sorted(Path(r'C:/Users/UC/Desktop/nextjs').glob('*'));meta=[]
for k in range(0,len(files),8):
 sh=Image.new('RGB',(1400,1800),'#dddddd')
 for j,p in enumerate(files[k:k+8]):
  im=Image.open(p);meta.append({'index':k+j,'path':str(p),'size':im.size});im.thumbnail((340,840));x=j%4*350;y=j//4*900;sh.paste(im,(x,y));ImageDraw.Draw(sh).text((x+5,y+850),str(k+j),fill='black')
 sh.save(r/f'next-{k//8}.jpg')
(r/'meta.json').write_text(json.dumps(meta));print(meta)

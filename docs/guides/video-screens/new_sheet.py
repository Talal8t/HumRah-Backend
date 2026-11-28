from PIL import Image,ImageDraw
from pathlib import Path
import json
files=sorted(Path(r'C:/Users/UC/Desktop/ss').glob('*'))
r=Path(__file__).parent
meta=[]
for k in range(0,len(files),8):
 sh=Image.new('RGB',(1200,1480),'#dddddd')
 for j,p in enumerate(files[k:k+8]):
  im=Image.open(p);meta.append({'index':k+j,'name':p.name,'size':im.size});im.thumbnail((290,690));x=(j%4)*300;y=(j//4)*740;sh.paste(im,(x,y));ImageDraw.Draw(sh).text((x+8,y+700),str(k+j),fill='black')
 sh.save(r/f'new-{k//8}.jpg')
(r/'new-meta.json').write_text(json.dumps(meta))
print(meta)

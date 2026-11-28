from PIL import Image,ImageDraw
from pathlib import Path
root=Path(__file__).parent
for v in range(1,2):
 files=sorted((root/f'v{v}').glob('*.jpg'))[::1]
 for off in range(0,len(files),24):
  batch=files[off:off+24];sheet=Image.new('RGB',(1000,((len(batch)+3)//4)*560),'#dddddd')
  for i,p in enumerate(batch):
   im=Image.open(p).crop((0,45,576,1210));im.thumbnail((240,520));x=(i%4)*250;y=(i//4)*560
   if y+560>sheet.height:sheet=sheet.resize((1000,((len(batch)+3)//4)*560))
   sheet.paste(im,(x,y));ImageDraw.Draw(sheet).text((x+6,y+522),f'V{v} {p.stem}s',fill='black')
  sheet.save(root/f'detail-v{v}-{off//24+1}.jpg')

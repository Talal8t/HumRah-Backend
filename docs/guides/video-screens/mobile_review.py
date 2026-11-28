from pathlib import Path
import pypdfium2 as pdfium
from PIL import Image,ImageDraw
r=Path(__file__).parent;p=pdfium.PdfDocument(str(r/'mobile-review.pdf'));print('Pages',len(p),flush=True)
ims=[]
for i,page in enumerate(p):
 im=page.render(scale=1).to_pil();im.save(r/f'mobile-page-{i+1:02}.png')
 im.thumbnail((238,337));tile=Image.new('RGB',(250,360),'#ddd');tile.paste(im,(6,0));ImageDraw.Draw(tile).text((8,340),str(i+1),fill='black');ims.append(tile)
for k in range(0,len(ims),12):
 sh=Image.new('RGB',(1000,1080),'white')
 for j,im in enumerate(ims[k:k+12]):sh.paste(im,((j%4)*250,(j//4)*360))
 sh.save(r/f'mobile-overview-{k//12+1}.jpg')
print('Done',flush=True)

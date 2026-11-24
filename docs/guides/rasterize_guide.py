from pathlib import Path
import pypdfium2 as pdfium
from PIL import Image,ImageOps,ImageDraw
folder=Path(r'D:/fyp_Humrah/docs/guides/rendered')
pdf=pdfium.PdfDocument(str(folder/'HumRah_Complete_Request_Flow_Roman_Urdu.pdf'))
print('Pages',len(pdf))
thumbs=[]
for i,page in enumerate(pdf):
 image=page.render(scale=1.15).to_pil()
 image.save(folder/f'page-{i+1}.png')
 thumb=image.copy();thumb.thumbnail((298,430))
 tile=Image.new('RGB',(320,460),'#cccccc');tile.paste(thumb,((320-thumb.width)//2,8))
 ImageDraw.Draw(tile).text((12,440),f'Page {i+1}',fill='black')
 thumbs.append(tile)
 text=page.get_textpage().get_text_range()
 print(i+1,len(text),text[:55].replace('\r',' ').replace('\n',' '))
for offset in range(0,len(thumbs),8):
 batch=thumbs[offset:offset+8];sheet=Image.new('RGB',(1280,920),'white')
 for j,image in enumerate(batch):sheet.paste(image,((j%4)*320,(j//4)*460))
 sheet.save(folder/f'overview-{offset//8+1}.png')

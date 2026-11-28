from pathlib import Path
import pypdfium2 as pdfium
from PIL import Image,ImageDraw
r=Path(__file__).parent;p=pdfium.PdfDocument(str(r/'screens-review.pdf'))
print('Pages',len(p),flush=True)
for i,page in enumerate(p):
 im=page.render(scale=1).to_pil();im.save(r/f'review-{i+1:02}.png')
 if i>0 and len(page.get_textpage().get_text_range())<20:print('Short page',i+1,flush=True)
print('Rendered',flush=True)

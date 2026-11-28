from pathlib import Path
import pypdfium2 as p
r=Path(__file__).parent;pdf=p.PdfDocument(str(r/'powerpoint-review.pdf'));print('Native PDF pages',len(pdf))
for i in [0,2,57,62]:pdf[i].render(scale=1.333333).to_pil().save(r/f'native-slide-{i+1}.png')

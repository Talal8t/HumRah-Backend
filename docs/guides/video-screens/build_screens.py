from pathlib import Path
import json
from PIL import Image,ImageDraw
from docx import Document
from docx.shared import Inches,Pt,RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
root=Path(__file__).parent
groups=json.loads((root/'selection.json').read_text())
meta=json.loads((root/'metadata.json').read_text())
clean=root/'clean';clean.mkdir(exist_ok=True)
doc=Document();sec=doc.sections[0]
sec.page_width=Inches(8.27);sec.page_height=Inches(11.69)
sec.top_margin=Inches(.55);sec.bottom_margin=Inches(.55);sec.left_margin=Inches(.7);sec.right_margin=Inches(.7)
for name in ['Normal','Title','Heading 1','Heading 2','Subtitle']:
 st=doc.styles[name];st.font.name='Calibri';st.font.color.rgb=RGBColor(0,0,0)
 st.font.size=Pt(11 if name=='Normal' else 24 if name=='Title' else 15)
 st.paragraph_format.space_after=Pt(6)
doc.add_paragraph('HumRah App Ke Distinct Screenshots','Title')
doc.add_paragraph('Signup se Driver verification aur route preview tak','Subtitle')
doc.add_paragraph('Har aglay page par app ki aik distinct screen, dialog ya zaroori scroll portion hai. Screen ka naam aur video timestamp usay recording mein dhoondhne mein madad dete hain.')
doc.add_paragraph('Screenshots mein phone ki upar wali status bar aur neeche ki navigation strip crop ki gayi hai. Video player ke play pause controls shamil nahin hain. Password nazar aane wali jagah chhupayi gayi hai.')
doc.add_heading('Video reference',1)
for i,m in enumerate(meta):doc.add_paragraph(f'Video {i+1}  |  {m["name"]}')
n=0
for group in groups:
 for t,label in group['items']:
  n+=1;im=Image.open(root/f'v{group["video"]}'/f'{t:03}.jpg').convert('RGB')
  if group['video']==2 and t==15:
   draw=ImageDraw.Draw(im);draw.rectangle((54,300,360,347),fill='white');draw.text((65,312),'************',fill='black')
  im=im.crop((0,45,576,1210));p=clean/f'{n:02}.png';im.save(p)
  doc.add_page_break()
  doc.add_heading(f'{n:02} {label}',1)
  p0=doc.add_paragraph(f'{group["title"]}  |  Video {group["video"]}  |  {t//60:02}:{t%60:02}')
  p0.paragraph_format.space_after=Pt(8)
  p1=doc.add_paragraph();p1.alignment=WD_ALIGN_PARAGRAPH.CENTER;p1.paragraph_format.space_after=Pt(0)
  r=p1.add_run();r.add_picture(str(p),height=Inches(8.55))
  r._r.xpath('.//wp:docPr')[0].set('descr',f'{label}; Video {group["video"]}; {t//60:02}:{t%60:02}')
footer=sec.footer.paragraphs[0];footer.alignment=WD_ALIGN_PARAGRAPH.RIGHT
r=footer.add_run('HumRah  |  ');r.font.size=Pt(9)
f=OxmlElement('w:fldSimple');f.set(qn('w:instr'),'PAGE');footer._p.append(f)
# Title par inherited decorative border band rakho.
b=OxmlElement('w:pBdr')
for edge in ['top','bottom','left','right','between','bar']:
 e=OxmlElement('w:'+edge);e.set(qn('w:val'),'nil');b.append(e)
doc.paragraphs[0]._p.get_or_add_pPr().append(b)
path=root.parent/'HumRah_Distinct_App_Screenshots.docx';doc.save(path)
print('Screenshots',n,'Expected pages',n+1,'Output',path)

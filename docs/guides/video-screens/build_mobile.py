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
doc.add_paragraph('HumRah App Screens In Mobile Frames','Title')
doc.add_paragraph('Login se verification aur active ride tak','Subtitle')
doc.add_paragraph('Har aglay page par app ki aik distinct screen, dialog ya zaroori scroll portion hai. Screen ka naam aur video timestamp usay recording mein dhoondhne mein madad dete hain.')
doc.add_paragraph('Screenshots mein phone ki upar wali status bar aur neeche ki navigation strip crop ki gayi hai. Video player ke play pause controls shamil nahin hain. Password nazar aane wali jagah chhupayi gayi hai.')
doc.add_paragraph('Desktop ss ki nayi pictures aur pehle videos se li gayi distinct screens aik document mein shamil hain. Har screen ko mobile frame mein rakha gaya hai.')
doc.add_heading('Video reference',1)
for i,m in enumerate(meta):doc.add_paragraph(f'Video {i+1}  |  {m["name"]}')
records=json.loads((root/'mobile-records.json').read_text())
framed=root/'mobile-framed';framed.mkdir(exist_ok=True)
n=0
for record in records:
 n+=1;im=Image.open(record['file']).convert('RGB')
 if not record.get('cropped'): im=im.crop((0,56,720,1512))
 w,h=im.size;b=round(w*.035);top=round(w*.045);bottom=round(w*.055)
 canvas=Image.new('RGB',(w+2*b+8,h+top+bottom),'white')
 d=ImageDraw.Draw(canvas);d.rounded_rectangle((4,0,w+2*b+3,h+top+bottom-1),radius=round(w*.075),fill='#202124')
 mask=Image.new('L',im.size,0);ImageDraw.Draw(mask).rounded_rectangle((0,0,w-1,h-1),radius=round(w*.045),fill=255)
 canvas.paste(im,(b+4,top),mask)
 d.rounded_rectangle((w+2*b+4,round(h*.18),w+2*b+7,round(h*.26)),radius=2,fill='#383a3d')
 path=framed/f'{n:02}.png';canvas.save(path)
 doc.add_page_break();doc.add_heading(f'{n:02} {record["label"]}',1)
 p0=doc.add_paragraph(record['section']+'  |  '+record['source']);p0.paragraph_format.space_after=Pt(8)
 p1=doc.add_paragraph();p1.alignment=WD_ALIGN_PARAGRAPH.CENTER;p1.paragraph_format.space_after=Pt(0)
 r=p1.add_run();r.add_picture(str(path),height=Inches(8.55));r._r.xpath('.//wp:docPr')[0].set('descr',record['label'])
footer=sec.footer.paragraphs[0];footer.alignment=WD_ALIGN_PARAGRAPH.RIGHT
r=footer.add_run('HumRah  |  ');r.font.size=Pt(9)
f=OxmlElement('w:fldSimple');f.set(qn('w:instr'),'PAGE');footer._p.append(f)
# Title par inherited decorative border band rakho.
b=OxmlElement('w:pBdr')
for edge in ['top','bottom','left','right','between','bar']:
 e=OxmlElement('w:'+edge);e.set(qn('w:val'),'nil');b.append(e)
doc.paragraphs[0]._p.get_or_add_pPr().append(b)
path=root.parent/'HumRah_App_Screens_Mobile_Frames.docx';doc.save(path)
print('Screenshots',n,'Expected pages',n+1,'Output',path)

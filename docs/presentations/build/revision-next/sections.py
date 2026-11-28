from pathlib import Path
from zipfile import ZipFile,ZIP_DEFLATED
from lxml import etree as E
import uuid,json
r=Path(__file__).parent;src=r/'candidate.pptx';dst=r/'candidate-sectioned.pptx'
p='http://schemas.openxmlformats.org/presentationml/2006/main';p14='http://schemas.microsoft.com/office/powerpoint/2010/main'
with ZipFile(src) as z:
 root=E.fromstring(z.read('ppt/presentation.xml'));ids=root.find('{'+p+'}sldIdLst')
 extlst=root.find('{'+p+'}extLst')
 if extlst is None:extlst=E.SubElement(root,'{'+p+'}extLst')
 ext=E.SubElement(extlst,'{'+p+'}ext',uri='{521415D9-36F7-43E2-AB2F-B90AF26B5E84}')
 sl=E.SubElement(ext,'{'+p14+'}sectionLst',nsmap={'p14':p14})
 m=json.loads((r/'manifest.json').read_text());sections=[{'name':'Introduction','start':1}]+m['sections']
 for i,section in enumerate(sections):
  name=section['name'];a=section['start'];b=sections[i+1]['start']-1 if i+1<len(sections) else m['slides']
  sec=E.SubElement(sl,'{'+p14+'}section',name=name,id='{'+str(uuid.uuid4()).upper()+'}');lst=E.SubElement(sec,'{'+p14+'}sldIdLst')
  for i in range(a-1,b):E.SubElement(lst,'{'+p14+'}sldId',id=ids[i].get('id'))
 data=E.tostring(root,xml_declaration=True,encoding='UTF-8',standalone=True)
 with ZipFile(dst,'w',ZIP_DEFLATED) as out:
  for n in z.namelist():out.writestr(n,data if n=='ppt/presentation.xml' else z.read(n))
print('Sections added')

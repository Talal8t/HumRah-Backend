from pathlib import Path
from zipfile import ZipFile
import xml.etree.ElementTree as E,json,posixpath
from PIL import Image,ImageDraw
from io import BytesIO
root=Path(__file__).parent
sources={'original':r'C:/Users/UC/Downloads/VehicleRideSharing(Final).pptx','rn':r'C:/Users/UC/Desktop/reactnative.pptx','react':r'C:/Users/UC/Desktop/HumRah_ReactJS.pptx','desktop':r'C:/Users/UC/Desktop/HumRah_FYP_Complete.pptx','flutter':r'D:/fyp_Humrah/docs/guides/Flutter.docx'}
N={'p':'http://schemas.openxmlformats.org/presentationml/2006/main','a':'http://schemas.openxmlformats.org/drawingml/2006/main','r':'http://schemas.openxmlformats.org/officeDocument/2006/relationships'}
result={}
for key,src in sources.items():
 try:z=ZipFile(src)
 except Exception as e:print(key,e);continue
 if src.endswith('docx'):
  texts=[x.text for x in E.fromstring(z.read('word/document.xml')).findall('.//{'+N['a']+'}t')];pics=[]
  for name in z.namelist():
   if name.startswith('word/media/'):
    target=root/'assets'/('flutter-'+Path(name).name);target.write_bytes(z.read(name));pics.append(str(target))
  result[key]={'source':src,'images':pics};print(key,len(pics));continue
 pres=E.fromstring(z.read('ppt/presentation.xml'));size=pres.find('p:sldSz',N).attrib
 rels={r.attrib['Id']:r.attrib['Target'] for r in E.fromstring(z.read('ppt/_rels/presentation.xml.rels'))}
 slides=[]
 for i,node in enumerate(pres.findall('p:sldIdLst/p:sldId',N)):
  name=posixpath.normpath(rels[node.attrib['{'+N['r']+'}id']].lstrip('/') if rels[node.attrib['{'+N['r']+'}id']].startswith('/') else 'ppt/'+rels[node.attrib['{'+N['r']+'}id']]);name=name.lstrip('/')
  e=E.fromstring(z.read(name));texts=[n.text or '' for n in e.findall('.//a:t',N)]
  relpath=posixpath.dirname(name)+'/_rels/'+posixpath.basename(name)+'.rels';rs={r.attrib['Id']:r.attrib['Target'] for r in E.fromstring(z.read(relpath))} if relpath in z.namelist() else {}
  pics=[]
  for pic in e.findall('.//p:pic',N):
   b=pic.find('.//a:blip',N)
   if b is None:continue
   rid=b.attrib.get('{'+N['r']+'}embed');t=rs.get(rid,'');mp=posixpath.normpath(posixpath.dirname(name)+'/'+t).lstrip('/')
   if mp not in z.namelist():continue
   target=root/'assets'/f'{key}-s{i+1}-{Path(mp).name}';target.write_bytes(z.read(mp))
   try:im=Image.open(target);wh=im.size
   except:wh=None
   pics.append({'path':str(target),'size':wh,'name':pic.find('p:nvPicPr/p:cNvPr',N).attrib.get('name','')})
  slides.append({'slide':i+1,'part':name,'texts':texts,'images':pics})
 result[key]={'source':src,'size':size,'slides':slides}
 print(key,'size',size,'slides',len(slides))
 for sl in slides:print(sl['slide'],' / '.join(sl['texts'])[:180],'IMAGES',len(sl['images']))
(root/'source-audit.json').write_text(json.dumps(result,indent=2))

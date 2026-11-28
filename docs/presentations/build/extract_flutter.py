from pathlib import Path
from zipfile import ZipFile
from lxml import etree as E
import json,re,posixpath
r=Path(__file__).parent;src=r'D:/fyp_Humrah/docs/guides/Flutter.docx';z=ZipFile(src)
ns={'w':'http://schemas.openxmlformats.org/wordprocessingml/2006/main','a':'http://schemas.openxmlformats.org/drawingml/2006/main','r':'http://schemas.openxmlformats.org/officeDocument/2006/relationships'}
rels={n.get('Id'):n.get('Target') for n in E.fromstring(z.read('word/_rels/document.xml.rels'))};items=[];label=''
for p in E.fromstring(z.read('word/document.xml')).findall('.//w:body/w:p',ns):
 text=''.join(p.xpath('.//w:t/text()',namespaces=ns))
 if re.match(r'^\d\d ',text):label=text
 for blip in p.findall('.//a:blip',ns):
  target=rels[blip.get('{'+ns['r']+'}embed')];part=posixpath.normpath('word/'+target);path=r/'assets'/f'flutter-{len(items)+1:02}.png';path.write_bytes(z.read(part));items.append({'index':len(items),'label':label,'path':str(path)})
(r/'flutter-labelled.json').write_text(json.dumps(items,indent=2));print(len(items))

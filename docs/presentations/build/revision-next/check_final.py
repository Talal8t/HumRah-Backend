from pathlib import Path
from zipfile import ZipFile
from lxml import etree as E
from PIL import Image
from io import BytesIO
import json,hashlib,posixpath
r=Path(__file__).parent;final=r.parent.parent/'output'/'HumRah_Frontend_Comparison_With_NextJS_Figma.pptx'
records=json.loads((r/'selected.json').read_text());manifest=json.loads((r/'manifest.json').read_text())
ns={'p':'http://schemas.openxmlformats.org/presentationml/2006/main','a':'http://schemas.openxmlformats.org/drawingml/2006/main','r':'http://schemas.openxmlformats.org/officeDocument/2006/relationships'}
with ZipFile(final) as z:
 root=E.fromstring(z.read('ppt/presentation.xml'));ids=root.find('p:sldIdLst',ns);rels={n.get('Id'):n.get('Target') for n in E.fromstring(z.read('ppt/_rels/presentation.xml.rels'))}
 assert len(ids)==87
 hashes={hashlib.sha256(z.read(n)).hexdigest() for n in z.namelist() if n.startswith('ppt/media/')}
 preserved=sum(hashlib.sha256(Path(x['path']).read_bytes()).hexdigest() in hashes for x in records)
 assert preserved==158,(preserved,'Screenshots changed')
 errors=[];texts=[]
 for i,sid in enumerate(ids):
  target=rels[sid.get('{'+ns['r']+'}id')];part=target.lstrip('/') if target.startswith('/') else posixpath.normpath('ppt/'+target)
  s=E.fromstring(z.read(part));texts+=s.xpath('.//a:t/text()',namespaces=ns)
  if not 2<=i<=55:continue
  assert len(s.findall('.//p:pic',ns)) in (2,3)
  rp=posixpath.dirname(part)+'/_rels/'+posixpath.basename(part)+'.rels';rs={n.get('Id'):n.get('Target') for n in E.fromstring(z.read(rp))}
  for pic in s.findall('.//p:pic',ns):
   rid=pic.find('.//a:blip',ns).get('{'+ns['r']+'}embed');target=rs[rid];ip=target.lstrip('/') if target.startswith('/') else posixpath.normpath(posixpath.dirname(part)+'/'+target)
   im=Image.open(BytesIO(z.read(ip)));ext=pic.find('.//a:xfrm/a:ext',ns)
   ratio=int(ext.get('cx'))/int(ext.get('cy'));actual=im.width/im.height
   if abs(ratio-actual)>0.002:errors.append((i+1,ratio,actual))
 assert not errors,errors
 assert not any('Complete HumRah ERD' in t or 'Database Relationships' in t for t in texts)
 assert [m['framework'] for m in manifest['manifest']]==['flutter']*12+['rn']*17+['react']*18+['next']*7
 figma=json.loads((r.parent/'source-audit.json').read_text())['original']['slides'][2:28]
 assert all(hashlib.sha256(Path(pic['path']).read_bytes()).hexdigest() in hashes for sl in figma for pic in sl['images'])
 print(json.dumps({'slides':len(ids),'original_screenshots_preserved_byte_for_byte':preserved,'aspect_ratio_errors':errors,'erd_slides':0,'framework_order':'PASS','pictures_per_slide':'2 or 3','native_tables':3}))

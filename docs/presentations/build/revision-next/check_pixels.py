from pathlib import Path
from PIL import Image,ImageChops
r=Path(__file__).parent;old=r.parent
for label,pairs in [('React Native',[(i,i-8) for i in range(23,40)]),('React.js',[(i,i-8) for i in range(40,58)])]:
 diffs=[]
 for a,b in pairs:
  x=Image.open(old/'final-render'/f'slide-{a}.png').crop((0,0,1280,680));y=Image.open(r/'render'/f'slide-{b}.png').crop((0,0,1280,680))
  if ImageChops.difference(x.convert('RGB'),y.convert('RGB')).getbbox():diffs.append(b)
 print(label,'changed visual areas excluding page number',diffs)
diffs=[]
for a in range(3,29):
 b=a+55;x=Image.open(old/'source-render'/f'slide-{a}.png');y=Image.open(r/'render'/f'slide-{b}.png')
 if ImageChops.difference(x.convert('RGB'),y.convert('RGB')).getbbox():diffs.append(b)
print('Figma restored visual differences',diffs)

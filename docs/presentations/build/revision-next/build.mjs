import fs from 'node:fs/promises';
import {Presentation,PresentationFile} from 'file:///C:/Program Files/WindowsApps/OpenAI.CodexPrimaryRuntime.v26-1119-907-0_26.1119.907.0_x64__3k8sg7r9htsxt/dependencies/node/node_modules/@oai/artifact-tool/dist/artifact_tool.mjs';
const root='D:/fyp_Humrah/docs/presentations';
const p=Presentation.load(JSON.parse(await fs.readFile(root+'/build/imported.json','utf8')));
const figmaCopies=p.slides.items.slice(2,28).map(s=>s.copy());
p.slides.delete(Array.from({length:27},(_,i)=>i+2));
const rows=JSON.parse(await fs.readFile(root+'/build/revision-next/selected.json','utf8'));
const audit=JSON.parse(await fs.readFile(root+'/build/comparison.json','utf8'));
const font='Helvetica Neue';const white='#F7F5F1',gray='#B6B1AA',orange='#F2692A';
function text(s,v,x,y,w,h,size=24,color=white,bold=false,align='left'){
 const t=s.shapes.add({geometry:'textbox',name:v.slice(0,60),position:{left:x,top:y,width:w,height:h},fill:'none',line:{fill:'none',width:0}});t.text=v;t.text.style={fontFamily:font,fontSize:size,color,bold,alignment:align};return t;
}
function base(title,subtitle=''){
 const s=p.slides.add({width:1280,height:720});s.background.fill='#000000';text(s,title,44,26,1190,58,36,white,true);if(subtitle)text(s,subtitle,46,83,1188,36,19,gray);text(s,String(p.slides.items.length).padStart(2,'0'),1196,682,44,18,12,gray,false,'right');return s;
}
const phases={1:'Splash and welcome',2:'Login',3:'Account creation',4:'Password',5:'Profile setup',6:'Mode selection',7:'Driver verification',8:'Driver home',9:'Map and location',10:'Route preview',11:'Vehicle management',12:'Publishing setup',13:'Published rides',14:'Incoming requests',15:'Acceptance states',16:'Driver journey',17:'Rider home',26:'History',27:'Ratings',28:'Profile',29:'Emergency contacts',30:'Preferences and settings',31:'Other screens'};
const display={flutter:'Flutter',rn:'React Native',react:'React.js',next:'Next.js'};let manifest=[];let sections=[];
for(const fw of ['flutter','rn','react','next']){
 const list=rows.filter(r=>r.framework===fw).sort((a,b)=>a.order-b.order||(a.flow??a.index)-(b.flow??b.index));sections.push({name:display[fw],start:p.slides.items.length+1});
 let batches=[];for(let k=0;k<list.length;){let n=Math.min(3,list.length-k);if(list.length-k===4)n=2;batches.push(list.slice(k,k+n));k+=n;}
 for(const batch of batches){
 const phasesShown=[...new Set(batch.map(x=>phases[x.order]||'Application flow'))];
 const title=display[fw]+'   '+(phasesShown.length===1?phasesShown[0]:phasesShown[0]+' and '+phasesShown.at(-1));
 const s=base(title,'Actual supplied screenshots');
 for(let j=0;j<batch.length;j++){
  const r=batch[j];const left=batch.length===2?180+j*470:50+j*393;
  const width=batch.length===2?450:393;
  s.images.add({blob:new Uint8Array(await fs.readFile(r.path)),contentType:r.path.toLowerCase().endsWith('.png')?'image/png':'image/jpeg',alt:display[fw]+' '+r.label,fit:'contain',position:{left,top:128,width,height:512}});
  text(s,r.label,left+4,648,width-8,46,20,orange,true,'center');
 }
 s.speakerNotes.text=batch.map(r=>display[fw]+': '+r.label+'\nSource: '+r.source+'\nExtracted original asset: '+r.path).join('\n\n')+'\nScreenshot evidence only. No source implementation or live integration claim.';
 manifest.push({slide:p.slides.items.length,framework:fw,records:batch.map(r=>({index:r.index,label:r.label,unit:r.unit,path:r.path}))});
 }
}
function table(s,values,widths,y=154,rowHeight=64,size=23){
 const t=s.tables.add({rows:values.length,columns:values[0].length,left:46,top:y,width:1188,height:values.length*rowHeight,columnWidths:widths,values});
 t.borders.assign({fill:'#55514D',width:1,style:'solid'});
 for(let r=0;r<values.length;r++){t.rows[r].height=rowHeight;for(let c=0;c<values[r].length;c++){const cell=t.getCell(r,c);cell.fill=r===0?'#302B27':r%2?'#141311':'#201D1A';cell.text.style={fontFamily:font,fontSize:size,color:r===0?orange:white,bold:r===0,alignment:c===0?'left':'center'};}}
 return t;
}

// Original Figma mockups follow every technology section.
sections.push({name:'Figma mockups',start:p.slides.items.length+1});
let divider=base('Figma mockups','Original design reference after all four technologies');
text(divider,'Original HumRah screen designs',52,248,1140,70,46,white,true);
text(divider,'The following 26 slides restore the supplied prototype walkthrough. The ERD remains excluded.',52,354,1080,130,30,gray);
divider.speakerNotes.text='Source: C:/Users/UC/Downloads/VehicleRideSharing(Final).pptx. Application mockup slides 3 through 28 restored without the final ERD slide 29. Figma design references are separate from technology screenshots.';
for(let i=0;i<figmaCopies.length;i++){
 const s=p.slides.addCopy(figmaCopies[i]);
 const original=JSON.parse(await fs.readFile(root+'/build/source-audit.json','utf8')).original.slides[i+2];
 const imageItems=[...s.images.items];
 if(imageItems.length!==original.images.length)throw new Error('Figma image count mismatch '+i);
 for(let j=0;j<imageItems.length;j++){
  const im=imageItems[j];const frame=im.frame,crop=im.crop,fit=im.fit,geometry=im.geometry,rotation=im.rotation;
  const asset=original.images[j].path;
  im.replace({blob:new Uint8Array(await fs.readFile(asset)),contentType:asset.endsWith('.png')?'image/png':'image/jpeg'});
  im.frame=frame;im.crop=crop;im.fit=fit;im.geometry=geometry;im.rotation=rotation;
 }

 s.speakerNotes.text='Figma design reference. Original presentation slide '+(i+3)+'. Restored as requested after Flutter, React Native, React.js and Next.js. This is a design mockup, not proof of framework implementation.';
}
sections.push({name:'Picture comparison',start:p.slides.items.length+1});
const all=JSON.parse(await fs.readFile(root+'/build/revision-next/all-screens.json','utf8'));
const excluded=JSON.parse(await fs.readFile(root+'/build/revision-next/excluded.json','utf8'));
const keys=[...new Set(all.map(r=>r.unit))];
const stats=Object.fromEntries(['flutter','rn','react','next'].map(k=>[k,{included:rows.filter(r=>r.framework===k).length,excluded:excluded.filter(r=>r.framework===k).length}]));
const native=[];
let s=base('Four frontend picture sets','Only screen units represented in at least two technologies remain in the technology sections.');native.push(p.slides.items.length);
table(s,[['Framework','Included pictures','Singleton pictures removed'],...['flutter','rn','react','next'].map(k=>[display[k],String(stats[k].included),String(stats[k].excluded)])],[360,400,428],156,72,24);
text(s,'Figma mockups remain a separate design reference. They do not count as a fifth technology for the shared screen filter.',50,554,1160,80,25,gray);
s.speakerNotes.text='Picture-only comparison. Singleton means a normalized screen/dialog/state unit appears in just one of the four supplied technology sets. Original files and excluded pictures remain preserved on disk.';
const comparisons=[['Authentication and verification',['splash','login_email','login_phone','create_account','signup_email','signup_phone','password','mode']],['Driver publishing and journey',['identity','license','vehicle_verification','route','vehicle_selection','review_publish','requests','pickup_navigation']]];
for(const [title,units]of comparisons){
 s=base('Picture comparison   '+title,'Present and absent refer only to the supplied pictures.');native.push(p.slides.items.length);
 const values=[['Screen','Flutter','React Native','React.js','Next.js'],...units.map(key=>[key==='requests'?'Incoming ride requests':all.find(r=>r.unit===key)?.label||key,...['flutter','rn','react','next'].map(k=>all.some(r=>r.framework===k&&r.unit===key)?'Present':'Absent')])];
 table(s,values,[380,202,202,202,202],136,55,21);
 s.speakerNotes.text='Sources: Flutter.docx, reactnative.pptx, HumRah_ReactJS.pptx, and the supplied Desktop/nextjs image folder. No source code or live execution audit. Full matrix and excluded screens in the updated report.';
}
s=base('Picture comparison scope','Screenshots show appearance and captured states. They do not establish implementation completeness.');
text(s,'Next.js pictures now appear after React.js and before the Figma references.',52,165,1150,80,30);
text(s,'Singleton screen units are omitted from the technology sections. Duplicate or cropped variants are also omitted.',52,277,1150,100,30);
text(s,'The Figma section restores the original signup, Rider, Driver, exception and group mockups. No ERD returns.',52,411,1150,110,30);
text(s,'Some captures explicitly show demo or placeholder messages. The report records these as picture evidence only.',52,551,1150,82,27,gray);
await fs.writeFile(root+'/build/revision-next/manifest.json',JSON.stringify({slides:p.slides.items.length,sections,manifest,native,stats},null,2));
await fs.mkdir(root+'/build/revision-next/render',{recursive:true});
for(let i=0;i<p.slides.items.length;i++){const png=await p.export({slide:p.slides.items[i],format:'png',scale:1});await fs.writeFile(root+'/build/revision-next/render/slide-'+(i+1)+'.png',new Uint8Array(await png.arrayBuffer()));}
await (await PresentationFile.exportPptx(p)).save(root+'/build/revision-next/candidate.pptx');
console.log(JSON.stringify({slides:p.slides.items.length,sections,native,stats}));

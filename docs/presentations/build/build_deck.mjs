import fs from 'node:fs/promises';
import {Presentation,PresentationFile} from 'file:///C:/Program Files/WindowsApps/OpenAI.CodexPrimaryRuntime.v26-1119-907-0_26.1119.907.0_x64__3k8sg7r9htsxt/dependencies/node/node_modules/@oai/artifact-tool/dist/artifact_tool.mjs';
const root='D:/fyp_Humrah/docs/presentations';
const p=Presentation.load(JSON.parse(await fs.readFile(root+'/build/imported.json','utf8')));
p.slides.delete(Array.from({length:27},(_,i)=>i+2));
const rows=JSON.parse(await fs.readFile(root+'/build/screens.json','utf8'));
const audit=JSON.parse(await fs.readFile(root+'/build/comparison.json','utf8'));
const font='Helvetica Neue';const white='#F7F5F1',gray='#B6B1AA',orange='#F2692A';
function text(s,v,x,y,w,h,size=24,color=white,bold=false,align='left'){
 const t=s.shapes.add({geometry:'textbox',name:v.slice(0,60),position:{left:x,top:y,width:w,height:h},fill:'none',line:{fill:'none',width:0}});t.text=v;t.text.style={fontFamily:font,fontSize:size,color,bold,alignment:align};return t;
}
function base(title,subtitle=''){
 const s=p.slides.add({width:1280,height:720});s.background.fill='#000000';text(s,title,44,26,1190,58,36,white,true);if(subtitle)text(s,subtitle,46,83,1188,36,19,gray);text(s,String(p.slides.items.length).padStart(2,'0'),1196,682,44,18,12,gray,false,'right');return s;
}
const phases={1:'Splash and welcome',2:'Login',3:'Account creation',4:'Password',5:'Profile setup',6:'Mode selection',7:'Driver verification',8:'Driver home',9:'Map and location',10:'Route preview',11:'Vehicle management',12:'Publishing setup',13:'Published rides',14:'Incoming requests',15:'Acceptance states',16:'Driver journey',17:'Rider home',26:'History',27:'Ratings',28:'Profile',29:'Emergency contacts',30:'Preferences and settings',31:'Other screens'};
const display={flutter:'Flutter',rn:'React Native',react:'React.js'};let manifest=[];let sections=[];
for(const fw of ['flutter','rn','react']){
 const list=rows.filter(r=>r.framework===fw).sort((a,b)=>a.order-b.order||a.index-b.index);sections.push({name:display[fw],start:p.slides.items.length+1});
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
const native=[];
let s=base('Frontend screenshot coverage','Pictures only. A missing screenshot does not prove a missing implementation.');
native.push(p.slides.items.length);
table(s,[['Framework','Included pictures','Comparison units','Screenshot gaps'],['Flutter','60','60','31'],['React Native','51','51','40'],['React.js','52','52','39'],['Next.js','0','Not available','Not available']],[300,288,300,300],160,72,24);
text(s,'91 screen, dialog and state units form the comparison checklist. 33 units appear in all three available sets.',48,548,1174,70,23,gray);
s.speakerNotes.text='Sources: Flutter.docx (60 images), reactnative.pptx (53 images, 2 redundant password variants excluded), HumRah_ReactJS.pptx (54 images, 2 redundant password variants excluded). Next.js was not supplied. Comparison scope was changed by the user to screenshots only.';
s=base('Missing screenshots   Rider workflow','These gaps apply to the supplied picture sets, not to application source code.');native.push(p.slides.items.length);
table(s,[['Screen','Flutter','React Native','React.js'],['Rider home','Present','Missing','Missing'],['Ride search and matching','Missing','Missing','Missing'],['Ride details and join request','Missing','Missing','Missing'],['Rider fare approval','Missing','Missing','Missing'],['Booking and Rider tracking','Missing','Missing','Missing']],[480,236,236,236],146,70,23);
text(s,'Flutter shows a Driver fare approval error and an awaiting approval request. Neither is a Rider fare approval screen.',48,596,1180,58,22,gray);
s=base('Missing screenshots   Driver and account flow','Present means the corresponding picture exists.');native.push(p.slides.items.length);
table(s,[['Screen','Flutter','React Native','React.js'],['Splash','Present','Missing','Present'],['Vehicle selection and seats','Missing','Present','Present'],['Review before publishing','Missing','Present','Present'],['Final destination and completion','Missing','Present','Present'],['Personal and contact details','Present','Missing','Missing'],['Add and edit vehicle','Missing','Present','Present']],[480,236,236,236],144,67,22);
s=base('Flutter   visible errors and inconsistencies','Historical screenshots show these states. This is not a new live test.');
const issues=['Route preview displays Unable to calculate road route.','Ride acceptance displays fare_approval_required and HTTP 409.','Vehicle details display passenger capacity null.','Verification says complete while a document checklist says Not added.','Verification explicitly uses an offline demo label.','Driving preferences show an empty state with a disabled action.'];
issues.forEach((v,i)=>text(s,String(i+1)+'. '+v,50,150+i*76,1160,60,26));
s.speakerNotes.text='Sources: Flutter.docx screens 18 to 24, 36, 41, 49 and 56. Screens are historical captures and may not reflect current code.';
s=base('React Native and React.js   visible demo limitations','The screenshots themselves disclose these limits.');
const limits=['Published rides and incoming requests use simulated sample data.','Pickup pages say location and trip changes are not transmitted.','Accepted rider pages say live GPS and ETA still need integration.','Document preview screens show a protected placeholder.','Vehicle photos use local previews and preferences remain session only.','History screens say demo rides are not synchronized to a server.'];limits.forEach((v,i)=>text(s,String(i+1)+'. '+v,50,150+i*76,1160,60,26));
s.speakerNotes.text='React Native: slides 7, 10, 12, 15, 17 and 18. React.js: slides 9, 10, 11, 15, 17 and 18. These are statements visible within the supplied screenshots, not conclusions from source code.';
s=base('Main visual coverage differences','33 shared comparison units across Flutter, React Native and React.js');
text(s,'Flutter pictures',50,158,540,44,30,orange,true);text(s,'More account contact screens, emergency contacts, date dialogs and actual error states. Rider home also appears.',50,218,540,190,28);
text(s,'React Native and React.js pictures',666,158,550,72,30,orange,true);text(s,'More Driver publishing steps, vehicle editing, individual drop off, final destination and completed journey screens.',666,248,550,190,28);
text(s,'React.js includes a splash image that the React Native set lacks. Next.js is not available for comparison.',50,480,1160,86,28,gray);
text(s,'Recommended next captures: Rider search to booking, Rider tracking, cancellation, ratings and populated history.',50,590,1160,66,24,gray);
s.speakerNotes.text='Detailed picture-by-picture evidence and all 91 comparison units are recorded in HumRah_Frontend_Screen_Comparison.md. No code implementation status is inferred.';
await fs.writeFile(root+'/build/deck-manifest.json',JSON.stringify({slides:p.slides.items.length,sections,manifest,native},null,2));
await fs.mkdir(root+'/build/final-render',{recursive:true});
for(let i=0;i<p.slides.items.length;i++){const png=await p.export({slide:p.slides.items[i],format:'png',scale:1});await fs.writeFile(root+'/build/final-render/slide-'+(i+1)+'.png',new Uint8Array(await png.arrayBuffer()));}
await (await PresentationFile.exportPptx(p)).save(root+'/build/candidate.pptx');
console.log(JSON.stringify({slides:p.slides.items.length,sections,native}));

import fs from 'node:fs/promises';
import {Presentation,PresentationFile,FileBlob} from 'file:///C:/Program Files/WindowsApps/OpenAI.CodexPrimaryRuntime.v26-1119-907-0_26.1119.907.0_x64__3k8sg7r9htsxt/dependencies/node/node_modules/@oai/artifact-tool/dist/artifact_tool.mjs';
console.log('loaded');
const p=await PresentationFile.importPptx(await FileBlob.load('C:/Users/UC/Downloads/VehicleRideSharing(Final).pptx'));
console.log('slides',p.slides.items.length);
await fs.writeFile('D:/fyp_Humrah/docs/presentations/build/imported.json',JSON.stringify(p.toProto()));
for(let i=0;i<p.slides.items.length;i++){const b=await p.export({slide:p.slides.items[i],format:'png',scale:1});await fs.writeFile('D:/fyp_Humrah/docs/presentations/build/source-render/slide-'+(i+1)+'.png',new Uint8Array(await b.arrayBuffer()));}
console.log('done');
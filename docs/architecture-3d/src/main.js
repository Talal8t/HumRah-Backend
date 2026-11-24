import * as THREE from 'three';
import { OrbitControls } from 'three/addons/controls/OrbitControls.js';
import inventory from '../verified.json';
import edges from '../edges.json';
import './style.css';

const $ = s => document.querySelector(s);
const edgeEvidence = edge => edge.evidence || [edge.method, edge.targetMethod].filter(Boolean).join(' → ');
const layers = {
  backend: ['Controllers', 'Interfaces', 'Services', 'Data', 'Entities'],
  frontend: ['Screens', 'Widgets', 'Services', 'Models'],
  combined: ['Screens', 'Services', 'Controllers', 'Interfaces', 'Data', 'Entities'],
  database: ['Data', 'Entities'],
  all: ['Screens', 'Widgets', 'Controllers', 'Interfaces', 'Services', 'Models', 'Data', 'Entities']
};
const flows = [
  {name:'Routing and OSRM', names:['RoutingController','OsrmRoutingService','RoutingService'], note:'Backend preview OSRM ko call karta hai. Flutter RoutingService authenticated backend preview endpoint use karti hai.'},
  {name:'Driver ride publishing', names:['DriverRidesController','DriverRideService','RideShare','RidePublishService'], note:'Backend ride save karta hai. Flutter RidePublishService backend ride publication endpoint use karti hai.'},
  {name:'Rider matching', names:['RiderDiscoveryController','RideMatchingService','RouteMatchingService','IisRiderRideService'], note:'Backend route check karta hai. Flutter live mode backend search use karta hai.'},
  {name:'Join requests', names:['RideRequestsController','RideRequestService','RideRequest'], note:'Pending request seat reserve nahi karti.'},
  {name:'Itinerary and fare approval', names:['RequestItineraryController','RequestItineraryPreviewService','BookingItineraryService','RideFareQuotesController','RideQuoteService'], note:'Route aur rider quote acceptance se pehle verify hotay hain.'},
  {name:'Booking acceptance', names:['RideRequestsController','IBookingService','BookingService','RequestItineraryPreviewService','SeatAllocationService','customDbContext','RideBooking','RideSeat'], note:'Driver JWT check ke baad BookingService route aur fare verify karta hai. EF transaction ride claim, seat allocation, booking, stops aur event commit karti hai. Duplicate acceptance existing booking return karti hai; race mein stale version 409 deta hai.'},
  {name:'Cancellation', names:['BookingCancellationController','BookingService','RideSeat'], note:'Valid cancellation par seat release hoti hai.'},
  {name:'Ride lifecycle', names:['RideLifecycleController','RideLifecycleService','RideLifecyclePolicy','RideBooking'], note:'Driver journey aur rider booking ki states alag hain.'},
  {name:'GPS and ETA', names:['RideTrackingController','RideTrackingService','RouteProgressService','EtaService','RideLiveStatus'], note:'Driver GPS validate hoti hai aur authorized rider tracking dekh sakta hai.'},
  {name:'Final settlement', names:['FareSettlementController','CostFinalizationService','SettlementAllocation','CostAllocationService','RideCostCalculation'], note:'Segment cost aur accepted cap se final contribution nikalta hai.'},
  {name:'Driver verification and vehicles', names:['DriverVerificationController','DriverVerificationService','DriverVehiclesController','DriverVehicleService'], note:'Driver verification aur vehicle ownership backend check karta hai. Flutter live mode backend status, documents aur vehicles use karta hai.'},
  {name:'Fare quote and approval', names:['RideFareQuotesController','RideQuoteService','RideCostCalculation'], note:'Rider quote preview aur approval ke baad accepted amount save hota hai.'},
  {name:'Realtime messaging and notifications (planned)', names:['RideMessage','Notification'], note:'PLANNED · Database entities exist. No registered SignalR hub, client connection or live notification flow was found in the inspected source.'},
  {name:'Authentication', names:['AuthController','SignupService','LoginService','JwtTokenService'], note:'Signup aur login JWT authentication ka hissa hain.'},
  {name:'Profile and verification', names:['ProfileController','ProfileService','DriverVerificationController','DriverVerificationService'], note:'Profile aur driver verification ki operations backend services karti hain.'}
];
flows.push(
  {name:"Algorithm · OSRM alternatives",names:["OsrmRoutingService"],note:"ILLUSTRATIVE EXAMPLE · Provider routes return karta hai → Fastest route select karo → Duplicate geometry aur excessive detour reject karo → Provider failure par unavailable return hota hai"},
  {name:"Algorithm · Route matching",names:["RouteMatchingService"],note:"ILLUSTRATIVE EXAMPLE · Input: route geometry, pickup and drop-off (RouteMatchingService.cs:11) → Project both points onto the nearest road segment (line 85) → Accept only when both offsets are at most 1000 metres and pickup comes first (line 21) → Otherwise return no match; reversed journeys and invalid geometry are rejected"},
  {name:"Algorithm · Stop insertion",names:["BookingItineraryService"],note:"ILLUSTRATIVE EXAMPLE · Input: existing stops, pickup/drop-off slots and detour limit (BookingItineraryService.cs:19) → Insert logical stops while preserving order → Collapse adjacent identical routing points and retain zero-distance legs → Reject excess detour or missed existing commitments"},
  {name:"Algorithm · Whole-ride seats",names:["SeatAllocationService"],note:"ILLUSTRATIVE EXAMPLE · Input: free seat numbers, requested seats and preferences (SeatAllocationService.cs:8) → Validate duplicates and seat numbers → Return no allocation if capacity is insufficient → Select available preferences and fill remaining seats in order"},
  {name:"Algorithm · Last-seat concurrency",names:["BookingService"],note:"ILLUSTRATIVE EXAMPLE · Do requests same seat mangti hain → EF transaction parent ride claim karti hai → Current inventory dobara check hoti hai → Ek request conflict ho sakti hai"},
  {name:"Algorithm · Segment sharing",names:["CostAllocationService"],note:"ILLUSTRATIVE EXAMPLE · Input: journey cost, road segment distances, occupants and accepted caps (CostAllocationService.cs:11) → Divide cost by segment distance and occupancy → Round Rider charges down to two decimal places and apply accepted caps → Driver contribution is the remaining cost"},
  {name:"Algorithm · Journey states",names:["RideLifecycleService"],note:"ILLUSTRATIVE EXAMPLE · Input: ride, booking and action (RideLifecyclePolicy.cs:27) → Require InProgress ride for booking actions → Confirmed → PickupArrived → Onboard → Completed → Reject invalid transition or unfinished booking when completing the ride"},
  {name:"Algorithm · GPS validation",names:["RideTrackingService"],note:"ILLUSTRATIVE EXAMPLE · Coordinates aur timestamp lo → Accuracy aur age validate karo → Jump threshold compare karo → Stale ya impossible sample reject hota hai"},
  {name:"Algorithm · Route projection",names:["RouteProgressService"],note:"ILLUSTRATIVE EXAMPLE · Stored geometry aur GPS lo → Nearest segment par project karo → Progress aur remaining distance estimate karo → Off-route point par result unavailable"},
  {name:"Algorithm · Dynamic ETA",names:["EtaService"],note:"ILLUSTRATIVE EXAMPLE · Fresh authorized location lo → Remaining stops order mein rakho → OSRM road legs calculate karo → Timeout par ETA unavailable hoti hai"}
);
const colors={Interfaces:0xeacb89,Controllers:0xeea36c,Services:0x79c7bc,Data:0x849ee4,Entities:0xb898d7,Screens:0xeea36c,Widgets:0xd4bd85,Models:0x849ee4};
const renderer=new THREE.WebGLRenderer({antialias:true}); renderer.setPixelRatio(Math.min(devicePixelRatio,2)); renderer.setClearColor(0x101d2b); $('#canvas').appendChild(renderer.domElement);
const scene=new THREE.Scene(); const camera=new THREE.PerspectiveCamera(42,1,.1,200); camera.position.set(15,14,22);
const controls=new OrbitControls(camera,renderer.domElement); controls.enableDamping=true; controls.target.set(0,0,0);
scene.add(new THREE.HemisphereLight(0xe2efff,0x263140,2)); const light=new THREE.DirectionalLight(0xffffff,1.5);light.position.set(5,12,8);scene.add(light);
const grid=new THREE.GridHelper(30,30,0x284256,0x1c3040);grid.position.y=-4;scene.add(grid);
let objects=[],edgeObjects=[],view='backend',index=0,playing=false,timer=null,animate=true,selected=null;
const ray=new THREE.Raycaster(),pointer=new THREE.Vector2();
function resize(){const el=$('#canvas'); renderer.setSize(el.clientWidth,el.clientHeight);camera.aspect=el.clientWidth/el.clientHeight;camera.updateProjectionMatrix()}window.addEventListener('resize',resize);resize();
function rebuild(){
 for(const o of [...objects,...edgeObjects]){scene.remove(o);o.traverse?.(child=>{child.geometry?.dispose();if(Array.isArray(child.material))child.material.forEach(material=>material.dispose());else child.material?.dispose()})} objects=[]; edgeObjects=[];
 const active=layers[view]; let groups=active.map(layer=>inventory.filter(n=>n.layer===layer&&(view==='combined'||view==='database'||view==='all'?true:n.root===view)));
 groups.forEach((items,column)=>{let f=flows[$('#feature').value]; let priority=new Set([...edges.flatMap(e=>[e.sourceId,e.targetId]),...(f?.names||[]).map(name=>inventory.find(n=>n.name===name)?.id)]); let shown=f?items.filter(item=>f.names.includes(item.name)):items.toSorted((a,b)=>Number(priority.has(b.id))-Number(priority.has(a.id))).slice(0,28);shown.forEach((node,i)=>{
   const geometry=node.interface?new THREE.OctahedronGeometry(.38):node.layer==='Controllers'||node.layer==='Screens'?new THREE.BoxGeometry(1.25,.38,.75):node.layer==='Entities'||node.layer==='Models'?new THREE.CylinderGeometry(.38,.38,.45,12):new THREE.BoxGeometry(1.05,.42,.65);
   const mesh=new THREE.Mesh(geometry,new THREE.MeshStandardMaterial({color:colors[node.layer]||0x8ba6b7,roughness:.45,metalness:.2}));
   mesh.position.set((column-(active.length-1)/2)*3.3,(i%7-3)*.82,Math.floor(i/7)*1.25-1.8);mesh.userData=node;scene.add(mesh);objects.push(mesh);
 })});
 for(const edge of edges){const source=objects.find(o=>o.userData.id===edge.sourceId),target=objects.find(o=>o.userData.id===edge.targetId);if(!source||!target)continue;const delta=target.position.clone().sub(source.position);const arrow=new THREE.ArrowHelper(delta.clone().normalize(),source.position,delta.length(),edge.type==='ef'?0x849ee4:0xf1ad78,.3,.15);arrow.userData.edge=edge;scene.add(arrow);edgeObjects.push(arrow)}
 $('#scene-title').textContent=({backend:'Backend architecture',frontend:'Flutter architecture',combined:'Frontend and backend',database:'Database entities',all:'All components'})[view];
 $('#legend').textContent=active.join('  ·  '); filter();
}
function escape(s){return String(s??'').replace(/[&<>"]/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;'}[c]))}
function select(node,focus=true){
 selected=node; let callers=inventory.filter(x=>x.root===node.root&&x.mentions.includes(node.name)).map(x=>x.name);
 let verifiedEdges=edges.filter(e=>e.sourceId===node.id||e.targetId===node.id);
 $('#detail').innerHTML='<span class="eyebrow">'+escape(node.root.toUpperCase()+' · '+node.layer)+'</span><h2>'+escape(node.name)+'</h2><p><code>'+escape(node.path)+'</code></p><p>Namespace: '+escape(node.namespace)+'</p><p>Status: '+(node.mock?'Mock reference detected':'Source present; integration varies')+'</p><p><b>Detected method names</b><br>'+escape(node.methods.join(', ')||'No public methods extracted')+'</p><p><b>Source mentions</b><br>'+escape(node.mentions.slice(0,20).join(', ')||'None detected')+'</p><p><b>Mentioned by</b><br>'+escape(callers.slice(0,20).join(', ')||'None detected')+'</p><p>Mentions are lexical references and require call-level verification.</p><p><b>Verified edges</b><br>'+escape(verifiedEdges.map(e=>e.source+' → '+e.target+' ['+e.type+'] '+edgeEvidence(e)+' ('+e.path+':'+e.line+')').join('; ')||'None audited yet')+'</p>';
 const obj=objects.find(x=>x.userData===node); if(obj&&focus){controls.target.copy(obj.position);camera.position.copy(obj.position).add(new THREE.Vector3(5,5,9));controls.update()}filter();
}
function filter(){
 let q=$('#query').value.toLowerCase(), f=flows[$('#feature').value], matches=inventory.filter(n=>(view==='combined'||view==='database'||view==='all'||n.root===view)&&(!q||(n.name+' '+n.path+' '+n.methods.join(' ')).toLowerCase().includes(q))&&(!f||f.names.includes(n.name)));
 edgeObjects.forEach(o=>{o.visible=!selected||o.userData.edge.sourceId===selected.id||o.userData.edge.targetId===selected.id});
 objects.forEach(o=>{let highlighted=matches.includes(o.userData);o.material.opacity=q||f?(highlighted?1:.12):1;o.material.transparent=!!(q||f);o.material.emissive.setHex(selected===o.userData?0x303030:0)});
 $('#results').innerHTML=(q||f?matches.slice(0,30):[]).map(n=>'<button class="result" data-key="'+escape(n.root+'|'+n.path)+'">'+escape(n.name)+' <span>· '+escape(n.layer)+'</span></button>').join('');
 $('#results').querySelectorAll('button').forEach(b=>b.onclick=()=>select(inventory.find(n=>n.root+'|'+n.path===b.dataset.key)));
}
for(const f of flows){if(f.name.startsWith('Algorithm · ')){f.steps=f.note.split(' → ');f.names=f.steps.map(()=>f.names[0]);} else {f.steps=f.names.map((name,i)=>(i===0?'Entry point: ':'Next source component: ')+name+'. '+f.note);}}
$('#feature').innerHTML='<option value="">All components</option>'+flows.map((f,i)=>'<option value="'+i+'">'+escape(f.name)+'</option>').join('');
// Har playback step explicit evidence ke saath validate hota hai.
const palette={dependency:0xf1ad78,call:0x65d5c1,ef:0x849ee4,gap:0xc2a1dd};
const token=new THREE.Mesh(new THREE.SphereGeometry(.16,16,12),new THREE.MeshBasicMaterial({color:palette.call}));
token.visible=false;scene.add(token);
let sequence=[],progress=0,lastTime=performance.now(),currentArrow=null;
function stop(){playing=false;$('#play').textContent='Play';}
function nodeById(id){return inventory.find(n=>n.id===id);}
function edgeStep(edge){return {
  id:edge.sourceId+'|'+edge.targetId+'|'+edge.line,
  title:edge.type==='file import'?'File dependency':edge.type==='ef'?'EF Core operation':edge.type==='call'?'Verified method call':edge.type==='implements'?'Interface implementation':'Inheritance',
  fromNodeId:edge.sourceId,toNodeId:edge.targetId,relationshipType:edge.type,
  payloadLabel:edge.type==='file import'?'Imports':edge.type==='ef'?'EF Core operation':edge.type==='call'?'Method call':edge.type,
  operation:edge.evidence,sourceFile:edge.path,sourceLine:edge.line,
  evidenceStatus:'Source verified',expectedResult:edge.type==='file import'?'Source file imports the destination file; runtime execution is not established.':'The source contains this relationship.',
  description:'Inspect the source evidence to understand this relationship.',
};}
function makeSequence(){
 const feature=flows[$('#feature').value];
 if(feature){
   const list=feature.names.map(name=>inventory.find(n=>n.name===name)).filter(Boolean);
   return list.slice(0,-1).map((source,i)=>{
     const destination=list[i+1];
     const evidence=edges.find(e=>e.sourceId===source.id&&e.targetId===destination.id);
     if(evidence && ['call','ef'].includes(evidence.type)) return edgeStep(evidence);
     return {id:source.id+'|'+destination.id+'|'+i,title:'Execution link needs verification',fromNodeId:source.id,toNodeId:destination.id,relationshipType:'Illustrative sequence',payloadLabel:'Evidence gap',operation:'Not yet verified',sourceFile:source.path,sourceLine:'',evidenceStatus:'Illustrative',expectedResult:'The relationship between these components has not been verified.',description:feature.note};
   });
 }
 const visible=new Set(objects.map(o=>o.userData.id));
 return edges.filter(e=>visible.has(e.sourceId)&&visible.has(e.targetId))
  .sort((a,b)=>Number(['call','ef'].includes(b.type))-Number(['call','ef'].includes(a.type))||a.source.localeCompare(b.source))
  .slice(0,12).map(edgeStep);
}
function clearArrow(){if(currentArrow){scene.remove(currentArrow);currentArrow.traverse(child=>{child.geometry?.dispose();child.material?.dispose()});currentArrow=null;}}
function updateStep(){
 clearArrow();token.visible=false;$('#packet-label').hidden=true;
 const step=sequence[index],feature=flows[$('#feature').value];
 $('#step').textContent=step?(index+1)+' / '+sequence.length:'';
 $('#timeline').innerHTML=sequence.map((s,i)=>'<li class="'+(i===index?'current':'')+'">'+escape(s.title)+' · '+escape(s.payloadLabel)+'</li>').join('');
 if(!step){$('#execution').textContent='No evidenced relationship is visible in this view. Choose another view or feature.';return;}
 const from=nodeById(step.fromNodeId),to=nodeById(step.toNodeId);
 const start=objects.find(o=>o.userData.id===step.fromNodeId),end=objects.find(o=>o.userData.id===step.toNodeId);
 $('#execution').innerHTML='<span class="eyebrow">'+escape(feature?.name||'Architecture relationship tour')+'</span><h3>'+escape(step.title)+'</h3><p><b>From</b> '+escape(from?.name||'Unavailable')+'<br><b>To</b> '+escape(to?.name||'Unavailable')+'</p><p><b>Relationship</b> '+escape(step.relationshipType)+'<br><b>Moving</b> '+escape(step.payloadLabel)+'</p><p><b>Operation</b> '+escape(step.operation)+'<br><b>Evidence</b> '+escape(step.evidenceStatus)+' · '+escape(step.sourceFile)+(step.sourceLine?':'+step.sourceLine:'')+'</p><p><b>Result</b> '+escape(step.expectedResult)+'</p><p><b>Why</b> '+escape(step.description)+'</p><p><b>Next</b> '+escape(sequence[index+1]?.title||'End of sequence')+'</p>';
 if(!start||!end){$('#execution').insertAdjacentHTML('beforeend','<p>One or both components are outside this view. Select Combined or All Components.</p>');return;}
 const color=palette[step.relationshipType]||(['call','ef'].includes(step.relationshipType)?palette[step.relationshipType]:step.evidenceStatus==='Illustrative'?palette.gap:palette.dependency);
 const delta=end.position.clone().sub(start.position);if(delta.length()<.001)return;
 currentArrow=new THREE.ArrowHelper(delta.clone().normalize(),start.position,delta.length(),color,.35,.18);scene.add(currentArrow);
 token.material.color.setHex(color);token.position.copy(start.position);token.visible=true;
 $('#packet-label').textContent=step.payloadLabel;$('#packet-label').hidden=false;
 controls.target.copy(start.position.clone().add(end.position).multiplyScalar(.5));
}
function prepare(autoplay=false){
 stop();index=0;progress=0;rebuild();sequence=makeSequence();updateStep();
 if(autoplay&&sequence.length){playing=true;$('#play').textContent='Pause';}
}
$('#feature').onchange=()=>{selected=null;prepare(!!flows[$('#feature').value])};
$('#query').oninput=filter;
$('#flow-reset').onclick=()=>{stop();index=0;progress=0;updateStep()};
$('#next').onclick=()=>{if(sequence.length){index=(index+1)%sequence.length;progress=0;updateStep()}};
$('#prev').onclick=()=>{if(sequence.length){index=(index+sequence.length-1)%sequence.length;progress=0;updateStep()}};
$('#play').onclick=()=>{if(!sequence.length){updateStep();return;}playing=!playing;$('#play').textContent=playing?'Pause':'Play';lastTime=performance.now()};
$('nav').querySelectorAll('button').forEach(b=>b.onclick=()=>{view=b.dataset.view;document.querySelectorAll('nav button').forEach(x=>x.classList.toggle('active',x===b));selected=null;prepare(false)});
$('#reset').onclick=()=>{camera.position.set(15,14,22);controls.target.set(0,0,0);controls.update()};$('#motion').onclick=()=>{animate=!animate;$('#motion').textContent=animate?'Pause motion':'Resume motion'};
renderer.domElement.addEventListener('click',event=>{let rect=renderer.domElement.getBoundingClientRect();pointer.set((event.clientX-rect.left)/rect.width*2-1,-(event.clientY-rect.top)/rect.height*2+1);ray.setFromCamera(pointer,camera);let hit=ray.intersectObjects(objects)[0];if(hit)select(hit.object.userData)});
function frame(now=performance.now()){
 requestAnimationFrame(frame);const elapsed=Math.min(now-lastTime,100);lastTime=now;
 if(playing&&sequence.length){progress+=elapsed/Number($('#speed').value);if(progress>=1){if(index===sequence.length-1){stop();progress=1}else{index++;progress=0;updateStep()}}}
 const step=sequence[index];if(step&&token.visible){const start=objects.find(o=>o.userData.id===step.fromNodeId),end=objects.find(o=>o.userData.id===step.toNodeId);if(start&&end){token.position.lerpVectors(start.position,end.position,progress);const projected=token.position.clone().project(camera),canvas=$('#canvas');$('#packet-label').style.left=((projected.x+1)*canvas.clientWidth/2)+'px';$('#packet-label').style.top=((1-projected.y)*canvas.clientHeight/2+canvas.offsetTop)+'px';}}
 if(animate)controls.update();renderer.render(scene,camera);
}prepare();frame();
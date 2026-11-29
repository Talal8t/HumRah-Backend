import * as THREE from 'three';
import { OrbitControls } from 'three/examples/jsm/controls/OrbitControls.js';
let database, catalog, databaseLoad, catalogLoad;
import { scenarios as baseline, transactionAt } from './scenarios.js';
import { Playback } from './playback.js';
import { PacketScene, componentColors } from './packet-scene.js';
import { esc, fieldsFor, packetDetails, transactionDetails, labelPacket } from './inspectors.js';
import { mapScenarios, connected } from './mapping/scenarios.js';
import { mappingStateAt } from './mapping/flow.js';
import { osmDiagram, routeDiagram } from './mapping/diagrams.js';
import './style.css';
import './mapping/workbench.css';
import { rideStories } from './ride-stories.js';
const scenarios=[...baseline,...mapScenarios,...rideStories];

const modes=['Complete Backend Architecture','Backend Execution Flow','Database Explorer','Offline Maps and OSRM','Algorithms and Business Logic','Complete Scenario Simulator','Security and Concurrency'];
const $ = s => document.querySelector(s);
$('#app').innerHTML = `<header><div><small>HUMRAH · SOURCE-INFORMED EXPLORER</small><h1>Backend execution lab</h1></div><div><span class="pill">SIMULATED · OFFLINE</span> <button id="fullscreen">Fullscreen</button></div></header>
<main><aside class="left"><h2>Explore</h2><label for="mode">Visualization mode</label><select id="mode">${modes.map((s,i)=>`<option value="${i}">${s}</option>`).join('')}</select>
<label for="search">Search files, endpoints, tables</label><input id="search" placeholder="Booking, Vehicle, Login…"><div id="inventory"></div></aside>
<section class="center"><div class="sceneheader"><div><small id="subtitle"></small><h2 id="title"></h2></div><button id="camera">Reset camera</button></div>
<div id="map-lab" hidden></div><div id="viewport"><div id="map-inset" hidden></div><span id="source-port" class="node-port" hidden></span><span id="dest-port" class="node-port" hidden></span><button id="packet" hidden></button></div>
<div id="transfer" hidden><div><small id="packet-number"></small><b id="packet-route"></b></div><p id="packet-reason"></p><button id="inspect-current">Inspect packet</button></div>
<div class="legend">Request · Security · Services · Database · Local infrastructure · Realtime</div>
<p class="notice">Synthetic records. Playback runs locally. Source references identify backend code.</p></section>
<aside class="right"><div class="inspector-heading"><h2>Inspector</h2><button id="jump-transaction" hidden>Transaction</button></div><div id="details"></div><div id="transaction" hidden></div></aside></main>
<footer><div class="controls"><label>Scenario <select id="scenario">${[['Ride walkthroughs',rideStories],['Backend execution',baseline],['Offline mapping',mapScenarios]].map(([name,items])=>`<optgroup label="${name}">${items.map(s=>`<option value="${s.id}" ${s===baseline[0]?'selected':''}>${esc(s.name)}</option>`).join('')}</optgroup>`).join('')}</select></label>
<button id="prev">Previous</button><button id="play">Play</button><button id="next">Next</button><button id="stop">Stop</button><button id="reset">Restart</button>
<label>Speed <select id="speed">${[.25,.5,1,1.5,2,3].map(x=>`<option value="${x}" ${x===1?'selected':''}>${x}x</option>`).join('')}</select></label>
<span id="counter"></span></div><div id="timeline" aria-label="Execution steps"></div></footer>`;

const viewport = $('#viewport');
const renderer = new THREE.WebGLRenderer({antialias:true});
renderer.setPixelRatio(Math.min(devicePixelRatio,2));
viewport.prepend(renderer.domElement);
const scene = new THREE.Scene();
scene.background = new THREE.Color('#101b2b');
const camera = new THREE.PerspectiveCamera(43,1,0.1,350);
const controls = new OrbitControls(camera,renderer.domElement);
controls.enableDamping=true;
controls.minDistance=3;
controls.maxDistance=130;
function overviewCamera() {
  camera.position.set(13,11,21);
  controls.target.set(0,0,0);
  controls.update();
}
overviewCamera();
scene.add(new THREE.HemisphereLight(0xffffff,0x34465b,2));
const light = new THREE.DirectionalLight(0xffffff,2);
light.position.set(8,14,9);
scene.add(light);
const grid = new THREE.GridHelper(64,64,0x334c65,0x223347);
grid.position.y=-0.57;
scene.add(grid);

function label(text) {
  const canvas=document.createElement('canvas');
  canvas.width=512; canvas.height=96;
  const ctx=canvas.getContext('2d');
  ctx.fillStyle='#fff'; ctx.font='bold 24px system-ui'; ctx.textAlign='center';
  ctx.fillText(text,256,55,490);
  const sprite=new THREE.Sprite(new THREE.SpriteMaterial({map:new THREE.CanvasTexture(canvas),transparent:true,depthTest:false}));
  sprite.scale.set(4.2,0.8,1);
  return sprite;
}

const meshes={}, tags={};
const overviewNames=Object.keys(componentColors).slice(0,12);
const box=new THREE.BoxGeometry(3.35,1.1,2);
Object.entries(componentColors).forEach(([name,color],i)=>{
  const m=new THREE.Mesh(box,new THREE.MeshStandardMaterial({color,roughness:0.7}));
  m.position.set((i%4-1.5)*4.6,0,(Math.floor(i/4)-1)*4.5);
  m.userData.name=name; meshes[name]=m; scene.add(m);
  const tag=label(name); tag.position.copy(m.position); tag.position.y=1.05;
  tags[name]=tag; scene.add(tag);
});

const tableGroup=new THREE.Group(), links=new THREE.Group(), tableMeshes={};
scene.add(tableGroup,links);
const tableBox=new THREE.BoxGeometry(2.5,0.75,1.4);
function buildTableMeshes(){
  database.tables.forEach((t,i)=>{
  const mesh=new THREE.Mesh(tableBox,new THREE.MeshStandardMaterial({color:'#398d6e'}));
  mesh.position.set((i%7-3)*3.6,0,(Math.floor(i/7)-2)*3.3);
  mesh.userData.table=t.name;
  tableGroup.add(mesh); tableMeshes[t.name]=mesh;
  const tag=label(t.name); tag.scale.set(3.1,0.65,1); tag.position.copy(mesh.position); tag.position.y=0.8;
  tableGroup.add(tag);
  });
}

const flight=new PacketScene(scene,camera,controls,viewport,meshes,{
  packet:$('#packet'),from:$('#source-port'),to:$('#dest-port'),
});
let scenario=scenarios[0];
const clock=new Playback(scenario.steps.length);
let drawnIndex=-2, drawnBoundary=-2, currentFields={}, selectedTable=null, inspectorView='packet';
const isDatabase=()=>$('#mode').value==='2';
const step=()=>scenario.steps[clock.index];
const isStudy=()=>$('#mode').value==='3';
let studio=null,loadingStudio=null,activeTab='resources',insetKey='';
const studyTabs=[['resources','Infrastructure'],['osm','OSM objects'],['tiles','Vector tiles & SQLite'],['graph','Directed roads'],['routes','OSRM queries'],['places','Place lookup']];
function openStudy(){
  loadingStudio ??= import('./mapping/workbench.js').then(module=>studio=module.createWorkbench($('#map-lab'),$('#details'),chooseScenario)).catch(error=>{loadingStudio=null;throw error;});
  if(studio){studio.open(activeTab);return;}
  $('#map-lab').textContent='Loading local mapping resources…';
  loadingStudio.then(()=>{if(isStudy())studio.open(activeTab);}).catch(()=>{if(isStudy())$('#map-lab').textContent='Could not load the local mapping module. Reload the local preview to retry.';});
}
function chooseScenario(next){
  const select=$('#scenario');
  select.querySelector('[data-custom]')?.remove();
  if(!scenarios.some(s=>s.id===next.id)){const op=new Option(next.name,next.id);op.dataset.custom='true';select.add(op);}
  select.value=next.id;scenario=next;clock.reset(next.steps.length);
  inspectorView='packet';currentFields={};selectedTable=null;
  $('#mode').value='5';$('#search').value='';
  buildTimeline();inventory();clearLinks();overviewCamera();sync(true);
}

function clearLinks() {
  for(const child of [...links.children]) { links.remove(child); child.geometry.dispose(); child.material.dispose(); }
}
function shadeTables(selected,related=new Set()) {
  for(const [name,m] of Object.entries(tableMeshes)) {
    const affected = Boolean(currentFields[name]);
    m.material.emissive.set(affected?'#935d22':name===selected||related.has(name)?'#24553e':'#000000');
  }
  document.querySelectorAll('[data-table]').forEach(b=>b.classList.toggle('affected-table',Boolean(currentFields[b.dataset.table])));
}
function selectTable(table) {
  if(!table)return;
  selectedTable=table.name;
  inspectorView='table';
  clearLinks();
  const related=new Set();
  for(const fk of database.foreignKeys.filter(f=>f.childTable===table.name||f.parentTable===table.name)) {
    related.add(fk.childTable); related.add(fk.parentTable);
    const a=tableMeshes[fk.childTable],b=tableMeshes[fk.parentTable];
    if(a!==b) links.add(new THREE.Line(new THREE.BufferGeometry().setFromPoints([a.position,b.position]),new THREE.LineBasicMaterial({color:'#ffcb66'})));
  }
  shadeTables(table.name,related);
  tableInfo(table);
}

function showNodes() {
  const active=step(), db=isDatabase();
  tableGroup.visible=db; links.visible=db;
  for(const [name,m] of Object.entries(meshes)){
    const endpoint=active && (name===active.from || name===active.to);
    m.visible=!db && (active?Boolean(endpoint):overviewNames.includes(name));
    tags[name].visible=m.visible && !active;
    m.material.emissive.set(endpoint?(name===active.from?'#1b524f':'#48376a'):'#000000');
  }
  if(!active||db||isStudy())flight.clear();
}
function buildTimeline() {
  $('#timeline').innerHTML=scenario.steps.map((s,i)=>
    `<button data-step="${i}" data-event="${esc(s.id)}">${i+1}. ${esc(s.operation)}</button>`).join('');
}
function inspectCurrent() {
  if(!step())return;
  clock.freeze();
  inspectorView='packet';
  sync();
  $('#details').innerHTML=packetDetails(scenario,clock.index);
  const pane=$('#details').closest('aside');
  pane.scrollTop=0;
  if(matchMedia('(max-width: 900px)').matches)pane.scrollIntoView({block:'start'});
}
function renderBoundary() {
  const current=step();
  if(!current||isStudy()) {
    currentFields={};
    $('#jump-transaction').hidden=true;
    $('#transaction').hidden=true;
    $('#transaction').innerHTML='';
    return;
  }
  if(current.mapping){
    currentFields={};const arrived=clock.settledThrough===clock.index;
    const state=mappingStateAt(scenario,clock.settledThrough);
    $('#jump-transaction').hidden=false;const heading=scenario.category==='Ride walkthroughs'?'Scenario state':'Mapping state';$('#jump-transaction').textContent=heading;
    const panel=$('#transaction');panel.hidden=false;
    panel.innerHTML='<h3>'+heading+'</h3><p id="arrival-state">'+(arrived?'Packet arrived':'Packet in transit')+'</p><div id="affected-fields">'+esc(current.externalRead?'SQLite · '+current.externalRead.store+' · '+current.externalRead.table:'Local simulation · '+(current.phase??scenario.category))+'</div><details open><summary>State after completed transfers</summary><pre>'+esc(JSON.stringify(state,null,2))+'</pre></details>';
    const storyIndex=rideStories.indexOf(scenario);
    if(arrived && clock.index===scenario.steps.length-1 && storyIndex>=0 && storyIndex<rideStories.length-1){
      const nextStory=rideStories[storyIndex+1],button=document.createElement('button');
      button.id='next-story';button.textContent='Next walkthrough · '+nextStory.name;
      button.onclick=()=>chooseScenario(nextStory);panel.append(button);
    }
    return;
  }
  $('#jump-transaction').textContent='Transaction';
  const before=transactionAt(scenario,clock.index-1);
  const arrived=clock.settledThrough===clock.index;
  const visibleState=arrived?transactionAt(scenario,clock.index):before;
  currentFields=fieldsFor(current,before);
  const panel=$('#transaction');
  panel.hidden=false;
  $('#jump-transaction').hidden=false;
  panel.innerHTML=transactionDetails(current,visibleState,currentFields,arrived);
  if(isDatabase())shadeTables(selectedTable);
}
function sync(force=false) {
  const current=step(), changed=drawnIndex!==clock.index;
  const playLabel=clock.running?'Pause':'Play';
  if($('#play').textContent!==playLabel)$('#play').textContent=playLabel;
  if(force||changed) {
    drawnIndex=clock.index;
    showNodes();
    $('#counter').textContent=`${clock.index+1} / ${scenario.steps.length}`;
    $('#prev').disabled=clock.index<0; $('#next').disabled=clock.index===scenario.steps.length-1;
    const timeline=$('#timeline');
    const previous=timeline.querySelector('[aria-current]');
    if(previous){previous.removeAttribute('aria-current');previous.classList.remove('selected');}
    const selected=timeline.querySelector(`[data-step="${clock.index}"]`);
    if(selected){
      selected.classList.add('selected');selected.setAttribute('aria-current','step');
      timeline.scrollLeft+=selected.getBoundingClientRect().left-timeline.getBoundingClientRect().left - 8;
    } else timeline.scrollLeft=0;
    $('#transfer').hidden=!current||isDatabase()||isStudy();
    if(current&&!isStudy()) {
      if(!isDatabase()){
        labelPacket($('#packet'),current,clock.index,scenario.steps.length);
        flight.enter(current,clock.progress);
      }
      $('#packet-number').textContent=`STEP ${clock.index+1} OF ${scenario.steps.length}${current.tx?' · '+current.tx:''}`;
      $('#packet-route').textContent=`${current.from} → ${current.to}`;
      $('#packet-reason').textContent=current.explanation;
      if(inspectorView==='packet')$('#details').innerHTML=packetDetails(scenario,clock.index);
    } else if(inspectorView==='packet'&&!isStudy()){
      $('#details').innerHTML='<p>Select a table or source file, or press Play to follow the first request.</p>';
    }
  }
  if(force||changed||drawnBoundary!==clock.settledThrough){
    drawnBoundary=clock.settledThrough;
    renderBoundary();
  }
  if(current&&!isDatabase()&&!isStudy())flight.update(clock.progress);
  paintMappingInset(current);
}

function paintMappingInset(current){
  const inset=$('#map-inset');
  if(!current?.mapping||isDatabase()||isStudy()){inset.hidden=true;insetKey='';return;}
  const node=current.id.match(/(?:^|\.)node-(11|12|13|14)$/);
  const geo=current.output?.body?.routes??current.output?.routes;
  const ready=geo?.length&&geo[0].geometry?.coordinates;
  if(!node&&!ready){inset.hidden=true;insetKey='';return;}
  const tick=node?Math.round(clock.progress*28):0;
  const key=scenario.id+current.id+tick;inset.hidden=false;if(insetKey===key)return;insetKey=key;
  inset.innerHTML=(node?osmDiagram('way',Number(node[1])-10,tick/28):routeDiagram(geo))+
    '<small>'+(node?'Educational way 40':'Synthetic route geometry')+'</small>';
}
function resize() {
  const w=viewport.clientWidth,h=viewport.clientHeight;
  if(!w||!h)return;
  renderer.setSize(w,h);
  camera.aspect=w/h;
  camera.updateProjectionMatrix();
  if(flight.step)flight.fit();
}
new ResizeObserver(resize).observe(viewport);
function frame() {
  clock.advance(performance.now());
  controls.update(); camera.updateMatrixWorld();
  sync();
  if(!isStudy())renderer.render(scene,camera);
  requestAnimationFrame(frame);
}
$('#camera').onclick=()=>flight.step?flight.fit(true):overviewCamera();
function switchToExecution() {
  inspectorView='packet';
  if(isDatabase()||isStudy()){$('#mode').value='5';inventory();showNodes();drawnIndex=-2;}
}
function seek(index) {
  switchToExecution();clock.seek(index);sync(true);
}
$('#next').onclick=()=>seek(clock.index+1);
$('#prev').onclick=()=>seek(clock.index-1);
$('#reset').onclick=$('#stop').onclick=()=>{clock.reset();inspectorView='packet';clearLinks();sync(true);overviewCamera();};
$('#play').onclick=()=>{
  switchToExecution();
  if(clock.running)clock.pause(performance.now());else clock.play(performance.now());
  sync();
};
$('#speed').onchange=e=>{clock.setSpeed(Number(e.target.value),performance.now());sync();};
$('#scenario').onchange=e=>{const next=scenarios.find(s=>s.id===e.target.value);if(next)chooseScenario(next);};
$('#timeline').onclick=e=>{const b=e.target.closest('[data-step]');if(b)seek(Number(b.dataset.step));};
$('#packet').onpointerdown=e=>{if(e.button===0)inspectCurrent();};
$('#packet').onclick=inspectCurrent;
$('#inspect-current').onclick=inspectCurrent;
$('#jump-transaction').onclick=()=>{
  clock.freeze();sync();
  $('#transaction').scrollIntoView({block:'start'});
};
document.addEventListener('visibilitychange',()=>{if(document.hidden&&clock.running){clock.pause(performance.now());sync();}});
$('#fullscreen').onclick=()=>document.fullscreenElement?document.exitFullscreen():document.documentElement.requestFullscreen();

const ray=new THREE.Raycaster(),pointer=new THREE.Vector2();
function aim(event) {
  const r=renderer.domElement.getBoundingClientRect();
  pointer.set((event.clientX-r.left)/r.width*2-1,-(event.clientY-r.top)/r.height*2+1);
  ray.setFromCamera(pointer,camera);
}
renderer.domElement.addEventListener('pointerdown',e=>{aim(e);if(flight.hits(ray))inspectCurrent();});
renderer.domElement.addEventListener('click',e=>{
  aim(e);if(flight.hits(ray)){inspectCurrent();return;}
  const visible=Object.values(isDatabase()?tableMeshes:meshes).filter(m=>m.visible);
  const hit=ray.intersectObjects(visible,false)[0];
  if(!hit)return;
  if(hit.object.userData.table){selectTable(database.tables.find(t=>t.name===hit.object.userData.table));return;}
  if(step()){inspectCurrent();return;}
  $('#details').innerHTML=`<h3>${esc(hit.object.userData.name)}</h3><p>Select its source file to inspect the declaration.</p>`;
});
$('#transaction').onclick=e=>{
  const table=e.target.closest('[data-open-table]')?.dataset.openTable;
  if(!table)return;
  clock.pause(performance.now());$('#mode').value='2';$('#search').value='';
  inventory();sync(true);overviewCamera();
  if(database)selectTable(database.tables.find(t=>t.name===table));
  else loadInventoryData(2).then(()=>{if(isDatabase())selectTable(database.tables.find(t=>t.name===table));}).catch(()=>{});
};
function tableInfo(t){const fk=database.foreignKeys.filter(f=>f.childTable===t.name||f.parentTable===t.name);$('#details').innerHTML=`<small>METADATA VERIFIED · ${esc(database.catalog)} snapshot</small><h3>dbo.${esc(t.name)}</h3><p>${t.columns.length} fields · ${fk.length} foreign-key links</p><table><tr><th>Field</th><th>Type</th><th>Nullable</th></tr>${t.columns.map(c=>`<tr data-column="${esc(c.name)}" class="${currentFields[t.name]?.has(c.name)?'column-hit':''}"><td>${esc(c.name)}${c.identity?' · identity':''}</td><td>${esc(c.type)} (${c.maxLength})</td><td>${c.nullable?'yes':'no'}</td></tr>`).join('')}</table><details><summary>Indexes / keys</summary><pre>${esc(JSON.stringify(t.indexes,null,2))}</pre></details><details><summary>CHECK constraints</summary><pre>${esc(JSON.stringify(t.checks,null,2))}</pre></details><details open><summary>Foreign keys</summary>${fk.map(f=>`<button class="fk" data-fk="${esc(f.name)}">${esc(f.name)}</button>`).join('')}</details>`;document.querySelectorAll('.fk').forEach(b=>b.onclick=()=>{let f=database.foreignKeys.find(x=>x.name===b.dataset.fk);$('#details').innerHTML+=`<p><b>${esc(f.childTable)} → ${esc(f.parentTable)}</b><pre>${esc(JSON.stringify(f.columns,null,2))}</pre></p>`})}
function fileInfo(f){$('#details').innerHTML=`<small>SOURCE VERIFIED · declaration inventory</small><h3>${esc(f.name)}</h3><p>${esc(f.path)}<br>${esc(f.namespace||'namespace not identified')}</p><h4>Classes</h4><p>${esc(f.symbols.map(x=>x.name).join(', ')||'None extracted')}</p><h4>Method declarations</h4><pre>${esc(f.methods.map(x=>`${x.line}: ${x.signature}`).join('\n')||'No public method extracted')}</pre><details><summary>Imports (not invocation evidence)</summary><pre>${esc(f.imports.join('\n'))}</pre></details><p class="muted">Catalog is an automated declaration inventory, not a complete runtime audit.</p>`}
function endpointInfo(o){$('#details').innerHTML=`<small>SOURCE ENTRY · EXECUTION UNVERIFIED</small><h3>${esc(o.method)} ${esc(o.path)}</h3><p>${esc(o.controller)}.${esc(o.action)}<br>${esc(o.source)}:${o.line}</p><p>Request DTO: ${esc(o.requestType||'none identified')}<br>Authentication: ${o.authenticated?'required':'not marked required on action'}</p><pre>${esc(JSON.stringify(o.parameters,null,2))}</pre><p>No detailed runtime scenario is claimed for this endpoint.</p>`}
function loadInventoryData(mode){
  if(mode===2){
    databaseLoad??=import('./data/database.json').then(({default:data})=>{database=data;buildTableMeshes();}).catch(e=>{databaseLoad=null;throw e;});
    return databaseLoad;
  }
  catalogLoad??=import('./data/catalog.json').then(({default:data})=>{catalog=data;}).catch(e=>{catalogLoad=null;throw e;});
  return catalogLoad;
}
function inventory(){
  const q=$('#search').value.trim().toLowerCase(),mode=Number($('#mode').value);
  $('#title').textContent=modes[mode];
  $('#subtitle').textContent=['SOURCE CATALOG','REQUEST INDEX','SQL SERVER METADATA','LOCAL INFRASTRUCTURE','ALGORITHM EVIDENCE','SCENARIO PLAYBACK','STARTUP AND LOCKING'][mode];
  let content='';
  document.querySelector('.center').classList.toggle('map-study',mode===3);$('#map-lab').hidden=mode!==3;
  if((mode===2&&!database)||((mode===0||mode===1)&&!catalog)){
    $('#inventory').textContent='Loading local inventory…';
    loadInventoryData(mode).then(()=>{if(Number($('#mode').value)===mode)inventory();}).catch(()=>{
      if(Number($('#mode').value)===mode)$('#inventory').innerHTML='<button class="item" data-retry-inventory>Retry local inventory</button>';
    });return;
  }
  if(mode===2){
    content=database.tables.filter(t=>t.name.toLowerCase().includes(q))
      .map(t=>`<button class="item" data-table="${esc(t.name)}">${esc(t.name)} <small>${t.columns.length} fields</small></button>`).join('');
  }else if(mode===1){
    content=catalog.operations.filter(o=>`${o.path} ${o.action} ${o.controller}`.toLowerCase().includes(q))
      .map(o=>`<button class="item" data-op="${esc(o.id)}">${esc(o.method)} ${esc(o.path)}</button>`).join('');
  }else if(mode===3){
    content=studyTabs.filter(([,label])=>label.toLowerCase().includes(q)).map(([id,name])=>`<button class="item" data-map-tab="${id}" aria-current="${id===activeTab}">${esc(name)}</button>`).join('');
    openStudy();
  }else if(mode===4){
    content='<button class="item" data-explain="algo">Algorithm coverage</button>';
  }else if(mode===5){
    content=scenarios.filter(s=>s.name.toLowerCase().includes(q)).map(s=>
      `<button class="item" data-flow="${s.id}" ${s.id===scenario.id?'aria-current="true"':''}>${esc(s.name)} <small>${s.steps.length} transfers</small></button>`).join('');
  }else if(mode===6){
    content='<button class="item" data-explain="security">Startup and coordination</button>';
  }else{
    const folders={};
    for(const f of catalog.files.filter(f=>`${f.path} ${f.symbols.map(s=>s.name).join(' ')}`.toLowerCase().includes(q))) (folders[f.folder]??=[]).push(f);
    content=Object.entries(folders).map(([folder,files])=>`<details><summary>${esc(folder)} (${files.length})</summary>
      ${files.map(f=>`<button class="item" data-file="${esc(f.id)}">${esc(f.name)}</button>`).join('')}</details>`).join('');
  }
  $('#inventory').innerHTML=content||'<p>No matching entries.</p>';
  if(isDatabase())shadeTables(selectedTable);
}
$('#inventory').onclick=e=>{
  const b=e.target.closest('button');
  if(!b)return;
  if(b.hasAttribute('data-retry-inventory')){inventory();return;}
  if(b.dataset.mapTab){activeTab=b.dataset.mapTab;inventory();return;}
  if(b.dataset.flow){
    $('#scenario').value=b.dataset.flow;
    $('#scenario').dispatchEvent(new Event('change'));return;
  }
  clock.pause(performance.now());sync();
  inspectorView='catalog';
  const key=b.dataset;
  if(key.table)return selectTable(database.tables.find(t=>t.name===key.table));
  if(key.file)return fileInfo(catalog.files.find(f=>f.id===key.file));
  if(key.op)return endpointInfo(catalog.operations.find(o=>o.id===key.op));
  const notes={
    security:'Program.cs checks the main schema at startup. Testing has a separate isolation guard. HumrahWriteCoordinator asks SQL Server for a transaction-owned exclusive lock with a 5000 ms timeout. Commit or rollback releases it.',
    algo:'The booking scenarios cover the public rider-initiated acceptance path, row versions, capacity and the locked fare. Matching, ETA and navigation have additional branches outside these scenarios.',
  };
  if(key.explain)$('#details').innerHTML=`<p>${esc(notes[key.explain])}</p>`;
};
$('#mode').onchange=()=>{
  clock.pause(performance.now());inspectorView=isDatabase()?'table':'packet';
  selectedTable=null;clearLinks();inventory();sync(true);
  if(isDatabase()){
    overviewCamera();
    $('#details').innerHTML='<p>Select a table to inspect its columns and relationships.</p>';
  }
};
$('#search').oninput=inventory;
buildTimeline();inventory();resize();sync(true);requestAnimationFrame(frame);

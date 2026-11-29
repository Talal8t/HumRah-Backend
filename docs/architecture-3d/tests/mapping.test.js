import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { DatabaseSync } from 'node:sqlite';
import { Vector3 } from 'three';
import { scenarios as core, transactionAt } from '../src/scenarios.js';
import { connected,mapScenarios,allMapScenarios } from '../src/mapping/scenarios.js';
import { evidence,places,validTile,tmsY,tileBounds,archiveTile,searchPlaces,reversePlace,routeUrl,routeFixture,
  mapRoute,routeRequest,start,end,meters } from '../src/mapping/geo.js';
import { tileFlow,assetCases,assetFlow,gzipTile,plainTile } from '../src/mapping/tiles.js';
import { caseRequest,routeCases,routingFlow } from '../src/mapping/routing.js';
import { mappingStateAt } from '../src/mapping/flow.js';
import { graphPaths,roads,resourceInfo } from '../src/mapping/education.js';
import { packetDetails } from '../src/inspectors.js';
import { componentColors,packetRoute } from '../src/packet-scene.js';
import { Playback } from '../src/playback.js';

const last=flow=>flow.steps.at(-1).output;
const get=id=>allMapScenarios.find(s=>s.id===id);
test('all original flows survive; mapping sources, arrow endpoints, payloads and step IDs resolve',()=>{
  const scenarios=[...core,...mapScenarios],cache=new Map();
  assert.equal(new Set(scenarios.map(s=>s.id)).size,scenarios.length);
  for(const flow of allMapScenarios){
    assert.equal(new Set(flow.steps.map(e=>e.id)).size,flow.steps.length,flow.id);
    for(const [i,s] of flow.steps.entries()){
      assert.ok(componentColors[s.from]&&componentColors[s.to],s.from+' → '+s.to);
      const [file,n]=s.source.split(':');
      if(!cache.has(file))cache.set(file,readFileSync(new URL('../../../'+file,import.meta.url),'utf8').split(/\r?\n/));
      assert.ok(cache.get(file)[Number(n)-1]?.trim(),s.source);
      assert.ok(s.operation&&s.method&&s.explanation&&s.input&&s.output);
      assert.ok(packetDetails(flow,i).includes('Output on arrival'));
    }
    assert.equal(Object.keys(transactionAt(flow,flow.steps.length-1).transactions).length,0);
  }
});
test('tile zoom, coordinate bounds, inversion and geographic extent agree across 0–14',()=>{
  for(let z=0;z<=14;z++){
    const n=2**z;
    for(const y of [0,Math.floor(n/2),n-1]){assert.ok(validTile(z,n-1,y));assert.equal(tmsY(z,tmsY(z,y)),y);}
    for(const x of [-1,n,.5,NaN])assert.equal(validTile(z,x,0),false);
  }
  assert.equal(validTile(15,0,0),false);assert.equal(validTile(-1,0,0),false);
  assert.equal(tmsY(3,2),5);assert.deepEqual([0,1,2].map(z=>4**z),[1,4,16]);
  assert.equal(tileBounds(0,0,0).west,-180);assert.equal(tileBounds(0,0,0).east,180);
});
test('sampled archive row, verified absence and unknown high-zoom coordinate remain distinct',()=>{
  const q=archiveTile(0,0,0);assert.equal(q.status,'found');assert.equal(q.row.bytes,7546);
  assert.match(q.row.prefix,/^1F8B/);assert.equal(archiveTile(1,0,0).status,'absent');
  assert.equal(archiveTile(14,0,0).status,'unsampled');assert.equal(archiveTile(1,2,1).status,'invalid');
  assert.equal(evidence.mbtiles.schema.find(s=>s.name==='tiles').type,'view');
  assert.equal(evidence.mbtiles.metadata['planetiler:version'],'0.10.2');
  for(const r of evidence.mbtiles.samples)assert.equal(archiveTile(r.z,r.x,tmsY(r.z,r.tmsY)).row.bytes,r.bytes);
  assert.throws(()=>tileFlow('tile-picked',{z:14,x:0,y:0}),/evidence/);
});
test('tile binary preview is bounded; gzip depends on bytes; errors preserve controller semantics',()=>{
  for(const [id,payload] of [['tile',gzipTile],['tile-plain',plainTile]]){
    const s=tileFlow(id),out=last(s);assert.equal(out.status,200);
    assert.ok(out.body.bytes>=out.body.prefix.split(' ').length);assert.ok(out.body.prefix.split(' ').length<=12);
    assert.equal(out.headers['Content-Type'],'application/vnd.mapbox-vector-tile');
    assert.equal(out.headers['Content-Encoding'],id==='tile'?'gzip':undefined);
    assert.equal(out.body,payload);assert.match(packetDetails(s,s.steps.length-1),/data-payload-kind="binary"/);
  }
  for(const [id,status] of [['tile-zoom',400],['tile-bounds',400],['tile-missing',404],['tile-unavailable',500]]){
    const s=tileFlow(id);assert.equal(last(s).status,status);if(status===400)assert.ok(s.steps.every(e=>e.to!=='SQLite MBTiles'));
  }
});
test('styles, glyphs and sprites follow same-origin static middleware and the registered MIME types',()=>{
  for(const args of assetCases){const s=assetFlow(args);assert.ok(s.steps.some(e=>e.to==='Static file middleware'));
    assert.ok(s.steps.every(e=>!e.to.endsWith('Controller')));const out=last(s);
    assert.equal(out.status,args[3]?200:404);if(args[3])assert.equal(out.headers['Content-Type'],args[3]);}
  for(const url of [evidence.style.glyphs,evidence.style.sprite,...evidence.style.source.tiles])assert.ok(url.startsWith('/')&&!url.startsWith('//'));
});
test('route URL uses invariant longitude,latitude, ordered stopovers, per-point radiuses and alternatives gating',()=>{
  for(let count=0;count<=5;count++){const req=routeRequest(count,true,true);const url=new URL(routeUrl(req));
    assert.equal(url.hostname,'127.0.0.1');assert.equal(url.port,'5000');
    assert.equal(url.pathname.split('/').at(-1),[start,...req.stopovers,end].map(p=>p.longitude.toFixed(6)+','+p.latitude.toFixed(6)).join(';'));
    assert.deepEqual(url.searchParams.get('radiuses').split(';'),Array(count+2).fill('1000'));
    assert.equal(url.searchParams.get('alternatives'),String(!count));assert.equal(url.searchParams.get('steps'),'true');
    assert.equal(url.searchParams.get('overview'),'full');assert.equal(url.searchParams.get('geometries'),'geojson');}
});
test('OSRM result mapping retains metres, seconds, lon/lat geometry, snapped waypoints and optional steps',()=>{
  const req=routeRequest(0,true,true),raw=routeFixture(req),mapped=mapRoute(req,raw);
  assert.equal(mapped.status,200);assert.equal(mapped.body.routes.length,2);
  assert.deepEqual(mapped.body.waypoints[0],{...start,snapDistanceMeters:0});
  const first=mapped.body.routes[0];assert.equal(first.distanceMeters,raw.routes[0].distance);
  assert.equal(first.durationSeconds,raw.routes[0].duration);assert.deepEqual(first.geometry.coordinates[0],[start.longitude,start.latitude]);
  assert.equal(first.legs[0].steps[0].maneuverType,'depart');assert.ok(first.distanceMeters/1000>10);
  assert.ok(first.durationSeconds/60>1);assert.equal(mapped.body.straightLineDistanceMeters,meters(start,end));
  assert.deepEqual(mapRoute({...req,includeSteps:false},raw).body.routes[0].legs[0].steps,[]);
  assert.deepEqual(mapRoute(req,routeFixture(req,'bad-steps')).body.routes[0].legs[0].steps,[]);
  const max=routeRequest(5,true,true);assert.equal(mapRoute(max,routeFixture(max)).body.routes[0].legs.length,6);
});
test('route cases return exact reported status, optional alternatives, same endpoints and no fabricated error geometry',()=>{
  const errors={'route-too-many':400,'route-invalid':400,'route-no-path':422,'route-no-segment':422,'route-malformed':502,'route-unavailable':503,'route-timeout':504};
  for(const c of routeCases){let out=last(routingFlow(c[0],c[1],caseRequest(c),c[3]));
    assert.equal(out.status,errors[c[0]]??200,c[0]);
    if(out.status!==200)assert.equal(out.body.routes,undefined);
    if(c[0]==='route-single')assert.deepEqual([out.body.alternativesRequested,out.body.routes.length],[true,1]);
    if(c[0]==='route-identical')assert.equal(out.body.straightLineDistanceMeters,0);
  }
  const r=routeRequest(),bad=routeFixture(r);bad.routes[0].legs=[];assert.equal(mapRoute(r,bad).status,502);
  assert.equal(mapRoute(r,{code:'NoSegment'},false).status,422);assert.equal(mapRoute(r,{code:'Error'},false).status,502);
  assert.equal(mapRoute(r,'broken').status,502);
  const broken=routeFixture(r);broken.waypoints[0]=null;assert.equal(mapRoute(r,broken).body.message,'Routing engine returned invalid data.');
  broken.routes[0].geometry.coordinates[0]=[0];assert.equal(mapRoute(r,broken).body.message,'Invalid coordinate array.');
  broken.routes[0]=null;assert.equal(mapRoute(r,broken).status,502);
});
test('prefix tokens and displayed BM25 result order agree with executing the actual FTS5 SQL on the synthetic corpus',()=>{
  const db=new DatabaseSync(':memory:');
  try{
    db.exec("CREATE VIRTUAL TABLE LocationSearch USING fts5(Name,Aliases,tokenize='unicode61')");
    const put=db.prepare('INSERT INTO LocationSearch(rowid,Name,Aliases) VALUES(?,?,?)');
    for(const r of places.rows)put.run(r.id,r.name,r.aliases);
    const query=db.prepare('SELECT rowid AS id,bm25(LocationSearch) score FROM LocationSearch WHERE LocationSearch MATCH ? ORDER BY bm25(LocationSearch)');
    for(const input of [...Object.keys(places.golden),'raw','ISLAM','saDé','  RaW!!  ','mark Sadd','sadd raw station','Rawalpindi Rawalpindi R','__SQL__']){
      const r=searchPlaces(input),actual=query.all(r.query);
      assert.deepEqual(r.rows.map(row=>row.id),actual.map(x=>x.id),input);
      for(const row of actual)assert.ok(Math.abs(r.candidates.find(c=>c.id===row.id).score-row.score)<1e-10);
    }
  }finally{db.close();}
  for(const q of ['',null,' ','x','x'.repeat(101)])assert.equal(searchPlaces(q).status,400);
  assert.equal(searchPlaces('--',true).opened,false);assert.deepEqual(searchPlaces('UnknownFixturePlace').rows,[]);
  assert.equal(searchPlaces('Saddar',true).status,503);assert.equal(searchPlaces('Saddar!!Rawal').query,'"Saddar"* AND "Rawal"*');
});
test('reverse lookup uses the envelope, 5 km rectangle, actual Haversine radius and nearest named DTO',()=>{
  let r=reversePlace(start);assert.equal(r.row.id,1);assert.equal(r.row.distanceMeters,0);
  assert.ok(r.candidates.some(c=>c.distanceMeters>5000),'Bounding-box corners can exceed the circle');
  assert.equal(reversePlace({latitude:26,longitude:66}).status,404);
  assert.equal(reversePlace({latitude:48,longitude:2},true).opened,false);
  assert.equal(reversePlace({latitude:90.1,longitude:0}).status,400);assert.equal(reversePlace({longitude:70}).status,400);
  assert.equal(reversePlace(start,true).status,503);
});
test('educational graph obeys directed edges and the private gate; faster can be longer',()=>{
  const r=graphPaths('A','E');assert.deepEqual(r.shortest.path,['A','B','E']);assert.deepEqual(r.fastest.path,['A','C','D','E']);
  assert.ok(r.fastest.km>r.shortest.km&&r.fastest.min<r.shortest.min);
  for(const path of graphPaths('E','A').paths)for(let i=1;i<path.path.length;i++){
    const a=path.path[i-1],b=path.path[i];assert.ok(roads.some(e=>!e.restricted&&(e.a===a&&e.b===b||e.both&&e.a===b&&e.b===a)));}
  assert.equal(graphPaths('B','B').shortest.km,0);
});
test('preparation provenance, external resources and SQL Server roles stay separate',()=>{
  assert.equal(evidence.files.find(r=>r.path.endsWith('.mbtiles')).bytes,331714560);
  for(const f of evidence.files)for(const key of ['purpose','generated','consumer','format','stage','roman'])assert.ok(resourceInfo(f.path)[key],f.path);
  assert.match(evidence.commands.planetilerBuild,/--network none/);assert.match(evidence.commands.planetilerDownload,/--only-download/);
  assert.match(evidence.commands.osrmExtract,/\/opt\/car\.lua/);assert.match(evidence.commands.osrmRouted,/--algorithm mld/);
  assert.equal(evidence.osrmContainer.bind,'127.0.0.1:5000');
  assert.ok(get('prepare-locations').steps.every(s=>s.originalSource?.includes('LocationIndexBuilder/Program.cs:')));
  assert.ok(get('map-startup').steps.every(e=>!e.operation.includes('Extract')));
});
test('connected playback rebuilds resources, selected locations, route options and selected result at each prefix',()=>{
  const at=id=>connected.steps.findIndex(e=>e.id===id);
  const lastIndex=connected.steps.length-1,done=mappingStateAt(connected,lastIndex);
  assert.deepEqual(done.pickup,start);assert.deepEqual(done.destination,end);assert.equal(done.selectedRoute,0);
  assert.ok(done.mbtiles&&done.placeIndex&&done.routingGraph&&done.startup);
  assert.ok(done.routes.length===2&&done.routes[0].distanceMeters>0);
  assert.equal(mappingStateAt(connected,lastIndex-1).selectedRoute,undefined);
  assert.equal(mappingStateAt(connected,at('select-destination')-1).destination,undefined);
  assert.equal(mappingStateAt(connected,at('tile.ok')).tileResponse.bytes,7546);
  assert.deepEqual(mappingStateAt(connected,-1),{});
  assert.deepEqual(mappingStateAt(connected,lastIndex),done);
});
test('mapping packets reuse the 3D curve and share the same pause, resume and rewind clock',()=>{
  const c=new Playback(connected.steps.length,1000);c.play(0);c.advance(300);c.freeze();
  const curve=packetRoute(new Vector3(0,0,0),new Vector3(5,0,4));const point=curve.getPointAt(c.progress);
  c.advance(8500);assert.deepEqual(curve.getPointAt(c.progress),point);
  c.play(8500);c.advance(8700);assert.ok(curve.getPointAt(c.progress).distanceTo(point)>0);
  c.seek(connected.steps.length-1);assert.equal(mappingStateAt(connected,c.settledThrough).selectedRoute,0);
  c.seek(c.index-1);assert.equal(mappingStateAt(connected,c.settledThrough).selectedRoute,undefined);c.reset();
  assert.deepEqual(mappingStateAt(connected,c.settledThrough),{});
});

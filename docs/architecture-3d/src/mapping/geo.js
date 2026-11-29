import evidence from './evidence.json' with { type:'json' };
import places from './places.json' with { type:'json' };

export { evidence, places };
export const baseUrl = 'http://127.0.0.1:5000/';
export const start = { latitude:33.6, longitude:73.048 };
export const end = { latitude:33.718, longitude:73.079 };
export const stops = [
  {latitude:33.62,longitude:73.055}, {latitude:33.638,longitude:73.061},
  {latitude:33.651,longitude:73.065}, {latitude:33.675,longitude:73.071}, {latitude:33.691,longitude:73.074},
];
export const pair = p => [p.longitude,p.latitude];
export const validCoord = p => p != null && Number.isFinite(p.latitude) && Math.abs(p.latitude)<=90 &&
  Number.isFinite(p.longitude) && Math.abs(p.longitude)<=180;
export function meters(a,b) {
  const rad=Math.PI/180;
  const d=Math.sin((b.latitude-a.latitude)*rad/2)**2 +
    Math.cos(a.latitude*rad)*Math.cos(b.latitude*rad)*Math.sin((b.longitude-a.longitude)*rad/2)**2;
  const h=Math.max(0,Math.min(1,d));
  return 6371000*2*Math.atan2(Math.sqrt(h),Math.sqrt(1-h));
}
export function validTile(z,x,y) {
  return Number.isInteger(z)&&z>=0&&z<=14&&Number.isInteger(x)&&Number.isInteger(y)&&x>=0&&y>=0&&x<2**z&&y<2**z;
}
export const tmsY = (z,y) => 2**z-1-y;
export function archiveTile(z,x,y) {
  if(!validTile(z,x,y)) return {status:'invalid'};
  const row=evidence.mbtiles.samples.find(r=>r.z===z&&r.x===x&&r.tmsY===tmsY(z,y));
  if(row)return {status:'found',row};
  return {status:z<=evidence.mbtiles.allRowsThroughZoom?'absent':'unsampled'};
}
export const hexBytes = s => (s.match(/../g)??[]).join(' ').toUpperCase();
export const binary = (bytes,prefix,format,provenance) => ({kind:'binary',bytes,prefix:hexBytes(prefix),format,provenance});
export const isGzip = b => b.bytes>=2 && b.prefix.startsWith('1F 8B');
export function tileBounds(z,x,y) {
  if(!validTile(z,x,y))return null;
  const n=2**z,lat=i=>180/Math.PI*Math.atan(Math.sinh(Math.PI*(1-2*i/n)));
  return {west:360*x/n-180,east:360*(x+1)/n-180,north:lat(y),south:lat(y+1)};
}
const tokensOf = s => s.match(/[\p{L}\p{M}\p{N}]+/gu)??[];
const fold = s => s.toLowerCase().replace(/\p{Script=Latin}/gu,c=>c.normalize('NFD').replace(/\p{M}/gu,''));
const dto = r => ({id:r.id,name:r.name,category:r.category,latitude:r.latitude,longitude:r.longitude,distanceMeters:null});
export function searchPlaces(raw,unavailable=false) {
  if(typeof raw!=='string'||raw.trim().length<2||raw.length>100)
    return {status:400,message:'Search query must contain 2 to 100 characters.'};
  const tokens=tokensOf(raw.trim()),query=tokens.map(t=>`"${t}"*`).join(' AND ');
  if(!tokens.length)return {status:200,tokens,query,candidates:[],rows:[],opened:false};
  if(unavailable)return {status:503,tokens,query,message:'Location search is unavailable.'};
  // Each column of scores came from SQLite FTS5 bm25() on this exact synthetic corpus.
  // A quoted prefix is one phrase. AND keeps the intersection; BM25 adds phrase contributions.
  const lists=tokens.map(t=>Object.hasOwn(places.scores,fold(t))?places.scores[fold(t)]:{});
  const candidates=places.rows.map(r=>{
    const scores=lists.map(m=>m[r.id]);
    return {id:r.id,name:r.name,matched:scores.every(Number.isFinite),score:scores.every(Number.isFinite)?scores.reduce((a,b)=>a+b,0):null};
  });
  const selected=candidates.filter(r=>r.matched).sort((a,b)=>a.score-b.score||a.id-b.id).slice(0,20);
  return {status:200,opened:true,tokens,query,candidates,rows:selected.map(r=>dto(places.rows.find(p=>p.id===r.id)))};
}
export function reversePlace(p,unavailable=false) {
  if(p?.latitude==null||p.longitude==null)return {status:400,message:'Latitude and longitude are required.'};
  if(!validCoord(p))return {status:400,message:'Invalid coordinates.'};
  const empty={status:404,message:'No nearby named location found.'};
  if(p.latitude<23||p.latitude>38||p.longitude<60||p.longitude>78)return {...empty,opened:false,candidates:[]};
  const dLat=5000/111000,dLon=dLat/Math.cos(p.latitude*Math.PI/180);
  const box={minLat:p.latitude-dLat,maxLat:p.latitude+dLat,minLon:p.longitude-dLon,maxLon:p.longitude+dLon};
  if(unavailable)return {status:503,opened:true,box,message:'Reverse geocoding is unavailable.'};
  const candidates=places.rows.filter(r=>r.latitude>=box.minLat&&r.latitude<=box.maxLat&&r.longitude>=box.minLon&&r.longitude<=box.maxLon)
    .map(r=>({...dto(r),distanceMeters:meters(p,r)}));
  let best=null;
  for(const r of candidates)if(r.distanceMeters<=(best?.distanceMeters??5000))best=r;
  return best?{status:200,opened:true,box,candidates,row:best}:{...empty,opened:true,box,candidates};
}
export function routeUrl(request) {
  const points=[request.pickup,...(request.stopovers??[]),request.destination];
  if(points.length>7||!points.every(validCoord))return null;
  const alternatives=(request.includeAlternatives??true)&&points.length===2;
  const coords=points.map(p=>`${p.longitude.toFixed(6)},${p.latitude.toFixed(6)}`).join(';');
  return baseUrl+'route/v1/driving/'+coords+`?overview=full&geometries=geojson&steps=${request.includeSteps??false}&alternatives=${alternatives}&radiuses=${points.map(()=>'1000').join(';')}`;
}
export function routeRequest(count=0,alternatives=true,steps=false) {
  return {pickup:{...start},destination:{...end},stopovers:stops.slice(0,count),includeAlternatives:alternatives,includeSteps:steps};
}
const measure = v => typeof v==='number'&&Number.isFinite(v)&&v>=0;
const validPair = a => Array.isArray(a)&&a.length>=2&&validCoord({longitude:a[0],latitude:a[1]});
function stepDtos(items) {
  if(!Array.isArray(items)||items.length>10000)return [];
  const result=[];
  for(const s of items) {
    const m=s?.maneuver,g=s?.geometry;
    if(!m||typeof m.type!=='string'||!m.type.trim()||!measure(s.distance)||!measure(s.duration)||
      !validPair(m.location)||m.location.length!==2||g?.type!=='LineString'||!Array.isArray(g.coordinates)||
      !g.coordinates.length||g.coordinates.length>100000||!g.coordinates.every(p=>validPair(p)&&p.length===2))return [];
    result.push({distanceMeters:s.distance,durationSeconds:s.duration,name:typeof s.name==='string'?s.name:'',
      roadRef:typeof s.ref==='string'?s.ref:'',maneuverType:m.type,modifier:typeof m.modifier==='string'?m.modifier:'',
      exit:Number.isInteger(m.exit)&&m.exit>0&&m.exit<=2147483647?m.exit:null,maneuverLocation:m.location,geometry:g});
  }
  return result;
}
// A deterministic teaching response, generated from selected points. No HTTP call is made.
export function routeFixture(request,variant='normal') {
  const points=[request.pickup,...(request.stopovers??[]),request.destination];
  if(variant==='no-route'||variant==='no-segment')return {code:variant==='no-route'?'NoRoute':'NoSegment'};
  const routes=[];
  const count=(request.includeAlternatives??true)&&points.length===2&&variant!=='single'&&meters(points[0],points.at(-1))>0?2:1;
  for(let route=0;route<count;route++){
    const geometry=[],legs=[];
    for(let i=1;i<points.length;i++){
      const a=points[i-1],b=points[i],km=meters(a,b)/1000,offset=km===0?0:(route?-.009:.003);
      const via=[(a.longitude+b.longitude)/2+offset,(a.latitude+b.latitude)/2];
      const coords=[pair(a),via,pair(b)];
      const d=Math.round((meters(a,{longitude:via[0],latitude:via[1]})+meters({longitude:via[0],latitude:via[1]},b))*(route?1.18:1.1));
      const duration=Math.round(d/(route?13:10));
      const road=route?'Demo bypass':'Demo main road';
      const leg={distance:d,duration};
      if(request.includeSteps)leg.steps=[{name:road,ref:'',distance:d,duration,maneuver:{type:'depart',location:pair(a)},geometry:{type:'LineString',coordinates:coords}},
        {name:road,distance:0,duration:0,maneuver:{type:'arrive',location:pair(b)},geometry:{type:'LineString',coordinates:[pair(b)]}}];
      legs.push(leg);geometry.push(...(i===1?coords:coords.slice(1)));
    }
    routes.push({distance:legs.reduce((n,l)=>n+l.distance,0),duration:legs.reduce((n,l)=>n+l.duration,0),geometry:{type:'LineString',coordinates:geometry},legs});
  }
  if(variant==='bad-geometry')routes[0].geometry.type='Point';
  if(variant==='bad-steps')routes[0].legs[0].steps=[{maneuver:{type:''}}];
  return {code:'Ok',routes,waypoints:points.map(p=>({location:pair(p),distance:0}))};
}
export function mapRoute(request,raw,httpOk=true) {
  const error=(status,code,message)=>({status,body:{code,message}});
  if((request.stopovers?.length??0)>5)return {status:400,body:{message:'Maximum five stopovers are allowed.'}};
  if(!routeUrl(request))return error(400,'InvalidInput','Pickup, destination or stopover coordinates are invalid.');
  if(raw?.code==='NoRoute'||raw?.code==='NoSegment')return error(422,'NoRoute','No suitable driving route was found.');
  const bad=message=>error(502,'InvalidResponse',message);

  const malformed=()=>bad('Routing engine returned invalid data.');
  if(raw==null||!Object.hasOwn(raw,'code')||(raw.code!==null&&typeof raw.code!=='string'))return malformed();
  if(!httpOk||raw.code!=='Ok')return bad('Routing engine returned an error.');
  if(!Array.isArray(raw.routes)||!Array.isArray(raw.waypoints))return malformed();
  const points=2+(request.stopovers?.length??0),routes=[];
  function measurement(obj,field) {
    if(typeof obj?.[field]!=='number')return malformed();
    if(!measure(obj[field]))return bad('Invalid route measurement.');
  }
  function coordinate(value) {
    if(!Array.isArray(value))return malformed();
    if(value.length<2)return bad('Invalid coordinate array.');
    if(typeof value[0]!=='number'||typeof value[1]!=='number')return malformed();
    if(!validPair(value))return bad('Routing engine returned invalid coordinates.');
  }
  for(const r of raw.routes) {
    let error=measurement(r,'distance')||measurement(r,'duration');
    if(error)return error;
    if(!r.geometry||!Object.hasOwn(r.geometry,'type')||(r.geometry.type!==null&&typeof r.geometry.type!=='string'))return malformed();
    if(r.geometry.type!=='LineString')return bad('Invalid route geometry.');
    if(!Array.isArray(r.geometry.coordinates))return malformed();
    for(const p of r.geometry.coordinates){error=coordinate(p);if(error)return error;}
    if(r.geometry.coordinates.length<2)return bad('Route geometry is incomplete.');
    if(!Array.isArray(r.legs))return malformed();
    for(const l of r.legs){error=measurement(l,'distance')||measurement(l,'duration');if(error)return error;}
    if(r.legs.length!==points-1)return bad('Route legs are incomplete.');
    routes.push({routeIndex:routes.length,distanceMeters:r.distance,durationSeconds:r.duration,
      geometry:{type:'LineString',coordinates:r.geometry.coordinates.map(p=>p.slice(0,2))},
      legs:r.legs.map(l=>({distanceMeters:l.distance,durationSeconds:l.duration,steps:request.includeSteps?stepDtos(l.steps):[]}))});
  }
  for(const w of raw.waypoints){
    const error=coordinate(w?.location)||measurement(w,'distance');
    if(error)return error;
  }
  if(!routes.length||raw.waypoints.length!==points)return bad('Routing response is incomplete.');
  return {status:200,body:{straightLineDistanceMeters:meters(request.pickup,request.destination),
    alternativesRequested:(request.includeAlternatives??true)&&points===2,routes,
    waypoints:raw.waypoints.map(w=>({latitude:w.location[1],longitude:w.location[0],snapDistanceMeters:w.distance}))}};
}

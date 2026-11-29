import { baseUrl, start, end, stops, routeRequest, routeFixture, routeUrl, mapRoute, pair, meters } from './geo.js';
import { step, flow, entry, rc, osrm, client } from './flow.js';
import { site } from '../events.js';

export const routeCases=[
  ['route-direct','Direct road route',0,'normal'],['route-one-stop','One ordered stop',1,'normal'],
  ['route-multi','Several ordered stops',3,'normal'],['route-max','Five stopovers',5,'normal'],
  ['route-too-many','Six stopovers',6,'normal'],['route-alternatives','Compare two alternatives',0,'normal'],
  ['route-single','Only one route returned',0,'single'],['route-identical','Identical endpoints',0,'same'],
  ['route-invalid','Invalid coordinates',0,'invalid'],['route-unavailable','Local OSRM unavailable',0,'unavailable'],
  ['route-malformed','Invalid OSRM response',0,'bad-geometry'],['route-no-path','No routable path',0,'no-route'],
  ['route-no-segment','No nearby routable segment',0,'no-segment'],['route-timeout','OSRM request timed out',0,'timeout'],
  ['route-bad-steps','Invalid optional maneuver data',0,'bad-steps'],
];
export function caseRequest([id,,count,variant]) {
  const req=routeRequest(count,id!=='route-direct',true);
  if(count>5)req.stopovers=[...stops,{latitude:33.70,longitude:73.077}];
  if(variant==='same')req.destination={...req.pickup};
  if(variant==='invalid')req.pickup.latitude=95;
  return req;
}
export function routingFlow(id,name,request=routeRequest(),variant='normal') {
  const ctl='RoutingController',svc='OsrmRoutingService',http='HttpClient',os='humrah-osrm';
  const ss=entry(ctl,'GetRoutes','POST /api/routing/routes',rc(19),true),add=(...a)=>ss.push(step(...a));
  const finish=()=>flow(id,name,'OSRM routing',ss);
  const fail=(line,status,body)=>{
    add('error',ctl,client,rc(line),'HTTP '+status+' · route unavailable',
      {status},{status,body},'Controller is wajah ke mutabiq status aur message deta hai. Failure mein koi road geometry nahin banti.',
      {arrival:{routeResult:{status},routes:[],selectedRoute:null}});
    return finish();
  };
  const stopCount=request.stopovers?.length??0;
  add('dto',ctl,ctl,rc(27),'Bind RouteRequestDto',request,{stopovers:stopCount,maximum:5},
    'Pickup, destination aur ordered stopovers liye jate hain. Controller zyada se zyada paanch darmiyani stops qabool karta hai.');
  if(stopCount>5)return fail(30,400,{message:'Maximum five stopovers are allowed.'});
  const url=routeUrl(request);
  add('service',ctl,svc,rc(37),'Validate pickup and destination',request,{valid:Boolean(url)},'Typed service pickup, destination aur har stop ki finite geographic bounds check karti hai.',
    {invokes:'OsrmRoutingService.GetRoutesAsync'});
  if(!url)return fail(49,400,mapRoute(request,null).body);
  const points=[request.pickup,...(request.stopovers??[]),request.destination],alts=(request.includeAlternatives??true)&&stopCount===0;
  add('order',svc,svc,osrm(74),'Format ordered coordinates',{points},{orderedLonLat:points.map(pair),radiusMeters:1000},
    'DTO mein latitude aur longitude naam se aate hain. OSRM URL mein longitude pehle hai. Har value invariant format mein chhay decimal places leti hai.');
  add('url',svc,http,osrm(106),'Build local OSRM GET URL',{baseAddress:baseUrl,stopCount,includeAlternatives:request.includeAlternatives,includeSteps:request.includeSteps},
    {url},alts?'Seedhi ride par alternatives mangi ja sakti hain. Overview full aur geometry geojson hai.':'Stopovers ke saath alternatives false hota hai. includeSteps alag option hai.',
    {arrival:{orderedPoints:points,url,alternativesRequested:alts},preview:`GET route/v1/driving · ${points.length} points`});
  add('get',http,os,osrm(116),'Send request to the local graph',{url,timeoutSeconds:20},
    {transport:'loopback',outcome:variant==='unavailable'?'HttpRequestException':variant==='timeout'?'OperationCanceledException':'response'},
    'Typed HttpClient local Docker port 5000 par GET bhejta hai. Yeh playback real network call nahin karta.');
  if(variant==='unavailable')return fail(76,503,{message:'Routing engine is unavailable.'});
  if(variant==='timeout')return fail(85,504,{message:'Routing request timed out.'});
  const raw=routeFixture(request,variant),mapped=mapRoute(request,raw);
  add('raw',os,http,osrm(121),'Receive the OSRM response',{requestPath:new URL(url).pathname},raw,
    'Code, routes aur snapped waypoints OSRM response ki misaal hain. Yeh coordinates aur timings taleemi fixture se aaye hain.',
    {preview:'OSRM JSON · '+raw.code});
  add('parse',http,svc,osrm(132),'Read JSON and check OSRM code',{code:raw.code,httpStatus:200},{code:raw.code},
    'NoRoute ya NoSegment pehle check hota hai. Doosre upstream errors InvalidResponse bante hain.');
  if(mapped.status===422)return fail(59,422,mapped.body);
  if(mapped.status!==200){
    add('invalid',svc,svc,osrm(193),'Reject invalid route geometry',{geometry:raw.routes?.[0]?.geometry?.type},{code:'InvalidResponse'},
      'Geometry LineString honi chahiye. Ghalat upstream data ko local route samajh kar wapas nahin bheja jata.');
    return fail(67,mapped.status,mapped.body);
  }
  const body=mapped.body;
  add('distance',svc,'DistanceCalculator',osrm(159),'Measure straight-line distance',{pickup:request.pickup,destination:request.destination},
    {meters:meters(request.pickup,request.destination)},'Pickup aur destination ke darmiyan seedha Haversine fasla road ki lambai se alag hai.');
  add('geometry',svc,svc,osrm(179),'Map route options and GeoJSON LineStrings',
    {rawRoutes:raw.routes.map(r=>({distance:r.distance,duration:r.duration,geometry:r.geometry}))},
    {routes:body.routes.map(r=>({routeIndex:r.routeIndex,distanceMeters:r.distanceMeters,durationSeconds:r.durationSeconds,geometry:r.geometry}))},
    'Har option ko 0-based index milta hai. Metres aur seconds DTO mein isi unit mein rehte hain. Lab unhein km aur minute mein bhi dikhati hai.',
    {preview:`${body.routes.length} LineString option(s)`});
  if(request.includeSteps)add('maneuvers',svc,'OsrmStepReader',site('Services/Routing/OsrmStepReader.cs','Read',7),
    'Read optional visual maneuvers',{steps:raw.routes[0].legs[0].steps},{steps:body.routes[0].legs[0].steps},
    'Leg mein valid maneuver, location aur geometry hon to steps milte hain. Malformed optional step array par reader khaali steps deta hai.');
  add('legs',svc,svc,osrm(249),'Check legs and snapped waypoints',{inputPoints:points.length},
    {legCounts:body.routes.map(r=>r.legs.length),waypoints:body.waypoints},'Har option mein points se aik kam legs hon. Har input point ka aik snapped waypoint aur nonnegative snap distance ho.');
  add('dto-out',svc,ctl,osrm(292),'Return RouteResponseDto',{routes:body.routes.length},body,'Service saare validated options controller ko deti hai. Backend apni taraf se koi option select nahin karta.');
  add('ok',ctl,client,rc(42),'HTTP 200 · road route options',{routeCount:body.routes.length},{status:200,body},
    'Caller ko options milte hain. Screen par color ya selection badalne se backend response ki tarteeb nahin badalti.',
    {arrival:{routeResult:{status:200},routes:body.routes,waypoints:body.waypoints},preview:`RouteResponseDto · ${body.routes.length} option(s)`});
  return finish();
}

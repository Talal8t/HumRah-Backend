import { packet, site, client } from '../events.js';
export { client };
export const tc=(line,method='GetTile')=>site('Controllers/TilesController.cs',method,line);
export const tiles=(line,method='GetTile')=>site('Services/MapTile/MapTileService.cs',method,line);
export const lc=(line,method='Search')=>site('Controllers/LocationsController.cs',method,line);
export const loc=(line,method='Search')=>site('Services/LocationSearch/LocationService.cs',method,line);
export const rc=line=>site('Controllers/RoutingController.cs','GetRoutes',line);
export const osrm=(line,method='GetRoutesAsync')=>site('Services/Routing/OsrmRoutingService.cs',method,line);
export const startup=line=>site('Program.cs','Program (startup / middleware)',line);
export const router='ASP.NET endpoint routing', auth='JWT middleware', sqlite='SQLite MBTiles', locationsDb='SQLite locations.db';
export const step=(id,from,to,source,operation,input,output,why,extra={})=>
  packet(id,from,to,source,operation,input,output,why,extra.validation??why,{mapping:true,...extra});
export const flow=(id,name,category,steps)=>({id,name,category,mapping:true,initial:{},steps});
export function entry(controller,action,path,source,protectedRoute=false) {
  const request={method:path.startsWith('POST ')?'POST':'GET',path:path.replace(/^(GET|POST) /,'')};
  const steps=[step('request',client,router,startup(642),'Receive HTTP request',request,{controller,action},
    'Endpoint routing HTTP method aur path ko action ki metadata se milati hai.',{preview:path})];
  if(protectedRoute)steps.push(step('auth',router,auth,startup(648),'Authenticate the caller',
    {scheme:'Bearer',credentials:'withheld'},{authenticated:true},
    'JWT authentication aur authorization policy pass honay par request aage jati hai. Asli token istemal nahin hota.'));
  steps.push(step('action',protectedRoute?auth:router,controller,source,'Dispatch '+action,request,{action},
    protectedRoute?'Authorized request model binding ke baad controller ko di jati hai.':'Anonymous route par controller bound values leta hai.'));
  return steps;
}
export function mappingStateAt(scenario,index) {
  const state={};
  for(const s of scenario.steps.slice(0,Math.max(0,index+1)))Object.assign(state,s.arrival);
  return state;
}
export function appendLeg(prefix,steps,phase) {
  return steps.map(s=>({...s,id:`${prefix}.${s.id}`,phase,arrival:{...s.arrival,phase}}));
}

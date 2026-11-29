import { start,end } from './geo.js';
import { flow,step,appendLeg,client,lc,rc } from './flow.js';
import { tileFlow,tileCases,assetFlow,assetCases } from './tiles.js';
import { searchFlow,searchCases,reverseFlow,reverseCases } from './locations.js';
import { caseRequest,routingFlow,routeCases } from './routing.js';
import { planetiler,osrmPrep,indexPrep,startupFlow,osmFlow } from './preparation.js';

export const upgradedTile=tileFlow();
const tileRun=tileFlow('tile-archive',{z:0,x:0,y:0});
const pickup=searchFlow('pickup','Saddar Rawalpindi'), destination=searchFlow('destination','Islamabad');
const direct=routingFlow('connected-route','Route from the two selected places',
  {pickup:start,destination:end,stopovers:[],includeAlternatives:true,includeSteps:true});
function choosePlace(id,p,search) {
  const row=search.steps.at(-1).output.body.find(row=>row.id===p);
  return step('select-'+id,client,client,lc(49),'Select '+id+' from search results',
    {returnedIds:search.steps.at(-1).output.body.map(r=>r.id),choice:p},{selected:row},
    'External API Request Simulator synthetic result ka intikhab karta hai. Search API koi jagah apni taraf se nahin chunti.',
    {phase:'Runtime · location selection',evidence:'ILLUSTRATIVE CALLER SELECTION · SIMULATED',
      arrival:{[id]:{latitude:row.latitude,longitude:row.longitude},phase:'Runtime · location selection'}});
}
const options=direct.steps.at(-1).output.body.routes;
export const connected=flow('map-end-to-end','HumRah — From Raw Map Data to Road Route','Connected mapping',[
  ...appendLeg('osm',osmFlow.steps,'Educational OSM geography'),
  ...appendLeg('basemap',planetiler.steps,'One-time preparation · vector archive'),
  ...appendLeg('mld',osrmPrep.steps,'One-time preparation · road graph'),
  ...appendLeg('fts',indexPrep.steps,'One-time preparation · place index'),
  ...appendLeg('startup',startupFlow.steps,'Application startup'),
  ...appendLeg('tile',tileRun.steps,'Runtime · map tile'),
  ...appendLeg('pickup',pickup.steps,'Runtime · pickup search'),choosePlace('pickup',1,pickup),
  ...appendLeg('destination',destination.steps,'Runtime · destination search'),choosePlace('destination',2,destination),
  ...appendLeg('route',direct.steps,'Runtime · OSRM request'),
  step('select-route',client,client,rc(42),'Select returned route option 0',
    {returnedIndices:options.map(r=>r.routeIndex),choice:0},{selectedRoute:options[0]},
    'Controller pehle hi tamam options de chuka hai. Demo caller pehle returned route ko select karta hai. Doosra HTTP POST ya SQL write nahin hota.',
    {phase:'Caller selection',evidence:'ILLUSTRATIVE CALLER SELECTION · SIMULATED',arrival:{phase:'Caller selection',selectedRoute:0}}),
]);
export const mapScenarios=[connected,osmFlow,planetiler,osrmPrep,indexPrep,startupFlow,
  ...tileCases.slice(1).map(([id])=>tileFlow(id)),...assetCases.map(assetFlow),
  ...searchCases.map(args=>searchFlow(...args)),...reverseCases.map(args=>reverseFlow(...args)),
  ...routeCases.map(x=>routingFlow(x[0],x[1],caseRequest(x),x[3])),
];
export const allMapScenarios=[upgradedTile,...mapScenarios];

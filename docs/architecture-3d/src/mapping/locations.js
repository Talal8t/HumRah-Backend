import { searchPlaces, reversePlace, start, end } from './geo.js';
import { step, flow, entry, client, lc, loc, locationsDb } from './flow.js';
import { site } from '../events.js';
const ctl='LocationsController',svc='LocationService';
export const searchCases=[
  ['search-saddar','Saddar'],['search-rawalpindi','Rawalpindi'],['search-islamabad','Islamabad'],
  ['search-words','Saddar Rawalpindi'],['search-punctuation','Saddar---Rawal'],['search-only-symbols','--'],
  ['search-empty','UnknownFixturePlace'],['search-invalid','x'],['search-unavailable','Saddar',true],
];
export function searchFlow(id,query,unavailable=false) {
  const response=searchPlaces(query,unavailable),ss=entry(ctl,'Search',`/api/locations/search?query=${encodeURIComponent(query??'')}`,lc(28),true);
  const add=(...a)=>ss.push(step(...a));
  add('validate',ctl,ctl,lc(33),'Check the search text',{query},{valid:response.status!==400},
    'Trim karne ke baad kam az kam do characters chahiye. 100-character ki had original input ki length par hai.');
  if(response.status===400)add('bad',ctl,client,lc(37),'HTTP 400 · invalid search',{query},{status:400,body:{message:response.message}},
    'Controller empty, chhota ya bohat lamba input reject karta hai.');
  else{
    add('tokens',ctl,svc,loc(47),'Tokenize trimmed search text',{query:query.trim()},{tokens:response.tokens},
      'Regex Unicode letters, combining marks aur numbers nikalti hai. Punctuation words ko alag karta hai.');
    add('prefix',svc,svc,loc(69),'Build bound FTS5 expression',{tokens:response.tokens},{expression:response.query},
      'Har word quoted prefix banta hai. AND ki wajah se har prefix match hona chahiye. SQL user ki text ko command nahin banata.');
    if(response.tokens.length){
      add('query',svc,locationsDb,loc(77),'Open local FTS index',{file:'data/locations/locations.db',mode:'ReadOnly'},
        unavailable?{exception:'SqliteException'}:{opened:true},'Local SQLite connection khulta hai. Yeh file naqshay ki MBTiles se alag hai.');
      if(!unavailable){
        add('rank',svc,locationsDb,loc(81),'Match prefixes and order by BM25',{query:response.query,limit:20},
          {candidates:response.candidates,orderedIds:response.rows.map(r=>r.id)},
          'FTS5 Name aur Aliases ke index par match karta hai. Locations se rowid join hota hai aur bm25 ka chhota score pehle aata hai. Neeche sirf synthetic corpus hai.',
          {externalRead:{store:'locations.db',table:'LocationSearch + Locations',columns:['rowid','Name','Aliases','Latitude','Longitude']},preview:response.query});
        add('rows',locationsDb,svc,loc(237,'ReadLocation'),'Map ordered candidates to LocationDto',
          {orderedIds:response.rows.map(r=>r.id)},{rows:response.rows},'ReadLocation Id, Name, Category aur coordinates parhta hai. Search response mein DistanceMeters null rehta hai.');
      }
    }
    if(response.status===503)add('error',ctl,client,lc(59),'HTTP 503 · search unavailable',{exception:'SqliteException'},
      {status:503,body:{message:response.message}},'Controller SQLite exception ko log karke search ki availability ka jawab deta hai.');
    else add('ok',ctl,client,lc(49),'HTTP 200 · search results',{count:response.rows.length},{status:200,body:response.rows},
      response.opened?'Matches jitne hon utne hi wapas aate hain. Khaali list bhi 200 hai.':'Sirf punctuation se koi word nahin banta. Database khole baghair khaali list wapas aati hai.',
      {arrival:{lastSearch:{query,matches:response.rows.map(r=>r.id)}}});
  }
  return flow(id,'Search · '+(id==='search-unavailable'?'SQLite unavailable':query||'empty'),'Location search',ss);
}

export const reverseCases=[
  ['reverse-near','Nearest known place',{latitude:start.latitude+.001,longitude:start.longitude+.001}],
  ['reverse-invalid','Invalid coordinates',{latitude:92,longitude:73}],
  ['reverse-missing','Missing latitude',{longitude:73}],
  ['reverse-none','No candidate inside 5 km',{latitude:26,longitude:66}],
  ['reverse-outside','Outside location bounds',{latitude:48,longitude:2}],
  ['reverse-unavailable','Location file unavailable',end,true],
];
export function reverseFlow(id,name,point,unavailable=false) {
  const r=reversePlace(point,unavailable),L=n=>lc(n,'ReverseGeocode'),S=n=>loc(n,'ReverseGeocode');
  const qs=new URLSearchParams(Object.entries(point).filter(([,v])=>v!=null).map(([k,v])=>[k,String(v)]));
  const ss=entry(ctl,'ReverseGeocode','/api/locations/reverse?'+qs,L(69),true),add=(...a)=>ss.push(step(...a));
  add('valid',ctl,point.latitude==null||point.longitude==null?ctl:'DistanceCalculator',L(point.latitude==null||point.longitude==null?75:92),'Validate query coordinates',
    {point},{valid:r.status!==400},'Latitude aur longitude dono chahiye. Finite latitude ±90 aur longitude ±180 ke andar hon.');
  if(r.status===400)add('bad',ctl,client,L(point.latitude==null||point.longitude==null?78:94),'HTTP 400 · invalid input',{point},{status:400,body:{message:r.message}},
    'Controller ghalat ya missing coordinates par lookup shuru nahin karta.');
  else{
    add('area',ctl,svc,S(132),'Check Pakistan search envelope',point,{inside:r.opened!==false},
      'Service 23–38 latitude aur 60–78 longitude ke bahar null deti hai. Yeh rectangular guard hai.');
    if(r.box){
      add('box',svc,svc,S(142),'Build a 5 km bounding box',{point,radiusMeters:5000},r.box,
        'Latitude ka farq 5000/111000 hai. Longitude mein latitude ke cosine se bhi divide hota hai.');
      add('query',svc,locationsDb,S(unavailable?155:160),'Read rectangle candidates',r.box,unavailable?{exception:'SqliteException'}:{rows:r.candidates.map(c=>({id:c.id,latitude:c.latitude,longitude:c.longitude}))},
        'SQLite dono BETWEEN filters se pehle rectangle ki rows nikalti hai. Sirf rectangle mein hona final selection ke liye kaafi nahin.',
        {externalRead:{store:'locations.db',table:'Locations',columns:['Latitude','Longitude','Id','Name','Category']}});
      if(!unavailable&&r.candidates.length)add('distance',svc,'DistanceCalculator',site('BusinessLogic/Geospatial/DistanceCalculator.cs','CalculateMeters',42),
        'Measure each candidate from the point',{point,candidates:r.candidates.map(c=>c.id)},
        {distances:r.candidates.map(c=>({id:c.id,meters:c.distanceMeters})),selected:r.row?.id??null},
        'Haversine 6371000 metre ka Earth radius leta hai. 5000 metre ke andar sab se qareeb naam jeetta hai. Barabar distance par baad mein parhi row aa sakti hai.');
    }
    add('result',ctl,client,L(r.status===503?123:r.status===404?107:114),'HTTP '+r.status+' · reverse lookup',point,
      {status:r.status,body:r.row??{message:r.message}},
      r.row?'Jawab qareeb tareen known place aur distance deta hai. Yeh exact street address ki guarantee nahin.':
      r.status===503?'SQLite ki failure par 503 milta hai.':'Qareeb munasib naam nahin mila, is liye 404 milta hai.',{arrival:{reverse:{point,id:r.row?.id??null,status:r.status}}});
  }
  return flow(id,name,'Reverse geocoding',ss);
}

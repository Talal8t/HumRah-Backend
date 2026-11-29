// All geometry here is hand-authored for teaching. It is independent of Pakistan dataset records.
export const graphNodes=[
  {id:'A',name:'Saddar',x:48,y:165},{id:'B',name:'Market',x:161,y:181},
  {id:'C',name:'Ring junction',x:118,y:65},{id:'D',name:'Civic centre',x:278,y:82},
  {id:'E',name:'Islamabad',x:363,y:141},{id:'F',name:'Depot',x:285,y:208},
];
export const roads=[
  {a:'A',b:'B',km:2,min:8,both:true,name:'Market road'},
  {a:'B',b:'E',km:2,min:8,both:true,name:'Old town road'},
  {a:'A',b:'C',km:3,min:3,both:true,name:'Ring approach'},
  {a:'C',b:'D',km:3,min:3,both:false,name:'One-way bypass'},
  {a:'D',b:'E',km:2,min:2,both:true,name:'Express link'},
  {a:'B',b:'F',km:1,min:2,both:true,name:'Depot street'},
  {a:'F',b:'E',km:.5,min:1,both:true,restricted:true,name:'Private gate'},
];
export function graphPaths(origin,destination) {
  const found=[];
  function visit(here,path,km,min) {
    if(here===destination){found.push({path,km,min});return;}
    for(const r of roads) {
      if(r.restricted)continue;
      const next=here===r.a?r.b:r.both&&here===r.b?r.a:null;
      if(next&&!path.includes(next))visit(next,[...path,next],km+r.km,min+r.min);
    }
  }
  visit(origin,[origin],0,0);
  return {shortest:found.slice().sort((a,b)=>a.km-b.km||a.min-b.min)[0],fastest:found.slice().sort((a,b)=>a.min-b.min||a.km-b.km)[0],paths:found};
}
export const osmNodes=[
  {id:11,x:54,y:169,lat:33.6000,lon:73.0480},{id:12,x:141,y:120,lat:33.6020,lon:73.0500},
  {id:13,x:249,y:151,lat:33.6010,lon:73.0530},{id:14,x:349,y:77,lat:33.6040,lon:73.0560},
  {id:15,x:154,y:49,lat:33.6050,lon:73.0505},
];
export const osmFeatures = [
  {id:'nodes',name:'Nodes',record:'Node 11',data:{id:11,lat:33.6000,lon:73.0480},why:'Node aik geographic point hai. Sirf coordinates ki apni koi road direction nahin hoti.'},
  {id:'way',name:'Road way',record:'Way 40',data:{id:40,nodes:[11,12,13,14],tags:{highway:'secondary',name:'Demo Bazaar Road',oneway:'yes'}},why:'Ordered nodes ko milane se way 40 banta hai. Tags road ka naam, class aur direction batate hain.'},
  {id:'relation',name:'Restriction',record:'Relation 70',data:{type:'restriction',restriction:'no_left_turn',members:[['way',40,'from'],['node',12,'via'],['way',41,'to']]},why:'Relation from-way, via-node aur to-way ko jorti hai. Is misaal mein junction par left turn mana hai.'},
  {id:'building',name:'Building',record:'Closed way 55',data:{nodes:[51,52,53,54,51],tags:{building:'yes',name:'Demo library'}},why:'Band way polygon banata hai. Style building ko footprint ki shakal mein draw karti hai.'},
  {id:'place',name:'Place',record:'Node 15',data:{id:15,tags:{place:'neighbourhood',name:'Demo Basti'}},why:'Named node jagah ka label de sakta hai. Location index bhi named objects se coordinates nikalta hai.'},
  {id:'water',name:'Water',record:'Closed way 62',data:{nodes:[61,62,63,64,61],tags:{natural:'water'}},why:'Natural water polygon map mein nazar aata hai. Isay car profile driveable road nahin banata.'},
];
export const graphParts={
  cells:'MLD cell and boundary data',cell_metrics:'Customized cell metrics',partition:'MLD partition membership',mldgr:'Multi-level routing graph',
  cnbg:'Compressed node-based graph',cnbg_to_ebg:'Node-to-edge graph mapping',ebg:'Edge-based graph',ebg_nodes:'Edge-based nodes',
  edges:'Edge metadata',enw:'Edge node weights',fileIndex:'On-disk spatial index',ramIndex:'Spatial index for memory',
  geometry:'Packed road geometry',names:'Road names',properties:'Dataset properties',timestamp:'Dataset time metadata',
  restrictions:'Turn restriction data',turn_duration_penalties:'Turn duration penalties',turn_weight_penalties:'Turn weight penalties',
  turn_penalties_index:'Turn penalty lookup',datasource_names:'Names of data sources',maneuver_overrides:'Maneuver overrides',
  nbg_nodes:'Node-based graph nodes',icd:'Intersection classification data',tld:'Turn-lane data',tls:'Turn-lane strings',
};
export function resourceInfo(p) {
  const result=(format,purpose,generated,consumer,stage,roman)=>({format,purpose,generated,consumer,stage,roman});
  if(p.endsWith('.pbf.md5'))return result('MD5 sidecar','Integrity checksum','Stored beside the downloaded extract','Preparation operator','Preparation','File ka fingerprint download ki checking mein madad karta hai.');
  if(p.endsWith('.osm.pbf'))return result('OSM PBF','Raw Pakistan geography',p.includes('/osrm/')?'Preparation copy of the Pakistan extract':'Supplied regional OSM extract',p.includes('/osrm/')?'osrm-extract':'Planetiler, LocationIndexBuilder and the routing preparation copy','Preparation','Is file mein nodes, ways aur relations hain. Is se teen alag outputs tayyar hote hain.');
  if(p.endsWith('.mbtiles'))return result('SQLite / MBTiles','Display map archive','Planetiler 0.10.2 build','MapTileService.GetTile','Runtime','Tile coordinates se compressed vector bytes parhi jati hain.');
  if(p.endsWith('locations.db'))return result('SQLite / FTS5','Named-place search and proximity','Two-pass LocationIndexBuilder','LocationService.Search and ReverseGeocode','Runtime','Naam aur qareebi jagah ki queries yahan chalti hain.');
  if(p.includes('.osrm.')){
    const ext=p.split('.').at(-1);
    return result('OSRM binary',graphParts[ext]??'Prepared graph artifact',
      ['partition','cells'].includes(ext)?'MLD partition stage':['mldgr','cell_metrics'].includes(ext)?'MLD customization stage':'OSRM preparation chain; per-file generation logs unavailable',
      'OSRM preprocessing or the routed dataset loader','Prepared graph set','Yeh routing graph ka hissa hai. Backend HTTP se osrm-routed ko bulata hai, in files ko seedha nahin parhta.');
  }
  if(p.endsWith('.zip'))return result('ZIP archive',p.includes('water-')?'Water polygons':p.includes('natural_earth')?'Natural Earth vector features':'Lake centerlines','Auxiliary source download stage','Planetiler basemap profile','Preparation','Ye zaroori basemap sources pehle local folder mein rakhay gaye.');
  if(p.endsWith('.tsv.gz'))return result('Gzip TSV','Tile weights','Local preparation resource; original retrieval record unconfirmed','Planetiler preparation tooling','Preparation','Tile weights build ki madad ke liye hain. API in se tile serve nahin karti.');
  return result(p.endsWith('.cs')?'C#':'MSBuild project','Offline location index builder','Local utility source','dotnet build / dotnet run','Preparation','Yeh tool PBF ko parh kar SQLite index tayyar karta hai, API startup par nahin chalta.');
}

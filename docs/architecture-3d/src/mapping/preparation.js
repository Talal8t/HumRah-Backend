import { evidence } from './geo.js';
import { flow, step, startup, sqlite, locationsDb } from './flow.js';
import { osmFeatures } from './education.js';

const dataFile='docs/architecture-3d/src/mapping/evidence.json';
const proof=(method,line)=>({method,source:`${dataFile}:${line}`});
const external=(method,line)=>({...proof(method,195),originalSource:`D:/HumRah.Infrastructure/tools/LocationIndexBuilder/Program.cs:${line}`});
const flags={
  '--mount':'Host folder container ke andar /input ya /data ban jata hai. readonly source ko likhne se rokta hai.',
  '--network none':'Build ke waqt container ka network band tha. Pehle se maujood auxiliary files parhi gayin.',
  '--download':'Profile ko us ke auxiliary sources hasil karne ki ijazat deta hai.',
  '--only-download':'Sources tayyar karke process rukta hai. Is command se final archive render nahin hua.',
  '--osm-path':'Mounted Pakistan PBF input select karta hai.','--output':'Final MBTiles ka container path.',
  '--minzoom':'Sab se pehla zoom 0 hai.','--maxzoom':'Sab se aakhri zoom 14 hai.',
  '--threads':'Build mein chaar worker threads select huay.','--storage':'mmap build storage select hua.',
  '--rm':'Process khatam honay par temporary container hata diya jata hai. Bind-mounted output host par rehta hai.',
  '--download-dir':'Pehle download huay sources ka local folder.','--tmpdir':'Processing ki temporary disk jagah.',
  '--fetch-wikidata=false':'Build par Wikidata fetching band thi.',
};
export { flags };
const raw='data/osm/pakistan-261124.osm.pbf', graph='data/osrm/pakistan-261124';
const hist=(id,a,b,where,op,input,output,why,extra={})=>step(id,a,b,where,op,input,output,why,
  {evidence:'LOCAL COMMAND / ARTIFACT EVIDENCE · SIMULATED',...extra});
const teach=(id,a,b,where,op,input,output,why,extra={})=>step(id,a,b,where,op,input,output,why,
  {evidence:'ILLUSTRATIVE PROCESSING · SIMULATED',...extra});

export const planetiler=flow('prepare-planetiler','Build the vector basemap','Preparation',[
  hist('input','OSM PBF','Planetiler',proof('Planetiler Docker image',171),'Mount the Pakistan extract',{source:raw},{input:'/input/pakistan-261124.osm.pbf',image:evidence.planetilerImage},
    'D:\\HumRah.Infrastructure ka OSM folder container mein read-only mount hua.'),
  hist('download','Planetiler','Auxiliary sources',proof('docker run · download only',171),'Prepare auxiliary geographic sources',{command:evidence.commands.planetilerDownload},
    {files:['lake_centerline.shp.zip','natural_earth_vector.sqlite.zip','water-polygons-split-3857.zip']},
    'Pehle download-only run mein profile ki alag files tayyar hui. Yeh pehli preparation networking use kar sakti thi.'),
  hist('offline','Auxiliary sources','Planetiler',proof('docker run · offline build',172),'Start the isolated build',
    {command:evidence.commands.planetilerBuild},{minzoom:0,maxzoom:14,threads:4,storage:'mmap',network:'none'},
    'Doosre run mein network band tha. Input aur auxiliary files local mounts se milti hain.'),
  teach('parse','OSM PBF','Planetiler',proof('OSM parse · explanatory',172),'Decode OSM objects',{format:'OSM PBF'},{features:['nodes','ways','relations']},
    'Is qadam ki animation processing ka khaka hai. Har feature ka per-record build log maujood nahin.'),
  teach('layers','Planetiler','Vector features',proof('OpenMapTiles layers',246),'Classify map features',{tags:['highway','building','natural']},{layers:['transportation','building','water']},
    'Geographic objects apni geometry aur tags ke saath munasib source layers mein jate hain.'),
  teach('tiles','Vector features','Planetiler',proof('MVT encoding · explanatory',236),'Clip features to zoom tiles',{zooms:[0,14]},{format:'MVT',attributes:true},
    'Har zoom aur tile boundary par muntakhib features vector geometry aur attributes ki shakal mein encode hotay hain.'),
  teach('compress','Planetiler',sqlite,proof('MBTiles compression metadata',236),'Compress vector tile payloads',{format:'pbf'},{compression:'gzip'},
    'Archive metadata aur sampled bytes gzip ki tasdeeq kartay hain. Processing ki yeh tarteeb taleemi hai.'),
  hist('archive',sqlite,'Local map files',proof('MBTiles output',208),'Store the prepared archive',{path:'/data/pakistan.mbtiles'},
    {file:'data/tiles/pakistan.mbtiles',bytes:331714560,zoomRange:[0,14]},
    'Bind mount ki wajah se 331,714,560 bytes ka archive host par hai. Run duration ka timed log verify nahin hua.',{arrival:{mbtiles:'data/tiles/pakistan.mbtiles'}}),
]);
export const osrmPrep=flow('prepare-osrm','Prepare the MLD road graph','Preparation',[
  hist('copy','OSM PBF','OSRM extract',proof('osrm-extract',173),'Mount the routing input',{source:raw},{input:graph+'.osm.pbf',profile:'/opt/car.lua'},
    'Routing ki copy osrm data folder mein hai. Historical extract command ne car.lua select ki.'),
  hist('extract','OSRM extract','Driving graph',proof('osrm-extract',173),'Extract the directed road graph',{command:evidence.commands.osrmExtract},
    {data:'directed car graph',profile:'car.lua'},'Car profile driveable roads aur direction ka faisla karti hai. Map ki har line car edge nahin banti.'),
  hist('partition','Driving graph','OSRM partition',proof('osrm-partition',174),'Partition graph cells',{command:evidence.commands.osrmPartition},
    {files:['.osrm.partition','.osrm.cells']},'MLD graph ko cells ki satahon mein baantta hai taa-ke har query mein poora graph na chhan-na paray.'),
  hist('customize','OSRM partition','OSRM customize',proof('osrm-customize',175),'Prepare weighted cell metrics',{command:evidence.commands.osrmCustomize},
    {files:['.osrm.cell_metrics','.osrm.mldgr']},'Customize tayari mein routing weights aur cell data runtime ke liye tayyar karti hai.'),
  hist('mount','OSRM customize','humrah-osrm',proof('docker run · osrm-routed',176),'Mount the prepared graph read-only',{command:evidence.commands.osrmRouted},
    {mount:evidence.osrmContainer.mount,algorithm:'mld'},'Server ka mount read-only hai. API ke route request par extract ya partition dobara nahin chaltay.'),
  hist('listen','humrah-osrm','HttpClient',proof('osrm-routed --algorithm mld',180),'Expose local driving routes',{port:'127.0.0.1:5000'},
    {baseUrl:'http://127.0.0.1:5000/',threads:4},'Docker inspect ne MLD, chaar threads, local port aur read-only mount confirm kiya.',
    {arrival:{routingGraph:'MLD · car',graphHost:'127.0.0.1:5000'}}),
]);
export const indexPrep=flow('prepare-locations','Build the offline place index','Preparation',[
  hist('input','OSM PBF','LocationIndexBuilder',external('top-level builder',17),'Check input and output paths',{input:raw,command:evidence.builder.command},{temporary:'locations.db.building'},
    'Tool maujooda final ya temporary database ko overwrite nahin karta. Yeh tayyari API startup se alag hai.'),
  hist('pass1','LocationIndexBuilder','OSM PBF',external('PBFOsmStreamSource · first pass',153),'Read named nodes and ways',
    {namePriority:['name:en','name']},{aliases:['name','name:en','name:ur','alt_name']},
    'Naam ke baghair object skip hota hai. Named node ka actual coordinate aur tag se bani category li jati hai.'),
  hist('ways','OSM PBF','LocationIndexBuilder',external('first pass · named ways',208),'Collect middle node IDs',
    {nodes:[11,12,13,14]},{middleNodeId:13},'Way ke ordered list ka beech wala node chuna jata hai. Yeh geometric centroid nahin hai.'),
  hist('pass2','LocationIndexBuilder',locationsDb,external('SaveLocation / second pass',270),'Resolve and save named-way points',
    {pass:2},{table:'Locations',fields:['Name','Aliases','Category','Latitude','Longitude']},
    'Doosri PBF pass se required node coordinates milte hain. Unknown points skip hotay hain. Parameterized inserts temporary file mein jate hain.'),
  hist('index','LocationIndexBuilder',locationsDb,external('FTS5 and coordinate index',288),'Build search and coordinate indexes',
    {source:'Locations'},{search:'FTS5 unicode61(Name, Aliases)',spatial:'IX_Locations_Coordinates',rowid:'Locations.Id'},
    'SQL table ke naam aur aliases FTS index mein jate hain. Coordinates ke liye alag index hai.'),
  hist('finish',locationsDb,'Local map files',external('quick_check / File.Move',334),'Check integrity and publish locations.db',
    {requires:'PRAGMA quick_check = ok'},{file:'data/locations/locations.db',observedRows:evidence.locations.count},
    'Builder successful check ke baad .building file ka naam badalta hai. Read-only snapshot mein 221,532 records mile.',
    {arrival:{placeIndex:'data/locations/locations.db'}}),
]);
export const startupFlow=flow('map-startup','Connect mapping dependencies at startup','Preparation',[
  step('guards','Program.cs','Service registration',startup(56),'Apply configured startup guards',{environment:'depends on launch profile'},{scope:'Testing and approved-main guards'},
    'Testing isolation aur approved-main schema guards apni sharaait ke mutabiq chalte hain. Ye guards map data nahin banate.'),
  step('tile-di','Program.cs','MapTileService',startup(312),'Register tile service',{type:'IMapTileService'},{lifetime:'singleton',path:'data/tiles/pakistan.mbtiles'},
    'DI registration file ko khol kar verify nahin karti. Service resolve honay par path aur zoom configuration parhti hai.'),
  step('osrm-di','Program.cs','HttpClient',startup(328),'Configure the typed routing client',{interface:'IRoutingService',implementation:'OsrmRoutingService'},
    {baseAddress:'http://127.0.0.1:5000/',timeoutSeconds:20},'BaseUrl configuration se lazmi milta hai. Timeout is setup mein 20 seconds hai.'),
  step('loc-di','Program.cs','LocationService',startup(337),'Register local location search',{type:'ILocationService'},{lifetime:'singleton',path:'data/locations/locations.db'},
    'Service read-only SQLite connection string banati hai. Actual connection search ya reverse call par khulta hai.'),
  step('pipeline','Program.cs','Static file middleware',startup(618),'Wire static and API middleware',{pbf:'application/x-protobuf'},{order:['static files','conditional HTTPS','exception handler','routing','authentication','rate limiting','authorization','controllers']},
    'Static maps wwwroot se aate hain. Controllers ke liye baad mein JWT aur authorization policy lagti hai.',{arrival:{startup:'configured'}}),
]);
const eduSource={method:'osmFeatures · educational example',source:'docs/architecture-3d/src/mapping/education.js:34'};
export const osmFlow=flow('osm-shape','Assemble an OSM road way','OSM geography',[
  ...[11,12,13,14].map((n,i)=>teach('node-'+n,'OSM node','OSM way',eduSource,'Attach node '+n,
    {nodeId:n,sequence:i+1},{wayId:40,nodeReferences:[11,12,13,14].slice(0,i+1)},
    'Way ordered node IDs ko jorta hai. Naqshay mein har qadam par agla node aur road ka naya hissa dekhein.',
    {arrival:{osmNodes:i+1},preview:'Way 40 · node '+n})),
  teach('tag','OSM way','Vector features',eduSource,'Apply road attributes',{way:40},osmFeatures[1].data.tags,
    'highway, name aur oneway tags display aur routing ke liye alag maani rakhte hain.',{arrival:{osmNodes:4,osmFeature:'way'}}),
  teach('relation','OSM way','Driving graph',eduSource,'Read a turn restriction',osmFeatures[2].data,{decision:'turn forbidden'},
    'Relation junction par turn ki ijazat badalti hai. Yeh synthetic example Pakistan extract ki asli row nahin.',{arrival:{osmFeature:'relation'}}),
]);

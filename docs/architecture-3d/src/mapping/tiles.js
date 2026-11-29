import { evidence, archiveTile, validTile, tmsY, binary, isGzip } from './geo.js';
import { client, entry, flow, step, tc, tiles, startup, sqlite } from './flow.js';
import { site } from '../events.js';

const ctl='TilesController',svc='MapTileService',fileMiddleware='Static file middleware';
export const tileCases=[
  ['tile','Offline vector tile · gzip'],['tile-plain','Uncompressed vector tile'],
  ['tile-archive','Read a sampled archive tile'],['tile-zoom','Invalid tile zoom'],
  ['tile-bounds','Invalid tile X/Y'],['tile-missing','Valid coordinates with no tile'],
  ['tile-unavailable','MBTiles file unavailable'],
];
export const gzipTile=binary(42,'1f8b080000000000000a9312','MVT / gzip','Synthetic fixture');
export const plainTile=binary(22,'1a140a0464656d6f12071801','MVT','Synthetic fixture');
export function tileFlow(id='tile',override) {
  const p=override??(id==='tile-zoom'?{z:15,x:0,y:0}:id==='tile-bounds'?{z:1,x:2,y:-1}:
    id==='tile-missing'?{z:1,x:0,y:0}:id==='tile-archive'?{z:0,x:0,y:0}:{z:3,x:5,y:2});
  const {z,x,y}=p,xyz={zoom:z,x,y},url=`/api/tiles/${z}/${x}/${y}.pbf`;
  const ss=entry(ctl,'GetTile',url,tc(19));
  const add=(...args)=>ss.push(step(...args));
  const done=()=>flow(id,tileCases.find(c=>c[0]===id)?.[1]??'Selected archive tile','Vector tiles',ss);
  add('bounds',ctl,svc,tc(23),'Validate zoom and XYZ',xyz,{valid:validTile(z,x,y)},
    'Zoom configured 0–14 ho aur dono indices 0 se 2^zoom − 1 tak hon.',{invokes:'MapTileService.IsValidTile',preview:`XYZ ${z}/${x}/${y}`});
  if(!validTile(z,x,y)){
    add('bad',ctl,client,tc(25),'HTTP 400 · invalid tile',xyz,{status:400,body:{message:'Invalid tile coordinates.'}},
      'Ghalat zoom ya axis par controller database kholne se pehle rukta hai.');return done();
  }
  const where={zoom_level:z,tile_column:x,tile_row:tmsY(z,y)};
  add('service',ctl,svc,tc(33),'Request vector tile',xyz,{method:'GetTile'},
    'Controller valid coordinates MapTileService ko deta hai. GetTile apni boundary bhi dobara check karta hai.');
  add('tms',svc,svc,tiles(66),'Flip XYZ Y to TMS',xyz,where,
    `X wohi rehta hai. TMS row = (${2**z} − 1) − ${y} = ${where.tile_row}.`,{arrival:{tile:xyz,tmsRow:where.tile_row}});
  add('open',svc,sqlite,tiles(73),'Open MBTiles read-only',{file:'data/tiles/pakistan.mbtiles',mode:'ReadOnly'},
    id==='tile-unavailable'?{exception:'SqliteException'}:{opened:true},
    'Har GetTile call configured file ke liye SQLite connection banata aur kholta hai.');
  if(id==='tile-unavailable'){
    add('exception',svc,'GlobalExceptionHandler',site('Middleware/GlobalExceptionHandler.cs','TryHandleAsync',37),
      'Handle SQLite open failure',{exception:'SqliteException'},{status:500},
      'Missing file aur missing tile ke raste alag hain. GetTile mein file error ka local catch nahin hai.');
    add('error','GlobalExceptionHandler',client,site('Middleware/GlobalExceptionHandler.cs','TryHandleAsync',40),'HTTP 500 · infrastructure error',
      {status:500},{status:500,body:{message:'An unexpected server error occurred.',traceId:'demo-trace'}},
      'Global handler generic message aur trace ID bhejta hai.');return done();
  }
  const sample=archiveTile(z,x,y),isArchive=id==='tile-archive'||id==='tile-picked';
  if(isArchive&&sample.status==='unsampled')throw Error('This coordinate has no offline evidence');
  const blob=id==='tile-missing'||(isArchive&&sample.status==='absent')?null:isArchive?
    binary(sample.row.bytes,sample.row.prefix,'MVT / gzip','Read-only MBTiles sample'):id==='tile-plain'?plainTile:gzipTile;
  add('read',svc,sqlite,tiles(79),'Select tile_data from tiles',where,{record:blob?'found':'no row'},
    'Parameterized SELECT zoom_level, tile_column aur tile_row ke zariye tiles view ki aik row dhoondta hai.',
    {externalRead:{store:'MBTiles',table:'tiles',columns:['zoom_level','tile_column','tile_row','tile_data']},preview:`SELECT · ${z}/${x}/${where.tile_row}`});
  add('bytes',sqlite,svc,tiles(93),'Return SQLite scalar',where,blob??{value:null},
    blob?'SQLite binary blob deta hai. Inspector mein byte count aur pehle chand bytes hain.':'Query ko koi row nahin mili aur scalar null hai.');
  add('found',svc,ctl,tc(36),'Check returned bytes',blob??{value:null},{found:Boolean(blob)},
    'Controller pehle null dekhta hai. Missing record par seedha NotFound hota hai.');
  if(!blob){
    add('missing',ctl,client,tc(38),'HTTP 404 · tile absent',{tile:xyz},{status:404,action:'NotFound()'},
      'Is coordinate par SQLite khula tha magar map tile nahin mili.');return done();
  }
  const compressed=isGzip(blob),headers={'Content-Type':'application/vnd.mapbox-vector-tile'};
  if(compressed)headers['Content-Encoding']='gzip';
  add('encoding',ctl,ctl,tc(42),'Inspect the first two bytes',blob,{gzip:compressed},
    'Length kam az kam 2 ho aur prefix 1F 8B mile to gzip header lagta hai. Bytes ko dobara compress nahin kiya jata.');
  if(compressed)add('header',ctl,ctl,tc(43),'Set Content-Encoding',{prefix:'1F 8B'},{'Content-Encoding':'gzip'},'Controller gzip ka response header lagata hai.');
  add('ok',ctl,client,tc(46),'HTTP 200 · vector tile',{contentType:headers['Content-Type'],...(compressed?{contentEncoding:'gzip'}:{})},
    {status:200,headers,body:blob},'File result tile bytes bhejta hai. Map renderer geometry aur attributes ko style se draw karta hai.',
    {arrival:{tileResponse:{status:200,bytes:blob.bytes,encoding:compressed?'gzip':'identity'}},preview:`${blob.bytes} bytes · ${compressed?'gzip':'MVT'}`});
  return done();
}
export const assetCases=[
  ['map-style','Map style','/maps/styles/humrah-light.json','application/json'],
  ['map-glyph','Local font glyph','/maps/fonts/Open Sans Regular/0-255.pbf','application/x-protobuf'],
  ['map-sprite-index','Sprite index','/maps/sprites/sprite.json','application/json'],
  ['map-sprite','Sprite image','/maps/sprites/sprite.png','image/png'],
  ['map-sprite-missing','Missing static asset','/maps/sprites/missing.png',null],
];
export function assetFlow([id,name,path,mime]){
  const ss=[],add=(...a)=>ss.push(step(...a)),asset=evidence.assets[path],url=encodeURI(path);
  const viewer=site('wwwroot/maps/index.html','transformRequest',65);
  add('url','Local map viewer',client,viewer,'Resolve a same-origin asset',{relative:url,origin:'https://humrah.example'},{path:url},
    'Viewer root-relative URL ko usi origin par resolve karta hai. Doosre device par localhost us device ko refer karta hai.',{preview:url});
  add('static',client,fileMiddleware,startup(618),'Enter static file middleware',{method:'GET',path:url},{physicalPath:'wwwroot'+path},
    'Static middleware routing aur JWT se pehle wwwroot mein asset dhoondta hai. Is file ka MVC action nahin hai.');
  add('file',fileMiddleware,'wwwroot/maps',startup(620),'Look up local asset',{path},{exists:Boolean(asset),bytes:asset?.bytes??0},
    'File extension ke provider mein .pbf application/x-protobuf hai. Sprite PNG aur JSON standard static types hain.');
  if(!asset){
    add('fallthrough',fileMiddleware,'ASP.NET endpoint routing',startup(642),'Continue after missing file',{path},{endpoint:null},'Static middleware file na milne par pipeline ko aage deta hai.');
    add('missing','ASP.NET endpoint routing',client,startup(652),'HTTP 404 · no matching endpoint',{path},{status:404},
      'API tak theek transport par koi endpoint is missing asset ka path match nahin karta.');
  }else{
    const body=mime==='application/json'?(id==='map-style'?{version:8,sources:{humrah:evidence.style.source},glyphs:evidence.style.glyphs,sprite:evidence.style.sprite,layers:evidence.style.layers.length}:{entries:'sprite names, x, y, width, height, pixelRatio'}):
      binary(asset.bytes,asset.prefix,mime,'Verified local static file');
    add('serve',fileMiddleware,client,startup(618),'HTTP 200 · '+name,{path:url},{status:200,headers:{'Content-Type':mime},body},
      'Static response isi origin se aata hai. Is pipeline mein glyph ya sprite par dynamic tile wala gzip header nahin lagaya jata.',
      {preview:`${mime} · ${asset.bytes} bytes`});
  }
  return flow(id,name,'Map assets',ss);
}

import { esc } from '../inspectors.js';
import { evidence, places, start, archiveTile, validTile, tmsY, tileBounds, searchPlaces, reversePlace, routeUrl, routeFixture, mapRoute, hexBytes } from './geo.js';
import { resourceInfo, graphNodes, roads, graphPaths, osmFeatures } from './education.js';
import { connected, allMapScenarios } from './scenarios.js';
import { tileFlow } from './tiles.js';
import { searchFlow, reverseFlow } from './locations.js';
import { caseRequest, routeCases, routingFlow } from './routing.js';
import { flags } from './preparation.js';
import { osmDiagram, tileDiagram, roadDiagram, nearbyDiagram, routeDiagram } from './diagrams.js';

export const tabs=[['resources','Infrastructure'],['osm','OSM objects'],['tiles','Vector tiles & SQLite'],
  ['graph','Directed roads'],['routes','OSRM queries'],['places','Place lookup']];
const code=o=>`<pre>${esc(typeof o==='string'?o:JSON.stringify(o,null,2))}</pre>`;
const d=(k,v)=>`<dt>${esc(k)}</dt><dd>${esc(v)}</dd>`;
const option=(value,text,selected)=>`<option value="${esc(value)}"${value===selected?' selected':''}>${esc(text)}</option>`;
const run=(id,label='Follow the packets')=>`<button class="map-run" data-map-run="${esc(id)}">${esc(label)} →</button>`;
const control=(label,id,body)=>`<label>${esc(label)}<select id="${id}">${body}</select></label>`;
const number=(label,id,value,min,max,step='1')=>`<label>${label}<input id="${id}" type="number" step="${step}" min="${min}" max="${max}" value="${esc(Number.isNaN(value)?'':value)}"></label>`;
const details=(label,body,open=false)=>`<details ${open?'open':''}><summary>${esc(label)}</summary>${body}</details>`;
const scenarioLinks=(category)=>allMapScenarios.filter(s=>s.category===category).map(s=>run(s.id,s.name)).join(' ');
const fieldTable=(head,rows)=>`<table class="map-table"><thead><tr>${head.map(s=>`<th>${esc(s)}</th>`).join('')}</tr></thead><tbody>${rows.map(row=>`<tr>${row.map(v=>`<td>${esc(v)}</td>`).join('')}</tr>`).join('')}</tbody></table>`;
const grouped=new Map(evidence.files.map(r=>[r.path,r]));
function resourceTree(chosen) {
  function folder(prefix) {
    const names=evidence.folders.filter(p=>p.startsWith(prefix)&&!p.slice(prefix.length).includes('/'));
    const children=evidence.files.filter(f=>f.path.startsWith(prefix)&&!f.path.slice(prefix.length).includes('/'));
    return names.map(name=>`<details ${chosen.startsWith(name+'/')?'open':''}><summary>${esc(name.slice(prefix.length))}/</summary><div>${folder(name+'/')||'<small>Empty directory</small>'}</div></details>`).join('')+
      children.map(f=>`<button data-resource="${esc(f.path)}" ${f.path===chosen?'aria-current="true"':''}>${esc(f.path.slice(prefix.length))}</button>`).join('');
  }
  return folder('');
}
export function createWorkbench(root,side,launch) {
  let tab='resources',selected='data/tiles/pakistan.mbtiles',feature='way',z=2,x=2,y=1,origin='A',dest='E';
  let variant='route-alternatives',req=caseRequest(routeCases.find(c=>c[0]===variant)),selectedRoute=0;
  let query='Saddar Rawalpindi',point={latitude:start.latitude+.001,longitude:start.longitude+.001},dependency=false,placeKind='search';
  let custom=null;
  function resourceView(){
    const f=grouped.get(selected),info=resourceInfo(selected);
    return `<p class="map-lead">One Pakistan extract supplies three separate runtime resources.</p>
      <div class="store-grid">${[['SQL Server','Application records · 34 tables'],['pakistan.mbtiles','SQLite · display geometry'],['locations.db','SQLite · place names & coordinates'],['OSRM graph','Binary files · driving routes']].map(([n,v])=>`<div><strong>${n}</strong><small>${v}</small></div>`).join('')}</div>
      <div class="resource-split"><section><h3>D:\\HumRah.Infrastructure</h3><div class="resource-tree">${resourceTree(selected)}</div></section>
      <section id="resource-details"><small>${esc(info.stage)}</small><h3>${esc(selected.split('/').at(-1))}</h3><dl>${d('Path',selected)}${d('Format',info.format)}${d('Size',f.bytes.toLocaleString('en-US')+' bytes')}${d('Purpose',info.purpose)}${d('Generation evidence',info.generated)}${d('Consumer',info.consumer)}</dl><p>${esc(info.roman)}</p></section></div>
      <p><b>Backend Infrastructure/</b> contains C# startup guards and transaction coordination. The external folder contains datasets, graphs and the separate index builder. The tree shows map resources and the builder. Build intermediates and unrelated files are omitted.</p>
      ${run(connected.id,'Play the connected journey')} ${run('map-startup','Application startup')}
      ${details('Historical preparation commands',Object.entries(evidence.commands).map(([k,v])=>`<h4>${esc(k)}</h4>${code(v)}`).join('')+
        code({planetilerImage:evidence.planetilerImage,osrmImage:evidence.osrmContainer.image,locationBuilder:evidence.builder.command})+
        '<p>Historical shell commands and artifact metadata were checked. The reported approximately 35-minute build has no independently verified elapsed-time log here.</p>')}
      ${details('Planetiler arguments',`<dl>${Object.entries(flags).map(([k,v])=>d(k,v)).join('')}</dl>`)}
      ${details('Verified Docker runtime',code(evidence.osrmContainer))}`;
  }
  function osmView(){
    const f=osmFeatures.find(q=>q.id===feature);
    return `<p class="map-lead">Inspect a small synthetic neighbourhood. Each object has a different role.</p>
      <div class="map-tabs">${osmFeatures.map(o=>`<button data-osm="${o.id}" aria-pressed="${feature===o.id}">${o.name}</button>`).join('')}</div>
      ${osmDiagram(feature,feature==='nodes'?0:4)}<div class="map-caption"><b>${esc(f.record)}</b> · ${esc(f.why)}</div>${code(f.data)}
      ${run('osm-shape','Animate nodes into a way')} ${run('prepare-planetiler','Follow display tiles')} ${run('prepare-osrm','Follow driving graph')} ${run('prepare-locations','Follow place names')}`;
  }
  function tileView(){
    const ok=validTile(z,x,y),q=archiveTile(z,x,y),row=q.row;
    if(ok&&q.status!=='unsampled')custom=tileFlow('tile-picked',{z,x,y});else custom=null;
    return `<p class="map-lead">Select an XYZ tile to find its geographic extent and the SQLite row used by HumRah.</p>
      <form novalidate data-form="tiles" class="map-controls">${number('Zoom','map-z',z,0,14)}${number('X','map-x',x,0,16383)}${number('XYZ Y','map-y',y,0,16383)}<button>Inspect tile</button></form>
      <div class="map-tabs">${[0,1,2].map(n=>`<button data-zoom="${n}">z${n} · ${4**n} ${n?'tiles':'tile'}</button>`).join('')}</div>
      ${tileDiagram(z,x,y)}<div id="tile-readout">${ok?`<strong>${(4**z).toLocaleString('en-US')} world tiles</strong> · ${2**z} × ${2**z}.
      TMS Y = (${2**z} − 1) − ${y} = <strong>${tmsY(z,y)}</strong>. ${z>2?'A local grid window is shown.':''}`:'Outside the configured tile bounds. The API returns 400.'}</div>
      ${ok?`<dl>${d('Selected boundary',Object.entries(tileBounds(z,x,y)).map(([k,v])=>k+' '+v.toFixed(3)+'°').join(' · '))}${d('Archive lookup',q.status==='found'?'Sampled record found':q.status==='absent'?'Verified absent at this zoom':'Outside the packaged sample set. Archive result unknown.')}</dl>`:''}
      ${row?`<p class="hex"><b>${row.bytes.toLocaleString('en-US')} bytes</b> · ${hexBytes(row.prefix)} …</p>`:''}
      ${custom?run('custom','Play this archive lookup'):''} ${control('Verified archive sample','map-sample',option('','Choose a sampled row','')+evidence.mbtiles.samples.map((r,i)=>option(String(i),`z${r.z} / ${r.x} / ${tmsY(r.z,r.tmsY)}`,'')).join(''))}
      ${details('Actual MBTiles schema and query',code(evidence.mbtiles.schema.map(s=>s.sql).join('\n\n'))+code('SELECT tile_data FROM tiles WHERE zoom_level=@zoom AND tile_column=@x AND tile_row=@y;')+
        '<p>tiles view, tiles_shallow ke coordinate key ko tiles_data ke binary blob se jorta hai. metadata archive ki zoom range aur compression batata hai.</p>')}
      ${details('Vector layers, local style, glyphs and sprites',code(evidence.mbtiles.metadata)+`<p>${esc(evidence.mbtiles.layers.join(' · '))}</p>`+
        '<p>Vector geometry aur attributes se finished image nahin milti. Local style source layers ko rang aur line width deti hai. Glyph ranges letters ki shapes aur sprite atlas icon pixels aur JSON positions deta hai.</p>'+
        code({tiles:evidence.style.source.tiles,glyphs:evidence.style.glyphs,sprite:evidence.style.sprite})+
        fieldTable(['Style layer','Source layer','Draw type'],evidence.style.layers.map(s=>[s.id,s.sourceLayer??'background',s.type])))}
      ${details('Tile and static asset packet paths',scenarioLinks('Vector tiles')+' '+scenarioLinks('Map assets'))}`;
  }
  function graphView(){
    const paths=graphPaths(origin,dest);
    return `<p class="map-lead">Choose two intersections. Compare the shortest distance with the lowest travel time.</p>
      <div class="map-controls">${control('Origin','road-a',graphNodes.map(n=>option(n.id,n.name,origin)).join(''))}${control('Destination','road-b',graphNodes.map(n=>option(n.id,n.name,dest)).join(''))}</div>
      ${roadDiagram(origin,dest)}<div class="map-keys"><span>● Shortest distance</span><span>● Lowest time</span></div>
      ${fieldTable(['Objective','Directed path','Distance','Time'],[['Shortest',paths.shortest],['Fastest',paths.fastest]].map(([name,r])=>[name,r?.path.join(' → ')??'Unreachable',r? r.km+' km':'—',r?r.min+' min':'—']))}
      <p>Private gate use nahin hota. Bypass sirf ring junction se civic centre ki taraf hai. Taleemi graph valid chhotay paths compare karta hai. Real OSRM prepared MLD cells aur routing weights istemal karta hai.</p>
      ${details('All edges and restrictions',fieldTable(['From','To','Access','Distance','Time'],roads.map(r=>[r.a,r.b,r.restricted?'Private':r.both?'Both directions':'One way',r.km+' km',r.min+' min'])))}
      ${run('prepare-osrm','See graph preparation')} ${run('route-alternatives','See runtime query')}`;
  }
  function routeView(){
    const fixture=routeCases.find(c=>c[0]===variant),kind=fixture[3],url=routeUrl(req);
    const raw=url&&kind!=='unavailable'&&kind!=='timeout'?routeFixture(req,kind):null;
    const mapped=kind==='unavailable'?{status:503,body:{message:'Routing engine is unavailable.'}}:
      kind==='timeout'?{status:504,body:{message:'Routing request timed out.'}}:mapRoute(req,raw);
    const routes=mapped.body.routes??[];
    if(selectedRoute>=routes.length)selectedRoute=0;
    custom=routingFlow('route-picked','Selected OSRM query',req,kind);
    return `<p class="map-lead">Follow a synthetic Rawalpindi–Islamabad request. Coordinates and distances are illustrative.</p>
      <div class="map-controls">${control('Example','route-case',routeCases.map(([id,n])=>option(id,n,variant)).join(''))}
      ${control('Visual steps','route-steps',['true','false'].map(v=>option(v,v,String(req.includeSteps))).join(''))}
      ${control('Ask for alternatives','route-alts',['true','false'].map(v=>option(v,v,String(req.includeAlternatives))).join(''))}</div>
      ${routeDiagram(routes,selectedRoute)}<div class="map-tabs">${routes.map(o=>`<button data-option="${o.routeIndex}" aria-pressed="${selectedRoute===o.routeIndex}">Route ${o.routeIndex+1} · ${(o.distanceMeters/1000).toFixed(2)} km · ${(o.durationSeconds/60).toFixed(1)} min</button>`).join('')}</div>
      <p id="route-result"><b>HTTP ${mapped.status}</b> · ${routes.length?`${routes.length} returned · ${mapped.body.alternativesRequested?'alternatives requested':'alternatives off'} · ${routes[selectedRoute].legs.length} leg(s)` : esc(mapped.body.message)}</p>
      <p>Input DTO latitude/longitude leti hai. Neeche URL har ordered point ko longitude,latitude mein likhta hai. Do ya zyada stops ke darmiyan service input order rakhti hai. Kisi bhi stopover par alternatives false hai.</p>
      ${code(url??'Validation stopped the request before HttpClient.')} ${run('custom','Play this route request')}
      ${details('Ordered request and response DTOs',code(req)+code(mapped.body))}`;
  }
  function placesView(){
    const search=placeKind==='search',r=search?searchPlaces(query,dependency):reversePlace(point,dependency);
    custom=search?searchFlow('search-picked',query,dependency):reverseFlow('reverse-picked','Selected reverse lookup',point,dependency);
    return `<p class="map-lead">Search nine synthetic places or check which known place is nearest to a point.</p>
      <div class="map-tabs"><button data-place="search" aria-pressed="${search}">Name search</button><button data-place="reverse" aria-pressed="${!search}">Reverse lookup</button></div>
      <form novalidate data-form="places" class="map-controls">${search?`<label>Search words<input id="place-query" value="${esc(query)}"></label>`:
        number('Latitude','place-lat',point.latitude??'',-90,90,'any')+number('Longitude','place-lon',point.longitude??'',-180,180,'any')}
      <label class="map-check"><input id="place-fault" type="checkbox" ${dependency?'checked':''}> Simulate unavailable file</label><button>Run lookup</button></form>
      ${search?`<div class="map-tabs">${['Saddar','Rawalpindi','Islamabad','Saddar---Rawal','UnknownFixturePlace','--','x'].map(q=>`<button data-query="${q}">${q}</button>`).join('')}</div>
        ${code(r.query??'Validation stopped the lookup.')}<p>Unicode tokens quoted prefix ke saath AND hotay hain. SQLite FTS5 bm25 ke measured phrase scores synthetic rows par istemal hotay hain. Barabar scores mein backend koi secondary sort promise nahin karta.</p>
        ${r.candidates?fieldTable(['Candidate','Passed all terms','FTS5 score'],r.candidates.map(c=>[c.name,c.matched?'yes':'no',c.score==null?'—':c.score.toPrecision(5)])):''}`:
        nearbyDiagram(point,r)+(r.candidates?.length?fieldTable(['Candidate','Distance from point'],r.candidates.map(c=>[c.name,c.distanceMeters.toFixed(1)+' m'])):'')+
        '<p>Rectangle se candidates milte hain. Circle ki 5,000 metre had aur Haversine distance final nearest known place tay kartay hain.</p>'}
      <p id="place-result"><b>HTTP ${r.status}</b> · ${esc(r.message??(search?`${r.rows.length} result(s)`:r.row.name+' · '+r.row.distanceMeters.toFixed(1)+' m'))}</p>
      ${run('custom','Play this lookup')} ${run('prepare-locations','See how the index was built')}
      ${details('Response body',code(r.message?{message:r.message}:search?r.rows:r.row),true)}
      ${details('SQLite schema and fixture source',code(evidence.locations.schema.filter(t=>t.sql).map(t=>t.sql).join('\n\n'))+
        `<p>Actual local file · ${evidence.locations.count.toLocaleString('en-US')} records. The interactive examples use a separate ${places.rows.length}-row fixture.</p>`)}`;
  }
  const renderers={resources:resourceView,osm:osmView,tiles:tileView,graph:graphView,routes:routeView,places:placesView};
  function render(){
    custom=null;
    root.innerHTML=`<div class="map-domain" data-workbench="${tab}"><h2>${tabs.find(t=>t[0]===tab)[1]}</h2>${renderers[tab]()}</div>`;
    side.innerHTML=`<small>OFFLINE MAPPING</small><h3>${esc(tabs.find(t=>t[0]===tab)[1])}</h3><p>Map data aur route computation ki alag files aur services hain. Neeche kisi flow ko chala kar har transfer ka payload dekhein.</p>
      ${run(connected.id,'From raw map to road route')}${details('Preparation and startup',scenarioLinks('Preparation'),true)}
      ${['Vector tiles','Map assets','Location search','Reverse geocoding','OSRM routing'].map(c=>details(c,scenarioLinks(c))).join('')}`;
  }
  function launchButton(button){
    const id=button.dataset.mapRun;
    const s=id==='custom'?custom:allMapScenarios.find(o=>o.id===id);
    if(s)launch(s);
  }
  root.addEventListener('click',e=>{
    const b=e.target.closest('[data-map-run],[data-resource],[data-osm],[data-zoom],[data-grid-x],[data-option],[data-place],[data-query]');
    if(!b)return;
    if(b.hasAttribute('data-map-run')){launchButton(b);return;}
    if(b.dataset.resource)selected=b.dataset.resource;
    if(b.dataset.osm)feature=b.dataset.osm;
    if(b.hasAttribute('data-zoom')){z=Number(b.dataset.zoom);x=Math.min(x,2**z-1);y=Math.min(y,2**z-1);}
    if(b.hasAttribute('data-grid-x')){x=Number(b.dataset.gridX);y=Number(b.dataset.gridY);}
    if(b.hasAttribute('data-option'))selectedRoute=Number(b.dataset.option);
    if(b.dataset.place)placeKind=b.dataset.place;
    if(b.hasAttribute('data-query'))query=b.dataset.query;
    render();
  });
  root.addEventListener('change',e=>{
    const v=e.target.value;
    if(e.target.id==='map-sample'&&v!==''){const r=evidence.mbtiles.samples[Number(v)];z=r.z;x=r.x;y=tmsY(r.z,r.tmsY);}
    else if(e.target.id==='road-a')origin=v;
    else if(e.target.id==='road-b')dest=v;
    else if(e.target.id==='route-case'){variant=v;req=caseRequest(routeCases.find(c=>c[0]===v));selectedRoute=0;}
    else if(e.target.id==='route-steps')req={...req,includeSteps:v==='true'};
    else if(e.target.id==='route-alts')req={...req,includeAlternatives:v==='true'};
    else return;
    render();
  });
  root.addEventListener('submit',e=>{
    e.preventDefault();
    const val=id=>root.querySelector('#'+id)?.value;
    if(e.target.dataset.form==='tiles'){
      const index=id=>val(id)===''?NaN:Number(val(id));
      z=index('map-z');x=index('map-x');y=index('map-y');
    }
    if(e.target.dataset.form==='places'){
      dependency=root.querySelector('#place-fault').checked;
      if(placeKind==='search')query=val('place-query');else point={latitude:val('place-lat')===''?null:Number(val('place-lat')),longitude:val('place-lon')===''?null:Number(val('place-lon'))};
    }
    render();
  });
  side.addEventListener('click',e=>{const b=e.target.closest('[data-map-run]');if(b)launchButton(b);});
  return {open(id){if(tabs.some(t=>t[0]===id))tab=id;render();root.scrollTop=0;},get tab(){return tab;}};
}

import { esc } from '../inspectors.js';
import { graphNodes,roads,graphPaths,osmNodes } from './education.js';
import { validTile } from './geo.js';
const NS='http://www.w3.org/2000/svg';
function canvas(title,body,view='0 0 420 245') {
  return `<svg class="geo-diagram" xmlns="${NS}" viewBox="${view}" role="img" aria-label="${esc(title)}"><title>${esc(title)}</title>${body}</svg>`;
}
const ground='<rect width="420" height="245" fill="#162d38"/><path d="M-25 228 Q105 122 182 157 T445 52" fill="none" stroke="#315669" stroke-width="18"/><path d="M0 42 Q82 11 126 14 L87 89 12 95Z M241 1 L420 0 420 69 351 54 317 72Z" fill="#22483d"/><path d="M2 118 L410 217 M5 172 L346 22 M67 245 L270 0" stroke="#42606b" stroke-width="1" stroke-dasharray="4 5" fill="none"/>';
const poly=points=>points.map(p=>p.join(',')).join(' ');
const pathLine=(points,color,width=4,extra='')=>`<polyline points="${poly(points)}" fill="none" stroke="${color}" stroke-width="${width}" stroke-linecap="round" stroke-linejoin="round" ${extra}/>`;
const label=(x,y,t,color='#e4f1ed',anchor='start')=>`<text x="${x}" y="${y}" fill="${color}" text-anchor="${anchor}" font-size="11" paint-order="stroke" stroke="#172c35" stroke-width="3" stroke-linejoin="round">${esc(t)}</text>`;
const dot=(x,y,r,color)=>`<circle cx="${x}" cy="${y}" r="${r}" fill="${color}" stroke="#0f2530" stroke-width="2"/>`;
export function osmDiagram(feature='way',count=4,progress=1) {
  const nodes=osmNodes.slice(0,4),pts=nodes.map(p=>[p.x,p.y]);
  const fixed=pts.slice(0,Math.max(count-1,0));
  if(count>0){
    const prev=pts[Math.max(0,count-2)],next=pts[count-1];
    fixed.push([prev[0]+(next[0]-prev[0])*progress,prev[1]+(next[1]-prev[1])*progress]);
  }
  let body=ground;
  body+=`<path d="M263 185 L295 178 312 196 282 209Z" fill="${feature==='building'?'#ffc58c':'#907d68'}" stroke="#d5b594"/>`;
  body+=`<path d="M45 61 Q65 28 100 43 L110 66 84 82 52 79Z" fill="${feature==='water'?'#58b8db':'#347b98'}"/>`;
  body+=pathLine(pts,'#5a6e73',3)+pathLine([[141,120],[154,49]],'#657c80',3);
  if(fixed.length>1)body+=pathLine(fixed,'#e9bc71',6);
  for(const [i,p] of nodes.entries())body+=dot(p.x,p.y,6,i<count?'#ffdc91':'#8a9ca1')+label(p.x,p.y+19,String(p.id),'#dbe7e7','middle');
  body+=dot(154,49,5,feature==='place'?'#ffdc91':'#8bcbb7')+label(166,46,'Demo Basti');
  if(feature==='relation')body+=`<path d="M111 137 Q143 120 145 92" stroke="#ff8177" fill="none" stroke-width="5"/><path d="M133 92 l19 10 m-18 0 16-12" stroke="#ff8177" stroke-width="3"/>`;
  return canvas('Synthetic OSM nodes, ordered way and geographic features',body);
}
export function roadDiagram(a='A',b='E') {
  const coord=id=>{const n=graphNodes.find(n=>n.id===id);return [n.x,n.y];},r=graphPaths(a,b);
  let body=ground;
  for(const road of roads)body+=pathLine([coord(road.a),coord(road.b)],road.restricted?'#f9948d':'#8597a0',3,road.restricted?'stroke-dasharray="4 4"':'');
  for(const [route,color] of [[r.shortest,'#efb86d'],[r.fastest,'#68d2bd']])if(route)body+=pathLine(route.path.map(coord),color,5);
  for(const road of roads){
    const [x,y]=coord(road.a),[xx,yy]=coord(road.b);
    let txt=road.restricted?'private ×':`${road.km} km · ${road.min} min${road.both?'':' →'}`;
    body+=label((x+xx)/2,(y+yy)/2-7,txt,road.restricted?'#ffa99a':'#ccdfdf','middle');
  }
  for(const n of graphNodes)body+=dot(n.x,n.y,7,n.id===a?'#75e0bc':n.id===b?'#ffb984':'#dae3e9')+label(n.x,n.y+19,n.name,'#eef3ee','middle');
  return canvas('Educational directed roads with shortest and fastest paths',body);
}
const continents=[
 [[-166,68],[-130,72],[-61,55],[-55,48],[-83,22],[-102,19],[-125,42]],
 [[-82,11],[-52,5],[-34,-12],[-61,-54],[-74,-32]],
 [[-17,32],[1,37],[38,29],[50,10],[32,-35],[18,-31],[-12,9]],
 [[-10,38],[8,61],[40,70],[92,74],[169,60],[141,38],[117,23],[105,5],[81,9],[67,24],[49,28]],
 [[112,-22],[135,-12],[153,-25],[145,-40],[116,-34]],
];
export function tileDiagram(z,x,y) {
  if(!validTile(z,x,y))return canvas('Invalid tile',label(22,100,'Choose valid tile coordinates'));
  const size=2**z,span=Math.min(size,5),left=Math.min(Math.max(0,x-Math.floor(span/2)),size-span),
    top=Math.min(Math.max(0,y-Math.floor(span/2)),size-span),cell=205/span,ox=98,oy=18;
  const project=([lon,lat])=>[ox+((lon+180)/360*size-left)*cell,oy+((1-Math.asinh(Math.tan(lat*Math.PI/180))/Math.PI)/2*size-top)*cell];
  let body=`<defs><clipPath id="tile-clip"><rect x="${ox}" y="${oy}" width="205" height="205"/></clipPath></defs><rect x="${ox}" y="${oy}" width="205" height="205" fill="#183848"/>`;
  body+='<g clip-path="url(#tile-clip)">'+continents.map(c=>`<polygon points="${poly(c.map(project))}" fill="#3e7261" stroke="#548777"/>`).join('')+'</g>';
  for(let i=0;i<span;i++)for(let j=0;j<span;j++){
    const cx=left+i,cy=top+j,selected=cx===x&&cy===y;
    body+=`<rect data-grid-x="${cx}" data-grid-y="${cy}" class="tile-cell" x="${ox+i*cell}" y="${oy+j*cell}" width="${cell}" height="${cell}" fill="${selected?'#e8af5c':'transparent'}" fill-opacity="${selected ? 0.5 : 1}" stroke="${selected?'#ffdd91':'#91afa8'}" stroke-width="${selected?2.5:1}"/>`;
    if(span<=4)body+=`<text x="${ox+(i+.5)*cell}" y="${oy+(j+.55)*cell}" text-anchor="middle" fill="white" font-size="10" pointer-events="none">${cx},${cy}</text>`;
  }
  return canvas(`XYZ zoom ${z}, selected column ${x}, row ${y}`,body+label(ox+215,30,'N ↑')+label(ox+215,213,'XYZ Y ↓'));
}
function geoProjection(points) {
  const lons=points.map(p=>p[0]),lats=points.map(p=>p[1]);
  const west=Math.min(...lons),south=Math.min(...lats),east=Math.max(...lons),north=Math.max(...lats),cos=Math.max(.05,Math.cos((north+south)/2*Math.PI/180));
  const scale=Math.min(308/Math.max(.008,(east-west)*cos),164/Math.max(.008,north-south));
  return p=>[210+(p[0]-(east+west)/2)*cos*scale,125-(p[1]-(north+south)/2)*scale];
}
export function routeDiagram(routes=[],selected=0) {
  if(!routes.length)return canvas('No route geometry',ground+label(210,118,'No road geometry returned','#f5c9a7','middle'));
  const project=geoProjection(routes.flatMap(r=>r.geometry.coordinates)),colors=['#65ddc4','#f5b37e','#a6a6ef'];
  let body=ground;
  for(const r of [...routes].sort((a,b)=>Number(a.routeIndex===selected)-Number(b.routeIndex===selected))){
    const pts=r.geometry.coordinates.map(project);
    body+=pathLine(pts,colors[r.routeIndex%3],r.routeIndex===selected?6:3,r.routeIndex===selected?'':'stroke-dasharray="5 3"');
  }
  const coords=routes[0].geometry.coordinates,from=project(coords[0]),to=project(coords.at(-1));
  for(const [p,n,c] of [[from,'Pickup','#7de6c4'],[to,'Destination','#ffc38d']])body+=dot(...p,6,c)+label(p[0]+9,p[1]-6,n);
  return canvas('Synthetic road route alternatives',body);
}
export function nearbyDiagram(point,result) {
  if(!result.box)return canvas('No local candidate search',ground+label(210,118,'No candidate scan','#d2e3e0','middle'));
  const {box,candidates=[],row}=result,project=geoProjection([[box.minLon,box.minLat],[box.maxLon,box.maxLat]]);
  const [x,y]=project([point.longitude,point.latitude]),[x0,y0]=project([box.minLon,box.maxLat]),[x1,y1]=project([box.maxLon,box.minLat]);
  let body=ground+`<rect x="${x0}" y="${y0}" width="${x1-x0}" height="${y1-y0}" fill="none" stroke="#81a8bb" stroke-dasharray="3 4"/><ellipse cx="${x}" cy="${y}" rx="${(x1-x0)/2}" ry="${(y1-y0)/2}" fill="#50b998" fill-opacity=".1" stroke="#6ccab3"/>`;
  for(const c of candidates){let p=project([c.longitude,c.latitude]);body+=dot(...p,c.id===row?.id?6:4,c.id===row?.id?'#ffcf80':'#93bad1');}
  body+=`<path d="M${x-5} ${y}h10 M${x} ${y-5}v10" stroke="white" stroke-width="2"/>`;
  return canvas('Synthetic reverse lookup, five-kilometre circle and candidate rectangle',body);
}

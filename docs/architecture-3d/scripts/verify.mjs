import assert from 'node:assert/strict';
import fs from 'node:fs/promises';
import path from 'node:path';
const roots={backend:'D:/fyp_Humrah/',frontend:'D:/fyp/'};
const nodes=JSON.parse(await fs.readFile('verified.json','utf8'));
const edges=JSON.parse(await fs.readFile('edges.json','utf8'));
const ids=new Set();
for(const node of nodes){
  assert(!ids.has(node.id),`Duplicate node ID: ${node.id}`);
  ids.add(node.id);
  const text=await fs.readFile(path.join(roots[node.root],node.path),'utf8');
  assert(new RegExp('\\b'+node.name+'\\b').test(text),`Missing symbol ${node.name} in ${node.path}`);
}
for(const edge of edges){
  assert(ids.has(edge.sourceId)&&ids.has(edge.targetId),`Broken edge ${edge.source} → ${edge.target}`);
  const source=nodes.find(node=>node.id===edge.sourceId);
  const text=await fs.readFile(path.join(roots[source.root],edge.path),'utf8');
  const line=text.split(/\r?\n/)[edge.line-1];
  assert(line && edge.evidence && line.trim()===edge.evidence,`Stale evidence ${edge.path}:${edge.line}`);
}
const source=await fs.readFile('src/main.js','utf8');
const flows=[...source.matchAll(/name\s*:\s*['"]([^'"]+)['"],\s*names\s*:\s*\[([^\]]*)\]/g)];
for(const flow of flows){
  for(const name of flow[2].matchAll(/['"]([^'"]+)['"]/g)){
    assert(nodes.some(node=>node.name===name[1]),`Missing flow component ${flow[1]}: ${name[1]}`);
  }
}
console.log(`PASS: ${flows.length} flow definitions reference catalog symbols.`);
console.log(`PASS: ${nodes.length} unique source nodes and ${edges.length} evidence-backed edges.`);

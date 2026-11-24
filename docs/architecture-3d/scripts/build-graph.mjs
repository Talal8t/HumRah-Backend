import fs from 'node:fs/promises';
import path from 'node:path';

const roots = {backend:'D:/fyp_Humrah/', frontend:'D:/fyp/'};
const nodes = JSON.parse(await fs.readFile('verified.json', 'utf8'));
const old = JSON.parse(await fs.readFile('edges.json', 'utf8'));
const byName = new Map();
for (const node of nodes) {
  const list = byName.get(node.name) ?? [];
  list.push(node);
  byName.set(node.name, list);
}
const edges = [];
const seen = new Set();
function add(source, target, type, file, line, evidence, method = '') {
  const key = [source.id,target.id,type,line].join('|');
  if (seen.has(key) || source.id === target.id) return;
  seen.add(key);
  edges.push({source:source.name,target:target.name,sourceId:source.id,targetId:target.id,type,path:file,line,evidence,method:method || type,targetMethod:'',status:'VERIFIED'});
}
for (const node of nodes) {
  if (node.root === 'frontend' && nodes.find(item => item.root === node.root && item.path === node.path)?.id !== node.id) continue;
  const text = await fs.readFile(path.join(roots[node.root],node.path),'utf8').catch(() => null);
  if (!text) continue;
  const lines = text.split(/\r?\n/);
  for (let i=0;i<lines.length;i++) {
    const line = lines[i];
    if (node.root === 'frontend') {
      const match = line.match(/^\s*import\s+['"]([^'"]+)['"]/);
      if (!match) continue;
      const uri = match[1];
      let targetPath;
      if (uri.startsWith('package:fyp/')) targetPath = 'lib/' + uri.slice(12);
      else if (uri.startsWith('.')) targetPath = path.posix.normalize(path.posix.join(path.posix.dirname(node.path),uri));
      else continue;
      const targets = nodes.filter(item => item.root==='frontend' && item.path===targetPath);
      if (targets.length) add(node,targets[0],'file import',node.path,i+1,line.trim());
    } else {
      const escaped = node.name.replace(/[.*+?^\x24{}()|[\]\\]/g,'\\$&');
      const definition = line.match(new RegExp('\\b(?:class|interface|record)\\s+'+escaped+'\\b[^\\n]*?:\\s*([^\\{]+)'));
      if (!definition) continue;
      for (const base of definition[1].split(',')) {
        const name = base.trim().match(/^[A-Za-z_]\w*/)?.[0];
        const candidates = byName.get(name) ?? [];
        if (candidates.length === 1 && candidates[0].root === 'backend')
          add(node,candidates[0],candidates[0].interface?'implements':'extends',node.path,i+1,line.trim());
      }
    }
  }
}
for (const edge of old.filter(item => item.type === 'call' || item.type === 'ef')) {
  const from = nodes.find(n=>n.id===edge.sourceId), to = nodes.find(n=>n.id===edge.targetId);
  if (!from || !to) continue;
  const lines = (await fs.readFile(path.join(roots[from.root],edge.path),'utf8')).split(/\r?\n/);
  const index = lines.findIndex(line=>line.includes(edge.targetMethod));
  if (index>=0) add(from,to,edge.type,edge.path,index+1,lines[index].trim(),edge.method);
}
await fs.writeFile('edges.json',JSON.stringify(edges,null,2)+'\n');
console.log(`Verified source relationships: ${edges.length}.`);

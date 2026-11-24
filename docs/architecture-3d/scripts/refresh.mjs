import fs from 'node:fs/promises';
import path from 'node:path';
import { execFileSync } from 'node:child_process';

const explorer = process.cwd();
const roots = {backend: 'D:/fyp_Humrah/', frontend: 'D:/fyp/'};
const catalogPath = path.join(explorer, 'verified.json');
const old = JSON.parse(await fs.readFile(catalogPath, 'utf8'));
const catalog = [...old];
const ids = new Set(old.map(item => item.id));
const files = [
  ...execFileSync('rg', ['--files', 'fyp_Humrah'], {cwd: roots.backend, encoding: 'utf8'}).split(/\r?\n/).filter(p => p.endsWith('.cs') && !/[/\\](obj|bin)[/\\]/.test(p)).map(p => ['backend', p]),
  ...execFileSync('rg', ['--files', 'lib'], {cwd: roots.frontend, encoding: 'utf8'}).split(/\r?\n/).filter(p => p.endsWith('.dart')).map(p => ['frontend', p]),
];
for (const [root, raw] of files) {
  const file = raw.replaceAll('\\', '/');
  const text = await fs.readFile(path.join(roots[root], file), 'utf8');
  const declarations = [...text.matchAll(/\b(?:public\s+)?(?:(?:sealed|abstract|partial|static|final)\s+)*(class|interface|enum|record)\s+([A-Za-z_]\w*)/g)];
  for (const declaration of declarations) {
    const name = declaration[2];
    const id = `${root}:${file}:${name}`;
    if (ids.has(id)) continue;
    const lower = file.toLowerCase();
    const layer = root === 'frontend'
      ? lower.includes('/screens/') ? 'Screens' : lower.includes('/widgets/') ? 'Widgets' : lower.includes('/models/') ? 'Models' : 'Services'
      : lower.includes('/controllers/') ? 'Controllers' : lower.includes('/models/') ? 'Entities' : lower.includes('/data/') ? 'Data' : declaration[1] === 'interface' ? 'Interfaces' : 'Services';
    catalog.push({id, root, path:file, name, classes:[name], layer, interface:declaration[1]==='interface', methods:[], mock:/\bmock/i.test(name), namespace:'', mentions:[]});
    ids.add(id);
  }
}
await fs.writeFile(catalogPath, JSON.stringify(catalog, null, 2) + '\n');
console.log(`Catalog: ${old.length} existing, ${catalog.length - old.length} added, ${catalog.length} total. Existing entries retained.`);

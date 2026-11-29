import { shortPayload } from './events.js';
import { keys, rowsFor } from './transaction.js';

export const esc = value => String(value ?? '').replace(/[&<>"']/g, c => ({
  '&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;',
})[c]);
const json = value => esc(JSON.stringify(value,null,2));
const chip = name => `<code class="field-chip">${esc(name)}</code>`;

export function fieldsFor(step, before) {
  const names = {};
  function add(table,columns) {
    if (!table) return;
    const set = names[table] ??= new Set();
    for (const column of columns) set.add(column);
  }
  const tx = before.transactions[step.tx];
  for (const e of step.effects) {
    if (e.kind === 'read') add(e.table,[...Object.keys(e.where),...e.columns]);
    if (e.kind === 'insert' || e.kind === 'update') add(e.table,Object.keys(e.values));
    if (e.kind === 'delete') {
      const row = (rowsFor(before,step.tx,true)[e.table] ?? []).find(r=>r[keys[e.table]]===e.id);
      add(e.table,Object.keys(row ?? {}));
    }
    if (e.kind === 'save') {
      for (const change of tx?.tracked ?? []) {
        add(change.table,change.columns);
        if (change.generatedId !== undefined) add(change.table,[keys[change.table]]);
      }
      for (const write of e.generated ?? []) add(write.table,Object.keys(write.values));
    }
    if (e.kind === 'commit' || e.kind === 'rollback') {
      for (const change of [...(tx?.tracked ?? []),...(tx?.written ?? [])]) add(change.table,change.columns);
    }
  }
  return names;
}

const effectText = {
  begin:'Serializable transaction khulti hai.', read:'Rows parhi jati hain.', insert:'EF nayi row track karta hai.',
  update:'EF row ki tabdeeli track karta hai.', delete:'EF row ko delete ke liye track karta hai.',
  save:'Tracked tabdeeliyan SQL tak jati hain aur commit ka intezar karti hain.',
  commit:'Pending SQL writes sab ko nazar aati hain aur locks release hotay hain.',
  rollback:'Uncommitted writes aur tracking discard hoti hai. Locks release hotay hain.',
  acquire:'Transaction ko exclusive application lock milta hai.', wait:'Doosri transaction lock ke liye rukti hai.',
  rowLock:'SQL ride row par update aur hold lock leta hai.',
};

export function describeEffect(step) {
  if (step.externalRead) return (step.externalRead.store??'SQLite MBTiles')+' mein read-only lookup hai. SQL Server par koi write nahin hoti.';
  if (step.mapping) return 'Yeh local taleemi transfer hai. Koi real dataset ya application database edit nahin hota.';
  const kinds = [...new Set(step.effects.map(e=>e.kind))];
  return kinds.map(kind=>effectText[kind]).join(' ') || 'Is transfer par koi nayi database write nahin hoti.';
}

function payloadView(value){
  if(value?.kind==='binary'){
    return `<div class="binary-preview" data-payload-kind="binary"><b>${esc(value.format)} · ${esc(value.bytes)} bytes</b><code class="binary-prefix">${esc(value.prefix)} …</code><small>${esc(value.provenance)} · hexadecimal prefix</small></div>`;
  }
  if(value?.body?.kind==='binary'){
    const {body,...response}=value;return '<pre>'+json(response)+'</pre>'+payloadView(body);
  }
  return '<pre>'+json(value)+'</pre>';
}

export function packetDetails(scenario,index) {
  const s = scenario.steps[index], next = scenario.steps[index+1];
  return `<section id="packet-inspector" data-event="${esc(s.id)}"><small>PACKET ${index+1} / ${scenario.steps.length} · ${esc(s.evidence)}</small>
    <h3>${esc(s.operation)}</h3><p class="route-caption">${esc(s.from)} <span>→</span> ${esc(s.to)}</p>
    <p class="reason">${esc(s.explanation)}</p><dl class="facts"><dt>Method</dt><dd><code>${esc(s.method)}</code></dd>
    ${s.invokes?`<dt>Calls</dt><dd><code>${esc(s.invokes)}</code></dd>`:''}<dt>Source</dt><dd class="source-path">${esc(s.originalSource??s.source)}</dd><dt>Validation</dt><dd>${esc(s.validation)}</dd>
    <dt>Database effect</dt><dd>${esc(describeEffect(s))}</dd>
    <dt>Next step</dt><dd>${next ? `${index+2}. ${esc(next.operation)} · ${esc(next.from)} → ${esc(next.to)}` : 'Sequence complete'}</dd></dl>
    <details open><summary>Input</summary>${payloadView(s.input)}</details>
    <details open><summary>Output on arrival</summary>${payloadView(s.output)}</details></section>`;
}

function rowChanges(changes) {
  if (!changes.length) return '<span class="empty">None</span>';
  return changes.map(c=>`<details class="row-change" data-table-change="${esc(c.table)}"><summary>${esc(c.kind.toUpperCase())} · ${esc(c.table)} <b>${c.generatedId !== undefined ? 'temporary EF key ' : '#'}${esc(c.id)}</b></summary>
    <div>${c.columns.map(chip).join(' ')}</div><div class="row-pair"><div>Previous row<pre>${json(c.before)}</pre></div>
    <div>Updated row<pre>${json(c.after)}</pre></div></div></details>`).join('');
}

export function transactionDetails(step,state,fields,arrived) {
  const transactions = Object.values(state.transactions);
  const rowCount = state.committedChanges.length;
  const touched = new Set([...state.reads,...state.committedChanges,
    ...transactions.flatMap(tx=>[...tx.tracked,...tx.written,...tx.discarded])].map(change=>change.table));
  const sqlTables = Object.entries(fields);
  const cards = transactions.map(tx=>`<section class="tx-card" data-tx="${esc(tx.id)}" data-status="${esc(tx.status)}">
    <h4>Transaction ${esc(tx.id)} <span class="tx-status">${esc(tx.status)}</span></h4>
    <details class="changes" data-phase="tracked"><summary>EF tracked <b>${tx.tracked.length}</b></summary>${rowChanges(tx.tracked)}</details>
    <details class="changes" data-phase="written"><summary>SQL written, awaiting commit <b>${tx.written.length}</b></summary>${rowChanges(tx.written)}</details>
    ${tx.discarded.length?`<details class="changes" data-phase="discarded"><summary>Discarded on rollback <b>${tx.discarded.length}</b></summary>${rowChanges(tx.discarded)}</details>`:''}
    </section>`).join('');
  const tables = sqlTables.map(([t,fields])=>`<div class="touch"><button type="button" data-open-table="${esc(t)}">${esc(t)}</button> ${[...fields].map(chip).join(' ')}</div>`).join('');
  const lockEvents = state.lockEvents.map(e=>`<li>${esc(e.id)} · ${esc(e.kind)} · ${esc(e.resource ?? 'coordinated write lock')}${e.owner?` (owner ${esc(e.owner)})`:''}${e.reason?` · ${esc(e.reason)}`:''}</li>`).join('');
  return `<h3>Transaction inspector</h3><p id="arrival-state">${arrived?'Packet arrived · effects applied':'Packet in transit · showing state before arrival'}</p>
    <div id="affected-fields"><h4>${arrived?'Affected fields':'Fields on arrival'}</h4>${tables || (step.externalRead?`<div>SQLite · ${esc(step.externalRead.table)} ${step.externalRead.columns.map(chip).join(' ')}</div>`:'<span class="empty">No table fields on this transfer</span>')}</div>
    ${cards || `<p class="empty">${step.externalRead||step.from.includes('Tile')||step.to.includes('Tile')?'Read-only tile flow · no SQL Server transaction':'No SQL Server transaction open'}</p>`}
    ${touched.size ? `<details><summary>Tables accessed so far · ${touched.size}</summary><p>${[...touched].map(chip).join(' ')}</p></details>` : ''}
    <details class="commits" data-phase="committed"><summary>Committed row changes <b>${rowCount}</b></summary>${rowChanges(state.committedChanges)}</details>
    <p data-lock-owner="${esc(state.owner??'')}"><b>Coordinated lock</b> · ${state.owner?'held by '+esc(state.owner):'free'}</p>
    ${lockEvents?`<details><summary>Lock history</summary><ol>${lockEvents}</ol></details>`:''}
    ${state.reads.length?`<details><summary>Most recent SQL read</summary><pre>${json(state.reads.at(-1))}</pre></details>`:''}
    <details id="durable"><summary>Committed database rows</summary><pre>${json(state.committed)}</pre></details>`;
}

export function labelPacket(button, step, index, total) {
  button.innerHTML=`<b>${index+1}/${total} · ${esc(step.operation)}</b><span>${esc(shortPayload(step))}</span>`;
  button.setAttribute('aria-label',`Inspect packet ${index+1} of ${total}. ${step.from} to ${step.to}. ${step.operation}. ${shortPayload(step)}. ${step.explanation}`);
  button.title = `${step.from} → ${step.to}\n${step.explanation}`;
}

import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { Vector3 } from 'three';
import { scenarios, transactionAt } from '../src/scenarios.js';
import { applyEffect, generatedKeys, initialState, keys, rowsFor } from '../src/transaction.js';
import { Playback } from '../src/playback.js';
import { packetRoute, componentColors } from '../src/packet-scene.js';
import { fieldsFor, packetDetails, describeEffect } from '../src/inspectors.js';
import { shortPayload } from '../src/events.js';

const scenario = id => scenarios.find(s=>s.id===id);
function pos(s,id) {
  const at=s.steps.findIndex(step=>step.id===id);
  assert.ok(at>=0,`Missing ${id}`); return at;
}
const snapshot=(s,id)=>transactionAt(s,pos(s,id));
const end=s=>transactionAt(s,s.steps.length-1);
const booking=scenario('booking');
const schema=JSON.parse(readFileSync(new URL('../src/data/database.json',import.meta.url)));
const schemaFields=Object.fromEntries(schema.tables.map(t=>[t.name,new Set(t.columns.map(c=>c.name))]));

test('every transfer has a real source location, reachable named ports and a complete packet inspector',()=>{
  assert.equal(scenarios.length,6);
  for(const name of generatedKeys)assert.ok(schema.tables.find(t=>t.name===name).columns.find(c=>c.name===keys[name]).identity);
  for(const s of scenarios){
    assert.equal(new Set(s.steps.map(e=>e.id)).size,s.steps.length);
    s.steps.forEach((e,i)=>{
      assert.ok(componentColors[e.from]&&componentColors[e.to],e.id);
      const [file,line]=e.source.split(':');
      const lines=readFileSync(new URL(`../../../${file}`,import.meta.url),'utf8').split(/\r?\n/);
      assert.ok(lines[Number(line)-1]?.trim(),e.source);
      for(const value of [e.input,e.output])assert.ok(Object.keys(value).length);
      assert.ok(shortPayload(e).trim()&&e.validation&&e.explanation&&describeEffect(e));
      const html=packetDetails(s,i);
      for(const label of ['Method','Source','Validation','Database effect','Next step','Input','Output on arrival'])assert.ok(html.includes(label),e.id);
      assert.ok(html.includes(e.from)&&html.includes(e.to));
    });
  }
});
test('routes start and end on the two component ports and the packet travels a raised 3D curve',()=>{
  const a=new Vector3(-4,0,2), b=new Vector3(3,0,-5);
  const route=packetRoute(a,b), v=t=>route.getPointAt(t);
  assert.deepEqual(v(0).toArray(),[-4,.72,2]);
  assert.ok(v(1).distanceTo(new Vector3(3,.72,-5))<1e-8);
  assert.ok(v(.5).y>1&&v(.25).distanceTo(v(.75))>2);
  assert.ok(route.getTangentAt(.4).dot(b.clone().sub(a))>0);
  assert.ok(packetRoute(a,a).getLength()>2);
});
test('pause, speed change and resume preserve the exact in-flight position',()=>{
  const clock=new Playback(3,1000);
  clock.play(100);clock.pause(420);
  assert.equal(clock.index,0);assert.equal(clock.progress,.32);assert.equal(clock.settledThrough,-1);
  clock.advance(20000);assert.equal(clock.progress,.32);
  clock.setSpeed(2,20000);clock.play(20000);clock.advance(20340);
  assert.equal(clock.index,1);assert.equal(clock.progress,0);assert.equal(clock.settledThrough,0);
  clock.setSpeed(.5,20440);assert.ok(Math.abs(clock.progress-.2)<1e-9);
  clock.advance(20640);assert.ok(Math.abs(clock.progress-.3)<1e-9);
  clock.pause(20640);clock.seek(1);assert.equal(clock.settledThrough,1);
  clock.play(22000);assert.equal(clock.index,2);clock.advance(25000);
  assert.equal(clock.running,false);assert.equal(clock.settledThrough,2);
  clock.reset(1);assert.equal(clock.index,-1);assert.equal(clock.progress,0);assert.equal(clock.running,false);
});
test('begin, acquiring a lock, EF tracking and SaveChanges are separate from commit',()=>{
  const start=snapshot(booking,'A.begin');
  assert.deepEqual(start.committed,booking.initial);
  assert.equal(start.transactions.A.status,'open');assert.equal(start.owner,null);
  const tracked=snapshot(booking,'A.track-booking');
  assert.equal(tracked.owner,'A');assert.equal(tracked.transactions.A.tracked.length,2);
  assert.equal(tracked.transactions.A.written.length,0);
  assert.equal(rowsFor(tracked,'A').RideBooking,undefined);
  assert.ok(rowsFor(tracked,'A',true).RideBooking[0].BookingId<0,'A newly tracked booking has a temporary EF key');
  const flushed=snapshot(booking,'A.save-booking');
  assert.equal(flushed.transactions.A.tracked.length,0);
  assert.equal(rowsFor(flushed,'A').RideBooking[0].BookingId,701);
  assert.equal(rowsFor(flushed,'B').RideBooking,undefined);
  assert.deepEqual(flushed.committed,booking.initial);
});
test('commit publishes one booking, its original seat, stops, capped fare and recipient notices together',()=>{
  const before=snapshot(booking,'A.save-notices'),after=snapshot(booking,'A.commit');
  assert.deepEqual(before.committed,booking.initial);
  assert.ok(before.transactions.A.written.length>=10);
  assert.equal(after.transactions.A.status,'committed');assert.equal(after.owner,null);
  assert.deepEqual(after.transactions.A.rowLocks,[]);
  assert.equal(after.committed.RideBooking.length,1);
  assert.equal(after.committed.RideBooking[0].BookingId,701);
  assert.deepEqual(after.committed.RideSeat.map(r=>[r.SeatNumber,r.BookingId]),[[1,701]]);
  assert.deepEqual(after.committed.Stopover.map(s=>[s.StopType,s.StopOrder]),[['Pickup',1],['Dropoff',2]]);
  assert.equal(after.committed.RideCostCalculation[0].LockedAmount,250);
  assert.equal(after.committed.RideRequest[0].RequestStatus,'Accepted');
  assert.deepEqual(after.committed.Notification.map(r=>r.UserId),[101,201]);
  assert.ok(after.lockEvents.some(e=>e.kind==='release row'&&e.reason==='commit'));
  assert.deepEqual(end(booking).committed,after.committed);
});
test('a failure after seat flush discards SQL writes and unsaved EF rows, including fare and notifications',()=>{
  const s=scenario('rollback'),at=snapshot(s,'A.fault'),rolled=snapshot(s,'A.rollback');
  assert.equal(rowsFor(at,'A').RideSeat[0].BookingId,701);
  assert.equal(rowsFor(at,'A').Notification,undefined);
  assert.equal(at.transactions.A.tracked.length,2);
  assert.deepEqual(rolled.committed,s.initial);assert.deepEqual(rolled.committedChanges,[]);
  assert.equal(rolled.transactions.A.status,'rolled back');assert.equal(rolled.owner,null);
  assert.equal(rolled.transactions.A.discarded.length,at.transactions.A.tracked.length+at.transactions.A.written.length);
  assert.ok(rolled.lockEvents.some(e=>e.kind==='release'&&e.reason==='rollback'));
  assert.equal(s.steps.at(-1).output.status,409);
  assert.equal(s.steps.some(e=>e.to==='SignalR'),false);
});
test('previous, arbitrary jump and reset reproduce lock, tracked, flushed and committed state exactly',()=>{
  for(const s of scenarios) {
    const baseline=structuredClone(s.initial);
    const saved=s.steps.map((_,i)=>transactionAt(s,i));
    for(let i=s.steps.length-1;i>=0;i--)assert.deepEqual(transactionAt(s,i),saved[i]);
    assert.deepEqual(transactionAt(s,-1),initialState(baseline));
    assert.deepEqual(s.initial,baseline);
  }
});
test('final seat serializes two requests, stale version fails before counting, retry finds zero',()=>{
  const s=scenario('final-seat'), waiting=snapshot(s,'B.lock-wait');
  assert.equal(waiting.owner,'A');assert.equal(waiting.transactions.B.status,'waiting');
  assert.throws(()=>applyEffect(waiting,{kind:'acquire'},'B'));
  assert.throws(()=>applyEffect(waiting,{kind:'update',table:'RideSeat',id:801,values:{BookingId:702}},'B'));
  const released=snapshot(s,'A.commit');assert.equal(released.owner,null);
  assert.equal(released.transactions.B.status,'waiting');
  const second=snapshot(s,'B.lock-granted');assert.equal(second.owner,'B');
  const stale=s.steps[pos(s,'B.conflict')].output;
  assert.equal(stale.status,409);assert.match(stale.body.message,/Refresh the request preview/);
  assert.equal(s.steps.some(e=>e.id==='B.count-seats'),false);
  const zero=snapshot(s,'Retry.count-seats').reads.at(-1);
  assert.equal(zero.table,'RideSeat');assert.deepEqual(zero.result,[]);
  const done=end(s);
  assert.deepEqual(done.committed.RideBooking.map(x=>x.RequestId),[501]);
  assert.deepEqual(done.committed.RideRequest.map(r=>r.RequestStatus),['Accepted','Pending']);
  assert.deepEqual(done.committed.RideSeat.map(r=>r.BookingId),[701]);
  assert.equal(done.committed.RideCostCalculation[1].LockedAmount,null);
  assert.equal(s.steps.at(-1).output.body.message,'Not enough available seats.');
});
test('login and rotation persist hashes and session updates only at commit',()=>{
  const login=scenario('login'),rotation=scenario('refresh');
  assert.deepEqual(snapshot(login,'save').committed,login.initial);
  const created=end(login).committed;
  assert.equal(created.AuthSession[0].UserId,booking.initial.User.find(u=>u.FullName==='Hamid').UserId);
  assert.equal(created.AuthSession.length,1);assert.equal(created.AuthRefreshToken.length,1);
  assert.equal(created.AuthRefreshToken[0].SessionId,created.AuthSession[0].SessionId);
  assert.deepEqual(snapshot(rotation,'save').committed,rotation.initial);
  const updated=end(rotation).committed,[old,replacement]=updated.AuthRefreshToken;
  assert.equal(old.ConsumedAt,updated.AuthSession[0].LastUsedAt);
  assert.equal(replacement.RotatedFromTokenId,801);assert.equal(replacement.ConsumedAt,null);
  assert.ok(Date.parse(replacement.ExpiresAt)<=Date.parse(updated.AuthSession[0].ExpiresAt));
  assert.notEqual(replacement.TokenHash,old.TokenHash);
  const lookup=snapshot(rotation,'lookup').reads.find(r=>r.table==='AuthRefreshToken');
  assert.deepEqual(lookup.where,{TokenHash:old.TokenHash});
});
test('SQLite tile flow flips XYZ to TMS and never opens a SQL Server transaction',()=>{
  const s=scenario('tile'),query=s.steps.find(e=>e.externalRead);
  assert.deepEqual(query.input,{zoom_level:3,tile_column:5,tile_row:5});
  assert.equal(query.to,'SQLite MBTiles');assert.equal(s.steps.at(-1).input.contentEncoding,'gzip');
  assert.deepEqual(end(s),initialState({}));
});
test('affected fields exist in the schema, including the generated ride version at flush',()=>{
  for(const s of scenarios)for(const [i,e] of s.steps.entries()){
    const fields=fieldsFor(e,transactionAt(s,i-1));
    for(const [table,columns] of Object.entries(fields)){
      assert.ok(schemaFields[table],table);
      for(const c of columns)assert.ok(schemaFields[table].has(c),`${table}.${c}`);
    }
  }
  const before=snapshot(booking,'A.track-status');
  assert.equal(rowsFor(before,'A',true).RideShare[0].RowVersion,'AAAAAAAAAAE=');
  const saved=snapshot(booking,'A.save-seats');
  assert.equal(rowsFor(saved,'A').RideShare[0].RowVersion,'AAAAAAAAAAI=');
  assert.equal(saved.committed.RideShare[0].RowVersion,'AAAAAAAAAAE=');
});
test('DELETE modeling supports the backend pickup-estimate invalidation operation without adding a delete to booking',()=>{
  const rows={BookingPickupEstimate:[{BookingId:701,DriverEtaToPickupMinutes:3}]};
  for (const outcome of ['commit','rollback']){
    const s=initialState(rows);
    for(const kind of ['begin','acquire'])applyEffect(s,{kind},'T');
    const remove={kind:'delete',table:'BookingPickupEstimate',id:701};
    const touched=fieldsFor({tx:'T',effects:[remove]},s);
    assert.ok(touched.BookingPickupEstimate.has('DriverEtaToPickupMinutes'));
    applyEffect(s,remove,'T');
    assert.deepEqual(rowsFor(s,'T',true).BookingPickupEstimate,[]);
    applyEffect(s,{kind:'save'},'T');
    assert.deepEqual(s.committed,rows);
    applyEffect(s,{kind:outcome},'T');
    assert.deepEqual(s.committed.BookingPickupEstimate,outcome==='commit'?[]:rows.BookingPickupEstimate);
  }
  assert.ok(booking.steps.every(s=>s.effects.every(a=>a.kind!=='delete')));
});

test('picking the packet between frames freezes the last rendered position',()=>{
  const clock=new Playback(3,1000);
  clock.play(0);clock.advance(420);clock.freeze();
  clock.advance(5000);assert.equal(clock.progress,.42);
  clock.play(5000);clock.advance(5010);assert.equal(clock.progress,.43);
});

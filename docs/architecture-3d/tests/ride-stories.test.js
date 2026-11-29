import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {rideStories} from '../src/ride-stories.js';
import {mappingStateAt} from '../src/mapping/flow.js';
import {componentColors} from '../src/packet-scene.js';

const outcomes=[
  s=>{assert.equal(s.Hamid,'Forward projection');assert.equal(s.tayyabMatch,null);},
  s=>{assert.equal(s.first.segmentCost,500);assert.equal(s.Hamid,250);assert.equal(s.Talal+s.Hamid,1000);},
  s=>{assert.equal(s.requestCreated,true);assert.equal(s.bookings,1);assert.ok(s.lockedAmount<=s.cap);},
  s=>{assert.equal(s.available,0);assert.equal(s.status,409);assert.equal(s.seat1BookingId,701);},
  s=>{assert.deepEqual([s.Hamid,s.Tayyab,s.ride],['Completed','Completed','Completed']);},
  s=>{assert.deepEqual(s.before,s.after);assert.equal(s.recoveredBookingId,s.after.bookingId);},
  s=>{assert.deepEqual([s.messages,s.notifications,s.messageId],[1,1,901]);},
  s=>{assert.equal(s.tileResponse.status,200);assert.ok(s.lastSearch.matches.length);assert.equal(s.routeResult.status,503);assert.deepEqual(s.routes,[]);},
  s=>{assert.deepEqual([s.ride,s.request,s.rideStartedEvents],['InProgress','Expired',1]);},
  s=>{assert.deepEqual([s.Hamid,s.pickupTime,s.boardingEvents],['PickedUp','09:04',1]);},
  s=>{assert.deepEqual([s.allowedAt,s.Hamid,s.seatAssigned,s.currentAmount],['09:05','NoShow',false,0]);},
  s=>{assert.deepEqual([s.Hamid,s.Tayyab,s.releasedSeats,s.releaseCount],['Cancelled','Confirmed',[1],1]);},
  s=>{assert.equal(s.ride,'InProgress');assert.equal(s.rideStartedEvents,1);},
];
for(const [index,story] of rideStories.entries()){
  test(story.name,()=>{
    assert.equal(new Set(story.steps.map(s=>s.id)).size,story.steps.length);
    for(const step of story.steps){
      assert.ok(componentColors[step.from] && componentColors[step.to]);
      const [file,line]=step.source.split(':');
      assert.ok(readFileSync(new URL('../../../'+file,import.meta.url),'utf8').split(/\r?\n/)[Number(line)-1]?.trim(),step.source);
    }
    const last=story.steps.length-1,final=mappingStateAt(story,last);
    outcomes[index](final);
    assert.deepEqual(mappingStateAt(story,-1),{});
    assert.deepEqual({...mappingStateAt(story,last-1),...story.steps[last].arrival},final);
  });
}

test('lifecycle decisions are reversible at the exact rejected attempt',()=>{
  const at=(id,step)=>{
    const story=rideStories.find(s=>s.id===id);
    const i=story.steps.findIndex(e=>e.id===step);
    assert.ok(i>=0);
    return mappingStateAt(story,i);
  };
  assert.equal(at('story-start-window','early').request,'Pending');
  assert.equal(at('story-boarding','early').pickupTime,null);
  assert.equal(at('story-no-show','wait').seatAssigned,true);
  assert.equal(at('story-cancel-seat','release').staged.TayyabSeat,2);
  assert.equal(at('story-start-owner','owner').status,404);
  assert.equal(at('story-start-owner','version').status,409);
});

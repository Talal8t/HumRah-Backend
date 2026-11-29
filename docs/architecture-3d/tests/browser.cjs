const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { chromium } = require('playwright');

async function run() {
  const { preview } = await import('vite');
  const server = process.env.HUMRAH_TEST_URL ? null : await preview({
    logLevel:'error', preview:{host:'127.0.0.1',port:0,strictPort:true},
  });
  const base = process.env.HUMRAH_TEST_URL || `http://127.0.0.1:${server.httpServer.address().port}`;
  const edge = 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe';
  const executablePath = process.env.HUMRAH_BROWSER || (fs.existsSync(edge) ? edge : undefined);
  let browser,passed=0;
  const errors=[],external=[];
  const pass=message=>{passed++;console.log(`PASS ${passed} · ${message}`);};
  try {
    browser=await chromium.launch({headless:true,executablePath,args:['--use-angle=swiftshader','--enable-unsafe-swiftshader']});
    const ctx=await browser.newContext({viewport:{width:1440,height:900},deviceScaleFactor:1});
    const page=await ctx.newPage();
    page.setDefaultTimeout(15000);
    page.on('pageerror',e=>errors.push(e.message));
    page.on('console',m=>{if(m.type()==='error')errors.push(m.text());});
    await ctx.route(/.*/,r=>{
      const url=new URL(r.request().url());
      if(url.protocol==='data:'||url.origin===new URL(base).origin)return r.continue();
      external.push(url.origin);return r.abort();
    });
    await page.clock.install({time:new Date('2030-05-20T08:00:00Z')});
    await page.goto(base,{waitUntil:'networkidle'});
    await page.waitForSelector('#timeline button');
    await page.clock.pauseAt(new Date('2030-05-20T08:03:00Z'));
    const frame=ms=>page.clock.fastForward(ms);
    const click=selector=>page.locator(selector).click({force:true});
    const choose=id=>page.selectOption('#scenario',id);
    const go=id=>click(`#timeline [data-event="${id}"]`);
    const text=selector=>page.locator(selector).innerText();
    const packet=page.locator('#packet');
    const pos=()=>packet.evaluate(e=>({progress:Number(e.dataset.progress),world:e.dataset.world,
      start:e.dataset.start,end:e.dataset.end,x:parseFloat(e.style.left),y:parseFloat(e.style.top)+11}));
    const durable=()=>page.locator('#durable pre').evaluate(e=>JSON.parse(e.textContent));
    const phase=(tx,name)=>page.locator(`[data-tx="${tx}"] [data-phase="${name}"] summary`).first().innerText();
    const visibleRows=(selector)=>page.locator(selector).count();
    const data=dir=>path.join(__dirname,'..','test-results',dir);
    fs.mkdirSync(data(''),{recursive:true});

    await page.selectOption('#mode','2');
    await click('[data-table="RideBooking"]');
    assert.match(await text('#details'),/BookingId/);
    await page.selectOption('#mode','1');await page.fill('#search','login');
    await click('[data-op="AuthController_Login"]');
    assert.match(await text('#details'),/\/api\/Auth\/login/);
    pass('Existing table and endpoint inspectors and catalog search');

    await choose('booking');await click('#play');await frame(16);
    const start=await pos();await frame(820);
    const mid=await pos();
    assert.ok(mid.progress>0.2&&mid.progress<0.6&&mid.x>start.x+12);
    assert.notEqual(mid.world,start.world);assert.notEqual(mid.world,mid.end);
    assert.match(await text('#packet-route'),/API Request Simulator → BookingController/);
    assert.match(await text('#packet-reason'),/Talal/);
    const markerBox=await page.locator('#viewport').boundingBox();
    // Sample rendered pixels at the mesh, below the HTML label.
    const png=await page.locator('#viewport').screenshot();
    const pixels=await page.evaluate(async({png,x,y})=>{
      const im=await createImageBitmap(new Blob([Uint8Array.from(atob(png),c=>c.charCodeAt(0))],{type:'image/png'}));
      const canvas=new OffscreenCanvas(im.width,im.height),g=canvas.getContext('2d');
      g.drawImage(im,0,0);
      const d=g.getImageData(Math.round(x)-5,Math.round(y)-5,11,11).data;
      let colored=0;
      for(let i=0;i<d.length;i+=4)if(d[i]>230&&d[i+1]>145&&d[i+1]<242&&d[i+2]<180)colored++;
      return colored;
    },{png:png.toString('base64'),x:mid.x,y:mid.y});
    assert.ok(pixels>=3,`Expected visible packet pixels at the projected mesh, got ${pixels}`);
    await page.mouse.click(markerBox.x+mid.x,markerBox.y+mid.y);
    assert.equal(await text('#play'),'Play','Clicking the actual mesh must pause');
    const held=await pos();await frame(5800);assert.deepEqual(await pos(),held);
    assert.match(await text('#packet-inspector'),/BookingController\.cs:39/);
    for(const word of ['Input','Output on arrival','Validation','Database effect','Next step','AcceptRequest'])assert.ok((await text('#packet-inspector')).includes(word));
    pass('Visible packet travels on its 3D connection, mesh picking freezes its position and opens its inspector');

    await page.selectOption('#speed','2');await click('#play');await frame(270);
    const resumed=await pos();
    assert.ok(resumed.progress>held.progress&&resumed.progress<.9);
    const badge=await packet.boundingBox();await page.mouse.click(badge.x+badge.width/2,badge.y+badge.height/2);
    assert.equal(await text('#play'),'Play');
    const frozen=await pos();await frame(250);assert.deepEqual(await pos(),frozen);
    const mainEnd=await page.locator('main .notice').boundingBox();
    const footer=await page.locator('footer').boundingBox();
    assert.ok(mainEnd.y+mainEnd.height<=footer.y+1,'Footer must be below the complete center panel');
    await page.screenshot({path:data('desktop.png')});
    await page.selectOption('#speed','1');
    pass('Speed change, resume and clicking the attached packet label preserve flight position');

    await go('A.track-seat');
    assert.match(await phase('A','tracked'),/1/);
    assert.equal((await durable()).RideSeat[0].BookingId,null);
    await click('[data-open-table="RideSeat"]');
    assert.equal(await page.inputValue('#mode'),'2');
    assert.equal(await visibleRows('tr.column-hit[data-column="BookingId"]'),1);
    await click('#next');
    assert.equal(await page.inputValue('#mode'),'5');
    await go('A.save-notices');
    assert.ok(!(await durable()).RideBooking);
    await click('#play');await frame(500);
    assert.equal(await page.locator('#packet-inspector').getAttribute('data-event'),'A.commit');
    assert.match(await text('#arrival-state'),/in transit/);
    assert.ok(!(await durable()).RideBooking);
    await frame(2200);await click('#play');
    assert.equal((await durable()).RideBooking[0].BookingId,701);
    await go('A.commit');
    assert.equal((await durable()).RideSeat[0].BookingId,701);
    assert.equal(await page.locator('[data-tx="A"]').getAttribute('data-status'),'committed');
    await click('#prev');assert.ok(!(await durable()).RideBooking);
    assert.ok(!/awaiting commit 0$/.test(await phase('A','written')));
    await go('A.ok');assert.match(await text('#packet-inspector'),/seatNumbers/);
    pass('Booking flush, commit, backward restoration, table and column highlighting, response DTO');

    await choose('rollback');await go('A.fault');
    assert.match(await text('#packet-inspector'),/ILLUSTRATIVE FAULT/);
    assert.ok(!(await durable()).RideBooking);
    await click('#next');
    assert.equal(await page.locator('[data-tx="A"]').getAttribute('data-status'),'rolled back');
    assert.match(await phase('A','discarded'),/Discarded/);
    assert.equal((await durable()).RideSeat[0].BookingId,null);
    assert.equal((await durable()).RideCostCalculation[0].LockedAmount,null);
    await click('#next');assert.match(await text('#packet-inspector'),/409/);
    pass('Injected failure discards the booking, seat, fare and notification writes');

    await choose('final-seat');await go('B.lock-wait');
    assert.equal(await page.locator('[data-tx="B"]').getAttribute('data-status'),'waiting');
    assert.equal(await page.locator('[data-lock-owner]').getAttribute('data-lock-owner'),'A');
    await go('A.commit');assert.equal(await page.locator('[data-lock-owner]').getAttribute('data-lock-owner'),'');
    await go('B.lock-granted');assert.equal(await page.locator('[data-lock-owner]').getAttribute('data-lock-owner'),'B');
    await go('B.conflict');assert.match(await text('#packet-inspector'),/Refresh the request preview/);
    await go('Retry.conflict');assert.match(await text('#packet-inspector'),/Not enough available seats/);
    const race=await durable();
    assert.deepEqual(race.RideRequest.map(r=>r.RequestStatus),['Accepted','Pending']);
    assert.deepEqual(race.RideSeat.map(r=>r.BookingId),[701]);
    pass('Final-seat contention, lock hand-off, stale row version and refreshed retry');

    await choose('login');await go('ok');assert.equal((await durable()).AuthSession.length,1);
    await choose('refresh');await go('ok');assert.equal((await durable()).AuthRefreshToken[1].RotatedFromTokenId,801);
    await choose('tile');await go('read');
    assert.match(await text('#affected-fields'),/SQLite/);assert.equal(await visibleRows('[data-tx]'),0);
    await go('ok');assert.match(await text('#packet-inspector'),/mapbox-vector-tile/);
    pass('Session creation, token rotation and the read-only offline vector tile');

    await choose('final-seat');await click('#play');await frame(400);
    await choose('tile');const tileAtRest='0 / '+await visibleRows('#timeline [data-event]');assert.equal(await text('#counter'),tileAtRest);
    await frame(6000);assert.equal(await text('#counter'),tileAtRest);
    await go('ok');await click('#reset');assert.equal(await packet.isVisible(),false);
    pass('Switching a running scenario and resetting clear the previous packet and transaction');

    await page.setViewportSize({width:390,height:844});
    await choose('booking');await go('A.allocate');await frame(50);
    await packet.scrollIntoViewIfNeeded();
    const mobile=await packet.boundingBox();assert.ok(mobile && mobile.x>=0&&mobile.x+mobile.width<=391);
    assert.equal(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),true);
    await packet.click({force:true});assert.match(await text('#packet-inspector'),/AllocateAsync|seat allocator/);
    const inspected=await page.locator('.inspector-heading').boundingBox();
    assert.ok(inspected.y>=-1&&inspected.y<844,'Mobile packet click must bring inspector into view');
    await page.screenshot({path:data('mobile.png'),fullPage:true});
    pass('Mobile packet, inspector and horizontal layout at 390 × 844');

    await page.reload({waitUntil:'networkidle'});
    await page.waitForSelector('#timeline button');
    const options=await page.locator('#scenario option').evaluateAll(list=>list.map(o=>o.value));
    for(const id of ['login','booking','refresh','tile','rollback','final-seat'])assert.ok(options.includes(id));
    assert.deepEqual(errors,[]);assert.deepEqual(external,[]);
    pass('Production reload with external requests blocked, zero browser errors');
    await page.setViewportSize({width:1440,height:900});
    const tab=async id=>{await page.selectOption('#mode','3');await click('[data-map-tab="'+id+'"]');await page.locator('[data-workbench="'+id+'"]').waitFor();};
    const state=()=>page.locator('#transaction pre').evaluate(e=>JSON.parse(e.textContent));
    await tab('resources');assert.equal(await visibleRows('.store-grid > div'),4);assert.match(await text('#resource-details'),/331,714,560/);
    await page.getByText('Historical preparation commands',{exact:true}).click();assert.match(await text('#map-lab'),/--network none/);
    pass('Infrastructure tree, measured MBTiles file and historical commands');
    await tab('osm');await click('[data-osm="relation"]');assert.match(await text('#map-lab'),/no_left_turn/);
    await click('#map-lab [data-map-run="osm-shape"]');await go('node-11');await click('#play');await frame(600);
    assert.ok(await page.locator('#map-inset svg').isVisible());await click('#inspect-current');const heldMap=await pos();await frame(800);assert.deepEqual(await pos(),heldMap);
    pass('OSM restriction, animated road construction and packet pause');
    await tab('tiles');for(const [z,n] of [[0,1],[1,4],[2,16]]){await click('[data-zoom="'+z+'"]');assert.equal(await visibleRows('#map-lab .tile-cell'),n);}
    await page.selectOption('#map-sample','0');assert.match(await text('#map-lab .hex'),/7,546 bytes/);await click('#map-lab [data-map-run="custom"]');await go('ok');
    assert.match(await text('#packet-inspector .binary-preview'),/7546 bytes/);
    await choose('tile-plain');await go('ok');assert.match(await text('#packet-inspector .binary-preview'),/22 bytes/);
    await choose('map-glyph');await go('serve');assert.match(await text('#packet-inspector'),/application\/x-protobuf/);
    pass('Zoom grids, sampled tile, binary payload and static glyph');
    await tab('graph');assert.match(await text('#map-lab .map-domain > .map-table'),/16 min/);await page.selectOption('#road-a','F');assert.match(await text('#map-lab .map-domain > .map-table'),/F → B → E/);
    await tab('routes');assert.equal(await visibleRows('#map-lab svg polyline'),2);await click('[data-option="1"]');
    assert.equal(await page.locator('[data-option="1"]').getAttribute('aria-pressed'),'true');
    await page.selectOption('#route-case','route-max');assert.match(await text('#route-result'),/6 leg/);
    for(const [id,status] of [['route-too-many',400],['route-no-path',422],['route-malformed',502],['route-unavailable',503],['route-timeout',504]]){
      await page.selectOption('#route-case',id);assert.ok((await text('#route-result')).includes(String(status)));assert.equal(await visibleRows('#map-lab svg polyline'),0);}
    pass('Directed roads, selectable alternatives, stopovers and routing failures');
    await tab('places');await click('[data-query="Saddar---Rawal"]');assert.match(await text('#place-result'),/HTTP 200/);
    await click('[data-query="UnknownFixturePlace"]');assert.match(await text('#place-result'),/0 result/);await click('[data-query="x"]');assert.match(await text('#place-result'),/400/);
    await click('[data-place="reverse"]');assert.match(await text('#place-result'),/200/);await page.fill('#place-lat','91');await click('form[data-form="places"] button');assert.match(await text('#place-result'),/400/);
    pass('Name lookup, no results, reverse candidates and invalid latitude');
    await choose('map-end-to-end');await go('select-route');const endState=await state();assert.equal(endState.selectedRoute,0);assert.equal(endState.tileResponse.bytes,7546);
    await click('#prev');assert.equal((await state()).selectedRoute,undefined);await click('#next');assert.deepEqual(await state(),endState);
    pass('Connected route playback restores selection and persistent mapping state');
    await tab('routes');await page.selectOption('#route-case','route-alternatives');await page.screenshot({path:data('mapping-desktop.png')});
    await page.setViewportSize({width:390,height:844});await click('[data-option="1"]');assert.equal(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),true);
    await page.locator('#map-lab h2').scrollIntoViewIfNeeded();await page.screenshot({path:data('mapping-mobile.png')});
    await ctx.setOffline(true);try{await choose('map-end-to-end');await go('select-route');assert.equal((await state()).selectedRoute,0);}finally{await ctx.setOffline(false);}
    await page.reload({waitUntil:'networkidle'});await tab('tiles');await page.selectOption('#map-sample','0');assert.match(await text('#map-lab .hex'),/7,546/);
    assert.deepEqual(errors,[]);assert.deepEqual(external,[]);pass('Desktop and mobile mapping, disconnected playback and local-only reload');
    const walkthroughs=await page.locator('#scenario optgroup[label="Ride walkthroughs"] option').evaluateAll(items=>items.map(o=>o.value));
    assert.equal(walkthroughs.length,13);await choose(walkthroughs[0]);
    for(const [i,id] of walkthroughs.entries()){
      assert.equal(await page.inputValue('#scenario'),id);
      const last=page.locator('#timeline [data-event]').last();await last.click({force:true});
      const saved=await state();assert.ok(Object.keys(saved).length);
      await click('#prev');await click('#next');assert.deepEqual(await state(),saved);
      if(i+1<walkthroughs.length)await click('#next-story');else assert.equal(await visibleRows('#next-story'),0);
      pass('Walkthrough '+(i+1)+' · '+id+' renders and rewinds');
    }
    assert.deepEqual(errors,[]);assert.deepEqual(external,[]);
    console.log(`${passed} browser checks passed`);
  } finally {
    if(browser)await browser.close();
    if(server)await server.close();
  }
}
run().catch(e=>{console.error(e);process.exitCode=1;});

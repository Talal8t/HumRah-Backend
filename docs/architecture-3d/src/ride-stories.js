import { site, client, sql } from './events.js';
import { flow, step, appendLeg } from './mapping/flow.js';
import { allMapScenarios } from './mapping/scenarios.js';

const match='RouteMatchingService', allocation='CostAllocationService', booking='BookingService',
  request='RideRequestService', cost='CostFinalizationService', seats='SeatAllocationService',
  lifecycle='RideLifecycleService', chat='RideMessagingService', controller='BookingController';
const files={
  [match]:'Services/Matching/RouteMatching/RouteMatchingService.cs',
  [allocation]:'Services/CostSharing/CostAllocation/CostAllocationService.cs',
  [booking]:'Services/Booking/BookingManagement/BookingService.cs',
  [request]:'Services/Booking/RideRequest/RideRequestService.cs',
  [cost]:'Services/CostSharing/CostFinalization/CostFinalizationService.cs',
  [seats]:'Services/Booking/SeatAllocation/SeatAllocationService.cs',
  [lifecycle]:'Services/RideManagement/RideLifecycle/RideLifecycleService.cs',
  [chat]:'Services/Common/Messaging/MessagingService.cs',
  [controller]:'Controllers/BookingController.cs',
};
const stories=[];
function story(id,title,operations){
  stories.push(flow(id,title,'Ride walkthroughs',operations));
}
// Har qadam ke baad hi state badalti hai. Previous dabane par pichli state wapas milti hai.
function event(id,from,to,owner,method,line,title,input,output,why,arrival=output){
  return step(id,from,to,site(files[owner],method,line),title,input,output,why,{arrival});
}
const project=(id,who,pickupKm,dropoffKm,eligible)=>event(id,match,match,match,'EvaluateAsync',170,
  who+' · check pickup order',{driverPath:['Saddar','Faizabad','Blue Area'],pickupKm,dropoffKm},
  {[who]:eligible?'Forward projection':'No ordered projection'},
  eligible?'Hamid ka pickup pehle aur drop-off baad mein hai. Agle matching checks abhi baqi hain.':
  'Tayyab wohi sarrak ulte rukh mein lena chahta hai. Is seedhay route par service ko ordered pair nahin milta.');
story('story-direction','01 · Qareeb pickup, lekin ulta safar',[
  project('hamid','Hamid',8,16,true),
  event('slice',match,match,match,'EvaluateAsync',184,'Extract shared path',{pickupKm:8,dropoffKm:16},{sharedKm:8},'Sirf pickup se drop-off tak ka hissa aglay checks ko milta hai.'),
  project('tayyab','Tayyab',16,8,false),
  event('skip',match,match,match,'EvaluateAsync',179,'Exclude reverse candidate',{orderedProjection:null},{tayyabMatch:null},'Faizabad pehle guzar chuka hai. Tayyab ke liye yeh candidate yahin khatam hota hai.'),
]);
function leg(id,fromKm,toKm,riders){
  const segmentCost=(toKm-fromKm)*50,occupants=1+riders.length;
  return event(id,allocation,allocation,allocation,'Allocate',145,'Split '+fromKm+'–'+toKm+' km',
    {fromKm,toKm,riders,driver:'Talal',costPerKm:50},{[id]:{segmentCost,occupants,perSeat:segmentCost/occupants}},
    riders.length?'Hamid is leg mein aik seat leta hai. Dono ka hissa 250 rupay hai.':'Talal pehli leg akela tay karta hai aur poore 500 rupay deta hai.');
}
story('story-fare','02 · Aik ride, do mukhtalif fares',[
  leg('first',0,10,[]),leg('second',10,20,['Hamid']),
  event('settle',allocation,allocation,allocation,'Allocate',289,'Reconcile PKR 1,000',{journeyCost:1000,riderTotal:250},{Hamid:250,Talal:750},'Rider ki contribution nikaal kar baqi 750 rupay driver ke hissay mein aate hain.'),
]);
story('story-consent','03 · Fare consent aur driver acceptance',[
  event('missing',request,client,request,'CreateAsync',234,'Reject missing rider consent',{maximumAcceptedAmount:null},{status:400,message:'Rider must accept a maximum contribution.',requestCreated:false},'Rider ne cap nahin di. Abhi Talal ke paas accept karne ke liye request nahin hai.'),
  event('consent',request,cost,request,'CreateAsync',359,'Hamid submits a valid cap',{estimate:250,maximumAcceptedAmount:260,allowedMaximum:280},{requestId:501,requestCreated:true,requestStatus:'Pending',cap:260},'Hamid estimate dekh kar 260 tak ki razamandi deta hai. Pending request seat reserve nahin karti.'),
  event('changed',cost,booking,cost,'LockAsync',179,'New estimate exceeds cap',{estimate:275,cap:260},{status:409,message:'Updated fare exceeds the accepted maximum.',bookings:0},'Talal ka pehla attempt rukta hai. Transaction se seat ya booking commit nahin hoti.'),
  event('within',booking,cost,booking,'AcceptRequestAsync',417,'Retry after estimate returns within cap',{estimate:250,cap:260},{lockCandidate:250},'Is alag retry ki misaal mein latest quote 250 hai. Baqi acceptance checks bhi pass hain.'),
  event('commit',booking,sql,booking,'AcceptRequestAsync',516,'Commit confirmed booking',{requestId:501},{status:200,message:'Booking confirmed',requestStatus:'Accepted',bookingId:701,bookings:1,seatNumbers:[1],lockedAmount:250},'Commit par Hamid ki booking, seat aur locked fare aik saath qayam hotay hain.'),
]);
story('story-seat','04 · Do segments, aik reserved seat',[
  event('assign',seats,sql,seats,'AllocateAsync',109,'Assign the only seat',{rider:'Hamid',segment:'Saddar → Faizabad'},{seat1BookingId:701},'Seat ride ke record par Hamid ki booking se jurr jati hai.'),
  event('count',booking,seats,seats,'GetAvailableSeatsAsync',27,'Count unassigned seats',{rider:'Tayyab',segment:'Faizabad → Blue Area',totalSeats:1},{available:0},'Segment alag hai magar isi ride mein seat ka BookingId pehle se mojood hai.'),
  event('full',booking,client,booking,'AcceptRequestAsync',336,'Decline second allocation',{requestedSeats:1,available:0},{status:409,message:'Not enough available seats.',seat1BookingId:701},'Hamid ki booking barqarar rehti hai. Tayyab ko doosri booking nahin milti.'),
]);
const drop=(id,person,other)=>event(id,lifecycle,sql,lifecycle,'DropoffAsync',786,'Drop off '+person,
  {passenger:person,before:'PickedUp',nextStop:'Dropoff'},{[person]:'Completed',...other,ride:'InProgress'},
  person+' ki apni booking aur drop-off time save hotay hain. Driver ki ride abhi active hai.');
story('story-dropoffs','05 · Pehla rider utar gaya, safar jaari hai',[
  drop('hamid','Hamid',{Tayyab:'PickedUp'}),
  event('early',lifecycle,client,lifecycle,'CompleteRideAsync',1096,'Talal tries to finish early',{Tayyab:'PickedUp'},{status:409,message:'Complete all passenger journeys first.'},'Tayyab gaari mein hai. Talal abhi overall journey complete nahin kar sakta.'),
  drop('tayyab','Tayyab',{Hamid:'Completed'}),
  event('finish',lifecycle,sql,lifecycle,'CompleteRideAsync',1115,'Talal completes the journey',{unfinishedPassengers:0,remainingStops:0},{status:200,message:'Journey complete',ride:'Completed'},'Talal ki alag command par final fare settle hota hai aur poori ride complete hoti hai.'),
]);
const saved={bookingId:701,bookingStatus:'Confirmed',pickupLocation:'Faizabad',seatNumbers:[1],lockedAmount:250};
story('story-recovery','06 · App band hui, booking wapas mili',[
  event('before',booking,client,booking,'GetByIdAsync',680,'Booking before restart',{user:'Hamid'},{before:saved},'Hamid ko pehle se confirmed booking nazar aati hai.'),
  event('reload',client,controller,controller,'GetMyBookings',64,'Fresh authenticated GET /api/bookings',{localBookingCache:[],actor:'Hamid'},{recoveredBookingId:701},'Simulator app dobara kholne ki misaal deta hai. Signed-in rider server se apni list dobara mangta hai.'),
  event('ownership',controller,booking,booking,'GetByIdAsync',596,'Read detail with participant check',{path:'/api/bookings/701',user:'Hamid'},{participant:true},'Booking ID milne par server driver ya isi rider ki shanakht check karta hai.'),
  event('restore',booking,client,booking,'GetByIdAsync',692,'Restore persisted details',{bookingId:701},{after:saved},'Pickup, seat aur locked fare persisted records se dobara milte hain.'),
]);
const uuid='550e8400-e29b-41d4-a716-446655440000';
story('story-retry','07 · Message pohanch gaya, jawab kho gaya',[
  event('send',client,chat,chat,'SendAsync',152,'Hamid sends one message',{rideId:41,bookingId:701,clientMessageId:uuid,text:'Main pickup point par hoon'},{attempt:1},'Message idempotency enabled hai. Hamid isi message ke liye aik UUID banata hai.'),
  event('persist',chat,sql,chat,'SendOnceAsync',249,'Commit message and notification',{recipient:'Talal'},{messageId:901,messages:1,notifications:1},'Message aur recipient ki notification aik transaction mein commit huay. Is misaal mein response phone tak nahin pohanchta.'),
  event('retry',chat,sql,chat,'FindRetryAsync',184,'Check the same sender and identifier',{attempt:2,clientMessageId:uuid,bookingId:701,text:'Main pickup point par hoon'},{samePayload:true},'Retry par sender, ride, booking, recipient aur text pehle record se milaye jate hain.'),
  event('return',chat,client,chat,'SendOnceAsync',206,'Return the committed message',{samePayload:true},{messageId:901,messages:1,notifications:1},'Hamid ko pehle wala message milta hai. Doosri notification paida nahin hoti.'),
]);
const branch=(id,phase)=>appendLeg(id,allMapScenarios.find(s=>s.id===id).steps,phase);
story('story-map-outage','08 · Naqsha chal raha hai, road route kyun nahin?',[
  ...branch('tile-archive','Talal · display tile from MBTiles'),
  ...branch('search-saddar','Talal · find Saddar in locations.db'),
  ...branch('route-unavailable','Talal · local OSRM unavailable'),
]);
// Waqt ke examples mein aik hi din aur aik hi time zone use hota hai.
function journeyStep(id,method,line,title,input,output,why,to=lifecycle){
  return event(id,lifecycle,to,lifecycle,method,line,title,input,output,why);
}
story('story-start-window','09 · Talal kitni jaldi ride shuru kar sakta hai?',[
  journeyStep('early','StartRideAsync',341,'08:54 · start too early',{departure:'09:00',earlyStartMinutes:5},{status:409,ride:'Scheduled',request:'Pending'},'Talal aik minute pehle aa gaya. 08:55 se pehle start ki ijazat nahin hai.',client),
  journeyStep('eligible','StartRideAsync',372,'08:55 · recheck selected vehicle and licence',{verifiedVehicle:true,approvedLicenceValidToday:true},{eligible:true},'Ab waqt theek hai. Isi driver ki gaari aur aaj ke din valid licence bhi check hotay hain.'),
  journeyStep('start','StartRideAsync',394,'Start ride and expire its pending requests',{owner:'Talal',pendingRider:'Tayyab'},{status:200,ride:'InProgress',request:'Expired',rideStartedEvents:1},'Kamyab start par isi ride ki pending request expire hoti hai. RideStarted event aik baar banta hai.',sql),
]);
story('story-boarding','10 · Hamid ko onboard kab mark kar sakte hain?',[
  journeyStep('early','PickupAsync',648,'Try boarding before arrival',{ride:'InProgress',booking:'Confirmed'},{status:409,Hamid:'Confirmed',pickupTime:null},'Hamid ki booking hai magar Talal ne abhi pickup par arrival record nahin ki.',client),
  journeyStep('arrive','ArriveAsync',618,'Talal reaches the next pickup',{nextStop:'Hamid pickup'},{status:200,Hamid:'Arrived',arrivalEvents:1},'Agla stop Hamid ka hai. Arrival record hone par ab boarding mumkin hai.',sql),
  journeyStep('board','PickupAsync',665,'Server records boarding time',{booking:'Arrived'},{Hamid:'PickedUp',pickupTime:'09:04',boardingEvents:1},'Talal boarding confirm karta hai. Server apni ghari ka waqt save karta hai.',sql),
  journeyStep('repeat','PickupAsync',642,'Repeat boarding with current version',{retry:true},{Hamid:'PickedUp',pickupTime:'09:04',boardingEvents:1},'Dobara tap par pehla pickup time aur event barqarar rehte hain.'),
]);
story('story-no-show','11 · Talal jaldi pohancha, intezar kab se shuru hoga?',[
  journeyStep('clock','NoShowAsync',856,'Choose the later time',{actualArrival:'08:57',scheduledPickup:'09:00',waitMinutes:5},{allowedAt:'09:05',Hamid:'Arrived'},'Talal teen minute pehle pohancha. Hamid ka intezar scheduled pickup se gina jata hai.'),
  journeyStep('wait','NoShowAsync',868,'09:04 · waiting period still open',{now:'09:04'},{status:409,Hamid:'Arrived',seatAssigned:true},'Abhi aik minute baqi hai. Hamid ki seat usi ke naam rehti hai.',client),
  journeyStep('finish','RemovePassengerAsync',1018,'09:05 · record passenger no-show',{pickedUp:false,acceptedRequest:true,lockedFare:true},{status:200,Hamid:'NoShow',request:'Cancelled',seatAssigned:false,currentAmount:0,ride:'InProgress'},'Ab Talal no-show record kar sakta hai. Hamid ki booking history rehti hai aur us ka current charge zero hota hai.',sql),
]);
story('story-cancel-seat','12 · Hamid ne rawangi se pehle booking cancel ki',[
  journeyStep('gate','CanCancelBooking',924,'Check departure and passenger state',{departure:'10:00',now:'09:30',ride:'Scheduled',booking:'Confirmed',pickupTime:null},{eligible:true},'Hamid ki ride ka waqt abhi baqi hai aur boarding nahin hui.'),
  journeyStep('release','RemovePassengerAsync',975,'Release only Hamid’s resources',{HamidSeat:1,TayyabSeat:2},{staged:{HamidSeat:null,TayyabSeat:2}},'Transaction mein sirf Hamid ki seat aur us ke stops release hotay hain. Tayyab ki seat 2 usi ke paas hai.',seats),
  journeyStep('cancel','RemovePassengerAsync',1020,'Successful cancellation outcome',{lockedFare:true,matchedPlan:true},{Hamid:'Cancelled',Tayyab:'Confirmed',currentAmount:0,request:'Cancelled',releasedSeats:[1]},'Kamyab cancellation ke baad booking history mojood rehti hai. Hamid ka charge zero hai.',sql),
  journeyStep('retry','CancelPassengerAsync',898,'Hamid retries the same cancellation',{booking:'Cancelled'},{releasedSeats:[1],releaseCount:1},'Dobara cancellation par seat release ka kaam doosri baar nahin hota.'),
]);
story('story-start-owner','13 · Ride kis ki hai aur screen kitni purani hai?',[
  journeyStep('owner','ChangeRideAsync',199,'Tayyab tries to start Talal’s ride',{actor:'Tayyab',owner:'Talal'},{status:404,ride:'Scheduled'},'Server owner check karta hai. Tayyab ko ride ki private details nahin milti.',client),
  journeyStep('version','ChangeRideAsync',211,'Talal sends a stale version',{actor:'Talal',expectedVersion:'older',storedVersion:'current'},{status:409,ride:'Scheduled'},'Talal owner hai magar us ki screen purani hai. Server usay refresh karne ka kehta hai.',client),
  journeyStep('fresh','StartRideAsync',381,'Retry after reading current version',{actor:'Talal',expectedVersion:'current',timeAndEligibilityChecksPassed:true},{status:200,ride:'InProgress',rideStartedEvents:1},'Fresh version aur baqi tamam checks pass hone par Talal ride shuru karta hai.',sql),
]);
export const rideStories=stories;

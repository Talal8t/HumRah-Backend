import { client, sql, now, packet, book, bookingController, site, readRows, insert, update,
  boundary, lockSteps, grantAfterWait } from './events.js';

const service = 'BookingService', controller = 'BookingController', context = 'customDbContext';
const seatService = 'SeatAllocationService', costService = 'CostFinalizationService';
const seats = (line, method) => site('Services/Booking/SeatAllocation/SeatAllocationService.cs', method, line);
const cost = (line, method) => site('Services/CostSharing/CostFinalization/CostFinalizationService.cs', method, line);
const rt = (line, method) => site('Services/Common/RealTime/RealtimeService.cs', method, line);
const beforeVersion = 'AAAAAAAAAAE=', afterVersion = 'AAAAAAAAAAI=';
const pickup = 'Saddar', dropoff = 'Faizabad';
const departure = '2030-05-20T09:00:00Z', pickupAt = '2030-05-20T09:15:00Z', dropAt = '2030-05-20T09:30:00Z';
const first = { user: 201, request: 501, plan: 401, fare: 601 };
const second = { user: 202, request: 502, plan: 402, fare: 602 };
const fare = 250, agreement = { 1: true };
const response = {
  bookingId: 701, requestId: 501, rideShareId: 105, tripPlanId: 401, driverUserId: 101, riderUserId: 201,
  bookingStatus: 'Confirmed', pickupLocation: pickup, dropoffLocation: dropoff, confirmedAt: now,
  scheduledPickupAt: pickupAt, pickupTime: null, dropoffTime: null, seatNumbers: [1],
  preferenceAgreement: agreement, estimatedAmount: fare, maximumAcceptedAmount: fare,
  lockedAmount: fare, currentAmount: fare, finalAmount: null, calculationStatus: 'Locked', currency: 'PKR', canCancel: true,
};

function fixture(riders) {
  return {
    User:[{UserId:101,FullName:'Talal',DriverVerified:true}, ...riders.map(r=>({UserId:r.user,FullName:r.user===201?'Hamid':'Tayyab'}))],
    EmergencyContact:[{ContactId:61,UserId:101,ContactName:'Demo contact',PhoneNumber:'[synthetic phone]',IsActive:true,IsPrimary:true}],
    Vehicle:[{VehicleId:31,UserId:101,VehicleType:'Car',PassengerCapacity:3,IsVerified:true,IsActive:true,DeletedAt:null}],
    DriverDocument:[{DocumentId:71,UserId:101,DocumentType:'LICENSE',VerificationStatus:'Approved',ExpiryDate:'2031-01-01'}],
    RideShare: [{ RideShareId: 105, DriverUserId: 101, GroupId: null, VehicleId: 31, RideStatus: 'Scheduled',
      Visibility:'Public', DepartureTime: departure, RowVersion: beforeVersion, JourneyCost: 1000, RouteDistanceKm: 10, DetourToleranceKm:2 }],
    RideSeat: [{ RideSeatId: 801, RideShareId: 105, SeatNumber: 1, BookingId: null }],
    RideRequest: riders.map(r => ({ RequestId: r.request, RideShareId: 105, TripPlanId: r.plan, RiderUserId: r.user,
      InitiatedByUserId: r.user, RequestedSeats: 1, LuggageBags: 0, PickupLocation: pickup, DropoffLocation: dropoff,
      PickupLatitude:33.60,PickupLongitude:73.05,DropoffLatitude:33.65,DropoffLongitude:73.08,
      PickupRouteKm: 5, DropoffRouteKm: 10, PreferenceAgreementJson: JSON.stringify(agreement), RequestStatus: 'Pending' })),
    RiderTripPlan: riders.map(r => ({ TripPlanId: r.plan, UserId: r.user, PlanStatus: 'Active', RequiredSeats: 1, LuggageBags:0,
      OriginLatitude:33.60,OriginLongitude:73.05,DestinationLatitude:33.65,DestinationLongitude:73.08,
      DepartureWindowStart:departure,DepartureWindowEnd:'2030-05-20T10:00:00Z',ExpiresAt:'2030-05-20T10:00:00Z' })),
    RideCostCalculation: riders.map(r => ({ CostCalculationId: r.fare, RequestId: r.request, CalculationStatus: 'Estimated',
      JourneyCostSnapshot: 1000, EstimatedAmount: fare, MaximumAcceptedAmount: fare, LockedAmount: null, CurrentAmount: fare })),
  };
}

function event(tx, ...args) {
  const step = packet(...args);
  step.tx = tx;
  return step;
}

function preflight(r, tx, version = beforeVersion) {
  const input = { rideRowVersion: version, acceptedPreferenceAgreement: agreement };
  return [
    event(tx, 'request', client, controller, bookingController(39), 'Submit booking acceptance',
      { path: `/api/bookings/requests/${r.request}/accept`, body: input }, { requestId: r.request, sub: 101 },
      'Talal driver hai. Woh rider ki bheji hui request ko apne account se accept karta hai.',
      'JWT ka sub integer hona chahiye. Driver rider ka maximum fare dobara nahin bhejta.', { preview: `POST · request #${r.request}` }),
    event(tx, 'delegate', controller, service, bookingController(48), 'Pass authenticated acceptance',
      { userId: 101, requestId: r.request, input }, { operation: 'AcceptRequestAsync', requestId: r.request },
      'Controller asli user ID aur route ki request ID booking service ko deta hai.',
      'Service ko 8-byte ride version aur kam az kam aik preference agreement chahiye.', { invokes:'BookingService.AcceptRequestAsync', preview: `userId 101 · requestId ${r.request}` }),
    event(tx, 'lookup', service, sql, book(106), 'Read request and ride reference', { requestId: r.request },
      { rideShareId: 105, groupId: null }, 'Lock se pehle service request se ride aur us ka group maloom karti hai.',
      'Request aur ride maujood hon. Is misaal mein group nahin hai.', { effects: [
        readRows('RideRequest', { RequestId: r.request }, ['RequestId','RideShareId','RequestStatus'], 1),
        readRows('RideShare', { RideShareId: 105 }, ['RideShareId','GroupId'], 1)] }),
    event(tx, 'reference', sql, service, book(124), 'Return request reference', { requestId: r.request, rideShareId: 105, groupId: null },
      { branch: 'public ride' }, 'In IDs se service transaction mein bilkul wohi ride dobara parh sakti hai.',
      'Is pehli read ke baad capacity ka faisla nahin hota.'),
  ];
}

function open(tx) {
  return boundary('begin', service, book(137), tx, 'begin', 'Booking, seat aur fare ke liye aik Serializable transaction shuru hoti hai.');
}

function lockedRead(r, tx, version) {
  return [
    event(tx, 'ride-lock', service, sql, book(744,'LockRideAsync'), 'Lock and reload the ride',
      { rideShareId: 105, hints: ['UPDLOCK','HOLDLOCK'] }, { rowVersion: version },
      'Ride ki row par update lock liya jata hai. SQL isay transaction ke khatam honay tak rakhta hai.',
      'Pehle coordinated lock mil chuka hai.', { effects: [{kind:'rowLock',resource:'RideShare #105'},readRows('RideShare',{RideShareId:105},['RideShareId','RowVersion','RideStatus'],1)] }),
    event(tx, 'fresh-request', sql, service, book(156), 'Return current ride and request',
      { rowVersion: version, requestId: r.request, requestStatus: 'Pending' }, { driverUserId:101, riderUserId:r.user, recipientId:101 },
      'Service rider, driver, request status aur access ko fresh data se check karti hai.',
      'Sirf recipient accept kar sakta hai. Phir saved aur submitted RowVersion milaye jate hain.', {
        effects: [readRows('RideRequest',{RequestId:r.request,RideShareId:105},['RequestStatus','RiderUserId','InitiatedByUserId'],1)] }),
  ];
}

function capacity(r, tx, count) {
  return [
    event(tx,'eligibility',service,sql,book(302),'Validate trip, driver and vehicle',
      { rideShareId:105, tripPlanId:r.plan }, { planStatus:'Active', driverEligible:true },
      'Future ride aur active plan ke saath driver, approved licence, emergency contact aur vehicle capacity check hote hain.',
      'Booking pehle se na ho, seat aur luggage plan se milen, pickup aur drop-off coordinates barabar hon.', {
        effects:[readRows('RiderTripPlan',{TripPlanId:r.plan,UserId:r.user},['PlanStatus','RequiredSeats'],1),
          readRows('RideBooking',{RequestId:r.request},['BookingId'],0),
          readRows('User',{UserId:101},['DriverVerified'],1),readRows('EmergencyContact',{UserId:101,IsActive:true},['ContactId'],1),
          readRows('Vehicle',{VehicleId:31,UserId:101,IsVerified:true,IsActive:true,DeletedAt:null},['PassengerCapacity'],1),
          readRows('DriverDocument',{UserId:101,DocumentType:'LICENSE',VerificationStatus:'Approved'},['ExpiryDate'],1)] }),
    event(tx,'ask-seats',service,seatService,book(328),'Ask for free seats',{rideId:105},{requiredSeats:1},
      'Service maujooda ride ke khaali seats ki tadaad mangti hai.', 'Ride version pehle hi mil chuka hai.',{invokes:'SeatAllocationService.GetAvailableSeatsAsync'}),
    event(tx,'count-seats',seatService,sql,seats(24,'GetAvailableSeatsAsync'),'Count unassigned ride seats',
      {rideShareId:105,bookingId:null},{availableSeats:count},'Sirf woh seats gini jati hain jin ka BookingId khaali hai.',
      'Count isi ride ki rows ka hai.', { effects:[readRows('RideSeat',{RideShareId:105,BookingId:null},['RideSeatId','BookingId','SeatNumber'],count)] }),
    event(tx,'seat-count',seatService,service,book(332),'Compare capacity with request',
      {availableSeats:count,requiredSeats:1},{canProceed:count>=1},
      count ? 'Aik seat khaali hai. Ab matching aur fare ki bari hai.' : 'Koi seat khaali nahin. Yeh request aage nahin ja sakti.',
      'availableSeats < requiredSeats par service HTTP 409 ka business exception deti hai.'),
  ];
}

function prepare(tx) {
  const newBooking = {RequestId:501,RideShareId:105,RiderUserId:201,BookingStatus:'Confirmed',ConfirmedAt:now,ScheduledPickupAt:pickupAt,PickupTime:null,DropoffTime:null};
  const stop = (type, place, km, time) => ({RideShareId:105,BookingId:701,LocationName:place,RouteKm:km,StopType:type,StopOrder:null,Latitude:type==='Pickup'?33.60:33.65,Longitude:type==='Pickup'?73.05:73.08,EstimatedArrivalTime:time});
  return [
    event(tx,'match',service,'RouteMatchingService',book(344),'Recheck route and agreement',
      {rideShareId:105,tripPlanId:401},{pickupRouteKm:5,dropOffRouteKm:10,estimatedAmount:fare,preferenceAgreement:agreement},
      'Matcher route aur fare ka naya hisaab deta hai. Service pehle se manzoor shuda preferences aur route positions milati hai.',
      'Match aur fare chahiye. Pickup se drop-off aage ho aur positions 0.001 km ki had mein hon.',{invokes:'RouteMatchingService.EvaluateAsync'}),
    event(tx,'ask-fare',service,costService,book(418),'Request fare lock',
      {requestId:501,estimatedAmount:fare},{maximumAcceptedAmount:fare},'Driver rider ki pehle se di hui razamandi par booking karta hai.',
      'Rider-initiated request ke liye driver maximumAcceptedAmount nahin badal sakta.',{invokes:'CostFinalizationService.LockAsync'}),
    event(tx,'track-fare',costService,context,cost(186,'LockAsync'),'Track locked fare',
      {requestId:501,latestEstimate:fare},{calculationStatus:'Locked',lockedAmount:fare},
      'Fare ki row EF mein tabdeel hoti hai. Abhi doosri transaction ko purani qeemat hi nazar aati hai.',
      'Status Estimated ho, journey cost wohi ho aur naya fare rider ke maximum se zyada na ho.', {
        effects:[update('RideCostCalculation',601,{CalculationStatus:'Locked',LockedAmount:fare,CurrentAmount:fare})] }),
    event(tx,'track-booking',service,context,book(447),'Track confirmed booking',
      {requestId:501,riderUserId:201},{bookingStatus:'Confirmed'},'EF aik nayi booking track karta hai. Pehli save par SQL identity milegi.',
      'Fare lock ke baad active ride aur plan dobara validate hote hain.', {effects:[insert('RideBooking',701,newBooking)]}),
    boundary('save-booking',service,book(450),tx,'save','SQL booking ki synthetic identity 701 deta hai. Booking aur fare abhi sirf isi transaction mein hain.'),
    event(tx,'allocate',service,seatService,book(455),'Allocate seat to booking',
      {rideId:105,bookingId:701,requiredSeats:1},{selection:'first free seat by SeatNumber, then RideSeatId'},
      'Nayi booking ID se seat allocator ko khaali seat dhoondne ke liye kaha jata hai.',
      'Open transaction aur isi ride ki Confirmed booking zaroori hain.',{invokes:'SeatAllocationService.AllocateAsync'}),
    event(tx,'pick-seat',seatService,sql,seats(84,'AllocateAsync'),'Read first eligible seat',
      {rideShareId:105,bookingId:null,requested:1},{rideSeatId:801,seatNumber:1},
      'Allocator booking, pehle ki allocation aur positive seat number check karta hai.',
      'Rows SeatNumber aur RideSeatId ke order mein chuni jati hain.', {effects:[
        readRows('RideBooking',{BookingId:701,RideShareId:105,BookingStatus:'Confirmed'},['BookingId'],1),
        readRows('RideSeat',{RideShareId:105,BookingId:null},['RideSeatId','SeatNumber'],1)]}),
    event(tx,'track-seat',seatService,context,seats(109,'AllocateAsync'),'Track seat assignment',
      {rideSeatId:801,bookingId:701},{seatNumbers:[1]},'Maujooda seat row ka BookingId badalta hai. Nayi seat row nahin banti.',
      'Required seats milne par hi allocator assignment track karta hai.', {effects:[update('RideSeat',801,{BookingId:701})]}),
    event(tx,'track-stops',service,context,book(973,'AddPassengerStops'),'Track pickup and drop-off',
      {bookingId:701,pickup,dropoff},{stopTypes:['Pickup','Dropoff']},'Rider ke dono stops isi booking aur ride se jurtay hain.',
      'Stops saved request ki jagah aur route position lete hain.', {effects:[
        insert('Stopover',901,stop('Pickup',pickup,5,pickupAt)),insert('Stopover',902,stop('Dropoff',dropoff,10,dropAt))]}),
    event(tx,'track-status',service,context,book(469),'Track request, trip and ride version',
      {requestId:501,tripPlanId:401},{requestStatus:'Accepted',planStatus:'Matched',otherPendingForThisPlan:0},
      'EF request aur plan update karta hai. TouchRide departure ko modified mark karta hai taa-ke SQL naya rowversion de.',
      'Doosre pending requests sirf isi trip plan ke hon to cancel hotay hain. Is misaal mein aisa koi request nahin.', {
        effects:[update('RideRequest',501,{RequestStatus:'Accepted'}),update('RiderTripPlan',401,{PlanStatus:'Matched'}),
          update('RideShare',105,{DepartureTime:departure})]}),
    // SQL generates the rowversion when the ride UPDATE is flushed.
    {...boundary('save-seats',service,book(491),tx,'save','Seat, stops, request aur ride update SQL tak pahunchte hain. Doosra user abhi inhen nahin dekh sakta.'),
      effects:[{kind:'save',generated:[{table:'RideShare',id:105,values:{RowVersion:afterVersion}}]}]},
    event(tx,'order-stops',service,'RemainingRideStops',book(496),'Order remaining stops',
      {rideId:105},{pickupOrder:1,dropoffOrder:2},'Stops route distance aur phir ID se tarteeb mein lagte hain.',
      'Har stop ko musalsal 1-based StopOrder milta hai.', {effects:[update('Stopover',901,{StopOrder:1}),update('Stopover',902,{StopOrder:2})]}),
    event(tx,'recalculate',service,costService,book(1108,'RecalculateCostsAsync'),'Recalculate rider contribution',
      {requestId:501,journeyCost:1000,sharedDistanceKm:5},{currentAmount:fare,lockedAmount:fare},
      '10 km ki ride mein Hamid aakhri 5 km driver ke saath hai. Us hissa ke 500 rupay do afraad mein taqseem hote hain.',
      'Current amount locked fare aur accepted maximum ki had mein rehta hai.', {
        effects:[update('RideCostCalculation',601,{CurrentAmount:fare,SharedDistanceKm:5,CapAdjustmentAmount:0,LastCalculatedAt:now})]}),
    boundary('save-costs',service,book(507),tx,'save','Stop order aur dobara nikala gaya fare transaction mein save hota hai.'),
    event(tx,'notify',service,'RideNotificationService',book(512),'Prepare participant notifications',
      {rideShareId:105,bookingId:701},{recipientIds:[101,201]},'Driver aur isi booking ke rider ke liye alag notification tayyar hoti hai.',
      'BookingConfirmedAsync alag user IDs leta hai.'),
    event(tx,'enqueue','RideNotificationService','NotificationService',
      site('Services/Common/Notifications/RideNotificationService.cs','BookingConfirmedAsync',79),'Enqueue booking confirmations',
      {bookingId:701,dedupKey:'booking:701:confirmed'},{deliveryStatus:'Pending'},
      'Har recipient ke liye transaction ke andar aik notification track hoti hai. Abhi koi SignalR message nahin gaya.',
      'EnqueueAsync local aur stored rows mein (UserId, DedupKey) dobara check karta hai.', {
        effects:[101,201].map((user,i)=>insert('Notification',1001+i,{UserId:user,RideShareId:105,BookingId:701,
          NotificationType:'BookingConfirmed',DeliveryStatus:'Pending',DedupKey:'booking:701:confirmed',IsRead:false})) }),
  ];
}

function success(tx) {
  return [
    boundary('save-notices',service,book(513),tx,'save','Dono notifications ki SQL writes ab transaction ke andar hain.'),
    boundary('commit',service,book(516),tx,'commit','Ab booking, seat, fare, stops aur notifications aik saath committed hain. SQL isi waqt locks chhor deta hai.'),
    event(tx,'realtime',service,'RealtimeService',book(521),'Request realtime updates',
      {bookingId:701},{resources:['Lifecycle','RideRequests']},'Commit ke baad service authorized recipients database se dobara nikalti hai.',
      'Lifecycle aur RideRequests ke recipient rules alag hain.',{invokes:'RealtimeService.BookingChangedAsync'}),
    ...['Lifecycle','RideRequests'].map(resource=>event(tx,'hint-'+resource,'RealtimeService','SignalR',rt(265,'PublishAsync'),'Send '+resource+' hint',
      {resource,serverTime:now},{event:'RealtimeChanged',recipientIds:[101,201]},
      'Sirf chunay huay users ko refresh ka ishara bheja jata hai. Is example mein yeh Talal aur Hamid hain.',
      'Clients.Users(ids) ko sirf resource aur server time milte hain. Delivery best effort hai.')),
    event(tx,'read-response',service,sql,book(575,'GetByIdAsync'),'Read committed booking details',
      {userId:101,bookingId:701},{bookingStatus:'Confirmed',seatNumbers:[1],lockedAmount:fare},
      'Service commit ke baad booking, ride, request, fare aur seats se response banati hai.',
      'Sirf owning driver ya booked rider ko details milti hain.', {effects:[
        readRows('RideBooking',{BookingId:701},['BookingId','BookingStatus'],1),
        readRows('RideSeat',{BookingId:701},['SeatNumber'],1),readRows('RideCostCalculation',{RequestId:501},['LockedAmount','CurrentAmount'],1)]}),
    event(tx,'dto',service,controller,book(642,'GetByIdAsync'),'Return BookingResponseDto',
      {bookingId:701},response,'Controller ko seat, fare aur cancellation ki ijazat ke saath booking DTO milta hai.',
      'CanCancel ke liye booking Confirmed, pickup khaali aur departure mustaqbil mein hona chahiye.'),
    event(tx,'ok',controller,client,bookingController(55),'HTTP 200 · booking confirmed',
      response,{status:200,body:response},'Talal ko booking #701 aur Hamid ki seat 1 nazar aati hai.',
      'Ok(booking) service ka tayyar kiya hua DTO wapas karta hai.',{preview:'BookingResponseDto · #701'}),
  ];
}

function rollback(tx, injected = false) {
  return {...boundary('rollback',service,book(136),tx,'rollback',
    'Transaction commit se pehle band hui. Pending SQL writes aur tracked rows sab khatam, aur lock release ho gaya.'),
    ...(injected ? { evidence:'ILLUSTRATIVE FAULT · SOURCE-SUPPORTED DISPOSAL / SIMULATED' } : {})};
}
function conflict(tx, line, message, persistenceError = false) {
  return event(tx,'conflict',controller,client,bookingController(line,'ExecuteAsync'),'HTTP 409 · '+(persistenceError?'write conflict':'acceptance rejected'),
    {exception:persistenceError?'DbUpdateException / SqlException 2601':'RideOperationException',message},
    {status:409,body:{message}},'Controller asal wajah ke mutabiq conflict response deta hai. Doosri booking ya seat paida nahin hoti.',
    'Error response controller ke isi catch block se nikalta hai.',{preview:'HTTP 409 · '+(persistenceError?'duplicate key':'business rule')});
}

function winnerStart(tx) {
  return [...lockedRead(first,tx,beforeVersion),...capacity(first,tx,1),...prepare(tx)];
}

const booking = {id:'booking',name:'Talal accepts Hamid’s booking',initial:fixture([first]),
  steps:[...preflight(first,'A'),open('A'),...lockSteps(service,book(141),'A'),...winnerStart('A'),...success('A')]};

const failure = {id:'rollback',name:'Booking rollback at notification save',initial:fixture([first]),
  steps:[...preflight(first,'A'),open('A'),...lockSteps(service,book(141),'A'),...winnerStart('A'),
    event('A','fault',service,sql,book(513),'Inject a notification write failure',
      {operation:'SaveChangesAsync',trackedNotifications:2},{exception:'DbUpdateException',sqlNumber:2601},
      'Yeh taleemi misaal akhri save par duplicate-key error daalti hai. Pehle bheji hui booking aur seat abhi committed nahin.',
      'Yeh inject kiya hua fault hai. Controller SQL duplicate-key 2601/2627 ko 409 banata hai.',
      {evidence:'ILLUSTRATIVE FAULT AT REAL SAVE POINT / SIMULATED'}),
    rollback('A',true),conflict('A',179,'A competing or duplicate booking operation occurred.',true)]};

const race = {id:'final-seat',name:'Hamid and Tayyab compete for the final seat',initial:fixture([first,second]),
  steps:[...preflight(first,'A'),...preflight(second,'B'),open('A'),...lockSteps(service,book(141),'A'),
    open('B'),...lockSteps(service,book(141),'B',true),...winnerStart('A'),...success('A'),
    grantAfterWait('B'),...lockedRead(second,'B',afterVersion),
    event('B','stale',service,service,book(258),'Reject stale ride preview',
      {rideRowVersion:beforeVersion,currentRowVersion:afterVersion},{status:409,message:'Ride has changed. Refresh the request preview.'},
      'Tayyab ki request ka purana version milta nahin. Pehli koshish seat count tak nahin pahunchti.',
      'RowVersion check capacity check se pehle hota hai.',{failureDecision:true}),
    rollback('B'),conflict('B',144,'Ride has changed. Refresh the request preview.'),
    ...preflight(second,'Retry',afterVersion),open('Retry'),...lockSteps(service,book(141),'Retry'),
    ...lockedRead(second,'Retry',afterVersion),...capacity(second,'Retry',0),
    rollback('Retry'),conflict('Retry',144,'Not enough available seats.')]};

// A step ID is stable even when another request is interleaved or the loser retries.
export const bookingScenarios = [booking,failure,race].map(s => ({
  ...s, steps:s.steps.map(e=>({...e,id:`${e.tx}.${e.id}`})),
}));

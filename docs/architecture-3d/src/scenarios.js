import { tileFlow } from './mapping/tiles.js';
import { bookingScenarios } from './booking-scenarios.js';
import { client, sql, now, hidden, packet, site, session, readRows, insert, update, boundary, lockSteps } from './events.js';
import { transactionAt, rowsFor } from './transaction.js';

const auth = 'AuthController', sessions = 'AuthSessionService', identity = 'HumrahIdentityDbContext';
const authSite = line => site('Controllers/AuthController.cs','Login',line);
const refreshSite = site('Controllers/AuthSessionsController.cs','Refresh',12);
const loginSite = line => site('Services/Authentication/Login/LoginService.cs','LoginAsync',line);
const sid = '00000000-0000-4000-8000-000000000201';
const expires = '2030-06-19T08:00:00Z', tokenExpiry = '2030-05-27T08:00:00Z';
const email = 'hamid@example.invalid';
const user = { UserId:201, Email:email, LockoutEnd:null };
const sessionRow = { UserId:201, CreatedAt:now, ExpiresAt:expires, DeviceLabel:'Demo phone', LastUsedAt:null, RevokedAt:null };
const initialHash = '[synthetic hash A]', nextHash = '[synthetic hash B]';
const tokenRow = { SessionId:sid, TokenHash:initialHash, CreatedAt:now, ExpiresAt:tokenExpiry, ConsumedAt:null, RevokedAt:null, RotatedFromTokenId:null };
const response = { userId:201, sessionId:sid, accessToken:hidden, refreshToken:hidden, tokenType:'Bearer', sessionExpiresAt:expires };

function authEnd(tx, controller, controllerSite, method, line) {
  const caller = session(line,method);
  return [
    packet('sign',sessions,'JwtTokenService',session(35,'Response'),'Prepare the token response',
      {userId:201,sessionId:sid,maximumExpiry:expires},{accessToken:hidden,tokenType:'Bearer'},
      'JWT mein user aur session ki pehchan hoti hai. Service jawab save aur commit se pehle tayyar karti hai.',
      'Expiry session ki expiry se aage nahin ja sakti.', {tx,preview:'JWT claims · sub 201 + sid'}),
    boundary('save',sessions,caller,tx,'save','EF tracked session aur token ki writes SQL tak bhejta hai. Abhi yeh isi transaction mein hain.'),
    boundary('commit',sessions,caller,tx,'commit','Session ki saari tabdeeliyan aik saath pakki hoti hain aur coordinated lock chhoot jata hai.'),
    packet('result',sessions,controller,caller,'Return the committed session',
      response,response,'Ab controller ko wohi tayyar kiya hua session response milta hai.',
      'Exception ki surat mein kamyab response wapas nahin jata.', {tx,preview:'Session response · user 201'}),
    packet('ok',controller,client,controllerSite,'HTTP 200 · session ready',
      response,{status:200,cacheControl:'no-store',body:response},'Hamid ka client session ka jawab leta hai. Credential ki asli value kahin dikhai nahin jati.',
      'Controller response ko no-store mark karta hai.',{tx,preview:'HTTP 200 · Bearer'}),
  ];
}

const login = { id:'login', name:'Hamid logs in and opens a session',initial:{User:[user]},steps:[
  packet('request',client,auth,authSite(122),'Submit login',{identifier:email,password:hidden,deviceLabel:'Demo phone'},
    {action:'Login'},'Hamid apni email aur password login endpoint ko bhejta hai.','Identifier aur password required hain.',{preview:'POST /api/Auth/login'}),
  packet('delegate',auth,'LoginService',authSite(125),'Verify supplied credentials',
    {identifier:email,password:hidden},{branch:'email'},'LoginService identifier trim karke email ka rasta chunti hai.',
    'Is misaal mein account email se milta hai.',{invokes:'LoginService.LoginAsync'}),
  packet('identity','LoginService','ASP.NET Core Identity',loginSite(36),'Find account by email',{identifier:email},{userId:201},
    'UserManager email se account dhoondta hai.','Account milna chahiye.',{effects:[readRows('User',{Email:email},['UserId','Email'],1)]}),
  packet('password','LoginService','ASP.NET Core Identity',loginSite(61),'Check password and lockout',
    {userId:201,password:hidden,lockoutOnFailure:true},{succeeded:true},'SignInManager password aur lockout policy check karta hai.',
    'Is synthetic account par lockout nahin hai aur password check kamyab hai.'),
  packet('verified','LoginService',auth,loginSite(70),'Return verified user ID',
    {succeeded:true,userId:201},{userId:201},'Kamyab check ke baad controller ko account ki ID milti hai.',
    'Ghalat credentials par isi jagah alag 401 response hota.'),
  packet('issue',auth,sessions,authSite(144),'Issue a device session',{userId:201,password:hidden,deviceLabel:'Demo phone'},
    {featureEnabled:true},'Session feature enabled hai, is liye controller IssueAsync call karta hai.',
    'UserId valid ho aur session feature enabled ho.',{tx:'Login',invokes:'AuthSessionService.IssueAsync'}),
  boundary('begin',sessions,session(39,'IssueAsync'),'Login','begin','Nayi device session ke liye Serializable transaction shuru hoti hai.'),
  ...lockSteps(sessions,session(39,'IssueAsync'),'Login'),
  packet('reload',sessions,'ASP.NET Core Identity',session(42,'IssueAsync'),'Recheck account under lock',
    {userId:201,password:hidden},{valid:true,lockedOut:false},'Service user reload karti hai aur password aur lockout dobara check karti hai.',
    'Pehli login check ke baad badla hua password ya lockout session banne se rokta hai.',
    {tx:'Login',effects:[readRows('User',{UserId:201},['UserId','LockoutEnd'],1)]}),
  packet('track',sessions,identity,session(45,'IssueAsync'),'Track session and refresh hash',
    {userId:201,deviceLabel:'Demo phone'},{sessionId:sid,sessionDays:30,refreshDays:7},
    'EF mein session aur refresh credential ka hash add hota hai. Raw credential SQL mein save nahin hota.',
    'Device label trim hota hai aur 100 characters tak ho sakta hai.',{tx:'Login',effects:[
      insert('AuthSession',sid,sessionRow),insert('AuthRefreshToken',801,tokenRow)]}),
  ...authEnd('Login',auth,authSite(144),'IssueAsync',47),
]};

const refreshedAt = '2030-05-21T08:00:00Z';
const refresh = {id:'refresh',name:'Hamid rotates a refresh token',initial:{
  AuthSession:[{SessionId:sid,...sessionRow}],AuthRefreshToken:[{RefreshTokenId:801,...tokenRow}]},steps:[
  packet('request',client,'AuthSessionsController',refreshSite,'Submit refresh credential',{refreshToken:hidden},
    {action:'Refresh'},'Hamid ka client purana refresh credential bhejta hai.','Yeh anonymous, rate-limited endpoint hai.',
    {preview:'POST /api/auth/refresh'}),
  packet('hash','AuthSessionsController',sessions,refreshSite,'Pass the refresh credential',
    {refreshToken:hidden},{lookup:'hash only'},'Service raw credential ko hash karke record dhoondti hai.',
    'Session feature enabled ho aur credential hash ho sake.',{tx:'Rotate',invokes:'AuthSessionService.RefreshAsync'}),
  boundary('begin',sessions,session(60,'RefreshAsync'),'Rotate','begin','Rotation ke liye aik nayi Serializable transaction shuru hoti hai.'),
  ...lockSteps(sessions,session(60,'RefreshAsync'),'Rotate'),
  packet('lookup',sessions,sql,session(61,'RefreshAsync'),'Look up token and session',
    {tokenHash:initialHash},{refreshTokenId:801,sessionId:sid},'Token hash se token milta hai aur us ki session ID se session parhi jati hai.',
    'Token milna chahiye. Session revoke ya expire na hui ho.', {tx:'Rotate',effects:[
      readRows('AuthRefreshToken',{TokenHash:initialHash},['TokenHash','SessionId','ConsumedAt','RevokedAt','ExpiresAt'],1),
      readRows('AuthSession',{SessionId:sid},['RevokedAt','ExpiresAt'],1)]}),
  packet('valid',sql,sessions,session(65,'RefreshAsync'),'Return active session and unused token',
    {consumedAt:null,revokedAt:null,expiresAt:tokenExpiry},{rotationAllowed:true},
    'Token abhi istemal nahin hua aur expiry se pehle hai. Reuse ki alag branch poori session revoke karti hai.',
    'Token ki expiry bhi check hoti hai. Yeh misaal kamyab rotation dikhati hai.',{tx:'Rotate'}),
  packet('rotate',sessions,identity,session(72,'RefreshAsync'),'Track consumption and replacement',
    {refreshTokenId:801,sessionId:sid},{replacementTokenId:802,rotatedFromTokenId:801},
    'Purane token par ConsumedAt aur session par LastUsedAt lagta hai. Naya hash purane token ki ID se jurtah hai.',
    'Replacement ki expiry 7 din aur session expiry mein se jo pehle ho woh hai.',{tx:'Rotate',effects:[
      update('AuthRefreshToken',801,{ConsumedAt:refreshedAt}),update('AuthSession',sid,{LastUsedAt:refreshedAt}),
      insert('AuthRefreshToken',802,{...tokenRow,TokenHash:nextHash,CreatedAt:refreshedAt,ExpiresAt:'2030-05-28T08:00:00Z',RotatedFromTokenId:801})]}),
  ...authEnd('Rotate','AuthSessionsController',refreshSite,'RefreshAsync',75),
]};

const tile=tileFlow();
export const scenarios=[login,bookingScenarios[0],refresh,tile,...bookingScenarios.slice(1)];
export { transactionAt };
// Legacy callers can still inspect the selected transaction's EF view.
export function stateAt(scenario,index) {
  return rowsFor(transactionAt(scenario,index),scenario.steps[index]?.tx,true);
}

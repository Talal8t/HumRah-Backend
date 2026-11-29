export const client = 'API Request Simulator';
export const sql = 'SQL Server';
export const coordinator = 'HumrahWriteCoordinator';
export const appLock = 'HumRah:CoordinatedWrites:v1';
export const hidden = '[redacted]';
export const now = '2030-05-20T08:00:00Z';

export const site = (file, method, line) => ({ method, source: `fyp_Humrah/${file}:${line}` });
export const book = (line, method = 'AcceptRequestAsync') => site('Services/Booking/BookingManagement/BookingService.cs', method, line);
export const bookingController = (line, method = 'AcceptRequest') => site('Controllers/BookingController.cs', method, line);
export const session = (line, method) => site('Services/Authentication/Sessions/AuthSessionService.cs', method, line);
const coordinatorSite = site('Infrastructure/HumrahWriteCoordinator.cs', 'AcquireAsync', 19);

export function packet(id, from, to, source, operation, input, output, explanation, validation, extra = {}) {
  return { id, from, to, ...source, operation, input, output, explanation, validation,
    evidence: 'SOURCE PATH · SYNTHETIC / SIMULATED', tx: null, effects: [], ...extra };
}
export const readRows = (table, where, columns, expectedCount) => ({ kind: 'read', table, where, columns, expectedCount });
export const insert = (table, id, values) => ({ kind: 'insert', table, id, values });
export const update = (table, id, values) => ({ kind: 'update', table, id, values });

export function boundary(id, service, where, tx, kind, reason) {
  const words = {
    begin: ['Begin transaction', { isolationLevel: 'Serializable' }, { transaction: tx, status: 'open' }, 'Har operation ki apni transaction hai.'],
    save: ['Flush tracked changes', { transaction: tx }, { savedInTransaction: true }, 'Pehle se track hui tabdeeliyan isi transaction ke andar SQL tak jati hain.'],
    commit: ['Commit transaction', { transaction: tx }, { committed: true, lockReleased: true }, 'Saari zaroori writes kamyab hone ke baad hi commit hota hai.'],
    rollback: ['Roll back on disposal', { transaction: tx, committed: false }, { rolledBack: true, lockReleased: true }, 'Exception ke baad using scope se nikalne par uncommitted transaction dispose hoti hai.'],
  };
  const [name, input, output, validation] = words[kind];
  return packet(id, service, sql, where, name, input, output, reason, validation, { tx, effects: [{ kind }] });
}

export function lockSteps(service, callerSite, tx, waiting = false) {
  return [
    packet('lock-call', service, coordinator, callerSite, 'Request write coordination', { transaction: tx },
      { resource: appLock }, 'Service shared lock helper ko bulati hai.', 'EF transaction khuli honi chahiye.', { tx, invokes:'HumrahWriteCoordinator.AcquireAsync' }),
    packet(waiting ? 'lock-wait' : 'lock-acquired', coordinator, sql, coordinatorSite,
      waiting ? 'Wait for the exclusive lock' : 'Acquire exclusive lock',
      { resource: appLock, mode: 'Exclusive', owner: 'Transaction', timeoutMs: 5000 },
      waiting ? { transaction: tx, waiting: true } : { transaction: tx, acquired: true },
      waiting ? 'Doosri acceptance pehli transaction ka lock chhootne tak rukti hai.' : 'Isi lock ke baad service naya data parh kar faisla karti hai.',
      'SQL lock ki muddat 5000 ms hai. Is example mein pehla kaam is se pehle poora hota hai.',
      { tx, effects: [{ kind: waiting ? 'wait' : 'acquire' }] }),
  ];
}

export function grantAfterWait(tx) {
  return packet('lock-granted', sql, coordinator, coordinatorSite, 'Grant waiting transaction the lock',
    { resource: appLock }, { transaction: tx, acquired: true }, 'Pehla lock chhoot gaya. Ab doosri transaction dobara ride parhegi.',
    'Ek waqt mein sirf aik owner hota hai.', { tx, effects: [{ kind: 'acquire' }] });
}

export function shortPayload(step) {
  if (step.preview) return step.preview;
  const [key, value] = Object.entries(step.input)[0] ?? Object.entries(step.output)[0] ?? [];
  return `${key} = ${typeof value === 'object' ? JSON.stringify(value) : value}`;
}

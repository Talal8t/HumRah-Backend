const copy = value => structuredClone(value);

// Only these inserts in the six examples receive their SQL identity at SaveChanges.
export const generatedKeys = new Set(['RideBooking','Stopover','Notification','AuthRefreshToken']);

export const keys = {
  BookingPickupEstimate: 'BookingId', User: 'UserId', RideShare: 'RideShareId', RideRequest: 'RequestId', RideBooking: 'BookingId',
  RiderTripPlan: 'TripPlanId', RideSeat: 'RideSeatId', RideCostCalculation: 'CostCalculationId',
  Stopover: 'StopoverId', Notification: 'NotificationId', AuthSession: 'SessionId',
  AuthRefreshToken: 'RefreshTokenId',
};

export function initialState(rows = {}) {
  return { committed: copy(rows), transactions: {}, owner: null, lockEvents: [],
    committedChanges: [], reads: [], last: null };
}

function requireState(condition, message) {
  if (!condition) throw new Error(message);
}

function applyRow(database, change) {
  const { table, id, after } = change;
  const rows = database[table] ??= [];
  const at = rows.findIndex(row => row[keys[table]] === id);
  if (after === null) rows.splice(at, 1);
  else if (at === -1) rows.push(copy(after));
  else rows[at] = copy(after);
}

// SQL reads see this transaction's flushed writes. EF can also see its tracked entities.
export function rowsFor(state, id, includeTracked = false) {
  const rows = copy(state.committed);
  const tx = state.transactions[id];
  if (tx?.status === 'open' || tx?.status === 'waiting') {
    for (const change of tx.written) applyRow(rows, change);
    if (includeTracked) for (const change of tx.tracked) applyRow(rows, change);
  }
  return rows;
}

function track(state, tx, effect) {
  const { table, id, values = {}, kind } = effect;
  const key = keys[table];
  requireState(key && id != null, 'A tracked row needs a supported table and explicit key');
  const generated = kind === 'insert' && generatedKeys.has(table);
  const trackingId = generated ? -id : id;
  const before = (rowsFor(state, tx.id, true)[table] ?? []).find(row => row[key] === id || row[key] === trackingId) ?? null;
  requireState(kind === 'insert' ? before === null : before !== null, `${kind} is invalid for ${table} #${id}`);
  requireState(!(key in values) || values[key] === id, 'Primary key cannot change');
  const after = kind === 'delete' ? null : { ...before, ...values, [key]: trackingId };
  const columns = kind === 'delete' ? Object.keys(before) : Object.keys(values);
  const change = { kind, table, id: trackingId, before: copy(before), after, columns };
  if (generated) change.generatedId = id;
  tx.tracked.push(change);
}

// A step is applied only on arrival. Replay from immutable fixtures makes reverse playback exact.
export function applyEffect(state, effect, id) {
  const tx = state.transactions[id];
  const { kind } = effect;
  state.last = { kind, id };
  if (kind === 'begin') {
    requireState(id && !tx, 'Transaction must start exactly once');
    state.transactions[id] = { id, status: 'open', tracked: [], written: [], discarded: [], rowLocks: [] };
    return;
  }
  if (kind === 'read') {
    const { table, where = {}, columns, expectedCount } = effect;
    const matches = (rowsFor(state, id)[table] ?? []).filter(row =>
      Object.entries(where).every(([field, value]) => row[field] === value));
    if (expectedCount !== undefined) requireState(matches.length === expectedCount, `Unexpected count in ${table}`);
    const result = matches.map(row => Object.fromEntries(columns.map(col => [col, row[col]])));
    state.reads.push({ id, table, where, columns, result });
    return;
  }
  requireState(tx && ['open', 'waiting'].includes(tx.status), `No open transaction for ${kind} (${id})`);
  if (kind === 'wait') {
    requireState(state.owner && state.owner !== id, 'Cannot wait for a free lock');
    tx.status = 'waiting';
    state.lockEvents.push({ kind: 'wait', id, owner: state.owner });
    return;
  }
  if (kind === 'rowLock') {
    requireState(state.owner === id, 'Ride lock follows the coordinated lock');
    tx.rowLocks.push(effect.resource);
    state.lockEvents.push({kind:'acquire row', id, resource:effect.resource});
    return;
  }
  if (kind === 'acquire') {
    requireState(!state.owner, 'Exclusive lock already held');
    state.owner = id;
    tx.status = 'open';
    state.lockEvents.push({ kind: 'acquire', id });
    return;
  }
  requireState(tx.status === 'open', 'Waiting transaction cannot write');
  if (['insert', 'update', 'delete'].includes(kind)) {
    requireState(state.owner === id, 'Coordinated write needs its transaction lock');
    track(state, tx, effect);
  } else if (kind === 'save') {
    for (const write of effect.generated ?? []) {
      const row = tx.tracked.find(change => change.table === write.table && change.id === write.id);
      requireState(row?.kind === 'update', 'Generated value requires a tracked update');
      Object.assign(row.after, write.values);
      row.columns.push(...Object.keys(write.values));
    }
    for (const change of tx.tracked) {
      if (change.generatedId !== undefined) {
        const key = keys[change.table];
        change.id = change.generatedId;
        change.after[key] = change.id;
        change.columns = [...new Set([...change.columns, key])];
        delete change.generatedId;
      }
      tx.written.push(change);
    }
    tx.tracked = [];
  } else if (kind === 'commit' || kind === 'rollback') {
    if (kind === 'commit') {
      requireState(tx.tracked.length === 0, 'SaveChanges must flush tracked rows before this commit');
      for (const change of tx.written) {
        applyRow(state.committed, change);
        state.committedChanges.push({ ...change, transaction: id });
      }
      tx.status = 'committed';
    } else {
      tx.discarded = [...tx.written, ...tx.tracked];
      tx.status = 'rolled back';
    }
    tx.tracked = [];
    tx.written = [];
    for (const resource of tx.rowLocks) state.lockEvents.push({kind:'release row', id, resource, reason:kind});
    tx.rowLocks = [];
    if (state.owner === id) {
      state.owner = null;
      state.lockEvents.push({ kind: 'release', id, reason: kind });
    }
  } else {
    throw new Error(`Unknown transaction action: ${kind}`);
  }
}

export function transactionAt(scenario, index) {
  const state = initialState(scenario.initial);
  for (const step of scenario.steps.slice(0, Math.max(0, index + 1))) {
    for (const effect of step.effects) applyEffect(state, effect, step.tx);
  }
  return state;
}

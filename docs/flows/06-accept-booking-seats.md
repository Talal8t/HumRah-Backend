# Whole-ride seat allocation

**Flutter.** A rider sends seat count and optional preferences. Pending requests carry no seat reservation. Acceptance returns assigned numbers only after commit.

**API and service.** SeatAllocationService chooses from an authoritative free-seat snapshot. Available preferences are used first; remaining seats are chosen by ascending number. A shortage yields no partial assignment. The acceptance API and EF Core transaction are implemented.

**SQL.** The live RideSeat table has no unique ride/seat index. The acceptance transaction uses an EF Core-generated parent update to serialize by RideShareId, verify request and available inventory under that lock, write booking, seats, stops, cost and event as one unit, and roll back on conflict. Its concurrent last-seat test runs in the dedicated SQL Server test catalog. Segmented seat reuse is deferred.

The acceptance transaction uses the same EF Core parent write mechanism and lock ordering as request mutations. Booking, seats, itinerary and locked quote must be saved together.

## Road feasibility before acceptance

Flutter currently has no acceptance integration. The backend BookingItineraryService evaluates one proposed pair of slots in the original stop list. It inserts pickup before drop-off, preserves existing stop order, uses OSRM leg times for arrival estimates, rejects detour distance over the driver limit and rejects existing stops that would miss a supplied latest arrival. The current OSRM preview caps the total at eight intermediate stops, so a candidate can add two to at most six existing stops. A same-location stop merge and capacity beyond that bound remain pending.

The service performs no SQL operations. The eventual EF acceptance transaction must reload the ride and its bookings, verify that the candidate was computed against the current rowversion, check the accepted quote and assign seats before committing. Choosing insertion slots and supplying durable arrival limits from accepted bookings are not yet connected.

The driver itinerary preview endpoint now loads the pending request and current stops through EF Core, projects the stops to select insertion slots, and evaluates the candidate through OSRM. It treats saved arrival times on booking-linked stops as latest allowed arrivals. It rechecks the ride version and request status before returning the preview. This operation does not allocate a seat, calculate a quote, or accept the booking. The chosen projection is a single candidate; alternate slot pairs and same-location stop merging remain pending.

## Driver acceptance

The driver submits POST /api/rides/{rideId}/requests/{requestId}/accept. The service recomputes the itinerary and fare outside its transaction, then claims the parent row through an EF Core update conditioned on the preview rowversion. In the transaction it verifies pending state, the rider-approved route, current seat inventory and combined luggage capacity. It writes a Confirmed booking, attaches seats, inserts pickup/drop-off and updates route geometry and ordered stops, locks the fare at the lower of the recalculated amount and the approved cap, marks the request Accepted and writes a RideEvent. Consumed positive extra distance is deducted from the remaining detour allowance. The existing booking stop deadlines and locked prices are preserved.

A valid repeat returns the existing booking. A changed approved route requires a fresh request and quote under the current immutable-approval workflow. Request approval does not reserve a seat. The dedicated SQL Server suite verifies booking writes, duplicate acceptance, a concurrent last-seat race and rollback after a failed event write. Live authenticated Flutter integration remains unverified.

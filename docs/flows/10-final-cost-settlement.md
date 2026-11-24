# Final cost settlement

## Contract and ownership

Flutter can show quote approval before travel using the existing fare-quote endpoint. After acceptance, use the booking settlement GET to distinguish estimated, approved maximum, locked and final amounts. Flutter is not wired to these APIs yet. Requests require a Bearer JWT.

| Route | GET | POST (no body) |
| --- | --- | --- |
| /api/bookings/{bookingId}/settlement | Booking fare for the booked rider or owning driver | Finalize an individually completed booking |
| /api/driver/rides/{rideId}/settlement | Stored ride settlement, owner only | After overall ride completion, finalize any outstanding eligible bookings and reconcile the journey |

200 returns rideId, optional bookingId, status, estimated, approvedMaximum, locked, finalAmount, eligibleJourneyCost, driverResidual, riderTotal, calculatedAt and segments, where applicable. Each segment exposes order, roadDistanceKm, eligibleCost, occupant count and number of the caller's booking seats. Rider booking responses omit other bookings' amounts and identities. Driver overall response is aggregate. Errors include 401 for an invalid subject, 404 for inaccessible resources and 409 for invalid states, missing/malformed fare data or an unsettled journey GET. Responses use no-store cache headers.

Example rider response excerpt

```json
{"rideId":42,"bookingId":17,"status":"Finalized","estimated":250.00,"approvedMaximum":250.00,"locked":250.00,"finalAmount":250.00,"eligibleJourneyCost":1000.00}
```

## Calculation

Use stored approved cumulative stop distances and total road distance. Validate ordered and distinct stop positions, paired pickup/drop-off stops, and exclusively assigned seats. Cancelled bookings do not occupy segments. A completed rider can settle while other accepted riders are still travelling or waiting, because their confirmed itinerary defines occupancy. Post-start cancellation is prohibited by the existing lifecycle rules.

- Allocate eligible journey cost times segment distance divided by total journey distance.
- Divide each segment's cost by the driver plus occupied seats on that segment. A rider party covers only its occupied legs.
- Accumulate decimal amounts by seat, round each seat down to PKR cents and sum by booking. The final booking amount is the lesser of this calculation and the locked fare, which must be at or below the accepted quote. Another rider's cancellation cannot raise the remaining rider's charge above the locked amount.
- Driver residual is eligible journey cost minus all stored final rider amounts. It includes rider rounding and cap adjustments. Detours carry no separate charge. No funds are collected or refunded by this calculation.

For a PKR 1,000 ride with two equal segments and one rider on the second segment, the first segment costs the driver PKR 500 and the second costs each participant PKR 250. Rider contribution is PKR 250; driver residual is PKR 750.

## Database and transactions

CostFinalizationService uses the existing EF parent-ride write lock to serialize settlement. RideCostCalculation stores FinalAmount, CurrentAmount, FinalizedAt and Finalized status. The approved and locked values and original SegmentBreakdownJson stay intact. RideEvent stores the new settlement snapshot. Driver aggregate and any remaining rider finalizations commit together. Retries return the existing snapshot with the original timestamp. Failed writes roll back the fare, event, and parent claim together. Existing lifecycle completion, rating and activity remain independent of clicking Settle.

```mermaid
sequenceDiagram
    Flutter->>API: POST settlement with JWT
    API->>Controller: Match resource and actor
    Controller->>Service: Finalize booking or ride
    Service->>EFCore: Begin, claim parent ride, read snapshot and state
    EFCore->>SQLServer: Lock ride and read cost, seats and stops
    alt Existing snapshot
        Service-->>Flutter: 200 original settlement
    else Completed and consistent
        Service->>Service: Allocate decimal contributions and apply caps
        Service->>EFCore: Save cost and events, commit
        EFCore->>SQLServer: Commit
        Service-->>Flutter: 200 final settlement
    else Invalid or failed
        Service->>EFCore: Roll back
    end
```

```mermaid
flowchart LR
    A[Approved journey cost] --> B[Divide by segment road distance]
    B --> C[Share among driver and occupied seats]
    C --> D[Round per seat and cap by locked fare]
    D --> E[Persist rider final amounts]
    E --> F[Subtract rider total from journey cost]
    F --> G[Persist driver residual]
```

## Two-account walkthrough

In the dedicated test environment, publish a PKR 1,000 ride with a verified driver/vehicle. Submit a rider request, preview the quote, approve it, then accept as driver. GET the booking settlement and verify Locked is present and FinalAmount is null. At departure start the ride, arrive, board and drop off the rider. POST booking settlement with the rider JWT, then complete the ride and POST the overall settlement with the driver JWT. Confirm the rider total plus driver residual equals the eligible journey cost and driver activity counts the completed ride. Repeat each settlement to confirm the timestamp is unchanged.

With two overlapping riders, try settling one after their drop-off while the other is still travelling. Verify each gets only their own financial details, and that final ride settlement waits for overall completion. Cancel a confirmed booking before departure and verify the cancelled booking cannot settle and the remaining rider's cap is unchanged.

[Actual test results and test environment limits](../testing/FEATURE-TEST-RESULTS.md)

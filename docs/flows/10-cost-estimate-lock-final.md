# Segment contribution

**Flutter.** Display the quote before confirmation and the final charge with the same breakdown after the ride. The accepted quote is a rider-specific ceiling. The estimate and final endpoints are pending.

**API and service.** CostAllocationService splits approved journey cost by road distance and divides each leg by its occupants, including the driver. A rider pays only for occupied legs. No separate detour charge or surge. Decimal arithmetic is retained through the segment breakdown. Rider totals are rounded down to cents, capped at the accepted quote in final mode, and the driver covers the residual. Final mode requires a quote for every included rider.

**SQL.** RideCostCalculation provides request-linked estimated, locked, maximum and final amounts plus a segment breakdown. Quote persistence and [final settlement](10-final-cost-settlement.md) are implemented.

## Quote preview and rider approval

Flutter should display the server quote and echo its version, route and amount only when the rider confirms. Flutter integration is pending. The service recalculates the itinerary and quote with OSRM before opening the EF Core transaction. Each seat counts as one occupant. The contribution is rounded down per occupant before totaling the rider party. The driver absorbs residual cents. The persisted breakdown uses itinerary-local occupant IDs. Existing booking stops and seat counts are used for overlap.

The EF transaction claims the parent ride conditioned on its rowversion and the pending rider-owned request, then inserts RideCostCalculation with the approved maximum and segment breakdown. Approval does not populate LockedAmount or change the request status. Driver acceptance rechecks the route, seat availability and stored cap in its own EF transaction.

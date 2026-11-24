# ERD and scaffold mapping

Compared HumRah_Organised_Master_ERD (2).drawio, HumRah_28_Tables_PK_FK_Only_Practice.sql and the scaffolded Models and Data/customDbContext.cs. Live columns, constraints and stored statuses remain unverified.

- RideRequest links to the rider and ride. RideBooking maps a composite request key. RideSeat and Stopover map booking and ride membership. The reference lacks a demonstrated unique ride/seat index.
- RideLiveStatus has a booking, ride and rider composite FK. The driver should have BookingId null, subject to live confirmation.
- RideCostCalculation links to RequestId. RideShare and RideCostCalculation map rowversion concurrency tokens.
- RiderTripPlan uses Origin/Destination names in the scaffold. Vehicle includes RegistrationAuthority. Check these against live SQL before persistence.
- G1 has no table reads or writes.

## Scaffolded scalar properties

A question mark denotes a nullable CLR type. These represent the scaffold, not a live catalog export.

| Entity | Properties |
|---|---|
| RideShare | int RideShareId, int? DriverUserId, int? VehicleId, int? GroupId, int? GroupScheduleId, string? Visibility, string? Origin, string? Destination, decimal? OriginLatitude, decimal? OriginLongitude, decimal? DestinationLatitude, decimal? DestinationLongitude, decimal? RouteDistanceKm, string? RouteGeometryJson, DateTime? DepartureTime, decimal? JourneyCost, string? RideStatus, byte[] RowVersion, short? LuggageCapacity, decimal? DetourToleranceKm, DateTime? CreatedAt |
| RiderTripPlan | int TripPlanId, int? UserId, string? Origin, string? Destination, decimal? OriginLatitude, decimal? OriginLongitude, decimal? DestinationLatitude, decimal? DestinationLongitude, DateTime? DepartureWindowStart, DateTime? DepartureWindowEnd, DateTime? ExpiresAt, int? RequiredSeats, short? LuggageBags, string? PlanStatus, DateTime? CreatedAt |
| RideRequest | int RequestId, int? RideShareId, int? RiderUserId, int? InitiatedByUserId, int? TripPlanId, string? PickupLocation, string? DropoffLocation, decimal? PickupLatitude, decimal? PickupLongitude, decimal? DropoffLatitude, decimal? DropoffLongitude, decimal? PickupRouteKm, decimal? DropoffRouteKm, int? RequestedSeats, short? LuggageBags, string? PreferenceAgreementJson, string? RequestStatus, DateTime? RequestedAt |
| RideBooking | int BookingId, int? RequestId, int? RideShareId, int? RiderUserId, string? BookingStatus, DateTime? ConfirmedAt, DateTime? ScheduledPickupAt, DateTime? PickupTime, DateTime? DropoffTime |
| RideSeat | int RideSeatId, int? RideShareId, int? SeatNumber, int? BookingId |
| Stopover | int StopoverId, int? RideShareId, int? BookingId, string? LocationName, decimal? Latitude, decimal? Longitude, int? StopOrder, decimal? RouteKm, string? StopType, DateTime? EstimatedArrivalTime |
| RideCostCalculation | int CostCalculationId, int? RequestId, string? CalculationStatus, decimal? JourneyCostSnapshot, decimal? EstimatedAmount, decimal? LockedAmount, decimal? MaximumAcceptedAmount, decimal? CurrentAmount, decimal? FinalAmount, decimal? SharedDistanceKm, decimal? EligibleDetourAmount, decimal? PlatformFeeAmount, decimal? CapAdjustmentAmount, string? SegmentBreakdownJson, DateTime? LastCalculatedAt, DateTime? FinalizedAt, byte[] RowVersion |
| RideLiveStatus | int LiveStatusId, int? RideShareId, int? UserId, int? BookingId, string? ParticipantRole, string? TravelStatus, decimal? Latitude, decimal? Longitude, decimal? LocationAccuracyMeters, short? HeadingDegrees, decimal? SpeedKmh, decimal? RouteProgressKm, DateTime? ExpectedReadyAt, bool? LocationSharingEnabled, DateTime? LocationCapturedAt, DateTime? LocationReceivedAt, DateTime? StatusChangedAt, DateTime? LastUpdatedAt, DateTime? TrackingEndedAt |
| RideEvent | int EventId, int? RideShareId, int? BookingId, int? UserId, string? EventType, string? EventDataJson, DateTime? OccurredAt |
| Vehicle | int VehicleId, int? UserId, string? Make, string? Model, short? ModelYear, string? Color, string? RegistrationNumber, string? RegistrationAuthority, int? PassengerCapacity, bool? IsVerified |
| BookingPickupEstimate | int BookingId, decimal? DriverDistanceToPickupKm, short? DriverEtaToPickupMinutes, DateTime? DriverEstimatedArrivalAt, decimal? RiderDistanceToPickupKm, short? RiderEtaToPickupMinutes, string? EstimateMethod, DateTime? DriverLocationCapturedAt, DateTime? RiderLocationCapturedAt, DateTime? CalculatedAt |
| User | int UserId, string? FullName, string? UserName, string? Gender, string? Email, string? PasswordHash, string? PhoneNumber, string? ProfileImageUrl, string? CurrentMode, bool? DriverVerified, DateTime? CreatedAt, string? NormalizedEmail, string? NormalizedUserName, bool EmailConfirmed, bool PhoneNumberConfirmed, string? SecurityStamp, string? ConcurrencyStamp, bool LockoutEnabled, DateTimeOffset? LockoutEnd, int AccessFailedCount |
| JourneyPreference | int JourneyPreferenceId, int? PreferenceId, int? RiderTripPlanId, int? RideShareId, bool? BooleanValue, int? NumberValue |

The 28-table **PK/FK Only Practice** script uses simple single-column references for BookingId and RequestId. The scaffold includes composite keys for booking/ride/rider relationships. These sources must not be treated as equivalent deployment schemas.

A second 28-table Downloads script, fyp_Humrah_Create_All_Tables.sql, includes the booking/ride/rider unique key also seen in the scaffold. It omits the scaffolded RegistrationAuthority column. Neither script establishes which schema is deployed.

Live inspection succeeded on the configured fyp_Humrah database under integrated authentication with VIEW DEFINITION permission. RideSeat has PK_RideSeat and no unique ride/seat index. Live catalog verification supersedes the earlier connection failure recorded in this audit.

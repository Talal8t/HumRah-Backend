# Rider and Driver mode API

The same authenticated account can select either mode, including Driver before verification. GET /api/profile/mode returns a mode property containing Rider, Driver or null for an account that has yet to choose. PUT /api/profile/mode takes `{"mode":"Driver"}` or `{"mode":"Rider"}` and returns 204. Values are normalized to their canonical spelling. Unsupported or missing values return 400, unauthenticated requests return 401 and an active journey can return 409.

The ProfileController uses the JWT subject and calls ProfileService. The service takes a transaction-owned update lock on the account row, returns immediately for the current mode, and checks active driver and passenger participation. A driver with an InProgress ride is active. Passengers in an InProgress ride are active while their booking state is Confirmed, Arrived or PickedUp. Completed, Cancelled and NoShow bookings do not block. Both scheduled and instant rides are stored as Scheduled before they start.

RideLifecycleService locks the ride first, reads the stable booking list and takes the same account locks in stable user ID order before changing RideStatus. The mode transaction holds the account lock while reading the ride and booking rows using normal committed reads. A mode write that acquires its lock first can commit before start. When start acquires the account lock first, a subsequent mode change sees InProgress and returns 409. Existing rider and driver commitments retain their authorization. New ride publishing still requires Driver mode and the existing eligibility checks. Existing ride edits and booking acceptance retain verification, vehicle, licence and ownership validation independently of the selected mode.

Mode changes write only User.CurrentMode. No request, invitation, booking, fare, preference, verification or ride rows are rewritten by a mode change.

[Batch 04 verification](../../tests/Reports/Batch04-CoreCarpooling-Verification.md) · [Batch 05 verification](../../tests/Reports/Batch05-Booking-Verification.md)

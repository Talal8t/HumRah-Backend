# Feature status

| Module | Status |
|---|---|
| Account/profile/verification/vehicles/activity/ratings | Existing |
| Route preview | Implemented; deterministic and HTTP fixture tests passed |
| Driver publish and owner lookup | Implemented; validation and graph tests passed; live writes not run |
| Rider discovery | Corridor search implemented; road feasibility and integration pending |
| Request submission, inbox, withdrawal and rejection | Implemented; controller and dedicated SQL authorization tests passed |
| Acceptance transaction | Implemented through EF Core; SQL Server persistence, idempotency, last-seat race and rollback tested in a dedicated catalog |
| Confirmed booking cancellation | Implemented; dedicated SQL seat release, retry and rollback tested |
| Journey lifecycle | Implemented; authorization, multiple riders, activity/rating and rollback verified in dedicated SQL fixtures |
| Seat selection and segment fares | Approved quote, locked fare and final settlement implemented; dedicated SQL and authenticated HTTP verified |
| HTTP GPS tracking, progress and ETA | Implemented; dedicated SQL and deterministic routing tests passed |
| Flutter core ride APIs | Pending |
| Groups, chat, notifications, safety enhancements, SignalR | Deferred |

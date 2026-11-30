# Publication, trip plans and signup locking evidence

Signup uses the existing enabled normalized-email and phone unique indexes. Registration HTTP tests recorded 26 PASS and 2 N/A. Three targeted SQL provider tests passed. See Locking-Signup-Stage.md for database proofs.

Publication takes User and optional Group keys. Editing also takes Ride and repeats driver validation inside the transaction. Both route through OSRM before starting a transaction. Trip-plan creation takes User. Update and cancellation add TripPlan for positive IDs, retaining existing not-found behavior for other IDs. The shared migration gate still coordinates these services with legacy callers.

The guarded isolated regression suite built successfully and recorded 104 PASS and 7 FAIL, with the same seven fixture or launcher failures already listed in Stage01-Locking-Regression.md. No new failure was observed. The run did not include an authenticated concurrent publication or edit test.

Public matching still executes within the request creation and booking acceptance transactions. Before using a snapshot, verify all mutable inputs, including the ride version, trip plan, applicable preferences, occupied seats, ordered stops and fare inputs. The legacy gate remains required while these and lifecycle, groups, tracking, messaging, safety and notification writes migrate.

Controlled recovery, notification ACK/expiry/retry, authenticated main-catalog load measurements and gate removal remain open. There were no main-database changes in this stage.

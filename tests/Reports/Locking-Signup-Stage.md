# Signup locking migration

Signup now relies on the existing SQL unique indexes for normalized email and stored phone. The pre-checks, normalization, error handling and atomic signup and emergency-contact transaction are retained. Live metadata on the isolated catalog confirmed that both unique indexes are enabled and filter out NULLs.

The restricted provider run passed 3 tests. The guarded Registration API suite produced 26 PASS and 2 N/A, with database verification. A concurrent duplicate returned 200 and 409 with a single persisted account and its contacts. The forced contact-save failure left no user behind. Registration evidence: Lecture61-1e1ac4491bbe48e8a9099c52a0c282ff.csv.

Publication and edit already invoke OSRM before the transaction. Public request creation and booking acceptance can still call matching inside their transactions. Group matching has a precomputed snapshot path, whose rechecks must cover mutable inputs before extending it to the public path. The global gate remains for ride, booking, lifecycle, group, tracking, messaging, safety and notification paths. The seven fixture prerequisites, controlled notification and SQL failure tests, and authenticated main API measurements remain open.

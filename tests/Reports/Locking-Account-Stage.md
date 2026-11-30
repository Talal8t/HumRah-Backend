# Account and vehicle locking

The verified main catalog, fyp_Humrah, reported AUTO_CLOSE ON before the approved change and OFF afterward. A follow-up read-only probe measured 16 nonpooled connections plus a small indexed-table read. All succeeded. Median was 6.48 ms and p95 was 90.16 ms. This main-catalog result has no matched before measurement. The isolated ON/OFF comparison remains in Locking-Session-Stage.md. No application records or schema were changed in the main database.

ProfileService, DriverVehicleService, DriverVehicleService.Management and DriverVerificationService now use the account User resource key. Existing transaction and row guards remain. The shared migration gate preserves mutual exclusion with legacy publication, lifecycle and signup paths.

The restricted isolated regression run reported 104 passed and 7 failed, with the same seven test identities as the baseline in Stage01-Locking-Regression.md. The seven are outstanding fixture or launch prerequisites. This run does not establish HTTP vehicle/publication race behaviour or explain historical timeouts.

Remaining work includes notification ACK, retries and expiry, signup coordination, ride publication, booking, lifecycle, groups, tracking, messaging, safety, OSRM transaction revalidation, gate removal, and controlled API SQL timeout/503 recovery and authenticated load measurement.

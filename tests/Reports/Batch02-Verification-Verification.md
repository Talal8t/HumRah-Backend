# Batch 02 — Verification verification

Synthetic PNG submissions validated eight required file parts, identity and licence fields, date and model year, passenger capacity and registration. SQL and storage checks verified an approved account, a verified vehicle and eight documents. Duplicate normalized registration originally raised HTTP 500 after rollback. The controller now maps only the registration unique-index violation to 409. The service still rolls back and removes generated files. Repeated verification is rejected. Approval remains the FYP simulation.

HTTP matrix status counts (PASS / FAIL / ERROR / BLOCKED / N/A): **25 / 0 / 0 / 0 / 0**. Targeted xUnit: 0 PASS.

| Scenario | Result | Expected | Actual | Extra assertion |
| --- | --- | --- | --- | --- |
| Anonymous submission | PASS | 401 | 401 | True |
| Missing CnicFront | PASS | 400 | 400 | True |
| Missing CnicBack | PASS | 400 | 400 | True |
| Missing IdentityPhoto | PASS | 400 | 400 | True |
| Missing DrivingLicenseImage | PASS | 400 | 400 | True |
| Missing VehicleRegistrationDocument | PASS | 400 | 400 | True |
| Missing VehicleFrontPhoto | PASS | 400 | 400 | True |
| Missing VehicleRearPhoto | PASS | 400 | 400 | True |
| Missing VehicleSidePhoto | PASS | 400 | 400 | True |
| Invalid CnicNumber | PASS | 400 | 400 | True |
| Invalid LicenseNumber | PASS | 400 | 400 | True |
| Invalid LicenseExpiryDate | PASS | 400 | 400 | True |
| Invalid PassengerCapacity | PASS | 400 | 400 | True |
| Invalid PassengerCapacity | PASS | 400 | 400 | True |
| Invalid RegistrationNumber | PASS | 400 | 400 | True |
| Invalid ModelYear | PASS | 400 | 400 | True |
| Invalid image signature | PASS | 400 | 400 | True |
| Invalid image format | PASS | 400 | 400 | True |
| Invalid image size | PASS | 400 | 400 | True |
| Rejected requests leave no rows or files | PASS | 0 | 0 | True |
| Valid approval and eight stored files | PASS | 200 | 200 | True |
| Verification status | PASS | 200 | 200 | True |
| Eight approved document kinds and licence expiry persist | PASS | 8 | 8 | True |
| Repeat verification | PASS | 409 | 409 | True |
| Duplicate registration rollback and file cleanup | PASS | 409 | 409 | True |

[Live run evidence](Batch02-03-20261127-173204-419.csv)

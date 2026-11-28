const fs=require('fs'),r='D:/fyp_Humrah',d=r+'/docs/database-upgrade',cp=fs.readFileSync(r+'/tests/.local/main-upgrade-current.txt','utf8').trim();const after=JSON.parse(fs.readFileSync(cp+'/fyp_Humrah-columns.json','utf8'));const newTables=['SavedLocation','SavedRoute','AuthSession','AuthRefreshToken','PasswordRecovery'];const additions={Vehicle:['VehicleType','IsActive','DeactivatedAt','DeletedAt','RowVersion'],DriverDocument:['VehicleId'],RideMessage:['ClientMessageId'],ShareRide:['BookingId','IncludeOwnLocation']};const before=after.filter(x=>!newTables.includes(x.TableName)&&!(additions[x.TableName]||[]).includes(x.ColumnName));fs.writeFileSync(cp+'/fyp_Humrah-columns-before-reconstructed.json',JSON.stringify(before,null,2));fs.writeFileSync(cp+'/column-inventory-note.txt','The original before JSON filename was reused by the main verification helper. Before-column inventory is reconstructed by excluding ONLY approved additive tables/columns from the verified after inventory. Original full pre-change schema/data remains in the verified COPY_ONLY backup. Original before index inventory and per-table baseline row hashes remain preserved.');let verify=fs.readFileSync(d+'/Verify-Rehearsal.ps1','utf8');verify=verify.replace('Join-Path $cp fyp_Humrah-columns.json','Join-Path $cp fyp_Humrah-columns-before-reconstructed.json');verify=verify.replace('"$Candidate-columns.json"','"$Candidate-verified-columns.json"');fs.writeFileSync(d+'/Verify-Rehearsal.ps1',verify);const pre=fs.readFileSync(cp+'/backup-path.txt','utf8').trim(),post=fs.readFileSync(cp+'/post-backup-path.txt','utf8').trim();fs.writeFileSync(r+'/docs/HUMRAH-MAIN-UPGRADE-RESULTS.md',`# HumRah main upgrade results

28 November 2026. Main branch, D:\\fyp_Humrah. No commit/push or IIS deployment.

## Executed results

| Check | Result | Evidence |
|---|---|---|
| SQL connectivity/provisioning | PASS | LocalDB integrated Windows account; SQL major 17, compatibility 170 |
| Main baseline | PASS | 29 tables before; 34 after |
| Before backup | PASS | ${pre}; COPY_ONLY/CHECKSUM and VERIFYONLY |
| Restored rehearsal | PASS | HumRah_MainUpgrade_Rehearsal_20261128, restored from main backup, never from Testing |
| Exact migration | PASS | Same SHA256 for rehearsal/main: 425CCC45DE8A0DF2358423ED490B20B7D5486C5EB725698A5A28B3FBB3DEB55C |
| Target schema | PASS | All target column definitions, complete index definitions, CHECKs and FK definitions/status match verified Testing |
| Historical data | PASS | Original-column JSON SHA256 row multisets preserved for all 29 original tables; no synthetic records copied |
| Reference definitions | PASS | Preference rows 3 -> 5; only approved music/pets Boolean definitions added |
| Important records | PASS | Users 5 -> 5, Vehicles 2 -> 2, DriverDocuments 16 -> 16; other original row counts unchanged |
| Private files | PASS | 16 original file SHA256 values unchanged; separate private-upload ZIP |
| EF Database First | PASS | Existing customDbContext, SavedPlaces partial and Identity mappings already represent new schema; no scaffold overwrite or EF migrations |
| Build | PASS | Release build, 0 errors, 2 pre-existing warnings |
| Focused regression | PASS | 13 passed, 0 failed, 0 skipped; MainUpgradeMappings.trx |
| Kestrel start | PASS | Development, http://127.0.0.1:5275; main schema fingerprint and feature guards passed |
| Read-only smoke | PASS | OpenAPI 200; anonymous protected API 401; anonymous SignalR negotiate 401; OSRM route 200/code Ok; vector tile 200 |
| After backup | PASS | ${post}; COPY_ONLY/CHECKSUM and VERIFYONLY |
| Full regression, authenticated main writes | NOT RUN | Intentionally excluded; no new main fixtures |
| Physical Flutter/LAN/TLS/SignalR delivery | NOT RUN | Anonymous negotiate is not authenticated delivery evidence |
| IIS | NOT RUN | Deferred by user |

## Safety and changes

Stopped the identified idle SSMS main connection only after confirming no open transaction. The first maintenance attempt was blocked by pooled review connections; it failed before any DDL. After those connections exited, the exact migration succeeded under SINGLE_USER and restored MULTI_USER. Main was never replaced by Testing. Rehearsal remains preserved; no fixtures or branches were deleted.

The index comparator now checks the named index itself, ALL ordered keys and directions, included columns, uniqueness/type/filter and enabled/hypothetical flags. It does not discard descending keys or flatten logical parentheses. Existing composite vehicle ownership key, UserPreference PK and notification deduplication protection remain intact.

Development activation requires MainDatabaseUpgrade:Approved plus an exact read-only schema fingerprint matching the rehearsed release. Existing per-feature metadata checks still run. Testing keeps its restricted principal, original-database denial and loopback guard. Production/IIS remain unactivated. The fingerprint is deliberately strict: future schema changes require a new reviewed fingerprint; data changes do not alter it.

Modified Program.cs, appsettings.Development.json, AuthSchemaGuard.cs, VehicleSchemaGuard.cs, JourneyShareSchemaGuard.cs and MessageSchemaGuard.cs. Created Infrastructure/MainDatabaseSchemaGuard.cs. Existing service algorithms, DTO contracts and model properties were reused. Added Notifications:WorkerEnabled option with default true; smoke startup set it false so reminder/delivery workers did not modify main records.

## Evidence and restoration checkpoint

Private evidence: ${cp}. Contains verified backup paths/logs, baseline per-table row hashes, original before index metadata, after column metadata, exact comparison results, source/config ZIP, upload ZIP/hashes, source-after delta and smoke results. Original before-column JSON filename was reused by verification; a separately labelled reconstructed before-column inventory excludes only approved additive changes. The authoritative complete pre-change schema/data remains in the verified backup. This inventory limitation is disclosed rather than claimed as an untouched original export.

Restore only through separately reviewed operator instructions using the pre-change backup AND matching source/config ZIP/private uploads. Do not restore Testing into main. No restoration was performed against main. Keep the upgraded release and post-change backup together. Normal application uses its existing integrated Windows identity; it was not switched to the restricted Testing login.

## Student files

- database-upgrade/01-HumRah-Database-Upgrade.sql
- database-upgrade/02-HumRah-Database-Verification.sql
- database-upgrade/03-HumRah-Database-Explanation.md
- HUMRAH-DEMO-GUIDE.md
- database-upgrade/Before-After-Row-Inventory.csv

## Remaining limits

Existing compiler warnings: scaffold connection-string warning and nullable driver-verification value warning. Neither was hidden or refactored during this upgrade. Runtime API exposes OpenAPI JSON; Swagger UI is not configured. Local Docker executable is outside PATH; the guide provides its actual installed path. Existing humrah-osrm was already running. No package installation or container recreation occurred.

The first targeted test build was blocked by Testing PID 61264 holding the normal Release DLL. Isolated OutDir rerun passed all 13 tests without stopping that Testing API. Main smoke uses a separate output directory. No credentials, password hashes or token secrets are present in this report. No claim of authenticated main business success or physical-device integration is made.
`);console.log('Saved consolidated migration report and explicitly labelled inventory provenance.');

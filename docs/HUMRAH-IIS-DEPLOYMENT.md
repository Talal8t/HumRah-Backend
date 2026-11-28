# IIS deployment guide — deployment NOT performed

Do not deploy this batch until the final acceptance report is PASS and an explicit production/main migration approval exists. Current completion guards allow Testing activation only; production cutover requires a reviewed schema-check release.

1. Preserve the existing verified IIS site, app pool identity, LAN binding and private storage paths. Take a fresh version-matched source/configuration/private uploads checkpoint and authorized main-database COPY_ONLY/CHECKSUM backup; verify identity/readability. No credentials belong in Git, commands or reports.
2. Review actual main schema against the migration proposal. Apply only approved upgrade scripts in a maintenance window; never copy fyp_Humrah_Test records, user secrets or test permissions. Preserve legacy verification/documents and all historical commitments.
3. Use the existing Deploy-HumRahIis.ps1 deployment procedure and backup directory. Do not recreate IIS or reinstall SQL Server. Stage/publish the correct ASP.NET Core .NET 10 build and preserve Production configuration and app-pool file permissions.
4. Deploy coordinated Flutter/session/message contracts before enabling relevant flags. Use a private production signing key, HTTPS trusted on the LAN, approved main application principal and equivalent fail-closed schema checks. Do not enable Testing credentials or weaken guards to obtain startup.
5. Verify anonymous protected requests return 401; valid session login/profile and vehicle/ride/booking/lifecycle/notification/file routes work; refresh rotation/logout/recovery and actual SignalR revocation work. Verify local OSRM/geocoding/tile resources and private files. Recycle only the intended app pool and repeat persistence checks.
6. Inspect fresh runtime errors and save the post-deployment checkpoint. Take a post-change backup after successful acceptance. If rollback is approved, restore the matching DB/source/config/private-upload set together; never overwrite original data through an unreviewed restore command.

Current task did not modify IIS or execute a main migration. Refer to HUMRAH-FINAL-ACCEPTANCE.md for unresolved acceptance checks.

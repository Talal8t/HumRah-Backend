# Driver preferences and emergency contacts

Driver preference non-empty saves remain BLOCKED. The existing DriverPreferenceCatalog consumes DRIVER_MUSIC_ALLOWED and DRIVER_PETS_ALLOWED. Neither is present in the live reference catalog. The idempotent seed draft proposes Boolean values and keeps those exact codes. No definitions were inserted.

## Emergency-contact change

Signup and profile now use the existing Pakistani mobile validation rule. Valid new/edited numbers use +92 form. Equivalent representations conflict, three contacts are allowed, and first-primary and mandatory-contact behavior stays intact. Profile add/edit remains under the existing account lock and uses the same normalizer for stored legacy comparisons. Existing malformed records and over-limit accounts are left as stored.

At preflight, the isolated catalog had 329 active rows, six malformed numbers, zero equivalent-number duplicate groups and three accounts over the contact limit under the aggregate SQL classifier. These were synthetic/legacy rows in the isolated catalog. No contact identifiers or raw phone values were exported.

The old signup limit and malformed-profile gap were identified from existing source and historical evidence. The rule and testing expectations were changed together. The earlier 30-character input boundary fixture now uses a supported mobile value with leading or trailing spacing instead of arbitrary digits.

## Executed evidence

- 20 focused SignupBusinessLogic xUnit cases passed, including malformed contact, equivalent duplicate and a fourth signup contact.
- The full registration regression passed 26 applicable cases with two username scenarios N/A, including hash verification, signup race and SQL rollback.
- The contact HTTP regression passed 14 checks on the first implementation, including malformed values, contact limit and concurrent primary/contact writes. On the final shared-normalizer build, all 14 contact HTTP checks passed again. Six additional signup and profile HTTP/SQL assertions passed, including a valid three-contact mixed-format signup, malformed and duplicate edits, and preservation of the original primary contact. Final targeted totals were 20 PASS, 0 FAIL, 0 ERROR. Driver preference remains BLOCKED.

Changed application files: SignupBusinessLogic.cs, SignupService.cs, ProfileService.cs, AddEmergencyContactDto.cs and the new PakistaniEmergencyPhoneAttribute.cs. Changed test files: Registration.Cases.ps1, Batch01-AccountManagement.ps1, SignupBusinessLogicTests.cs and the targeted RemainingFeatures-Contacts.ps1 runner.

[Driver preference seed for approval](../Sql/05-ProposedDriverPreferenceSeed.sql) · [Read-only preflight](../Sql/12-RemainingFeaturesReadOnlyPreflight.sql)

[Registration CSV](Lecture61-7416939e6465424990fb8179ff99c53f.csv) · [New policy assertions](RemainingContacts-20261128-072625.csv) · [Final contact regression](Batch01-20261128-072709-048.csv).

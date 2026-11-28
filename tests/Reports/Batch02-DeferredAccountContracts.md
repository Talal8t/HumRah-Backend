# Driver preference seed and deferred account contracts

Lecture 60 copied only the three approved existing global preference definitions. Neither the approved seed nor the checked-in SQL defines a Driver preference. DriverPreferenceCatalog allowlists DRIVER_MUSIC_ALLOWED and DRIVER_PETS_ALLOWED. The existing service handles Boolean and Number definitions generically. The two proposed Boolean associations and display labels in the guarded SQL draft require approval before execution. Existing reference rows are left alone.

## Emergency-contact phone policy for approval

Signup and profile both require a nonblank contact phone and cap it at 30 characters. Both trim, but currently accept arbitrary nonblank text. Profile compares stored contact phone strings and uses a three-active-contact limit, while signup does not apply that same limit. Proposed rule: allow locally formatted Pakistani mobile and landline numbers, normalize permitted separators and local/international prefixes to a single stored form, reject non-number characters and invalid lengths, and compare canonical values when checking duplicates. Confirm landline/international support and whether the three-contact cap applies during signup before implementing. Existing stored numbers need a compatibility plan.

## Mode-switch API contract for approval

Propose PUT /api/profile/mode with a mode enum Rider or Driver, authenticated from the JWT subject and updating only the existing account's CurrentMode. Return 204 for a successful switch or current-mode repeat, 400 for unsupported mode and 409 if switching would abandon the user's in-progress journey or onboard booking. Driver mode may remain available for verification setup while publishing continues to require the existing verified driver, verified vehicle and emergency contact checks. Agree which persisted ride and booking states should block switching before coding. Use an EF transaction sharing lifecycle concurrency protection. No endpoint or migration was added.

## Approved mode API follow-up

The Rider/Driver rule was later approved and implemented. The proposal above records the earlier checkpoint. The current policy and verified API are documented in [Rider and Driver mode API](../../docs/flows/profile-mode-switching.md). The preference seed and emergency-contact phone proposals remain separate.

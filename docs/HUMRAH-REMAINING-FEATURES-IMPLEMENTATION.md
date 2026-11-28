# HumRah remaining backend implementation

Work on main uses fyp_Humrah_Test. Emergency contacts now share the existing Pakistani mobile normalization rule, store new or edited valid numbers canonically, reject equivalent duplicates and enforce the signup three-contact limit. Profile mutations retain account locking and first-primary and minimum-one behavior. Legacy records were left as stored.

| Feature | Status |
| --- | --- |
| Offline recovery, refresh and sessions | BLOCKED pending approved tables |
| Multi-vehicle, documents, removal and reactivation | BLOCKED pending owner-safe columns and agreed legacy classifications |
| Saved locations and routes | BLOCKED pending approved tables |
| Driver preferences | Existing endpoints remain. Nonempty saves BLOCKED by missing catalog definitions and seed approval |
| Message idempotency | BLOCKED pending approved UUID column and unique index |

[Database review](HUMRAH-DATABASE-CHANGE-LOG.md) · [API and Flutter notes](HUMRAH-API-CHANGE-LOG.md)

# HumRah setup verification

Record PASS, FAIL, BLOCKED or NOT RUN with sanitized evidence.

| Check | Result | Evidence |
|---|---|---|
| Test schema, keys, indexes, defaults, checks, triggers and reference rows | | |
| Test database principal and both EF contexts | | |
| Isolated signing key and private storage | | |
| Test process PID and loopback-only listener | | |
| Read-only datasets and local OSRM | | |
| Targeted xUnit setup discovery | | |
| Protected GET without JWT | | |

Never record credentials, JWTs, request/response bodies or connection strings.

# Final three HumRah acceptance checks · 30 November 2026

Fresh synthetic driver and vehicles were prepared through the guarded isolated API and used in a separate fixture file. The 43 setup checks and all 10 concurrency checks passed. Publication and vehicle deactivation serialized safely. Journey start and vehicle removal preserved the active commitment. See FinalVehicle-20261130-052510.csv and FinalVehicleConcurrency-20261130-052545.csv.

Terminal notification expiry passed 3/3 on the isolated API. The synthetic notice reached Failed after five attempts and was not claimed again. Shortened notification timings were test-process environment variables. An initial invalid timing configuration was rejected at startup and corrected without changing validation. See DemoNotificationExpiry-20261130-052509.csv.

DelayedPublicRouteTests passed 2/2. The deterministic task gate simulates a route result returning after stop order changes. The production replay guard rejects changed ordered inputs with 409 and accepts the original answer for unchanged inputs. This is a service-level regression. It does not exercise a live delayed OSRM request racing against a persisted edit over HTTP.

TestEnvironmentGuard reports SQL error number and the known phase in the Testing startup failure. It keeps raw SQL exception messages out of the thrown message. The USB Development profile built and started, with HTTP 401 from the anonymous protected readiness probe on 127.0.0.1:5275. It remains running. The isolated Testing API was stopped. No database configuration, schema, authentication, sessions, or business rules changed.

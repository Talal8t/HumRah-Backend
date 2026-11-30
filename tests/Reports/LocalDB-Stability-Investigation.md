# LocalDB stability investigation · 30 November 2026

The running LocalDB instance was MSSQLLocalDB 17.0.4025.3. The standalone console probe used Microsoft.Data.SqlClient 6.1.7, the exact application provider version. It did not invoke the API, EF Core or any business workflow. The user asked to keep the existing ASP.NET Core process running, so all measurements are API-on and a causal contribution from that process is still possible.

## Controlled comparison

Each cell used 24 attempts and an identical restricted connection and query. Values are median/p95 connection-open milliseconds for successful samples. No command or connection timeouts were increased.

| Provider / test setting | Pooled, 1 worker | Pooled, 8 workers | Nonpooled, 1 worker | Nonpooled, 8 workers |
| --- | --- | --- | --- | --- |
| System.Data.SqlClient, ON | 0.14/0.37 | 19.51/535.15 | 712.34/1031.47 | 996.01/1465.85 |
| System.Data.SqlClient, OFF | 0.11/1.08 | 1.33/850.11 | 568.16/814.73 | 851.27/901.42 |
| Microsoft.Data.SqlClient, ON | 0/24 successful | 0.03/2372.35 | 602.94/899.12 | 1314.74/3576.14 |
| Microsoft.Data.SqlClient, OFF | 0.02/0.88 | 0.05/2698.25 | 824.52/885.49 | 1198.38/1301.44 |

Cells with percentiles passed 24/24. The 24 pooled sequential Microsoft failures shared the exact same SQL -2 signature: pre-login initialization 274 ms, handshake 29 ms, login initialization 4 ms, authentication 12 ms, post-login completion 4014 ms. Identical failures in one pool can reflect its cached login error. This should not be counted as 24 independent handshakes. No pool-acquisition, pre-login or authentication timeout was captured. Total attempts: 384, successful: 360. Test AUTO_CLOSE was restored to ON after comparisons. Main AUTO_CLOSE remained OFF.

## Host and server evidence

A responsive SQL snapshot showed eight schedulers, zero runnable tasks and zero queued work on each, 640 configured maximum workers, and both SQL memory-low flags clear. THREADPOOL was 1,050,930 ms cumulatively. These figures do not describe conditions at the failing connection. A Windows sample saw CPU at 51%, 886 MB available and 837 pages per second. A separate snapshot saw about 2 GB free physical memory and about 26 GB and 118 GB free on C and D. Host paging is a candidate, not a correlated cause. SQL virtual-file counters were available for the main catalog and were cumulative.

The active LocalDB error log contained 156 starts for the test catalog and 119 for the main catalog across its retained period. Windows Application had two SQLLocalDB 262 instance registry access errors, 184 .NET Runtime warning/error events, six messages matching connection-open timeout and 25 matching execution timeout across providers, and one .NET Runtime 1026. The registry errors were not correlated to the probe. The System event scan found no matching warning/error providers in the selected disk, storage and resource-exhaustion filter. No SQL Server Express service was discovered.

The application registers scoped DbContexts. The notification worker creates and disposes separate scopes for reminders, claim, delivery-state update and expiry. Existing test failures can occur while the provider opens a connection, before an HTTP request or EF SQL command. No evidence demonstrated a connection leak or exhausted application pool. No causal CPU or disk sample was collected at the first failed open.

## Reproduction and next decision

Run Measure-LocalDbConnections.ps1 under PowerShell 7 from the repository root for System.Data.SqlClient. The standalone exact-provider project is in tests/.local/LocalDbProbe. Load the existing restricted connection into HUMRAH_TEST_CONNECTION from the encrypted fixture and run dotnet run --project tests/.local/LocalDbProbe/LocalDbProbe.csproj. Do not print the environment value.

The observed failure is a post-login connection-open stall outside the request code. The trigger within LocalDB, the host or the provider remains unconfirmed. Repeat the exact-provider matrix in longer windows, including a separately scheduled API-off run, capturing SQL and Windows resource deltas aligned with the first failed open. If stalls recur, compare a guarded isolated copy on a normal Express instance with the same provider, credentials policy, workload and AUTO_CLOSE setting. No Express installation, restore or migration was performed.

The luggage fixture is expired. The isolated catalog contained zero eligible future verified synthetic rides and zero active future single-seat synthetic plans. Regeneration through the test API and further acceptance runs remain pending until reliable connectivity is established. No application code or main records, schema or settings changed during this investigation.


## Extended exact-provider run · 30 November 2026

Each cell used 96 successful or failed restricted opens with the API running. Values are connection-open p95 milliseconds. Every cell passed 96/96 except 6.1.7, OFF, nonpooled, one worker, which passed 95/96.

| Pool mode | Workers | 6.1.7 ON | 6.1.7 OFF | 6.1.8 ON |
| --- | ---: | ---: | ---: | ---: |
| Auto | 1 | 0.08 | 0.03 | 0.03 |
| Auto | 8 | 1248.27 | 803.19 | 1250.95 |
| AlwaysBlock | 1 | 0.02 | 0.03 | 0.03 |
| AlwaysBlock | 8 | 800.78 | 862.71 | 1086.13 |
| NeverBlock | 1 | 0.01 | 0.02 | 0.04 |
| NeverBlock | 8 | 1104.04 | 970.04 | 888.19 |
| Pool disabled | 1 | 399.26 | 521.65 | 449.41 |
| Pool disabled | 8 | 573.53 | 644.68 | 618.81 |

6.1.7 completed 1535/1536. The isolated 6.1.8 probe completed 768/768, matched to the 6.1.7 ON run which also passed 768/768. This does not establish a patch benefit. The HumRah provider was unchanged. The isolated catalog's original AUTO_CLOSE ON was restored.

Physical failure at 2026-11-30 10:00:20.523 PKT. With the pool disabled it was an independent physical connection open. SQL -2, elapsed 4043 ms, pre-login initialization 1 ms, handshake 0 ms, login initialization 0 ms, authentication 0 ms, post-login completion 4021 ms. This rules out pool error caching and AUTO_CLOSE as necessary conditions. The nearest Windows sample was 0.314 seconds later: CPU 22%, available RAM 1896 MB, paging 533 pages/s, disk queue 0, 38 transfers/s, SQL working set 101 MiB and private memory 446 MiB. A sample 1.23 seconds beforehand showed CPU 38%, RAM 1889 MB, paging 0 and queue 0. The SQL DMV read later showed zero queued or runnable worker tasks and no SQL low-memory flag. Exact failure-time disk service latency and SQL request state were not captured. During the later patch run aggregate disk transfer latency ranged 0.724–39.008 ms.

The process census measured working/private MiB: Visual Studio 444/1196, Gradle daemon 864/1684, SQL Server 112/494, backend 104/56, WSL VM 161/2842. Android Studio UI process was absent. Largest Docker backend process 119/183, and OSRM reported 1.682 GiB inside Docker, which overlaps the VM footprint. Current registry roots were readable. Historical registry errors remain uncorrelated. The LocalDB log showed a burst of 15 test catalog starts in one minute on 29 November 2026 at 23:54 PKT.

Extended probes are in tests/.local/LocalDbProbe and tests/.local/LocalDbPatchProbe. Pass 96 as the console argument. The approved API-off window remains outstanding. Keep existing main pooling and AUTO_CLOSE OFF for the simplest demo candidate and reduce unrelated machine load during rehearsal. Compare an isolated Express copy if physical stalls recur. No installation, production dependency change or main migration was performed. See LocalDB-Express-Rehearsal.md.

References: [Microsoft pooling behavior](https://learn.microsoft.com/en-us/sql/connect/ado-net/sql-server-connection-pooling?view=sql-server-ver17), [SqlClient 6.1 servicing release](https://www.nuget.org/packages/Microsoft.Data.SqlClient/6.1.8).


## Approved API-off and reduced-load comparison

Both providers used the same local test connection, test AUTO_CLOSE ON, 32 attempts in each of eight cells, and an identical read-only query with restricted login verification. Cells were pooled Auto, AlwaysBlock, NeverBlock and nonpooled, each at one and eight workers. API-on, API-off, and API-off with the high-memory Gradle daemon stopped each passed 512/512, totaling 1536 successful opens. This is a sequential comparison across time windows. No failure was available for event correlation.

| Window | Available RAM snapshot | 6.1.7 pooled Auto 8 p95 | 6.1.8 pooled Auto 8 p95 | 6.1.7 nonpooled 8 p95 | 6.1.8 nonpooled 8 p95 |
| --- | ---: | ---: | ---: | ---: | ---: |
| API on | 1471 MB | 1201.76 ms | 1339.00 ms | 561.33 ms | 770.73 ms |
| API off | 1601 MB at start | 1155.52 ms | 1278.44 ms | 828.84 ms | 676.09 ms |
| API off, Gradle stopped | 1966 MB at start | 1245.50 ms | 1577.06 ms | 590.24 ms | 596.70 ms |

Paging was 13,123 pages/s at the API-off start, 0 to 61 pages/s in later samples, and 62 pages/s at the reduced-load start. This variability means the RAM snapshots do not isolate memory as a causal variable. Neither provider, API state nor reduced load produced a consistent latency benefit. The earlier independent nonpooled physical timeout still stands. Keep the current provider and default pooling and rehearse with spare memory. The main catalog remained AUTO_CLOSE OFF, and the isolated test catalog remained ON. No application code, database records, schema, or configuration changed in this comparison. The approved backend shutdown left the backend stopped.

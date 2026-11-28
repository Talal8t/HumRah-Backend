# Batch 03 — Tiles verification

Real Pakistan vector tiles and local MapLibre, style, glyph and sprite assets were served through the Testing API. The MBTiles SQLite metadata reported pbf and zoom 0–14. A read-only sample of 1,000 tile blobs had gzip magic bytes. The controller conditionally emits gzip based on bytes and xUnit verified raw and gzip cases and concurrent XYZ-to-TMS lookups. The style initially contained three pinned loopback templates. Root-relative templates and the map page request transform keep resources on the current origin. This is HTTP and static dependency evidence. Browser request capture, actual LAN access from another device and Flutter rendering were not run.

HTTP matrix status counts (PASS / FAIL / ERROR / BLOCKED / N/A): **18 / 0 / 0 / 0 / 0**. Targeted xUnit: 3 PASS.

| Scenario | Result | Expected | Actual | Extra assertion |
| --- | --- | --- | --- | --- |
| Local asset /maps/index.html | PASS | 200 | 200 | True |
| Local asset /maps/lib/maplibre-gl.js | PASS | 200 | 200 | True |
| Local asset /maps/lib/maplibre-gl.css | PASS | 200 | 200 | True |
| Local asset /maps/styles/humrah-light.json | PASS | 200 | 200 | True |
| Local asset /maps/sprites/sprite.json | PASS | 200 | 200 | True |
| Local asset /maps/sprites/sprite.png | PASS | 200 | 200 | True |
| Local asset /maps/fonts/Open%20Sans%20Regular/0-255.pbf | PASS | 200 | 200 | True |
| Style has offline POI layer | PASS | 1 | 1 | True |
| Style URLs compatible with same-origin LAN | PASS | 0 | 0 | True |
| Bounds /api/tiles/-1/0/0.pbf | PASS | 400 | 400 | True |
| Bounds /api/tiles/15/0/0.pbf | PASS | 400 | 400 | True |
| Bounds /api/tiles/0/1/0.pbf | PASS | 400 | 400 | True |
| Bounds /api/tiles/0/0/-1.pbf | PASS | 400 | 400 | True |
| Missing tile | PASS | 404 | 404 | True |
| Rawalpindi XYZ z6 binary/media/encoding | PASS | 200 | 200 | True |
| Rawalpindi XYZ z10 binary/media/encoding | PASS | 200 | 200 | True |
| Rawalpindi XYZ z14 binary/media/encoding | PASS | 200 | 200 | True |
| Parallel tile HTTP reads | PASS | 200,200,200,200 | 200,200,200,200 | True |

[Live run evidence](Batch02-03-20261127-173204-419.csv)

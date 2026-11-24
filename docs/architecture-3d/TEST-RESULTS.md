# Test results — phase 2

PASS — npm test: 408 nodes, 425 evidence-backed relationships and 25 flow references.

PASS — npm run build: split chunks created, with a Three.js size warning.

PASS — npm run test:browser: 2 tests covering desktop and mobile, interactions and local-only reload with external hosts blocked.

NOT RUN — Browser reload without the local server, full end-to-end feature-path verification, additional viewport sizes, dedicated lint and type-check suites. Camera input is exercised but camera position changes are not asserted.

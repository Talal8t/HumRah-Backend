# Multi-vehicle verification

Status: BLOCKED on vehicle lifecycle and per-document ownership schema approval. Existing vehicle verification and management are unchanged. The proposed owner key and document foreign key protect a linked vehicle's owner. Legacy type and ambiguous pictures require review. Replacement and eligibility recalculation, soft deletion, re-registration, last-vehicle races and publish/deactivate races were not run.

[Columns and ownership](../Sql/09-ProposedRemainingFeatureColumns.sql) · [Conservative registration-document backfill](../Sql/10-ProposedVehicleDocumentBackfill.sql)

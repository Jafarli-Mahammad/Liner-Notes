# Antigravity findings assessment — 2026-11-14

Original advisory report: `.linernotes/agy-reviews/20261113T200325513368Z-0.md`.
It completed successfully at the CLI level but explicitly reported truncated input.
That was not a complete review, and its findings had not been assessed when the
previous gate-success report was given.

1. **Privacy inventory drift: valid documentation finding.** The historical Phase
   8a table claimed to cover the current model while omitting later discovery and
   operational additions. The executable reviewed inventory and PostgreSQL schema
   gate already covered those columns. The historical document now identifies its
   scope and links to `current-data-inventory.md`, listing every reviewed scalar,
   owner export/deletion boundary and deliberate exclusion. A new regression gate
   checks the document against the explicit reviewed inventory.
2. **Downgrade: valid operational precondition, destructive suggestion rejected.**
   Larger audits cannot satisfy the former constraint. Down now checks first and
   refuses with `discovery_coverage_downgrade_requires_reviewed_recovery`. It never
   clears evidence automatically. PostgreSQL verification checks that the refusal
   preserves the migration history, saved large audit and larger active constraint.
3. **Storage size: real formatting mismatch fixed; performance claim unmeasured.**
   Application checks/reservations now conservatively include JSONB separator spaces
   outside quoted strings, using the same helper as the Domain boundary. Tests
   cover punctuation inside escaped strings and compact JSON at the storage limit.
   Limits remain bounded and oversized evidence is refused, never silently truncated.
   The reviewer did not profile detoasting or establish that the check is a hotspot;
   no extra storage column or speculative performance rewrite was added.

The review runner now supplies complete, numbered diff fragments below 60 KB rather
than duplicating complete snapshots and diff into a large prompt. Each part includes
its starting file, revision range and completion marker; missing marker or explicit
truncation fails the review. Tests require exact fragment reassembly and exercise
the actual hook/parser with a fake CLI. The actual push saves the live CLI result under `.linernotes/agy-reviews/`;
fake-CLI checks alone are not that evidence. Local verification passed 11 reviewer
tests, 848 solution tests (169 database-dependent skips), and 6 targeted real
PostgreSQL schema/inventory/downgrade checks.

The new storage reservation changes only ReservationBytes in the 16 benchmark
results; parsed comparison confirmed every other value is unchanged. Its frozen
hash was updated after that comparison. Recommendation scores and inputs were not
modified.

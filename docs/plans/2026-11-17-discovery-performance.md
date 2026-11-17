# Faster discovery: findings and execution plan

## Intent and scope

Requested: research network, tooling, methods and architecture, write findings,
plan, then implement justified improvements. Success means less time until saved,
explainable picks are visible, preserving evidence, selection, privacy and source
limits. Assume the current small-host deployment; no paid services or deployment.
Research date: 2026-11-17. This is an engineering investigation, not proof of
recommendation quality. Existing uncommitted coverage changes are outside scope.

## Research and repository findings

Obscura was used to navigate web search and primary documentation. Google blocked
the search; Bing and direct primary pages were accessible. Additional web search
located the official sources below.

1. **Reduce redundant work before increasing network concurrency.** Both
   [ListenBrainz](https://listenbrainz.readthedocs.io/en/latest/users/api/index.html#rate-limiting)
   and [MusicBrainz](https://musicbrainz.org/doc/MusicBrainz_API) document a one-call
   per-second constraint. ListenBrainz additionally publishes remaining/reset
   headers. `MetaBrainzRequestGate` already spaces requests at 1.05 seconds and
   `ListenBrainzApiClient` honors backoff. Increasing dispatch rate is not justified.
   At N uncached requests, pacing alone can account for roughly (N-1)*1.05 seconds
   per provider, before response times. This is a model, not measured app latency.
2. **Close the public-evidence coordination gap (implement first).**
   `SharedPublicEvidence.GetAsync` reads then claims a durable lease. Concurrent
   same-process requests can lose that claim and throw `PublicPreparationBusyException`
   rather than await the active acquisition. The runner retries, and a later retry
   reads cached evidence. This affects shared seed/lookup evidence and persistent
   pools. `SharedDiscoveryPreparation` and metadata transport already have bounded
   keyed gates, but the durable evidence wrapper is outside them. Reuse that
   primitive here, recheck durable evidence after waiting, and retain DB leases
   across processes. Expected benefit: eliminate avoidable same-key claim attempts
   and busy retries; no expected speedup for an isolated unique cold request.
3. **Overlap favorite evidence acquisition (next measured experiment).**
   `MaterializeDiscoveryTaste.BuildAsync` awaits seed reads inside its entity loop,
   before starting candidate pools. Pools already overlap four independent scopes.
   A bounded two-pass seed pipeline could overlap network latency, but provider
   dictionaries and EF scopes cannot simply be shared across parallel tasks.
   Preserve acquisition windows, ordering, album fallbacks and no-acquisition reads.
   Measure this stage first; do not blindly wrap the current loop in `WhenAll`.
4. **Transport and batching already exist.** `DependencyInjection` enables gzip,
   deflate and Brotli for metadata; HttpClientFactory pools handlers; the provider
   batches recording metadata and up to 100 artist IDs and skips artist tags when
   direct recording tags suffice. [Microsoft's HTTP guidance](https://learn.microsoft.com/en-us/dotnet/fundamentals/networking/http/httpclient-guidelines)
   supports pooled clients. Adding another HTTP library is not a demonstrated gain.
5. **Cache architecture is already layered and bounded.** Metadata, prepared
   memory and durable public evidence caches already exist, with expiry/provenance
   checks and a managed memory budget. [HybridCache](https://learn.microsoft.com/en-us/aspnet/core/performance/caching/hybrid?view=aspnetcore-10.0)
   offers same-key stampede protection, but does not coordinate separate instances.
   Replacing this system would require preserving leases, admission, expiry,
   non-retainable responses and accounting. Reuse existing coordination instead.
6. **Instrument before adding infrastructure.** `DiscoveryDiagnostics` already
   exposes fixed stage names and cache metrics. Use existing `diagnostics/profile.sh`
   launch mode plus `dotnet-counters` first. An optional local OpenTelemetry
   collector/dashboard can expose traces later; [Microsoft documents collection](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/distributed-tracing-collection-walkthroughs).
   Measure queue wait, seed preparation, pool work, provider pacing/HTTP, ranking,
   final transaction and first completed browser projection separately. Do not
   attach to an existing process without a user-supplied PID or record private tags.
7. **Database tooling when evidence points there.** Inspect slow read queries with
   [PostgreSQL EXPLAIN](https://www.postgresql.org/docs/16/sql-explain.html).
   `ANALYZE` executes statements: use disposable data for mutating statements.
   Indexes and projections need actual plans/cardinalities; no speculative index
   or blanket compiled-query rewrite is warranted from the inspected code.

## Alternatives and decision

| Approach | Potential gain | Cost and risk | Decision |
| --- | --- | --- | --- |
| Bounded same-key coordination at durable evidence boundary | Fewer busy retries and lease writes for overlapping users | Small; preserve cancellation and no-store behavior | Implement and test now |
| Two-pass scoped seed pipeline; overlap independent metadata | Shorter unique cold request critical path | Medium; ordering, acquisition fairness, budgets and scopes | Measure and design separately |
| Redis/HybridCache replacement, microservices, self-hosted metadata mirror | Potential multi-host reuse or local lookup | New operations, accounting/rights and memory costs; no capacity evidence | Defer |

Keep Onion boundaries and deterministic scoring. Do not shorten evidence, lower
candidate coverage, extend timeouts, serve stale picks or silently prefetch private
history. Whole-service rewrites and custom ML do not follow from this evidence.

## Execution plan and effort

One focused implementation commit, approximately a small engineering iteration:

1. Add a deterministic concurrent acquisition regression to
   `tests/Infrastructure.Tests/Caching/PersistentDiscoveryPreparationTests.cs`.
   Hold acquisition open, start multiple identical callers, and count acquisitions,
   durable claims and returned results. Observe baseline failure before the fix.
2. Add a 32-key bounded gate and disposal to
   `src/Infrastructure/Discovery/SharedPublicEvidence.cs`, using the existing
   `BoundedKeyedGate`. Gate only acquisition-enabled misses, recheck after waiting,
   and retain durable claim/publish/release validation unchanged. Add a fixed
   `preparation.public_evidence_gate` diagnostic stage.
3. Verify canceled waiters, canceled/failed owners, distinct keys, capacity bounds,
   expired and non-retainable evidence, and cross-process busy behavior. Reuse the
   existing persistent/shared preparation and metadata test suites.
4. Record controlled before/after counts, test results and limits below; update
   CHANGELOG. Review only task files and create a focused local commit after passing
   verification. Do not include existing coverage edits or push.

Acceptance: concurrent retainable same-key callers receive identical content with
one acquisition/claim/publish; canceled waiters do not cancel owners; failed owners
release capacity and allow a new acquisition; no-acquisition misses never wait on
upstream work; uncacheable documents are not handed to other callers. Gates are
bounded; cross-process coordination remains the durable store's responsibility.

## Verification results

Implemented the bounded gate, post-wait durable read, disposal and fixed diagnostic
stage. No dependency, scorer, schema, acquisition-budget or pacing change.

| Controlled scenario | Before | After |
| --- | --- | --- |
| 20 acquisition-enabled callers, same retainable cold key, first acquisition held open | Regression failed with `PublicPreparationBusyException` | 20 equal documents; 1 acquisition; 1 durable claim; 2 write admissions (claim + publish) |
| Waiting caller cancels | No wait coordination at this boundary | Cancellation leaves owner running; owner publishes |
| Owner cancels or fails | Other callers could immediately receive busy | Waiting caller acquires after cleanup and succeeds |

Verification on 2026-11-17:

- Infrastructure caching, ListenBrainz transport and metadata compression: **70
  passed, 0 failed, 0 skipped** (17 seconds test-suite duration).
- Application taste materialization and batch preparation: **22 passed, 0 failed,
  0 skipped** (213 ms test-suite duration).
- Seven new regression cases cover coalescing, cancellation, failed/canceled
  owners, 32 independent active keys/capacity reuse, external lease contention,
  and non-retainable evidence. Existing expiry/failure/restart reuse tests pass.
- `git diff --check` passed. Existing coverage edits were excluded from the commit.

Commands (from repository root):

```bash
dotnet /usr/lib64/dotnet/sdk/10.0.113/dotnet.dll test tests/Infrastructure.Tests/Infrastructure.Tests.csproj --no-restore --filter 'FullyQualifiedName~Caching|FullyQualifiedName~ListenBrainzTransportTests|FullyQualifiedName~MetadataCompressionTests' -m:1 --logger 'console;verbosity=minimal'
dotnet /usr/lib64/dotnet/sdk/10.0.113/dotnet.dll test tests/Application.Tests/Application.Tests.csproj --no-restore --filter 'FullyQualifiedName~PrepareDiscoveryBatchTests|FullyQualifiedName~DiscoveryTasteTests' -m:1 --logger 'console;verbosity=minimal'
```

The pinned SDK 10.0.403 is absent on this machine. Verification explicitly invoked
the installed stable 10.0.113 SDK; the repository pin and package locks were not
changed. Exact pinned-SDK verification remains outstanding. Existing NU1510 and
xUnit2031 warnings were observed outside the change.

Tradeoffs: a unique cold miss now performs one additional durable read before
claiming, and waiters read after acquiring the local gate. The gate limits active
keys, not the number of waiters on an existing key; existing request/job admission
and caller cancellation remain necessary. Cross-process lease contention still
returns busy. Uncacheable acquisitions intentionally execute separately, preserving
source retention restrictions. No new persistent or personalized data is stored.

Controlled tests establish request/retry mechanics, not production p95 or
end-to-end discovery speed. Test-suite duration is not a latency benchmark. A live
cold/warm, single/concurrent browser run through worker, persistence and completed
projection is still necessary before claiming a user-visible latency reduction.
The two-pass seed pipeline, optional telemetry collector, DB-plan investigation
and multi-host architecture remain proposals; they were not implemented without
measurements justifying their cost. Developer acceptance remains pending.

## Workflow observation

A performance-review skill should audit existing mechanisms before proposing new
packages: this repository already had compression, batching, pooling and bounded
caches. The missing coordination was one level above the existing pool gate.
Test contention at the outer durable boundary, and separate eliminated busy retries
from claims about music quality or end-to-end latency. No reusable skill was edited.

## Follow-up

The developer authorized the next candidate. Bounded direct favorite-evidence
acquisition is now implemented and locally verified; see
[the follow-up design and measurements](2026-11-17-favorite-evidence-overlap.md).
The initial proposal status above describes this report's first implementation.
Real-provider/browser latency verification remains outstanding.

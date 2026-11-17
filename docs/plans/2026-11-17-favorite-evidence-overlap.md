# Favorite-evidence overlap

## Design and execution plan

Follow-up authorized by “next candidate” after the discovery performance report.
Goal: shorten the sequential seed-evidence stage without changing recommendation
selection, input ordering, acquisition windows, source pacing or persistence.

`MaterializeDiscoveryTaste.BuildAsync` currently awaits every direct seed inside
the entity loop. `SharedSeedPreparation` is a singleton adapter whose acquisition
callback creates a separate service scope/provider. Parallelizing its calls is
safe; parallelizing the materializer's mutable collections or direct-provider
fallback is not.

Chosen approach: validate catalog selections and plan direct seed requests before
acquisition. When acquisition is enabled and a preparation adapter exists, resolve
distinct scheduled requests with a four-call limit. Collect results before updating
the existing seed-read dictionary. Then materialize in the original entity order.
Keep local tags, unscheduled cache reads, prepared-only requests and album fallback
semantics. Initially keep album fallback acquisition sequential: it depends on
the complete direct-evidence pass and its existing fair window.

Alternatives: parallelizing the whole entity loop introduces races and ordering
changes; parallelizing the direct provider shares mutable provider dictionaries;
adding a cache or network library does not address the sequential stage.

One focused commit:

1. Add a controlled delayed seed adapter probe; record baseline elapsed time,
   concurrency, call count and result hash. Assert overlap via concurrency, not a
   flaky wall-clock threshold.
2. Implement bounded direct acquisition and ordered consumption. Await all work
   on failure/cancellation. Keep the shared request budget and provider gates.
3. Test concurrency bounds, prepared-only behavior, duplicate requests, ordering,
   cancellation, local catalog tags, acquisition rotation and album fallback.
   Run the relevant application and infrastructure suites.
4. Record matched probe results and limitations; update CHANGELOG; commit only
   this task's files. Leave existing coverage edits untouched and do not push.

The controlled delay models network waiting; it is not production capacity or a
live-provider/browser latency measurement. No recommendation-quality claim follows
from faster preparation. Exact pinned-SDK and developer acceptance remain separate
gates if the pinned SDK is still unavailable.

## Implementation and evidence

Implemented direct acquisition through `IDiscoverySeedPreparation` with a four-call
bound. Catalog selections are validated first; valid local tag evidence bypasses
prefetch. Requests are deduplicated using the existing entity/legacy/recording-hint
identity. Results enter the seed dictionary after all acquisition tasks complete,
and entity evidence is applied in the original order. Acquisition-window selection,
provider pacing, the shared request budget and album fallback window are unchanged.
The adapter contract now explicitly requires isolated concurrent acquisitions;
`SharedSeedPreparation` already satisfies this using a new service scope in each
acquisition callback. The direct-provider compatibility path stays sequential.

External cancellation or an acquisition failure cancels queued/sibling work; all
started work is awaited before returning. A fixed `preparation.seed_acquisition`
diagnostic stage measures the parallel section without identifying seeds or users.
No dependency, schema, persistent data, selection coefficient or timeout changed.

The controlled probe uses eight legacy artist seeds, 40 ms asynchronous delay per
acquisition, the same machine and SDK, no live HTTP and no wall-clock assertion:

| Measurement | Sequential baseline | Bounded acquisition |
| --- | --- | --- |
| Elapsed time, initial matched run | 325.3 ms | 83.3 ms |
| Peak active seed calls | 1 | 4 |
| Acquisition calls | 8 | 8 |
| Ordered seed evidence SHA-256, omitting generated SignalId | `449d7c964fcf0a89980b7229c377355db68e5d9d890d67aa00e547a9d39ac297` | Same |

This is approximately 74% less elapsed time in this modeled waiting workload, not
a production speedup estimate. The baseline concurrency regression failed with
peak 1; the patched version passes with peak 4. A second zero-delay adapter in the
test produces byte-identical complete materialized results for the same signals.

Verification commands (SDK explicitly invoked because pinned 10.0.403 is absent):

```bash
dotnet /usr/lib64/dotnet/sdk/10.0.113/dotnet.dll test tests/Application.Tests/Application.Tests.csproj --no-restore --filter FullyQualifiedName~Discovery -m:1 --logger 'console;verbosity=detailed'
dotnet /usr/lib64/dotnet/sdk/10.0.113/dotnet.dll test tests/Infrastructure.Tests/Infrastructure.Tests.csproj --no-restore --filter 'FullyQualifiedName~Caching|FullyQualifiedName~ListenBrainzTransportTests' -m:1 --logger 'console;verbosity=minimal'
```

Results: **65 application tests and 64 infrastructure tests passed, zero failures
or skips**. This includes six new cases covering overlap/order, window/deduplication,
prepared-only misses, external cancellation, sibling failure cleanup and local
catalog/album-fallback behavior. Existing frozen output, feedback recording hints,
large-profile acquisition budgets and rotation tests pass. Existing NU1510 and
xUnit2031 warnings remain outside scope. `git diff --check` passed.

## Limits and remaining work

- Real-provider cold/warm browser timings, worker completion and persisted/UI
  latency were not measured in this follow-up. No public acquisition was performed.
  The previous report's end-to-end measurement gate remains open.
- Source pacing still limits dispatch; gains depend on response latency and cache
  misses. Warm/local-tag workloads should not be assigned the modeled 74% gain.
- Album fallback acquisition remains sequential; this change targets direct seeds.
- Scoped provider/DB state must stay isolated in future preparation adapters.
  Failed or canceled adapters must honor cancellation to drain promptly.
- Prepared-only processing still performs cache reads in entity order. Newly
  available public evidence can naturally be observed on those reads, just as
  evidence prepared by another job can be observed today.
- Exact pinned-SDK verification and developer acceptance remain outstanding.
  Existing user coverage edits were present during tests and are excluded from
  this task's commit. No push or deployment was performed.

Workflow observation: failure/cancellation tests should use explicit barriers to
hold sibling work rather than infer execution order from equal-duration timers.
The initial timer-based failure probe exposed this test assumption; replacing it
with a barrier verifies that queued work stops and active siblings drain.

Push verification follow-up: the pinned SDK 10.0.403 was downloaded to `/tmp` and
verified against Microsoft's SHA-512 release metadata. A repeated full-suite run
exposed a semaphore cancellation race: releasing a sibling's slot during
cancellation callbacks can grant a queued waiter before its cancellation callback
runs. Recheck cancellation immediately after obtaining a slot, before invoking the
preparation adapter. The existing sibling-failure regression reproduced five
adapter calls with a four-slot bound before this correction.
After the correction, all five repetitions of the six-case concurrency suite
passed. The full solution suite passed under SDK 10.0.403: 864 passed and 169
environment-dependent skips, zero failures (including the existing uncommitted
coverage tests). Pinned-SDK build/test verification is therefore established;
live-provider/browser timing and developer acceptance remain outstanding.

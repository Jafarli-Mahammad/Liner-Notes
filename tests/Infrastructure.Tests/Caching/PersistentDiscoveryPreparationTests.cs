using NSubstitute;
using LinerNotes.Application.Common.Interfaces.Discovery;
using LinerNotes.Application.Common.Interfaces.Recommendation;
using LinerNotes.Application.Common.Models.Recommendation;
using LinerNotes.Application.Features.Discovery;
using LinerNotes.Infrastructure.Caching;
using LinerNotes.Infrastructure.Discovery;
using LinerNotes.Infrastructure.RecommendationSources.ListenBrainz;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LinerNotes.Infrastructure.Tests.Caching;

public sealed class PersistentDiscoveryPreparationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TemporaryFailuresAreNotPublishedOrReusedByTheNextAcquisition(bool seed)
    {
        int metadataCalls = 0;
        var client = Substitute.For<IListenBrainzApiClient>();
        var data = new FixtureListenBrainzApiClient();
        client.SendAsync(Arg.Any<ListenBrainzRequest>(), Arg.Any<CancellationToken>()).Returns(async call =>
        {
            var request = call.Arg<ListenBrainzRequest>();
            var requiredMetadata = seed ? ListenBrainzRequestKind.ArtistMetadata : ListenBrainzRequestKind.RecordingMetadata;
            if (request.Kind == requiredMetadata && Interlocked.Increment(ref metadataCalls) == 1)
                return ListenBrainzResponse.Gap(request, EvidenceOrigin.Synthetic, "rate_limit");
            return await data.SendAsync(request, call.Arg<CancellationToken>());
        });
        using var fixture = new Fixture(client);
        using var caches = new DiscoveryMemoryCaches(new());
        using var memory = fixture.Memory(caches);
        var pools = new PersistentDiscoveryPreparation(memory, fixture.Evidence);
        var seeds = fixture.Seeds(caches);
        async Task Acquire()
        {
            if (seed) Assert.False((await seeds.GetAsync(new(Guid.Parse("11111111-1111-4111-8111-111111111111"), "Artist", false), true, default)).Vector.IsEmpty);
            else Assert.NotEmpty((await pools.GetAsync(new(null, "jazz", true), true, default)).Candidates);
        }
        var error = await Assert.ThrowsAsync<DiscoverySourceException>(Acquire);
        Assert.True(error.Retryable);
        Assert.Empty(fixture.Store.Documents);
        Assert.Empty(fixture.Store.Leases);
        await Acquire(); await Acquire();
        Assert.Equal(2, metadataCalls);
        Assert.Single(fixture.Store.Documents);
    }

    [Theory]
    [InlineData(201, false)]
    [InlineData(256, false)]
    [InlineData(201, true)]
    [InlineData(256, true)]
    public async Task CanonicalSeedsAcceptCatalogDisplayNamesUpTo256Characters(int length, bool recording)
    {
        using var fixture = new Fixture();
        using var caches = new DiscoveryMemoryCaches(new());
        var seeds = fixture.Seeds(caches);
        var request = new DiscoverySeedRequest(Guid.NewGuid(), new string('x', length), !recording, recording);
        await seeds.GetAsync(request, true, default);
        await Assert.ThrowsAsync<ArgumentException>(() => seeds.GetAsync(request with { Name = new string('x', 257) }, true, default));
    }

    [Fact]
    public async Task PreparedLaneMissDoesNotAcquireOrWrite()
    {
        using var fixture = new Fixture();
        using var caches = new DiscoveryMemoryCaches(new());
        using var memory = fixture.Memory(caches);
        var pools = new PersistentDiscoveryPreparation(memory, fixture.Evidence);
        var seeds = fixture.Seeds(caches);
        await Assert.ThrowsAsync<DiscoveryPreparationRequiredException>(() => pools.GetAsync(new(Guid.NewGuid(), "artist", false), false, default));
        await Assert.ThrowsAsync<DiscoveryPreparationRequiredException>(() => seeds.GetAsync(new(Guid.NewGuid(), "album", true), false, default));
        Assert.Equal(0, fixture.Acquisitions);
        Assert.Equal(0, fixture.Coordinator.Writes);
    }

    [Fact]
    public async Task PublicPoolsAndSeedsSurviveMemoryRestartWithoutProviderWork()
    {
        using var fixture = new Fixture();
        var poolRequest = new DiscoveryPoolRequest(Guid.NewGuid(), "artist", false);
        var seedRequest = new DiscoverySeedRequest(Guid.NewGuid(), "album", true);
        PreparedDiscoveryPool acquired;
        SeedTagSnapshot seed;
        using (var caches = new DiscoveryMemoryCaches(new()))
        using (var memory = fixture.Memory(caches))
        {
            acquired = await new PersistentDiscoveryPreparation(memory, fixture.Evidence).GetAsync(poolRequest, true, default);
            seed = await fixture.Seeds(caches).GetAsync(seedRequest, true, default);
        }
        Assert.NotEmpty(acquired.Candidates);
        Assert.Equal(2, fixture.Acquisitions);
        Assert.Equal(2, fixture.Store.Documents.Count);
        using var restartedCaches = new DiscoveryMemoryCaches(new());
        using var restartedMemory = fixture.Memory(restartedCaches);
        var restored = await new PersistentDiscoveryPreparation(restartedMemory, fixture.Evidence).GetAsync(poolRequest, false, default);
        var restoredSeed = await fixture.Seeds(restartedCaches).GetAsync(seedRequest, false, default);
        Assert.Equal(acquired.ContentSha256, restored.ContentSha256);
        Assert.Equal(seed.Vector, restoredSeed.Vector);
        Assert.Equal(2, fixture.Acquisitions);
        Assert.DoesNotContain(acquired.Candidates[0].Track.Id.ToString(), fixture.Store.Documents[acquired.Key].PayloadJson);
    }

    [Fact]
    public async Task ExpiredEvidenceCannotServePreparedLane()
    {
        using var fixture = new Fixture();
        using var caches = new DiscoveryMemoryCaches(new());
        using var memory = fixture.Memory(caches);
        var pools = new PersistentDiscoveryPreparation(memory, fixture.Evidence);
        var request = new DiscoveryPoolRequest(Guid.NewGuid(), "artist", false);
        await pools.GetAsync(request, true, default);
        fixture.Clock.Now += TimeSpan.FromMinutes(11);
        await Assert.ThrowsAsync<DiscoveryPreparationRequiredException>(() => pools.GetAsync(request, false, default));
        Assert.Equal(1, fixture.Acquisitions);
    }

    [Fact]
    public async Task NonRetainableEvidenceIsReturnedOnlyToCurrentAcquisition()
    {
        using var fixture = new Fixture();
        var now = fixture.Clock.Now;
        const string key = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
        var document = PublicEvidenceCodec.Document(key, PublicEvidenceKind.Lookup, "listenbrainz", EvidenceOrigin.Synthetic,
            "lookup-test", new { Items = Array.Empty<string>() }, now, now);
        Assert.Equal(document, await fixture.Evidence.GetAsync(key, document.Kind, document.Version, true, _ => Task.FromResult(document), default));
        Assert.Empty(fixture.Store.Documents);
        Assert.Empty(fixture.Store.Leases);
        await Assert.ThrowsAsync<DiscoveryPreparationRequiredException>(() => fixture.Evidence.GetAsync(key, document.Kind,
            document.Version, false, _ => throw new InvalidOperationException(), default));
    }

    [Fact]
    public async Task ConcurrentRetainableEvidenceUsesOneClaimAndReturnsToEveryCaller()
    {
        using var fixture = new Fixture();
        var document = Document(fixture);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int acquisitions = 0;
        async Task<PublicEvidenceDocument> Acquire(CancellationToken ct)
        {
            Interlocked.Increment(ref acquisitions);
            await release.Task.WaitAsync(ct);
            return document;
        }
        var calls = Enumerable.Range(0, 20).Select(_ => fixture.Evidence.GetAsync(document.Key,
            document.Kind, document.Version, true, Acquire, default)).ToArray();
        release.SetResult();
        var results = await Task.WhenAll(calls);
        Assert.All(results, result => Assert.Equal(document, result));
        Assert.Equal(1, acquisitions);
        Assert.Equal(1, fixture.Store.Claims);
        Assert.Equal(2, fixture.Coordinator.Writes); // claim and publish only
    }

    [Fact]
    public async Task CancelledWaiterDoesNotCancelOwnerAndReadOnlyMissDoesNotWait()
    {
        using var fixture = new Fixture();
        var document = Document(fixture);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var owner = fixture.Evidence.GetAsync(document.Key, document.Kind, document.Version, true,
            async ct => { await release.Task.WaitAsync(ct); return document; }, default);
        using var cancelled = new CancellationTokenSource();
        var waiter = fixture.Evidence.GetAsync(document.Key, document.Kind, document.Version, true,
            _ => throw new InvalidOperationException(), cancelled.Token);
        cancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiter);
        await Assert.ThrowsAsync<DiscoveryPreparationRequiredException>(() => fixture.Evidence.GetAsync(
            document.Key, document.Kind, document.Version, false, _ => throw new InvalidOperationException(), default));
        release.SetResult();
        Assert.Equal(document, await owner);
        Assert.Equal(1, fixture.Store.Claims);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WaitingCallerAcquiresAfterOwnerFailsOrIsCancelled(bool cancel)
    {
        using var fixture = new Fixture();
        var document = Document(fixture);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var cancellation = new CancellationTokenSource();
        var owner = fixture.Evidence.GetAsync(document.Key, document.Kind, document.Version, true,
            async ct => { await release.Task.WaitAsync(ct); throw new InvalidOperationException("probe"); }, cancellation.Token);
        var waiter = fixture.Evidence.GetAsync(document.Key, document.Kind, document.Version, true,
            _ => Task.FromResult(document), default);
        if (cancel) cancellation.Cancel(); else release.SetResult();
        if (cancel) await Assert.ThrowsAnyAsync<OperationCanceledException>(() => owner);
        else await Assert.ThrowsAsync<InvalidOperationException>(() => owner);
        Assert.Equal(document, await waiter);
        Assert.Empty(fixture.Store.Leases);
        Assert.Equal(2, fixture.Store.Claims);
    }

    [Fact]
    public async Task DistinctKeysProgressIndependentlyAndAdmissionRemainsBounded()
    {
        using var fixture = new Fixture();
        var document = Document(fixture);
        var releases = Enumerable.Range(0, 32).Select(_ =>
            new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously)).ToArray();
        var calls = releases.Select((release, i) =>
        {
            var item = document with { Key = i.ToString("x64") };
            return fixture.Evidence.GetAsync(item.Key, item.Kind, item.Version, true,
                async ct => { await release.Task.WaitAsync(ct); return item; }, default);
        }).ToArray();
        Assert.Equal(32, fixture.Store.Claims);
        await Assert.ThrowsAsync<PublicPreparationBusyException>(() => fixture.Evidence.GetAsync(
            document.Key, document.Kind, document.Version, true, _ => Task.FromResult(document), default));
        for (int i = 0; i < calls.Length; i++)
        {
            releases[i].SetResult();
            await calls[i];
        }
        Assert.Equal(document, await fixture.Evidence.GetAsync(document.Key, document.Kind,
            document.Version, true, _ => Task.FromResult(document), default));
    }

    [Fact]
    public async Task ExternalLeaseStillReturnsBusyWithoutRunningAcquisition()
    {
        using var fixture = new Fixture();
        var document = Document(fixture);
        fixture.Store.Leases.Add(document.Key, new(document.Key, Guid.NewGuid(), fixture.Clock.Now.AddMinutes(1)));
        await Assert.ThrowsAsync<PublicPreparationBusyException>(() => fixture.Evidence.GetAsync(
            document.Key, document.Kind, document.Version, true, _ => throw new InvalidOperationException(), default));
        Assert.Single(fixture.Store.Leases);
    }

    [Fact]
    public async Task WaitingCallerCannotInheritNonRetainableEvidence()
    {
        using var fixture = new Fixture();
        var document = Document(fixture) with { ExpiresAtUtc = fixture.Clock.Now };
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var owner = fixture.Evidence.GetAsync(document.Key, document.Kind, document.Version, true,
            async ct => { await release.Task.WaitAsync(ct); return document; }, default);
        int waiterAcquisitions = 0;
        var waiter = fixture.Evidence.GetAsync(document.Key, document.Kind, document.Version, true,
            _ => { waiterAcquisitions++; return Task.FromResult(document); }, default);
        release.SetResult();
        await Task.WhenAll(owner, waiter);
        Assert.Equal(1, waiterAcquisitions);
        Assert.Equal(2, fixture.Store.Claims);
        Assert.Empty(fixture.Store.Documents);
        Assert.Empty(fixture.Store.Leases);
    }

    private static PublicEvidenceDocument Document(Fixture fixture) => PublicEvidenceCodec.Document(
        new string('a', 64), PublicEvidenceKind.Lookup, "listenbrainz", EvidenceOrigin.Synthetic,
        "lookup-test", new { Items = Array.Empty<string>() }, fixture.Clock.Now, fixture.Clock.Now.AddMinutes(1));

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => Now;
    }
    private sealed class Coordinator : IDiscoveryWriteCoordinator
    {
        public Task<T> ReclaimAsync<T>(Func<CancellationToken, Task<T>> delete, CancellationToken ct) => ExecuteAsync(0, delete, ct);
        public bool Active;
        public int Writes;
        public async Task<T> ExecuteAsync<T>(long bytes, Func<CancellationToken, Task<T>> write, CancellationToken ct)
        {
            Assert.False(Active);
            Active = true; Writes++;
            try { return await write(ct); }
            finally { Active = false; }
        }
    }
    private sealed class Store : IPublicEvidenceStore
    {
        public readonly Dictionary<string, PublicEvidenceDocument> Documents = [];
        public readonly Dictionary<string, PublicEvidenceLease> Leases = [];
        public int Claims;
        public Task<PublicEvidenceDocument?> FindAsync(string key, DateTimeOffset now, CancellationToken ct)
            => Task.FromResult(Documents.TryGetValue(key, out var value) && value.ExpiresAtUtc > now ? value : null);
        public Task<PublicEvidenceLease?> ClaimAsync(string key, PublicEvidenceKind kind, DateTimeOffset now, TimeSpan duration, CancellationToken ct)
        {
            Claims++;
            if (Leases.ContainsKey(key)) return Task.FromResult<PublicEvidenceLease?>(null);
            var lease = new PublicEvidenceLease(key, Guid.NewGuid(), now + duration);
            Leases.Add(key, lease);
            return Task.FromResult<PublicEvidenceLease?>(lease);
        }
        public Task PublishAsync(PublicEvidenceLease lease, PublicEvidenceDocument document, DateTimeOffset now, long bytes, int entries, CancellationToken ct)
        {
            Assert.Equal(lease, Leases[lease.Key]);
            Documents[lease.Key] = document; Leases.Remove(lease.Key);
            return Task.CompletedTask;
        }
        public Task ReleaseAsync(PublicEvidenceLease lease, DateTimeOffset now, CancellationToken ct)
        { Leases.Remove(lease.Key); return Task.CompletedTask; }
        public Task<int> DeleteExpiredAsync(DateTimeOffset now, int limit, CancellationToken ct) => throw new NotSupportedException();
    }
    private sealed class Fixture : IDisposable, IRecommendationProviderResolver
    {
        public readonly Clock Clock = new();
        public readonly Coordinator Coordinator = new();
        public readonly Store Store = new();
        public int Acquisitions;
        private readonly ServiceProvider services;
        private readonly GenerationConfiguration generation = new() { Origin = EvidenceOrigin.Synthetic };
        public SharedPublicEvidence Evidence { get; }
        private readonly IListenBrainzApiClient client;
        public Fixture(IListenBrainzApiClient? client = null)
        {
            this.client = client ?? new FixtureListenBrainzApiClient();
            services = new ServiceCollection().AddSingleton<IPublicEvidenceStore>(Store)
                .AddSingleton<IDiscoveryWriteCoordinator>(Coordinator).AddSingleton<IRecommendationProviderResolver>(this).BuildServiceProvider();
            Evidence = new(services.GetRequiredService<IServiceScopeFactory>(), generation, new DiscoveryRuntimeOptions(), Clock);
        }
        public SharedDiscoveryPreparation Memory(DiscoveryMemoryCaches caches)
            => new(services.GetRequiredService<IServiceScopeFactory>(), caches, generation, Clock);
        public SharedSeedPreparation Seeds(DiscoveryMemoryCaches caches)
            => new(services.GetRequiredService<IServiceScopeFactory>(), Evidence, caches, generation, Clock);
        public RecommendationProvider Resolve()
        {
            Assert.False(Coordinator.Active);
            Acquisitions++;
            var provider = new ListenBrainzRecommendationProvider(client);
            return new("listenbrainz", provider, provider, provider);
        }
        public void Dispose() { Evidence.Dispose(); services.Dispose(); }
    }
}

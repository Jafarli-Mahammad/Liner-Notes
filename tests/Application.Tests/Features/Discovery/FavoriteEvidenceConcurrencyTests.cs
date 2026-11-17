using System.Collections.Concurrent;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LinerNotes.Application.Common.Interfaces.Discovery;
using LinerNotes.Application.Common.Interfaces.Catalog;
using LinerNotes.Application.Common.Interfaces.Recommendation;
using LinerNotes.Application.Common.Models.Recommendation;
using LinerNotes.Application.Features.Discovery;
using LinerNotes.Domain.Catalog;
using LinerNotes.Domain.Enums;
using LinerNotes.Domain.Taste;
using NSubstitute;
using Xunit;
using Xunit.Abstractions;

namespace LinerNotes.Application.Tests.Features.Discovery;

public sealed class FavoriteEvidenceConcurrencyTests(ITestOutputHelper output)
{
    [Fact]
    public async Task DelayedSeedsOverlapWithinBoundAndRetainOrderedEvidence()
    {
        var seeds = new DelayedSeeds();
        var signals = Signals(8);
        var timer = Stopwatch.StartNew();
        var result = await Builder(seeds).BuildAsync(signals, true, default);
        timer.Stop();
        string json = JsonSerializer.Serialize(result);
        string evidenceJson = JsonSerializer.Serialize(result.Seeds.Select(seed => seed with { SignalId = null }));
        output.WriteLine($"elapsed_ms={timer.Elapsed.TotalMilliseconds:F1}; peak={seeds.Peak}; acquired={seeds.Acquired.Count}; evidence_sha256={Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(evidenceJson)))}");
        Assert.Equal(8, seeds.Acquired.Count);
        Assert.Equal(signals.Select(s => (Guid?)s.Id), result.Seeds.Select(s => s.SignalId));
        Assert.Equal(JsonSerializer.Serialize(await Builder(new DelayedSeeds(0)).BuildAsync(signals, true, default)), json);
        Assert.InRange(seeds.Peak, 2, 4);
    }

    [Fact]
    public async Task AcquisitionWindowAndDuplicateRequestsRemainBounded()
    {
        var seeds = new DelayedSeeds();
        var signals = Signals(8);
        var result = await Builder(seeds, 3).BuildAsync(signals, true, default, round: 0);
        Assert.Equal(3, seeds.Acquired.Count);
        Assert.Equal(3, result.Seeds.Count);
        Assert.Equal(5, result.FavoriteEvidence.Count(s => s.State == "awaiting"));
        var expected = seeds.Acquired.Order(StringComparer.Ordinal).ToArray();
        seeds = new DelayedSeeds();
        await Builder(seeds, 3).BuildAsync(signals, true, default, round: 0);
        Assert.Equal(expected, seeds.Acquired.Order(StringComparer.Ordinal));

        seeds = new DelayedSeeds();
        await Builder(seeds).BuildAsync([signals[0], Signals(1)[0]], true, default);
        Assert.Single(seeds.Acquired);
    }

    [Fact]
    public async Task PreparedOnlyMissNeverAcquires()
    {
        var seeds = new DelayedSeeds();
        await Assert.ThrowsAsync<DiscoveryPreparationRequiredException>(() => Builder(seeds).BuildAsync(Signals(8), false, default));
        Assert.Empty(seeds.Acquired);
    }

    [Fact]
    public async Task CancellationDrainsAcquisitionsBeforeReturning()
    {
        var seeds = new DelayedSeeds(10_000);
        using var cancellation = new CancellationTokenSource();
        var run = Builder(seeds).BuildAsync(Signals(8), true, cancellation.Token);
        await seeds.Started.Task.WaitAsync(TimeSpan.FromSeconds(3));
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
        Assert.Equal(0, seeds.Active);
        Assert.InRange(seeds.Acquired.Count, 1, 4);
    }

    [Fact]
    public async Task FailedAcquisitionDrainsSiblingWorkBeforeReturning()
    {
        var seeds = new DelayedSeeds { FailName = "Artist 00" };
        await Assert.ThrowsAsync<InvalidOperationException>(() => Builder(seeds).BuildAsync(Signals(8), true, default));
        Assert.Equal(0, seeds.Active);
        Assert.InRange(seeds.Acquired.Count, 1, 4);
        Assert.InRange(seeds.Peak, 2, 4);
    }

    [Fact]
    public async Task CatalogTagsBypassAcquisitionAndAlbumFallbackRemainsDeduplicated()
    {
        var seeds = new DelayedSeeds();
        var local = Album(Guid.NewGuid(), Guid.NewGuid(), [new("ambient", 1, "synthetic-release-group")]);
        var result = await Builder(seeds).BuildAsync([local], true, default);
        Assert.Empty(seeds.Acquired);
        Assert.Equal(1, result.Vector["ambient"]);

        seeds = new DelayedSeeds { EmptyAlbums = true };
        Guid artist = Guid.NewGuid();
        result = await Builder(seeds).BuildAsync([Album(Guid.NewGuid(), artist, []), Album(Guid.NewGuid(), artist, [])], true, default);
        Assert.Equal(3, seeds.Acquired.Count); // two direct album reads, one credited artist
        Assert.Equal(.35, result.Vector["ambient"]);
        Assert.All(result.FavoriteEvidence, evidence => Assert.Equal("artist-fallback", evidence.State));
        Assert.Contains(result.Gaps, gap => gap.Reason == "album_tags_missing_using_credited_artists");
    }

    private static TasteSignal Album(Guid album, Guid artist, CatalogTagInput[] tags)
    {
        var signal = TasteSignal.ForProfile(Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa"), null, TasteTargetType.Album,
            "Album", 1, TasteSignalSource.InitialSeedManual, "Selected fixture");
        var item = new CatalogItemDto(Guid.NewGuid(), album, CatalogKind.Album, "Album", "Artist", null, null, tags.Select(t => t.Name).ToArray(),
            "generated-fixture", "Synthetic fixture", Guid.NewGuid(), CatalogOrigin.Synthetic, [new(artist, "Artist", 0)], "synthetic-fixture", "synthetic-fixture", tags,
            DateTimeOffset.UnixEpoch, null, new string('a', 64));
        signal.SetCatalogSelection(item.Id, album, JsonSerializer.Serialize(new CatalogSelectionSnapshot("catalog-selection-v1", item)));
        return signal;
    }

    private static MaterializeDiscoveryTaste Builder(IDiscoverySeedPreparation seeds, int maximum = 20)
    {
        var resolver = Substitute.For<IRecommendationProviderResolver>();
        resolver.Resolve().Returns(new RecommendationProvider("listenbrainz", null!, null!, Substitute.For<ISeedTagSource>()));
        return new(resolver, new() { Origin = EvidenceOrigin.Synthetic, MaximumArtistSeeds = maximum }, new(), TimeProvider.System, seeds);
    }

    private static TasteSignal[] Signals(int count) => Enumerable.Range(0, count).Select(i =>
        TasteSignal.ForProfile(Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa"), null, TasteTargetType.Artist,
            $"Artist {i:D2}", 1, TasteSignalSource.InitialSeedManual, "Concurrency fixture")).ToArray();

    private sealed class DelayedSeeds(int delayMilliseconds = 40) : IDiscoverySeedPreparation
    {
        public readonly ConcurrentBag<string> Acquired = [];
        public readonly TaskCompletionSource Started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource failureGroup = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public int Active;
        public int Peak;
        public bool EmptyAlbums;
        public string? FailName;
        public async Task<SeedTagSnapshot> GetAsync(DiscoverySeedRequest request, bool allowAcquisition, CancellationToken ct)
        {
            if (!allowAcquisition) throw new DiscoveryPreparationRequiredException();
            Acquired.Add(request.Name);
            int active = Interlocked.Increment(ref Active);
            int peak;
            do { peak = Peak; if (peak >= active) break; } while (Interlocked.CompareExchange(ref Peak, active, peak) != peak);
            Started.TrySetResult();
            try
            {
                if (FailName is not null)
                {
                    if (active == 4) failureGroup.TrySetResult();
                    await failureGroup.Task.WaitAsync(ct);
                    if (request.Name == FailName) throw new InvalidOperationException("Acquisition failure fixture");
                    await Task.Delay(Timeout.Infinite, ct);
                }
                await Task.Delay(delayMilliseconds, ct);
                return new(request.Name, EmptyAlbums && request.IsAlbum ? WeightedTagVector.Empty : WeightedTagVector.FromDictionary(new Dictionary<string, double> { ["ambient"] = 1 }), [],
                    new("ListenBrainz", "metadata.artist", request.Name, EvidenceOrigin.Synthetic, new string('a', 64), DateTimeOffset.UnixEpoch), null, []);
            }
            finally { Interlocked.Decrement(ref Active); }
        }
    }
}

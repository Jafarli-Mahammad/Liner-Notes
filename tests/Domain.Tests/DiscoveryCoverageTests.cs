using LinerNotes.Domain.Discovery;
using Xunit;
namespace LinerNotes.Domain.Tests;
public sealed class DiscoveryCoverageTests
{
    [Fact]
    public void StorageBoundAccountsForJsonbSeparatorsButNotPunctuationInsideStrings()
    {
        const string compact = "{\"text\":\"a,b:c\\\"d\",\"values\":[1,2]}";
        const string postgres = "{\"text\": \"a,b:c\\\"d\", \"values\": [1, 2]}";
        Assert.Equal(System.Text.Encoding.UTF8.GetByteCount(postgres),
            DiscoveryCoverageJson.StorageByteUpperBound(compact));
    }

    [Fact]
    public void CompactJsonAtLimitCannotOverflowDatabaseAfterFormatting()
    {
        string json = "{\"x\":\"" + new string('x', DiscoveryBatch.MaximumCoverageBytes - 8) + "\"}";
        Assert.Equal(DiscoveryBatch.MaximumCoverageBytes, System.Text.Encoding.UTF8.GetByteCount(json));
        var batch = new DiscoveryBatch(Guid.NewGuid(), "boundary", DiscoveryBatchKind.OnDemand, 0, DateTimeOffset.UtcNow);
        Assert.Throws<ArgumentException>(() => batch.RecordEvidence(null, "v1", json));
    }
    [Fact]
    public void CompleteSelectionReceiptCanExceedTheOld32KbLimit()
    {
        var now = DateTimeOffset.UtcNow;
        var batch = new DiscoveryBatch(Guid.NewGuid(), "coverage", DiscoveryBatchKind.OnDemand, 0, now);
        string receipt = "{\"details\":\"" + new string('x', 40_000) + "\"}";
        batch.RecordEvidence(null, "prepared-public-v1", receipt);
        Assert.Equal(receipt, batch.CoverageJson);
    }
    [Fact]
    public void CoverageBoundCountsUtf8BytesAndRemainsEnforced()
    {
        var batch = new DiscoveryBatch(Guid.NewGuid(), "coverage", DiscoveryBatchKind.OnDemand, 0, DateTimeOffset.UtcNow);
        string receipt = "{\"details\":\"" + new string('é', DiscoveryBatch.MaximumCoverageBytes / 2) + "\"}";
        Assert.Throws<ArgumentException>(() => batch.RecordEvidence(null, "prepared-public-v1", receipt));
    }
}

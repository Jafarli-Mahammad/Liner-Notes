# Current storage inventory — export 2.8

This inventory covers every scalar column in the reviewed relational schema, including migration history. It supersedes the historical [Phase 8a snapshot](../plans/phase-8a-inventory.md). The explicit executable schema contract is `tests/DataAccess.Tests/Phase8PrivacyInventoryTests.cs`; its schema and documentation gates must both pass after column changes. Listing fields does not by itself prove successful export or deletion of stored values.

Shared catalog, public cache and storage-witness records contain no account-owned payload and are retained. Account-owned records use the owner-scoped export and deletion paths below. Authentication credentials and operational capabilities are deliberately excluded from readable exports. Existing identity scalar handling is detailed in the historical inventory; password hashes, security stamps, authenticator/recovery values and refresh credentials remain excluded.

## identity.RoleClaims

Account-associated claim/role/login metadata where projected by account; credentials in UserTokens are excluded. Global role definitions are excluded shared authorization configuration. Deletion: Owner Identity rows cascade; retain shared Roles/RoleClaims.

- `identity.RoleClaims.ClaimType`
- `identity.RoleClaims.ClaimValue`
- `identity.RoleClaims.Id`
- `identity.RoleClaims.RoleId`

## identity.Roles

Account-associated claim/role/login metadata where projected by account; credentials in UserTokens are excluded. Global role definitions are excluded shared authorization configuration. Deletion: Owner Identity rows cascade; retain shared Roles/RoleClaims.

- `identity.Roles.ConcurrencyStamp`
- `identity.Roles.Id`
- `identity.Roles.Name`
- `identity.Roles.NormalizedName`

## identity.UserClaims

Account-associated claim/role/login metadata where projected by account; credentials in UserTokens are excluded. Global role definitions are excluded shared authorization configuration. Deletion: Owner Identity rows cascade; retain shared Roles/RoleClaims.

- `identity.UserClaims.ClaimType`
- `identity.UserClaims.ClaimValue`
- `identity.UserClaims.Id`
- `identity.UserClaims.UserId`

## identity.UserLogins

Account-associated claim/role/login metadata where projected by account; credentials in UserTokens are excluded. Global role definitions are excluded shared authorization configuration. Deletion: Owner Identity rows cascade; retain shared Roles/RoleClaims.

- `identity.UserLogins.LoginProvider`
- `identity.UserLogins.ProviderDisplayName`
- `identity.UserLogins.ProviderKey`
- `identity.UserLogins.UserId`

## identity.UserRoles

Account-associated claim/role/login metadata where projected by account; credentials in UserTokens are excluded. Global role definitions are excluded shared authorization configuration. Deletion: Owner Identity rows cascade; retain shared Roles/RoleClaims.

- `identity.UserRoles.RoleId`
- `identity.UserRoles.UserId`

## identity.UserTokens

Account-associated claim/role/login metadata where projected by account; credentials in UserTokens are excluded. Global role definitions are excluded shared authorization configuration. Deletion: Owner Identity rows cascade; retain shared Roles/RoleClaims.

- `identity.UserTokens.LoginProvider`
- `identity.UserTokens.Name`
- `identity.UserTokens.UserId`
- `identity.UserTokens.Value`

## identity.Users

account: profile metadata; PasswordHash, SecurityStamp and ConcurrencyStamp are excluded security internals. Deletion: Physical Identity account deletion.

- `identity.Users.AccessFailedCount`
- `identity.Users.ConcurrencyStamp`
- `identity.Users.CreatedAt`
- `identity.Users.CreatedBy`
- `identity.Users.DeletedAt`
- `identity.Users.DeletedBy`
- `identity.Users.Email`
- `identity.Users.EmailConfirmed`
- `identity.Users.Id`
- `identity.Users.IsDeleted`
- `identity.Users.LastModifiedAt`
- `identity.Users.LastModifiedBy`
- `identity.Users.LockoutEnabled`
- `identity.Users.LockoutEnd`
- `identity.Users.NormalizedEmail`
- `identity.Users.NormalizedUserName`
- `identity.Users.PasswordHash`
- `identity.Users.PhoneNumber`
- `identity.Users.PhoneNumberConfirmed`
- `identity.Users.SecurityStamp`
- `identity.Users.TwoFactorEnabled`
- `identity.Users.UserName`

## public.AlbumCredits

Excluded: shared public catalog/cache or global public feed, not account-owned data. Deletion: Retain; public expiry/maintenance policy.

- `public.AlbumCredits.AlbumId`
- `public.AlbumCredits.ArtistId`
- `public.AlbumCredits.Position`

## public.Albums

Excluded: shared public catalog/cache or global public feed, not account-owned data. Deletion: Retain; public expiry/maintenance policy.

- `public.Albums.ArtistId`
- `public.Albums.ArtistName`
- `public.Albums.Id`
- `public.Albums.Mbid`
- `public.Albums.ReleaseGroupMbid`
- `public.Albums.Title`

## public.ArtifactPublications

storageArtifacts[] for the owner; Root and StageName are excluded as operator filesystem internals. Deletion: Owner cleanup plus managed publication recovery.

- `public.ArtifactPublications.Id`
- `public.ArtifactPublications.Category`
- `public.ArtifactPublications.Root`
- `public.ArtifactPublications.FinalName`
- `public.ArtifactPublications.StageName`
- `public.ArtifactPublications.ReservedBytes`
- `public.ArtifactPublications.ContentBytes`
- `public.ArtifactPublications.Sha256`
- `public.ArtifactPublications.Phase`
- `public.ArtifactPublications.Version`
- `public.ArtifactPublications.OwnerId`
- `public.ArtifactPublications.LastWriteTimeUtcTicks`

## public.Artists

Excluded: shared public catalog/cache or global public feed, not account-owned data. Deletion: Retain; public expiry/maintenance policy.

- `public.Artists.Id`
- `public.Artists.Mbid`
- `public.Artists.Name`
- `public.Artists.NormalizedName`

## public.CatalogHead

Excluded: shared public catalog/cache or global public feed, not account-owned data. Deletion: Retain; public expiry/maintenance policy.

- `public.CatalogHead.Id`
- `public.CatalogHead.PublicationId`

## public.CatalogPublications

Excluded: shared public catalog/cache or global public feed, not account-owned data. Deletion: Retain; public expiry/maintenance policy.

- `public.CatalogPublications.Id`
- `public.CatalogPublications.Source`
- `public.CatalogPublications.SourceVersion`
- `public.CatalogPublications.SourceUri`
- `public.CatalogPublications.Origin`
- `public.CatalogPublications.MetadataLicense`
- `public.CatalogPublications.TagLicense`
- `public.CatalogPublications.Attribution`
- `public.CatalogPublications.ContentSha256`
- `public.CatalogPublications.ArtifactBytes`
- `public.CatalogPublications.ExpectedRecords`
- `public.CatalogPublications.ImportedRecords`
- `public.CatalogPublications.State`
- `public.CatalogPublications.AcquiredAtUtc`
- `public.CatalogPublications.ExpiresAtUtc`
- `public.CatalogPublications.PublishedAtUtc`
- `public.CatalogPublications.NormalizationVersion`
- `public.CatalogPublications.IsLookup`

## public.CatalogRecords

Excluded: shared public catalog/cache or global public feed, not account-owned data. Deletion: Retain; public expiry/maintenance policy.

- `public.CatalogRecords.Id`
- `public.CatalogRecords.PublicationId`
- `public.CatalogRecords.CanonicalId`
- `public.CatalogRecords.Kind`
- `public.CatalogRecords.ArtistId`
- `public.CatalogRecords.AlbumId`
- `public.CatalogRecords.DisplayName`
- `public.CatalogRecords.ArtistDisplayName`
- `public.CatalogRecords.Disambiguation`
- `public.CatalogRecords.FirstReleaseDate`
- `public.CatalogRecords.AliasesJson`
- `public.CatalogRecords.TagsJson`
- `public.CatalogRecords.CreditsJson`
- `public.CatalogRecords.ReleasesJson`
- `public.CatalogRecords.RowSha256`

## public.CatalogSearchTerms

Excluded: shared public catalog/cache or global public feed, not account-owned data. Deletion: Retain; public expiry/maintenance policy.

- `public.CatalogSearchTerms.RecordId`
- `public.CatalogSearchTerms.Kind`
- `public.CatalogSearchTerms.NormalizedTerm`

## public.DataProtectionKeys

Excluded: shared encryption-key material; never include in readable account export. Deletion: Retain for encrypted data/recovery; operator key retention.

- `public.DataProtectionKeys.FriendlyName`
- `public.DataProtectionKeys.Id`
- `public.DataProtectionKeys.Xml`

## public.DiscoveryBatches

discovery.batches[]; CoverageJson is included. Deletion: Physical profile deletion.

- `public.DiscoveryBatches.Id`
- `public.DiscoveryBatches.ProfileId`
- `public.DiscoveryBatches.RequestId`
- `public.DiscoveryBatches.Kind`
- `public.DiscoveryBatches.InputRevision`
- `public.DiscoveryBatches.CreatedAtUtc`
- `public.DiscoveryBatches.CompletedAtUtc`
- `public.DiscoveryBatches.CatalogVersion`
- `public.DiscoveryBatches.EvidenceVersion`
- `public.DiscoveryBatches.CoverageJson`

## public.DiscoveryJobs

discovery.jobs[]; LeaseToken is excluded as an operational capability. Deletion: Physical profile deletion.

- `public.DiscoveryJobs.Id`
- `public.DiscoveryJobs.ProfileId`
- `public.DiscoveryJobs.RequestKey`
- `public.DiscoveryJobs.RequestHash`
- `public.DiscoveryJobs.Kind`
- `public.DiscoveryJobs.State`
- `public.DiscoveryJobs.InputRevision`
- `public.DiscoveryJobs.PayloadJson`
- `public.DiscoveryJobs.Attempts`
- `public.DiscoveryJobs.LeaseToken`
- `public.DiscoveryJobs.LeaseExpiresAtUtc`
- `public.DiscoveryJobs.NextAttemptAtUtc`
- `public.DiscoveryJobs.CreatedAtUtc`
- `public.DiscoveryJobs.UpdatedAtUtc`
- `public.DiscoveryJobs.ProgressCode`
- `public.DiscoveryJobs.ErrorCode`
- `public.DiscoveryJobs.ResultBatchId`
- `public.DiscoveryJobs.ResultJson`

## public.EmailDispatches

emailDispatches[]; ProtectedPayload is represented only by the redacted retainedMessage projection; tokens/security stamps are excluded. Deletion: Account cascade and bounded mail maintenance.

- `public.EmailDispatches.Id`
- `public.EmailDispatches.UserId`
- `public.EmailDispatches.DigestId`
- `public.EmailDispatches.Purpose`
- `public.EmailDispatches.RequestKey`
- `public.EmailDispatches.RecipientHash`
- `public.EmailDispatches.Fingerprint`
- `public.EmailDispatches.ProtectedPayload`
- `public.EmailDispatches.State`
- `public.EmailDispatches.CreatedAt`
- `public.EmailDispatches.ExpiresAt`
- `public.EmailDispatches.NextAttemptAt`
- `public.EmailDispatches.FirstAttemptAt`
- `public.EmailDispatches.LastAttemptAt`
- `public.EmailDispatches.Attempts`
- `public.EmailDispatches.AttemptsToday`
- `public.EmailDispatches.ProviderMessageId`
- `public.EmailDispatches.AcceptedAt`
- `public.EmailDispatches.DeliveredAt`
- `public.EmailDispatches.OutcomeAt`
- `public.EmailDispatches.Reason`

## public.EmailSuppressions

emailSuppressions[]. Deletion: Account cascade.

- `public.EmailSuppressions.UserId`
- `public.EmailSuppressions.RecipientHash`
- `public.EmailSuppressions.Reason`
- `public.EmailSuppressions.CreatedAt`

## public.GuestSessions

discovery.guestSession; CredentialHash is excluded as an authentication secret. Deletion: Physical profile deletion.

- `public.GuestSessions.ProfileId`
- `public.GuestSessions.CredentialHash`
- `public.GuestSessions.CreatedAtUtc`

## public.ListenerProfiles

discovery.profile; OnboardingJson is included. Deletion: Physical owner/profile deletion.

- `public.ListenerProfiles.Id`
- `public.ListenerProfiles.UserId`
- `public.ListenerProfiles.Revision`
- `public.ListenerProfiles.CreatedAtUtc`
- `public.ListenerProfiles.LastActiveAtUtc`
- `public.ListenerProfiles.ExpiresAtUtc`
- `public.ListenerProfiles.OnboardingJson`

## public.ManagedStorageCommit

Excluded: global accounting/commit witness, no account payload. Deletion: Retain and update transactionally.

- `public.ManagedStorageCommit.Id`
- `public.ManagedStorageCommit.Initialized`
- `public.ManagedStorageCommit.CommitId`
- `public.ManagedStorageCommit.BeforeInventoryJson`
- `public.ManagedStorageCommit.ArtifactCategoriesJson`
- `public.ManagedStorageCommit.OwnedChangesJson`
- `public.ManagedStorageCommit.RootFingerprint`
- `public.ManagedStorageCommit.MeasuredAtUtc`
- `public.ManagedStorageCommit.ExpectedRevision`
- `public.ManagedStorageCommit.ExpectedLogicalBytes`
- `public.ManagedStorageCommit.ExpectedCoreRevision`
- `public.ManagedStorageCommit.ExpectedCoreLogicalBytes`
- `public.ManagedStorageCommit.ExpectedRowCount`
- `public.ManagedStorageCommit.SchemaFingerprint`

## public.ManagedStorageLedger

Excluded: global accounting/commit witness, no account payload. Deletion: Retain and update transactionally.

- `public.ManagedStorageLedger.Id`
- `public.ManagedStorageLedger.Revision`
- `public.ManagedStorageLedger.LogicalBytes`
- `public.ManagedStorageLedger.RowCount`
- `public.ManagedStorageLedger.CoreRevision`
- `public.ManagedStorageLedger.CoreLogicalBytes`

## public.PublicEvidenceCache

Excluded: shared public catalog/cache or global public feed, not account-owned data. Deletion: Retain; public expiry/maintenance policy.

- `public.PublicEvidenceCache.Key`
- `public.PublicEvidenceCache.Kind`
- `public.PublicEvidenceCache.Provider`
- `public.PublicEvidenceCache.Origin`
- `public.PublicEvidenceCache.Version`
- `public.PublicEvidenceCache.PayloadJson`
- `public.PublicEvidenceCache.ContentSha256`
- `public.PublicEvidenceCache.StoredBytes`
- `public.PublicEvidenceCache.AcquiredAtUtc`
- `public.PublicEvidenceCache.ExpiresAtUtc`
- `public.PublicEvidenceCache.LeaseToken`
- `public.PublicEvidenceCache.LeaseExpiresAtUtc`
- `public.PublicEvidenceCache.UpdatedAtUtc`

## public.RecentRecommendations

Excluded: shared public catalog/cache or global public feed, not account-owned data. Deletion: Retain; public expiry/maintenance policy.

- `public.RecentRecommendations.Sequence`
- `public.RecentRecommendations.RecordingId`
- `public.RecentRecommendations.Title`
- `public.RecentRecommendations.ArtistName`
- `public.RecentRecommendations.Origin`
- `public.RecentRecommendations.Attribution`
- `public.RecentRecommendations.MetadataExpiresAtUtc`

## public.RecommendedIdentities

discovery.recommendedHistory[]. Deletion: Physical profile deletion.

- `public.RecommendedIdentities.ProfileId`
- `public.RecommendedIdentities.Alias`
- `public.RecommendedIdentities.FirstRecommendedAtUtc`

## public.TasteSignals

tasteSignals[] and discovery.tasteSignals[]. Deletion: Physical owner/profile deletion.

- `public.TasteSignals.CanonicalEntityId`
- `public.TasteSignals.CatalogRecordId`
- `public.TasteSignals.SelectionJson`
- `public.TasteSignals.Context`
- `public.TasteSignals.CreatedAt`
- `public.TasteSignals.CreatedBy`
- `public.TasteSignals.DeletedAt`
- `public.TasteSignals.DeletedBy`
- `public.TasteSignals.Id`
- `public.TasteSignals.IsDeleted`
- `public.TasteSignals.LastModifiedAt`
- `public.TasteSignals.LastModifiedBy`
- `public.TasteSignals.NormalizedTargetValue`
- `public.TasteSignals.ProfileId`
- `public.TasteSignals.Source`
- `public.TasteSignals.TargetType`
- `public.TasteSignals.TargetValue`
- `public.TasteSignals.UserId`
- `public.TasteSignals.Weight`

## public.Tracks

Excluded: shared public catalog/cache or global public feed, not account-owned data. Deletion: Retain; public expiry/maintenance policy.

- `public.Tracks.AlbumTitle`
- `public.Tracks.ArtistName`
- `public.Tracks.DurationSeconds`
- `public.Tracks.ExternalSpotifyUrl`
- `public.Tracks.ExternalYoutubeUrl`
- `public.Tracks.Id`
- `public.Tracks.Mbid`
- `public.Tracks.NormalizedArtistName`
- `public.Tracks.NormalizedTitle`
- `public.Tracks.Title`

## public.UserMusicConnections

connections[]; EncryptedToken is excluded as a credential. Deletion: Physical account deletion.

- `public.UserMusicConnections.CreatedAt`
- `public.UserMusicConnections.CreatedBy`
- `public.UserMusicConnections.DeletedAt`
- `public.UserMusicConnections.DeletedBy`
- `public.UserMusicConnections.EncryptedToken`
- `public.UserMusicConnections.ExternalUsername`
- `public.UserMusicConnections.Id`
- `public.UserMusicConnections.IsActive`
- `public.UserMusicConnections.IsDeleted`
- `public.UserMusicConnections.LastModifiedAt`
- `public.UserMusicConnections.LastModifiedBy`
- `public.UserMusicConnections.LastSyncedAt`
- `public.UserMusicConnections.ServiceType`
- `public.UserMusicConnections.UserId`

## public.Users

subscriber. Deletion: Physical account deletion.

- `public.Users.CreatedAt`
- `public.Users.CreatedBy`
- `public.Users.DeletedAt`
- `public.Users.DeletedBy`
- `public.Users.DeliveryDay`
- `public.Users.DeliveryHourUtc`
- `public.Users.Email`
- `public.Users.EmailUnsubscribedAtUtc`
- `public.Users.Id`
- `public.Users.IsDeleted`
- `public.Users.LastModifiedAt`
- `public.Users.LastModifiedBy`
- `public.Users.NextDigestAt`
- `public.Users.TimeZone`
- `public.Users.WeeklyEmailOptIn`

## public.WeeklyDigests

digests[]. Deletion: Physical owner/profile deletion.

- `public.WeeklyDigests.BatchId`
- `public.WeeklyDigests.CreatedAt`
- `public.WeeklyDigests.CreatedBy`
- `public.WeeklyDigests.DeletedAt`
- `public.WeeklyDigests.DeletedBy`
- `public.WeeklyDigests.ErrorMessage`
- `public.WeeklyDigests.Id`
- `public.WeeklyDigests.IsDeleted`
- `public.WeeklyDigests.LastModifiedAt`
- `public.WeeklyDigests.LastModifiedBy`
- `public.WeeklyDigests.ProfileId`
- `public.WeeklyDigests.SentAt`
- `public.WeeklyDigests.Status`
- `public.WeeklyDigests.UserId`
- `public.WeeklyDigests.Week`
- `public.WeeklyDigests.WeekEndDate`
- `public.WeeklyDigests.WeekStartDate`

## public.WeeklyRecommendations

digests[].recommendations[] and discovery.recommendations[]. Deletion: Physical owner/profile deletion.

- `public.WeeklyRecommendations.BatchId`
- `public.WeeklyRecommendations.CreatedAt`
- `public.WeeklyRecommendations.CreatedBy`
- `public.WeeklyRecommendations.DeletedAt`
- `public.WeeklyRecommendations.DeletedBy`
- `public.WeeklyRecommendations.Feedback`
- `public.WeeklyRecommendations.FeedbackComment`
- `public.WeeklyRecommendations.FeedbackGivenAt`
- `public.WeeklyRecommendations.Id`
- `public.WeeklyRecommendations.IsDeleted`
- `public.WeeklyRecommendations.LastModifiedAt`
- `public.WeeklyRecommendations.LastModifiedBy`
- `public.WeeklyRecommendations.ProfileId`
- `public.WeeklyRecommendations.Rank`
- `public.WeeklyRecommendations.Rating`
- `public.WeeklyRecommendations.ScoreBreakdown`
- `public.WeeklyRecommendations.TrackId`
- `public.WeeklyRecommendations.UserId`
- `public.WeeklyRecommendations.WeeklyDigestId`

## public.__EFMigrationsHistory

Excluded: shared schema deployment state. Retained across account deletion.

- `public.__EFMigrationsHistory.MigrationId`
- `public.__EFMigrationsHistory.ProductVersion`

namespace Rokat.Contracts.Catalog;

public abstract record Submission(string? Name, string? Description, string[]? Categories, string[]? Tags,
    string[]? Languages, bool RemoveIcon, long? ExpectedRevision);

public sealed record ServerSubmission(string? Name, string? Description, string[]? Categories, string[]? Tags,
    string[]? Languages, string? Address, int? MemberCount, int? OnlineCount, bool RemoveIcon = false,
    long? ExpectedRevision = null)
    : Submission(Name, Description, Categories, Tags, Languages, RemoveIcon, ExpectedRevision);

public sealed record BotSubmission(string? Name, string? Description, string[]? Categories, string[]? Tags,
    string[]? Languages, string? InstructionsUrl, string? DocumentationUrl, int? InstallationCount,
    bool RemoveIcon = false, long? ExpectedRevision = null)
    : Submission(Name, Description, Categories, Tags, Languages, RemoveIcon, ExpectedRevision);

public sealed record PublicListing(long Id, long Revision, string Name, string Description, string[] Categories,
    string[] Tags, string[] Languages, string ActionUrl, string? DocumentationUrl, int? MemberCount,
    int? OnlineCount, int? InstallationCount, string? IconUrl, DateTimeOffset? FirstPublishedAt,
    DateTimeOffset LastSeenAt, bool Stale);

public sealed record SubmissionReceipt(long Id, string Status, long Revision);

public sealed record OwnedListing(long Id, string Status, long Revision, string Name, string Description,
    string[] Categories, string[] Tags, string[] Languages, string? Address, string? InstructionsUrl,
    string? DocumentationUrl, int? MemberCount, int? OnlineCount, int? InstallationCount, string? IconUrl);

public sealed record CatalogProofResponse(string Proof);

public sealed record TagCount(string Tag, int Count);

public sealed record ServerCatalogQuery(string? Query = null, string Locale = "en", string? Language = null,
    string[]? Categories = null, string[]? Tags = null, bool ActiveOnly = false, string Sort = "popular",
    int Limit = 40, string? Cursor = null);

public sealed record ServerCatalogPage(PublicListing[] Items, string? NextCursor, int Total, int CatalogTotal,
    ServerCatalogFilters? Filters);

public sealed record ServerCatalogFilters(string[] Categories, TagCount[] Tags, string[] Languages);

public sealed record ListingReport(Guid RequestId, long ExpectedRevision, string Reason, string? Comment);

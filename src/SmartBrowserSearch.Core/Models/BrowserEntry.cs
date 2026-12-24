namespace SmartBrowserSearch.Core.Models;

public sealed record BrowserEntry
{
    public required string Url { get; init; }
    public string Title { get; init; } = string.Empty;
    public long VisitCount { get; init; }
    public long TypedCount { get; init; }
    public DateTimeOffset? LastVisitTime { get; init; }
    public bool IsBookmark { get; init; }
    public string? BookmarkFolder { get; init; }
    public string? ProfileName { get; init; }
    public string? BrowserName { get; init; }
}

namespace SmartBrowserSearch.Core.Models;

public sealed class SearchOptions
{
    public int MaxResults { get; set; } = 15;
    public bool IncludeHistory { get; set; } = true;
    public bool IncludeBookmarks { get; set; } = true;
    public bool DeduplicateUrls { get; set; } = true;
    public double BookmarkBonus { get; set; } = 25.0;
    public double TypedWeight { get; set; } = 28.0;
    public double VisitCountWeight { get; set; } = 16.0;
    public double RecencyMaxBonus { get; set; } = 22.0;
    public double RecencyHalfLifeDays { get; set; } = 14.0;
    public double PredictorExactBonus { get; set; } = 60.0;
    public double PredictorPrefixBonus { get; set; } = 25.0;
    public int MinScore { get; set; } = 0;
    public int GlobalScoreBoost { get; set; } = 0;
    public IReadOnlyCollection<string> ExtraIgnoredQueryParams { get; set; } = [];
}

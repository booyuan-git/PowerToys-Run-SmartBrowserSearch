using SmartBrowserSearch.Core;
using SmartBrowserSearch.Core.Models;
using Xunit;

namespace SmartBrowserSearch.Core.Tests;

public sealed class SearchScorerTests
{
    [Fact]
    public void AndrowsScenario_GitRepoRanksFirst_AndWeComSheetsAreDeduplicated()
    {
        DateTimeOffset now = new(2026, 12, 24, 0, 0, 0, TimeSpan.Zero);

        List<BrowserEntry> entries =
        [
            new()
            {
                Url = "https://doc.weixin.qq.com/sheet/e3_ABsADXiTAI4CN461JXViNRc2Xr14P_a?scode=AJE&qt_source=Other&qt_report_identifier=1795507481253&version=5.0.13.8030&platform=win&tab=1txaq0",
                Title = "Androws 全仓文件与业务归属",
                VisitCount = 2,
                TypedCount = 0,
                LastVisitTime = now.AddDays(-2)
            },
            new()
            {
                Url = "https://doc.weixin.qq.com/sheet/e3_ABsADXiTAI4CN461JXViNRc2Xr14P_a?scode=AJE&clickStart=1795507481257&qt_source=Other&qt_report_identifier=1795507481253&version=5.0.13.8030&platform=win&tab=1txaq0",
                Title = "Androws 全仓文件与业务归属",
                VisitCount = 1,
                TypedCount = 0,
                LastVisitTime = now.AddDays(-1)
            },
            new()
            {
                Url = "https://git.woa.com/syzs_client_new/androws_project/androws/",
                Title = "syzs_client_new/androws_project/androws - 工蜂内网版",
                VisitCount = 80,
                TypedCount = 12,
                LastVisitTime = now.AddHours(-3)
            }
        ];

        SearchEngine engine = new(entries, now: now);
        List<ScoredEntry> results = engine.Search("androws");

        Assert.Equal(2, results.Count);
        Assert.Equal("https://git.woa.com/syzs_client_new/androws_project/androws/", results[0].Entry.Url);
        Assert.True(results[0].Score > results[1].Score);
    }

    [Fact]
    public void MultiTokenSearch_RequiresAllTokensToMatch()
    {
        List<BrowserEntry> entries =
        [
            new() { Url = "https://git.woa.com/syzs_client_new/androws_project/androws/", Title = "androws repo" },
            new() { Url = "https://doc.weixin.qq.com/sheet/e3_ABC", Title = "Androws 全仓文件与业务归属" }
        ];

        SearchEngine engine = new(entries);
        List<ScoredEntry> results = engine.Search("androws git");

        Assert.Single(results);
        Assert.Contains("git.woa.com", results[0].Entry.Url);
    }

    [Fact]
    public void PredictorPrefixMatch_BoostsPredictedUrl()
    {
        DateTimeOffset now = new(2026, 12, 24, 0, 0, 0, TimeSpan.Zero);
        List<BrowserEntry> entries =
        [
            new() { Url = "https://example.com/alpha", Title = "Alpha Project", VisitCount = 5, LastVisitTime = now },
            new() { Url = "https://example.com/beta", Title = "Alpha Other", VisitCount = 5, LastVisitTime = now }
        ];

        List<PredictionEntry> predictions =
        [
            new("alph", "https://example.com/beta", Hits: 10)
        ];

        SearchEngine engine = new(entries, predictions, now: now);
        List<ScoredEntry> results = engine.Search("alpha");

        Assert.Equal("https://example.com/beta", results[0].Entry.Url);
    }
}

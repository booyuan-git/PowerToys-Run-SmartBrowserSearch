using SmartBrowserSearch.Core;
using SmartBrowserSearch.Core.Models;
using Xunit;

namespace SmartBrowserSearch.Core.Tests;

public sealed class EntryDeduplicatorTests
{
    [Fact]
    public void Deduplicate_MergesTrackingVariantsAndSumsCounts()
    {
        DateTimeOffset t1 = new(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);
        DateTimeOffset t2 = new(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);

        List<BrowserEntry> entries =
        [
            new()
            {
                Url = "https://doc.weixin.qq.com/sheet/e3_ABC?scode=1&clickStart=111&tab=t1",
                Title = "Androws 全仓文件与业务归属",
                VisitCount = 3,
                LastVisitTime = t1
            },
            new()
            {
                Url = "https://doc.weixin.qq.com/sheet/e3_ABC?scode=1&clickStart=222&tab=t1",
                Title = "Androws 全仓文件与业务归属",
                VisitCount = 2,
                LastVisitTime = t2
            }
        ];

        List<BrowserEntry> deduped = EntryDeduplicator.Deduplicate(entries);

        Assert.Single(deduped);
        Assert.Equal(5, deduped[0].VisitCount);
        Assert.Equal(t2, deduped[0].LastVisitTime);
    }

    [Fact]
    public void Deduplicate_MergesBookmarkWithHistory()
    {
        List<BrowserEntry> entries =
        [
            new()
            {
                Url = "https://git.woa.com/syzs_client_new/androws_project/androws/",
                Title = "syzs_client_new/androws_project/androws - 工蜂内网版",
                VisitCount = 42,
                TypedCount = 15,
                IsBookmark = false
            },
            new()
            {
                Url = "https://git.woa.com/syzs_client_new/androws_project/androws",
                Title = "androws git",
                IsBookmark = true,
                BookmarkFolder = "Work"
            }
        ];

        List<BrowserEntry> deduped = EntryDeduplicator.Deduplicate(entries);

        Assert.Single(deduped);
        Assert.True(deduped[0].IsBookmark);
        Assert.Equal("Work", deduped[0].BookmarkFolder);
        Assert.Equal(42, deduped[0].VisitCount);
        Assert.Equal(15, deduped[0].TypedCount);
        Assert.Equal("androws git", deduped[0].Title);
    }
}

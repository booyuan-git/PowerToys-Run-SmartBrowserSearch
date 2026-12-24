using SmartBrowserSearch.Core;
using Xunit;

namespace SmartBrowserSearch.Core.Tests;

public sealed class UrlNormalizerTests
{
    [Fact]
    public void Normalize_StripsWeComTrackingParams_PreservesTab()
    {
        string url1 = "https://doc.weixin.qq.com/sheet/e3_ABsADXiTAI4?scode=AJE&qt_source=Other&qt_report_identifier=179550&version=5.0.13&platform=win&tab=1txaq0";
        string url2 = "https://doc.weixin.qq.com/sheet/e3_ABsADXiTAI4?scode=AJE&clickStart=1795507481257&qt_source=Other&qt_report_identifier=179550&version=5.0.13&platform=win&tab=1txaq0";

        string n1 = UrlNormalizer.Normalize(url1);
        string n2 = UrlNormalizer.Normalize(url2);

        Assert.Equal(n1, n2);
        Assert.Equal("doc.weixin.qq.com/sheet/e3_absadxitai4?tab=1txaq0", n1);
    }

    [Fact]
    public void Normalize_StripsSchemeWwwTrailingSlashAndUtmParams()
    {
        string a = "https://www.GitHub.com/owner/repo/?utm_source=twitter&utm_medium=social";
        string b = "http://github.com/owner/repo";

        Assert.Equal(UrlNormalizer.Normalize(a), UrlNormalizer.Normalize(b));
    }

    [Fact]
    public void Normalize_RespectsExtraIgnoredQueryParams()
    {
        string a = "https://example.com/page?id=42&custom_trace=aaa";
        string b = "https://example.com/page?id=42&custom_trace=bbb";

        Assert.NotEqual(UrlNormalizer.Normalize(a), UrlNormalizer.Normalize(b));
        Assert.Equal(
            UrlNormalizer.Normalize(a, ["custom_trace"]),
            UrlNormalizer.Normalize(b, ["custom_trace"]));
    }
}

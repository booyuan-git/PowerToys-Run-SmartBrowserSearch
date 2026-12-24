using Microsoft.Data.Sqlite;
using SmartBrowserSearch.Core.Browsers;
using Xunit;

namespace SmartBrowserSearch.Core.Tests;

public sealed class ChromiumFaviconReaderTests : IDisposable
{
    private readonly string _tempDir;

    public ChromiumFaviconReaderTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"SmartBrowserSearchFaviconTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    [Fact]
    public void LoadFavicons_PicksHighestRes_DeduplicatesBytes_AndFallsBackByHost()
    {
        string dbPath = Path.Combine(_tempDir, "Favicons");
        string cacheDir = Path.Combine(_tempDir, "cache");

        // Minimal valid PNG headers with distinct payloads
        byte[] smallPng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x01];
        byte[] largePng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x02, 0x03, 0x04];

        using (SqliteConnection conn = new($"Data Source={dbPath}"))
        {
            conn.Open();
            using SqliteCommand cmd = conn.CreateCommand();
            cmd.CommandText = """
                CREATE TABLE icon_mapping (
                    page_url TEXT NOT NULL,
                    icon_id INTEGER NOT NULL
                );
                CREATE TABLE favicon_bitmaps (
                    icon_id INTEGER NOT NULL,
                    image_data BLOB,
                    width INTEGER
                );
                INSERT INTO icon_mapping (page_url, icon_id) VALUES ('https://git.woa.com/syzs_client_new/androws/', 1);
                INSERT INTO icon_mapping (page_url, icon_id) VALUES ('https://git.woa.com/other/repo', 1);
                INSERT INTO favicon_bitmaps (icon_id, image_data, width) VALUES (1, $small, 16);
                INSERT INTO favicon_bitmaps (icon_id, image_data, width) VALUES (1, $large, 32);
                """;
            cmd.Parameters.AddWithValue("$small", smallPng);
            cmd.Parameters.AddWithValue("$large", largePng);
            cmd.ExecuteNonQuery();
        }

        FaviconCache cache = ChromiumFaviconReader.LoadFavicons(dbPath, cacheDir);

        string? exact = cache.Resolve("https://git.woa.com/syzs_client_new/androws");
        string? sameHostFallback = cache.Resolve("https://git.woa.com/brand/new/page");
        string? missingHost = cache.Resolve("https://unknown.example.com/");

        Assert.NotNull(exact);
        Assert.Equal(exact, sameHostFallback);
        Assert.Null(missingHost);
        Assert.True(File.Exists(exact));
        Assert.EndsWith(".png", exact);
        Assert.Equal(largePng, File.ReadAllBytes(exact));

        // Identical icon bytes across multiple URLs should only write one cached file on disk
        Assert.Single(Directory.GetFiles(cacheDir));
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }
}

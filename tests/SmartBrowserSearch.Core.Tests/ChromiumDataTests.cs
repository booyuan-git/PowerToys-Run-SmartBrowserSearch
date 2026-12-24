using Microsoft.Data.Sqlite;
using SmartBrowserSearch.Core;
using SmartBrowserSearch.Core.Browsers;
using SmartBrowserSearch.Core.Models;
using Xunit;

namespace SmartBrowserSearch.Core.Tests;

public sealed class ChromiumDataTests : IDisposable
{
    private readonly string _tempDir;

    public ChromiumDataTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"SmartBrowserSearchTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    [Fact]
    public void Load_ReadsHistoryBookmarksAndPredictions_FromProfileDir()
    {
        string defaultDir = Path.Combine(_tempDir, "Default");
        Directory.CreateDirectory(defaultDir);

        File.WriteAllText(Path.Combine(_tempDir, "Local State"), """
            {
              "profile": {
                "info_cache": {
                  "Default": { "name": "Work" }
                }
              }
            }
            """);

        long visitMicros = ChromiumTime.ToMicroseconds(new DateTimeOffset(2026, 12, 23, 8, 0, 0, TimeSpan.Zero));
        string historyPath = Path.Combine(defaultDir, "History");
        using (SqliteConnection conn = new($"Data Source={historyPath}"))
        {
            conn.Open();
            using SqliteCommand cmd = conn.CreateCommand();
            cmd.CommandText = $"""
                CREATE TABLE urls (
                    url TEXT NOT NULL,
                    title TEXT,
                    visit_count INTEGER DEFAULT 0,
                    typed_count INTEGER DEFAULT 0,
                    last_visit_time INTEGER DEFAULT 0,
                    hidden INTEGER DEFAULT 0
                );
                INSERT INTO urls (url, title, visit_count, typed_count, last_visit_time, hidden)
                VALUES ('https://git.woa.com/syzs_client_new/androws_project/androws/', 'androws - 工蜂内网版', 50, 10, {visitMicros}, 0);
                INSERT INTO urls (url, title, visit_count, typed_count, last_visit_time, hidden)
                VALUES ('https://hidden.example.com/', 'hidden', 100, 100, {visitMicros}, 1);
                """;
            cmd.ExecuteNonQuery();
        }

        string predictorPath = Path.Combine(defaultDir, "Network Action Predictor");
        using (SqliteConnection conn = new($"Data Source={predictorPath}"))
        {
            conn.Open();
            using SqliteCommand cmd = conn.CreateCommand();
            cmd.CommandText = """
                CREATE TABLE network_action_predictor (
                    user_text TEXT,
                    url TEXT,
                    number_of_hits INTEGER
                );
                INSERT INTO network_action_predictor (user_text, url, number_of_hits)
                VALUES ('androws', 'https://git.woa.com/syzs_client_new/androws_project/androws/', 25);
                """;
            cmd.ExecuteNonQuery();
        }

        File.WriteAllText(Path.Combine(defaultDir, "Bookmarks"), """
            {
              "roots": {
                "bookmark_bar": {
                  "name": "Bookmarks bar",
                  "type": "folder",
                  "children": [
                    {
                      "name": "Team",
                      "type": "folder",
                      "children": [
                        {
                          "name": "Androws Repo",
                          "type": "url",
                          "url": "https://git.woa.com/syzs_client_new/androws_project/androws/"
                        }
                      ]
                    }
                  ]
                }
              }
            }
            """);

        LoadedBrowserData data = ChromiumDataLoader.Load(_tempDir, browserName: "Google Chrome", selectedProfileName: "Work");
        SearchEngine engine = new(data.Entries, data.Predictions);

        Assert.Equal(1, engine.EntryCount);
        Assert.Single(data.Predictions);

        List<ScoredEntry> results = engine.Search("androws");
        Assert.Single(results);
        Assert.True(results[0].Entry.IsBookmark);
        Assert.Equal("Team", results[0].Entry.BookmarkFolder);
        Assert.Equal(50, results[0].Entry.VisitCount);
        Assert.Equal(10, results[0].Entry.TypedCount);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }
}

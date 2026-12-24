using Microsoft.Data.Sqlite;
using SmartBrowserSearch.Core.Models;

namespace SmartBrowserSearch.Core.Browsers;

public static class ChromiumHistoryReader
{
    public static List<BrowserEntry> ReadHistory(
        string historyDbPath,
        string? profileName = null,
        string? browserName = null)
    {
        List<BrowserEntry> results = [];
        if (!File.Exists(historyDbPath))
        {
            return results;
        }

        string tempCopy = CopyToTemp(historyDbPath, "history");
        try
        {
            using SqliteConnection connection = new($"Data Source={tempCopy};Mode=ReadOnly;Pooling=False");
            connection.Open();

            using SqliteCommand cmd = connection.CreateCommand();
            cmd.CommandText = """
                SELECT url, title, visit_count, typed_count, last_visit_time
                FROM urls
                WHERE hidden = 0
                ORDER BY last_visit_time DESC
                """;

            using SqliteDataReader reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                string url = reader.IsDBNull(0) ? string.Empty : reader.GetString(0);
                if (string.IsNullOrWhiteSpace(url))
                {
                    continue;
                }

                string title = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
                long visitCount = reader.IsDBNull(2) ? 0 : reader.GetInt64(2);
                long typedCount = reader.IsDBNull(3) ? 0 : reader.GetInt64(3);
                long lastVisitMicros = reader.IsDBNull(4) ? 0 : reader.GetInt64(4);

                results.Add(new BrowserEntry
                {
                    Url = url,
                    Title = title,
                    VisitCount = visitCount,
                    TypedCount = typedCount,
                    LastVisitTime = lastVisitMicros > 0 ? ChromiumTime.FromMicroseconds(lastVisitMicros) : null,
                    IsBookmark = false,
                    ProfileName = profileName,
                    BrowserName = browserName
                });
            }
        }
        finally
        {
            TryDelete(tempCopy);
        }

        return results;
    }

    public static List<PredictionEntry> ReadPredictions(string predictorDbPath)
    {
        List<PredictionEntry> results = [];
        if (!File.Exists(predictorDbPath))
        {
            return results;
        }

        string tempCopy = CopyToTemp(predictorDbPath, "predictor");
        try
        {
            using SqliteConnection connection = new($"Data Source={tempCopy};Mode=ReadOnly;Pooling=False");
            connection.Open();

            using SqliteCommand cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT user_text, url, number_of_hits FROM network_action_predictor";

            using SqliteDataReader reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                string userText = reader.IsDBNull(0) ? string.Empty : reader.GetString(0);
                string url = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
                long hits = reader.IsDBNull(2) ? 0 : reader.GetInt64(2);

                if (!string.IsNullOrWhiteSpace(userText) && !string.IsNullOrWhiteSpace(url))
                {
                    results.Add(new PredictionEntry(userText, url, hits));
                }
            }
        }
        finally
        {
            TryDelete(tempCopy);
        }

        return results;
    }

    private static string CopyToTemp(string sourcePath, string prefix)
    {
        string tempFile = Path.Combine(Path.GetTempPath(), $"SmartBrowserSearch_{prefix}_{Guid.NewGuid():N}.db");
        using FileStream source = new(sourcePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using FileStream dest = new(tempFile, FileMode.Create, FileAccess.Write, FileShare.None);
        source.CopyTo(dest);
        return tempFile;
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Ignore cleanup errors on temp snapshot files
        }
    }
}

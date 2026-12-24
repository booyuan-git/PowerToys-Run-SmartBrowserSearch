using System.Text.Json;
using SmartBrowserSearch.Core.Models;

namespace SmartBrowserSearch.Core.Browsers;

public sealed record ChromiumProfileInfo(string DirectoryPath, string DisplayName, IReadOnlyCollection<string> Aliases);

public sealed record LoadedBrowserData(List<BrowserEntry> Entries, List<PredictionEntry> Predictions, FaviconCache? Favicons = null);

public static class ChromiumDataLoader
{
    public static List<ChromiumProfileInfo> DiscoverProfiles(string userDataDir)
    {
        List<ChromiumProfileInfo> profiles = [];
        string localStatePath = Path.Join(userDataDir, "Local State");

        if (File.Exists(localStatePath))
        {
            try
            {
                using FileStream fs = new(localStatePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using JsonDocument doc = JsonDocument.Parse(fs);

                if (doc.RootElement.TryGetProperty("profile", out JsonElement profileEl) &&
                    profileEl.TryGetProperty("info_cache", out JsonElement infoCache) &&
                    infoCache.ValueKind == JsonValueKind.Object)
                {
                    string[] nameProps = ["gaia_given_name", "gaia_name", "name", "shortcut_name"];
                    foreach (JsonProperty prop in infoCache.EnumerateObject())
                    {
                        string dirPath = Path.Join(userDataDir, prop.Name);
                        if (!Directory.Exists(dirPath))
                        {
                            continue;
                        }

                        HashSet<string> aliases = new(StringComparer.OrdinalIgnoreCase) { prop.Name };
                        string displayName = prop.Name;

                        foreach (string nameProp in nameProps)
                        {
                            if (prop.Value.TryGetProperty(nameProp, out JsonElement val))
                            {
                                string? text = val.GetString();
                                if (!string.IsNullOrWhiteSpace(text))
                                {
                                    aliases.Add(text);
                                    if (nameProp == "name")
                                    {
                                        displayName = text;
                                    }
                                }
                            }
                        }

                        profiles.Add(new ChromiumProfileInfo(dirPath, displayName, aliases));
                    }
                }
            }
            catch
            {
                // Fall back to Default directory below if Local State cannot be parsed
            }
        }

        if (profiles.Count == 0)
        {
            string defaultDir = Path.Join(userDataDir, "Default");
            if (Directory.Exists(defaultDir))
            {
                profiles.Add(new ChromiumProfileInfo(defaultDir, "Default", ["Default"]));
            }
            else if (File.Exists(Path.Join(userDataDir, "History")) || File.Exists(Path.Join(userDataDir, "Bookmarks")))
            {
                // Opera stores files directly in the root User Data directory
                profiles.Add(new ChromiumProfileInfo(userDataDir, "Default", ["Default"]));
            }
        }

        return profiles;
    }

    public static LoadedBrowserData Load(
        string userDataDir,
        string? browserName = null,
        string? selectedProfileName = null,
        bool includeHistory = true,
        bool includeBookmarks = true,
        bool loadFavicons = false,
        string? faviconCacheDir = null)
    {
        List<BrowserEntry> entries = [];
        List<PredictionEntry> predictions = [];
        FaviconCache? favicons = loadFavicons ? new FaviconCache() : null;

        List<ChromiumProfileInfo> profiles = DiscoverProfiles(userDataDir);
        IEnumerable<ChromiumProfileInfo> targetProfiles = profiles;

        if (!string.IsNullOrWhiteSpace(selectedProfileName))
        {
            string filter = selectedProfileName.Trim();
            targetProfiles = profiles.Where(p =>
                p.Aliases.Any(a => string.Equals(a, filter, StringComparison.OrdinalIgnoreCase)));
        }

        foreach (ChromiumProfileInfo profile in targetProfiles)
        {
            if (includeHistory)
            {
                string historyPath = Path.Join(profile.DirectoryPath, "History");
                entries.AddRange(ChromiumHistoryReader.ReadHistory(historyPath, profile.DisplayName, browserName));

                string predictorPath = Path.Join(profile.DirectoryPath, "Network Action Predictor");
                predictions.AddRange(ChromiumHistoryReader.ReadPredictions(predictorPath));
            }

            if (includeBookmarks)
            {
                string bookmarksPath = Path.Join(profile.DirectoryPath, "Bookmarks");
                entries.AddRange(ChromiumBookmarksReader.ReadFromFile(bookmarksPath, profile.DisplayName, browserName));
            }

            if (favicons is not null && !string.IsNullOrWhiteSpace(faviconCacheDir))
            {
                string faviconsPath = Path.Join(profile.DirectoryPath, "Favicons");
                FaviconCache profileFavicons = ChromiumFaviconReader.LoadFavicons(faviconsPath, faviconCacheDir);
                favicons.MergeFrom(profileFavicons);
            }
        }

        return new LoadedBrowserData(entries, predictions, favicons);
    }
}

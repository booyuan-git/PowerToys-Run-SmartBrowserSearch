namespace SmartBrowserSearch.Core.Browsers;

public static class ChromiumPaths
{
    public static string[] GetUserDataDirectories(string browserName, string localAppData, string roamingAppData)
    {
        return browserName switch
        {
            "Arc" => [Path.Join(localAppData, "Packages", "TheBrowserCompany.Arc_ttt1ap7aakyb4", "LocalCache", "Local", "Arc", "User Data")],
            "Brave" => [Path.Join(localAppData, "BraveSoftware", "Brave-Browser", "User Data")],
            "Brave Beta" => [Path.Join(localAppData, "BraveSoftware", "Brave-Browser-Beta", "User Data")],
            "Brave Nightly" => [Path.Join(localAppData, "BraveSoftware", "Brave-Browser-Nightly", "User Data")],
            "Cent Browser" => [Path.Join(localAppData, "CentBrowser", "User Data")],
            "Chromium" => [Path.Join(localAppData, "Chromium", "User Data")],
            "Google Chrome" => [Path.Join(localAppData, "Google", "Chrome", "User Data")],
            "Google Chrome Beta" => [Path.Join(localAppData, "Google", "Chrome Beta", "User Data")],
            "Google Chrome Dev" => [Path.Join(localAppData, "Google", "Chrome Dev", "User Data")],
            "Google Chrome Canary" => [Path.Join(localAppData, "Google", "Chrome SxS", "User Data")],
            "Microsoft Edge" => [Path.Join(localAppData, "Microsoft", "Edge", "User Data")],
            "Microsoft Edge Beta" => [Path.Join(localAppData, "Microsoft", "Edge Beta", "User Data")],
            "Microsoft Edge Dev" => [Path.Join(localAppData, "Microsoft", "Edge Dev", "User Data")],
            "Microsoft Edge Canary" => [Path.Join(localAppData, "Microsoft", "Edge SxS", "User Data")],
            "NAVER Whale" => [Path.Join(localAppData, "Naver", "Naver Whale", "User Data")],
            "Opera" =>
            [
                Path.Join(roamingAppData, "Opera Software", "Opera Stable"),
                Path.Join(roamingAppData, "Opera Software", "Opera Developer")
            ],
            "Opera GX" => [Path.Join(roamingAppData, "Opera Software", "Opera GX Stable")],
            "Thorium" => [Path.Join(localAppData, "Thorium", "User Data")],
            "Vivaldi" => [Path.Join(localAppData, "Vivaldi", "User Data")],
            "Wavebox" => [Path.Join(localAppData, "WaveboxApp", "User Data")],
            _ => []
        };
    }

    public static string? FindExistingUserDataDir(string browserName, string localAppData, string roamingAppData)
    {
        foreach (string dir in GetUserDataDirectories(browserName, localAppData, roamingAppData))
        {
            if (Directory.Exists(dir))
            {
                return dir;
            }
        }

        return null;
    }
}

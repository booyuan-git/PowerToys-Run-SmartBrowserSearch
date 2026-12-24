# Smart Browser Search for PowerToys Run

**English** | [简体中文](README.zh-CN.md)

A PowerToys Run plugin that searches Chromium browser **history** and **bookmarks** with Omnibox-style ranking, URL deduplication, and offline website favicons.

## Key Features

- **Omnibox-style Multi-signal Ranking**: Scores results using `visit_count`, `typed_count`, recency (14-day half-life decay), bookmark bonus, match location (host / path segment / title prefix & word boundary), and `Network Action Predictor` entries. Supports multi-token `AND` search (e.g., `androws git`).
- **URL Normalization & Deduplication**: Automatically strips common tracking query parameters (`utm_*`, `fbclid`, `gclid`, `spm`, `clickStart`, `qt_source`, `scode`, etc.), merges duplicate history and bookmark entries, and sums visit counts.
- **Bookmarks & History**: Indexes `Bookmarks`, `History`, and predictor entries together, displaying bookmark folder and visit count in the subtitle (e.g., `[★ Work · 16x] URL`).
- **Offline Website Favicons**: Extracts the highest-resolution favicon from the browser's local `Favicons` SQLite database and caches icons by content hash under `%LOCALAPPDATA%\SmartBrowserSearch\Favicons\`. Works for intranet sites with zero network requests.
- **Quick Actions**: `Ctrl+C` copies the URL; `Ctrl+M` copies it as a Markdown link `[Title](URL)`.

## Supported Browsers

Google Chrome (incl. Beta / Dev / Canary), Microsoft Edge (incl. Beta / Dev / Canary), Brave, Vivaldi, Arc, Opera / Opera GX, Chromium, Cent Browser, Thorium, NAVER Whale, Wavebox.

## Installation

1. Download the archive for your architecture from [Releases](https://github.com/booyuan-git/PowerToys-Run-SmartBrowserSearch/releases/latest):
   - Most Windows PCs: `SmartBrowserSearch-<version>-x64.zip`
   - ARM64 devices: `SmartBrowserSearch-<version>-ARM64.zip`
2. Exit PowerToys and extract the `SmartBrowserSearch` folder into:
   ```text
   %LOCALAPPDATA%\Microsoft\PowerToys\PowerToys Run\Plugins\
   ```
3. Restart PowerToys.

> When upgrading, exit PowerToys and remove the existing `SmartBrowserSearch` folder before copying the new version.

## Usage & Settings

- **Default activation keyword**: `bs` (e.g., `bs androws`). Global search is enabled by default (`IsGlobal: true`) and the keyword can be customized in PowerToys Settings.
- **Available options** (PowerToys Settings → PowerToys Run → Plugins → Smart Browser Search):
  - `Maximum number of results`: Max results returned (default `15`)
  - `Browser profile`: Target a specific browser profile name; leave empty to load all profiles
  - `Include bookmarks` / `Include history`: Toggle bookmarks or history indexing
  - `Deduplicate URLs` / `Extra ignored query params`: Toggle URL deduplication and append comma-separated ignored query parameter names
  - `Bookmark score bonus`: Extra score added to bookmarks (default `25`)
  - `Global score boost`: Score offset for global PowerToys Run queries (default `0`)
  - `Show website favicons`: Display cached website favicons (default enabled)

## Building & Testing

Requires the .NET 9 SDK (to build the Windows plugin) and .NET 8 SDK (to run core unit tests).

```powershell
# Build and install locally on Windows
.\publish.ps1 -Platform x64
```

```bash
# Run cross-platform core unit tests
dotnet test tests/SmartBrowserSearch.Core.Tests/SmartBrowserSearch.Core.Tests.csproj -c Release
```

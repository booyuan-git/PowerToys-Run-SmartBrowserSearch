# Smart Browser Search

**English** | [简体中文](README.zh-CN.md)

Search Chromium browser **history** and **bookmarks** with Omnibox-style ranking, URL deduplication, and offline website favicons. Available for both **PowerToys Run** and **PowerToys Command Palette (CmdPal)**.

## Key Features

- **Omnibox-style Multi-signal Ranking**: Scores results using `visit_count`, `typed_count`, recency (14-day half-life decay), bookmark bonus, match location (host / path segment / title prefix & word boundary), and `Network Action Predictor` entries. Supports multi-token `AND` search (e.g., `androws git`).
- **URL Normalization & Deduplication**: Automatically strips common tracking query parameters (`utm_*`, `fbclid`, `gclid`, `spm`, `clickStart`, `qt_source`, `scode`, etc.), merges duplicate history and bookmark entries, and sums visit counts.
- **Bookmarks & History**: Indexes `Bookmarks`, `History`, and predictor entries together, displaying bookmark folder and visit count badges.
- **Offline Website Favicons**: Extracts the highest-resolution favicon from the browser's local `Favicons` SQLite database and caches icons by content hash under `%LOCALAPPDATA%\SmartBrowserSearch\Favicons\`. Works for intranet sites with zero network requests.
- **Bilingual UI**: Automatically adapts descriptions, settings, and context menus between English and Simplified Chinese based on the Windows UI language.
- **Quick Actions**: `Ctrl+C` copies the URL; `Ctrl+M` copies it as a Markdown link `[Title](URL)`.

## Supported Browsers

Google Chrome (incl. Beta / Dev / Canary), Microsoft Edge (incl. Beta / Dev / Canary), Brave, Vivaldi, Arc, Opera / Opera GX, Chromium, Cent Browser, Thorium, NAVER Whale, Wavebox.

## Editions & Installation

Download the latest packages from [Releases](https://github.com/booyuan-git/PowerToys-Run-SmartBrowserSearch/releases/latest):

### PowerToys Run Plugin (`Smart Browser Search`)

1. Download `SmartBrowserSearch-<version>-x64.zip` (or `ARM64`).
2. Exit PowerToys and extract the `SmartBrowserSearch` folder into:
   ```text
   %LOCALAPPDATA%\Microsoft\PowerToys\PowerToys Run\Plugins\
   ```
3. Restart PowerToys.

> When upgrading, exit PowerToys and remove the existing `SmartBrowserSearch` folder before copying the new version.

- **Default activation keyword**: `bs` (global search enabled by default; customizable in PowerToys Settings).
- **Settings** (`PowerToys Settings → PowerToys Run → Plugins → Smart Browser Search`):
  - `Maximum number of results` (default `15`)
  - `Browser profile` (leave empty to load all profiles)
  - `Include bookmarks` / `Include history`
  - `Deduplicate URLs` / `Extra ignored query params`
  - `Bookmark score bonus` (default `25`)
  - `Global score boost` (default `0`)
  - `Show website favicons` (default enabled)

### Command Palette Extension (`Smart Browser Search for CmdPal`)

Runs as an isolated out-of-process extension with both a top-level search page and a global fallback item in Command Palette.

> **Note**: Because the CI `.msix` packages are unsigned, trust a self-signed certificate whose `Subject` matches `Identity/@Publisher` in `src/SmartBrowserSearch.CmdPal/Package.appxmanifest` (currently `CN=booyuan-git`), or register unpacked via Windows Developer Mode.

- **Option A — Self-signed MSIX install**:
  1. Generate and trust a self-signed certificate once (Administrator PowerShell):
     ```powershell
     .\scripts\New-DevCert.ps1 -Subject "CN=<Identity-Publisher>"
     Import-Certificate -FilePath ".\certs\SmartBrowserSearch.cer" -CertStoreLocation Cert:\LocalMachine\Root
     ```
     *(Replace `<Identity-Publisher>` with the `Publisher` value in `Package.appxmanifest`, e.g., `booyuan-git` for the prebuilt CI package.)*
  2. Download `SmartBrowserSearch-CmdPal-x64.msix` (or `ARM64`), sign it with `signtool`, and double-click to install:
     ```powershell
     $signtool = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin" -Recurse -Filter signtool.exe |
       Where-Object { $_.FullName -like "*\x64\signtool.exe" } |
       Sort-Object FullName -Descending |
       Select-Object -First 1
     & $signtool.FullName sign /fd SHA256 /f ".\certs\SmartBrowserSearch.pfx" /p "SmartBrowserSearchDev!" "SmartBrowserSearch-CmdPal-x64.msix"
     ```
- **Option B — Developer Mode loose registration**:
  Enable Windows **Settings → System → For developers → Developer Mode**, then run:
  ```powershell
  .\scripts\Register-Dev.ps1 -Platform x64
  ```
- **Alias**: The Command Palette SDK does not allow extensions to preset a default alias. You can assign `bs` manually once under **Command Palette Settings → Extensions → Smart Browser Search for CmdPal**.

## Project Structure

```text
src/
├── SmartBrowserSearch.Core/                          # Shared ranking, dedup, SQLite/bookmark/favicon readers
├── Community.PowerToys.Run.Plugin.SmartBrowserSearch/ # PowerToys Run plugin (ZIP)
└── SmartBrowserSearch.CmdPal/                         # Command Palette extension (MSIX)
tests/
└── SmartBrowserSearch.Core.Tests/                     # Cross-platform xUnit tests
scripts/
├── New-DevCert.ps1                                    # Generate self-signed cert for MSIX signing
└── Register-Dev.ps1                                   # Loose registration for Developer Mode
```

## Building & Testing

Requires the .NET 8 SDK (core tests), .NET 9 SDK (PowerToys Run plugin), and .NET 10 SDK (Command Palette extension).

```powershell
# Build and install the PowerToys Run plugin locally on Windows
.\publish.ps1 -Platform x64
```

```bash
# Run cross-platform core unit tests
dotnet test tests/SmartBrowserSearch.Core.Tests/SmartBrowserSearch.Core.Tests.csproj -c Release
```

## License

[MIT](LICENSE) © booyuan

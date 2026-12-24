param(
    [ValidateSet("x64", "ARM64")]
    [string]$Platform = "x64",
    [switch]$SkipRestart
)

$ErrorActionPreference = "Stop"

$out = ".\PublishOutput"
$pluginDir = "$env:LOCALAPPDATA\Microsoft\PowerToys\PowerToys Run\Plugins\SmartBrowserSearch"
$csproj = "src\Community.PowerToys.Run.Plugin.SmartBrowserSearch\Community.PowerToys.Run.Plugin.SmartBrowserSearch.csproj"

if (Test-Path $out) {
    Remove-Item $out -Recurse -Force
}

dotnet publish $csproj -c Release -p:Platform=$Platform -o $out

Remove-Item "$out\Microsoft.Windows.SDK.NET.dll" -ErrorAction SilentlyContinue
Remove-Item "$out\WinRT.Runtime.dll" -ErrorAction SilentlyContinue

if (-not $SkipRestart) {
    Get-Process PowerToys* -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 500
}

if (Test-Path $pluginDir) {
    Remove-Item $pluginDir -Recurse -Force
}

New-Item -ItemType Directory -Path $pluginDir -Force | Out-Null
Copy-Item "$out\*" $pluginDir -Recurse -Force
Write-Host "Installed SmartBrowserSearch to: $pluginDir" -ForegroundColor Green
Write-Host "Please restart PowerToys if it is not running."

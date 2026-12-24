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

$hostPatterns = @(
    "Wox.Plugin.*",
    "Wox.Infrastructure.*",
    "PowerToys.Common.UI.*",
    "PowerToys.ManagedCommon.*",
    "PowerToys.Settings.UI.Lib.*",
    "Microsoft.Windows.SDK.NET.*",
    "WinRT.Runtime.*",
    "*.pdb"
)
Get-ChildItem $out -Recurse -File | Where-Object {
    $name = $_.Name
    $hostPatterns | Where-Object { $name -like $_ }
} | Remove-Item -Force
$keepRid = "win-$($Platform.ToLower())"
if (Test-Path "$out\runtimes") {
    Get-ChildItem "$out\runtimes" -Directory | Where-Object { $_.Name -ne $keepRid } | Remove-Item -Recurse -Force
    Remove-Item "$out\runtimes\$keepRid\lib" -Recurse -Force -ErrorAction SilentlyContinue
}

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

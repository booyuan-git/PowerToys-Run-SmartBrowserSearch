param(
    [ValidateSet("x64", "ARM64")]
    [string]$Platform = "x64",
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Debug"
)

$ErrorActionPreference = "Stop"

$csproj = "src\SmartBrowserSearch.CmdPal\SmartBrowserSearch.CmdPal.csproj"
$rid = "win-$($Platform.ToLower())"

Write-Host "Building SmartBrowserSearch.CmdPal ($Configuration | $Platform)..." -ForegroundColor Cyan
dotnet build $csproj -c $Configuration -p:Platform=$Platform -r $rid -p:GenerateAppxPackageOnBuild=false

$manifest = Get-ChildItem "src\SmartBrowserSearch.CmdPal\bin" -Recurse -Filter "AppxManifest.xml" |
    Sort-Object LastWriteTime -Descending |
    Select-Object -First 1

if (-not $manifest) {
    $manifest = Get-Item "src\SmartBrowserSearch.CmdPal\Package.appxmanifest"
}

Write-Host "Registering loose package (requires Windows Developer Mode): $($manifest.FullName)" -ForegroundColor Cyan
Add-AppxPackage -Register $manifest.FullName -ForceApplicationShutdown
Write-Host "Registered! Restart or reload Command Palette extensions to see Smart Browser Search." -ForegroundColor Green

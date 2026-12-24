param(
    [string]$Subject = "CN=booyuan-git",
    [string]$Password = "SmartBrowserSearchDev!",
    [string]$OutDir = ".\certs"
)

$ErrorActionPreference = "Stop"
New-Item -ItemType Directory -Path $OutDir -Force | Out-Null

$cert = New-SelfSignedCertificate -Type Custom `
    -Subject $Subject `
    -KeyUsage DigitalSignature `
    -FriendlyName "SmartBrowserSearch Dev Cert" `
    -CertStoreLocation "Cert:\CurrentUser\My" `
    -TextExtension @("2.5.29.37={text}1.3.6.1.5.5.7.3.3", "2.5.29.19={text}")

$cerPath = Join-Path $OutDir "SmartBrowserSearch.cer"
$pfxPath = Join-Path $OutDir "SmartBrowserSearch.pfx"
$securePwd = ConvertTo-SecureString -String $Password -Force -AsPlainText

Export-Certificate -Cert $cert -FilePath $cerPath | Out-Null
Export-PfxCertificate -Cert $cert -FilePath $pfxPath -Password $securePwd | Out-Null

Write-Host "Certificate created!" -ForegroundColor Green
Write-Host "  Thumbprint: $($cert.Thumbprint)"
Write-Host "  CER (trust on target PC): $cerPath"
Write-Host "  PFX (sign MSIX):          $pfxPath"
Write-Host ""
Write-Host "To trust on this PC (run PowerShell as Administrator):" -ForegroundColor Yellow
Write-Host "  Import-Certificate -FilePath `"$cerPath`" -CertStoreLocation Cert:\LocalMachine\Root"
Write-Host ""
Write-Host "To sign an MSIX:" -ForegroundColor Yellow
Write-Host "  signtool sign /fd SHA256 /f `"$pfxPath`" /p `"$Password`" SmartBrowserSearch.CmdPal.msix"

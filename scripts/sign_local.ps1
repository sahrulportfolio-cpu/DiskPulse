<#
.SYNOPSIS
    Optional local Authenticode self-signing helper for DiskPulse binaries.
    NOTE: Self-signed certificates are only trusted on PCs where you explicitly trust
    the certificate. For public distribution without Windows SmartScreen warnings on
    other people's computers, sign binaries with a publicly trusted CA certificate
    (e.g. DigiCert, Sectigo, Azure Trusted Signing, or SignPath.io for open-source repos).
#>
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$binDir = Join-Path $root 'bin'

$cert = Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert | Where-Object { $_.Subject -eq 'CN=DiskPulse Local Developer' } | Select-Object -First 1
if (-not $cert) {
    Write-Output "Creating local self-signed Code Signing certificate (CurrentUser\My)..."
    $cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject 'CN=DiskPulse Local Developer' -CertStoreLocation 'Cert:\CurrentUser\My' -NotAfter (Get-Date).AddYears(3)
}

foreach ($exe in @('DiskPulsePortable.exe', 'DiskPulseSetup.exe')) {
    $path = Join-Path $binDir $exe
    if (Test-Path $path) {
        $sig = Set-AuthenticodeSignature -FilePath $path -Certificate $cert -HashAlgorithm SHA256
        Write-Output ("Signed {0}: Status={1}" -f $exe, $sig.Status)
    }
}
$binSetup = Join-Path $binDir 'DiskPulseSetup.exe'
$rootSetup = Join-Path $root 'DiskPulseSetup.exe'
if (Test-Path $binSetup) {
    Copy-Item -Path $binSetup -Destination $rootSetup -Force
}

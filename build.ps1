$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$outDir = Join-Path $root 'bin'
$objDir = Join-Path $root 'obj'
$assetsDir = Join-Path $root 'assets'
New-Item -ItemType Directory -Path $outDir -Force | Out-Null
New-Item -ItemType Directory -Path $objDir -Force | Out-Null

$icoPath = Join-Path $assetsDir 'DiskPulse.ico'
$pngPath = Join-Path $assetsDir 'DiskPulse.png'
$fontMedPath = Join-Path $assetsDir 'fonts\PlusJakartaSans-Medium.ttf'
$fontSemiPath = Join-Path $assetsDir 'fonts\PlusJakartaSans-SemiBold.ttf'
$fontBoldPath = Join-Path $assetsDir 'fonts\PlusJakartaSans-Bold.ttf'
$licPath = Join-Path $root 'LICENSE.txt'
$manifest = Join-Path $root 'app.manifest'

if (-not (Test-Path $icoPath) -or -not (Test-Path $pngPath)) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'scripts\make_icons.ps1')
}

$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'

# 1. Compile DiskPulse.exe (for embedding in Setup) and copy as bin\DiskPulsePortable.exe
$appObjOut = Join-Path $objDir 'DiskPulse.exe'
$portableOut = Join-Path $outDir 'DiskPulsePortable.exe'
$legacyAppOut = Join-Path $outDir 'DiskPulse.exe'
if (Test-Path $legacyAppOut) { Remove-Item $legacyAppOut -Force }
$appSources = @(
    (Join-Path $root 'Properties\AssemblyInfo.cs'),
    (Join-Path $root 'Program.cs'),
    (Join-Path $root 'Models\DiskModels.cs'),
    (Join-Path $root 'Core\Loc.cs'),
    (Join-Path $root 'Core\AppConfig.cs'),
    (Join-Path $root 'Core\HistoryStore.cs'),
    (Join-Path $root 'Core\ReportExporter.cs'),
    (Join-Path $root 'Core\UpdateChecker.cs'),
    (Join-Path $root 'Hardware\NativeInterop.cs'),
    (Join-Path $root 'Hardware\SmartCatalog.cs'),
    (Join-Path $root 'Hardware\HealthCalculator.cs'),
    (Join-Path $root 'Hardware\DiskScanner.cs'),
    (Join-Path $root 'Hardware\SurfaceTester.cs'),
    (Join-Path $root 'Hardware\SelfTestRunner.cs'),
    (Join-Path $root 'Hardware\LivePerfMonitor.cs'),
    (Join-Path $root 'Hardware\ApmAamController.cs'),
    (Join-Path $root 'UI\Theme.cs'),
    (Join-Path $root 'UI\VectorIcons.cs'),
    (Join-Path $root 'UI\ChromeControls.cs'),
    (Join-Path $root 'UI\Panels\OverviewAndSmartViews.cs'),
    (Join-Path $root 'UI\Panels\DiagnosticViews.cs'),
    (Join-Path $root 'UI\Panels\InfoAndSettingsViews.cs'),
    (Join-Path $root 'UI\MainForm.cs')
)

$appArgs = @(
    '/nologo',
    '/target:winexe',
    '/platform:x64',
    '/optimize+',
    "/out:$appObjOut",
    "/win32manifest:$manifest",
    "/win32icon:$icoPath",
    "/resource:$pngPath,DiskPulse.png",
    "/resource:$icoPath,DiskPulse.ico",
    "/resource:$fontMedPath,PlusJakartaSans-Medium.ttf",
    "/resource:$fontSemiPath,PlusJakartaSans-SemiBold.ttf",
    "/resource:$fontBoldPath,PlusJakartaSans-Bold.ttf",
    "/resource:$licPath,LICENSE.txt",
    '/reference:System.dll',
    '/reference:System.Core.dll',
    '/reference:System.Drawing.dll',
    '/reference:System.Windows.Forms.dll',
    '/reference:System.Management.dll'
) + $appSources

& $csc @appArgs
if ($LASTEXITCODE -ne 0) { throw "DiskPulse.exe compilation failed (exit $LASTEXITCODE)" }
Copy-Item -Path $appObjOut -Destination $portableOut -Force
$appInfo = Get-Item $portableOut
Write-Output ("PORTABLE OK    : {0} ({1:0.0} KB)" -f $appInfo.FullName, ($appInfo.Length / 1KB))

# 2. Compile DiskPulseSetup.exe (and sync root copy for direct Code -> Download ZIP users)
$setupOut = Join-Path $outDir 'DiskPulseSetup.exe'
$rootSetupOut = Join-Path $root 'DiskPulseSetup.exe'
$setupArgs = @(
    '/nologo',
    '/target:winexe',
    '/platform:x64',
    '/optimize+',
    "/out:$setupOut",
    "/win32manifest:$manifest",
    "/win32icon:$icoPath",
    "/resource:$appObjOut,DiskPulse.exe",
    "/resource:$pngPath,DiskPulse.png",
    "/resource:$icoPath,DiskPulse.ico",
    "/resource:$fontMedPath,PlusJakartaSans-Medium.ttf",
    "/resource:$fontSemiPath,PlusJakartaSans-SemiBold.ttf",
    "/resource:$fontBoldPath,PlusJakartaSans-Bold.ttf",
    "/resource:$licPath,LICENSE.txt",
    '/reference:System.dll',
    '/reference:System.Core.dll',
    '/reference:System.Drawing.dll',
    '/reference:System.Windows.Forms.dll',
    (Join-Path $root 'Installer\AssemblyInfoSetup.cs'),
    (Join-Path $root 'Installer\SetupMain.cs')
)

& $csc @setupArgs
if ($LASTEXITCODE -ne 0) { throw "DiskPulseSetup.exe compilation failed (exit $LASTEXITCODE)" }
Copy-Item -Path $setupOut -Destination $rootSetupOut -Force
$setupInfo = Get-Item $setupOut
Write-Output ("SETUP BUILD OK : {0} ({1:0.0} KB)" -f $setupInfo.FullName, ($setupInfo.Length / 1KB))
Write-Output ("ROOT SETUP OK  : {0}" -f $rootSetupOut)

# 3. Generate SHA-256 checksums for release integrity verification
$hSetup = (Get-FileHash $setupOut -Algorithm SHA256).Hash
$hPortable = (Get-FileHash $portableOut -Algorithm SHA256).Hash
$sumsPath = Join-Path $outDir 'SHA256SUMS.txt'
@(
    "# DiskPulse v2.3.0 SHA-256 Checksums"
    "$hSetup  DiskPulseSetup.exe"
    "$hPortable  DiskPulsePortable.exe"
) | Set-Content -Path $sumsPath -Encoding UTF8
Write-Output ("CHECKSUMS OK   : {0}" -f $sumsPath)

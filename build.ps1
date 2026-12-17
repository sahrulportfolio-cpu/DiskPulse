$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$outDir = Join-Path $root 'bin'
$assetsDir = Join-Path $root 'assets'
New-Item -ItemType Directory -Path $outDir -Force | Out-Null

$icoPath = Join-Path $assetsDir 'DiskPulse.ico'
$pngPath = Join-Path $assetsDir 'DiskPulse.png'
$licPath = Join-Path $root 'LICENSE.txt'
$manifest = Join-Path $root 'app.manifest'

if (-not (Test-Path $icoPath) -or -not (Test-Path $pngPath)) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'scripts\make_icons.ps1')
}

$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'

# 1. Compile DiskPulse.exe
$appOut = Join-Path $outDir 'DiskPulse.exe'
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
    "/out:$appOut",
    "/win32manifest:$manifest",
    "/win32icon:$icoPath",
    "/resource:$pngPath,DiskPulse.png",
    "/resource:$icoPath,DiskPulse.ico",
    "/resource:$licPath,LICENSE.txt",
    '/reference:System.dll',
    '/reference:System.Core.dll',
    '/reference:System.Drawing.dll',
    '/reference:System.Windows.Forms.dll',
    '/reference:System.Management.dll'
) + $appSources

& $csc @appArgs
if ($LASTEXITCODE -ne 0) { throw "DiskPulse.exe compilation failed (exit $LASTEXITCODE)" }
$appInfo = Get-Item $appOut
Write-Output ("APP BUILD OK   : {0} ({1:0.0} KB)" -f $appInfo.FullName, ($appInfo.Length / 1KB))

# 2. Compile DiskPulseSetup.exe
$setupOut = Join-Path $outDir 'DiskPulseSetup.exe'
$setupArgs = @(
    '/nologo',
    '/target:winexe',
    '/platform:x64',
    '/optimize+',
    "/out:$setupOut",
    "/win32manifest:$manifest",
    "/win32icon:$icoPath",
    "/resource:$appOut,DiskPulse.exe",
    "/resource:$pngPath,DiskPulse.png",
    "/resource:$icoPath,DiskPulse.ico",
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
$setupInfo = Get-Item $setupOut
Write-Output ("SETUP BUILD OK : {0} ({1:0.0} KB)" -f $setupInfo.FullName, ($setupInfo.Length / 1KB))

# 3. Generate SHA-256 checksums for release integrity verification
$h1 = (Get-FileHash $appOut -Algorithm SHA256).Hash
$h2 = (Get-FileHash $setupOut -Algorithm SHA256).Hash
$sumsPath = Join-Path $outDir 'SHA256SUMS.txt'
@(
    "# DiskPulse v2.1.0 SHA-256 Checksums"
    "$h1  DiskPulse.exe"
    "$h2  DiskPulseSetup.exe"
) | Set-Content -Path $sumsPath -Encoding UTF8
Write-Output ("CHECKSUMS OK   : {0}" -f $sumsPath)

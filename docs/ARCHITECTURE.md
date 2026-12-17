# DiskPulse Technical Architecture

This document describes how **DiskPulse** reads hardware storage telemetry natively on Windows without third-party helper binaries (`smartctl.exe`), how it evaluates drive health, and how the UI and installer are structured.

---

## 1. Design Goals & Constraints

1. **Zero External Runtime Dependencies:** Compiles directly with Windows' inbox .NET Framework 4.8 (`csc.exe` x64) into a single standalone `.exe` (~676 KB) with embedded icon, logo, and license resources.
2. **Minimal Memory Footprint:** Uses hardware-accelerated GDI+ custom-rendered WinForms with Per-Monitor V2 DPI awareness rather than Chromium/WebView2, keeping startup Working Set around **~15 MB** (and `0 MB` when closed).
3. **100% Non-Destructive Diagnostics:** Every raw disk query, Surface Read Scan, and Random Seek Benchmark opens `\\.\PhysicalDriveN` read-only (`GENERIC_READ`) or issues standard non-destructive S.M.A.R.T. / Self-Test control commands.
4. **Zero Unwanted System Footprint:** Never writes Windows Explorer drive-icon registry overrides (`Applications\Explorer.exe\Drives` or `DriveIcons`), never installs kernel drivers, and never enables autorun without explicit user opt-in.

---

## 2. Project Structure

```text
DiskPulse/
├── Program.cs                        # Entry point, CLI flags (--dump, --capture, --minimized)
├── app.manifest                      # PerMonitorV2 DPI awareness + requireAdministrator UAC
├── build.ps1                         # Zero-dependency build script (App + Setup + SHA256SUMS)
├── LICENSE.txt                       # MIT License & EULA embedded into app and installer
├── Properties/
│   └── AssemblyInfo.cs               # Win32 FileVersion & Publisher metadata
├── assets/
│   ├── DiskPulse.ico                 # Multi-res Windows icon (16..256 px PNG-in-ICO)
│   └── DiskPulse.png                 # 256x256 transparent squircle logo
├── scripts/
│   ├── make_icons.ps1                # Anti-aliased squircle mask & ICO builder
│   └── sign_local.ps1                # Optional local Authenticode self-signing helper
├── Models/
│   └── DiskModels.cs                 # DiskInfo, SmartAttribute, SmartOffset, ApmAamInfo, VolumeInfo
├── Core/
│   ├── AppConfig.cs                  # INI config, opt-in HKCU autorun, per-serial error offsets
│   ├── HistoryStore.cs               # Persistent multi-day CSV history (%LocalAppData%\DiskPulse)
│   ├── Loc.cs                        # Bilingual EN / ID localization & SMART attribute glossary
│   ├── ReportExporter.cs             # Styled Dark HTML, TXT, and JSON report generator
│   └── UpdateChecker.cs              # On-demand TLS 1.2 GitHub Releases checker
├── Hardware/
│   ├── NativeInterop.cs              # Win32 IOCTL constants, x64 structs, DWM dark chrome APIs
│   ├── DiskScanner.cs                # 7-layer multi-protocol drive & SMART scanner
│   ├── SmartCatalog.cs               # HDD & SSD vendor-specific ATA attribute catalog
│   ├── HealthCalculator.cs           # NVMe / SATA SSD / HDD health scoring & diagnosis engine
│   ├── SurfaceTester.cs              # Raw FILE_FLAG_NO_BUFFERING surface scanner & seek benchmark
│   ├── SelfTestRunner.cs             # ATA (0xD4) & NVMe (0x14) firmware self-test runner & poller
│   ├── LivePerfMonitor.cs            # PhysicalDisk PerformanceCounter real-time I/O sampler
│   └── ApmAamController.cs           # ATA SET FEATURES (0xEF) APM & AAM controller
├── UI/
│   ├── Theme.cs                      # Matte-obsidian color tokens, fonts, dynamic tray icon renderer
│   ├── VectorIcons.cs                # Custom 1.5px anti-aliased vector navigation glyphs
│   ├── ChromeControls.cs             # SidebarNav, DriveCardStrip, DarkStepper, DarkSelect, SurfaceMap
│   ├── MainForm.cs                   # Frameless rounded Windows 11 shell, WM_DEVICECHANGE hot-plug, Tray
│   └── Panels/
│       ├── OverviewAndSmartViews.cs  # Overview cards/gauges + SMART grid/inspector/offsets
│       ├── DiagnosticViews.cs        # Temp/Health trends, Surface Test + Self-Test, Live Performance
│       └── InfoAndSettingsViews.cs   # Hardware spec/TRIM/APM-AAM + Settings/Alerts/Updates
└── Installer/
    ├── AssemblyInfoSetup.cs          # Installer Win32 version metadata
    └── SetupMain.cs                  # Self-contained dark Setup Wizard & Clean Uninstaller
```

---

## 3. Multi-Layer Hardware Telemetry Engine

`DiskScanner.ScanAllDisks()` enumerates physical drives via `Win32_DiskDrive`, enriches metadata and mounted volumes via `root\Microsoft\Windows\Storage` (`MSFT_Disk`, `MSFT_PhysicalDisk`, `MSFT_Partition`, `MSFT_Volume`, `MSFT_StorageReliabilityCounter`), and probes raw hardware S.M.A.R.T. in strict priority order:

| Priority | Protocol / IOCTL | Target Hardware |
| :---: | :--- | :--- |
| 1 | `IOCTL_STORAGE_QUERY_PROPERTY` (`StorageAdapterProtocolSpecificProperty` / `StorageDeviceProtocolSpecificProperty`, `NVMeDataTypeLogPage`, Page `0x02`) | Internal **NVMe SSDs** (`stornvme.sys`) |
| 2 | `IOCTL_SCSI_PASS_THROUGH_DIRECT` — **SAT-16 (`0x85`)** & **SAT-12 (`0xA1`)** | **USB-to-SATA Enclosures** (JMicron, ASMedia, Realtek, WD/Seagate externals) & SAS/HBA |
| 3 | `IOCTL_SCSI_PASS_THROUGH_DIRECT` — **Realtek RTL9210 (`0xE6`)** | **USB-to-NVMe Enclosures** |
| 4 | `SMART_RCV_DRIVE_DATA` (`0x0007C088`) | Standard internal **SATA HDDs & SATA SSDs** |
| 5 | `IOCTL_ATA_PASS_THROUGH` (`0x0004D02C`) | SATA controllers blocking legacy `SMART_RCV_DRIVE_DATA` |
| 6 | WMI `root\wmi` (`MSStorageDriver_ATAPISmartData` + `FailurePredictThresholds`) | Legacy / virtualized ATA bridges |
| 7 | `MSFT_StorageReliabilityCounter` | Generic Windows Storage fallback |

### Additional Hardware Descriptors
- **SSD TRIM Support:** Queries `IOCTL_STORAGE_QUERY_PROPERTY` (`StorageDeviceTrimProperty = 8`) cross-checked with `HKLM\SYSTEM\CurrentVersion\Control\FileSystem\DisableDeleteNotify`.
- **Disk Write Cache:** Queries `IOCTL_STORAGE_QUERY_PROPERTY` (`StorageDeviceWriteCacheProperty = 4`) for `Write-Back` / `Write-Through` / `Disabled` state.
- **ATA APM & AAM:** Reads `IDENTIFY DEVICE` (`0xEC`) words `83`, `86`, `91`, and `94`; modifies levels via `SET FEATURES` (`0xEF`, subcommands `0x05` / `0x85` for APM and `0x42` / `0xC2` for AAM).

---

## 4. Health & Wear Scoring Model (`HealthCalculator`)

- **NVMe SSDs:** `Health = clamp(100 - PercentageUsed, 0, 100)`, penalized for `MediaErrors > 0`, `AvailableSpare < 20%`, or non-zero `CriticalWarning` bits.
- **SATA SSDs:** Resolves vendor remaining-life attributes (`0xE7` Phison/Apacer/Kingston raw & normalized handling, `0xA9` Remaining Lifetime %, `0xCA` Crucial Percent Used, `0xB1` Samsung Wear Leveling, `0xE9` Media Wearout) plus Windows Reliability `Wear`, then applies penalties for retired blocks (`0x05`), pending (`0xC5`), and uncorrectable (`0xC6`) sectors.
- **Mechanical HDDs:** Starts at `100%`, applies progressive penalties for effective `Reallocated Sectors (0x05)`, `Current Pending Sectors (0xC5)`, and `Offline Uncorrectable Sectors (0xC6)`, plus threshold breaches (`Current <= Threshold`). `UltraDMA CRC Errors (0xC7)` reduce Performance score rather than Health, since CRC errors reflect SATA cabling.
- **Error Offset Calibration:** User-defined per-serial offsets stored in `%LocalAppData%\DiskPulse\settings.ini` adjust historical counters before scoring without altering raw hardware values.

---

## 5. Raw Surface Diagnostics & Self-Tests

- **Surface Read Test (`SurfaceTester`):** Opens `\\.\PhysicalDriveN` with `GENERIC_READ` + `FILE_FLAG_NO_BUFFERING` (sector-aligned 4 KB / 1 MB reads) to bypass Windows filesystem cache and measure true media response time per block (`< 45 ms` Fast, `45–180 ms` Normal, `> 180 ms` Slow/Weak, read failure = Bad).
- **Random Seek & Sequential Benchmark:** Performs 64 MB unbuffered sequential read at 10% disk offset plus 120 random 4 KB unbuffered seeks across the full LBA span.
- **Hardware Self-Tests (`SelfTestRunner`):**
  - **SATA:** Sends ATA `SMART_EXECUTE_OFFLINE_IMMEDIATE` (`0xD4`) with subcommand `0x01` (Short), `0x02` (Extended), or `0x7F` (Abort); polls byte `363` of SMART Attribute Data every 5 seconds.
  - **NVMe:** Sends `IOCTL_STORAGE_PROTOCOL_COMMAND` (`Opcode 0x14` Device Self-Test); polls NVMe Log Page `0x06` every 5 seconds.

---

## 6. Windows Installer & Clean Uninstaller (`Installer/SetupMain.cs`)

`DiskPulseSetup.exe` embeds `DiskPulse.exe`, `DiskPulse.ico`, `DiskPulse.png`, and `LICENSE.txt` as managed assembly resources:
- Installs to `%ProgramFiles%\DiskPulse` (user-customizable).
- Copies itself as `Uninstall.exe` into the target folder.
- Registers `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\DiskPulse` (64-bit hive) so Windows Settings → Installed Apps and Control Panel → Programs and Features manage it natively.
- Uninstallation kills any running `DiskPulse` process, deletes shortcuts, removes `HKCU\...\Run\DiskPulse` and `Uninstall\DiskPulse`, optionally removes `%LocalAppData%\DiskPulse`, and cleans up `Uninstall.exe` cleanly upon exit.

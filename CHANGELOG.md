# Changelog

All notable changes to **DiskPulse** are documented here.

## [2.3.0] — 2026-12-18
### Added
- **Instant Dark / Light Mode Theme Switcher:** Added a quick Sun/Moon toggle button in the top header bar and a **Color Theme** selector (`Dark (Obsidian)` / `Light (Alabaster)`) in *Settings*, persisted in `settings.ini` with live DWM window chrome and scrollbar theme updates.
- **Embedded Plus Jakarta Sans Typography:** Embedded **Plus Jakarta Sans** (`Medium`, `SemiBold`, `Bold`) directly into `DiskPulse.exe` via `AddFontMemResourceEx` + `PrivateFontCollection` (zero system font installation required) and enlarged UI typography by `+2px` for sharper readability.

### Fixed
- **High-DPI Display Scaling Overlap (125%–200%):** Fixed clipped text and overlapping progress bars on Windows laptops using 125%–200% display scaling (`PerMonitorV2`). Locked font pixel metrics and all custom-painted layouts/controls to a unified DPI scale factor (`Theme.Scale`) with dynamic text-width measurement in `PulseGaugeBar` and screen working-area window clamping.

## [2.2.0] — 2026-12-17
### Added
- **Reinitialise Disk Surface (Destructive Zero-Fill + Verify):** Full LBA zero-fill (`0x00`) with immediate read verification and automatic 4 KB sector-level fallback to force HDD firmware remapping of weak/pending sectors (`0xC5`).
- **Repair Weak Sectors (Read-Rewrite-Verify):** Full-surface scanner that leaves healthy sectors untouched and performs targeted 4 KB read-rewrite-verify only on slow (`>180 ms`) or unreadable sectors to trigger firmware refresh/remapping.
- **Native Volume Lock & Dismount:** Clean `FSCTL_LOCK_VOLUME`, `FSCTL_DISMOUNT_VOLUME`, and `IOCTL_DISK_UPDATE_PROPERTIES` handling with 4096-byte aligned unbuffered write-through I/O.
- **Multi-Layer Safety Guardrails:** Hard-block on the active Windows OS system disk, SSD TBW endurance advisory banner, and Matte Obsidian dark confirmation dialog requiring manual typed confirmation (`ERASE` / `REPAIR`).
- **Remapped / Repaired Block Visualization & Auto S.M.A.R.T. Refresh:** Purple (`#A855F7`) block indicator in the Surface Map HUD and automatic S.M.A.R.T. telemetry refresh after write operations complete.

## [2.1.0] — 2026-12-17
### Added
- **Bilingual UI (`EN` / `ID`):** Instant language switching between English and Bahasa Indonesia (labels, health diagnostics, and S.M.A.R.T. attribute descriptions).
- **S.M.A.R.T. Attribute Inspector:** Interactive bottom panel explaining the diagnostic meaning and severity of any selected ATA or NVMe attribute.
- **Pure Dark Custom Controls:** Replaced native Win32 white `ComboBox` and gray `NumericUpDown` spinners with custom matte-obsidian `DarkSelect` and `DarkStepper` controls.
- **USB Hot-Plug Auto-Detection:** Automatic debounced drive refresh on `WM_DEVICECHANGE` when plugging or unplugging external USB drives.
- **Health % Trend Chart:** Added `Temperature (°C)` / `Health (%)` toggle in *Trends & Temp* backed by persistent multi-day `history.csv`.
- **Surface Map Hover HUD:** Hovering any block in Surface Diagnostics shows block index, exact GB offset, and read latency (`ms`).
- **Auto-Polling Hardware Self-Test:** Automatic 5-second firmware progress polling with animated progress bar and completion notification.
- **SSD TRIM & Disk Write Cache Detection:** Native `IOCTL_STORAGE_QUERY_PROPERTY` descriptors shown in *Drive Information*.
- **Multi-Drive Overflow Support:** Horizontal paging/scroll controls in `DriveCardStrip` when more than 4 drives are connected.
- **On-Demand Update Checker & Release Integrity:** Built-in GitHub Releases update checker, Win32 assembly version metadata, automated `SHA256SUMS.txt`, and local self-signing helper (`scripts/sign_local.ps1`).

## [2.0.0] — 2026-12-17
### Added
- Complete matte-obsidian UI redesign with frameless Windows 11 rounded shell, custom vector sidebar navigation, and modular drive cards.
- Custom DiskPulse multi-resolution squircle icon (`16px`–`256px`).
- Native USB external enclosure support via SCSI SAT-16 (`0x85`), SAT-12 (`0xA1`), and Realtek RTL9210 NVMe-over-USB (`0xE6`).
- Non-destructive Surface Read Scanner (400 / 1,000 blocks) and Hardware S.M.A.R.T. Short/Extended Self-Test.
- Real-time Disk Performance Monitor (`PhysicalDisk` counters) and Sequential Read + Random Seek Benchmark.
- S.M.A.R.T. Error Offset Calibration saved per drive serial.
- ATA APM & AAM Acoustic/Power Management controls.
- Persistent multi-day temperature & health history log (`%LocalAppData%\DiskPulse\history.csv`).
- Optional (off-by-default) System Tray live temperature icon, Windows Autorun, and Thermal/Health Alerts.
- Multi-format report exporter (Dark HTML, TXT, JSON).
- Native dark-mode Windows Installer & Clean Uninstaller (`DiskPulseSetup.exe`) with EULA and full Windows Installed Apps registration.

## [1.0.0] — 2026-12-17
### Added
- Initial lightweight standalone portable release with native NVMe Health Log (`0x02`) and ATA S.M.A.R.T. scanning, Phison/Apacer `0xE7` wear decoding, and dark master-detail UI.

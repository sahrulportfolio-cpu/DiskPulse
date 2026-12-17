<p align="center">
  <img src="assets/DiskPulse.png" alt="DiskPulse Icon" width="112" />
</p>

<h1 align="center">DiskPulse</h1>

<p align="center">
  <strong>Lightweight, Free, Open-Source Windows Disk Health & S.M.A.R.T. Diagnostics</strong><br />
  Native Win32 NVMe / SATA / USB SAT telemetry · Zero Forced Autorun · Zero Bloat · Matte-Obsidian Dark UI
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011%20(x64)-10E88A?style=flat-square&logo=windows&logoColor=10E88A&labelColor=1C1C20" alt="Windows 10/11 x64" />
  <img src="https://img.shields.io/badge/Version-2.1.0-06D6D6?style=flat-square&labelColor=1C1C20" alt="Version 2.1.0" />
  <img src="https://img.shields.io/badge/Binary-~676%20KB-10E88A?style=flat-square&labelColor=1C1C20" alt="676 KB Binary" />
  <img src="https://img.shields.io/badge/RAM-~15%20MB-06D6D6?style=flat-square&labelColor=1C1C20" alt="15 MB RAM" />
  <img src="https://img.shields.io/badge/License-MIT%20Freeware-F0F1F4?style=flat-square&labelColor=1C1C20" alt="MIT License" />
</p>

<p align="center">
  <a href="https://github.com/sahrulportfolio-cpu/DiskPulse/releases/latest/download/DiskPulseSetup.exe">
    <img src="https://img.shields.io/badge/Download_Installer-DiskPulseSetup.exe_(v2.1.0)-10E88A?style=for-the-badge&logo=windows&logoColor=10E88A&labelColor=1C1C20" alt="Download DiskPulseSetup.exe (Windows Installer)" />
  </a>
  &nbsp;
  <a href="https://github.com/sahrulportfolio-cpu/DiskPulse/releases/latest/download/DiskPulsePortable.exe">
    <img src="https://img.shields.io/badge/Download_Portable-DiskPulsePortable.exe-06D6D6?style=for-the-badge&labelColor=1C1C20" alt="Download DiskPulsePortable.exe (No Install)" />
  </a>
  &nbsp;
  <a href="https://youtu.be/vg_CcQgvvw0">
    <img src="https://img.shields.io/badge/Watch_Intro-YouTube_(1:33)-FF0033?style=for-the-badge&logo=youtube&logoColor=FFFFFF&labelColor=1C1C20" alt="Watch DiskPulse Introduction on YouTube" />
  </a>
</p>

<p align="center">
  <sub>Recommended: <b>DiskPulseSetup.exe</b> (Windows Installer + Clean Uninstaller) · Or grab <code>DiskPulseSetup.exe</code> directly from <b>Code → Download ZIP</b> · <a href="https://github.com/sahrulportfolio-cpu/DiskPulse/releases/latest">All Releases & SHA-256</a></sub>
</p>

---

**DiskPulse** is a native Windows desktop alternative to Hard Disk Sentinel built with **zero external binaries** (no `smartctl.exe`, no Electron, no WebView2), **zero background services**, **zero forced autorun**, and **zero Windows Explorer icon registry hacks**. Close the window and DiskPulse exits completely to `0% CPU` and `0 MB RAM`.

## Introduction Video

<p align="center">
  <a href="https://youtu.be/vg_CcQgvvw0" title="Watch DiskPulse v2.1 Introduction on YouTube">
    <img src="docs/screenshots/youtube-intro.jpg" alt="Watch DiskPulse v2.1 Introduction Video on YouTube" width="880" />
  </a>
  <br />
  <sub>▶ Click the thumbnail above to watch the <b>DiskPulse v2.1 Introduction & Walkthrough</b> on <a href="https://youtu.be/vg_CcQgvvw0">YouTube</a> (1080p 60fps).</sub>
</p>

---

## Highlights & Feature Comparison

| Feature | DiskPulse v2.1 (Free) | Hard Disk Sentinel (Free / Pro) |
| :--- | :---: | :---: |
| **Price & License** | **100% Free (MIT)** | Free (limited) / Paid Pro |
| **Executable Size** | **~676 KB** (single standalone `.exe`) | ~35–40 MB installed |
| **Startup RAM Footprint** | **~15 MB** (`0 MB` when closed) | ~20–45 MB (24/7 service/tray) |
| **Forced Autorun / Background Service** | **No** (strictly opt-in, Off by default) | Yes by default |
| **Modifies Explorer Drive Icons** | **Never** (prevents broken blank icons) | Yes (can leave broken icons on uninstall) |
| **Native NVMe Health Log (`0x02`)** | Yes | Yes |
| **Native SATA / ATA S.M.A.R.T.** | Yes | Yes |
| **USB External Enclosures (SAT-16/12 & RTL9210)** | Yes | Yes |
| **S.M.A.R.T. Attribute Explanations & Error Offsets** | Yes (`EN` & `ID`) | Yes (Pro) |
| **Non-Destructive Surface Read Test (Block Map)** | Yes (400 / 1,000 blocks + hover HUD) | Pro only |
| **Hardware Firmware S.M.A.R.T. Self-Test** | Yes (Short / Extended + Auto-Poll) | Yes |
| **Live Read/Write MB/s & Random Seek Benchmark** | Yes | Pro only |
| **Multi-Day Temperature & Health % Trends** | Yes (`%LocalAppData%\DiskPulse\history.csv`) | Yes |
| **SSD TRIM & Disk Write Cache Inspection** | Yes | Yes |
| **ATA APM / AAM Power & Acoustic Control** | Yes | Yes |
| **Dark HTML / TXT / JSON Report Export** | Yes | Pro only (HTML/XML) |
| **USB Hot-Plug Auto-Detection** | Yes (`WM_DEVICECHANGE`) | Yes |
| **Windows Installer + Clean Uninstaller** | Yes (`DiskPulseSetup.exe`) | Yes |

---

## Screenshots

<p align="center">
  <img src="docs/screenshots/overview.png" alt="DiskPulse Overview" width="880" />
</p>

| S.M.A.R.T. Telemetry & Offset Calibration | Surface Diagnostics & Hardware Self-Test |
| :---: | :---: |
| ![S.M.A.R.T. View](docs/screenshots/smart.png) | ![Surface Test View](docs/screenshots/surface-test.png) |

| Thermal & Health Trends | Live Performance & Seek Benchmark |
| :---: | :---: |
| ![Temperature View](docs/screenshots/temperature.png) | ![Performance View](docs/screenshots/performance.png) |

| Drive Info, Volumes, TRIM & APM/AAM | Pure Dark Settings & Alerts |
| :---: | :---: |
| ![Drive Info View](docs/screenshots/drive-info.png) | ![Settings View](docs/screenshots/settings.png) |

| Dark Windows Setup Wizard | License Agreement (EULA) |
| :---: | :---: |
| ![Setup Welcome](docs/screenshots/setup-welcome.png) | ![Setup License](docs/screenshots/setup-license.png) |

---

## Download & Installation

Click the download buttons above, grab the files from **[GitHub Releases](https://github.com/sahrulportfolio-cpu/DiskPulse/releases/latest)**, or run **`DiskPulseSetup.exe`** directly from **`Code → Download ZIP`**:

1. **Standard Windows Installer (Recommended):** Download & run **[`DiskPulseSetup.exe`](https://github.com/sahrulportfolio-cpu/DiskPulse/releases/latest/download/DiskPulseSetup.exe)**
   - Guided dark-mode Setup Wizard with License Agreement (EULA), custom destination folder (`C:\Program Files\DiskPulse`), optional Desktop/Start Menu shortcuts, and full registration in **Windows Settings → Installed Apps** & **Control Panel → Programs and Features**.
   - Autorun and System Tray monitor remain **unchecked by default**.
   - Includes a clean **`Uninstall.exe`** that removes all binaries, shortcuts, and registry entries without residue.
2. **Portable Edition (No Install):** Download & run **[`DiskPulsePortable.exe`](https://github.com/sahrulportfolio-cpu/DiskPulse/releases/latest/download/DiskPulsePortable.exe)** directly from any folder or USB stick — no installation required.
3. **Verify Integrity (Optional):** Compare SHA-256 hashes against `SHA256SUMS.txt` attached to each release:
   ```powershell
   Get-FileHash .\DiskPulseSetup.exe -Algorithm SHA256
   ```

> **Note on Administrator Privileges (UAC):** Reading low-level NVMe, ATA S.M.A.R.T., USB SAT, and raw sector blocks directly from `\\.\PhysicalDriveN` requires Windows Administrator privileges. DiskPulse embeds a standard `requireAdministrator` manifest and never installs hidden kernel drivers or services.

---

## Building from Source

DiskPulse compiles using **only the C# compiler built into Windows** (`.NET Framework 4.8` `csc.exe`) — **zero Visual Studio, zero .NET SDK downloads, and zero NuGet packages required**.

```powershell
git clone https://github.com/sahrulportfolio-cpu/DiskPulse.git
cd DiskPulse
.\build.ps1
```

Build outputs are placed in `bin/` (and `DiskPulseSetup.exe` is also synced to the repository root):
- `bin\DiskPulseSetup.exe` — self-contained installer & uninstaller
- `bin\DiskPulsePortable.exe` — standalone portable application
- `bin\SHA256SUMS.txt` — SHA-256 checksums

*(Optional)* For local Authenticode self-signing on your own workstation:
```powershell
.\scripts\sign_local.ps1
```

---

## Documentation

- **[User Guide (EN / ID)](docs/USER_GUIDE.md)** — Installation, interpreting Health %, S.M.A.R.T. offsets, running Surface Tests & Self-Tests, alerts, and clean uninstallation.
- **[Technical Architecture](docs/ARCHITECTURE.md)** — Deep dive into Win32 IOCTL layers (NVMe, ATA, SCSI SAT-16/12, RTL9210, TRIM/Write Cache), health heuristics, custom matte-obsidian GDI+ UI, and installer internals.
- **[Changelog](CHANGELOG.md)** — Full version history.
- **[License & Terms of Use](LICENSE.txt)** — MIT License & hardware diagnostic safety statement.

---

## Privacy & System Integrity Pledge

- **100% Local Execution:** DiskPulse collects zero telemetry, analytics, or hardware IDs. The only optional network request happens strictly when you explicitly click **Check Updates** in Settings (queries GitHub Releases API).
- **Zero Explorer Shell Hacks:** DiskPulse never touches `Applications\Explorer.exe\Drives`, `DriveIcons`, or `Shell Icons` registry keys.
- **Zero Forced Persistence:** Closing DiskPulse terminates the process immediately unless you explicitly opt in to *Minimize to System Tray* or *Start with Windows*.

---

## License

Released under the **MIT License**. Free forever for personal, educational, and commercial use. See [LICENSE.txt](LICENSE.txt).

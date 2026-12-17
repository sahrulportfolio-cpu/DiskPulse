# DiskPulse User Guide / Panduan Pengguna

*Available in English and Bahasa Indonesia below.*

---

## English Guide

### 1. Installation & Uninstallation
- **Install:** Run `DiskPulseSetup.exe`, accept the License Agreement, choose an installation folder (default `C:\Program Files\DiskPulse`), and click **Install**.
  - *Start with Windows* and *Minimize to System Tray* are **unchecked by default** to keep your system clean.
- **Portable Mode:** Copy `DiskPulsePortable.exe` anywhere and run it directly — no installation needed.
- **Uninstall:** Open **Windows Settings → Apps → Installed Apps** (or **Control Panel → Programs and Features**), select **DiskPulse**, and click **Uninstall**. Optionally check *"Also delete saved settings and temperature history logs"* for complete removal.

### 2. Understanding Your Dashboard
- **Overview:** Displays modular cards for all physical drives (`C:`, `D:`, `E:`, external USB). Click any card (or use the top-left drive switcher) to inspect its **Performance %**, **Health %**, plain-language **Diagnostic Assessment**, and key metrics (Power-On Time, Temperature, TBW, Bad/Media Errors).
- **S.M.A.R.T.:** Lists every hardware telemetry attribute.
  - **Click any row** to read a plain-language explanation of what that attribute means in the **Attribute Inspector** box below.
  - **Error Offset Calibration:** If you replaced a loose SATA cable that left historical `C7 (CRC)` errors, enter `-<count>` in the `CRC` stepper and click **Apply Offset** to clear old noise from your score.
- **Trends & Temp:** Toggle between **Temperature (°C)** and **Health (%)**, and switch between **All-Time** (stored locally in `%LocalAppData%\DiskPulse\history.csv`) and **Session** readings.
- **Surface Test:**
  - **Quick Surface Scan (400 blocks):** Fast read-only sampling across 0–100% of the drive (~3–10 seconds).
  - **Deep Surface Scan (1,000 blocks):** Thorough sequential read-only scan across the full surface.
  - **Hover any block** on the grid to inspect its exact GB offset and read latency in milliseconds.
  - **Hardware Firmware Self-Test:** Triggers the drive's built-in Short (~2 min) or Extended self-test and automatically tracks progress every 5 seconds.
- **Performance:** Displays live **Read MB/s**, **Write MB/s**, **Active Time %**, and **Queue Depth**, plus a read-only **Read & Seek Benchmark**.
- **Drive Info:** Shows model, serial, firmware, **SSD TRIM status**, **Disk Write Cache**, logical volume space bars, and **ATA APM / AAM** controls (for supported mechanical HDDs).
- **Settings:** Switch language (**English / Bahasa Indonesia**), toggle optional Autorun / System Tray / Auto-Refresh, configure thermal & health alerts, export **HTML / TXT / JSON** reports, or **Check Updates**.

### 3. Keyboard Shortcuts & CLI Flags
- `F5` — Refresh all drives immediately
- `Ctrl + S` — Export Diagnostic Report
- `DiskPulse.exe --dump report.html` (or `DiskPulsePortable.exe --dump report.html`, `.txt`, `.json`) — Headless report generation for scripting

---

## Panduan Bahasa Indonesia

### 1. Cara Install & Uninstall
- **Install:** Jalankan `DiskPulseSetup.exe`, centang persetujuan lisensi (*License Agreement*), pilih folder tujuan (default `C:\Program Files\DiskPulse`), lalu klik **Install**.
  - Opsi *Autorun* dan *System Tray* **tidak dicentang secara default** agar PC tetap ringan.
- **Mode Portable:** Jalankan `DiskPulsePortable.exe` langsung dari folder mana saja tanpa install.
- **Uninstall Bersih:** Buka **Control Panel → Programs and Features** (atau **Settings → Installed Apps**), pilih **DiskPulse**, lalu klik **Uninstall**. Seluruh file, shortcut, dan registry akan terhapus bersih tanpa sisa.

### 2. Cara Menggunakan Fitur Utama
- **Ringkasan (Overview):** Menampilkan seluruh hard disk & SSD sekaligus sebagai kartu di bagian atas. Klik kartu drive mana saja untuk melihat bar **Performa**, **Kesehatan (%)**, analisa kondisi, suhu, jam menyala, dan total data tertulis (TBW).
- **S.M.A.R.T.:** Klik baris atribut mana saja untuk membaca arti dan bahayanya di kotak **Penjelasan Atribut S.M.A.R.T.** (ubah bahasa ke *Bahasa Indonesia* di menu *Settings* agar seluruh penjelasan tampil dalam bahasa Indonesia).
  - **Kalibrasi Offset Error:** Jika ada error lama (misalnya error kabel SATA `C7`) yang kabelnya sudah diganti, kurangi angkanya di kolom `CRC` lalu klik **Terapkan**.
- **Suhu & Tren:** Pantau suhu saat ini dan lihat grafik riwayat **Suhu (°C)** maupun **Kesehatan (%)** dari waktu ke waktu.
- **Tes Permukaan (Surface Test):**
  - **Scan Cepat / Scan Mendalam:** 100% *read-only* (hanya baca, aman untuk data bahkan di drive `C:`). Arahkan mouse ke kotak blok mana saja untuk melihat posisi GB dan kecepatan baca (ms).
  - **Uji Mandiri Firmware S.M.A.R.T.:** Memicu *Short / Extended Self-Test* bawaan disk dengan pemantauan progress otomatis tiap 5 detik.
- **Performa:** Memantau kecepatan Baca/Tulis MB/s real-time + tombol **Uji Kecepatan & Seek** untuk mengetes kecepatan sekuensial dan waktu akses (*seek latency*).
- **Info Drive:** Menampilkan detail hardware, status optimasi **SSD TRIM**, **Write Cache**, kapasitas partisi, serta pengaturan **APM / AAM** untuk HDD yang mendukung.
- **Pengaturan (Settings):** Ganti bahasa (`EN / ID`), atur peringatan suhu/kesehatan, ekspor laporan **HTML / TXT / JSON**, atau cek pembaruan (*Check Updates*).

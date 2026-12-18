using System.Collections.Generic;
using DiskPulse.Models;

namespace DiskPulse.Core
{
    internal static class Loc
    {
        public static string Lang = "en"; // "en" or "id"
        public static bool IsId { get { return Lang == "id"; } }

        private static readonly Dictionary<string, string[]> Strings = new Dictionary<string, string[]>
        {
            // Navigation
            { "nav.overview",      new[] { "Overview", "Ringkasan" } },
            { "nav.smart",         new[] { "S.M.A.R.T.", "S.M.A.R.T." } },
            { "nav.temp",          new[] { "Trends & Temp", "Suhu & Tren" } },
            { "nav.surface",       new[] { "Surface Test", "Tes Permukaan" } },
            { "nav.perf",          new[] { "Performance", "Performa" } },
            { "nav.info",          new[] { "Drive Info", "Info Drive" } },
            { "nav.settings",      new[] { "Settings", "Pengaturan" } },

            // Page Titles
            { "page.overview",     new[] { "Overview", "Ringkasan Kesehatan Disk" } },
            { "page.smart",        new[] { "S.M.A.R.T. Telemetry", "Telemetri S.M.A.R.T." } },
            { "page.temp",         new[] { "Thermal & Health Trends", "Tren Suhu & Kesehatan" } },
            { "page.surface",      new[] { "Surface Diagnostics", "Diagnostik Permukaan Disk" } },
            { "page.perf",         new[] { "Live Performance", "Performa Real-Time" } },
            { "page.info",         new[] { "Drive Information", "Informasi Hardware Drive" } },
            { "page.settings",     new[] { "Settings & Alerts", "Pengaturan & Peringatan" } },

            // Common actions
            { "btn.refresh",       new[] { "Refresh", "Segarkan" } },
            { "btn.export",        new[] { "Export", "Ekspor" } },
            { "btn.apply",         new[] { "Apply Offset", "Terapkan" } },
            { "btn.reset",         new[] { "Reset", "Reset" } },
            { "btn.quick_scan",    new[] { "Quick Scan (400)", "Scan Cepat (400)" } },
            { "btn.deep_scan",     new[] { "Deep Scan (1000)", "Scan Dalam (1000)" } },
            { "btn.repair_weak",   new[] { "Repair Weak", "Perbaiki Sektor" } },
            { "btn.reinit_surf",   new[] { "Reinitialise Disk", "Reinitialise Disk" } },
            { "btn.pause",         new[] { "Pause", "Jeda" } },
            { "btn.resume",        new[] { "Resume", "Lanjut" } },
            { "btn.stop",          new[] { "Stop", "Hentikan" } },
            { "btn.bench",         new[] { "Run Read & Seek Benchmark", "Uji Kecepatan & Seek" } },

            // Overview labels
            { "ov.perf",           new[] { "Performance", "Performa" } },
            { "ov.perf_sub",       new[] { "Interface & I/O", "Antarmuka & I/O" } },
            { "ov.health",         new[] { "Health", "Kesehatan" } },
            { "ov.health_sub",     new[] { "S.M.A.R.T. status", "Status S.M.A.R.T." } },
            { "ov.diag_title",     new[] { "Diagnostic Assessment", "Analisa Kesehatan Drive" } },
            { "ov.power_on",       new[] { "Power-On Time", "Total Menyala" } },
            { "ov.temp",           new[] { "Temperature", "Suhu Saat Ini" } },
            { "ov.est_life",       new[] { "Est. Lifetime", "Estimasi Sisa Umur" } },
            { "ov.cycles",         new[] { "Power Cycles", "Siklus Nyala" } },
            { "ov.written",        new[] { "Total Written", "Total Ditulis (TBW)" } },
            { "ov.read",           new[] { "Total Read", "Total Dibaca" } },
            { "ov.bad",            new[] { "Bad / Media Err", "Bad Sector / Error" } },
            { "ov.wear_src",       new[] { "Wear / Source", "Keausan / Sumber" } },
            { "ov.clean",          new[] { "0 (Clean)", "0 (Bersih)" } },

            // SMART Inspector & Offset
            { "smart.select_hint", new[] { "Click any attribute row above to inspect its diagnostic meaning and impact.", "Klik salah satu baris atribut di atas untuk melihat penjelasan arti & dampaknya." } },
            { "smart.offset_hdr",  new[] { "Error Offset Calibration (ignore resolved historical errors, e.g. replaced SATA cable)", "Kalibrasi Offset Error (abaikan error lama yang sudah diperbaiki, misal ganti kabel SATA)" } },

            // Trends / Temp
            { "temp.trend_hdr",    new[] { "Historical Trend", "Grafik Riwayat" } },
            { "temp.mode_temp",    new[] { "Temperature (°C)", "Suhu (°C)" } },
            { "temp.mode_health",  new[] { "Health (%)", "Kesehatan (%)" } },
            { "temp.all_time",     new[] { "All-Time", "Semua Waktu" } },
            { "temp.session",      new[] { "Session", "Sesi Ini" } },

            // Surface & Self-Test
            { "surf.st_title",     new[] { "Hardware Firmware S.M.A.R.T. Self-Test (ATA / NVMe · Auto-Polling)", "Uji Mandiri Firmware S.M.A.R.T. (ATA / NVMe · Auto-Pantau)" } },
            { "surf.short",        new[] { "Short Self-Test (~2m)", "Tes Singkat (~2m)" } },
            { "surf.ext",          new[] { "Extended Self-Test", "Tes Lengkap" } },
            { "surf.check",        new[] { "Check Status", "Cek Status" } },
            { "surf.abort",        new[] { "Abort", "Batalkan" } },
            { "surf.sys_blocked",  new[] { "BLOCKED: Cannot run write/reinitialise on the active Windows OS disk.", "DIBLOKIR: Tidak dapat menjalankan tulis/reinitialise pada disk sistem Windows." } },

            // Performance
            { "perf.read",         new[] { "Read Speed", "Kecepatan Baca" } },
            { "perf.write",        new[] { "Write Speed", "Kecepatan Tulis" } },
            { "perf.active",       new[] { "Active Time", "Aktivitas Disk" } },
            { "perf.queue",        new[] { "Queue Depth", "Antrean I/O" } },

            // Settings
            { "set.behavior",      new[] { "General, Appearance & Startup (Autorun Off by Default)", "Umum, Tampilan & Startup (Autorun Mati Secara Default)" } },
            { "set.theme",         new[] { "Color Theme", "Tema Warna" } },
            { "set.theme_desc",    new[] { "Switch instantly between Dark Mode (Obsidian) and Light Mode", "Ganti tampilan seketika antara Dark Mode dan Light Mode" } },
            { "set.theme_dark",    new[] { "Dark (Obsidian)", "Gelap (Obsidian)" } },
            { "set.theme_light",   new[] { "Light (Alabaster)", "Terang (Alabaster)" } },
            { "set.lang",          new[] { "Interface Language", "Bahasa Tampilan" } },
            { "set.lang_desc",     new[] { "Switch UI labels, diagnosis, and S.M.A.R.T. explanations", "Ubah bahasa menu, analisa kesehatan, dan penjelasan S.M.A.R.T." } },
            { "set.autorun",       new[] { "Start with Windows (Autorun)", "Jalankan Saat Windows Menyala (Autorun)" } },
            { "set.autorun_desc",  new[] { "Optional HKCU startup entry — never enabled without your consent", "Opsional — tidak pernah aktif tanpa persetujuan kamu" } },
            { "set.tray",          new[] { "Minimize to System Tray", "Sembunyikan ke System Tray" } },
            { "set.tray_desc",     new[] { "Show live temperature icon in taskbar tray when closing window", "Tampilkan ikon suhu di tray taskbar saat jendela ditutup" } },
            { "set.autoref",       new[] { "Auto-Refresh Interval", "Interval Refresh Otomatis" } },
            { "set.autoref_desc",  new[] { "Keep Manual (Off) for zero idle CPU usage", "Biarkan Manual (Mati) untuk 0% beban CPU saat idle" } },
            { "set.alerts",        new[] { "Thermal & Health Alerts", "Peringatan Suhu & Kesehatan" } },
            { "set.temp_warn",     new[] { "High Temperature Warning", "Peringatan Suhu Tinggi" } },
            { "set.temp_desc",     new[] { "Notify when any drive reaches temperature threshold", "Beri notifikasi bila ada drive mencapai batas suhu" } },
            { "set.health_warn",   new[] { "Low Health Warning", "Peringatan Kesehatan Rendah" } },
            { "set.health_desc",   new[] { "Notify when any drive drops below health threshold", "Beri notifikasi bila kesehatan drive turun di bawah batas" } },
            { "set.sound",         new[] { "Play Alert Beep Sound", "Bunyikan Suara Peringatan" } },
            { "set.sound_desc",    new[] { "Play system warning tone when an alert triggers", "Putar nada peringatan Windows saat alert muncul" } },
            { "set.export_hdr",    new[] { "Export Reports, Data & Updates", "Ekspor Laporan, Data & Pembaruan" } }
        };

        public static string T(string key)
        {
            string[] pair;
            if (Strings.TryGetValue(key, out pair))
                return IsId ? pair[1] : pair[0];
            return key;
        }

        public static string GetAttributeDescription(SmartAttribute attr, DriveKind kind)
        {
            if (attr == null) return T("smart.select_hint");

            if (attr.IsNvmeField)
            {
                switch (attr.Id)
                {
                    case 0x01: return IsId
                        ? "Bendera peringatan kritis NVMe. Harus 0x00 — nilai selain nol menandakan spare habis, overheat, atau mode read-only."
                        : "NVMe critical health flags. Must be 0x00 — any non-zero bit signals low spare space, thermal trip, or read-only failure.";
                    case 0x02: return IsId
                        ? "Suhu gabungan controller & NAND SSD NVMe. Normal 30–55 °C; di atas 65 °C dapat memicu thermal throttling."
                        : "Composite temperature of the NVMe controller and NAND flash. Normal is 30–55 °C; above 65 °C may trigger thermal throttling.";
                    case 0x03: return IsId
                        ? "Persentase blok cadangan yang tersisa untuk mengganti sel flash rusak. Idealnya 100%; segera backup jika mendekati batas minimum."
                        : "Percentage of remaining spare flash blocks available to replace worn cells. Ideally 100%; back up data if it nears threshold.";
                    case 0x04: return IsId
                        ? "Batas minimum Available Spare dari pabrikan sebelum peringatan kritis dipicu."
                        : "Manufacturer's minimum threshold for Available Spare before raising a critical warning.";
                    case 0x05: return IsId
                        ? "Persentase umur pakai (TBW) yang telah terpakai. 0% berarti baru, 100% berarti telah mencapai estimasi ketahanan tulis pabrikan."
                        : "Estimated percentage of rated SSD endurance (TBW) consumed. 0% is brand new; 100% means rated write endurance has been reached.";
                    case 0x06: return IsId
                        ? "Total kumulatif data yang pernah dibaca host dari SSD ini (1 unit = 512.000 byte)."
                        : "Cumulative data read by the host over the drive's lifetime (1 unit = 512,000 bytes).";
                    case 0x07: return IsId
                        ? "Total kumulatif data yang pernah ditulis ke SSD ini (TBW). Semakin tinggi penulisan, semakin bertambah keausan NAND."
                        : "Cumulative host data written (TBW). Higher cumulative writes gradually increase flash wear.";
                    case 0x0A: return IsId
                        ? "Total menit saat controller SSD aktif memproses perintah I/O."
                        : "Total minutes the NVMe controller has been busy executing I/O commands.";
                    case 0x0B: return IsId
                        ? "Jumlah total berapa kali SSD ini dinyalakan (boot / wake)."
                        : "Total number of power-on cycles across the drive's lifetime.";
                    case 0x0C: return IsId
                        ? "Total jam operasional SSD dalam kondisi menyala."
                        : "Total operating hours the drive has been powered on.";
                    case 0x0D: return IsId
                        ? "Jumlah mati mendadak (listrik padam / force shut down) tanpa perintah shutdown normal."
                        : "Count of unexpected power losses or forced shutdowns without a clean shutdown notification.";
                    case 0x0E: return IsId
                        ? "CRITICAL: Jumlah error integritas data / media NAND yang gagal dikoreksi ECC. Idealnya harus selalu 0."
                        : "CRITICAL: Uncorrectable media or data integrity errors detected by controller ECC. Should always be 0.";
                    case 0x0F: return IsId
                        ? "Jumlah catatan log error historis (termasuk perintah tidak didukung OS). Tidak berbahaya selama Media Errors = 0."
                        : "Historical error log entries (often includes harmless unsupported host commands). Benign when Media Errors = 0.";
                    default: return IsId
                        ? "Sensor telemetri tambahan dari log kesehatan NVMe (Log Page 0x02)."
                        : "Additional telemetry metric reported by the NVMe Health Information Log (Page 0x02).";
                }
            }

            switch (attr.Id)
            {
                case 0x01: return IsId
                    ? "Tingkat error baca mentah dari permukaan disk. Pada WD/HDD tertentu angka mentah tinggi bisa normal selama Value > Threshold."
                    : "Hardware read error rate before ECC correction. Some vendors encode internal stats in Raw; healthy as long as Value stays above Threshold.";
                case 0x03: return IsId
                    ? "Waktu rata-rata (ms) piringan HDD berputar dari mati hingga kecepatan penuh."
                    : "Average time (ms) required for mechanical platters to spin up to full RPM.";
                case 0x04: return IsId
                    ? "Total siklus start/stop motor spindel piringan HDD."
                    : "Total spindle motor start/stop cycles over the drive's lifetime.";
                case 0x05: return IsId
                    ? "CRITICAL: Jumlah sektor rusak (bad sector) yang sudah dipindahkan ke area cadangan. Idealnya 0; jika terus naik, segera backup."
                    : "CRITICAL: Count of damaged sectors/blocks remapped to spare area. Should be 0; rising counts strongly indicate impending drive failure.";
                case 0x07: return IsId
                    ? "Tingkat kesalahan posisi head baca/tulis pada piringan HDD."
                    : "Rate of mechanical positioning errors of the read/write heads.";
                case 0x09: return IsId
                    ? "Total jam operasional drive sejak pertama kali dipakai."
                    : "Cumulative hours the drive has been powered on.";
                case 0x0A: return IsId
                    ? "CRITICAL: Jumlah percobaan ulang memutar piringan HDD karena gagal mencapai RPM normal. Bisa menandakan masalah motor atau PSU."
                    : "CRITICAL: Retries needed to spin up platters to full speed. Non-zero values warn of motor wear or insufficient power supply.";
                case 0x0C: return IsId
                    ? "Jumlah total berapa kali drive dinyalakan/dimatikan."
                    : "Total full power-on / power-off cycles.";
                case 0xA3: return IsId
                    ? "Jumlah blok flash cacat bawaan pabrik pada SSD (normal & tidak bertambah)."
                    : "Factory-marked initial invalid NAND blocks on SSDs (normal manufacturing variance; static).";
                case 0xA4:
                case 0xAD:
                case 0xB1: return IsId
                    ? "Penghitung siklus hapus/tulis (P/E cycle) sel flash NAND SSD untuk memantau keausan."
                    : "NAND flash program/erase (P/E) wear-leveling cycle counter used to track SSD endurance.";
                case 0xAB:
                case 0xAC:
                case 0xAF: return IsId
                    ? "Jumlah kegagalan penulisan/penghapusan blok NAND flash. Idealnya selalu 0."
                    : "Count of failed NAND flash program or erase operations. Should remain 0 on a healthy SSD.";
                case 0xBE:
                case 0xC2: return IsId
                    ? "Suhu internal drive saat ini (°C). HDD ideal < 45 °C, SSD SATA ideal < 50 °C."
                    : "Internal drive temperature (°C). Ideal operating range is below 45 °C for HDDs and below 50 °C for SATA SSDs.";
                case 0xC0: return IsId
                    ? "Jumlah shutdown tidak aman / listrik putus mendadak. Angka tinggi menyarankan pemakaian UPS atau hindari hard reset."
                    : "Unexpected power-off retract / unsafe shutdown count. High counts suggest power interruptions or hard resets.";
                case 0xC1: return IsId
                    ? "Jumlah siklus head HDD diparkir ke ramp pengaman (load/unload)."
                    : "Count of mechanical head load/unload parking cycles.";
                case 0xC4: return IsId
                    ? "Jumlah kejadian pemindahan bad sector (baik sukses maupun gagal). Idealnya 0."
                    : "Total count of sector remapping events (successful or attempted). Ideally 0.";
                case 0xC5: return IsId
                    ? "CRITICAL: Sektor tidak stabil (weak sector) yang menunggu dicek ulang/dipindahkan. Segera backup & jalankan Surface Scan."
                    : "CRITICAL: Unstable/weak sectors awaiting remapping on next write. Back up data immediately and monitor closely.";
                case 0xC6: return IsId
                    ? "CRITICAL: Sektor rusak permanen yang gagal dibaca/tulis saat pemeriksaan offline. Risiko tinggi kehilangan data."
                    : "CRITICAL: Uncorrectable sector errors found during offline testing. High risk of data corruption or drive failure.";
                case 0xC7: return IsId
                    ? "Error komunikasi CRC antara motherboard dan drive — hampir selalu disebabkan kabel SATA longgar/rusak, bukan disk rusak! Bisa di-offset setelah ganti kabel."
                    : "Interface CRC transfer errors — almost always caused by a loose or faulty SATA cable rather than failing media. Can be offset after replacing the cable.";
                case 0xE7:
                case 0xE9:
                case 0xCA:
                case 0xA9: return IsId
                    ? "Indikator persentase sisa umur flash SSD (100% baru → 0% mencapai batas ketahanan TBW)."
                    : "SSD remaining flash endurance indicator (100% new down to 0% rated TBW life).";
                case 0xF1: return IsId
                    ? "Total data yang telah ditulis sistem operasi ke SSD (Host Writes / TBW)."
                    : "Cumulative host data written to the SSD across its lifetime.";
                case 0xF2: return IsId
                    ? "Total data yang telah dibaca sistem operasi dari SSD."
                    : "Cumulative host data read from the SSD across its lifetime.";
                default: return IsId
                    ? string.Format("Atribut S.M.A.R.T. {0} ({1}). Sehat selama nilai Value ({2}) berada di atas Threshold ({3}).", attr.CodeLabel, attr.Name, attr.Current, attr.Threshold)
                    : string.Format("S.M.A.R.T. attribute {0} ({1}). Healthy while normalized Value ({2}) stays above Threshold ({3}).", attr.CodeLabel, attr.Name, attr.Current, attr.Threshold);
            }
        }
    }
}

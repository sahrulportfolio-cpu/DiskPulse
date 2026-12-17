using System;
using System.Collections.Generic;
using System.Text;
using DiskPulse.Core;
using DiskPulse.Models;

namespace DiskPulse.Hardware
{
    internal static class HealthCalculator
    {
        public static void Evaluate(DiskInfo disk)
        {
            if (disk == null) return;

            // Apply user S.M.A.R.T. error calibration offsets (just like HD Sentinel Offset)
            var off = disk.AppliedOffset ?? new SmartOffset();
            disk.EffectiveReallocated = ApplyOffset(disk.ReallocatedSectors, off.ReallocatedOffset);
            disk.EffectivePending = ApplyOffset(disk.PendingSectors, off.PendingOffset);
            disk.EffectiveUncorrectable = ApplyOffset(disk.UncorrectableSectors, off.UncorrectableOffset);
            disk.EffectiveCrc = ApplyOffset(disk.CrcErrors, off.CrcOffset);

            int health = 100;
            int perf = 100;
            var issues = new List<string>();
            bool hasSmartData = disk.Attributes != null && disk.Attributes.Count > 0;

            if (disk.Kind == DriveKind.NvmeSsd)
            {
                if (disk.WearPercentUsed.HasValue)
                {
                    health = Math.Max(0, Math.Min(100, 100 - disk.WearPercentUsed.Value));
                }

                if (disk.AvailableSparePercent.HasValue && disk.AvailableSparePercent.Value < 20)
                {
                    health = Math.Min(health, disk.AvailableSparePercent.Value);
                    issues.Add(string.Format("Available spare space is low ({0}%).", disk.AvailableSparePercent.Value));
                }

                if (disk.MediaErrors > 0)
                {
                    int penalty = (int)Math.Min(70, disk.MediaErrors * 5);
                    health = Math.Max(0, health - penalty);
                    perf = Math.Max(40, perf - (int)Math.Min(40, disk.MediaErrors * 3));
                    issues.Add(string.Format("Detected {0} uncorrectable media and data integrity error(s).", disk.MediaErrors));
                }

                if (disk.NvmeCriticalWarning != 0)
                {
                    health = Math.Min(health, 25);
                    if ((disk.NvmeCriticalWarning & 0x01) != 0) issues.Add("Available spare fell below threshold.");
                    if ((disk.NvmeCriticalWarning & 0x02) != 0) issues.Add("Temperature exceeded critical threshold.");
                    if ((disk.NvmeCriticalWarning & 0x04) != 0) issues.Add("NVM subsystem reliability has degraded.");
                    if ((disk.NvmeCriticalWarning & 0x08) != 0) issues.Add("Media has been placed in read-only mode.");
                    if ((disk.NvmeCriticalWarning & 0x10) != 0) issues.Add("Volatile memory backup device failed.");
                }
            }
            else if (disk.Kind == DriveKind.SataSsd)
            {
                if (disk.WearPercentUsed.HasValue)
                    health = Math.Max(0, Math.Min(100, 100 - disk.WearPercentUsed.Value));

                if (disk.EffectiveReallocated > 0)
                {
                    health = Math.Max(0, health - (int)Math.Min(60, disk.EffectiveReallocated * 2));
                    issues.Add(string.Format("Found {0} retired/reallocated flash block(s).", disk.EffectiveReallocated));
                }
                if (disk.EffectivePending > 0)
                {
                    health = Math.Max(0, health - (int)Math.Min(50, disk.EffectivePending * 3));
                    issues.Add(string.Format("Found {0} weak/pending sector(s).", disk.EffectivePending));
                }
                if (disk.EffectiveUncorrectable > 0)
                {
                    health = Math.Max(0, health - (int)Math.Min(60, disk.EffectiveUncorrectable * 4));
                    issues.Add(string.Format("Found {0} uncorrectable sector error(s).", disk.EffectiveUncorrectable));
                }
                if (disk.EffectiveCrc > 0)
                {
                    perf = Math.Max(70, perf - (int)Math.Min(25, Math.Log(disk.EffectiveCrc + 1, 2) * 3));
                    issues.Add(string.Format("Detected {0} SATA cable/interface CRC error(s).", disk.EffectiveCrc));
                }
            }
            else
            {
                if (disk.EffectiveReallocated > 0)
                {
                    int penalty = (int)Math.Min(85, Math.Max(2, disk.EffectiveReallocated * 2));
                    if (disk.EffectiveReallocated > 100) penalty = 90;
                    health = Math.Max(0, health - penalty);
                    issues.Add(string.Format("There are {0} bad sector(s) on the disk surface moved to the spare area.", disk.EffectiveReallocated));
                }
                if (disk.EffectivePending > 0)
                {
                    health = Math.Max(0, health - (int)Math.Min(70, disk.EffectivePending * 4));
                    perf = Math.Max(50, perf - (int)Math.Min(30, disk.EffectivePending * 2));
                    issues.Add(string.Format("There are {0} weak/pending sector(s) waiting for remapping.", disk.EffectivePending));
                }
                if (disk.EffectiveUncorrectable > 0)
                {
                    health = Math.Max(0, health - (int)Math.Min(80, disk.EffectiveUncorrectable * 5));
                    issues.Add(string.Format("Detected {0} offline uncorrectable sector(s).", disk.EffectiveUncorrectable));
                }
                if (disk.EffectiveCrc > 0)
                {
                    perf = Math.Max(75, perf - (int)Math.Min(20, Math.Log(disk.EffectiveCrc + 1, 2) * 3));
                    issues.Add(string.Format("Detected {0} SATA cable communication (CRC) error(s). Check cable seating.", disk.EffectiveCrc));
                }
            }

            if (disk.Attributes != null)
            {
                foreach (var attr in disk.Attributes)
                {
                    if (!attr.IsNvmeField && attr.Threshold > 0 && attr.Current > 0 && attr.Current <= attr.Threshold)
                    {
                        health = Math.Min(health, 15);
                        attr.Severity = HealthSeverity.Critical;
                        attr.StatusText = "Threshold";
                        issues.Add(string.Format("Attribute 0x{0:X2} ({1}) reached failure threshold ({2} <= {3}).",
                            attr.Id, attr.Name, attr.Current, attr.Threshold));
                    }
                }
            }

            int warnTemp = disk.Kind == DriveKind.NvmeSsd ? 65 : (disk.Kind == DriveKind.SataSsd ? 55 : 50);
            int critTemp = disk.Kind == DriveKind.NvmeSsd ? 75 : (disk.Kind == DriveKind.SataSsd ? 65 : 58);
            disk.TempWarningC = warnTemp;
            disk.TempCriticalC = critTemp;

            if (disk.TemperatureC.HasValue)
            {
                if (disk.TemperatureC.Value >= critTemp)
                    issues.Add(string.Format("Drive temperature is CRITICAL ({0} °C). Improve case airflow immediately.", disk.TemperatureC.Value));
                else if (disk.TemperatureC.Value >= warnTemp)
                    issues.Add(string.Format("Drive temperature is elevated ({0} °C).", disk.TemperatureC.Value));
            }

            if (!hasSmartData && !disk.WearPercentUsed.HasValue && !disk.TemperatureC.HasValue)
            {
                if (string.Equals(disk.WindowsHealthStatus, "Healthy", StringComparison.OrdinalIgnoreCase))
                {
                    disk.HealthPercent = 100;
                    disk.PerformancePercent = 100;
                    disk.HealthLevel = HealthSeverity.Good;
                    disk.StatusSummary = "Windows reports this drive as Healthy, though raw S.M.A.R.T. attributes were not exposed by this bridge/controller.";
                    disk.Recommendation = "Run as Administrator or check USB bridge SAT support.";
                    disk.EstimatedRemainingLife = "Unknown";
                    return;
                }
                disk.HealthPercent = -1;
                disk.HealthLevel = HealthSeverity.Unknown;
                disk.StatusSummary = "Unable to read S.M.A.R.T. health telemetry from this drive.";
                disk.Recommendation = "Ensure DiskPulse is running with Administrator privileges.";
                return;
            }

            disk.HealthPercent = health;
            disk.PerformancePercent = perf;

            if (health >= 80 && disk.NvmeCriticalWarning == 0)
                disk.HealthLevel = HealthSeverity.Good;
            else if (health >= 50)
                disk.HealthLevel = HealthSeverity.Warning;
            else
                disk.HealthLevel = HealthSeverity.Critical;

            bool id = Loc.IsId;
            if (health >= 90) disk.EstimatedRemainingLife = id ? "Lebih dari 1.000 hari" : "More than 1,000 days";
            else if (health >= 75) disk.EstimatedRemainingLife = id ? "Lebih dari 700 hari" : "More than 700 days";
            else if (health >= 50) disk.EstimatedRemainingLife = string.Format(id ? "Sekitar {0} hari" : "Approx. {0} days", health * 7);
            else if (health >= 20) disk.EstimatedRemainingLife = string.Format(id ? "Sekitar {0} hari (segera backup)" : "Approx. {0} days (backup advised)", health * 4);
            else disk.EstimatedRemainingLife = id ? "Kurang dari 30 hari (segera ganti)" : "Less than 30 days (replace soon)";

            var sb = new StringBuilder();
            if (issues.Count == 0)
            {
                if (health == 100)
                    sb.Append(id
                        ? "Kondisi disk SEMPURNA (100%). Tidak ditemukan bad sector, weak sector, maupun error transfer data."
                        : "The disk status is PERFECT. Problematic or weak sectors were not found and there are no spin up or data transfer errors.");
                else if (health >= 80)
                    sb.AppendFormat(id
                        ? "Kondisi disk SANGAT BAIK ({0}%). Tingkat keausan sel flash masih dalam batas normal dan tidak ada error hardware kritis."
                        : "The disk status is EXCELLENT ({0}%). Normal flash wear is within expected limits and no critical hardware errors were detected.", health);
                else
                    sb.AppendFormat(id
                        ? "Kesehatan disk menurun ({0}%) akibat akumulasi pemakaian flash NAND."
                        : "The disk health is reduced ({0}%) due to accumulated flash wear.", health);

                if (off.HasAny)
                    sb.Append(id ? " (Kalibrasi offset error S.M.A.R.T. sedang aktif.)" : " (Custom S.M.A.R.T. error offset calibration is active.)");

                disk.Recommendation = health >= 80
                    ? (id ? "Tidak perlu tindakan khusus. Tetap lakukan backup rutin untuk data penting." : "No actions needed. Keep regular backups of important data.")
                    : (id ? "Pantau kesehatan secara berkala dan siapkan penggantian sebelum umur habis." : "Monitor wear periodically and plan a replacement before life reaches 0%.");
            }
            else
            {
                foreach (var issue in issues)
                {
                    if (sb.Length > 0) sb.AppendLine();
                    sb.Append(issue);
                }
                disk.Recommendation = disk.HealthLevel == HealthSeverity.Critical
                    ? (id ? "SEGERA BACKUP DATA PENTING! Pertimbangkan mengganti drive ini." : "IMMEDIATE BACKUP RECOMMENDED. Plan to replace this drive soon.")
                    : (id ? "Pantau drive ini lebih ketat dan pastikan backup data selalu terbaru." : "Monitor this drive closely and maintain up-to-date backups.");
            }

            disk.StatusSummary = sb.ToString();
        }

        private static ulong ApplyOffset(ulong rawCount, int offset)
        {
            long adjusted = (long)rawCount + offset;
            return adjusted < 0 ? 0UL : (ulong)adjusted;
        }

        public static string FormatPowerOnTime(ulong? hours)
        {
            if (!hours.HasValue) return "N/A";
            ulong h = hours.Value;
            ulong days = h / 24;
            ulong rem = h % 24;
            if (days > 0)
                return string.Format("{0:N0}d {1}h ({2:N0} h)", days, rem, h);
            return string.Format("{0:N0} hours", h);
        }

        public static string FormatDataVolume(double? gb)
        {
            if (!gb.HasValue) return "N/A";
            if (gb.Value >= 1000.0)
                return string.Format("{0:0.00} TB", gb.Value / 1000.0);
            return string.Format("{0:0.0} GB", gb.Value);
        }
    }
}

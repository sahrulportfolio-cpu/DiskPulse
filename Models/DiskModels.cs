using System;
using System.Collections.Generic;

namespace DiskPulse.Models
{
    public enum DriveKind
    {
        Unknown,
        Hdd,
        SataSsd,
        NvmeSsd,
        UsbExternal
    }

    public enum HealthSeverity
    {
        Good,
        Warning,
        Critical,
        Unknown
    }

    public enum SurfaceBlockState : byte
    {
        Pending = 0,
        GoodFast = 1,    // < 50 ms
        GoodNormal = 2,  // 50..150 ms
        SlowWeak = 3,    // > 150 ms
        BadError = 4,    // Read/Write failed
        Repaired = 5     // Weak/bad sector rewritten & verified clean
    }

    public enum SurfaceTestMode
    {
        QuickRead = 0,
        DeepRead = 1,
        RepairWeakSectors = 2,
        ReinitialiseSurface = 3
    }

    public class VolumeInfo
    {
        public string DriveLetter { get; set; }
        public string Label { get; set; }
        public string FileSystem { get; set; }
        public ulong TotalBytes { get; set; }
        public ulong FreeBytes { get; set; }

        public double UsedPercent
        {
            get
            {
                if (TotalBytes == 0) return 0;
                return Math.Round((double)(TotalBytes - FreeBytes) * 100.0 / TotalBytes, 1);
            }
        }
    }

    public class SmartAttribute
    {
        public byte Id { get; set; }
        public string CodeLabel { get; set; }
        public string Name { get; set; }
        public ushort Flags { get; set; }
        public int Current { get; set; }
        public int Worst { get; set; }
        public int Threshold { get; set; }
        public ulong RawValue { get; set; }
        public string DisplayRaw { get; set; }
        public string StatusText { get; set; }
        public HealthSeverity Severity { get; set; }
        public bool IsNvmeField { get; set; }
        public bool IsPreFail { get { return (Flags & 0x01) != 0; } }
    }

    public class SmartOffset
    {
        public int ReallocatedOffset { get; set; }
        public int PendingOffset { get; set; }
        public int UncorrectableOffset { get; set; }
        public int CrcOffset { get; set; }

        public bool HasAny
        {
            get { return ReallocatedOffset != 0 || PendingOffset != 0 || UncorrectableOffset != 0 || CrcOffset != 0; }
        }
    }

    public class ApmAamInfo
    {
        public bool ApmSupported { get; set; }
        public bool ApmEnabled { get; set; }
        public int ApmLevel { get; set; } // 1..254
        public bool AamSupported { get; set; }
        public bool AamEnabled { get; set; }
        public int AamCurrent { get; set; } // 128..254
        public int AamRecommended { get; set; }
    }

    public class TempSample
    {
        public DateTime Timestamp { get; set; }
        public int TemperatureC { get; set; }
        public int HealthPercent { get; set; }
    }

    public class LivePerfSample
    {
        public DateTime Timestamp { get; set; }
        public double ReadMBs { get; set; }
        public double WriteMBs { get; set; }
        public double ActivePercent { get; set; }
        public double QueueLength { get; set; }
    }

    public class SeekBenchmarkResult
    {
        public double SequentialReadMBs { get; set; }
        public double AverageSeekMs { get; set; }
        public double MinSeekMs { get; set; }
        public double MaxSeekMs { get; set; }
        public int SeekSamples { get; set; }
        public string ErrorMessage { get; set; }
    }

    public class DiskInfo
    {
        public int DiskNumber { get; set; }
        public string DevicePath { get; set; }
        public string Model { get; set; }
        public string SerialNumber { get; set; }
        public string FirmwareVersion { get; set; }
        public string InterfaceType { get; set; }
        public string BusType { get; set; }
        public string MediaType { get; set; }
        public string PartitionStyle { get; set; }
        public string WindowsHealthStatus { get; set; }
        public string SmartSource { get; set; }
        public DriveKind Kind { get; set; }
        public ulong SizeBytes { get; set; }
        public bool IsUsbBridge { get; set; }

        // Telemetry
        public int HealthPercent { get; set; }
        public int PerformancePercent { get; set; }
        public HealthSeverity HealthLevel { get; set; }
        public int? TemperatureC { get; set; }
        public int? TempWarningC { get; set; }
        public int? TempCriticalC { get; set; }
        public List<int> ExtraTempsC { get; set; }

        public ulong? PowerOnHours { get; set; }
        public ulong? PowerCycleCount { get; set; }
        public ulong? UnsafeShutdowns { get; set; }
        public double? TotalWrittenGB { get; set; }
        public double? TotalReadGB { get; set; }
        public int? WearPercentUsed { get; set; }
        public int? AvailableSparePercent { get; set; }

        // Raw counters (before offset)
        public ulong ReallocatedSectors { get; set; }
        public ulong PendingSectors { get; set; }
        public ulong UncorrectableSectors { get; set; }
        public ulong MediaErrors { get; set; }
        public ulong CrcErrors { get; set; }
        public byte NvmeCriticalWarning { get; set; }

        // Effective counters (after user calibration offset)
        public ulong EffectiveReallocated { get; set; }
        public ulong EffectivePending { get; set; }
        public ulong EffectiveUncorrectable { get; set; }
        public ulong EffectiveCrc { get; set; }
        public SmartOffset AppliedOffset { get; set; }

        public ApmAamInfo PowerControl { get; set; }
        public string TrimStatus { get; set; }
        public string WriteCacheStatus { get; set; }
        public string LastSelfTestStatus { get; set; }

        public string EstimatedRemainingLife { get; set; }
        public string StatusSummary { get; set; }
        public string Recommendation { get; set; }

        public List<VolumeInfo> Volumes { get; set; }
        public List<SmartAttribute> Attributes { get; set; }
        public List<TempSample> TempHistory { get; set; }
        public List<TempSample> LongTermHistory { get; set; }

        public DiskInfo()
        {
            HealthPercent = -1;
            PerformancePercent = 100;
            HealthLevel = HealthSeverity.Unknown;
            Volumes = new List<VolumeInfo>();
            Attributes = new List<SmartAttribute>();
            ExtraTempsC = new List<int>();
            TempHistory = new List<TempSample>();
            LongTermHistory = new List<TempSample>();
            AppliedOffset = new SmartOffset();
            PowerControl = new ApmAamInfo();
            SmartSource = "None";
            EstimatedRemainingLife = "Unknown";
            LastSelfTestStatus = "Not run in this session";
            StatusSummary = "";
            Recommendation = "";
        }

        public string StableKey
        {
            get
            {
                if (!string.IsNullOrEmpty(SerialNumber))
                    return SerialNumber.Replace("=", "_").Replace(",", "_").Replace("|", "_");
                return "DISK_" + DiskNumber + "_" + (Model ?? "UNKNOWN").Replace("=", "_").Replace(",", "_");
            }
        }

        public string DriveLettersShort
        {
            get
            {
                if (Volumes == null || Volumes.Count == 0) return "No Letter";
                var parts = new List<string>();
                foreach (var v in Volumes)
                {
                    if (!string.IsNullOrEmpty(v.DriveLetter))
                        parts.Add(v.DriveLetter);
                }
                return parts.Count > 0 ? string.Join(" ", parts.ToArray()) : "No Letter";
            }
        }

        public string KindBadge
        {
            get
            {
                if (IsUsbBridge) return "USB";
                switch (Kind)
                {
                    case DriveKind.NvmeSsd: return "NVMe";
                    case DriveKind.SataSsd: return "SSD";
                    case DriveKind.Hdd: return "HDD";
                    case DriveKind.UsbExternal: return "USB";
                    default: return string.IsNullOrEmpty(BusType) ? "DISK" : BusType.ToUpperInvariant();
                }
            }
        }

        public string FormattedSize
        {
            get
            {
                double gb = SizeBytes / 1073741824.0;
                if (gb >= 1000.0)
                    return string.Format("{0:0.00} TB", SizeBytes / 1099511627776.0);
                return string.Format("{0:0.0} GB", gb);
            }
        }
    }
}

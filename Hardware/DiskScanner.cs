using System;
using System.Collections.Generic;
using System.Management;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using Microsoft.Win32.SafeHandles;
using DiskPulse.Core;
using DiskPulse.Models;

namespace DiskPulse.Hardware
{
    internal class DiskScanner
    {
        public static bool IsAdministrator()
        {
            try
            {
                using (var id = WindowsIdentity.GetCurrent())
                {
                    var principal = new WindowsPrincipal(id);
                    return principal.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch { return false; }
        }

        public List<DiskInfo> ScanAllDisks(AppConfig config)
        {
            var disks = new Dictionary<int, DiskInfo>();

            EnumerateWin32DiskDrives(disks);
            EnrichFromMsftStorage(disks);
            MapVolumes(disks);

            var wmiSmartFallback = ReadWmiAtapiSmartFallback();
            var allHistory = HistoryStore.LoadAll();

            var ordered = new List<DiskInfo>(disks.Values);
            ordered.Sort(delegate(DiskInfo a, DiskInfo b) { return a.DiskNumber.CompareTo(b.DiskNumber); });

            foreach (var disk in ordered)
            {
                bool gotSmart = false;

                // 1. Native NVMe Health Log (0x02)
                if (disk.Kind == DriveKind.NvmeSsd ||
                    string.Equals(disk.BusType, "NVMe", StringComparison.OrdinalIgnoreCase))
                {
                    gotSmart = TryReadNvmeHealth(disk);
                }

                // 2. USB External Enclosures: SAT-16 / SAT-12 ATA-over-USB + Realtek/JMicron NVMe-over-USB
                if (!gotSmart && (disk.IsUsbBridge || string.Equals(disk.BusType, "USB", StringComparison.OrdinalIgnoreCase)))
                {
                    gotSmart = TryReadUsbSatSmart(disk);
                    if (!gotSmart) gotSmart = TryReadUsbNvmeBridge(disk);
                }

                // 3. Native ATA SMART_RCV_DRIVE_DATA
                if (!gotSmart)
                    gotSmart = TryReadAtaSmart(disk);

                // 4. IOCTL_ATA_PASS_THROUGH
                if (!gotSmart)
                    gotSmart = TryReadAtaPassThrough(disk);

                // 5. Fallback SCSI SAT-16 (works on some SAS/RAID/HBA and USB bridges reported as SCSI)
                if (!gotSmart)
                    gotSmart = TryReadUsbSatSmart(disk);

                // 6. Fallback Native NVMe probe
                if (!gotSmart)
                    gotSmart = TryReadNvmeHealth(disk);

                // 7. WMI ATAPI SMART fallback
                if (!gotSmart && wmiSmartFallback.Count > 0)
                    TryApplyWmiSmartFallback(disk, wmiSmartFallback);

                // Read TRIM & Write Cache descriptors directly from storage stack
                TryReadTrimAndWriteCache(disk);

                // Read ATA IDENTIFY for APM / AAM capabilities on SATA drives
                if (disk.Kind != DriveKind.NvmeSsd)
                {
                    TryReadAtaIdentifyPowerControl(disk);
                }

                // Apply saved calibration offsets
                if (config != null)
                    disk.AppliedOffset = config.GetOffset(disk.StableKey);

                // Evaluate Health, Performance, Diagnosis
                HealthCalculator.Evaluate(disk);

                // Attach persistent long-term history
                List<TempSample> hist;
                if (allHistory.TryGetValue(disk.StableKey, out hist))
                    disk.LongTermHistory = hist;

                if (disk.TemperatureC.HasValue)
                {
                    var sample = new TempSample
                    {
                        Timestamp = DateTime.Now,
                        TemperatureC = disk.TemperatureC.Value,
                        HealthPercent = disk.HealthPercent
                    };
                    disk.TempHistory.Add(sample);
                    disk.LongTermHistory.Add(sample);
                }
            }

            return ordered;
        }

        private void EnumerateWin32DiskDrives(Dictionary<int, DiskInfo> disks)
        {
            try
            {
                using (var searcher = new ManagementObjectSearcher(
                    "SELECT Index, DeviceID, Model, SerialNumber, FirmwareRevision, InterfaceType, Size, MediaType, Status FROM Win32_DiskDrive"))
                using (var results = searcher.Get())
                {
                    foreach (ManagementObject obj in results)
                    {
                        try
                        {
                            int idx = Convert.ToInt32(obj["Index"]);
                            string iface = CleanText(SafeStr(obj["InterfaceType"]));
                            var d = new DiskInfo
                            {
                                DiskNumber = idx,
                                DevicePath = SafeStr(obj["DeviceID"]),
                                Model = CleanText(SafeStr(obj["Model"])),
                                SerialNumber = CleanText(SafeStr(obj["SerialNumber"])),
                                FirmwareVersion = CleanText(SafeStr(obj["FirmwareRevision"])),
                                InterfaceType = iface,
                                IsUsbBridge = string.Equals(iface, "USB", StringComparison.OrdinalIgnoreCase),
                                SizeBytes = obj["Size"] != null ? Convert.ToUInt64(obj["Size"]) : 0UL,
                                WindowsHealthStatus = CleanText(SafeStr(obj["Status"]))
                            };
                            if (string.IsNullOrEmpty(d.DevicePath))
                                d.DevicePath = @"\\.\PhysicalDrive" + idx;
                            disks[idx] = d;
                        }
                        finally { obj.Dispose(); }
                    }
                }
            }
            catch { }
        }

        private void EnrichFromMsftStorage(Dictionary<int, DiskInfo> disks)
        {
            try
            {
                var scope = new ManagementScope(@"\\.\root\Microsoft\Windows\Storage");
                scope.Connect();

                try
                {
                    using (var s = new ManagementObjectSearcher(scope, new ObjectQuery("SELECT Number, PartitionStyle, BusType, FirmwareVersion, SerialNumber FROM MSFT_Disk")))
                    using (var res = s.Get())
                    {
                        foreach (ManagementObject obj in res)
                        {
                            try
                            {
                                int num = Convert.ToInt32(obj["Number"]);
                                DiskInfo d;
                                if (!disks.TryGetValue(num, out d)) continue;
                                ushort ps = obj["PartitionStyle"] != null ? Convert.ToUInt16(obj["PartitionStyle"]) : (ushort)0;
                                d.PartitionStyle = ps == 1 ? "MBR" : (ps == 2 ? "GPT" : "RAW");
                                if (string.IsNullOrEmpty(d.FirmwareVersion)) d.FirmwareVersion = CleanText(SafeStr(obj["FirmwareVersion"]));
                                if (string.IsNullOrEmpty(d.SerialNumber)) d.SerialNumber = CleanText(SafeStr(obj["SerialNumber"]));
                                ushort bt = obj["BusType"] != null ? Convert.ToUInt16(obj["BusType"]) : (ushort)0;
                                d.BusType = MapBusType(bt);
                                if (bt == 7) d.IsUsbBridge = true;
                            }
                            finally { obj.Dispose(); }
                        }
                    }
                }
                catch { }

                using (var searcher = new ManagementObjectSearcher(scope, new ObjectQuery("SELECT DeviceId, FriendlyName, MediaType, BusType, HealthStatus, SerialNumber, FirmwareVersion FROM MSFT_PhysicalDisk")))
                using (var results = searcher.Get())
                {
                    foreach (ManagementObject obj in results)
                    {
                        try
                        {
                            int num;
                            if (!int.TryParse(SafeStr(obj["DeviceId"]), out num)) continue;
                            DiskInfo d;
                            if (!disks.TryGetValue(num, out d)) continue;

                            ushort media = obj["MediaType"] != null ? Convert.ToUInt16(obj["MediaType"]) : (ushort)0;
                            ushort bus = obj["BusType"] != null ? Convert.ToUInt16(obj["BusType"]) : (ushort)0;
                            ushort health = obj["HealthStatus"] != null ? Convert.ToUInt16(obj["HealthStatus"]) : (ushort)0;

                            d.BusType = MapBusType(bus);
                            if (bus == 7) d.IsUsbBridge = true;
                            d.MediaType = media == 3 ? "HDD" : (media == 4 ? "SSD" : (media == 5 ? "SCM" : "Unknown"));
                            d.WindowsHealthStatus = health == 0 ? "Healthy" : (health == 1 ? "Warning" : (health == 2 ? "Unhealthy" : "Unknown"));

                            if (string.IsNullOrEmpty(d.Model)) d.Model = CleanText(SafeStr(obj["FriendlyName"]));
                            if (string.IsNullOrEmpty(d.SerialNumber)) d.SerialNumber = CleanText(SafeStr(obj["SerialNumber"]));
                            if (string.IsNullOrEmpty(d.FirmwareVersion)) d.FirmwareVersion = CleanText(SafeStr(obj["FirmwareVersion"]));

                            if (bus == 17) d.Kind = DriveKind.NvmeSsd;
                            else if (media == 4) d.Kind = DriveKind.SataSsd;
                            else if (media == 3) d.Kind = DriveKind.Hdd;
                            else if (d.Model.IndexOf("SSD", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                     d.Model.IndexOf("NVMe", StringComparison.OrdinalIgnoreCase) >= 0)
                                d.Kind = DriveKind.SataSsd;
                            else
                                d.Kind = DriveKind.Hdd;

                            try
                            {
                                using (var rels = obj.GetRelated("MSFT_StorageReliabilityCounter"))
                                {
                                    foreach (ManagementObject rc in rels)
                                    {
                                        try
                                        {
                                            if (rc["Temperature"] != null)
                                            {
                                                int t = Convert.ToInt32(rc["Temperature"]);
                                                if (t > 0 && t < 120) d.TemperatureC = t;
                                            }
                                            if (rc["Wear"] != null)
                                            {
                                                int w = Convert.ToInt32(rc["Wear"]);
                                                if (w >= 0 && w <= 100) d.WearPercentUsed = w;
                                            }
                                            if (rc["PowerOnHours"] != null)
                                            {
                                                ulong hrs = Convert.ToUInt64(rc["PowerOnHours"]);
                                                if (hrs > 0) d.PowerOnHours = hrs;
                                            }
                                            if (rc["StartStopCycleCount"] != null)
                                            {
                                                ulong cyc = Convert.ToUInt64(rc["StartStopCycleCount"]);
                                                if (cyc > 0) d.PowerCycleCount = cyc;
                                            }
                                        }
                                        finally { rc.Dispose(); }
                                    }
                                }
                            }
                            catch { }
                        }
                        finally { obj.Dispose(); }
                    }
                }
            }
            catch { }
        }

        private void MapVolumes(Dictionary<int, DiskInfo> disks)
        {
            try
            {
                var scope = new ManagementScope(@"\\.\root\Microsoft\Windows\Storage");
                scope.Connect();

                var volByLetter = new Dictionary<string, VolumeInfo>(StringComparer.OrdinalIgnoreCase);
                using (var vs = new ManagementObjectSearcher(scope, new ObjectQuery("SELECT DriveLetter, FileSystemLabel, FileSystem, Size, SizeRemaining FROM MSFT_Volume")))
                using (var vres = vs.Get())
                {
                    foreach (ManagementObject v in vres)
                    {
                        try
                        {
                            object dlObj = v["DriveLetter"];
                            if (dlObj == null) continue;
                            char ch = Convert.ToChar(dlObj);
                            if (ch == '\0' || !char.IsLetter(ch)) continue;
                            string letter = ch + ":";
                            volByLetter[letter] = new VolumeInfo
                            {
                                DriveLetter = letter,
                                Label = SafeStr(v["FileSystemLabel"]).Trim(),
                                FileSystem = SafeStr(v["FileSystem"]).Trim(),
                                TotalBytes = v["Size"] != null ? Convert.ToUInt64(v["Size"]) : 0UL,
                                FreeBytes = v["SizeRemaining"] != null ? Convert.ToUInt64(v["SizeRemaining"]) : 0UL
                            };
                        }
                        finally { v.Dispose(); }
                    }
                }

                using (var ps = new ManagementObjectSearcher(scope, new ObjectQuery("SELECT DiskNumber, DriveLetter, Size FROM MSFT_Partition")))
                using (var pres = ps.Get())
                {
                    foreach (ManagementObject p in pres)
                    {
                        try
                        {
                            if (p["DiskNumber"] == null || p["DriveLetter"] == null) continue;
                            int diskNum = Convert.ToInt32(p["DiskNumber"]);
                            char ch = Convert.ToChar(p["DriveLetter"]);
                            if (ch == '\0' || !char.IsLetter(ch)) continue;
                            DiskInfo d;
                            if (!disks.TryGetValue(diskNum, out d)) continue;
                            string letter = ch + ":";
                            VolumeInfo vi;
                            if (volByLetter.TryGetValue(letter, out vi))
                                d.Volumes.Add(vi);
                            else
                                d.Volumes.Add(new VolumeInfo { DriveLetter = letter, Label = "", FileSystem = "", TotalBytes = p["Size"] != null ? Convert.ToUInt64(p["Size"]) : 0UL });
                        }
                        finally { p.Dispose(); }
                    }
                }

                foreach (var d in disks.Values)
                {
                    d.Volumes.Sort(delegate(VolumeInfo a, VolumeInfo b) { return string.Compare(a.DriveLetter, b.DriveLetter, StringComparison.OrdinalIgnoreCase); });
                }
            }
            catch { }
        }

        // ==================== LAYER 1: NATIVE NVMe HEALTH LOG (PAGE 0x02) ====================

        private bool TryReadNvmeHealth(DiskInfo disk)
        {
            uint[] propIds = new uint[]
            {
                NativeInterop.StorageAdapterProtocolSpecificProperty,
                NativeInterop.StorageDeviceProtocolSpecificProperty
            };
            uint[] subValues = new uint[] { 0, 0xFFFFFFFF };

            using (var handle = OpenDrive(disk.DevicePath, NativeInterop.GENERIC_READ | NativeInterop.GENERIC_WRITE)
                                ?? OpenDrive(disk.DevicePath, NativeInterop.GENERIC_READ))
            {
                if (handle == null || handle.IsInvalid) return false;

                foreach (uint propId in propIds)
                {
                    foreach (uint subVal in subValues)
                    {
                        byte[] log = QueryNvmeLogPage(handle, propId, NativeInterop.NVME_LOG_PAGE_HEALTH_INFO, subVal, 512);
                        if (log != null && log.Length >= 256)
                        {
                            ushort tempK = BitConverter.ToUInt16(log, 1);
                            if (tempK >= 250 && tempK <= 420)
                            {
                                ParseNvmeHealthLog(disk, log);
                                disk.Kind = DriveKind.NvmeSsd;
                                disk.SmartSource = "Native NVMe Health Log (0x02)";
                                return true;
                            }
                        }
                    }
                }
            }
            return false;
        }

        public static byte[] QueryNvmeLogPage(SafeFileHandle handle, uint propertyId, uint logPageId, uint subValue, int dataLength)
        {
            const int headerOffset = 8;
            const int protocolStructSize = 40;
            byte[] buffer = new byte[headerOffset + protocolStructSize + dataLength];

            WriteUInt32(buffer, 0, propertyId);
            WriteUInt32(buffer, 4, NativeInterop.PropertyStandardQuery);
            WriteUInt32(buffer, headerOffset + 0, NativeInterop.ProtocolTypeNvme);
            WriteUInt32(buffer, headerOffset + 4, NativeInterop.NVMeDataTypeLogPage);
            WriteUInt32(buffer, headerOffset + 8, logPageId);
            WriteUInt32(buffer, headerOffset + 12, subValue);
            WriteUInt32(buffer, headerOffset + 16, (uint)protocolStructSize);
            WriteUInt32(buffer, headerOffset + 20, (uint)dataLength);

            uint returned;
            bool ok = NativeInterop.DeviceIoControl(
                handle, NativeInterop.IOCTL_STORAGE_QUERY_PROPERTY,
                buffer, buffer.Length, buffer, buffer.Length, out returned, IntPtr.Zero);

            if (!ok || returned < headerOffset + protocolStructSize) return null;
            uint dataOffset = BitConverter.ToUInt32(buffer, headerOffset + 16);
            uint retLen = BitConverter.ToUInt32(buffer, headerOffset + 20);
            int start = headerOffset + (int)dataOffset;
            if (retLen == 0 || start < headerOffset || start + (int)retLen > buffer.Length) return null;

            byte[] result = new byte[retLen];
            Buffer.BlockCopy(buffer, start, result, 0, (int)retLen);
            return result;
        }

        private void ParseNvmeHealthLog(DiskInfo disk, byte[] log)
        {
            byte critWarn = log[0];
            ushort tempK = BitConverter.ToUInt16(log, 1);
            int tempC = tempK - 273;
            byte availSpare = log[3];
            byte availSpareThresh = log[4];
            byte pctUsed = log[5];

            ulong dataUnitsRead = BitConverter.ToUInt64(log, 32);
            ulong dataUnitsWritten = BitConverter.ToUInt64(log, 48);
            ulong hostReadCmds = BitConverter.ToUInt64(log, 64);
            ulong hostWriteCmds = BitConverter.ToUInt64(log, 80);
            ulong ctrlBusyMin = BitConverter.ToUInt64(log, 96);
            ulong powerCycles = BitConverter.ToUInt64(log, 112);
            ulong powerOnHours = BitConverter.ToUInt64(log, 128);
            ulong unsafeShutdowns = BitConverter.ToUInt64(log, 144);
            ulong mediaErrors = BitConverter.ToUInt64(log, 160);
            ulong errLogEntries = BitConverter.ToUInt64(log, 176);
            uint warnTempTime = BitConverter.ToUInt32(log, 192);
            uint critTempTime = BitConverter.ToUInt32(log, 196);

            disk.NvmeCriticalWarning = critWarn;
            disk.TemperatureC = tempC;
            disk.AvailableSparePercent = availSpare;
            disk.WearPercentUsed = pctUsed;
            disk.PowerCycleCount = powerCycles;
            disk.PowerOnHours = powerOnHours;
            disk.UnsafeShutdowns = unsafeShutdowns;
            disk.MediaErrors = mediaErrors;
            disk.TotalReadGB = dataUnitsRead * 512000.0 / 1e9;
            disk.TotalWrittenGB = dataUnitsWritten * 512000.0 / 1e9;

            disk.ExtraTempsC.Clear();
            for (int i = 0; i < 8; i++)
            {
                ushort tk = BitConverter.ToUInt16(log, 200 + i * 2);
                if (tk >= 250 && tk <= 420)
                    disk.ExtraTempsC.Add(tk - 273);
            }

            disk.Attributes.Clear();
            AddNvmeAttr(disk, 0x01, "Critical Warning", critWarn, string.Format("0x{0:X2}", critWarn),
                critWarn == 0 ? HealthSeverity.Good : HealthSeverity.Critical, critWarn == 0 ? "OK" : "Warning");
            AddNvmeAttr(disk, 0x02, "Composite Temperature", (ulong)tempC, string.Format("{0} °C ({1} K)", tempC, tempK),
                tempC >= 75 ? HealthSeverity.Critical : (tempC >= 65 ? HealthSeverity.Warning : HealthSeverity.Good),
                tempC >= 75 ? "Critical" : (tempC >= 65 ? "Warm" : "OK"));
            AddNvmeAttr(disk, 0x03, "Available Spare", availSpare, string.Format("{0}% (Min {1}%)", availSpare, availSpareThresh),
                availSpare <= availSpareThresh ? HealthSeverity.Critical : (availSpare < 30 ? HealthSeverity.Warning : HealthSeverity.Good),
                availSpare <= availSpareThresh ? "Low Spare" : "OK", availSpare, availSpareThresh);
            AddNvmeAttr(disk, 0x04, "Available Spare Threshold", availSpareThresh, string.Format("{0}%", availSpareThresh),
                HealthSeverity.Good, "OK");
            AddNvmeAttr(disk, 0x05, "Percentage Used (Wear)", pctUsed, string.Format("{0}% used ({1}% left)", pctUsed, Math.Max(0, 100 - pctUsed)),
                pctUsed >= 90 ? HealthSeverity.Critical : (pctUsed >= 70 ? HealthSeverity.Warning : HealthSeverity.Good),
                pctUsed >= 90 ? "High Wear" : "OK", Math.Max(0, 100 - pctUsed), 0);
            AddNvmeAttr(disk, 0x06, "Data Units Read", dataUnitsRead, string.Format("{0} ({1:N0})", HealthCalculator.FormatDataVolume(disk.TotalReadGB), dataUnitsRead), HealthSeverity.Good, "OK");
            AddNvmeAttr(disk, 0x07, "Data Units Written", dataUnitsWritten, string.Format("{0} ({1:N0})", HealthCalculator.FormatDataVolume(disk.TotalWrittenGB), dataUnitsWritten), HealthSeverity.Good, "OK");
            AddNvmeAttr(disk, 0x08, "Host Read Commands", hostReadCmds, string.Format("{0:N0}", hostReadCmds), HealthSeverity.Good, "OK");
            AddNvmeAttr(disk, 0x09, "Host Write Commands", hostWriteCmds, string.Format("{0:N0}", hostWriteCmds), HealthSeverity.Good, "OK");
            AddNvmeAttr(disk, 0x0A, "Controller Busy Time", ctrlBusyMin, string.Format("{0:N0} min", ctrlBusyMin), HealthSeverity.Good, "OK");
            AddNvmeAttr(disk, 0x0B, "Power Cycles", powerCycles, string.Format("{0:N0}", powerCycles), HealthSeverity.Good, "OK");
            AddNvmeAttr(disk, 0x0C, "Power On Hours", powerOnHours, HealthCalculator.FormatPowerOnTime(powerOnHours), HealthSeverity.Good, "OK");
            AddNvmeAttr(disk, 0x0D, "Unsafe Shutdowns", unsafeShutdowns, string.Format("{0:N0}", unsafeShutdowns), HealthSeverity.Good, "OK");
            AddNvmeAttr(disk, 0x0E, "Media and Data Integrity Errors", mediaErrors, string.Format("{0:N0}", mediaErrors),
                mediaErrors > 0 ? HealthSeverity.Critical : HealthSeverity.Good, mediaErrors > 0 ? "Error" : "OK");
            AddNvmeAttr(disk, 0x0F, "Error Information Log Entries", errLogEntries, string.Format("{0:N0}", errLogEntries), HealthSeverity.Good, "OK");

            if (warnTempTime > 0 || critTempTime > 0)
            {
                AddNvmeAttr(disk, 0x10, "Warning Composite Temp Time", warnTempTime, string.Format("{0} min", warnTempTime),
                    warnTempTime > 0 ? HealthSeverity.Warning : HealthSeverity.Good, warnTempTime > 0 ? "Logged" : "OK");
                AddNvmeAttr(disk, 0x11, "Critical Composite Temp Time", critTempTime, string.Format("{0} min", critTempTime),
                    critTempTime > 0 ? HealthSeverity.Critical : HealthSeverity.Good, critTempTime > 0 ? "Logged" : "OK");
            }
            for (int i = 0; i < disk.ExtraTempsC.Count; i++)
            {
                int st = disk.ExtraTempsC[i];
                AddNvmeAttr(disk, (byte)(0x12 + i), string.Format("Temperature Sensor {0}", i + 1), (ulong)st,
                    string.Format("{0} °C", st),
                    st >= 75 ? HealthSeverity.Critical : (st >= 65 ? HealthSeverity.Warning : HealthSeverity.Good), "OK");
            }
        }

        private void AddNvmeAttr(DiskInfo disk, byte code, string name, ulong raw, string displayRaw,
            HealthSeverity severity, string statusText, int current = 100, int threshold = 0)
        {
            disk.Attributes.Add(new SmartAttribute
            {
                Id = code,
                CodeLabel = string.Format("NV{0:X2}", code),
                Name = name,
                Current = current,
                Worst = current,
                Threshold = threshold,
                RawValue = raw,
                DisplayRaw = displayRaw,
                Severity = severity,
                StatusText = statusText,
                IsNvmeField = true
            });
        }

        // ==================== LAYER 2: USB ENCLOSURE SCSI SAT-16 / SAT-12 & NVMe-OVER-USB ====================

        private bool TryReadUsbSatSmart(DiskInfo disk)
        {
            using (var handle = OpenDrive(disk.DevicePath, NativeInterop.GENERIC_READ | NativeInterop.GENERIC_WRITE))
            {
                if (handle == null || handle.IsInvalid) return false;

                // Try SAT-16 (0x85) first (JMicron, ASMedia, Realtek, WD/Seagate USB bridges)
                byte[] attr16 = SendScsiSatAtaIn(handle, true, NativeInterop.READ_ATTRIBUTES, NativeInterop.SMART_CMD);
                if (attr16 != null)
                {
                    byte[] thr16 = SendScsiSatAtaIn(handle, true, NativeInterop.READ_THRESHOLDS, NativeInterop.SMART_CMD);
                    if (ParseAtaSmartBuffers(disk, attr16, thr16))
                    {
                        disk.SmartSource = "USB / SCSI SAT-16 S.M.A.R.T.";
                        return true;
                    }
                }

                // Try SAT-12 (0xA1) fallback (older USB bridges)
                byte[] attr12 = SendScsiSatAtaIn(handle, false, NativeInterop.READ_ATTRIBUTES, NativeInterop.SMART_CMD);
                if (attr12 != null)
                {
                    byte[] thr12 = SendScsiSatAtaIn(handle, false, NativeInterop.READ_THRESHOLDS, NativeInterop.SMART_CMD);
                    if (ParseAtaSmartBuffers(disk, attr12, thr12))
                    {
                        disk.SmartSource = "USB / SCSI SAT-12 S.M.A.R.T.";
                        return true;
                    }
                }
            }
            return false;
        }

        public static byte[] SendScsiSatAtaIn(SafeFileHandle handle, bool sat16, byte feature, byte command)
        {
            byte[] cdb = new byte[16];
            byte cdbLen;
            if (sat16)
            {
                cdbLen = 16;
                cdb[0] = 0x85;                  // ATA PASS-THROUGH (16)
                cdb[1] = (4 << 1);              // PIO Data-In
                cdb[2] = 0x0E;                  // T_DIR=1 (from dev), BYTE_BLOCK=1, T_LENGTH=2 (sector count)
                cdb[4] = feature;               // Features
                cdb[6] = 1;                     // Sector count
                cdb[8] = 1;                     // LBA low
                cdb[10] = NativeInterop.SMART_CYL_LOW;
                cdb[12] = NativeInterop.SMART_CYL_HI;
                cdb[13] = 0xA0;                 // Device
                cdb[14] = command;              // Command (0xB0 SMART or 0xEC IDENTIFY)
            }
            else
            {
                cdbLen = 12;
                cdb[0] = 0xA1;                  // ATA PASS-THROUGH (12)
                cdb[1] = (4 << 1);              // PIO Data-In
                cdb[2] = 0x0E;
                cdb[3] = feature;
                cdb[4] = 1;
                cdb[5] = 1;
                cdb[6] = NativeInterop.SMART_CYL_LOW;
                cdb[7] = NativeInterop.SMART_CYL_HI;
                cdb[8] = 0xA0;
                cdb[9] = command;
            }
            return ExecuteScsiDirectIn(handle, cdb, cdbLen, 512);
        }

        private bool TryReadUsbNvmeBridge(DiskInfo disk)
        {
            using (var handle = OpenDrive(disk.DevicePath, NativeInterop.GENERIC_READ | NativeInterop.GENERIC_WRITE))
            {
                if (handle == null || handle.IsInvalid) return false;

                // Realtek RTL9210 NVMe-over-USB (CDB 0xE6: Get Log Page 0x02)
                byte[] rtlCdb = new byte[16];
                rtlCdb[0] = 0xE6;
                rtlCdb[1] = 0x02; // NVMe Get Log Page
                rtlCdb[2] = 0x02; // Log Page ID = SMART/Health
                rtlCdb[8] = 0x02; // 512 bytes (0x0200)
                byte[] rtlLog = ExecuteScsiDirectIn(handle, rtlCdb, 16, 512);
                if (rtlLog != null && rtlLog.Length >= 256)
                {
                    ushort tk = BitConverter.ToUInt16(rtlLog, 1);
                    if (tk >= 250 && tk <= 420)
                    {
                        ParseNvmeHealthLog(disk, rtlLog);
                        disk.Kind = DriveKind.NvmeSsd;
                        disk.IsUsbBridge = true;
                        disk.SmartSource = "USB NVMe Bridge (RTL9210)";
                        return true;
                    }
                }
            }
            return false;
        }

        public static byte[] ExecuteScsiDirectIn(SafeFileHandle handle, byte[] cdb, byte cdbLen, int dataLen)
        {
            IntPtr dataPtr = Marshal.AllocHGlobal(dataLen);
            IntPtr sptPtr = IntPtr.Zero;
            try
            {
                byte[] zeros = new byte[dataLen];
                Marshal.Copy(zeros, 0, dataPtr, dataLen);

                var sptwb = new NativeInterop.SCSI_PASS_THROUGH_DIRECT_WITH_BUFFER
                {
                    Sptd = new NativeInterop.SCSI_PASS_THROUGH_DIRECT
                    {
                        Length = (ushort)Marshal.SizeOf(typeof(NativeInterop.SCSI_PASS_THROUGH_DIRECT)),
                        CdbLength = cdbLen,
                        SenseInfoLength = 32,
                        DataIn = NativeInterop.SCSI_IOCTL_DATA_IN,
                        DataTransferLength = (uint)dataLen,
                        TimeOutValue = 5,
                        DataBuffer = dataPtr,
                        SenseInfoOffset = (uint)Marshal.OffsetOf(typeof(NativeInterop.SCSI_PASS_THROUGH_DIRECT_WITH_BUFFER), "SenseBuf"),
                        Cdb = cdb
                    },
                    SenseBuf = new byte[32]
                };

                int totalSize = Marshal.SizeOf(typeof(NativeInterop.SCSI_PASS_THROUGH_DIRECT_WITH_BUFFER));
                sptPtr = Marshal.AllocHGlobal(totalSize);
                Marshal.StructureToPtr(sptwb, sptPtr, false);

                uint returned;
                bool ok = NativeInterop.DeviceIoControl(
                    handle, NativeInterop.IOCTL_SCSI_PASS_THROUGH_DIRECT,
                    sptPtr, totalSize, sptPtr, totalSize, out returned, IntPtr.Zero);

                if (!ok) return null;

                var outStruct = (NativeInterop.SCSI_PASS_THROUGH_DIRECT_WITH_BUFFER)
                    Marshal.PtrToStructure(sptPtr, typeof(NativeInterop.SCSI_PASS_THROUGH_DIRECT_WITH_BUFFER));
                if (outStruct.Sptd.ScsiStatus != 0 && outStruct.Sptd.ScsiStatus != 2) return null;

                byte[] result = new byte[dataLen];
                Marshal.Copy(dataPtr, result, 0, dataLen);
                return result;
            }
            catch { return null; }
            finally
            {
                if (sptPtr != IntPtr.Zero) Marshal.FreeHGlobal(sptPtr);
                if (dataPtr != IntPtr.Zero) Marshal.FreeHGlobal(dataPtr);
            }
        }

        // ==================== LAYER 3: NATIVE ATA SMART & PASS-THROUGH ====================

        private bool TryReadAtaSmart(DiskInfo disk)
        {
            using (var handle = OpenDrive(disk.DevicePath, NativeInterop.GENERIC_READ | NativeInterop.GENERIC_WRITE))
            {
                if (handle == null || handle.IsInvalid) return false;
                byte[] attrData = SendAtaSmartRcv(handle, (byte)disk.DiskNumber, NativeInterop.READ_ATTRIBUTES);
                if (attrData == null) return false;
                byte[] threshData = SendAtaSmartRcv(handle, (byte)disk.DiskNumber, NativeInterop.READ_THRESHOLDS);
                if (ParseAtaSmartBuffers(disk, attrData, threshData))
                {
                    disk.SmartSource = "Native ATA S.M.A.R.T.";
                    return true;
                }
            }
            return false;
        }

        private byte[] SendAtaSmartRcv(SafeFileHandle handle, byte driveNumber, byte feature)
        {
            byte[] inBuf = new byte[33];
            WriteUInt32(inBuf, 0, 512);
            inBuf[4] = feature;
            inBuf[5] = 1;
            inBuf[6] = 1;
            inBuf[7] = NativeInterop.SMART_CYL_LOW;
            inBuf[8] = NativeInterop.SMART_CYL_HI;
            inBuf[9] = 0xA0;
            inBuf[10] = NativeInterop.SMART_CMD;
            inBuf[12] = driveNumber;

            byte[] outBuf = new byte[16 + 512];
            uint returned;
            bool ok = NativeInterop.DeviceIoControl(
                handle, NativeInterop.SMART_RCV_DRIVE_DATA,
                inBuf, inBuf.Length, outBuf, outBuf.Length, out returned, IntPtr.Zero);

            if (!ok || returned < 16 + 362 || outBuf[4] != 0) return null;
            byte[] data = new byte[512];
            Buffer.BlockCopy(outBuf, 16, data, 0, 512);
            return data;
        }

        private bool TryReadAtaPassThrough(DiskInfo disk)
        {
            using (var handle = OpenDrive(disk.DevicePath, NativeInterop.GENERIC_READ | NativeInterop.GENERIC_WRITE))
            {
                if (handle == null || handle.IsInvalid) return false;
                byte[] attrData = SendAtaPassThroughIn(handle, NativeInterop.READ_ATTRIBUTES, NativeInterop.SMART_CMD, true);
                if (attrData == null) return false;
                byte[] threshData = SendAtaPassThroughIn(handle, NativeInterop.READ_THRESHOLDS, NativeInterop.SMART_CMD, true);
                if (ParseAtaSmartBuffers(disk, attrData, threshData))
                {
                    disk.SmartSource = "ATA Pass-Through S.M.A.R.T.";
                    return true;
                }
            }
            return false;
        }

        public static byte[] SendAtaPassThroughIn(SafeFileHandle handle, byte feature, byte command, bool smartCyl)
        {
            int hdrSize = Marshal.SizeOf(typeof(NativeInterop.ATA_PASS_THROUGH_EX));
            byte[] buf = new byte[hdrSize + 512];

            var apt = new NativeInterop.ATA_PASS_THROUGH_EX
            {
                Length = (ushort)hdrSize,
                AtaFlags = (ushort)(NativeInterop.ATA_FLAGS_DATA_IN | NativeInterop.ATA_FLAGS_DRDY_REQUIRED),
                DataTransferLength = 512,
                TimeOutValue = 5,
                DataBufferOffset = (IntPtr)hdrSize,
                PreviousTaskFile = new byte[8],
                CurrentTaskFile = new byte[8]
            };

            apt.CurrentTaskFile[0] = feature;
            apt.CurrentTaskFile[1] = 1;
            apt.CurrentTaskFile[2] = 1;
            apt.CurrentTaskFile[3] = smartCyl ? NativeInterop.SMART_CYL_LOW : (byte)0;
            apt.CurrentTaskFile[4] = smartCyl ? NativeInterop.SMART_CYL_HI : (byte)0;
            apt.CurrentTaskFile[5] = 0xA0;
            apt.CurrentTaskFile[6] = command;

            IntPtr ptr = Marshal.AllocHGlobal(hdrSize);
            try
            {
                Marshal.StructureToPtr(apt, ptr, false);
                Marshal.Copy(ptr, buf, 0, hdrSize);
            }
            finally { Marshal.FreeHGlobal(ptr); }

            uint returned;
            bool ok = NativeInterop.DeviceIoControl(
                handle, NativeInterop.IOCTL_ATA_PASS_THROUGH,
                buf, buf.Length, buf, buf.Length, out returned, IntPtr.Zero);

            if (!ok || returned < hdrSize + 512) return null;
            byte[] data = new byte[512];
            Buffer.BlockCopy(buf, hdrSize, data, 0, 512);
            return data;
        }

        private void TryReadTrimAndWriteCache(DiskInfo disk)
        {
            disk.TrimStatus = disk.Kind == DriveKind.Hdd ? "N/A (HDD)" : "Unknown";
            disk.WriteCacheStatus = "Unknown";

            bool osTrimDisabled = false;
            try
            {
                using (var fsKey = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentVersion\Control\FileSystem", false))
                {
                    if (fsKey != null)
                    {
                        object v = fsKey.GetValue("DisableDeleteNotify");
                        if (v != null && Convert.ToInt32(v) != 0) osTrimDisabled = true;
                    }
                }
            }
            catch { }

            using (var handle = OpenDrive(disk.DevicePath, NativeInterop.GENERIC_READ)
                                ?? OpenDrive(disk.DevicePath, NativeInterop.GENERIC_READ | NativeInterop.GENERIC_WRITE))
            {
                if (handle == null || handle.IsInvalid) return;

                // 1. StorageDeviceTrimProperty (PropertyId = 8)
                try
                {
                    byte[] q = new byte[12];
                    WriteUInt32(q, 0, 8); // StorageDeviceTrimProperty
                    WriteUInt32(q, 4, NativeInterop.PropertyStandardQuery);
                    byte[] outBuf = new byte[16];
                    uint ret;
                    if (NativeInterop.DeviceIoControl(handle, NativeInterop.IOCTL_STORAGE_QUERY_PROPERTY, q, q.Length, outBuf, outBuf.Length, out ret, IntPtr.Zero) && ret >= 9)
                    {
                        bool hwTrim = outBuf[8] != 0;
                        if (disk.Kind == DriveKind.Hdd)
                            disk.TrimStatus = hwTrim ? "Supported (SMR/Trim)" : "Not Applicable (HDD)";
                        else if (hwTrim && !osTrimDisabled)
                            disk.TrimStatus = "Enabled (Hardware + Windows NTFS)";
                        else if (hwTrim && osTrimDisabled)
                            disk.TrimStatus = "Supported (Disabled in Windows OS)";
                        else
                            disk.TrimStatus = "Not Supported";
                    }
                }
                catch { }

                // 2. StorageDeviceWriteCacheProperty (PropertyId = 4)
                try
                {
                    byte[] q = new byte[12];
                    WriteUInt32(q, 0, 4); // StorageDeviceWriteCacheProperty
                    WriteUInt32(q, 4, NativeInterop.PropertyStandardQuery);
                    byte[] outBuf = new byte[32];
                    uint ret;
                    if (NativeInterop.DeviceIoControl(handle, NativeInterop.IOCTL_STORAGE_QUERY_PROPERTY, q, q.Length, outBuf, outBuf.Length, out ret, IntPtr.Zero) && ret >= 16)
                    {
                        uint cacheType = BitConverter.ToUInt32(outBuf, 8);
                        uint cacheEnabled = BitConverter.ToUInt32(outBuf, 12);
                        string typeName = cacheType == 2 ? "Write-Back" : (cacheType == 3 ? "Write-Through" : (cacheType == 1 ? "None" : "Standard"));
                        if (cacheEnabled == 2) disk.WriteCacheStatus = string.Format("Enabled ({0})", typeName);
                        else if (cacheEnabled == 1) disk.WriteCacheStatus = "Disabled";
                        else disk.WriteCacheStatus = typeName;
                    }
                }
                catch { }
            }
        }

        private void TryReadAtaIdentifyPowerControl(DiskInfo disk)
        {
            using (var handle = OpenDrive(disk.DevicePath, NativeInterop.GENERIC_READ | NativeInterop.GENERIC_WRITE))
            {
                if (handle == null || handle.IsInvalid) return;
                byte[] id = SendAtaPassThroughIn(handle, 0, NativeInterop.ID_CMD, false);
                if (id == null && disk.IsUsbBridge)
                    id = SendScsiSatAtaIn(handle, true, 0, NativeInterop.ID_CMD);
                if (id == null || id.Length < 512) return;

                ushort w83 = BitConverter.ToUInt16(id, 83 * 2);
                ushort w86 = BitConverter.ToUInt16(id, 86 * 2);
                ushort w91 = BitConverter.ToUInt16(id, 91 * 2);
                ushort w94 = BitConverter.ToUInt16(id, 94 * 2);

                disk.PowerControl = new ApmAamInfo
                {
                    ApmSupported = (w83 & (1 << 3)) != 0,
                    ApmEnabled = (w86 & (1 << 3)) != 0,
                    ApmLevel = w91 & 0xFF,
                    AamSupported = (w83 & (1 << 9)) != 0,
                    AamEnabled = (w86 & (1 << 9)) != 0,
                    AamCurrent = w94 & 0xFF,
                    AamRecommended = (w94 >> 8) & 0xFF
                };
            }
        }

        // ==================== LAYER 4: WMI ATAPI FALLBACK ====================

        private class WmiSmartEntry { public string InstanceName; public byte[] Data; public byte[] Thresholds; }

        private List<WmiSmartEntry> ReadWmiAtapiSmartFallback()
        {
            var list = new List<WmiSmartEntry>();
            try
            {
                var threshMap = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
                using (var ts = new ManagementObjectSearcher(@"root\wmi", "SELECT InstanceName, VendorSpecific FROM MSStorageDriver_FailurePredictThresholds"))
                using (var tres = ts.Get())
                {
                    foreach (ManagementObject obj in tres)
                    {
                        try
                        {
                            string inst = SafeStr(obj["InstanceName"]);
                            byte[] vs = obj["VendorSpecific"] as byte[];
                            if (!string.IsNullOrEmpty(inst) && vs != null) threshMap[inst] = vs;
                        }
                        finally { obj.Dispose(); }
                    }
                }
                using (var ds = new ManagementObjectSearcher(@"root\wmi", "SELECT InstanceName, VendorSpecific FROM MSStorageDriver_ATAPISmartData"))
                using (var dres = ds.Get())
                {
                    foreach (ManagementObject obj in dres)
                    {
                        try
                        {
                            string inst = SafeStr(obj["InstanceName"]);
                            byte[] vs = obj["VendorSpecific"] as byte[];
                            if (vs != null && vs.Length >= 362)
                            {
                                byte[] th = null;
                                threshMap.TryGetValue(inst, out th);
                                list.Add(new WmiSmartEntry { InstanceName = inst, Data = vs, Thresholds = th });
                            }
                        }
                        finally { obj.Dispose(); }
                    }
                }
            }
            catch { }
            return list;
        }

        private void TryApplyWmiSmartFallback(DiskInfo disk, List<WmiSmartEntry> entries)
        {
            string modelToken = (disk.Model ?? "").Split(' ')[0];
            foreach (var e in entries)
            {
                if (!string.IsNullOrEmpty(modelToken) &&
                    e.InstanceName.IndexOf(modelToken, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    if (ParseAtaSmartBuffers(disk, e.Data, e.Thresholds))
                        disk.SmartSource = "WMI ATAPI S.M.A.R.T.";
                    return;
                }
            }
        }

        // ==================== ATA S.M.A.R.T. PARSER ====================

        private bool ParseAtaSmartBuffers(DiskInfo disk, byte[] attrBuf, byte[] threshBuf)
        {
            if (attrBuf == null || attrBuf.Length < 362) return false;

            var thresholds = new Dictionary<byte, int>();
            if (threshBuf != null && threshBuf.Length >= 362)
            {
                for (int i = 0; i < 30; i++)
                {
                    int off = 2 + i * 12;
                    byte id = threshBuf[off];
                    if (id != 0) thresholds[id] = threshBuf[off + 1];
                }
            }

            var parsed = new List<SmartAttribute>();
            int? tempFromC2 = null, tempFromBE = null, tempFromE7 = null, lifeLeftPct = null;

            for (int i = 0; i < 30; i++)
            {
                int off = 2 + i * 12;
                byte id = attrBuf[off];
                if (id == 0) continue;

                ushort flags = BitConverter.ToUInt16(attrBuf, off + 1);
                int current = attrBuf[off + 3];
                int worst = attrBuf[off + 4];
                ulong raw = 0;
                for (int b = 0; b < 6; b++) raw |= ((ulong)attrBuf[off + 5 + b]) << (8 * b);

                int thresh = 0;
                thresholds.TryGetValue(id, out thresh);

                string name = SmartCatalog.GetAttributeName(id, disk.Kind);
                string displayRaw = FormatAtaRaw(id, raw, current, disk.Kind);
                HealthSeverity sev = HealthSeverity.Good;
                string status = "OK";

                switch (id)
                {
                    case 0x05:
                        disk.ReallocatedSectors = raw & 0xFFFFFFFF;
                        if (disk.ReallocatedSectors > 0) { sev = disk.ReallocatedSectors > 20 ? HealthSeverity.Critical : HealthSeverity.Warning; status = "Warning"; }
                        break;
                    case 0x09:
                        ulong hrs = raw & 0x00FFFFFF;
                        if (hrs > 0) disk.PowerOnHours = hrs;
                        break;
                    case 0x0C:
                        disk.PowerCycleCount = raw & 0xFFFFFFFF;
                        break;
                    case 0xA9:
                        if (disk.Kind == DriveKind.SataSsd)
                        {
                            int val = (raw >= 1 && raw <= 100) ? (int)raw : (current >= 1 && current <= 100 ? current : -1);
                            if (val >= 0) lifeLeftPct = val;
                        }
                        break;
                    case 0xB1:
                        if (disk.Kind == DriveKind.SataSsd && current >= 1 && current <= 100 && !lifeLeftPct.HasValue)
                            lifeLeftPct = current;
                        break;
                    case 0xBE:
                        int tBe = (int)(raw & 0xFF);
                        if (tBe >= 10 && tBe <= 95) tempFromBE = tBe;
                        break;
                    case 0xC0:
                        disk.UnsafeShutdowns = raw & 0xFFFFFFFF;
                        break;
                    case 0xC2:
                        int tC2 = (int)(raw & 0xFF);
                        if (tC2 >= 10 && tC2 <= 95) tempFromC2 = tC2;
                        break;
                    case 0xC5:
                        disk.PendingSectors = raw & 0xFFFFFFFF;
                        if (disk.PendingSectors > 0) { sev = disk.PendingSectors > 10 ? HealthSeverity.Critical : HealthSeverity.Warning; status = "Warning"; }
                        break;
                    case 0xC6:
                        disk.UncorrectableSectors = raw & 0xFFFFFFFF;
                        if (disk.UncorrectableSectors > 0) { sev = HealthSeverity.Critical; status = "Critical"; }
                        break;
                    case 0xC7:
                        disk.CrcErrors = raw & 0xFFFFFFFF;
                        if (disk.CrcErrors > 0) { sev = HealthSeverity.Warning; status = "Cable/CRC"; }
                        break;
                    case 0xCA:
                        if (disk.Kind == DriveKind.SataSsd && raw <= 100) lifeLeftPct = 100 - (int)raw;
                        break;
                    case 0xE7:
                        if (disk.Kind == DriveKind.SataSsd)
                        {
                            ulong rawLow = raw & 0xFF;
                            if (rawLow >= 1 && rawLow <= 100 && (current == 100 || (int)rawLow < current))
                            {
                                lifeLeftPct = (int)rawLow;
                                displayRaw = string.Format("{0}% left (0x{1:X})", rawLow, raw);
                            }
                            else if (current >= 1 && current <= 100)
                            {
                                lifeLeftPct = current;
                                displayRaw = string.Format("{0}% left (0x{1:X})", current, raw);
                            }
                            else if (raw >= 10 && raw <= 85) tempFromE7 = (int)raw;
                        }
                        break;
                    case 0xE9:
                        if (disk.Kind == DriveKind.SataSsd && !lifeLeftPct.HasValue && current >= 1 && current <= 100 && raw == 0)
                            lifeLeftPct = current;
                        break;
                    case 0xF1:
                        if (disk.Kind == DriveKind.SataSsd && raw > 0)
                            disk.TotalWrittenGB = raw < 2000000 ? (double)raw : (raw * 512.0 / 1e9);
                        break;
                    case 0xF2:
                        if (disk.Kind == DriveKind.SataSsd && raw > 0)
                            disk.TotalReadGB = raw < 2000000 ? (double)raw : (raw * 512.0 / 1e9);
                        break;
                }

                parsed.Add(new SmartAttribute
                {
                    Id = id,
                    CodeLabel = string.Format("{0:X2}", id),
                    Name = name,
                    Flags = flags,
                    Current = current,
                    Worst = worst,
                    Threshold = thresh,
                    RawValue = raw,
                    DisplayRaw = displayRaw,
                    Severity = sev,
                    StatusText = status,
                    IsNvmeField = false
                });
            }

            if (parsed.Count == 0) return false;

            disk.Attributes = parsed;
            if (tempFromC2.HasValue) disk.TemperatureC = tempFromC2.Value;
            else if (tempFromBE.HasValue) disk.TemperatureC = tempFromBE.Value;
            else if (!disk.TemperatureC.HasValue && tempFromE7.HasValue) disk.TemperatureC = tempFromE7.Value;

            if (lifeLeftPct.HasValue)
            {
                int derivedWear = Math.Max(0, Math.Min(100, 100 - lifeLeftPct.Value));
                if (!disk.WearPercentUsed.HasValue || (disk.WearPercentUsed.Value == 0 && derivedWear > 0))
                    disk.WearPercentUsed = derivedWear;
            }
            return true;
        }

        private string FormatAtaRaw(byte id, ulong raw, int current, DriveKind kind)
        {
            if (id == 0xC2 || id == 0xBE)
            {
                int curT = (int)(raw & 0xFF);
                if (curT >= 10 && curT <= 95) return string.Format("{0} °C (0x{1:X})", curT, raw);
            }
            if (id == 0x09) return string.Format("{0:N0} h (0x{1:X})", raw & 0x00FFFFFF, raw);
            if (raw == 0) return "0";
            return string.Format("{0:N0} (0x{1:X})", raw, raw);
        }

        public static SafeFileHandle OpenDrive(string path, uint access, uint flags = 0)
        {
            try
            {
                var h = NativeInterop.CreateFile(
                    path, access,
                    NativeInterop.FILE_SHARE_READ | NativeInterop.FILE_SHARE_WRITE,
                    IntPtr.Zero, NativeInterop.OPEN_EXISTING, flags, IntPtr.Zero);
                return h.IsInvalid ? null : h;
            }
            catch { return null; }
        }

        private static void WriteUInt32(byte[] buf, int offset, uint val)
        {
            buf[offset + 0] = (byte)(val & 0xFF);
            buf[offset + 1] = (byte)((val >> 8) & 0xFF);
            buf[offset + 2] = (byte)((val >> 16) & 0xFF);
            buf[offset + 3] = (byte)((val >> 24) & 0xFF);
        }

        private static string SafeStr(object obj) { return obj == null ? "" : obj.ToString(); }

        private static string CleanText(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length);
            bool prevSpace = false;
            foreach (char c in s.Trim())
            {
                if (char.IsWhiteSpace(c)) { if (!prevSpace) sb.Append(' '); prevSpace = true; }
                else { sb.Append(c); prevSpace = false; }
            }
            return sb.ToString();
        }

        private static string MapBusType(ushort bus)
        {
            switch (bus)
            {
                case 1: return "SCSI";
                case 2: return "ATAPI";
                case 3: return "ATA";
                case 7: return "USB";
                case 8: return "RAID";
                case 10: return "SAS";
                case 11: return "SATA";
                case 12: return "SD";
                case 14: return "Virtual";
                case 17: return "NVMe";
                default: return "Unknown";
            }
        }
    }
}

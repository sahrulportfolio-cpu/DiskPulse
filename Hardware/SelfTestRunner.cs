using System;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using DiskPulse.Models;

namespace DiskPulse.Hardware
{
    internal enum SelfTestType
    {
        Short = 1,
        Extended = 2,
        Abort = 3
    }

    internal class SelfTestPollResult
    {
        public bool InProgress;
        public int ProgressPercent; // 0..100
        public bool Failed;
        public string Message;
    }

    internal static class SelfTestRunner
    {
        public static bool StartSelfTest(DiskInfo disk, SelfTestType type, out string message)
        {
            message = "";
            if (disk == null) { message = "No drive selected."; return false; }

            if (disk.Kind == DriveKind.NvmeSsd)
                return StartNvmeSelfTest(disk, type, out message);

            return StartAtaSelfTest(disk, type, out message);
        }

        private static bool StartAtaSelfTest(DiskInfo disk, SelfTestType type, out string message)
        {
            byte subCmd = type == SelfTestType.Short ? (byte)0x01 : (type == SelfTestType.Extended ? (byte)0x02 : (byte)0x7F);

            using (var handle = DiskScanner.OpenDrive(disk.DevicePath, NativeInterop.GENERIC_READ | NativeInterop.GENERIC_WRITE))
            {
                if (handle == null || handle.IsInvalid)
                {
                    message = "Unable to open drive handle (Administrator privileges required).";
                    return false;
                }

                // Try native IOCTL_ATA_PASS_THROUGH
                if (SendAtaOfflineImmediate(handle, subCmd))
                {
                    message = type == SelfTestType.Abort
                        ? "Hardware S.M.A.R.T. Self-Test aborted."
                        : string.Format("Hardware S.M.A.R.T. {0} Self-Test started on {1}.", type, disk.Model);
                    return true;
                }

                // Fallback: USB SCSI SAT-16 non-data command
                if (SendSat16OfflineImmediate(handle, subCmd))
                {
                    message = type == SelfTestType.Abort
                        ? "USB SAT S.M.A.R.T. Self-Test aborted."
                        : string.Format("USB SAT S.M.A.R.T. {0} Self-Test started on {1}.", type, disk.Model);
                    return true;
                }

                message = "Controller rejected ATA S.M.A.R.T. Self-Test command (may not be supported on this bridge/firmware).";
                return false;
            }
        }

        private static bool SendAtaOfflineImmediate(SafeFileHandle handle, byte subCmd)
        {
            int hdrSize = Marshal.SizeOf(typeof(NativeInterop.ATA_PASS_THROUGH_EX));
            byte[] buf = new byte[hdrSize];

            var apt = new NativeInterop.ATA_PASS_THROUGH_EX
            {
                Length = (ushort)hdrSize,
                AtaFlags = NativeInterop.ATA_FLAGS_DRDY_REQUIRED,
                DataTransferLength = 0,
                TimeOutValue = 10,
                DataBufferOffset = IntPtr.Zero,
                PreviousTaskFile = new byte[8],
                CurrentTaskFile = new byte[8]
            };

            apt.CurrentTaskFile[0] = NativeInterop.EXECUTE_OFFLINE_IMMEDIATE; // Feature 0xD4
            apt.CurrentTaskFile[1] = 0;
            apt.CurrentTaskFile[2] = subCmd; // LBA Low = 0x01 Short, 0x02 Extended, 0x7F Abort
            apt.CurrentTaskFile[3] = NativeInterop.SMART_CYL_LOW;
            apt.CurrentTaskFile[4] = NativeInterop.SMART_CYL_HI;
            apt.CurrentTaskFile[5] = 0xA0;
            apt.CurrentTaskFile[6] = NativeInterop.SMART_CMD;

            IntPtr ptr = Marshal.AllocHGlobal(hdrSize);
            try
            {
                Marshal.StructureToPtr(apt, ptr, false);
                Marshal.Copy(ptr, buf, 0, hdrSize);
            }
            finally { Marshal.FreeHGlobal(ptr); }

            uint ret;
            return NativeInterop.DeviceIoControl(
                handle, NativeInterop.IOCTL_ATA_PASS_THROUGH,
                buf, buf.Length, buf, buf.Length, out ret, IntPtr.Zero);
        }

        private static bool SendSat16OfflineImmediate(SafeFileHandle handle, byte subCmd)
        {
            byte[] cdb = new byte[16];
            cdb[0] = 0x85;
            cdb[1] = (3 << 1); // Non-data
            cdb[2] = 0x00;
            cdb[4] = NativeInterop.EXECUTE_OFFLINE_IMMEDIATE;
            cdb[8] = subCmd;
            cdb[10] = NativeInterop.SMART_CYL_LOW;
            cdb[12] = NativeInterop.SMART_CYL_HI;
            cdb[13] = 0xA0;
            cdb[14] = NativeInterop.SMART_CMD;

            var sptwb = new NativeInterop.SCSI_PASS_THROUGH_DIRECT_WITH_BUFFER
            {
                Sptd = new NativeInterop.SCSI_PASS_THROUGH_DIRECT
                {
                    Length = (ushort)Marshal.SizeOf(typeof(NativeInterop.SCSI_PASS_THROUGH_DIRECT)),
                    CdbLength = 16,
                    SenseInfoLength = 32,
                    DataIn = NativeInterop.SCSI_IOCTL_DATA_UNSPECIFIED,
                    DataTransferLength = 0,
                    TimeOutValue = 10,
                    DataBuffer = IntPtr.Zero,
                    SenseInfoOffset = (uint)Marshal.OffsetOf(typeof(NativeInterop.SCSI_PASS_THROUGH_DIRECT_WITH_BUFFER), "SenseBuf"),
                    Cdb = cdb
                },
                SenseBuf = new byte[32]
            };

            int size = Marshal.SizeOf(typeof(NativeInterop.SCSI_PASS_THROUGH_DIRECT_WITH_BUFFER));
            IntPtr ptr = Marshal.AllocHGlobal(size);
            try
            {
                Marshal.StructureToPtr(sptwb, ptr, false);
                uint ret;
                return NativeInterop.DeviceIoControl(
                    handle, NativeInterop.IOCTL_SCSI_PASS_THROUGH_DIRECT,
                    ptr, size, ptr, size, out ret, IntPtr.Zero);
            }
            finally { Marshal.FreeHGlobal(ptr); }
        }

        private static bool StartNvmeSelfTest(DiskInfo disk, SelfTestType type, out string message)
        {
            // NVMe Device Self-Test Admin Command (Opcode 0x14, CDW10 STC = 1 Short / 2 Extended / 0xF Abort)
            uint stc = type == SelfTestType.Short ? 1u : (type == SelfTestType.Extended ? 2u : 0xFu);

            using (var handle = DiskScanner.OpenDrive(disk.DevicePath, NativeInterop.GENERIC_READ | NativeInterop.GENERIC_WRITE))
            {
                if (handle == null || handle.IsInvalid)
                {
                    message = "Unable to open NVMe drive handle.";
                    return false;
                }

                // STORAGE_PROTOCOL_COMMAND header (48 bytes) + 64-byte NVMe Submission Queue Entry
                const int cmdHeaderSize = 48;
                const int nvmeSqeSize = 64;
                byte[] buf = new byte[cmdHeaderSize + nvmeSqeSize];

                WriteUInt32(buf, 0, 1);  // Version = STORAGE_PROTOCOL_STRUCTURE_VERSION
                WriteUInt32(buf, 4, (uint)cmdHeaderSize); // Length
                WriteUInt32(buf, 8, NativeInterop.ProtocolTypeNvme);
                WriteUInt32(buf, 12, NativeInterop.STORAGE_PROTOCOL_COMMAND_FLAG_ADAPTER_REQUEST);
                WriteUInt32(buf, 24, 15); // TimeOutValue (sec)
                WriteUInt32(buf, 36, (uint)nvmeSqeSize); // CommandLength
                WriteUInt32(buf, 40, 0);  // ErrorInfoLength
                WriteUInt32(buf, 44, 0);  // DataToDeviceTransferLength

                // NVMe Command SQE at offset 48:
                buf[cmdHeaderSize + 0] = 0x14; // Opcode: Device Self-Test
                WriteUInt32(buf, cmdHeaderSize + 4, 0xFFFFFFFFu); // NSID = all namespaces
                WriteUInt32(buf, cmdHeaderSize + 40, stc);        // CDW10 = STC

                uint returned;
                bool ok = NativeInterop.DeviceIoControl(
                    handle, NativeInterop.IOCTL_STORAGE_PROTOCOL_COMMAND,
                    buf, buf.Length, buf, buf.Length, out returned, IntPtr.Zero);

                if (ok)
                {
                    message = type == SelfTestType.Abort
                        ? "NVMe Device Self-Test aborted."
                        : string.Format("NVMe {0} Self-Test started on {1}.", type, disk.Model);
                    return true;
                }

                message = "This NVMe controller/firmware does not support Windows Admin Self-Test passthrough (use Surface Read Test instead).";
                return false;
            }
        }

        public static SelfTestPollResult PollSelfTestDetailed(DiskInfo disk)
        {
            var r = new SelfTestPollResult { InProgress = false, ProgressPercent = 0, Failed = false, Message = "N/A" };
            if (disk == null) return r;
            using (var handle = DiskScanner.OpenDrive(disk.DevicePath, NativeInterop.GENERIC_READ | NativeInterop.GENERIC_WRITE))
            {
                if (handle == null || handle.IsInvalid) { r.Message = "Unable to query drive"; return r; }

                if (disk.Kind == DriveKind.NvmeSsd)
                {
                    byte[] log = DiskScanner.QueryNvmeLogPage(handle, NativeInterop.StorageAdapterProtocolSpecificProperty,
                        NativeInterop.NVME_LOG_PAGE_SELF_TEST, 0, 564);
                    if (log != null && log.Length >= 8)
                    {
                        byte op = (byte)(log[0] & 0x0F);
                        byte pct = (byte)(log[1] & 0x7F);
                        if (op == 1 || op == 2)
                        {
                            r.InProgress = true;
                            r.ProgressPercent = Math.Max(5, Math.Min(99, (int)pct));
                            r.Message = string.Format("NVMe {0} Self-Test in progress ({1}%)", op == 1 ? "Short" : "Extended", pct);
                            return r;
                        }
                        byte lastRes = (byte)(log[4] & 0x0F);
                        r.ProgressPercent = 100;
                        if (lastRes == 0) { r.Message = "Completed · Last NVMe self-test passed without errors"; return r; }
                        if (lastRes == 0xF) { r.ProgressPercent = 0; r.Message = "Idle · No NVMe self-test log entry yet"; return r; }
                        r.Failed = true;
                        r.Message = string.Format("Completed · NVMe self-test reported code 0x{0:X}", lastRes);
                        return r;
                    }
                    r.Message = "NVMe self-test log not exposed by firmware";
                    return r;
                }
                else
                {
                    byte[] data = DiskScanner.SendAtaPassThroughIn(handle, NativeInterop.READ_ATTRIBUTES, NativeInterop.SMART_CMD, true);
                    if (data != null && data.Length >= 364)
                    {
                        byte st = data[363];
                        int code = (st >> 4) & 0x0F;
                        int remPct = (st & 0x0F) * 10;
                        switch (code)
                        {
                            case 0:
                                r.ProgressPercent = 100;
                                r.Message = "Idle · Previous self-test completed without error";
                                return r;
                            case 1:
                                r.Message = "Aborted by host";
                                return r;
                            case 2:
                                r.Message = "Interrupted by host reset";
                                return r;
                            case 15:
                                r.InProgress = true;
                                r.ProgressPercent = Math.Max(5, Math.Min(95, 100 - remPct));
                                r.Message = string.Format("Self-test in progress ({0}% complete, {1}% remaining)", 100 - remPct, remPct);
                                return r;
                            default:
                                r.Failed = true;
                                r.ProgressPercent = 100;
                                r.Message = string.Format("Self-test reported failure code {0}", code);
                                return r;
                        }
                    }
                    r.Message = "Self-test status unavailable";
                    return r;
                }
            }
        }

        public static string PollSelfTestStatus(DiskInfo disk)
        {
            return PollSelfTestDetailed(disk).Message;
        }

        private static void WriteUInt32(byte[] buf, int offset, uint val)
        {
            buf[offset + 0] = (byte)(val & 0xFF);
            buf[offset + 1] = (byte)((val >> 8) & 0xFF);
            buf[offset + 2] = (byte)((val >> 16) & 0xFF);
            buf[offset + 3] = (byte)((val >> 24) & 0xFF);
        }
    }
}

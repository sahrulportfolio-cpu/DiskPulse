using System;
using System.Runtime.InteropServices;
using DiskPulse.Models;

namespace DiskPulse.Hardware
{
    internal static class ApmAamController
    {
        public static bool SetApmLevel(DiskInfo disk, int level, out string message)
        {
            // level 0 => disable APM (subcommand 0x85); 1..254 => enable APM (subcommand 0x05)
            byte sub = level <= 0 ? (byte)0x85 : (byte)0x05;
            byte secCount = level <= 0 ? (byte)0 : (byte)Math.Max(1, Math.Min(254, level));
            bool ok = SendSetFeatures(disk, sub, secCount);
            message = ok
                ? (level <= 0 ? "APM disabled on drive." : string.Format("APM set to level {0} (0x{0:X2}).", secCount))
                : "Drive or controller did not accept APM SET FEATURES command.";
            return ok;
        }

        public static bool SetAamLevel(DiskInfo disk, int level, out string message)
        {
            // level 0 => disable AAM (subcommand 0xC2); 128..254 => enable AAM (subcommand 0x42)
            byte sub = level <= 0 ? (byte)0xC2 : (byte)0x42;
            byte secCount = level <= 0 ? (byte)0 : (byte)Math.Max(128, Math.Min(254, level));
            bool ok = SendSetFeatures(disk, sub, secCount);
            message = ok
                ? (level <= 0 ? "AAM disabled on drive." : string.Format("AAM set to level {0} (0x{0:X2}).", secCount))
                : "Drive or controller did not accept AAM SET FEATURES command.";
            return ok;
        }

        private static bool SendSetFeatures(DiskInfo disk, byte featureSubcmd, byte sectorCount)
        {
            if (disk == null || disk.Kind == DriveKind.NvmeSsd) return false;

            using (var handle = DiskScanner.OpenDrive(disk.DevicePath, NativeInterop.GENERIC_READ | NativeInterop.GENERIC_WRITE))
            {
                if (handle == null || handle.IsInvalid) return false;

                int hdrSize = Marshal.SizeOf(typeof(NativeInterop.ATA_PASS_THROUGH_EX));
                byte[] buf = new byte[hdrSize];

                var apt = new NativeInterop.ATA_PASS_THROUGH_EX
                {
                    Length = (ushort)hdrSize,
                    AtaFlags = NativeInterop.ATA_FLAGS_DRDY_REQUIRED,
                    DataTransferLength = 0,
                    TimeOutValue = 5,
                    DataBufferOffset = IntPtr.Zero,
                    PreviousTaskFile = new byte[8],
                    CurrentTaskFile = new byte[8]
                };

                apt.CurrentTaskFile[0] = featureSubcmd;
                apt.CurrentTaskFile[1] = sectorCount;
                apt.CurrentTaskFile[5] = 0xA0;
                apt.CurrentTaskFile[6] = NativeInterop.SET_FEATURES_CMD;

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
        }
    }
}

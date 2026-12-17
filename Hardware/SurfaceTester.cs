using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using DiskPulse.Core;
using DiskPulse.Models;
using Microsoft.Win32.SafeHandles;

namespace DiskPulse.Hardware
{
    internal class SurfaceScanProgress
    {
        public int BlockIndex;
        public int TotalBlocks;
        public long OffsetBytes;
        public SurfaceBlockState State;
        public double LatencyMs;
        public double SpeedMBs;
        public int GoodCount;
        public int SlowCount;
        public int BadCount;
        public int RepairedCount;
        public TimeSpan Elapsed;
        public TimeSpan EstimatedRemaining;
        public bool Finished;
        public bool IsWriteMode;
        public string StatusMessage;
    }

    internal class SurfaceTester
    {
        private volatile bool _stopRequested;
        private volatile bool _paused;
        private Thread _worker;

        public bool IsRunning { get { return _worker != null && _worker.IsAlive; } }
        public bool IsPaused { get { return _paused; } }

        public void TogglePause() { _paused = !_paused; }
        public void Stop() { _stopRequested = true; _paused = false; }

        public static bool IsSystemOrBootDisk(DiskInfo disk)
        {
            if (disk == null || disk.Volumes == null) return false;
            string sysRoot = "";
            try
            {
                string winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
                if (!string.IsNullOrEmpty(winDir))
                    sysRoot = Path.GetPathRoot(winDir).TrimEnd('\\').ToUpperInvariant();
            }
            catch { }

            if (string.IsNullOrEmpty(sysRoot)) sysRoot = "C:";

            foreach (var v in disk.Volumes)
            {
                if (v != null && !string.IsNullOrEmpty(v.DriveLetter))
                {
                    string dl = v.DriveLetter.Trim().TrimEnd('\\').ToUpperInvariant();
                    if (dl == sysRoot) return true;
                }
            }
            return false;
        }

        public void StartSurfaceReadScan(DiskInfo disk, bool fullScan, Action<SurfaceScanProgress> onProgress)
        {
            StartSurfaceTest(disk, fullScan ? SurfaceTestMode.DeepRead : SurfaceTestMode.QuickRead, onProgress);
        }

        public void StartSurfaceTest(DiskInfo disk, SurfaceTestMode mode, Action<SurfaceScanProgress> onProgress)
        {
            if (IsRunning || disk == null || disk.SizeBytes == 0) return;
            _stopRequested = false;
            _paused = false;

            _worker = new Thread(delegate()
            {
                if (mode == SurfaceTestMode.QuickRead || mode == SurfaceTestMode.DeepRead)
                    RunSurfaceScan(disk, mode == SurfaceTestMode.DeepRead, onProgress);
                else if (mode == SurfaceTestMode.RepairWeakSectors)
                    RunWriteSurfaceOperation(disk, false, onProgress);
                else if (mode == SurfaceTestMode.ReinitialiseSurface)
                    RunWriteSurfaceOperation(disk, true, onProgress);
            });
            _worker.IsBackground = true;
            _worker.Start();
        }

        private static IntPtr AllocAlignedBuffer(int size, out IntPtr rawAllocation)
        {
            rawAllocation = Marshal.AllocHGlobal(size + 4096);
            long alignedAddr = (rawAllocation.ToInt64() + 4095L) & ~4095L;
            IntPtr aligned = new IntPtr(alignedAddr);
            ZeroMemoryBlock(aligned, size);
            return aligned;
        }

        private static void ZeroMemoryBlock(IntPtr ptr, int length)
        {
            byte[] zeros = new byte[Math.Min(length, 65536)];
            int offset = 0;
            while (offset < length)
            {
                int count = Math.Min(zeros.Length, length - offset);
                Marshal.Copy(zeros, 0, new IntPtr(ptr.ToInt64() + offset), count);
                offset += count;
            }
        }

        private static long QueryExactDiskLength(SafeFileHandle handle, ulong fallbackBytes)
        {
            try
            {
                byte[] outBuf = new byte[8];
                uint ret;
                if (NativeInterop.DeviceIoControl(handle, NativeInterop.IOCTL_DISK_GET_LENGTH_INFO,
                    null, 0, outBuf, outBuf.Length, out ret, IntPtr.Zero) && ret >= 8)
                {
                    long len = BitConverter.ToInt64(outBuf, 0);
                    if (len > 0) return len;
                }
            }
            catch { }
            return (long)fallbackBytes;
        }

        private static List<string> EnumerateVolumePathsForDisk(DiskInfo disk)
        {
            var result = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // 1. Enumerate ALL Windows volumes (including hidden/unlettered EFI & Recovery partitions)
            //    via FindFirstVolume + IOCTL_VOLUME_GET_VOLUME_DISK_EXTENTS
            try
            {
                var sb = new StringBuilder(260);
                IntPtr findHandle = NativeInterop.FindFirstVolume(sb, (uint)sb.Capacity);
                if (findHandle != IntPtr.Zero && findHandle != new IntPtr(-1))
                {
                    try
                    {
                        do
                        {
                            string volGuid = sb.ToString().TrimEnd('\\');
                            if (string.IsNullOrEmpty(volGuid)) continue;

                            using (var probe = NativeInterop.CreateFile(
                                volGuid,
                                0, // query attributes only — never fails due to open files
                                NativeInterop.FILE_SHARE_READ | NativeInterop.FILE_SHARE_WRITE,
                                IntPtr.Zero,
                                NativeInterop.OPEN_EXISTING,
                                0,
                                IntPtr.Zero))
                            {
                                if (probe == null || probe.IsInvalid) continue;

                                byte[] extBuf = new byte[512];
                                uint ret;
                                if (NativeInterop.DeviceIoControl(probe, NativeInterop.IOCTL_VOLUME_GET_VOLUME_DISK_EXTENTS,
                                    null, 0, extBuf, extBuf.Length, out ret, IntPtr.Zero) && ret >= 16)
                                {
                                    uint numExtents = BitConverter.ToUInt32(extBuf, 0);
                                    for (uint i = 0; i < numExtents && (8 + i * 24 + 4) <= ret; i++)
                                    {
                                        int diskNo = (int)BitConverter.ToUInt32(extBuf, (int)(8 + i * 24));
                                        if (diskNo == disk.DiskNumber)
                                        {
                                            if (seen.Add(volGuid)) result.Add(volGuid);
                                            break;
                                        }
                                    }
                                }
                            }
                        }
                        while (NativeInterop.FindNextVolume(findHandle, sb, (uint)sb.Capacity));
                    }
                    finally
                    {
                        NativeInterop.FindVolumeClose(findHandle);
                    }
                }
            }
            catch { }

            // 2. Fallback: if volume GUID enumeration found nothing, use known drive letters
            if (result.Count == 0 && disk != null && disk.Volumes != null)
            {
                foreach (var v in disk.Volumes)
                {
                    if (v == null || string.IsNullOrEmpty(v.DriveLetter)) continue;
                    string p = "\\\\.\\" + v.DriveLetter.Trim().TrimEnd('\\');
                    if (seen.Add(p)) result.Add(p);
                }
            }

            return result;
        }

        private static bool LockAndDismountVolumes(DiskInfo disk, List<SafeFileHandle> lockedHandles, out string error)
        {
            error = null;
            if (disk == null) return true;

            var volumePaths = EnumerateVolumePathsForDisk(disk);
            if (volumePaths.Count == 0) return true;

            foreach (var volPath in volumePaths)
            {
                SafeFileHandle vh = NativeInterop.CreateFile(
                    volPath,
                    NativeInterop.GENERIC_READ | NativeInterop.GENERIC_WRITE,
                    NativeInterop.FILE_SHARE_READ | NativeInterop.FILE_SHARE_WRITE,
                    IntPtr.Zero,
                    NativeInterop.OPEN_EXISTING,
                    0,
                    IntPtr.Zero);

                if (vh == null || vh.IsInvalid)
                {
                    int errCode = Marshal.GetLastWin32Error();
                    ReleaseLockedVolumes(lockedHandles, false);
                    error = Loc.IsId
                        ? string.Format("Gagal membuka volume {0} (Win32 error {1}). Jalankan sebagai Administrator.", volPath, errCode)
                        : string.Format("Failed to open volume {0} (Win32 error {1}). Run as Administrator.", volPath, errCode);
                    return false;
                }

                uint returned;
                bool locked = NativeInterop.DeviceIoControl(
                    vh, NativeInterop.FSCTL_LOCK_VOLUME,
                    IntPtr.Zero, 0, IntPtr.Zero, 0, out returned, IntPtr.Zero);

                if (!locked)
                {
                    int errCode = Marshal.GetLastWin32Error();
                    vh.Dispose();
                    ReleaseLockedVolumes(lockedHandles, false);
                    error = Loc.IsId
                        ? string.Format("Volume pada disk ini sedang digunakan aplikasi lain (error {0}). Tutup Explorer/file yang terbuka lalu coba lagi.", errCode)
                        : string.Format("A volume on this disk is currently in use (error {0}). Close Explorer windows or apps using this drive and retry.", errCode);
                    return false;
                }

                bool dismounted = NativeInterop.DeviceIoControl(
                    vh, NativeInterop.FSCTL_DISMOUNT_VOLUME,
                    IntPtr.Zero, 0, IntPtr.Zero, 0, out returned, IntPtr.Zero);

                if (!dismounted)
                {
                    int errCode = Marshal.GetLastWin32Error();
                    NativeInterop.DeviceIoControl(vh, NativeInterop.FSCTL_UNLOCK_VOLUME, IntPtr.Zero, 0, IntPtr.Zero, 0, out returned, IntPtr.Zero);
                    vh.Dispose();
                    ReleaseLockedVolumes(lockedHandles, false);
                    error = Loc.IsId
                        ? string.Format("Gagal melepas (dismount) volume (error {0}).", errCode)
                        : string.Format("Failed to dismount volume (error {0}).", errCode);
                    return false;
                }

                lockedHandles.Add(vh);
            }
            return true;
        }

        private static void ReleaseLockedVolumes(List<SafeFileHandle> lockedHandles, bool unlockBeforeClose)
        {
            if (lockedHandles == null) return;
            foreach (var vh in lockedHandles)
            {
                if (vh == null || vh.IsInvalid) continue;
                try
                {
                    if (unlockBeforeClose)
                    {
                        uint returned;
                        NativeInterop.DeviceIoControl(vh, NativeInterop.FSCTL_UNLOCK_VOLUME, IntPtr.Zero, 0, IntPtr.Zero, 0, out returned, IntPtr.Zero);
                    }
                    vh.Dispose();
                }
                catch { }
            }
            lockedHandles.Clear();
        }

        private void RunSurfaceScan(DiskInfo disk, bool fullScan, Action<SurfaceScanProgress> onProgress)
        {
            int totalBlocks = fullScan ? 1000 : 400;
            const int chunkSize = 1024 * 1024; // 1 MB sector-aligned read chunk
            IntPtr rawBuf;
            IntPtr buffer = AllocAlignedBuffer(chunkSize, out rawBuf);
            int good = 0, slow = 0, bad = 0;
            var swTotal = Stopwatch.StartNew();
            ulong totalBytesRead = 0;

            try
            {
                using (var handle = DiskScanner.OpenDrive(disk.DevicePath, NativeInterop.GENERIC_READ, NativeInterop.FILE_FLAG_NO_BUFFERING))
                {
                    if (handle == null || handle.IsInvalid)
                    {
                        if (onProgress != null)
                        {
                            onProgress(new SurfaceScanProgress
                            {
                                TotalBlocks = totalBlocks,
                                Finished = true,
                                StatusMessage = Loc.IsId
                                    ? "Gagal membuka disk fisik untuk baca mentah. Jalankan sebagai Administrator."
                                    : "Unable to open physical drive for raw read. Run as Administrator."
                            });
                        }
                        return;
                    }

                    long diskBytes = (long)disk.SizeBytes;
                    long blockSpan = Math.Max(chunkSize, (diskBytes / totalBlocks) & ~4095L);

                    for (int i = 0; i < totalBlocks; i++)
                    {
                        if (_stopRequested) break;
                        while (_paused && !_stopRequested) Thread.Sleep(80);
                        if (_stopRequested) break;

                        long offset = (long)i * blockSpan;
                        if (offset + chunkSize > diskBytes)
                            offset = Math.Max(0, (diskBytes - chunkSize) & ~4095L);

                        int readsPerBlock = fullScan ? (int)Math.Max(1, Math.Min(16, blockSpan / chunkSize)) : 1;
                        long stride = readsPerBlock > 1 ? Math.Max(chunkSize, (blockSpan / readsPerBlock) & ~4095L) : chunkSize;

                        bool blockErr = false;
                        double worstMs = 0;

                        for (int r = 0; r < readsPerBlock; r++)
                        {
                            if (_stopRequested) break;
                            long pos = offset + (long)r * stride;
                            if (pos + chunkSize > diskBytes) break;

                            long newPos;
                            if (!NativeInterop.SetFilePointerEx(handle, pos, out newPos, 0))
                            {
                                blockErr = true;
                                break;
                            }

                            var swRead = Stopwatch.StartNew();
                            uint bytesRead;
                            bool ok = NativeInterop.ReadFile(handle, buffer, (uint)chunkSize, out bytesRead, IntPtr.Zero);
                            swRead.Stop();

                            if (!ok || bytesRead == 0)
                            {
                                blockErr = true;
                                break;
                            }
                            totalBytesRead += bytesRead;
                            if (swRead.Elapsed.TotalMilliseconds > worstMs)
                                worstMs = swRead.Elapsed.TotalMilliseconds;
                        }

                        SurfaceBlockState state;
                        if (blockErr) { state = SurfaceBlockState.BadError; bad++; }
                        else if (worstMs > 180.0) { state = SurfaceBlockState.SlowWeak; slow++; }
                        else if (worstMs > 45.0) { state = SurfaceBlockState.GoodNormal; good++; }
                        else { state = SurfaceBlockState.GoodFast; good++; }

                        double sec = Math.Max(0.001, swTotal.Elapsed.TotalSeconds);
                        double speed = (totalBytesRead / (1024.0 * 1024.0)) / sec;
                        double pctDone = (double)(i + 1) / totalBlocks;
                        TimeSpan eta = pctDone > 0.01
                            ? TimeSpan.FromSeconds(sec * (1.0 - pctDone) / pctDone)
                            : TimeSpan.Zero;

                        if (onProgress != null)
                        {
                            onProgress(new SurfaceScanProgress
                            {
                                BlockIndex = i,
                                TotalBlocks = totalBlocks,
                                OffsetBytes = offset,
                                State = state,
                                LatencyMs = worstMs,
                                SpeedMBs = speed,
                                GoodCount = good,
                                SlowCount = slow,
                                BadCount = bad,
                                Elapsed = swTotal.Elapsed,
                                EstimatedRemaining = eta,
                                Finished = false,
                                IsWriteMode = false,
                                StatusMessage = string.Format("Scanning block {0}/{1} · {2:0.0} MB/s · {3:0.1} ms", i + 1, totalBlocks, speed, worstMs)
                            });
                        }
                    }
                }
            }
            finally
            {
                Marshal.FreeHGlobal(rawBuf);
                swTotal.Stop();
                if (onProgress != null)
                {
                    string msg = _stopRequested
                        ? string.Format("Scan stopped · Good: {0}, Slow: {1}, Bad: {2}", good, slow, bad)
                        : string.Format("Surface read test complete ({0:0.0}s) · Good: {1}, Slow: {2}, Bad: {3}",
                            swTotal.Elapsed.TotalSeconds, good, slow, bad);
                    onProgress(new SurfaceScanProgress
                    {
                        BlockIndex = totalBlocks - 1,
                        TotalBlocks = totalBlocks,
                        GoodCount = good,
                        SlowCount = slow,
                        BadCount = bad,
                        Elapsed = swTotal.Elapsed,
                        Finished = true,
                        IsWriteMode = false,
                        StatusMessage = msg
                    });
                }
            }
        }

        // ==================== FULL-SURFACE REINITIALISE (ZERO-FILL + VERIFY) & WEAK SECTOR REPAIR ====================
        private void RunWriteSurfaceOperation(DiskInfo disk, bool destructiveZeroFill, Action<SurfaceScanProgress> onProgress)
        {
            const int totalBlocks = 1000;
            const int chunkSize = 1024 * 1024; // 1 MB aligned chunk
            const int sectorStep = 4096;       // 4 KB fallback granularity for stubborn weak/pending sectors

            if (IsSystemOrBootDisk(disk))
            {
                if (onProgress != null)
                {
                    onProgress(new SurfaceScanProgress
                    {
                        TotalBlocks = totalBlocks,
                        Finished = true,
                        IsWriteMode = true,
                        StatusMessage = Loc.IsId
                            ? "DIBLOKIR: Tidak dapat melakukan Reinitialise/Repair pada disk sistem Windows (OS)."
                            : "BLOCKED: Cannot run Reinitialise/Repair on the active Windows OS system drive."
                    });
                }
                return;
            }

            var lockedHandles = new List<SafeFileHandle>();
            string lockErr;
            if (!LockAndDismountVolumes(disk, lockedHandles, out lockErr))
            {
                if (onProgress != null)
                {
                    onProgress(new SurfaceScanProgress
                    {
                        TotalBlocks = totalBlocks,
                        Finished = true,
                        IsWriteMode = true,
                        StatusMessage = lockErr
                    });
                }
                return;
            }

            IntPtr rawZero, rawIo;
            IntPtr zeroBuf = AllocAlignedBuffer(chunkSize, out rawZero);
            IntPtr ioBuf = AllocAlignedBuffer(chunkSize, out rawIo);

            int good = 0, slow = 0, bad = 0, repaired = 0;
            ulong totalBytesProcessed = 0;
            var swTotal = Stopwatch.StartNew();
            bool openedOk = false;

            try
            {
                uint flags = NativeInterop.FILE_FLAG_NO_BUFFERING | NativeInterop.FILE_FLAG_WRITE_THROUGH;
                using (var handle = DiskScanner.OpenDrive(disk.DevicePath, NativeInterop.GENERIC_READ | NativeInterop.GENERIC_WRITE, flags))
                {
                    if (handle == null || handle.IsInvalid)
                    {
                        int errCode = Marshal.GetLastWin32Error();
                        if (onProgress != null)
                        {
                            onProgress(new SurfaceScanProgress
                            {
                                TotalBlocks = totalBlocks,
                                Finished = true,
                                IsWriteMode = true,
                                StatusMessage = Loc.IsId
                                    ? string.Format("Gagal membuka akses tulis mentah ke {0} (error {1}).", disk.DevicePath, errCode)
                                    : string.Format("Unable to open raw write handle to {0} (Win32 error {1}).", disk.DevicePath, errCode)
                            });
                        }
                        return;
                    }

                    openedOk = true;
                    long exactLen = QueryExactDiskLength(handle, disk.SizeBytes);
                    long diskBytes = exactLen & ~4095L;
                    if (diskBytes <= 0) return;

                    long bytesPerBlock = Math.Max(sectorStep, (diskBytes / totalBlocks) & ~4095L);
                    long lastUiTick = 0;

                    for (int blk = 0; blk < totalBlocks; blk++)
                    {
                        if (_stopRequested) break;
                        while (_paused && !_stopRequested) Thread.Sleep(80);
                        if (_stopRequested) break;

                        long blkStart = (long)blk * bytesPerBlock;
                        long blkEnd = (blk == totalBlocks - 1) ? diskBytes : Math.Min(diskBytes, blkStart + bytesPerBlock);
                        if (blkStart >= diskBytes) break;

                        bool blkHadError = false;
                        bool blkRepaired = false;
                        double worstMs = 0;

                        for (long pos = blkStart; pos < blkEnd; )
                        {
                            if (_stopRequested) break;
                            while (_paused && !_stopRequested) Thread.Sleep(80);
                            if (_stopRequested) break;

                            long remain = blkEnd - pos;
                            int ioLen = (int)Math.Min(chunkSize, remain);
                            ioLen = ioLen & ~4095;
                            if (ioLen < sectorStep) break;

                            if (destructiveZeroFill)
                            {
                                // PASS 1: Write zeros to force firmware remap of weak/pending sectors
                                long newPos;
                                uint written = 0;
                                bool wOk = NativeInterop.SetFilePointerEx(handle, pos, out newPos, 0)
                                    && NativeInterop.WriteFile(handle, zeroBuf, (uint)ioLen, out written, IntPtr.Zero)
                                    && written == (uint)ioLen;

                                if (!wOk)
                                {
                                    // Fallback to 4 KB sector-by-sector rewrite inside this chunk
                                    bool anySectorFailed, anySectorRecovered;
                                    FallbackZeroAndVerify4K(handle, pos, ioLen, zeroBuf, ioBuf, out anySectorFailed, out anySectorRecovered, ref worstMs);
                                    if (anySectorFailed) blkHadError = true;
                                    else if (anySectorRecovered) blkRepaired = true;
                                }
                                else
                                {
                                    // PASS 2: Verify read back immediately after zero-fill
                                    var swVer = Stopwatch.StartNew();
                                    uint got = 0;
                                    bool rOk = NativeInterop.SetFilePointerEx(handle, pos, out newPos, 0)
                                        && NativeInterop.ReadFile(handle, ioBuf, (uint)ioLen, out got, IntPtr.Zero)
                                        && got == (uint)ioLen;
                                    swVer.Stop();

                                    if (swVer.Elapsed.TotalMilliseconds > worstMs)
                                        worstMs = swVer.Elapsed.TotalMilliseconds;

                                    if (!rOk)
                                    {
                                        // Retry 4 KB sector-level zero + verify to force stubborn remap
                                        bool anySectorFailed, anySectorRecovered;
                                        FallbackZeroAndVerify4K(handle, pos, ioLen, zeroBuf, ioBuf, out anySectorFailed, out anySectorRecovered, ref worstMs);
                                        if (anySectorFailed) blkHadError = true;
                                        else if (anySectorRecovered) blkRepaired = true;
                                    }
                                }
                            }
                            else
                            {
                                // NON-DESTRUCTIVE REPAIR MODE: Read -> only rewrite if weak (>180ms) or read error
                                long newPos;
                                var swRead = Stopwatch.StartNew();
                                uint got = 0;
                                bool rOk = NativeInterop.SetFilePointerEx(handle, pos, out newPos, 0)
                                    && NativeInterop.ReadFile(handle, ioBuf, (uint)ioLen, out got, IntPtr.Zero)
                                    && got == (uint)ioLen;
                                swRead.Stop();

                                double readMs = swRead.Elapsed.TotalMilliseconds;
                                if (readMs > worstMs) worstMs = readMs;

                                if (!rOk || readMs > 180.0)
                                {
                                    bool anySectorFailed, anySectorRecovered;
                                    RepairChunk4K(handle, pos, ioLen, zeroBuf, ioBuf, out anySectorFailed, out anySectorRecovered, ref worstMs);
                                    if (anySectorFailed) blkHadError = true;
                                    else if (anySectorRecovered) blkRepaired = true;
                                }
                            }

                            totalBytesProcessed += (ulong)ioLen;
                            pos += ioLen;

                            // Throttled mid-block status heartbeat for huge HDDs (e.g. 1-4 TB) so UI stays alive
                            long nowMs = swTotal.ElapsedMilliseconds;
                            if (onProgress != null && (nowMs - lastUiTick) >= 350)
                            {
                                lastUiTick = nowMs;
                                double secNow = Math.Max(0.001, swTotal.Elapsed.TotalSeconds);
                                double speedNow = (totalBytesProcessed / (1024.0 * 1024.0)) / secNow;
                                double doneRatio = Math.Max(0.0001, (double)totalBytesProcessed / diskBytes);
                                TimeSpan etaNow = TimeSpan.FromSeconds(secNow * (1.0 - doneRatio) / doneRatio);
                                string modeTag = destructiveZeroFill ? "Reinitialise" : "Repair";

                                onProgress(new SurfaceScanProgress
                                {
                                    BlockIndex = blk,
                                    TotalBlocks = totalBlocks,
                                    OffsetBytes = pos,
                                    State = SurfaceBlockState.Pending,
                                    LatencyMs = worstMs,
                                    SpeedMBs = speedNow,
                                    GoodCount = good,
                                    SlowCount = slow,
                                    BadCount = bad,
                                    RepairedCount = repaired,
                                    Elapsed = swTotal.Elapsed,
                                    EstimatedRemaining = etaNow,
                                    Finished = false,
                                    IsWriteMode = true,
                                    StatusMessage = string.Format("{0} {1:0.1}% ({2:0.1}/{3:0.1} GB) · {4:0.0} MB/s · Remapped: {5} · ETA {6}",
                                        modeTag, doneRatio * 100.0,
                                        totalBytesProcessed / 1073741824.0, diskBytes / 1073741824.0,
                                        speedNow, repaired, FormatEta(etaNow))
                                });
                            }
                        }

                        if (_stopRequested) break;

                        SurfaceBlockState state;
                        if (blkHadError) { state = SurfaceBlockState.BadError; bad++; }
                        else if (blkRepaired) { state = SurfaceBlockState.Repaired; repaired++; }
                        else if (worstMs > 180.0) { state = SurfaceBlockState.SlowWeak; slow++; }
                        else if (worstMs > 45.0) { state = SurfaceBlockState.GoodNormal; good++; }
                        else { state = SurfaceBlockState.GoodFast; good++; }

                        double sec = Math.Max(0.001, swTotal.Elapsed.TotalSeconds);
                        double speed = (totalBytesProcessed / (1024.0 * 1024.0)) / sec;
                        double pctDone = Math.Max(0.0001, (double)totalBytesProcessed / diskBytes);
                        TimeSpan eta = TimeSpan.FromSeconds(sec * (1.0 - pctDone) / pctDone);
                        string tag = destructiveZeroFill ? "Reinitialise" : "Repair";

                        if (onProgress != null)
                        {
                            lastUiTick = swTotal.ElapsedMilliseconds;
                            onProgress(new SurfaceScanProgress
                            {
                                BlockIndex = blk,
                                TotalBlocks = totalBlocks,
                                OffsetBytes = blkStart,
                                State = state,
                                LatencyMs = worstMs,
                                SpeedMBs = speed,
                                GoodCount = good,
                                SlowCount = slow,
                                BadCount = bad,
                                RepairedCount = repaired,
                                Elapsed = swTotal.Elapsed,
                                EstimatedRemaining = eta,
                                Finished = false,
                                IsWriteMode = true,
                                StatusMessage = string.Format("{0} block {1}/{2} ({3:0.1}%) · {4:0.0} MB/s · Remapped: {5} · Bad: {6} · ETA {7}",
                                    tag, blk + 1, totalBlocks, pctDone * 100.0, speed, repaired, bad, FormatEta(eta))
                            });
                        }
                    }

                    NativeInterop.FlushFileBuffers(handle);
                    uint ret;
                    NativeInterop.DeviceIoControl(handle, NativeInterop.IOCTL_DISK_UPDATE_PROPERTIES, IntPtr.Zero, 0, IntPtr.Zero, 0, out ret, IntPtr.Zero);
                }
            }
            catch (Exception ex)
            {
                if (onProgress != null)
                {
                    onProgress(new SurfaceScanProgress
                    {
                        TotalBlocks = totalBlocks,
                        GoodCount = good,
                        SlowCount = slow,
                        BadCount = bad,
                        RepairedCount = repaired,
                        Elapsed = swTotal.Elapsed,
                        Finished = true,
                        IsWriteMode = true,
                        StatusMessage = "Write operation error: " + ex.Message
                    });
                }
                openedOk = false;
            }
            finally
            {
                Marshal.FreeHGlobal(rawZero);
                Marshal.FreeHGlobal(rawIo);
                // In repair mode unlock volumes so Windows re-mounts cleanly; in destructive zero-fill partition table is wiped so just close handles
                ReleaseLockedVolumes(lockedHandles, !destructiveZeroFill);
                swTotal.Stop();

                if (openedOk && onProgress != null)
                {
                    string opName = destructiveZeroFill ? "Reinitialise Surface" : "Weak Sector Repair";
                    string msg = _stopRequested
                        ? string.Format("{0} stopped · Good: {1}, Remapped: {2}, Slow: {3}, Bad: {4}", opName, good, repaired, slow, bad)
                        : string.Format("{0} complete ({1}) · Good: {2}, Remapped: {3}, Slow: {4}, Bad: {5}",
                            opName, FormatEta(swTotal.Elapsed), good, repaired, slow, bad);

                    onProgress(new SurfaceScanProgress
                    {
                        BlockIndex = totalBlocks - 1,
                        TotalBlocks = totalBlocks,
                        GoodCount = good,
                        SlowCount = slow,
                        BadCount = bad,
                        RepairedCount = repaired,
                        Elapsed = swTotal.Elapsed,
                        Finished = true,
                        IsWriteMode = true,
                        StatusMessage = msg
                    });
                }
            }
        }

        private void FallbackZeroAndVerify4K(
            SafeFileHandle handle, long chunkPos, int chunkLen, IntPtr zeroBuf, IntPtr ioBuf,
            out bool anyFailed, out bool anyRecovered, ref double worstMs)
        {
            const int step = 4096;
            anyFailed = false;
            anyRecovered = false;

            for (int off = 0; off < chunkLen; off += step)
            {
                if (_stopRequested) break;
                long p = chunkPos + off;
                long newPos;
                uint written = 0, got = 0;

                // Try writing zeros up to 2 times to trigger HDD firmware reallocation
                bool wOk = false;
                for (int attempt = 0; attempt < 2; attempt++)
                {
                    wOk = NativeInterop.SetFilePointerEx(handle, p, out newPos, 0)
                        && NativeInterop.WriteFile(handle, zeroBuf, (uint)step, out written, IntPtr.Zero)
                        && written == (uint)step;
                    if (wOk) break;
                }

                if (!wOk)
                {
                    anyFailed = true;
                    continue;
                }

                var sw = Stopwatch.StartNew();
                bool rOk = NativeInterop.SetFilePointerEx(handle, p, out newPos, 0)
                    && NativeInterop.ReadFile(handle, ioBuf, (uint)step, out got, IntPtr.Zero)
                    && got == (uint)step;
                sw.Stop();
                if (sw.Elapsed.TotalMilliseconds > worstMs) worstMs = sw.Elapsed.TotalMilliseconds;

                if (rOk) anyRecovered = true;
                else anyFailed = true;
            }
        }

        private void RepairChunk4K(
            SafeFileHandle handle, long chunkPos, int chunkLen, IntPtr zeroBuf, IntPtr ioBuf,
            out bool anyFailed, out bool anyRecovered, ref double worstMs)
        {
            const int step = 4096;
            anyFailed = false;
            anyRecovered = false;

            for (int off = 0; off < chunkLen; off += step)
            {
                if (_stopRequested) break;
                long p = chunkPos + off;
                long newPos;
                uint got = 0, written = 0;

                var swRead = Stopwatch.StartNew();
                bool rOk = NativeInterop.SetFilePointerEx(handle, p, out newPos, 0)
                    && NativeInterop.ReadFile(handle, ioBuf, (uint)step, out got, IntPtr.Zero)
                    && got == (uint)step;
                swRead.Stop();
                double ms = swRead.Elapsed.TotalMilliseconds;
                if (ms > worstMs) worstMs = ms;

                if (rOk && ms <= 180.0) continue; // Healthy 4 KB sector — leave untouched

                // Either slow (>180 ms weak sector) or unreadable:
                // If readable, rewrite the exact same data back to refresh/remap;
                // If unreadable after retry, write zeros to force firmware remap of the dead pending sector.
                IntPtr writeSrc = ioBuf;
                if (!rOk)
                {
                    bool retryOk = NativeInterop.SetFilePointerEx(handle, p, out newPos, 0)
                        && NativeInterop.ReadFile(handle, ioBuf, (uint)step, out got, IntPtr.Zero)
                        && got == (uint)step;
                    if (!retryOk) writeSrc = zeroBuf;
                }

                bool wOk = NativeInterop.SetFilePointerEx(handle, p, out newPos, 0)
                    && NativeInterop.WriteFile(handle, writeSrc, (uint)step, out written, IntPtr.Zero)
                    && written == (uint)step;

                if (!wOk)
                {
                    anyFailed = true;
                    continue;
                }

                // Verify sector reads cleanly after rewrite
                var swVer = Stopwatch.StartNew();
                bool verOk = NativeInterop.SetFilePointerEx(handle, p, out newPos, 0)
                    && NativeInterop.ReadFile(handle, ioBuf, (uint)step, out got, IntPtr.Zero)
                    && got == (uint)step;
                swVer.Stop();
                if (swVer.Elapsed.TotalMilliseconds > worstMs) worstMs = swVer.Elapsed.TotalMilliseconds;

                if (verOk) anyRecovered = true;
                else anyFailed = true;
            }
        }

        private static string FormatEta(TimeSpan ts)
        {
            if (ts.TotalHours >= 1.0)
                return string.Format("{0}h {1:00}m", (int)ts.TotalHours, ts.Minutes);
            if (ts.TotalMinutes >= 1.0)
                return string.Format("{0}m {1:00}s", ts.Minutes, ts.Seconds);
            return string.Format("{0:0}s", Math.Max(0, ts.TotalSeconds));
        }

        public static SeekBenchmarkResult RunQuickSeekAndSpeedBenchmark(DiskInfo disk)
        {
            var res = new SeekBenchmarkResult();
            if (disk == null || disk.SizeBytes < 64UL * 1024 * 1024)
            {
                res.ErrorMessage = "Drive too small or unavailable.";
                return res;
            }

            const int seqChunk = 1024 * 1024;
            const int seqReads = 64; // 64 MB sequential read
            const int randChunk = 4096;
            const int randSamples = 120;

            IntPtr rawBuf;
            IntPtr buf = AllocAlignedBuffer(seqChunk, out rawBuf);
            try
            {
                using (var handle = DiskScanner.OpenDrive(disk.DevicePath, NativeInterop.GENERIC_READ, NativeInterop.FILE_FLAG_NO_BUFFERING))
                {
                    if (handle == null || handle.IsInvalid)
                    {
                        res.ErrorMessage = "Requires Administrator privileges to benchmark raw disk.";
                        return res;
                    }

                    // 1. Sequential read test (starting at 10% offset to avoid boot cache)
                    long seqStart = ((long)(disk.SizeBytes / 10)) & ~4095L;
                    long newPos;
                    NativeInterop.SetFilePointerEx(handle, seqStart, out newPos, 0);

                    var swSeq = Stopwatch.StartNew();
                    ulong seqBytes = 0;
                    for (int i = 0; i < seqReads; i++)
                    {
                        uint got;
                        if (NativeInterop.ReadFile(handle, buf, (uint)seqChunk, out got, IntPtr.Zero))
                            seqBytes += got;
                        else break;
                    }
                    swSeq.Stop();
                    res.SequentialReadMBs = (seqBytes / (1024.0 * 1024.0)) / Math.Max(0.001, swSeq.Elapsed.TotalSeconds);

                    // 2. Random 4 KB seek latency test across full LBA range
                    var rng = new Random(42);
                    long maxAligned = Math.Max(4096L, ((long)disk.SizeBytes - randChunk) & ~4095L);
                    double sumMs = 0, minMs = double.MaxValue, maxMs = 0;
                    int okCount = 0;

                    for (int i = 0; i < randSamples; i++)
                    {
                        long pos = ((long)(rng.NextDouble() * maxAligned)) & ~4095L;
                        NativeInterop.SetFilePointerEx(handle, pos, out newPos, 0);
                        var sw = Stopwatch.StartNew();
                        uint got;
                        bool ok = NativeInterop.ReadFile(handle, buf, (uint)randChunk, out got, IntPtr.Zero);
                        sw.Stop();
                        if (ok && got > 0)
                        {
                            double ms = sw.Elapsed.TotalMilliseconds;
                            sumMs += ms;
                            if (ms < minMs) minMs = ms;
                            if (ms > maxMs) maxMs = ms;
                            okCount++;
                        }
                    }

                    res.SeekSamples = okCount;
                    if (okCount > 0)
                    {
                        res.AverageSeekMs = sumMs / okCount;
                        res.MinSeekMs = minMs;
                        res.MaxSeekMs = maxMs;
                    }
                }
            }
            catch (Exception ex) { res.ErrorMessage = ex.Message; }
            finally { Marshal.FreeHGlobal(rawBuf); }
            return res;
        }
    }
}

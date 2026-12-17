using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using DiskPulse.Models;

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
        public TimeSpan Elapsed;
        public TimeSpan EstimatedRemaining;
        public bool Finished;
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

        public void StartSurfaceReadScan(DiskInfo disk, bool fullScan, Action<SurfaceScanProgress> onProgress)
        {
            if (IsRunning || disk == null || disk.SizeBytes == 0) return;
            _stopRequested = false;
            _paused = false;

            _worker = new Thread(delegate()
            {
                RunSurfaceScan(disk, fullScan, onProgress);
            });
            _worker.IsBackground = true;
            _worker.Start();
        }

        private void RunSurfaceScan(DiskInfo disk, bool fullScan, Action<SurfaceScanProgress> onProgress)
        {
            int totalBlocks = fullScan ? 1000 : 400;
            const int chunkSize = 1024 * 1024; // 1 MB sector-aligned read chunk
            IntPtr buffer = Marshal.AllocHGlobal(chunkSize);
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
                                StatusMessage = "Unable to open physical drive for raw read. Run as Administrator."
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
                        var swBlock = Stopwatch.StartNew();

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

                        swBlock.Stop();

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
                                StatusMessage = string.Format("Scanning block {0}/{1} · {2:0.0} MB/s · {3:0.1} ms", i + 1, totalBlocks, speed, worstMs)
                            });
                        }
                    }
                }
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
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
                        StatusMessage = msg
                    });
                }
            }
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

            IntPtr buf = Marshal.AllocHGlobal(seqChunk);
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
            finally { Marshal.FreeHGlobal(buf); }
            return res;
        }
    }
}

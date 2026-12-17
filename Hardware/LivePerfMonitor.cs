using System;
using System.Diagnostics;
using DiskPulse.Models;

namespace DiskPulse.Hardware
{
    internal class LivePerfMonitor : IDisposable
    {
        private PerformanceCounter _readBytes;
        private PerformanceCounter _writeBytes;
        private PerformanceCounter _diskTime;
        private PerformanceCounter _queueLen;
        private int _boundDisk = -1;

        public void BindDisk(int diskNumber)
        {
            if (_boundDisk == diskNumber && _readBytes != null) return;
            DisposeCounters();
            _boundDisk = diskNumber;

            try
            {
                var cat = new PerformanceCounterCategory("PhysicalDisk");
                string[] instances = cat.GetInstanceNames();
                string match = null;
                string prefix = diskNumber.ToString() + " ";

                foreach (string inst in instances)
                {
                    if (inst == diskNumber.ToString() || inst.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    {
                        match = inst;
                        break;
                    }
                }
                if (match == null) match = "_Total";

                _readBytes = new PerformanceCounter("PhysicalDisk", "Disk Read Bytes/sec", match, true);
                _writeBytes = new PerformanceCounter("PhysicalDisk", "Disk Write Bytes/sec", match, true);
                _diskTime = new PerformanceCounter("PhysicalDisk", "% Disk Time", match, true);
                _queueLen = new PerformanceCounter("PhysicalDisk", "Current Disk Queue Length", match, true);

                // Prime counters
                _readBytes.NextValue();
                _writeBytes.NextValue();
                _diskTime.NextValue();
                _queueLen.NextValue();
            }
            catch
            {
                DisposeCounters();
            }
        }

        public LivePerfSample Sample()
        {
            var s = new LivePerfSample { Timestamp = DateTime.Now };
            if (_readBytes == null) return s;
            try
            {
                s.ReadMBs = Math.Max(0, _readBytes.NextValue() / (1024.0 * 1024.0));
                s.WriteMBs = Math.Max(0, _writeBytes.NextValue() / (1024.0 * 1024.0));
                s.ActivePercent = Math.Max(0, Math.Min(100, _diskTime.NextValue()));
                s.QueueLength = Math.Max(0, _queueLen.NextValue());
            }
            catch { }
            return s;
        }

        private void DisposeCounters()
        {
            if (_readBytes != null) { _readBytes.Dispose(); _readBytes = null; }
            if (_writeBytes != null) { _writeBytes.Dispose(); _writeBytes = null; }
            if (_diskTime != null) { _diskTime.Dispose(); _diskTime = null; }
            if (_queueLen != null) { _queueLen.Dispose(); _queueLen = null; }
        }

        public void Dispose()
        {
            DisposeCounters();
        }
    }
}

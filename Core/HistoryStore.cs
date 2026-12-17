using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using DiskPulse.Models;

namespace DiskPulse.Core
{
    internal static class HistoryStore
    {
        public static readonly string HistoryPath = Path.Combine(AppConfig.DataDir, "history.csv");
        private const int MaxLinesTotal = 3000;

        public static Dictionary<string, List<TempSample>> LoadAll()
        {
            var map = new Dictionary<string, List<TempSample>>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (!File.Exists(HistoryPath)) return map;
                string[] lines = File.ReadAllLines(HistoryPath, Encoding.UTF8);
                foreach (string line in lines)
                {
                    if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;
                    string[] p = line.Split(',');
                    if (p.Length < 4) continue;
                    DateTime ts;
                    int temp, health;
                    if (!DateTime.TryParseExact(p[0], "o", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out ts))
                        continue;
                    if (!int.TryParse(p[2], out temp)) continue;
                    if (!int.TryParse(p[3], out health)) health = -1;

                    string key = p[1];
                    List<TempSample> list;
                    if (!map.TryGetValue(key, out list))
                    {
                        list = new List<TempSample>();
                        map[key] = list;
                    }
                    list.Add(new TempSample
                    {
                        Timestamp = ts.ToLocalTime(),
                        TemperatureC = temp,
                        HealthPercent = health
                    });
                }
            }
            catch { }
            return map;
        }

        public static void AppendSnapshot(List<DiskInfo> disks)
        {
            if (disks == null || disks.Count == 0) return;
            try
            {
                Directory.CreateDirectory(AppConfig.DataDir);
                bool writeHeader = !File.Exists(HistoryPath);
                var sb = new StringBuilder();
                if (writeHeader)
                    sb.AppendLine("# TimestampUTC,DiskKey,TemperatureC,HealthPercent");

                string nowUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
                foreach (var d in disks)
                {
                    if (!d.TemperatureC.HasValue) continue;
                    sb.AppendFormat("{0},{1},{2},{3}",
                        nowUtc, d.StableKey, d.TemperatureC.Value, d.HealthPercent);
                    sb.AppendLine();
                }

                if (sb.Length > 0)
                    File.AppendAllText(HistoryPath, sb.ToString(), Encoding.UTF8);

                PruneIfOversized();
            }
            catch { }
        }

        private static void PruneIfOversized()
        {
            try
            {
                var fi = new FileInfo(HistoryPath);
                if (!fi.Exists || fi.Length < 220 * 1024) return;
                string[] lines = File.ReadAllLines(HistoryPath, Encoding.UTF8);
                if (lines.Length <= MaxLinesTotal) return;
                var kept = new List<string>(MaxLinesTotal + 1);
                kept.Add("# TimestampUTC,DiskKey,TemperatureC,HealthPercent");
                int start = Math.Max(1, lines.Length - MaxLinesTotal);
                for (int i = start; i < lines.Length; i++)
                    kept.Add(lines[i]);
                File.WriteAllLines(HistoryPath, kept.ToArray(), Encoding.UTF8);
            }
            catch { }
        }
    }
}

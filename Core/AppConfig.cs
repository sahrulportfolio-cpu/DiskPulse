using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Win32;
using DiskPulse.Models;

namespace DiskPulse.Core
{
    internal class AppConfig
    {
        public static readonly string DataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DiskPulse");

        public static readonly string ConfigPath = Path.Combine(DataDir, "settings.ini");
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "DiskPulse";

        public string Language { get; set; } // "en" or "id"
        public string ThemeMode { get; set; } // "dark" or "light"
        public string UpdateRepo { get; set; } // Optional GitHub "owner/repo" for Check for Updates
        public bool StartWithWindows { get; set; }
        public bool MinimizeToTray { get; set; }
        public int AutoRefreshSeconds { get; set; } // 0 = Off, 10, 30, 60

        public bool TempAlertEnabled { get; set; }
        public int TempAlertThresholdC { get; set; }
        public bool HealthAlertEnabled { get; set; }
        public int HealthAlertThresholdPct { get; set; }
        public bool PlayAlertSound { get; set; }

        public Dictionary<string, SmartOffset> Offsets { get; private set; }

        public AppConfig()
        {
            Language = "en";
            ThemeMode = "dark";
            UpdateRepo = "sahrulportfolio-cpu/DiskPulse";
            StartWithWindows = false;
            MinimizeToTray = false;
            AutoRefreshSeconds = 0;
            TempAlertEnabled = true;
            TempAlertThresholdC = 55;
            HealthAlertEnabled = true;
            HealthAlertThresholdPct = 75;
            PlayAlertSound = false;
            Offsets = new Dictionary<string, SmartOffset>(StringComparer.OrdinalIgnoreCase);
        }

        public SmartOffset GetOffset(string stableKey)
        {
            SmartOffset off;
            if (!string.IsNullOrEmpty(stableKey) && Offsets.TryGetValue(stableKey, out off))
                return off;
            return new SmartOffset();
        }

        public void SetOffset(string stableKey, SmartOffset offset)
        {
            if (string.IsNullOrEmpty(stableKey)) return;
            if (offset == null || !offset.HasAny) Offsets.Remove(stableKey);
            else Offsets[stableKey] = offset;
        }

        public static AppConfig Load()
        {
            var cfg = new AppConfig();
            try
            {
                if (!File.Exists(ConfigPath))
                {
                    cfg.StartWithWindows = IsAutorunRegistered();
                    Loc.Lang = cfg.Language;
                    return cfg;
                }

                foreach (string raw in File.ReadAllLines(ConfigPath, Encoding.UTF8))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim();
                    string val = line.Substring(eq + 1).Trim();

                    if (key == "Language") cfg.Language = (val == "id") ? "id" : "en";
                    else if (key == "Theme") cfg.ThemeMode = string.Equals(val, "light", StringComparison.OrdinalIgnoreCase) ? "light" : "dark";
                    else if (key == "UpdateRepo") cfg.UpdateRepo = val;
                    else if (key == "StartWithWindows") cfg.StartWithWindows = ParseBool(val, false);
                    else if (key == "MinimizeToTray") cfg.MinimizeToTray = ParseBool(val, false);
                    else if (key == "AutoRefreshSeconds") cfg.AutoRefreshSeconds = ParseInt(val, 0);
                    else if (key == "TempAlertEnabled") cfg.TempAlertEnabled = ParseBool(val, true);
                    else if (key == "TempAlertThresholdC") cfg.TempAlertThresholdC = Clamp(ParseInt(val, 55), 35, 90);
                    else if (key == "HealthAlertEnabled") cfg.HealthAlertEnabled = ParseBool(val, true);
                    else if (key == "HealthAlertThresholdPct") cfg.HealthAlertThresholdPct = Clamp(ParseInt(val, 75), 10, 99);
                    else if (key == "PlayAlertSound") cfg.PlayAlertSound = ParseBool(val, false);
                    else if (key.StartsWith("Offset.", StringComparison.OrdinalIgnoreCase))
                    {
                        string diskKey = key.Substring(7);
                        string[] parts = val.Split(',');
                        if (parts.Length == 4)
                        {
                            cfg.Offsets[diskKey] = new SmartOffset
                            {
                                ReallocatedOffset = ParseInt(parts[0], 0),
                                PendingOffset = ParseInt(parts[1], 0),
                                UncorrectableOffset = ParseInt(parts[2], 0),
                                CrcOffset = ParseInt(parts[3], 0)
                            };
                        }
                    }
                }
                cfg.StartWithWindows = IsAutorunRegistered();
            }
            catch { }
            Loc.Lang = cfg.Language;
            return cfg;
        }

        public void Save(string exePathForAutorun)
        {
            Loc.Lang = Language;
            try
            {
                Directory.CreateDirectory(DataDir);
                var sb = new StringBuilder();
                sb.AppendLine("# DiskPulse Configuration");
                sb.AppendLine("Language=" + Language);
                sb.AppendLine("Theme=" + (string.Equals(ThemeMode, "light", StringComparison.OrdinalIgnoreCase) ? "light" : "dark"));
                if (!string.IsNullOrEmpty(UpdateRepo)) sb.AppendLine("UpdateRepo=" + UpdateRepo);
                sb.AppendLine("StartWithWindows=" + (StartWithWindows ? "1" : "0"));
                sb.AppendLine("MinimizeToTray=" + (MinimizeToTray ? "1" : "0"));
                sb.AppendLine("AutoRefreshSeconds=" + AutoRefreshSeconds);
                sb.AppendLine("TempAlertEnabled=" + (TempAlertEnabled ? "1" : "0"));
                sb.AppendLine("TempAlertThresholdC=" + TempAlertThresholdC);
                sb.AppendLine("HealthAlertEnabled=" + (HealthAlertEnabled ? "1" : "0"));
                sb.AppendLine("HealthAlertThresholdPct=" + HealthAlertThresholdPct);
                sb.AppendLine("PlayAlertSound=" + (PlayAlertSound ? "1" : "0"));

                foreach (var kv in Offsets)
                {
                    if (!kv.Value.HasAny) continue;
                    sb.AppendFormat("Offset.{0}={1},{2},{3},{4}",
                        kv.Key, kv.Value.ReallocatedOffset, kv.Value.PendingOffset,
                        kv.Value.UncorrectableOffset, kv.Value.CrcOffset);
                    sb.AppendLine();
                }

                File.WriteAllText(ConfigPath, sb.ToString(), Encoding.UTF8);
                ApplyAutorun(StartWithWindows, exePathForAutorun);
            }
            catch { }
        }

        public static bool IsAutorunRegistered()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                    return key != null && key.GetValue(RunValueName) != null;
            }
            catch { return false; }
        }

        public static void ApplyAutorun(bool enable, string exePath)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key == null) return;
                    if (enable && !string.IsNullOrEmpty(exePath))
                        key.SetValue(RunValueName, "\"" + exePath + "\" --minimized", RegistryValueKind.String);
                    else if (key.GetValue(RunValueName) != null)
                        key.DeleteValue(RunValueName, false);
                }
            }
            catch { }
        }

        private static bool ParseBool(string s, bool def)
        {
            if (s == "1" || string.Equals(s, "true", StringComparison.OrdinalIgnoreCase)) return true;
            if (s == "0" || string.Equals(s, "false", StringComparison.OrdinalIgnoreCase)) return false;
            return def;
        }
        private static int ParseInt(string s, int def) { int v; return int.TryParse(s, out v) ? v : def; }
        private static int Clamp(int v, int min, int max) { return v < min ? min : (v > max ? max : v); }
    }
}

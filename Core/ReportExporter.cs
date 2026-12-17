using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using DiskPulse.Hardware;
using DiskPulse.Models;

namespace DiskPulse.Core
{
    internal static class ReportExporter
    {
        public static string BuildTextReport(List<DiskInfo> disks)
        {
            var sb = new StringBuilder();
            sb.AppendLine("======================================================================");
            sb.AppendLine("  DiskPulse v2.0 — Disk Health & Diagnostic Report");
            sb.AppendLine("  Generated  : " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("  Machine    : " + Environment.MachineName);
            sb.AppendLine("  Privileges : " + (DiskScanner.IsAdministrator() ? "Administrator" : "Standard"));
            sb.AppendLine("======================================================================");
            sb.AppendLine();

            foreach (var d in disks)
            {
                sb.AppendLine(string.Format("[Disk #{0}] {1} ({2} / {3})", d.DiskNumber, d.Model, d.KindBadge, d.BusType));
                sb.AppendLine(string.Format("  Logical Drives : {0}", d.DriveLettersShort));
                sb.AppendLine(string.Format("  Capacity       : {0} ({1:N0} bytes)", d.FormattedSize, d.SizeBytes));
                sb.AppendLine(string.Format("  Serial / FW    : {0} / {1}", d.SerialNumber, d.FirmwareVersion));
                sb.AppendLine(string.Format("  Health         : {0}% ({1})", d.HealthPercent, d.HealthLevel));
                sb.AppendLine(string.Format("  Performance    : {0}%", d.PerformancePercent));
                sb.AppendLine(string.Format("  Temperature    : {0}", d.TemperatureC.HasValue ? d.TemperatureC.Value + " C" : "N/A"));
                sb.AppendLine(string.Format("  Power-On Time  : {0}", HealthCalculator.FormatPowerOnTime(d.PowerOnHours)));
                sb.AppendLine(string.Format("  Power Cycles   : {0}", d.PowerCycleCount.HasValue ? d.PowerCycleCount.Value.ToString("N0") : "N/A"));
                sb.AppendLine(string.Format("  Total Written  : {0}", HealthCalculator.FormatDataVolume(d.TotalWrittenGB)));
                sb.AppendLine(string.Format("  Total Read     : {0}", HealthCalculator.FormatDataVolume(d.TotalReadGB)));
                sb.AppendLine(string.Format("  S.M.A.R.T. Src : {0} ({1} attributes)", d.SmartSource, d.Attributes.Count));
                if (d.AppliedOffset != null && d.AppliedOffset.HasAny)
                {
                    sb.AppendLine(string.Format("  Offsets Active : Realloc={0}, Pending={1}, Uncorr={2}, CRC={3}",
                        d.AppliedOffset.ReallocatedOffset, d.AppliedOffset.PendingOffset,
                        d.AppliedOffset.UncorrectableOffset, d.AppliedOffset.CrcOffset));
                }
                sb.AppendLine(string.Format("  Diagnosis      : {0}", d.StatusSummary.Replace(Environment.NewLine, " ")));
                sb.AppendLine();

                if (d.Attributes.Count > 0)
                {
                    sb.AppendLine("  ID   | Status | Thr | Cur | Wst | Attribute                         | Raw / Decoded");
                    sb.AppendLine("  -----+--------+-----+-----+-----+-----------------------------------+--------------------------");
                    foreach (var a in d.Attributes)
                    {
                        sb.AppendLine(string.Format("  {0,-4} | {1,-6} | {2,3} | {3,3} | {4,3} | {5,-33} | {6}",
                            a.CodeLabel,
                            a.StatusText,
                            a.IsNvmeField ? "-" : a.Threshold.ToString(),
                            a.IsNvmeField ? "-" : a.Current.ToString(),
                            a.IsNvmeField ? "-" : a.Worst.ToString(),
                            a.Name.Length > 33 ? a.Name.Substring(0, 33) : a.Name,
                            a.DisplayRaw));
                    }
                    sb.AppendLine();
                }
            }
            return sb.ToString();
        }

        public static string BuildHtmlReport(List<DiskInfo> disks)
        {
            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html><html lang='en'><head><meta charset='utf-8'>");
            sb.AppendLine("<title>DiskPulse v2.0 Health Report</title>");
            sb.AppendLine("<style>");
            sb.AppendLine("body{margin:0;padding:32px;background:#101012;color:#E8EAEE;font-family:'Segoe UI',system-ui,sans-serif;font-size:14px;line-height:1.5}");
            sb.AppendLine(".wrap{max-width:980px;margin:0 auto}");
            sb.AppendLine(".hdr{display:flex;justify-content:space-between;align-items:baseline;border-bottom:1px solid #27272C;padding-bottom:16px;margin-bottom:24px}");
            sb.AppendLine(".brand{font-size:20px;font-weight:600;color:#fff}.meta{color:#8B8E98;font-size:12px}");
            sb.AppendLine(".card{background:#161619;border:1px solid #26262B;border-radius:12px;padding:20px;margin-bottom:20px}");
            sb.AppendLine(".card-top{display:flex;justify-content:space-between;align-items:center;margin-bottom:14px}");
            sb.AppendLine(".model{font-size:17px;font-weight:600}.sub{color:#8B8E98;font-size:12px;margin-top:2px}");
            sb.AppendLine(".pill{padding:4px 12px;border-radius:99px;font-size:12px;font-weight:600}");
            sb.AppendLine(".good{background:#112B1E;color:#10E88A}.warn{background:#2D220E;color:#F59E0B}.crit{background:#31141B;color:#F43F5E}");
            sb.AppendLine(".bars{display:grid;grid-template-columns:1fr 1fr;gap:14px;margin-bottom:14px}");
            sb.AppendLine(".bar-box{background:#121215;border:1px solid #232329;border-radius:8px;padding:10px 12px}");
            sb.AppendLine(".bar-row{display:flex;justify-content:space-between;font-size:12px;margin-bottom:6px}");
            sb.AppendLine(".track{height:8px;background:#1E1E24;border-radius:99px;overflow:hidden}.fill{height:100%;border-radius:99px}");
            sb.AppendLine(".diag{background:#121215;border-left:3px solid #10E88A;padding:10px 14px;border-radius:6px;margin-bottom:14px;font-size:13px}");
            sb.AppendLine(".grid{display:grid;grid-template-columns:repeat(4,1fr);gap:10px;margin-bottom:16px}");
            sb.AppendLine(".kv{background:#121215;border:1px solid #222228;border-radius:8px;padding:8px 10px}");
            sb.AppendLine(".k{color:#7C808B;font-size:11px}.v{font-family:'Cascadia Mono',Consolas,monospace;font-size:13px;margin-top:2px}");
            sb.AppendLine("table{width:100%;border-collapse:collapse;font-size:12px;background:#121215;border:1px solid #232329;border-radius:8px;overflow:hidden}");
            sb.AppendLine("th,td{padding:7px 10px;border-bottom:1px solid #1E1E24;text-align:left}th{color:#8B8E98;background:#18181D;font-weight:600}");
            sb.AppendLine("td.mono{font-family:'Cascadia Mono',Consolas,monospace}");
            sb.AppendLine("</style></head><body><div class='wrap'>");
            sb.AppendFormat("<div class='hdr'><div class='brand'>DiskPulse Health Report</div><div class='meta'>{0} · {1} · {2} drive(s)</div></div>",
                HtmlEsc(Environment.MachineName),
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                disks.Count);

            foreach (var d in disks)
            {
                string cls = d.HealthLevel == HealthSeverity.Critical ? "crit" : (d.HealthLevel == HealthSeverity.Warning ? "warn" : "good");
                string fillCol = d.HealthLevel == HealthSeverity.Critical ? "#F43F5E" : (d.HealthLevel == HealthSeverity.Warning ? "#F59E0B" : "#10E88A");
                sb.AppendLine("<div class='card'>");
                sb.AppendFormat("<div class='card-top'><div><div class='model'>{0}</div><div class='sub'>Disk #{1} · {2} ({3}) · {4} · Logical: {5} · Serial: {6} · FW: {7}</div></div><span class='pill {8}'>Health {9}%</span></div>",
                    HtmlEsc(d.Model), d.DiskNumber, HtmlEsc(d.KindBadge), HtmlEsc(d.BusType),
                    HtmlEsc(d.FormattedSize), HtmlEsc(d.DriveLettersShort),
                    HtmlEsc(d.SerialNumber), HtmlEsc(d.FirmwareVersion),
                    cls, d.HealthPercent >= 0 ? d.HealthPercent.ToString() : "N/A");

                sb.AppendLine("<div class='bars'>");
                sb.AppendFormat("<div class='bar-box'><div class='bar-row'><span>Health</span><span style='color:{0};font-weight:600'>{1}%</span></div><div class='track'><div class='fill' style='width:{2}%;background:{0}'></div></div></div>",
                    fillCol, Math.Max(0, d.HealthPercent), Math.Max(0, Math.Min(100, d.HealthPercent)));
                sb.AppendFormat("<div class='bar-box'><div class='bar-row'><span>Performance</span><span style='color:#06D6D6;font-weight:600'>{0}%</span></div><div class='track'><div class='fill' style='width:{0}%;background:#06D6D6'></div></div></div>",
                    Math.Max(0, Math.Min(100, d.PerformancePercent)));
                sb.AppendLine("</div>");

                sb.AppendFormat("<div class='diag' style='border-left-color:{0}'>{1}<div style='color:{0};margin-top:4px;font-size:12px'>{2}</div></div>",
                    fillCol, HtmlEsc(d.StatusSummary).Replace("\n", "<br>"), HtmlEsc(d.Recommendation));

                sb.AppendLine("<div class='grid'>");
                AppendKv(sb, "Temperature", d.TemperatureC.HasValue ? d.TemperatureC.Value + " °C" : "N/A");
                AppendKv(sb, "Power-On Time", HealthCalculator.FormatPowerOnTime(d.PowerOnHours));
                AppendKv(sb, "Total Written", HealthCalculator.FormatDataVolume(d.TotalWrittenGB));
                AppendKv(sb, "S.M.A.R.T. Source", d.SmartSource);
                sb.AppendLine("</div>");

                if (d.Attributes.Count > 0)
                {
                    sb.AppendLine("<table><thead><tr><th>Status</th><th>ID</th><th>Attribute</th><th>Thresh</th><th>Value</th><th>Worst</th><th>Raw / Decoded</th></tr></thead><tbody>");
                    foreach (var a in d.Attributes)
                    {
                        string ac = a.Severity == HealthSeverity.Critical ? "#F43F5E" : (a.Severity == HealthSeverity.Warning ? "#F59E0B" : "#10E88A");
                        sb.AppendFormat("<tr><td style='color:{0};font-weight:600'>{1}</td><td class='mono'>{2}</td><td>{3}</td><td class='mono'>{4}</td><td class='mono'>{5}</td><td class='mono'>{6}</td><td class='mono'>{7}</td></tr>",
                            ac, HtmlEsc(a.StatusText), HtmlEsc(a.CodeLabel), HtmlEsc(a.Name),
                            a.IsNvmeField ? "—" : a.Threshold.ToString(),
                            a.IsNvmeField ? "—" : a.Current.ToString(),
                            a.IsNvmeField ? "—" : a.Worst.ToString(),
                            HtmlEsc(a.DisplayRaw));
                    }
                    sb.AppendLine("</tbody></table>");
                }
                sb.AppendLine("</div>");
            }

            sb.AppendLine("</div></body></html>");
            return sb.ToString();
        }

        public static string BuildJsonReport(List<DiskInfo> disks)
        {
            var sb = new StringBuilder();
            sb.AppendLine("{");
            sb.AppendFormat("  \"generated\": \"{0}\",\r\n", DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture));
            sb.AppendFormat("  \"machine\": \"{0}\",\r\n", JsonEsc(Environment.MachineName));
            sb.AppendLine("  \"disks\": [");
            for (int i = 0; i < disks.Count; i++)
            {
                var d = disks[i];
                sb.AppendLine("    {");
                sb.AppendFormat("      \"diskNumber\": {0},\r\n", d.DiskNumber);
                sb.AppendFormat("      \"model\": \"{0}\",\r\n", JsonEsc(d.Model));
                sb.AppendFormat("      \"serial\": \"{0}\",\r\n", JsonEsc(d.SerialNumber));
                sb.AppendFormat("      \"firmware\": \"{0}\",\r\n", JsonEsc(d.FirmwareVersion));
                sb.AppendFormat("      \"type\": \"{0}\",\r\n", JsonEsc(d.KindBadge));
                sb.AppendFormat("      \"bus\": \"{0}\",\r\n", JsonEsc(d.BusType));
                sb.AppendFormat("      \"logicalDrives\": \"{0}\",\r\n", JsonEsc(d.DriveLettersShort));
                sb.AppendFormat("      \"sizeBytes\": {0},\r\n", d.SizeBytes);
                sb.AppendFormat("      \"healthPercent\": {0},\r\n", d.HealthPercent);
                sb.AppendFormat("      \"performancePercent\": {0},\r\n", d.PerformancePercent);
                sb.AppendFormat("      \"temperatureC\": {0},\r\n", d.TemperatureC.HasValue ? d.TemperatureC.Value.ToString() : "null");
                sb.AppendFormat("      \"powerOnHours\": {0},\r\n", d.PowerOnHours.HasValue ? d.PowerOnHours.Value.ToString() : "null");
                sb.AppendFormat("      \"totalWrittenGB\": {0},\r\n", d.TotalWrittenGB.HasValue ? d.TotalWrittenGB.Value.ToString("0.00", CultureInfo.InvariantCulture) : "null");
                sb.AppendFormat("      \"smartSource\": \"{0}\",\r\n", JsonEsc(d.SmartSource));
                sb.AppendFormat("      \"diagnosis\": \"{0}\",\r\n", JsonEsc(d.StatusSummary));
                sb.AppendLine("      \"attributes\": [");
                for (int j = 0; j < d.Attributes.Count; j++)
                {
                    var a = d.Attributes[j];
                    sb.AppendFormat("        {{\"id\":\"{0}\",\"name\":\"{1}\",\"status\":\"{2}\",\"threshold\":{3},\"current\":{4},\"worst\":{5},\"raw\":{6},\"display\":\"{7}\"}}{8}\r\n",
                        JsonEsc(a.CodeLabel), JsonEsc(a.Name), JsonEsc(a.StatusText),
                        a.Threshold, a.Current, a.Worst, a.RawValue, JsonEsc(a.DisplayRaw),
                        j < d.Attributes.Count - 1 ? "," : "");
                }
                sb.AppendLine("      ]");
                sb.AppendFormat("    }}{0}\r\n", i < disks.Count - 1 ? "," : "");
            }
            sb.AppendLine("  ]");
            sb.AppendLine("}");
            return sb.ToString();
        }

        private static void AppendKv(StringBuilder sb, string k, string v)
        {
            sb.AppendFormat("<div class='kv'><div class='k'>{0}</div><div class='v'>{1}</div></div>", HtmlEsc(k), HtmlEsc(v));
        }

        private static string HtmlEsc(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
        }

        private static string JsonEsc(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "").Replace("\n", "\\n");
        }
    }
}

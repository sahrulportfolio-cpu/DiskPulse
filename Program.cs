using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using System.Windows.Forms;
using DiskPulse.Core;
using DiskPulse.Hardware;
using DiskPulse.UI;

namespace DiskPulse
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool startMinimized = false;
            bool forceLight = false;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (string.Equals(args[i], "--minimized", StringComparison.OrdinalIgnoreCase))
                        startMinimized = true;
                    else if (string.Equals(args[i], "--light", StringComparison.OrdinalIgnoreCase))
                        forceLight = true;
                    else if (string.Equals(args[i], "--scale", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    {
                        float sc;
                        if (float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out sc))
                            Theme.OverrideScaleForTesting(sc);
                    }
                }
            }

            if (args != null && args.Length >= 2 && string.Equals(args[0], "--dump", StringComparison.OrdinalIgnoreCase))
            {
                var cfg = AppConfig.Load();
                var disks = new DiskScanner().ScanAllDisks(cfg);
                string ext = Path.GetExtension(args[1]).ToLowerInvariant();
                string content = ext == ".html" ? ReportExporter.BuildHtmlReport(disks)
                    : (ext == ".json" ? ReportExporter.BuildJsonReport(disks) : ReportExporter.BuildTextReport(disks));
                File.WriteAllText(args[1], content, Encoding.UTF8);
                return;
            }

            if (args != null && args.Length >= 2 && string.Equals(args[0], "--capture", StringComparison.OrdinalIgnoreCase))
            {
                string outDir = args[1];
                Directory.CreateDirectory(outDir);
                using (var form = new MainForm(false))
                {
                    if (forceLight) form.SetThemeForCapture(true);
                    form.Shown += delegate
                    {
                        Application.DoEvents();
                        System.Threading.Thread.Sleep(300);
                        Application.DoEvents();

                        double wsMb, privMb;
                        using (var p = Process.GetCurrentProcess())
                        {
                            p.Refresh();
                            wsMb = p.WorkingSet64 / (1024.0 * 1024.0);
                            privMb = p.PrivateMemorySize64 / (1024.0 * 1024.0);
                        }
                        File.WriteAllText(Path.Combine(outDir, "metrics.txt"),
                            string.Format("WorkingSetMB={0:0.00}\r\nPrivateMemoryMB={1:0.00}\r\nIsAdmin={2}\r\n",
                                wsMb, privMb, DiskScanner.IsAdministrator()), Encoding.UTF8);

                        var disks = new DiskScanner().ScanAllDisks(AppConfig.Load());
                        File.WriteAllText(Path.Combine(outDir, "report.txt"), ReportExporter.BuildTextReport(disks), Encoding.UTF8);
                        File.WriteAllText(Path.Combine(outDir, "report.html"), ReportExporter.BuildHtmlReport(disks), Encoding.UTF8);

                        // Capture all key screens to inspect visual fidelity
                        Capture(form, Path.Combine(outDir, "01_overview.png"));
                        form.SelectForCapture(1, 2);
                        Capture(form, Path.Combine(outDir, "02_smart_nvme.png"));
                        form.SelectForCapture(2, 1);
                        Capture(form, Path.Combine(outDir, "03_temperature.png"));
                        form.SelectForCapture(3, 0);
                        Capture(form, Path.Combine(outDir, "04_surface_test.png"));
                        form.SelectForCapture(4, 0);
                        System.Threading.Thread.Sleep(1200);
                        Application.DoEvents();
                        Capture(form, Path.Combine(outDir, "05_performance.png"));
                        form.SelectForCapture(5, 1);
                        Capture(form, Path.Combine(outDir, "06_drive_info.png"));
                        form.SelectForCapture(6, 0);
                        Capture(form, Path.Combine(outDir, "07_settings.png"));

                        form.Close();
                    };
                    Application.Run(form);
                }
                return;
            }

            Application.Run(new MainForm(startMinimized));
        }

        private static void Capture(Form form, string path)
        {
            Application.DoEvents();
            using (var bmp = new Bitmap(form.Width, form.Height))
            {
                form.DrawToBitmap(bmp, new Rectangle(0, 0, form.Width, form.Height));
                bmp.Save(path, ImageFormat.Png);
            }
        }
    }
}

using System;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;

namespace DiskPulse.Core
{
    internal class UpdateCheckResult
    {
        public bool Success;
        public bool UpdateAvailable;
        public string CurrentVersion;
        public string LatestVersion;
        public string ReleaseUrl;
        public string Message;
    }

    internal static class UpdateChecker
    {
        public const string CurrentVersion = "2.3.0";

        public static UpdateCheckResult CheckNow(string githubRepo)
        {
            var res = new UpdateCheckResult
            {
                CurrentVersion = CurrentVersion,
                LatestVersion = CurrentVersion,
                ReleaseUrl = ""
            };

            if (string.IsNullOrEmpty(githubRepo) || githubRepo.IndexOf('/') <= 0)
            {
                res.Success = true;
                res.UpdateAvailable = false;
                res.Message = Loc.IsId
                    ? string.Format("DiskPulse v{0} (Build Lokal). Atur UpdateRepo=owner/repo di settings.ini bila sudah dipublikasikan di GitHub Releases.", CurrentVersion)
                    : string.Format("DiskPulse v{0} (Local Build). Set UpdateRepo=owner/repo in settings.ini once published to GitHub Releases.", CurrentVersion);
                return res;
            }

            try
            {
                // Ensure TLS 1.2 on .NET Framework 4.x
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072;

                string apiUrl = "https://api.github.com/repos/" + githubRepo.Trim('/') + "/releases/latest";
                var req = (HttpWebRequest)WebRequest.Create(apiUrl);
                req.Method = "GET";
                req.UserAgent = "DiskPulse/" + CurrentVersion;
                req.Timeout = 7000;
                req.ReadWriteTimeout = 7000;

                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var sr = new StreamReader(resp.GetResponseStream()))
                {
                    string json = sr.ReadToEnd();
                    var tagMatch = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
                    var urlMatch = Regex.Match(json, "\"html_url\"\\s*:\\s*\"([^\"]+)\"");

                    if (!tagMatch.Success)
                    {
                        res.Success = false;
                        res.Message = "Could not parse latest release version.";
                        return res;
                    }

                    string tag = tagMatch.Groups[1].Value.TrimStart('v', 'V');
                    res.LatestVersion = tag;
                    res.ReleaseUrl = urlMatch.Success ? urlMatch.Groups[1].Value : ("https://github.com/" + githubRepo + "/releases");
                    res.Success = true;

                    Version curV, latV;
                    if (Version.TryParse(CurrentVersion, out curV) && Version.TryParse(tag, out latV) && latV > curV)
                    {
                        res.UpdateAvailable = true;
                        res.Message = Loc.IsId
                            ? string.Format("Versi baru tersedia: v{0} (saat ini v{1}).", tag, CurrentVersion)
                            : string.Format("New version available: v{0} (current v{1}).", tag, CurrentVersion);
                    }
                    else
                    {
                        res.UpdateAvailable = false;
                        res.Message = Loc.IsId
                            ? string.Format("DiskPulse sudah versi terbaru (v{0}).", CurrentVersion)
                            : string.Format("DiskPulse is up to date (v{0}).", CurrentVersion);
                    }
                }
            }
            catch (Exception ex)
            {
                res.Success = false;
                res.Message = (Loc.IsId ? "Gagal cek pembaruan: " : "Update check failed: ") + ex.Message;
            }
            return res;
        }
    }
}

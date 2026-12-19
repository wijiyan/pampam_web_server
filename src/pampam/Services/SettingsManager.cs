using System;
using System.IO;

namespace Pampam.Services
{
    public class AppSettings
    {
        public int NginxPort { get; set; } = 80;
        public int PhpPort { get; set; } = 9000;
        public int MysqlPort { get; set; } = 3306;
        public bool AutoStartServices { get; set; } = false;
        public bool MinimizeToTray { get; set; } = true;
        public bool StopServicesOnExit { get; set; } = true;
    }

    public static class SettingsManager
    {
        private static string GetIniPath()
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pampam.ini");
        }

        public static AppSettings Load()
        {
            var settings = new AppSettings();
            var path = GetIniPath();

            if (!File.Exists(path))
            {
                Save(settings);
                return settings;
            }

            try
            {
                var lines = File.ReadAllLines(path);
                foreach (var line in lines)
                {
                    var trimmed = line.Trim();
                    if (string.IsNullOrWhiteSpace(trimmed) || trimmed.StartsWith("#") || trimmed.StartsWith(";"))
                        continue;

                    var parts = trimmed.Split('=', 2);
                    if (parts.Length != 2) continue;

                    var key = parts[0].Trim();
                    var val = parts[1].Trim();

                    switch (key.ToLowerInvariant())
                    {
                        case "nginxport":
                            if (int.TryParse(val, out var np)) settings.NginxPort = np;
                            break;
                        case "phpport":
                            if (int.TryParse(val, out var pp)) settings.PhpPort = pp;
                            break;
                        case "mysqlport":
                            if (int.TryParse(val, out var mp)) settings.MysqlPort = mp;
                            break;
                        case "autostartservices":
                            if (bool.TryParse(val, out var ass)) settings.AutoStartServices = ass;
                            break;
                        case "minimizetotray":
                            if (bool.TryParse(val, out var mtt)) settings.MinimizeToTray = mtt;
                            break;
                        case "stopservicesonexit":
                            if (bool.TryParse(val, out var soe)) settings.StopServicesOnExit = soe;
                            break;
                    }
                }
            }
            catch
            {
                // Fallback to defaults on read error
            }

            return settings;
        }

        public static void Save(AppSettings settings)
        {
            try
            {
                var path = GetIniPath();
                var content = 
                    "# Pampam Control Center Configuration\n" +
                    "[General]\n" +
                    $"NginxPort={settings.NginxPort}\n" +
                    $"PhpPort={settings.PhpPort}\n" +
                    $"MysqlPort={settings.MysqlPort}\n" +
                    $"AutoStartServices={settings.AutoStartServices}\n" +
                    $"MinimizeToTray={settings.MinimizeToTray}\n" +
                    $"StopServicesOnExit={settings.StopServicesOnExit}\n";

                File.WriteAllText(path, content);
            }
            catch
            {
                // Silently ignore write failures
            }
        }
    }
}

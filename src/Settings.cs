// Settings.cs - preferencias do aplicativo (ficam em %APPDATA%\Ps5FtpDrive).

using System;
using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace Ps5FtpDrive
{
    internal sealed class Settings
    {
        public string Ip = "192.168.1.100";
        public int FtpPort = 2121;
        public string Drive = "auto";      // "auto" ou "P:"
        public string RemotePath = "";     // "" = raiz; ex.: "data/homebrew"
        public string Lang = "";           // "" = automatico (sistema); "en", "pt", "es"
        public bool AutoStart;             // montar ao iniciar o Windows
        public bool SafeMode = true;       // esconder pastas do sistema

        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValue = "Ps5FtpDrive";

        public static string Dir
        {
            get
            {
                string d = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Ps5FtpDrive");
                if (!Directory.Exists(d)) Directory.CreateDirectory(d);
                return d;
            }
        }

        public static string BinDir { get { return Path.Combine(Dir, "bin"); } }
        public static string RcloneExe { get { return Path.Combine(BinDir, "rclone.exe"); } }
        public static string RcloneConf { get { return Path.Combine(Dir, "rclone.conf"); } }
        public static string MountLog { get { return Path.Combine(Dir, "mount.log"); } }
        public static string ProxyLog { get { return Path.Combine(Dir, "proxy.log"); } }
        public static string SettingsFile { get { return Path.Combine(Dir, "settings.ini"); } }

        public static Settings Load()
        {
            Settings s = new Settings();
            try
            {
                if (File.Exists(SettingsFile))
                {
                    foreach (string raw in File.ReadAllLines(SettingsFile))
                    {
                        string line = raw.Trim();
                        if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;

                        string k = line.Substring(0, eq).Trim().ToLowerInvariant();
                        string v = line.Substring(eq + 1).Trim();

                        switch (k)
                        {
                            case "ip": s.Ip = v; break;
                            case "ftp_port": s.FtpPort = int.Parse(v, CultureInfo.InvariantCulture); break;
                            case "drive": s.Drive = v; break;
                            case "remote_path": s.RemotePath = v; break;
                            case "lang": s.Lang = v; break;
                            case "safe_mode": s.SafeMode = (v != "0"); break;
                            case "autostart": s.AutoStart = (v == "1"); break;
                        }
                    }
                }
            }
            catch
            {
                // configuracao corrompida: volta aos padroes
            }
            return s;
        }

        public void Save()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# Ps5FtpDrive");
            sb.AppendLine("ip=" + Ip);
            sb.AppendLine("ftp_port=" + FtpPort.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("drive=" + Drive);
            sb.AppendLine("remote_path=" + RemotePath);
            sb.AppendLine("lang=" + Lang);
            sb.AppendLine("autostart=" + (AutoStart ? "1" : "0"));
            sb.AppendLine("safe_mode=" + (SafeMode ? "1" : "0"));
            File.WriteAllText(SettingsFile, sb.ToString(), Encoding.UTF8);
        }

        public void ApplyAutoStart(string exePath)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (k == null) return;
                    if (AutoStart)
                    {
                        k.SetValue(RunValue, "\"" + exePath + "\" --autostart");
                    }
                    else
                    {
                        if (k.GetValue(RunValue) != null) k.DeleteValue(RunValue, false);
                    }
                }
            }
            catch
            {
            }
        }

        public static bool HasAutoStartValue()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, false))
                {
                    if (k == null) return false;
                    return k.GetValue(RunValue) != null;
                }
            }
            catch
            {
                return false;
            }
        }
    }
}

// Deps.cs - dependencias embutidas no EXE (rclone + instalador do WinFsp).
//
// O build embute vendor\rclone.zip e vendor\winfsp.msi como recursos. Na primeira
// execucao eles sao extraidos para %APPDATA%\Ps5FtpDrive. Se o EXE tiver sido
// compilado sem eles, o app tenta baixar da internet como alternativa.

using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Threading;

namespace Ps5FtpDrive
{
    internal static class Deps
    {
        private const string RcloneZipResource = "rclone.zip";
        private const string WinFspMsiResource = "winfsp.msi";

        // ------------------------------------------------------------------
        // rclone
        // ------------------------------------------------------------------
        public static bool RcloneReady { get { return File.Exists(Settings.RcloneExe); } }

        public static void EnsureRclone(Action<string> log)
        {
            if (RcloneReady) return;

            if (!Directory.Exists(Settings.BinDir)) Directory.CreateDirectory(Settings.BinDir);

            byte[] zip = ReadResource(RcloneZipResource);
            if (zip == null)
            {
                log("rclone nao esta embutido; baixando...");
                string tmp = Path.Combine(Path.GetTempPath(), "rclone-ps5.zip");
                Download("https://downloads.rclone.org/rclone-current-windows-amd64.zip", tmp, log);
                zip = File.ReadAllBytes(tmp);
                try { File.Delete(tmp); } catch { }
            }
            else
            {
                log("extraindo rclone (embutido)...");
            }

            string work = Path.Combine(Path.GetTempPath(), "ps5ftpd_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);

            try
            {
                string zipPath = Path.Combine(work, "rclone.zip");
                File.WriteAllBytes(zipPath, zip);
                ZipFile.ExtractToDirectory(zipPath, work);

                string exe = null;
                foreach (string f in Directory.GetFiles(work, "rclone.exe", SearchOption.AllDirectories))
                {
                    exe = f;
                    break;
                }

                if (exe == null) throw new Exception("rclone.exe nao encontrado no pacote.");

                File.Copy(exe, Settings.RcloneExe, true);
                log("rclone pronto.");
            }
            finally
            {
                try { Directory.Delete(work, true); } catch { }
            }
        }

        // ------------------------------------------------------------------
        // WinFsp
        // ------------------------------------------------------------------
        public static bool WinFspInstalled
        {
            get
            {
                string[] paths = new string[]
                {
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"WinFsp\bin\winfsp-x64.dll"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"WinFsp\bin\winfsp-x64.dll")
                };
                foreach (string p in paths)
                {
                    if (File.Exists(p)) return true;
                }
                return false;
            }
        }

        /// <summary>
        /// Garante o WinFsp. Retorna true se ficou disponivel.
        /// O MSI e embutido no EXE e roda com elevacao (UAC) na primeira vez.
        /// </summary>
        public static bool EnsureWinFsp(Action<string> log, out string error)
        {
            error = null;
            if (WinFspInstalled) return true;

            byte[] msi = ReadResource(WinFspMsiResource);
            string msiPath;

            if (msi == null)
            {
                log("WinFsp nao esta embutido; baixando...");
                try
                {
                    msiPath = Path.Combine(Path.GetTempPath(), "winfsp-ps5.msi");
                    string url = FindWinFspUrl();
                    if (url == null)
                    {
                        error = "Nao consegui localizar o instalador do WinFsp.";
                        return false;
                    }
                    Download(url, msiPath, log);
                }
                catch (Exception ex)
                {
                    error = "Erro baixando o WinFsp: " + ex.Message;
                    return false;
                }
            }
            else
            {
                msiPath = Path.Combine(Path.GetTempPath(), "winfsp-ps5.msi");
                log("extraindo WinFsp (embutido)...");
                File.WriteAllBytes(msiPath, msi);
            }

            log("instalando WinFsp (vai abrir o pedido de administrador)...");

            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("msiexec.exe",
                    "/i \"" + msiPath + "\" /qn /norestart");
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                psi.WindowStyle = ProcessWindowStyle.Hidden;

                using (Process p = Process.Start(psi))
                {
                    p.WaitForExit();
                }
            }
            catch (Exception ex)
            {
                error = "Instalacao do WinFsp cancelada ou falhou: " + ex.Message;
                return false;
            }

            for (int i = 0; i < 20; i++)
            {
                if (WinFspInstalled) { log("WinFsp instalado."); return true; }
                Thread.Sleep(300);
            }

            error = "O WinFsp nao ficou disponivel apos a instalacao.";
            return false;
        }

        private static string FindWinFspUrl()
        {
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(
                    "https://api.github.com/repos/winfsp/winfsp/releases/latest");
                req.UserAgent = "Ps5FtpDrive";
                req.Timeout = 15000;
                using (WebResponse resp = req.GetResponse())
                using (StreamReader r = new StreamReader(resp.GetResponseStream()))
                {
                    string json = r.ReadToEnd();
                    // pega o primeiro link .msi
                    int i = 0;
                    while (true)
                    {
                        int a = json.IndexOf("browser_download_url", i, StringComparison.Ordinal);
                        if (a < 0) return null;
                        int q1 = json.IndexOf('"', json.IndexOf(':', a) + 1);
                        int q2 = json.IndexOf('"', q1 + 1);
                        if (q1 < 0 || q2 < 0) return null;
                        string url = json.Substring(q1 + 1, q2 - q1 - 1);
                        if (url.EndsWith(".msi", StringComparison.OrdinalIgnoreCase)) return url;
                        i = q2;
                    }
                }
            }
            catch
            {
                return null;
            }
        }

        private static void Download(string url, string dest, Action<string> log)
        {
            using (WebClient wc = new WebClient())
            {
                wc.Headers.Add("User-Agent", "Ps5FtpDrive");
                wc.DownloadFile(url, dest);
            }
        }

        private static byte[] ReadResource(string name)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream(name))
            {
                if (s == null) return null;
                using (MemoryStream ms = new MemoryStream())
                {
                    s.CopyTo(ms);
                    return ms.ToArray();
                }
            }
        }
    }
}

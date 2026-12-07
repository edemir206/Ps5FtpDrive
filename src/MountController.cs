// MountController.cs - orquestra tudo: proxy embutido -> rclone -> unidade.
//
//   PS5 (192.168.x.x:2121)  <->  FtpProxy interno (127.0.0.1:porta livre)
//                                    ^
//                                    |  rclone mount  ->  P: (WinFsp)

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Ps5FtpDrive
{
    internal sealed class MountController : IDisposable
    {
        private FtpProxy _proxy;
        private Process _rclone;
        private int _rcPort;
        private string _drive;

        public bool IsMounted { get { return _drive != null; } }
        public string Drive { get { return _drive; } }

        /// <summary>O processo do rclone ainda esta vivo?</summary>
        public bool ProcessRunning { get { return _rclone != null && !_rclone.HasExited; } }

        /// <summary>
        /// Saude real do console: conecta no proxy interno e espera o banner FTP (220).
        /// Pega tambem o caso "ligado mas travado" (ex.: PS5 em repouso), em que o
        /// TCP aceita a conexao mas o ftpsrv nao responde.
        /// </summary>
        public bool IsHealthy(int timeoutMs)
        {
            if (_proxy == null) return false;
            TcpClient c = new TcpClient();
            try
            {
                IAsyncResult ar = c.BeginConnect(IPAddress.Loopback, _proxy.LocalPort, null, null);
                if (!ar.AsyncWaitHandle.WaitOne(timeoutMs)) return false;
                c.EndConnect(ar);
                c.ReceiveTimeout = timeoutMs;

                byte[] buf = new byte[16];
                int n = c.GetStream().Read(buf, 0, buf.Length);
                return n > 0;
            }
            catch
            {
                return false;
            }
            finally
            {
                try { c.Close(); } catch { }
            }
        }

        /// <summary>Limpa o cache de diretorios do mount (usado quando o PS5 volta).</summary>
        public bool RefreshVfs()
        {
            if (_rclone == null || _rclone.HasExited || _rcPort == 0) return false;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(Settings.RcloneExe,
                    "rc --rc-addr 127.0.0.1:" + _rcPort.ToString(CultureInfo.InvariantCulture) + " vfs/refresh");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                using (Process p = Process.Start(psi))
                {
                    p.WaitForExit(8000);
                    return p.ExitCode == 0;
                }
            }
            catch
            {
                return false;
            }
        }

        // ------------------------------------------------------------------
        // Monte
        // ------------------------------------------------------------------
        public string Mount(string ip, int ftpPort, string drivePreference, string remotePath, bool safeMode, Action<string> log)
        {
            Unmount(log);

            // 1) o PS5 responde?
            log(string.Format(Strings.S.LogTesting, ip + ":" + ftpPort.ToString(CultureInfo.InvariantCulture)));
            if (!CanConnect(ip, ftpPort, 4000))
            {
                throw new Exception(
                    string.Format(Strings.S.ErrNoResponse, ip, ftpPort.ToString(CultureInfo.InvariantCulture)) +
                    "\n\n" + Strings.S.ErrCheckConsole);
            }
            log(Strings.S.LogPs5Ok);

            // 2) dependencias
            Deps.EnsureRclone(log);

            string wfError;
            if (!Deps.EnsureWinFsp(log, out wfError))
            {
                throw new Exception(wfError);
            }

            // 3) letra livre
            string drive = PickDrive(drivePreference);
            if (drive == null) throw new Exception(Strings.S.ErrNoDrive);

            // 4) proxy local (corrige os codigos do ftpsrv)
            _proxy = FtpProxy.Start(ip, ftpPort, Settings.ProxyLog);
            log(string.Format(Strings.S.LogProxy, _proxy.LocalPort.ToString(CultureInfo.InvariantCulture)));

            // 5) configuracao do rclone apontando para o proxy
            WriteConf(Settings.RcloneConf, _proxy.LocalPort);

            string sub = NormalizePath(remotePath);
            string remote = "ps5:" + sub;
            string label = sub.Length == 0 ? "/" : "/" + sub;

            // modo protegido: nao deixa montar uma pasta do sistema
            string blocked;
            if (safeMode && Protection.IsProtected(sub, out blocked))
            {
                Cleanup();
                throw new Exception(string.Format(Strings.S.ErrProtected, blocked));
            }

            // 6) a pasta existe?
            log(string.Format(Strings.S.LogCheckingPath, label));
            string listError;
            if (!ListCheck(Settings.RcloneConf, remote, out listError))
            {
                Cleanup();
                throw new Exception(
                    string.Format(Strings.S.ErrPathMissing, label) + "\n\n" + listError);
            }

            // 7) rclone mount
            _rcPort = FreePort();
            _rclone = StartRclone(drive, remote, sub, safeMode, log);

            // 7) espera ficar pronto
            Stopwatch sw = Stopwatch.StartNew();
            while (sw.Elapsed.TotalSeconds < 30)
            {
                if (_rclone.HasExited)
                {
                    string tail = TailLog(Settings.MountLog, 12);
                    Cleanup();
                    throw new Exception(Strings.S.ErrRcloneExited + "\n\n" + tail);
                }
                if (Directory.Exists(drive + "\\"))
                {
                    _drive = drive;
                    log(string.Format(Strings.S.LogMounted, drive));
                    return drive;
                }
                Thread.Sleep(400);
            }

            string tailTimeout = TailLog(Settings.MountLog, 12);
            Cleanup();
            throw new Exception(string.Format(Strings.S.ErrTimeoutDrive, drive) + "\n\n" + tailTimeout);
        }

        private Process StartRclone(string drive, string remote, string sub, bool safeMode, Action<string> log)
        {
            string volName = "PS5";
            if (sub.Length > 0)
            {
                int slash = sub.LastIndexOf('/');
                volName = "PS5 " + sub.Substring(slash + 1);
            }

            List<string> args = new List<string>();
            args.Add("mount");
            args.Add(remote);
            args.Add(drive);
            args.Add("--config"); args.Add(Settings.RcloneConf);
            args.Add("--network-mode");
            args.Add("--volname"); args.Add(volName);
            args.Add("--links");

            // esconde as pastas de sistema quando montamos a raiz
            if (safeMode && sub.Length == 0) Protection.AddExcludeArgs(args);
            args.Add("--vfs-cache-mode"); args.Add("writes");
            args.Add("--vfs-cache-max-age"); args.Add("2h");
            args.Add("--vfs-write-back"); args.Add("2s");
            args.Add("--dir-cache-time"); args.Add("30s");
            args.Add("--attr-timeout"); args.Add("30s");
            args.Add("--transfers"); args.Add("2");
            args.Add("--checkers"); args.Add("2");
            args.Add("--buffer-size"); args.Add("16M");
            // falhar rapido quando o PS5 desaparece (padrao do rclone: 1min/5min de espera)
            args.Add("--contimeout"); args.Add("8s");
            args.Add("--timeout"); args.Add("30s");
            args.Add("--low-level-retries"); args.Add("3");
            args.Add("--log-level"); args.Add("INFO");
            args.Add("--log-file"); args.Add(Settings.MountLog);
            args.Add("--rc");
            args.Add("--rc-addr"); args.Add("127.0.0.1:" + _rcPort.ToString(CultureInfo.InvariantCulture));
            args.Add("--rc-no-auth");

            ProcessStartInfo psi = new ProcessStartInfo(Settings.RcloneExe);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            foreach (string a in args) psi.Arguments += Quote(a) + " ";

            log(string.Format(Strings.S.LogRcloneStart, drive));
            Process p = Process.Start(psi);
            JobObject.Add(p);
            return p;
        }

        private static string Quote(string s)
        {
            if (s.Length > 0 && s.IndexOf(' ') < 0 && s.IndexOf('"') < 0) return s;
            return "\"" + s.Replace("\"", "\\\"") + "\"";
        }

        // ------------------------------------------------------------------
        // Desmonte
        // ------------------------------------------------------------------
        public void Unmount(Action<string> log)
        {
            if (_rclone != null && !_rclone.HasExited)
            {
                log(string.Format(Strings.S.LogUnmountingDrive, _drive ?? ""));
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo(Settings.RcloneExe,
                        "rc --rc-addr 127.0.0.1:" + _rcPort.ToString(CultureInfo.InvariantCulture) +
                        " mount/unmount mountPoint=" + (_drive ?? ""));
                    psi.UseShellExecute = false;
                    psi.CreateNoWindow = true;
                    using (Process p = Process.Start(psi))
                    {
                        p.WaitForExit(8000);
                    }

                    if (!_rclone.HasExited) _rclone.WaitForExit(4000);
                }
                catch
                {
                }

                if (!_rclone.HasExited)
                {
                    try { _rclone.Kill(); } catch { }
                }
            }

            Cleanup();
        }

        private void Cleanup()
        {
            try { if (_rclone != null) _rclone.Dispose(); } catch { }
            _rclone = null;

            if (_proxy != null)
            {
                _proxy.Dispose();
                _proxy = null;
            }

            _drive = null;
            _rcPort = 0;
        }

        public void Dispose()
        {
            Unmount(delegate { });
        }

        // ------------------------------------------------------------------
        // utilidades
        // ------------------------------------------------------------------
        public static string PickDrive(string preference)
        {
            if (preference != null && preference.Length >= 1 && !string.Equals(preference, "auto", StringComparison.OrdinalIgnoreCase))
            {
                char pc = char.ToUpperInvariant(preference[0]);
                if (!DriveUsed(pc)) return pc + ":";
            }

            for (char c = 'P'; c <= 'Z'; c++)
            {
                if (!DriveUsed(c)) return c + ":";
            }
            for (char c = 'D'; c <= 'O'; c++)
            {
                if (!DriveUsed(c)) return c + ":";
            }
            return null;
        }

        public static bool DriveUsed(char letter)
        {
            letter = char.ToUpperInvariant(letter);
            foreach (DriveInfo d in DriveInfo.GetDrives())
            {
                if (char.ToUpperInvariant(d.Name[0]) == letter) return true;
            }
            return Directory.Exists(letter + ":\\");
        }

        private static void WriteRcloneConf(int proxyPort)
        {
            WriteConf(Settings.RcloneConf, proxyPort);
        }

        public static void WriteConf(string confPath, int proxyPort)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("[ps5]");
            sb.AppendLine("type = ftp");
            sb.AppendLine("host = 127.0.0.1");
            sb.AppendLine("port = " + proxyPort.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("user = anonymous");
            // senha vazia precisa ir ofuscada, senao o rclone reclama:
            // "input too short when revealing password - is it obscured?"
            sb.AppendLine("pass = tV7oaJn3TlEblv82TS7qbA");
            File.WriteAllText(confPath, sb.ToString(), Encoding.ASCII);
        }

        /// <summary>
        /// Normaliza o caminho digitado: aceita "/data/homebrew", "data\homebrew",
        /// com ou sem barras nas pontas. Vazio = raiz.
        /// </summary>
        public static string NormalizePath(string path)
        {
            if (path == null) return "";
            string p = path.Trim().Replace('\\', '/');
            while (p.Contains("//")) p = p.Replace("//", "/");

            List<string> parts = new List<string>();
            foreach (string segment in p.Split('/'))
            {
                string s = segment.Trim();
                if (s.Length == 0 || s == ".") continue;
                if (s == "..") throw new ArgumentException(Strings.S.ErrBadPath);
                parts.Add(s);
            }
            return string.Join("/", parts.ToArray());
        }

        /// <summary>Confere se a pasta remota existe (le uma listagem rapida).</summary>
        public static bool ListCheck(string confPath, string remote, out string error)
        {
            error = null;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(Settings.RcloneExe,
                    "lsf \"" + remote + "\" --max-depth 1 --config \"" + confPath + "\"");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;

                using (Process p = Process.Start(psi))
                {
                    string stderr = p.StandardError.ReadToEnd();
                    p.StandardOutput.ReadToEnd();
                    if (!p.WaitForExit(20000))
                    {
                        try { p.Kill(); } catch { }
                        error = Strings.S.ErrTimeoutList;
                        return false;
                    }
                    if (p.ExitCode != 0)
                    {
                        error = stderr.Trim();
                        if (error.Length == 0) error = "Folder not accessible.";
                        return false;
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static bool CanConnect(string host, int port, int timeoutMs)
        {
            TcpClient c = new TcpClient();
            try
            {
                IAsyncResult ar = c.BeginConnect(host, port, null, null);
                if (!ar.AsyncWaitHandle.WaitOne(timeoutMs)) return false;
                c.EndConnect(ar);
                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                try { c.Close(); } catch { }
            }
        }

        private static int FreePort()
        {
            TcpListener l = new TcpListener(IPAddress.Loopback, 0);
            l.Start();
            int p = ((IPEndPoint)l.LocalEndpoint).Port;
            l.Stop();
            return p;
        }

        public static string TailLog(string path, int lines)
        {
            try
            {
                if (!File.Exists(path)) return "";
                string[] all = File.ReadAllLines(path);
                int start = Math.Max(0, all.Length - lines);
                StringBuilder sb = new StringBuilder();
                for (int i = start; i < all.Length; i++) sb.AppendLine(all[i]);
                return sb.ToString().TrimEnd();
            }
            catch
            {
                return "";
            }
        }
    }
}

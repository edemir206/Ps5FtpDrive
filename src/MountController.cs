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

        // ------------------------------------------------------------------
        // Monte
        // ------------------------------------------------------------------
        public string Mount(string ip, int ftpPort, string drivePreference, Action<string> log)
        {
            Unmount(log);

            // 1) o PS5 responde?
            log("Testando " + ip + ":" + ftpPort.ToString(CultureInfo.InvariantCulture) + " ...");
            if (!CanConnect(ip, ftpPort, 4000))
            {
                throw new Exception(
                    "O PS5 nao respondeu em " + ip + ":" + ftpPort.ToString(CultureInfo.InvariantCulture) + ".\n\n" +
                    "Verifique se o console esta ligado, na mesma rede, e se o ftpsrv.elf esta rodando.");
            }
            log("PS5 respondeu.");

            // 2) dependencias
            Deps.EnsureRclone(log);

            string wfError;
            if (!Deps.EnsureWinFsp(log, out wfError))
            {
                throw new Exception(wfError);
            }

            // 3) letra livre
            string drive = PickDrive(drivePreference);
            if (drive == null) throw new Exception("Nenhuma letra de unidade livre encontrada.");

            // 4) proxy local (corrige os codigos do ftpsrv)
            _proxy = FtpProxy.Start(ip, ftpPort, Settings.ProxyLog);
            log("Tradutor FTP local na porta " + _proxy.LocalPort.ToString(CultureInfo.InvariantCulture) + ".");

            // 5) configuracao do rclone apontando para o proxy
            WriteRcloneConf(_proxy.LocalPort);

            // 6) rclone mount
            _rcPort = FreePort();
            _rclone = StartRclone(drive, log);

            // 7) espera ficar pronto
            Stopwatch sw = Stopwatch.StartNew();
            while (sw.Elapsed.TotalSeconds < 30)
            {
                if (_rclone.HasExited)
                {
                    string tail = TailLog(Settings.MountLog, 12);
                    Cleanup();
                    throw new Exception("O rclone encerrou ao montar.\n\n" + tail);
                }
                if (Directory.Exists(drive + "\\"))
                {
                    _drive = drive;
                    log("Montado em " + drive + ".");
                    return drive;
                }
                Thread.Sleep(400);
            }

            string tailTimeout = TailLog(Settings.MountLog, 12);
            Cleanup();
            throw new Exception("Tempo esgotado esperando a unidade " + drive + ".\n\n" + tailTimeout);
        }

        private Process StartRclone(string drive, Action<string> log)
        {
            List<string> args = new List<string>();
            args.Add("mount");
            args.Add("ps5:");
            args.Add(drive);
            args.Add("--config"); args.Add(Settings.RcloneConf);
            args.Add("--network-mode");
            args.Add("--volname"); args.Add("PS5");
            args.Add("--links");
            args.Add("--vfs-cache-mode"); args.Add("writes");
            args.Add("--vfs-cache-max-age"); args.Add("2h");
            args.Add("--vfs-write-back"); args.Add("2s");
            args.Add("--dir-cache-time"); args.Add("30s");
            args.Add("--attr-timeout"); args.Add("30s");
            args.Add("--transfers"); args.Add("2");
            args.Add("--checkers"); args.Add("2");
            args.Add("--buffer-size"); args.Add("16M");
            args.Add("--log-level"); args.Add("INFO");
            args.Add("--log-file"); args.Add(Settings.MountLog);
            args.Add("--rc");
            args.Add("--rc-addr"); args.Add("127.0.0.1:" + _rcPort.ToString(CultureInfo.InvariantCulture));
            args.Add("--rc-no-auth");

            ProcessStartInfo psi = new ProcessStartInfo(Settings.RcloneExe);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            foreach (string a in args) psi.Arguments += Quote(a) + " ";

            log("Iniciando rclone para " + drive + " ...");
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
                log("Desmontando " + (_drive ?? "") + " ...");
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
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("[ps5]");
            sb.AppendLine("type = ftp");
            sb.AppendLine("host = 127.0.0.1");
            sb.AppendLine("port = " + proxyPort.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("user = anonymous");
            // senha vazia precisa ir ofuscada, senao o rclone reclama:
            // "input too short when revealing password - is it obscured?"
            sb.AppendLine("pass = tV7oaJn3TlEblv82TS7qbA");
            File.WriteAllText(Settings.RcloneConf, sb.ToString(), Encoding.ASCII);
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

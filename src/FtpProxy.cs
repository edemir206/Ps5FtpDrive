// FtpProxy.cs
// -----------------------------------------------------------------------------
// Tradutor FTP embutido no proprio aplicativo (roda em thread, dentro do EXE).
//
// O ftpsrv.elf do PS5 responde "226" para MKD, RMD, RNFR e RNTO, mas o protocolo
// FTP exige 257 / 250 / 350 / 250 (e 250 para DELE). Clientes como o Windows
// (rclone + WinFsp) tratam isso como falha: "The request could not be performed
// because of an I/O device error". Este proxy escuta em 127.0.0.1:<porta livre>,
// repassa tudo para o PS5 e corrige apenas esses codigos.
// -----------------------------------------------------------------------------

using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Ps5FtpDrive
{
    internal sealed class FtpProxy : IDisposable
    {
        private readonly TcpListener _listener;
        private readonly string _upHost;
        private readonly int _upPort;
        private readonly string _logPath;
        private readonly object _logLock = new object();
        private readonly Thread _acceptThread;
        private int _sessions;
        private volatile bool _running = true;

        public int LocalPort { get; private set; }

        private FtpProxy(string upHost, int upPort, string logPath)
        {
            _upHost = upHost;
            _upPort = upPort;
            _logPath = logPath;

            _listener = new TcpListener(IPAddress.Loopback, 0);
            _listener.Start();
            LocalPort = ((IPEndPoint)_listener.LocalEndpoint).Port;

            _acceptThread = new Thread(AcceptLoop);
            _acceptThread.IsBackground = true;
            _acceptThread.Start();
        }

        public static FtpProxy Start(string upHost, int upPort, string logPath)
        {
            return new FtpProxy(upHost, upPort, logPath);
        }

        private void AcceptLoop()
        {
            while (_running)
            {
                TcpClient client;
                try
                {
                    client = _listener.AcceptTcpClient();
                }
                catch
                {
                    return;
                }

                int id = Interlocked.Increment(ref _sessions);
                Session s = new Session(this, client, id);
                Thread t = new Thread(s.Run);
                t.IsBackground = true;
                t.Start();
            }
        }

        internal void Log(string message)
        {
            string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " " + message;
            lock (_logLock)
            {
                try
                {
                    FileInfo fi = new FileInfo(_logPath);
                    if (fi.Exists && fi.Length > 512 * 1024) fi.Delete();
                    File.AppendAllText(_logPath, line + Environment.NewLine, Encoding.UTF8);
                }
                catch
                {
                }
            }
        }

        public void Dispose()
        {
            _running = false;
            try { _listener.Stop(); } catch { }
        }

        // =====================================================================
        private sealed class Session
        {
            private static readonly Regex PasvRegex = new Regex(
                @"(\d{1,3}),(\d{1,3}),(\d{1,3}),(\d{1,3}),(\d{1,3}),(\d{1,3})",
                RegexOptions.CultureInvariant);

            private static readonly Regex EpsvRegex = new Regex(
                @"\(\|\|\|(\d+)\|\)", RegexOptions.CultureInvariant);

            private readonly FtpProxy _owner;
            private readonly TcpClient _client;
            private readonly int _id;
            private TcpClient _up;
            private NetworkStream _cs;
            private NetworkStream _us;

            private string _verb = "?";
            private readonly object _verbLock = new object();

            private readonly object _pasvLock = new object();
            private TcpListener _pasvListener;
            private int _pasvLocalPort;
            private int _pasvRealPort;
            private volatile bool _pasvHasReal;
            private ManualResetEventSlim _pasvReady = new ManualResetEventSlim(false);

            internal Session(FtpProxy owner, TcpClient client, int id)
            {
                _owner = owner;
                _client = client;
                _id = id;
            }

            internal void Run()
            {
                try
                {
                    _up = new TcpClient();
                    _up.Connect(_owner._upHost, _owner._upPort);
                    _up.NoDelay = true;
                    _client.NoDelay = true;
                    _cs = _client.GetStream();
                    _us = _up.GetStream();

                    Thread up = new Thread(ClientToServer);
                    up.IsBackground = true;
                    up.Start();

                    ServerToClient();
                }
                catch (Exception ex)
                {
                    _owner.Log("[" + _id + "] erro: " + ex.Message);
                }
                finally
                {
                    Close();
                }
            }

            private void Close()
            {
                StopPasv();
                try { if (_up != null) _up.Close(); } catch { }
                try { if (_client != null) _client.Close(); } catch { }
            }

            private void ClientToServer()
            {
                try
                {
                    string line;
                    while ((line = ReadLine(_cs)) != null)
                    {
                        string verb = line.Split(' ')[0].ToUpperInvariant();
                        lock (_verbLock) { _verb = verb; }

                        if (verb == "PASV" || verb == "EPSV") StartPasv();

                        byte[] bytes = Encoding.UTF8.GetBytes(line + "\r\n");
                        _us.Write(bytes, 0, bytes.Length);
                        _us.Flush();
                    }
                }
                catch
                {
                }
                finally
                {
                    try { if (_us != null) _us.Close(); } catch { }
                }
            }

            private void ServerToClient()
            {
                try
                {
                    string line;
                    while ((line = ReadLine(_us)) != null)
                    {
                        string fixedLine = Rewrite(line);
                        byte[] bytes = Encoding.UTF8.GetBytes(fixedLine + "\r\n");
                        _cs.Write(bytes, 0, bytes.Length);
                        _cs.Flush();
                    }
                }
                catch
                {
                }
                finally
                {
                    try { if (_cs != null) _cs.Close(); } catch { }
                }
            }

            private string Rewrite(string line)
            {
                if (line.Length < 3) return line;

                if (line.StartsWith("226", StringComparison.Ordinal))
                {
                    string verb;
                    lock (_verbLock) { verb = _verb; }

                    string replacement = null;
                    switch (verb)
                    {
                        case "MKD":
                        case "XMKD": replacement = "257 Directory created"; break;
                        case "RMD":
                        case "XRMD": replacement = "250 Directory removed"; break;
                        case "RNFR": replacement = "350 Ready for RNTO"; break;
                        case "RNTO": replacement = "250 Rename successful"; break;
                        case "DELE": replacement = "250 File deleted"; break;
                    }

                    if (replacement != null)
                    {
                        _owner.Log("[" + _id + "] " + verb + ": " + line + " -> " + replacement);
                        return replacement;
                    }
                    return line;
                }

                if (line.StartsWith("227", StringComparison.Ordinal)) return RewritePasv(line);
                if (line.StartsWith("229", StringComparison.Ordinal)) return RewriteEpsv(line);

                return line;
            }

            private string RewritePasv(string line)
            {
                Match m = PasvRegex.Match(line);
                if (!m.Success) { _pasvReady.Set(); return line; }

                int realPort = int.Parse(m.Groups[5].Value, CultureInfo.InvariantCulture) * 256
                             + int.Parse(m.Groups[6].Value, CultureInfo.InvariantCulture);

                int local;
                lock (_pasvLock) { local = _pasvLocalPort; }
                if (local == 0) { _pasvReady.Set(); return line; }

                _pasvRealPort = realPort;
                _pasvHasReal = true;

                string ret = PasvRegex.Replace(line,
                    string.Format(CultureInfo.InvariantCulture, "127,0,0,1,{0},{1}", local / 256, local % 256), 1);

                _pasvReady.Set();
                return ret;
            }

            private string RewriteEpsv(string line)
            {
                Match m = EpsvRegex.Match(line);
                if (!m.Success) { _pasvReady.Set(); return line; }

                int local;
                lock (_pasvLock) { local = _pasvLocalPort; }
                if (local == 0) { _pasvReady.Set(); return line; }

                _pasvRealPort = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                _pasvHasReal = true;

                string ret = EpsvRegex.Replace(line, "(|||" + local.ToString(CultureInfo.InvariantCulture) + "|)", 1);
                _pasvReady.Set();
                return ret;
            }

            private void StartPasv()
            {
                TcpListener listener;
                ManualResetEventSlim ready;

                lock (_pasvLock)
                {
                    StopPasvLocked();

                    listener = new TcpListener(IPAddress.Loopback, 0);
                    listener.Start();
                    _pasvListener = listener;
                    _pasvLocalPort = ((IPEndPoint)listener.LocalEndpoint).Port;
                    _pasvHasReal = false;
                    _pasvRealPort = 0;
                    _pasvReady = new ManualResetEventSlim(false);
                    ready = _pasvReady;
                }

                Thread t = new Thread(delegate() { AcceptData(listener, ready); });
                t.IsBackground = true;
                t.Start();
            }

            private void StopPasv()
            {
                lock (_pasvLock) { StopPasvLocked(); }
            }

            private void StopPasvLocked()
            {
                if (_pasvListener != null)
                {
                    try { _pasvListener.Stop(); } catch { }
                    _pasvListener = null;
                }
                _pasvLocalPort = 0;
            }

            private void AcceptData(TcpListener listener, ManualResetEventSlim ready)
            {
                TcpClient dataClient;
                try
                {
                    dataClient = listener.AcceptTcpClient();
                }
                catch
                {
                    return;
                }

                try
                {
                    if (!ready.Wait(15000) || !_pasvHasReal)
                    {
                        dataClient.Close();
                        return;
                    }

                    TcpClient dataUp = new TcpClient();
                    dataUp.Connect(_owner._upHost, _pasvRealPort);
                    dataUp.NoDelay = true;
                    dataClient.NoDelay = true;

                    NetworkStream a = dataClient.GetStream();
                    NetworkStream b = dataUp.GetStream();

                    Thread back = new Thread(delegate() { Pump(b, a, dataClient.Client); });
                    back.IsBackground = true;
                    back.Start();

                    Pump(a, b, dataUp.Client);

                    back.Join(5000);
                    try { dataClient.Close(); } catch { }
                    try { dataUp.Close(); } catch { }
                }
                catch (Exception ex)
                {
                    _owner.Log("[" + _id + "] data: " + ex.Message);
                    try { dataClient.Close(); } catch { }
                }
                finally
                {
                    try { listener.Stop(); } catch { }
                }
            }

            private static void Pump(NetworkStream src, NetworkStream dst, Socket dstSocket)
            {
                byte[] buffer = new byte[65536];
                try
                {
                    int n;
                    while ((n = src.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        dst.Write(buffer, 0, n);
                        dst.Flush();
                    }
                }
                catch
                {
                }
                finally
                {
                    try { dstSocket.Shutdown(SocketShutdown.Send); } catch { }
                }
            }

            private static string ReadLine(NetworkStream stream)
            {
                if (stream == null) return null;
                StringBuilder sb = new StringBuilder(128);
                byte[] one = new byte[1];

                while (true)
                {
                    int n;
                    try { n = stream.Read(one, 0, 1); }
                    catch { return null; }
                    if (n <= 0) return null;

                    byte b = one[0];
                    if (b == (byte)'\n')
                    {
                        if (sb.Length > 0 && sb[sb.Length - 1] == '\r') sb.Length--;
                        return sb.ToString();
                    }
                    if (b != (byte)'\r') sb.Append((char)b);

                    if (sb.Length > 16384) return null;
                }
            }
        }
    }
}

// Program.cs - entrada do Ps5FtpDrive (app de bandeja, instancia unica).

using System;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;

namespace Ps5FtpDrive
{
    internal static class Program
    {
        private const string MutexName = @"Local\Ps5FtpDrive.SingleInstance";
        private const string ShowEventName = @"Local\Ps5FtpDrive.Show";
        private static EventWaitHandle _showEvent;

        [STAThread]
        private static void Main(string[] args)
        {
            bool autoStart = HasFlag(args, "--autostart");
            bool headless = HasFlag(args, "--headless") || autoStart;

            string ipArg = GetValue(args, "--ip");
            string portArg = GetValue(args, "--port");
            string pathArg = GetValue(args, "--path");
            string langArg = GetValue(args, "--lang");

            bool created;
            using (Mutex mutex = new Mutex(true, MutexName, out created))
            {
                if (!created)
                {
                    // ja existe uma instancia: manda ela aparecer
                    if (!headless) SignalShow();
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
                {
                    CrashLog("UI", e.Exception);
                };
                AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
                {
                    CrashLog("AppDomain", e.ExceptionObject as Exception);
                };

                Settings settings = Settings.Load();
                if (!string.IsNullOrEmpty(ipArg)) settings.Ip = ipArg;
                if (!string.IsNullOrEmpty(pathArg)) settings.RemotePath = MountController.NormalizePath(pathArg);
                if (!string.IsNullOrEmpty(portArg))
                {
                    int p;
                    if (int.TryParse(portArg, NumberStyles.Integer, CultureInfo.InvariantCulture, out p) && p > 0 && p <= 65535)
                    {
                        settings.FtpPort = p;
                    }
                }

                if (!settings.AutoStart && Settings.HasAutoStartValue()) settings.AutoStart = true;

                // idioma: --lang > configuracao salva > idioma do Windows
                if (!string.IsNullOrEmpty(langArg)) settings.Lang = langArg;
                Strings.Set(string.IsNullOrEmpty(settings.Lang) ? Strings.Detect() : settings.Lang);

                MainForm form = new MainForm(settings, headless);

                if (!headless)
                {
                    form.Show();
                }

                StartShowListener(form);

                Application.Run(new ApplicationContext(form));
            }
        }

        private static void StartShowListener(MainForm form)
        {
            try
            {
                _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
                Thread t = new Thread(delegate()
                {
                    while (true)
                    {
                        if (!_showEvent.WaitOne()) return;
                        try
                        {
                            form.BeginInvoke((MethodInvoker)delegate { form.ShowWindow(); });
                        }
                        catch
                        {
                            return;
                        }
                    }
                });
                t.IsBackground = true;
                t.Start();
            }
            catch
            {
            }
        }

        private static void SignalShow()
        {
            try
            {
                using (EventWaitHandle ev = EventWaitHandle.OpenExisting(ShowEventName))
                {
                    ev.Set();
                }
            }
            catch
            {
            }
        }

        /// <summary>Registra qualquer excecao nao tratada (diagnostico de crash).</summary>
        private static void CrashLog(string source, Exception ex)
        {
            try
            {
                string file = System.IO.Path.Combine(Settings.Dir, "crash.log");
                System.IO.File.AppendAllText(file,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " [" + source + "] " +
                    (ex == null ? "(sem exception)" : ex.ToString()) + Environment.NewLine + new string('-', 60) + Environment.NewLine);
            }
            catch
            {
            }
        }

        private static bool HasFlag(string[] args, string flag)
        {
            foreach (string a in args)
            {
                if (string.Equals(a, flag, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        private static string GetValue(string[] args, string key)
        {
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], key, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
            }
            return null;
        }
    }
}

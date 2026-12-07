// MainForm.cs - interface do Ps5FtpDrive.

using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace Ps5FtpDrive
{
    internal sealed class MainForm : Form
    {
        private readonly Settings _settings;
        private readonly MountController _mount = new MountController();
        private readonly bool _startHidden;

        private TextBox _ip;
        private NumericUpDown _port;
        private TextBox _path;
        private Button _btnBrowse;
        private ComboBox _drive;
        private Button _btnMount;
        private Button _btnUnmount;
        private LinkLabel _lnkOpen;
        private Label _status;
        private TextBox _log;
        private CheckBox _chkAuto;
        private NotifyIcon _tray;
        private System.Windows.Forms.Timer _watch;
        private bool _busy;
        private bool _exiting;
        private bool _balloonShown;
        private bool _checking;
        private bool _offline;
        private bool _wantMounted;
        private DateTime _lastRemount = DateTime.MinValue;

        internal MainForm(Settings settings, bool startHidden)
        {
            _settings = settings;
            _startHidden = startHidden;

            BuildUi();
            LoadSettingsIntoUi();
            SetState(false);

            if (_startHidden)
            {
                ShowInTaskbar = false;
                WindowState = FormWindowState.Minimized;
                Opacity = 0;
                Log("Iniciado em segundo plano.");
                BeginAutoMount();
            }
        }

        // ==================================================================
        // Interface
        // ==================================================================
        private void BuildUi()
        {
            SuspendLayout();

            Text = "Ps5FtpDrive";
            ClientSize = new Size(520, 424);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9F);
            BackColor = Color.FromArgb(247, 249, 252);
            AutoScaleMode = AutoScaleMode.Dpi;

            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
            }

            Label lbIp = new Label();
            lbIp.Text = "IP do PS5:";
            lbIp.AutoSize = true;
            lbIp.Location = new Point(16, 20);

            _ip = new TextBox();
            _ip.Location = new Point(108, 17);
            _ip.Width = 160;

            Label lbPort = new Label();
            lbPort.Text = "Porta:";
            lbPort.AutoSize = true;
            lbPort.Location = new Point(284, 20);

            _port = new NumericUpDown();
            _port.Location = new Point(330, 17);
            _port.Width = 74;
            _port.Minimum = 1;
            _port.Maximum = 65535;

            Label lbPath = new Label();
            lbPath.Text = "Pasta no PS5:";
            lbPath.AutoSize = true;
            lbPath.Location = new Point(16, 55);

            _path = new TextBox();
            _path.Location = new Point(108, 52);
            _path.Width = 280;

            ToolTip tip = new ToolTip();
            tip.SetToolTip(_path, "Vazio ou / = raiz do PS5. Ex.: data/homebrew");

            _btnBrowse = new Button();
            _btnBrowse.Text = "Escolher...";
            _btnBrowse.Location = new Point(394, 50);
            _btnBrowse.Size = new Size(110, 26);
            _btnBrowse.FlatStyle = FlatStyle.System;
            _btnBrowse.Click += delegate { BrowseFolders(); };

            Label lbDrive = new Label();
            lbDrive.Text = "Unidade:";
            lbDrive.AutoSize = true;
            lbDrive.Location = new Point(16, 90);

            _drive = new ComboBox();
            _drive.DropDownStyle = ComboBoxStyle.DropDownList;
            _drive.Location = new Point(108, 87);
            _drive.Width = 160;

            _btnMount = new Button();
            _btnMount.Text = "Montar";
            _btnMount.Location = new Point(16, 128);
            _btnMount.Size = new Size(150, 38);
            _btnMount.FlatStyle = FlatStyle.System;
            _btnMount.Click += delegate { BeginMount(); };

            _btnUnmount = new Button();
            _btnUnmount.Text = "Desmontar";
            _btnUnmount.Location = new Point(176, 128);
            _btnUnmount.Size = new Size(110, 38);
            _btnUnmount.FlatStyle = FlatStyle.System;
            _btnUnmount.Click += delegate { BeginUnmount(); };

            _lnkOpen = new LinkLabel();
            _lnkOpen.Text = "Abrir pasta";
            _lnkOpen.AutoSize = true;
            _lnkOpen.Location = new Point(304, 139);
            _lnkOpen.LinkClicked += delegate { OpenDrive(); };

            _status = new Label();
            _status.Location = new Point(16, 178);
            _status.Size = new Size(488, 40);
            _status.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            _status.Text = "Desconectado";

            GroupBox box = new GroupBox();
            box.Text = "Detalhes";
            box.Location = new Point(16, 222);
            box.Size = new Size(488, 158);

            _log = new TextBox();
            _log.Multiline = true;
            _log.ReadOnly = true;
            _log.ScrollBars = ScrollBars.Vertical;
            _log.BackColor = Color.White;
            _log.Font = new Font("Consolas", 8.25F);
            _log.Location = new Point(10, 20);
            _log.Size = new Size(468, 128);
            box.Controls.Add(_log);

            _chkAuto = new CheckBox();
            _chkAuto.Text = "Montar automaticamente quando o Windows iniciar";
            _chkAuto.AutoSize = true;
            _chkAuto.Location = new Point(16, 392);
            _chkAuto.CheckedChanged += delegate { OnAutoStartChanged(); };

            Controls.Add(lbIp);
            Controls.Add(_ip);
            Controls.Add(lbPort);
            Controls.Add(_port);
            Controls.Add(lbPath);
            Controls.Add(_path);
            Controls.Add(_btnBrowse);
            Controls.Add(lbDrive);
            Controls.Add(_drive);
            Controls.Add(_btnMount);
            Controls.Add(_btnUnmount);
            Controls.Add(_lnkOpen);
            Controls.Add(_status);
            Controls.Add(box);
            Controls.Add(_chkAuto);

            _tray = new NotifyIcon();
            _tray.Text = "Ps5FtpDrive";
            _tray.Visible = true;
            try { _tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("Abrir unidade", null, delegate { OpenDrive(); });
            menu.Items.Add("Mostrar janela", null, delegate { ShowWindow(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Desmontar", null, delegate { BeginUnmount(); });
            menu.Items.Add("Sair", null, delegate { ExitApp(); });
            _tray.ContextMenuStrip = menu;
            _tray.DoubleClick += delegate { ShowWindow(); };

            FormClosing += OnFormClosing;
            AcceptButton = _btnMount;

            _watch = new System.Windows.Forms.Timer();
            _watch.Interval = 6000;
            _watch.Tick += delegate { OnWatchTick(); };

            ResumeLayout(false);
        }

        private void LoadSettingsIntoUi()
        {
            _ip.Text = _settings.Ip;
            _port.Value = _settings.FtpPort;
            _path.Text = _settings.RemotePath.Length == 0 ? "/" : "/" + _settings.RemotePath;

            _drive.Items.Add("Automática (primeira livre)");
            for (char c = 'P'; c <= 'Z'; c++)
            {
                if (!MountController.DriveUsed(c)) _drive.Items.Add(c + ":");
            }
            _drive.Items.Add("---");
            for (char c = 'D'; c <= 'O'; c++)
            {
                if (!MountController.DriveUsed(c)) _drive.Items.Add(c + ":");
            }

            if (_settings.Drive == "auto" || _settings.Drive == "")
            {
                _drive.SelectedIndex = 0;
            }
            else
            {
                int idx = _drive.Items.IndexOf(_settings.Drive);
                _drive.SelectedIndex = idx >= 0 ? idx : 0;
            }

            if (_settings.AutoStart)
            {
                _chkAuto.Checked = true;
            }
        }

        // ==================================================================
        // Estados
        // ==================================================================
        private void SetState(bool mounted)
        {
            bool busy = _busy;
            bool editable = !busy && !mounted;

            _btnMount.Enabled = !busy && !mounted;
            _ip.Enabled = editable;
            _port.Enabled = editable;
            _path.Enabled = editable;
            _btnBrowse.Enabled = editable;
            _drive.Enabled = editable;
            _btnUnmount.Enabled = mounted && !busy;
            _lnkOpen.Enabled = mounted;
        }

        private void SetStatus(string text, Color color)
        {
            _status.Text = text;
            _status.ForeColor = color;
        }

        // ==================================================================
        // Acoes
        // ==================================================================
        private string CurrentRemotePath()
        {
            try
            {
                return MountController.NormalizePath(_path.Text);
            }
            catch
            {
                return "";
            }
        }

        private void SaveUiIntoSettings()
        {
            string ip = _ip.Text.Trim();
            if (ip.Length > 0) _settings.Ip = ip;
            _settings.FtpPort = (int)_port.Value;

            if (_drive.SelectedIndex <= 0 || (string)_drive.SelectedItem == "---")
                _settings.Drive = "auto";
            else
                _settings.Drive = (string)_drive.SelectedItem;

            _settings.RemotePath = CurrentRemotePath();
            _settings.Save();
        }

        private void OnAutoStartChanged()
        {
            _settings.AutoStart = _chkAuto.Checked;
            _settings.Save();
            _settings.ApplyAutoStart(Application.ExecutablePath);
            Log(_chkAuto.Checked
                ? "Vai montar automaticamente ao iniciar o Windows."
                : "Montagem automatica desativada.");
        }

        private void BrowseFolders()
        {
            string ip = _ip.Text.Trim();
            if (!IsValidIp(ip))
            {
                MessageBox.Show(this, "Informe um IP valido do PS5 antes de procurar as pastas.",
                    "Ps5FtpDrive", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            Cursor = Cursors.WaitCursor;
            try
            {
                using (FolderBrowser fb = new FolderBrowser(ip, (int)_port.Value, CurrentRemotePath()))
                {
                    Cursor = Cursors.Default;
                    if (fb.ShowDialog(this) == DialogResult.OK)
                    {
                        _path.Text = fb.SelectedPath.Length == 0 ? "/" : "/" + fb.SelectedPath;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Nao consegui abrir o navegador de pastas:\n\n" + ex.Message,
                    "Ps5FtpDrive", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        internal void BeginMount()
        {
            BeginMount(false);
        }

        internal void BeginMount(bool silent)
        {
            if (_busy) return;

            string ip = _ip.Text.Trim();
            if (!IsValidIp(ip))
            {
                MessageBox.Show(this, "Informe um IP valido do PS5 (ex.: 192.168.100.113).",
                    "Ps5FtpDrive", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _ip.Focus();
                return;
            }

            string remotePath;
            try
            {
                remotePath = MountController.NormalizePath(_path.Text);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Ps5FtpDrive",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _path.Focus();
                return;
            }

            SaveUiIntoSettings();

            _busy = true;
            SetState(false);
            SetStatus("Montando...", Color.FromArgb(200, 120, 0));
            Log("--- Montando " + ip + ":" + ((int)_port.Value).ToString(CultureInfo.InvariantCulture) +
                "  pasta: /" + remotePath);

            string drivePref = _settings.Drive;
            int port = _settings.FtpPort;

            Thread t = new Thread(delegate()
            {
                string error = null;
                string drive = null;
                try
                {
                    drive = _mount.Mount(ip, port, drivePref, remotePath, LogThreadSafe);
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                }

                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        _busy = false;
                        if (error == null)
                        {
                            string where = remotePath.Length == 0 ? "/" : "/" + remotePath;
                            SetStatus("Montado em " + drive + "   (" + where + ")",
                                Color.FromArgb(20, 130, 60));
                            SetState(true);
                            UpdateTray("PS5 " + where + " em " + drive);
                            _offline = false;
                            _wantMounted = true;
                            _watch.Start();
                            if (WindowState == FormWindowState.Minimized || Visible == false)
                            {
                                Balloon("PS5 montado", "Unidade " + drive + " pronta.");
                            }
                        }
                        else
                        {
                            SetStatus("Falha ao montar", Color.FromArgb(180, 40, 40));
                            SetState(false);
                            Log("ERRO: " + error.Replace("\n", " "));

                            if (silent)
                            {
                                _watch.Start();
                            }
                            else
                            {
                                MessageBox.Show(this, error, "Ps5FtpDrive",
                                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                            }
                        }
                    });
                }
                catch
                {
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        internal void BeginUnmount()
        {
            if (_busy) return;
            if (!_mount.IsMounted)
            {
                SetStatus("Desconectado", Color.Gray);
                return;
            }

            _busy = true;
            SetState(true);
            SetStatus("Desmontando...", Color.FromArgb(200, 120, 0));

            _wantMounted = false;
            _watch.Stop();
            _offline = false;

            Thread t = new Thread(delegate()
            {
                _mount.Unmount(LogThreadSafe);
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        _busy = false;
                        SetStatus("Desconectado", Color.Gray);
                        SetState(false);
                        UpdateTray("Ps5FtpDrive - desconectado");
                    });
                }
                catch
                {
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        internal void BeginAutoMount()
        {
            BeginMount(true);
        }

        // ==================================================================
        // Vigia: PS5 caiu / voltou
        // ==================================================================
        private void OnWatchTick()
        {
            if (_busy || _checking || !_wantMounted) return;

            _checking = true;
            bool rcloneAlive = _mount.ProcessRunning;

            ThreadPool.QueueUserWorkItem(delegate(object state)
            {
                bool up = _mount.IsHealthy(2500);
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        _checking = false;
                        OnWatchResult(up, rcloneAlive);
                    });
                }
                catch
                {
                    _checking = false;
                }
            });
        }

        private void OnWatchResult(bool ps5Up, bool rcloneAlive)
        {
            if (!_wantMounted) return;

            // PS5 fora do ar
            if (!ps5Up)
            {
                if (!_offline)
                {
                    _offline = true;
                    SetStatus("PS5 desconectado — aguardando voltar...", Color.FromArgb(200, 120, 0));
                    UpdateTray("PS5 offline - aguardando");
                    Log("O PS5 parou de responder. A unidade continua montada e volta sozinha quando o console voltar.");
                }
                return;
            }

            // PS5 respondeu
            if (_offline)
            {
                _offline = false;
                Log("PS5 respondeu de novo. Atualizando a unidade...");
                SetStatus("Reconectando...", Color.FromArgb(200, 120, 0));
                ThreadPool.QueueUserWorkItem(delegate(object state)
                {
                    bool ok = false;
                    if (rcloneAlive) ok = _mount.RefreshVfs();
                    try
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            if (!_wantMounted) return;
                            if (ok || _mount.ProcessRunning)
                            {
                                string where = _settings.RemotePath.Length == 0
                                    ? "/" : "/" + _settings.RemotePath;
                                SetStatus("Montado em " + _mount.Drive + "   (" + where + ")",
                                    Color.FromArgb(20, 130, 60));
                                UpdateTray("PS5 " + where + " em " + _mount.Drive);
                                Log("Conexao restabelecida.");
                                if (WindowState == FormWindowState.Minimized || Visible == false)
                                {
                                    Balloon("PS5 voltou", "A unidade " + _mount.Drive + " esta disponivel de novo.");
                                }
                            }
                        });
                    }
                    catch
                    {
                    }
                });
            }

            // o processo do rclone morreu (ou nunca subiu): refaz o mount
            if (!rcloneAlive && !_mount.ProcessRunning && !_busy &&
                (DateTime.Now - _lastRemount).TotalSeconds > 12)
            {
                _lastRemount = DateTime.Now;
                Log("Remontando a unidade...");
                SetStatus("Remontando...", Color.FromArgb(200, 120, 0));
                BeginMount(true);
            }
        }

        private void OpenDrive()
        {
            if (!_mount.IsMounted) return;
            try
            {
                Process.Start("explorer.exe", "\"" + _mount.Drive + "\\\"");
            }
            catch (Exception ex)
            {
                Log("Nao consegui abrir a pasta: " + ex.Message);
            }
        }

        private void UpdateTray(string text)
        {
            if (text.Length > 63) text = text.Substring(0, 63);
            _tray.Text = text;
        }

        private void Balloon(string title, string text)
        {
            if (_balloonShown) return;
            _balloonShown = true;
            try
            {
                _tray.ShowBalloonTip(3000, title, text, ToolTipIcon.Info);
            }
            catch
            {
            }
        }

        // ==================================================================
        // Janela / bandeja
        // ==================================================================
        internal void ShowWindow()
        {
            ShowInTaskbar = true;
            Opacity = 1;
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (_exiting) return;

            if (e.CloseReason == CloseReason.WindowsShutDown || e.CloseReason == CloseReason.TaskManagerClosing)
            {
                _exiting = true;
                _mount.Unmount(delegate { });
                return;
            }

            if (_mount.IsMounted && !_busy)
            {
                // fecha para a bandeja: a unidade continua montada
                e.Cancel = true;
                Hide();
                ShowInTaskbar = false;
                Balloon("Ainda rodando", "A unidade continua montada. Use o icone na bandeja para desconectar.");
                return;
            }

            _exiting = true;
            _mount.Unmount(delegate { });
            _tray.Visible = false;
        }

        internal void ExitApp()
        {
            _exiting = true;
            _wantMounted = false;
            if (_watch != null) _watch.Stop();
            if (_mount.IsMounted) _mount.Unmount(LogThreadSafe);
            _tray.Visible = false;
            Close();
        }

        // ==================================================================
        // Log
        // ==================================================================
        private void LogThreadSafe(string message)
        {
            try
            {
                BeginInvoke((MethodInvoker)delegate { Log(message); });
            }
            catch
            {
            }
        }

        private void Log(string message)
        {
            if (_log == null) return;
            string line = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + "  " + message;
            _log.AppendText(line + Environment.NewLine);

            if (_log.Lines.Length > 400)
            {
                string[] keep = new string[250];
                Array.Copy(_log.Lines, _log.Lines.Length - 250, keep, 0, 250);
                _log.Lines = keep;
            }

            try
            {
                string file = Path.Combine(Settings.Dir, "app.log");
                FileInfo fi = new FileInfo(file);
                if (fi.Exists && fi.Length > 512 * 1024) fi.Delete();
                File.AppendAllText(file,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "  " + message +
                    Environment.NewLine);
            }
            catch
            {
            }
        }

        private static bool IsValidIp(string text)
        {
            System.Net.IPAddress addr;
            if (!System.Net.IPAddress.TryParse(text, out addr)) return false;
            return addr.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork;
        }
    }
}

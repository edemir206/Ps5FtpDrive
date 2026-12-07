// MainForm.cs - interface do Ps5FtpDrive (en / pt-BR / es).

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
        private enum UiState { Idle, Mounting, Mounted, Unmounting, Offline, Failed }

        private readonly Settings _settings;
        private readonly MountController _mount = new MountController();
        private readonly bool _startHidden;

        private Label _lbIp;
        private Label _lbPort;
        private Label _lbPath;
        private Label _lbDrive;
        private Label _lbLang;
        private TextBox _ip;
        private NumericUpDown _port;
        private TextBox _path;
        private Button _btnBrowse;
        private ComboBox _drive;
        private ComboBox _lang;
        private Button _btnMount;
        private Button _btnUnmount;
        private LinkLabel _lnkOpen;
        private Label _status;
        private GroupBox _grpDetails;
        private TextBox _log;
        private CheckBox _chkAuto;
        private CheckBox _chkSafe;
        private NotifyIcon _tray;
        private ToolStripMenuItem _miOpen;
        private ToolStripMenuItem _miShow;
        private ToolStripMenuItem _miUnmount;
        private ToolStripMenuItem _miExit;
        private System.Windows.Forms.Timer _watch;

        private UiState _state = UiState.Idle;
        private bool _busy;
        private bool _exiting;
        private bool _balloonShown;
        private bool _checking;
        private bool _offline;
        private bool _wantMounted;
        private bool _applyingStrings;
        private DateTime _lastRemount = DateTime.MinValue;

        internal MainForm(Settings settings, bool startHidden)
        {
            _settings = settings;
            _startHidden = startHidden;

            BuildUi();
            LoadSettingsIntoUi();
            ApplyStrings();
            SetState(false);

            if (_startHidden)
            {
                ShowInTaskbar = false;
                WindowState = FormWindowState.Minimized;
                Opacity = 0;
                Log(Strings.S.LogStarted);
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
            ClientSize = new Size(548, 436);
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

            _lbIp = new Label();
            _lbIp.AutoSize = true;
            _lbIp.Location = new Point(16, 20);

            _ip = new TextBox();
            _ip.Location = new Point(120, 17);
            _ip.Width = 170;

            _lbPort = new Label();
            _lbPort.AutoSize = true;
            _lbPort.Location = new Point(306, 20);

            _port = new NumericUpDown();
            _port.Location = new Point(356, 17);
            _port.Width = 74;
            _port.Minimum = 1;
            _port.Maximum = 65535;

            _lbPath = new Label();
            _lbPath.AutoSize = true;
            _lbPath.Location = new Point(16, 55);

            _path = new TextBox();
            _path.Location = new Point(120, 52);
            _path.Width = 300;

            _btnBrowse = new Button();
            _btnBrowse.Location = new Point(426, 50);
            _btnBrowse.Size = new Size(106, 26);
            _btnBrowse.FlatStyle = FlatStyle.System;
            _btnBrowse.Click += delegate { BrowseFolders(); };

            ToolTip tip = new ToolTip();
            tip.SetToolTip(_path, Strings.S.PathTip);

            _lbDrive = new Label();
            _lbDrive.AutoSize = true;
            _lbDrive.Location = new Point(16, 90);

            _drive = new ComboBox();
            _drive.DropDownStyle = ComboBoxStyle.DropDownList;
            _drive.Location = new Point(120, 87);
            _drive.Width = 170;

            _lbLang = new Label();
            _lbLang.AutoSize = true;
            _lbLang.Location = new Point(300, 90);

            _lang = new ComboBox();
            _lang.DropDownStyle = ComboBoxStyle.DropDownList;
            _lang.Location = new Point(372, 87);
            _lang.Width = 160;

            _btnMount = new Button();
            _btnMount.Location = new Point(16, 128);
            _btnMount.Size = new Size(150, 38);
            _btnMount.FlatStyle = FlatStyle.System;
            _btnMount.Click += delegate { BeginMount(false); };

            _btnUnmount = new Button();
            _btnUnmount.Location = new Point(176, 128);
            _btnUnmount.Size = new Size(110, 38);
            _btnUnmount.FlatStyle = FlatStyle.System;
            _btnUnmount.Click += delegate { BeginUnmount(); };

            _lnkOpen = new LinkLabel();
            _lnkOpen.AutoSize = true;
            _lnkOpen.Location = new Point(304, 139);
            _lnkOpen.LinkClicked += delegate { OpenDrive(); };

            _status = new Label();
            _status.Location = new Point(16, 178);
            _status.Size = new Size(516, 40);
            _status.Font = new Font("Segoe UI", 10F, FontStyle.Bold);

            _grpDetails = new GroupBox();
            _grpDetails.Location = new Point(16, 222);
            _grpDetails.Size = new Size(516, 158);

            _log = new TextBox();
            _log.Multiline = true;
            _log.ReadOnly = true;
            _log.ScrollBars = ScrollBars.Vertical;
            _log.BackColor = Color.White;
            _log.Font = new Font("Consolas", 8.25F);
            _log.Location = new Point(10, 20);
            _log.Size = new Size(496, 128);
            _grpDetails.Controls.Add(_log);

            _chkAuto = new CheckBox();
            _chkAuto.AutoSize = true;
            _chkAuto.Location = new Point(16, 386);
            _chkAuto.CheckedChanged += delegate { OnAutoStartChanged(); };

            _chkSafe = new CheckBox();
            _chkSafe.AutoSize = true;
            _chkSafe.Location = new Point(16, 410);
            new ToolTip().SetToolTip(_chkSafe, Strings.S.SafeTip);

            Controls.Add(_lbIp);
            Controls.Add(_ip);
            Controls.Add(_lbPort);
            Controls.Add(_port);
            Controls.Add(_lbPath);
            Controls.Add(_path);
            Controls.Add(_btnBrowse);
            Controls.Add(_lbDrive);
            Controls.Add(_drive);
            Controls.Add(_lbLang);
            Controls.Add(_lang);
            Controls.Add(_btnMount);
            Controls.Add(_btnUnmount);
            Controls.Add(_lnkOpen);
            Controls.Add(_status);
            Controls.Add(_grpDetails);
            Controls.Add(_chkAuto);
            Controls.Add(_chkSafe);

            _tray = new NotifyIcon();
            _tray.Text = "Ps5FtpDrive";
            _tray.Visible = true;
            try { _tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            ContextMenuStrip menu = new ContextMenuStrip();
            _miOpen = new ToolStripMenuItem();
            _miOpen.Click += delegate { OpenDrive(); };
            _miShow = new ToolStripMenuItem();
            _miShow.Click += delegate { ShowWindow(); };
            _miUnmount = new ToolStripMenuItem();
            _miUnmount.Click += delegate { BeginUnmount(); };
            _miExit = new ToolStripMenuItem();
            _miExit.Click += delegate { ExitApp(); };

            menu.Items.Add(_miOpen);
            menu.Items.Add(_miShow);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_miUnmount);
            menu.Items.Add(_miExit);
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

            _drive.Items.Add("AUTO");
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

            _lang.Items.Add("AUTO");
            _lang.Items.Add("English");
            _lang.Items.Add("Português (BR)");
            _lang.Items.Add("Español");

            string code = Strings.Code;
            if (code == "pt") _lang.SelectedIndex = 2;
            else if (code == "es") _lang.SelectedIndex = 3;
            else if (code == "en") _lang.SelectedIndex = 1;
            else _lang.SelectedIndex = 0;

            if (_settings.AutoStart) _chkAuto.Checked = true;
            _chkSafe.Checked = _settings.SafeMode;
            _chkSafe.CheckedChanged += delegate
            {
                _settings.SafeMode = _chkSafe.Checked;
                _settings.Save();
            };

            _lang.SelectedIndexChanged += delegate { OnLanguageChanged(); };
        }

        /// <summary>Aplica os textos do idioma atual (sem recriar controles).</summary>
        private void ApplyStrings()
        {
            _applyingStrings = true;
            try
            {
                _lbIp.Text = Strings.S.IpLabel;
                _lbPort.Text = Strings.S.PortLabel;
                _lbPath.Text = Strings.S.PathLabel;
                _btnBrowse.Text = Strings.S.Browse;
                _lbDrive.Text = Strings.S.DriveLabel;
                _lbLang.Text = Strings.S.LangLabel;
                _btnMount.Text = Strings.S.Mount;
                _btnUnmount.Text = Strings.S.Unmount;
                _lnkOpen.Text = Strings.S.OpenFolder;
                _grpDetails.Text = Strings.S.Details;
                _chkAuto.Text = Strings.S.AutoStartCheck;
                _chkSafe.Text = Strings.S.SafeCheck;

                _miOpen.Text = Strings.S.TrayOpen;
                _miShow.Text = Strings.S.TrayShow;
                _miUnmount.Text = Strings.S.TrayUnmount;
                _miExit.Text = Strings.S.TrayExit;

                int driveSel = _drive.SelectedIndex;
                _drive.Items[0] = Strings.S.Auto;
                _drive.SelectedIndex = driveSel;

                int langSel = _lang.SelectedIndex;
                _lang.Items[0] = Strings.S.AutoLang;
                _lang.SelectedIndex = langSel;

                RefreshStatus();
            }
            finally
            {
                _applyingStrings = false;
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
            _chkSafe.Enabled = editable;
            _btnUnmount.Enabled = mounted && !busy;
            _lnkOpen.Enabled = mounted;
        }

        private void RefreshStatus()
        {
            switch (_state)
            {
                case UiState.Mounting:
                    _status.ForeColor = Color.FromArgb(200, 120, 0);
                    _status.Text = Strings.S.Mounting;
                    break;
                case UiState.Unmounting:
                    _status.ForeColor = Color.FromArgb(200, 120, 0);
                    _status.Text = Strings.S.Unmounting;
                    break;
                case UiState.Mounted:
                    _status.ForeColor = Color.FromArgb(20, 130, 60);
                    _status.Text = string.Format(Strings.S.MountedAt,
                        _mount.Drive ?? "", FolderLabel());
                    break;
                case UiState.Offline:
                    _status.ForeColor = Color.FromArgb(200, 120, 0);
                    _status.Text = Strings.S.WaitingPs5;
                    break;
                case UiState.Failed:
                    _status.ForeColor = Color.FromArgb(180, 40, 40);
                    _status.Text = Strings.S.MountFailed;
                    break;
                default:
                    _status.ForeColor = Color.Gray;
                    _status.Text = Strings.S.Disconnected;
                    break;
            }
        }

        private void SetStateLabel(UiState s)
        {
            _state = s;
            RefreshStatus();
        }

        private string FolderLabel()
        {
            string p = _settings.RemotePath;
            return p.Length == 0 ? "/" : "/" + p;
        }

        private void OnLanguageChanged()
        {
            if (_applyingStrings) return;
            if (_lang.SelectedIndex < 0) return;

            string code = _lang.SelectedIndex == 2 ? "pt"
                        : _lang.SelectedIndex == 3 ? "es"
                        : _lang.SelectedIndex == 1 ? "en"
                        : "";

            _settings.Lang = code;
            _settings.Save();
            Strings.Set(string.IsNullOrEmpty(code) ? Strings.Detect() : code);
            ApplyStrings();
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
            Log(_chkAuto.Checked ? Strings.S.LogAutoOn : Strings.S.LogAutoOff);
        }

        private void BrowseFolders()
        {
            string ip = _ip.Text.Trim();
            if (!IsValidIp(ip))
            {
                MessageBox.Show(this, Strings.S.InvalidIpBrowse, "Ps5FtpDrive",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            Cursor = Cursors.WaitCursor;
            try
            {
                using (FolderBrowser fb = new FolderBrowser(ip, (int)_port.Value, CurrentRemotePath(), _settings.SafeMode))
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
                MessageBox.Show(this, Strings.S.BrowseOpenError + "\n\n" + ex.Message, "Ps5FtpDrive",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                MessageBox.Show(this, Strings.S.InvalidIp, "Ps5FtpDrive",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
            SetStateLabel(UiState.Mounting);
            Log(string.Format(Strings.S.LogMounting, ip,
                ((int)_port.Value).ToString(CultureInfo.InvariantCulture),
                remotePath.Length == 0 ? "/" : "/" + remotePath));

            string drivePref = _settings.Drive;
            int port = _settings.FtpPort;

            Thread t = new Thread(delegate()
            {
                string error = null;
                string drive = null;
                try
                {
                    drive = _mount.Mount(ip, port, drivePref, remotePath, _settings.SafeMode, LogThreadSafe);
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
                            SetState(true);
                            SetStateLabel(UiState.Mounted);
                            UpdateTray(string.Format(Strings.S.TrayConnected, FolderLabel(), drive));
                            _offline = false;
                            _wantMounted = true;
                            _watch.Start();
                            if (WindowState == FormWindowState.Minimized || Visible == false)
                            {
                                Balloon(Strings.S.BalMountedTitle, string.Format(Strings.S.BalMountedText, drive));
                            }
                        }
                        else
                        {
                            SetStateLabel(UiState.Failed);
                            SetState(false);
                            Log(Strings.S.LogError + error.Replace("\n", " "));

                            if (silent) _watch.Start();
                            else MessageBox.Show(this, error, "Ps5FtpDrive",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                SetStateLabel(UiState.Idle);
                return;
            }

            _busy = true;
            SetState(true);
            SetStateLabel(UiState.Unmounting);

            _wantMounted = false;
            _watch.Stop();
            _offline = false;

            Thread t = new Thread(delegate()
            {
                try
                {
                    _mount.Unmount(LogThreadSafe);
                }
                finally
                {
                    try
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            _busy = false;
                            SetState(false);
                            SetStateLabel(UiState.Idle);
                            UpdateTray(Strings.S.TrayIdle);
                        });
                    }
                    catch
                    {
                    }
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

            if (!ps5Up)
            {
                if (!_offline)
                {
                    _offline = true;
                    SetStateLabel(UiState.Offline);
                    UpdateTray(Strings.S.TrayOffline);
                    Log(Strings.S.LogPs5Lost);
                }
                return;
            }

            if (_offline)
            {
                _offline = false;
                Log(Strings.S.LogPs5Back);
                SetStateLabel(UiState.Mounting);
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
                                SetStateLabel(UiState.Mounted);
                                UpdateTray(string.Format(Strings.S.TrayConnected, FolderLabel(), _mount.Drive));
                                Log(Strings.S.LogReconnected);
                                if (WindowState == FormWindowState.Minimized || Visible == false)
                                {
                                    Balloon(Strings.S.BalBackTitle,
                                        string.Format(Strings.S.BalBackText, _mount.Drive));
                                }
                            }
                        });
                    }
                    catch
                    {
                    }
                });
            }

            if (!rcloneAlive && !_mount.ProcessRunning && !_busy &&
                (DateTime.Now - _lastRemount).TotalSeconds > 12)
            {
                _lastRemount = DateTime.Now;
                Log(Strings.S.LogRemounting);
                SetStateLabel(UiState.Mounting);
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
                Log(Strings.S.LogOpenFail + ex.Message);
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
                e.Cancel = true;
                Hide();
                ShowInTaskbar = false;
                Balloon(Strings.S.BalStillTitle, Strings.S.BalStillText);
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

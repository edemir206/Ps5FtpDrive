// FolderBrowser.cs - navegador de pastas do PS5.
//
// Para listar diretorios usamos o proprio rclone, mas sempre atraves do proxy
// interno (mesma porta livre). O proxy fica de pe apenas enquanto o dialogo
// esta aberto e usa um arquivo de configuracao temporario, para nao mexer na
// configuracao da montagem.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Ps5FtpDrive
{
    /// <summary>Lista diretorios remotos via rclone + proxy interno.</summary>
    internal sealed class RemoteLister : IDisposable
    {
        private readonly FtpProxy _proxy;
        private readonly string _conf;

        public RemoteLister(string ip, int ftpPort)
        {
            _proxy = FtpProxy.Start(ip, ftpPort, Settings.ProxyLog);
            _conf = Path.Combine(Settings.Dir, "browse.conf");
            MountController.WriteConf(_conf, _proxy.LocalPort);
        }

        /// <summary>Devolve os subdiretorios de path (ex.: "data/homebrew").</summary>
        public string[] ListDirs(string path)
        {
            string remote = "ps5:" + path;
            ProcessStartInfo psi = new ProcessStartInfo(Settings.RcloneExe,
                "lsf \"" + remote + "\" --dirs-only --max-depth 1 --config \"" + _conf + "\"");
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;

            using (Process p = Process.Start(psi))
            {
                string stdout = p.StandardOutput.ReadToEnd();
                string stderr = p.StandardError.ReadToEnd();
                if (!p.WaitForExit(25000))
                {
                    try { p.Kill(); } catch { }
                    throw new Exception(Strings.S.ErrTimeoutList + " (" + path + ")");
                }
                if (p.ExitCode != 0)
                {
                    string msg = stderr.Trim();
                    if (msg.Length == 0) msg = "Folder not accessible.";
                    throw new Exception(msg);
                }

                List<string> dirs = new List<string>();
                foreach (string raw in stdout.Split('\n'))
                {
                    string line = raw.Trim().TrimEnd('/');
                    if (line.Length == 0) continue;
                    dirs.Add(line);
                }
                dirs.Sort(StringComparer.OrdinalIgnoreCase);
                return dirs.ToArray();
            }
        }

        public void Dispose()
        {
            try { File.Delete(_conf); } catch { }
            _proxy.Dispose();
        }
    }

    /// <summary>Dialogo simples: lista subpastas, entra, volta e escolhe.</summary>
    internal sealed class FolderBrowser : Form
    {
        private readonly RemoteLister _lister;
        private readonly string _path;
        private readonly bool _safe;
        private readonly ListBox _list;
        private readonly Label _lblPath;
        private readonly Button _btnOk;
        private string _current;
        private bool _loading;

        public string SelectedPath { get; private set; }

        public FolderBrowser(string ip, int ftpPort, string startPath, bool safeMode)
        {
            _safe = safeMode;

            // nunca comeca dentro de uma pasta protegida
            string blocked;
            if (safeMode && Protection.IsProtected(startPath, out blocked)) startPath = "";
            _path = startPath ?? "";
            _lister = new RemoteLister(ip, ftpPort);

            Text = Strings.S.BrowseTitle;
            ClientSize = new Size(430, 370);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9F);
            ShowInTaskbar = false;

            Label lbl = new Label();
            lbl.Text = Strings.S.PathLabel;
            lbl.AutoSize = true;
            lbl.Location = new Point(14, 14);
            Controls.Add(lbl);

            _lblPath = new Label();
            _lblPath.AutoSize = false;
            _lblPath.Size = new Size(402, 18);
            _lblPath.Location = new Point(14, 32);
            _lblPath.Font = new Font("Consolas", 9F, FontStyle.Bold);
            Controls.Add(_lblPath);

            _list = new ListBox();
            _list.Location = new Point(14, 56);
            _list.Size = new Size(402, 250);
            _list.IntegralHeight = false;
            _list.DoubleClick += delegate { EnterSelected(); };
            _list.KeyDown += OnListKeyDown;
            Controls.Add(_list);

            _btnOk = new Button();
            _btnOk.Text = Strings.S.BrowseSelect;
            _btnOk.Location = new Point(14, 316);
            _btnOk.Size = new Size(180, 32);
            _btnOk.FlatStyle = FlatStyle.System;
            _btnOk.Click += delegate { Accept(); };
            Controls.Add(_btnOk);

            Button cancel = new Button();
            cancel.Text = Strings.S.BrowseCancel;
            cancel.Location = new Point(316, 316);
            cancel.Size = new Size(100, 32);
            cancel.FlatStyle = FlatStyle.System;
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);

            AcceptButton = _btnOk;
            CancelButton = cancel;

            _current = _path;
            Load += delegate { LoadDir(_path); };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _lister != null) _lister.Dispose();
            base.Dispose(disposing);
        }

        private void OnListKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Back && _current.Length > 0)
            {
                GoUp();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Enter)
            {
                EnterSelected();
                e.Handled = true;
            }
        }

        private void GoUp()
        {
            int slash = _current.LastIndexOf('/');
            string parent = slash > 0 ? _current.Substring(0, slash) : "";
            LoadDir(parent);
        }

        private void EnterSelected()
        {
            if (_list.SelectedIndex < 0) return;

            string item = (string)_list.SelectedItem;
            if (item == "..")
            {
                GoUp();
                return;
            }

            string next = _current.Length == 0 ? item : _current + "/" + item;
            LoadDir(next);
        }

        private void LoadDir(string path)
        {
            if (_loading) return;
            _loading = true;

            Cursor = Cursors.WaitCursor;
            _btnOk.Enabled = false;
            try
            {
                string[] dirs = _lister.ListDirs(path);
                if (_safe && path.Length == 0)
                {
                    List<string> visible = new List<string>();
                    foreach (string d in dirs)
                    {
                        if (!Protection.IsHiddenName(d)) visible.Add(d);
                    }
                    dirs = visible.ToArray();
                }

                _current = path;
                SelectedPath = path;
                _lblPath.Text = "/" + path;

                _list.BeginUpdate();
                _list.Items.Clear();
                if (path.Length > 0) _list.Items.Add("..");
                foreach (string d in dirs) _list.Items.Add(d);
                _list.EndUpdate();

                if (_list.Items.Count > (path.Length > 0 ? 1 : 0)) _list.SelectedIndex = path.Length > 0 ? 1 : 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, string.Format(Strings.S.BrowseReadError, path) + "\n\n" + ex.Message,
                    "Ps5FtpDrive", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                Cursor = Cursors.Default;
                _btnOk.Enabled = true;
                _loading = false;
            }
        }

        private void Accept()
        {
            SelectedPath = _current;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}

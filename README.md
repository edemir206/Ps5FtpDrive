# Ps5FtpDrive

**English** · [Português (BR)](README.pt-BR.md) · [Español](README.es.md)

**A single `Ps5FtpDrive.exe`: type the PS5 IP, pick a folder, click Mount — and it shows up as a network drive (`P:`) on Windows.**

<p align="center">
  <img src="docs/shot-en.png" alt="Ps5FtpDrive mounted on /data/homebrew" width="554" />
  <br/>
  <sub>details panel omitted in the capture</sub>
</p>

Open, edit and organize files straight in Notepad, VS Code or Explorer — no FTP client, no dragging files around. Mount the console root or **just one folder** (e.g. `/data`, `/data/homebrew`).

## Download

Get the latest `Ps5FtpDrive.exe` from **[Releases](../../releases/latest)**. It is a single ~33 MB file with everything inside — nothing to install, except WinFsp on first run, which the app installs itself.

## Usage

1. Double-click **`Ps5FtpDrive.exe`**.
2. Confirm the **PS5 IP** (e.g. `192.168.1.100`) and the port (`2121`).
3. In **Folder on PS5**, keep `/` for the root or type a folder — or click **Browse...** to walk the console folders.
4. Click **Mount**.

The drive letter (automatic = first free, starting at `P:`) opens right on the selected folder.

| To... | Do |
|---|---|
| Mount a single folder (`/data`, `/data/homebrew`…) | fill **Folder on PS5** and click **Mount** (the folder is checked first) |
| Explore the console | **Browse...** → double-click enters, `..` goes up, **Select this folder** confirms |
| Go back to the root | clear the field or type `/` |
| Change the IP | click **Unmount**, edit the field, **Mount** (the last setup is saved) |
| Disconnect | **Unmount** |
| Really quit | close the window while unmounted, or **Exit** on the tray icon |

Closing the window while mounted does **not** unmount: the app moves to the tray and keeps serving the drive. Running the EXE again just brings the window back.

## Language

The interface follows your Windows language — **English, Portuguese (Brazil) and Spanish** are built in (anything else falls back to English). You can also switch it live in the **Language** dropdown, which is remembered, or force it with `--lang en|pt|es`.

<p align="center">
  <img src="docs/shot-pt.png" alt="Interface em português" width="420" />
  &nbsp;&nbsp;
  <img src="docs/shot-es.png" alt="Interfaz en español" width="420" />
</p>

## First run

The EXE ships with everything:

- **rclone** (built in) — extracted to `%APPDATA%\Ps5FtpDrive\bin\rclone.exe` on first use;
- **WinFsp** (built in) — the driver that creates the drive. Windows asks for **administrator** (UAC) the first time. Once per machine.

After that: no dependencies, no installer, no Python. To use it on another machine, **copy the EXE alone**.

## If the PS5 turns off, sleeps or the network drops

The drive is **not** unmounted: the `P:` letter stays. What changes is that operations fail fast (8 s to connect, 30 s per read) instead of hanging for minutes — rclone's default used to be 1 minute per attempt.

The app checks the console every 6 seconds with a **real FTP check** (waits for the `220` banner through its internal translator), not just ping/TCP. That also covers a PS5 **in rest mode**, which sometimes accepts the TCP connection but answers nothing:

| Situation | What you see |
|---|---|
| Console off / in rest mode | orange status **"PS5 disconnected — waiting for it to come back..."**, tray reads `PS5 offline` |
| Console returns | **"Reconnecting..."** → clears the rclone cache → back to green **"Mounted at P: (/data/homebrew)"** |
| Mount process died | **"Remounting..."** and the drive comes back by itself |

After the console returns, press `F5` in Explorer (or reopen the folder) to refresh the listing — rclone's directory cache lasts 30 s.

**The one thing that does not recover by itself:** if the PS5 gets **another IP** (DHCP) after rebooting. Then it is **Unmount** → fix the IP → **Mount**. Tip: pin the console IP on your router.

## Options

- **Folder on PS5** — `/` (root) or any subfolder: `data`, `data/homebrew`, `user`, `data/PS5LM`… The path is normalized (accepts `\` or `/`, with or without leading slash) and **checked on the console before mounting** — if it does not exist, the app warns instead of creating an empty drive. The volume label becomes `PS5 <folder>`.
- **Drive** — "Automatic (first free)" or a specific letter.
- **Hide system folders** — default on. Hides the folders that can brick the console (see *Careful* below) from the drive and blocks mounting them directly. Persisted as `safe_mode=` in `settings.ini`.
- **Mount automatically when Windows starts** — writes an entry under `HKCU\...\Run` with `--autostart`. The app then mounts in the background at boot and stays in the tray.

Settings and logs live in **`%APPDATA%\Ps5FtpDrive`**:

```
settings.ini    IP, port, remote folder, drive, language, autostart
rclone.conf     written on each mount (points to the internal translator)
browse.conf     temporary, used only by the folder browser
mount.log       rclone log
proxy.log       corrections made by the FTP translator
app.log         application log
bin\rclone.exe  extracted from the EXE
```

## Why there is an "FTP translator" inside the app

The PS5 `ftpsrv.elf` answers `226` for `MKD`, `RMD`, `RNFR` and `RNTO`, but the FTP protocol requires `257` / `250` / `350` / `250` (and `250` for `DELE`). Every client reads that as a failure — on Windows it becomes:

> *"The request could not be performed because of an I/O device error."*

…even though the folder was created on the console.

The app runs a proxy **inside its own process**, on `127.0.0.1:<free port>`, talking to the PS5 and fixing only those reply codes (each fix is logged to `proxy.log`):

```
P:\  ->  rclone  ->  internal proxy (127.0.0.1)  ->  ftpsrv.elf  192.168.1.100:2121
```

Nothing is installed or modified on the PS5.

## Requirements

- Windows 10/11 (x64)
- PS5 turned on, on the same network, running the **`ftpsrv.elf`** payload on port 2121
- Administrator **once** (WinFsp installation)

## Legal notice

- This is an **unofficial** project, with no link, sponsorship or endorsement from Sony Interactive Entertainment.
- "PlayStation" and "PS5" are **trademarks** of Sony Interactive Entertainment Inc., used here only descriptively (compatibility).
- The project contains **no** Sony code, keys, firmware, SDK, exploits or any form of protection bypass. It only speaks **FTP** to the `ftpsrv.elf` that **you** already run on the console.
- There is no piracy feature of any kind: nothing here copies, decrypts or installs games.
- Own code under the **MIT** license (`LICENSE`); bundled dependencies (rclone and WinFsp) and their licenses are in `THIRD_PARTY_NOTICES.md`.

## ⚠️ Careful

The drive exposes the PS5 **root**. With **Hide system folders** on (the default), the dangerous ones do not even appear — they are excluded with rclone filters, and mounting one of them directly is refused with a warning:

`system`, `system_data`, `system_ex`, `system_tmp`, `preinst`, `preinst2`, `update`, `app_temp*`, `app_tmp`, `mnt`, `devlog`, `devbin`, `original_system_data`, `original_user`, `dev`, `host`, `host0`, `hostapp`

If you really need to reach one of them (e.g. to inspect something), uncheck **Hide system folders** — and know that a wrong write there can brick the console. Work in `\data`, `\user` and the homebrew/game folders. The protection is a safety net for the UI, not a security boundary.

## Troubleshooting

**"The PS5 did not respond at 192.168.x.x:2121"**
Console off, wrong IP, or `ftpsrv.elf` not running. Test in a browser: `ftp://192.168.1.100:2121/`.

**I/O error when creating a folder or renaming**
Check `%APPDATA%\Ps5FtpDrive\proxy.log`. It should show lines like `MKD: 226 Directory created -> 257 Directory created`. If the file does not exist, the proxy did not start — quit the app (tray → Exit) and open it again.

**UAC cancelled on first run**
WinFsp was not installed. Run it again and accept; or install manually from <https://winfsp.dev>.

**The drive got stuck after rebooting the PS5**
Unmount and mount again. As a last resort restart Windows (WinFsp releases the mount point).

**Antivirus complains about the EXE**
It is a .NET executable built from the source in `src\`, with two legitimate binaries embedded (rclone and the WinFsp installer). You can rebuild it yourself — the sources are here.

**Start over**
Tray → Exit, delete `%APPDATA%\Ps5FtpDrive` and open the EXE again.

## Building from source

Only **.NET Framework 4.x** is required (the `csc.exe` already present in Windows).

```bat
build.bat
```

The script downloads rclone and the WinFsp installer once into `vendor\`, then produces `Ps5FtpDrive.exe` (~33 MB) with both embedded, plus icon and manifest.

Releases are built automatically: pushing a `v*` tag triggers the GitHub Actions workflow in `.github/workflows/release.yml`, which compiles the EXE on a Windows runner and attaches it to the release.

```
Ps5FtpDrive\
├─ Ps5FtpDrive.exe          the app (everything inside)
├─ build.bat / build.ps1    build
├─ src\
│  ├─ Program.cs            entry point, single instance, --lang
│  ├─ MainForm.cs           WinForms UI and tray
│  ├─ FolderBrowser.cs      PS5 folder browser
│  ├─ MountController.cs    proxy -> rclone -> drive
│  ├─ FtpProxy.cs           ftpsrv reply translator
│  ├─ Strings.cs            en / pt-BR / es texts
│  ├─ Deps.cs               extracts rclone / installs WinFsp
│  ├─ Settings.cs           preferences and autostart
│  └─ JobObject.cs          rclone dies with the app
├─ assets\                  icon and manifest
├─ docs\                    screenshots
└─ vendor\                  rclone.zip + winfsp.msi (fetched at build time)
```

## Uninstall

1. Unmount.
2. Delete `Ps5FtpDrive.exe` and the shortcut.
3. Delete `%APPDATA%\Ps5FtpDrive`.
4. Optional: uninstall **WinFsp** and **rclone** from Settings → Apps.

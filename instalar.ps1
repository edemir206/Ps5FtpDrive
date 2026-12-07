# instalar.ps1 - prepara a maquina para o Ps5FtpDrive.
#
# Instala/baixa o que falta, compila o tradutor FTP, gera o rclone.conf,
# cria os atalhos e testa a conexao com o PS5.
#
# Rode atraves do instalar.cmd (ele pede elevacao quando necessario).

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$root = $PSScriptRoot
$bin  = Join-Path $root 'bin'
$logs = Join-Path $root 'logs'

function Write-Step($msg) { Write-Host ""; Write-Host "== $msg" -ForegroundColor Cyan }
function Write-Ok($msg)   { Write-Host "   [ok] $msg" -ForegroundColor Green }
function Write-Warn2($msg){ Write-Host "   [!]  $msg" -ForegroundColor Yellow }
function Write-Err($msg)  { Write-Host "   [x]  $msg" -ForegroundColor Red }

# ---------------------------------------------------------------------------
# config.ini
# ---------------------------------------------------------------------------
$cfg = @{ ps5_ip = '192.168.100.113'; ps5_port = '2121'; drive = 'P:'; proxy_port = '2122' }
$cfgPath = Join-Path $root 'config.ini'
if (Test-Path $cfgPath) {
    foreach ($line in Get-Content $cfgPath) {
        $t = $line.Trim()
        if ($t -eq '' -or $t.StartsWith(';') -or -not $t.Contains('=')) { continue }
        $i = $t.IndexOf('=')
        $k = $t.Substring(0, $i).Trim().ToLower()
        $v = $t.Substring($i + 1).Trim()
        if ($cfg.ContainsKey($k)) { $cfg[$k] = $v }
    }
}

$ps5Ip     = $cfg['ps5_ip']
$ps5Port   = $cfg['ps5_port']
$drive     = $cfg['drive']
$proxyPort = $cfg['proxy_port']
$driveName = $drive.Replace(':', '')

Write-Host ""
Write-Host "  Ps5FtpDrive - instalacao" -ForegroundColor White
Write-Host "  PS5: $ps5Ip`:$ps5Port   unidade: $drive   proxy local: 127.0.0.1:$proxyPort"

$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole(
    [Security.Principal.WindowsBuiltInRole]::Administrator)

New-Item -ItemType Directory -Force -Path $bin, $logs | Out-Null

# ---------------------------------------------------------------------------
# 1) WinFsp (necessario para criar a unidade)
# ---------------------------------------------------------------------------
Write-Step "WinFsp (driver de sistema de arquivos)"

$winfspDll = @(
    "${env:ProgramFiles(x86)}\WinFsp\bin\winfsp-x64.dll",
    "$env:ProgramFiles\WinFsp\bin\winfsp-x64.dll"
) | Where-Object { Test-Path $_ } | Select-Object -First 1

if ($winfspDll) {
    Write-Ok "ja instalado"
} else {
    if (-not $isAdmin) {
        Write-Err "nao instalado e esta janela nao tem permissao de administrador."
        Write-Host "        Rode instalar.cmd como administrador." -ForegroundColor Yellow
        exit 1
    }

    $installed = $false
    $winget = Get-Command winget -ErrorAction SilentlyContinue
    if ($winget) {
        Write-Host "   baixando via winget (pode demorar)..."
        & winget install --id WinFsp.WinFsp -e --silent `
            --accept-package-agreements --accept-source-agreements | Out-Null
        if ($LASTEXITCODE -eq 0) { $installed = $true }
    }

    if (-not $installed) {
        Write-Host "   baixando o instalador do GitHub..."
        $rel = Invoke-RestMethod -Uri 'https://api.github.com/repos/winfsp/winfsp/releases/latest' `
                                 -Headers @{ 'User-Agent' = 'Ps5FtpDrive' }
        $asset = $rel.assets | Where-Object { $_.name -like '*.msi' } | Select-Object -First 1
        if (-not $asset) { Write-Err "nao encontrei o instalador do WinFsp."; exit 1 }

        $msi = Join-Path $env:TEMP $asset.name
        Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $msi
        $p = Start-Process msiexec.exe -ArgumentList "/i `"$msi`" /qn /norestart" -Wait -PassThru
        if ($p.ExitCode -ne 0 -and $p.ExitCode -ne 3010) {
            Write-Err "falha ao instalar o WinFsp (codigo $($p.ExitCode))."
            exit 1
        }
        Remove-Item $msi -ErrorAction SilentlyContinue
        $installed = $true
    }
    Write-Ok "instalado"
}

# ---------------------------------------------------------------------------
# 2) rclone
# ---------------------------------------------------------------------------
Write-Step "rclone"

$rclonePath = Join-Path $bin 'rclone.exe'
if (Test-Path $rclonePath) {
    Write-Ok "ja existe em bin\rclone.exe"
} else {
    $found = Get-Command rclone -ErrorAction SilentlyContinue
    if ($found) {
        Copy-Item $found.Source $rclonePath -Force
        Write-Ok "copiado do PATH"
    } else {
        $arch = switch ($env:PROCESSOR_ARCHITECTURE) {
            'AMD64' { 'amd64' }
            'ARM64' { 'arm64' }
            default { '386' }
        }
        $zip = Join-Path $env:TEMP 'rclone-ps5.zip'
        $dir = Join-Path $env:TEMP 'rclone-ps5'
        Write-Host "   baixando rclone ($arch)..."
        Invoke-WebRequest -Uri "https://downloads.rclone.org/rclone-current-windows-$arch.zip" -OutFile $zip
        if (Test-Path $dir) { Remove-Item $dir -Recurse -Force }
        Expand-Archive -Path $zip -DestinationPath $dir -Force
        $exe = Get-ChildItem $dir -Recurse -Filter 'rclone.exe' | Select-Object -First 1
        if (-not $exe) { Write-Err "rclone.exe nao encontrado no pacote."; exit 1 }
        Copy-Item $exe.FullName $rclonePath -Force
        Remove-Item $zip, $dir -Recurse -Force -ErrorAction SilentlyContinue
        Write-Ok "baixado"
    }
}

# ---------------------------------------------------------------------------
# 3) tradutor FTP (proxy)
# ---------------------------------------------------------------------------
Write-Step "tradutor de respostas FTP"
& (Join-Path $root 'build.ps1')
if ($LASTEXITCODE -ne 0) { exit 1 }

# ---------------------------------------------------------------------------
# 4) configuracao do rclone (fica dentro do projeto, nada global)
# ---------------------------------------------------------------------------
Write-Step "perfil do rclone"

$confPath = Join-Path $root 'rclone.conf'
# "pass" precisa existir e estar no formato ofuscado do rclone, mesmo vazio:
# sem a chave, o rclone falha com "input too short when revealing password".
# O valor abaixo e o resultado de "rclone obscure ''" (senha anonima vazia).
$conf = @"
[ps5]
type = ftp
host = 127.0.0.1
port = $proxyPort
user = anonymous
pass = tV7oaJn3TlEblv82TS7qbA
"@
Set-Content -Path $confPath -Value $conf -Encoding ASCII
Write-Ok "rclone.conf aponta para o proxy local"

# ---------------------------------------------------------------------------
# 5) atalhos
# ---------------------------------------------------------------------------
Write-Step "atalhos"

$ws = New-Object -ComObject WScript.Shell
$desk = [Environment]::GetFolderPath('Desktop')
$startup = [Environment]::GetFolderPath('Startup')

$s1 = $ws.CreateShortcut((Join-Path $desk "PS5 ($driveName).lnk"))
$s1.TargetPath = 'wscript.exe'
$s1.Arguments = '"' + (Join-Path $root 'montar-ps5.vbs') + '"'
$s1.WorkingDirectory = $root
$s1.IconLocation = "$env:WINDIR\System32\imageres.dll,17"
$s1.Description = "Monta a raiz do PS5 na unidade $drive"
$s1.Save()

$s2 = $ws.CreateShortcut((Join-Path $desk 'Desmontar PS5.lnk'))
$s2.TargetPath = Join-Path $root 'desmontar-ps5.cmd'
$s2.WorkingDirectory = $root
$s2.IconLocation = "$env:WINDIR\System32\imageres.dll,18"
$s2.Description = "Desmonta a unidade $drive do PS5"
$s2.Save()

$s3 = $ws.CreateShortcut((Join-Path $startup 'PS5 auto.lnk'))
$s3.TargetPath = 'wscript.exe'
$s3.Arguments = '"' + (Join-Path $root 'auto-ps5.vbs') + '"'
$s3.WorkingDirectory = $root
$s3.Description = "Monta o PS5 automaticamente ao iniciar o Windows"
$s3.Save()

Write-Ok "Area de Trabalho: PS5 ($driveName) e Desmontar PS5"
Write-Ok "Iniciar: PS5 auto (remova esse atalho se nao quiser montar no boot)"

# ---------------------------------------------------------------------------
# 6) teste de conexao
# ---------------------------------------------------------------------------
Write-Step "teste de conexao com o PS5"

$ping = Test-Connection -ComputerName $ps5Ip -Count 1 -Quiet -ErrorAction SilentlyContinue
if (-not $ping) {
    Write-Warn2 "o PS5 nao respondeu ping em $ps5Ip - pulando o teste."
    Write-Host "         Ligue o PS5, rode o ftpsrv.elf e use o atalho 'PS5 ($driveName)'." -ForegroundColor Yellow
} else {
    $proxyExe = Join-Path $bin 'ps5-ftp-proxy.exe'
    $p = Start-Process -FilePath $proxyExe -ArgumentList @(
        '--host', $ps5Ip, '--port', $ps5Port,
        '--listen-port', $proxyPort,
        '--log', (Join-Path $logs 'ps5-proxy.log')
    ) -PassThru
    Start-Sleep -Seconds 2
    try {
        $out = & $rclonePath --config $confPath lsd ps5: --timeout 30s 2>&1
        if ($LASTEXITCODE -eq 0) {
            Write-Ok "conexao ok - raiz do PS5 lida com sucesso"
            $out | Select-Object -First 5 | ForEach-Object { Write-Host "        $_" -ForegroundColor DarkGray }
        } else {
            Write-Warn2 "nao consegui listar a raiz do PS5:"
            $out | Select-Object -First 3 | ForEach-Object { Write-Host "        $_" -ForegroundColor DarkGray }
        }
    } finally {
        Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue
    }
}

Write-Host ""
Write-Host "  Pronto." -ForegroundColor Green
Write-Host "  Use o atalho 'PS5 ($driveName)' na Area de Trabalho para montar a raiz do PS5 em $drive."
Write-Host "  Configuracao: config.ini   |   Logs: logs\"
Write-Host ""

# build.ps1 - compila o Ps5FtpDrive.exe (WinForms, .NET Framework, sem SDK).
#
# 1) baixa (uma vez) as dependencias para vendor\: rclone.zip e winfsp.msi
# 2) embute as duas no EXE, junto com o icone e o manifesto
#
# O EXE resultante e autossuficiente: funciona em outra maquina sem internet,
# na primeira execucao ele extrai o rclone e instala o WinFsp (UAC).

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$root   = Split-Path -Parent $MyInvocation.MyCommand.Path
$src    = Join-Path $root 'src'
$vendor = Join-Path $root 'vendor'
$out    = Join-Path $root 'Ps5FtpDrive.exe'

New-Item -ItemType Directory -Force -Path $vendor | Out-Null

$rcloneZip = Join-Path $vendor 'rclone.zip'
$winfspMsi = Join-Path $vendor 'winfsp.msi'

function Get-Rclone {
    if (Test-Path $rcloneZip) {
        $len = (Get-Item $rcloneZip).Length
        if ($len -gt 5MB) { return }
        Remove-Item $rcloneZip -Force
    }
    $arch = switch ($env:PROCESSOR_ARCHITECTURE) {
        'AMD64' { 'amd64' }
        'ARM64' { 'arm64' }
        default { '386' }
    }
    Write-Host "Baixando rclone ($arch) ..."
    Invoke-WebRequest -Uri "https://downloads.rclone.org/rclone-current-windows-$arch.zip" -OutFile $rcloneZip
    Write-Host ("  {0:N0} KB" -f ((Get-Item $rcloneZip).Length / 1KB)) -ForegroundColor DarkGray
}

function Get-WinFsp {
    if (Test-Path $winfspMsi) {
        $len = (Get-Item $winfspMsi).Length
        if ($len -gt 500KB) { return }
        Remove-Item $winfspMsi -Force
    }
    Write-Host "Baixando WinFsp ..."
    $rel = Invoke-RestMethod -Uri 'https://api.github.com/repos/winfsp/winfsp/releases/latest' `
                             -Headers @{ 'User-Agent' = 'Ps5FtpDrive' }
    $asset = $rel.assets | Where-Object { $_.name -like '*.msi' } | Select-Object -First 1
    if (-not $asset) { throw "Instalador do WinFsp nao encontrado." }
    Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $winfspMsi
    Write-Host ("  {0:N0} KB" -f ((Get-Item $winfspMsi).Length / 1KB)) -ForegroundColor DarkGray
}

Get-Rclone
Get-WinFsp

# ---------------------------------------------------------------------------
# compila
# ---------------------------------------------------------------------------
$csc = @(
    "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe",
    "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1

if (-not $csc) {
    Write-Host "[ERRO] csc.exe (.NET Framework 4.x) nao encontrado." -ForegroundColor Red
    exit 1
}

$sources = @(Get-ChildItem $src -Filter *.cs | ForEach-Object { $_.FullName })

Write-Host "Compilando..." -ForegroundColor Cyan

# Argumentos sem aspas embutidas: PowerShell 5.1 e 7 tratam aspas em comandos
# nativos de forma diferente (no 7 elas iriam literais para o csc).
$cscArgs = @(
    '/nologo'
    '/target:winexe'
    '/optimize+'
    '/platform:anycpu'
    "/win32icon:$root\assets\app.ico"
    "/win32manifest:$root\assets\app.manifest"
    "/resource:$rcloneZip,rclone.zip"
    "/resource:$winfspMsi,winfsp.msi"
    '/reference:System.dll'
    '/reference:System.Core.dll'
    '/reference:System.Drawing.dll'
    '/reference:System.Windows.Forms.dll'
    '/reference:System.IO.Compression.dll'
    '/reference:System.IO.Compression.FileSystem.dll'
    "/out:$out"
)

& $csc @cscArgs @sources

if ($LASTEXITCODE -ne 0 -or -not (Test-Path $out)) {
    Write-Host "[ERRO] falha na compilacao." -ForegroundColor Red
    exit 1
}

$info = Get-Item $out
Write-Host ("OK: {0} ({1:N1} MB)" -f $info.Name, ($info.Length / 1MB)) -ForegroundColor Green

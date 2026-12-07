# build.ps1 - compila o tradutor FTP (Ps5FtpProxy) usando o csc.exe do .NET Framework.
# Nao precisa de Visual Studio, .NET SDK nem Python: todo Windows ja tem o csc.

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$src  = Join-Path $root 'src\Ps5FtpProxy.cs'
$out  = Join-Path $root 'bin\ps5-ftp-proxy.exe'

$csc = @(
    "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe",
    "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1

if (-not $csc) {
    Write-Host "[ERRO] csc.exe (.NET Framework 4.x) nao encontrado." -ForegroundColor Red
    exit 1
}

New-Item -ItemType Directory -Force -Path (Split-Path $out) | Out-Null

Write-Host "Compilando $src ..."
& $csc /nologo /target:winexe /optimize+ /platform:anycpu `
    /out:"$out" `
    /reference:System.dll /reference:System.Core.dll `
    "$src"

if ($LASTEXITCODE -ne 0 -or -not (Test-Path $out)) {
    Write-Host "[ERRO] falha na compilacao." -ForegroundColor Red
    exit 1
}

$info = Get-Item $out
Write-Host ("OK: {0} ({1:N0} KB)" -f $info.Name, ($info.Length / 1KB)) -ForegroundColor Green

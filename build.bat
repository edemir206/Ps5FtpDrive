@echo off
rem Compila o tradutor FTP (src\Ps5FtpProxy.cs) para bin\ps5-ftp-proxy.exe
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1"
if errorlevel 1 (
    echo.
    echo Falha ao compilar o tradutor FTP.
    exit /b 1
)

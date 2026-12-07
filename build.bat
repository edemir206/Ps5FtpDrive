@echo off
rem Compila Ps5FtpDrive.exe (WinForms + rclone/WinFsp embutidos).
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1"
if errorlevel 1 (
    echo.
    echo Falha ao compilar o Ps5FtpDrive.
    exit /b 1
)

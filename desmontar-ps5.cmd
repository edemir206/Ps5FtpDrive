@echo off
setlocal enabledelayedexpansion
cd /d "%~dp0"
set "ROOT=%~dp0"
if "%ROOT:~-1%"=="\" set "ROOT=%ROOT:~0,-1%"

for /f "usebackq eol=; tokens=1,* delims==" %%A in ("%ROOT%\config.ini") do (
  if /i "%%A"=="drive"      set "DRIVE=%%B"
  if /i "%%A"=="proxy_port" set "PROXY_PORT=%%B"
)
if not defined DRIVE      set "DRIVE=P:"
if not defined PROXY_PORT set "PROXY_PORT=2122"

echo Desmontando %DRIVE% ...
if exist "%ROOT%\bin\rclone.exe" (
  "%ROOT%\bin\rclone.exe" rc mount/unmount mountPoint=%DRIVE% >nul 2>&1
)
ping -n 3 127.0.0.1 >nul
if exist %DRIVE%\ (
  taskkill /IM rclone.exe /F >nul 2>&1
  ping -n 2 127.0.0.1 >nul
)

echo Encerrando o tradutor FTP local ...
for /f "tokens=5" %%p in ('netstat -ano ^| findstr /c:"127.0.0.1:%PROXY_PORT%" ^| findstr /i "LISTENING"') do (
  taskkill /PID %%p /F >nul 2>&1
)

if exist %DRIVE%\ (
  echo [AVISO] %DRIVE% ainda existe. Feche os programas que estejam usando a unidade e rode de novo.
) else (
  echo Desmontado.
)
timeout /t 2 /nobreak >nul

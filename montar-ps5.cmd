@echo off
setlocal enabledelayedexpansion
cd /d "%~dp0"
set "ROOT=%~dp0"
if "%ROOT:~-1%"=="\" set "ROOT=%ROOT:~0,-1%"

rem ---------- config.ini ----------
for /f "usebackq eol=; tokens=1,* delims==" %%A in ("%ROOT%\config.ini") do (
  if /i "%%A"=="ps5_ip"     set "PS5_IP=%%B"
  if /i "%%A"=="ps5_port"   set "PS5_PORT=%%B"
  if /i "%%A"=="drive"      set "DRIVE=%%B"
  if /i "%%A"=="proxy_port" set "PROXY_PORT=%%B"
)
if not defined PS5_IP     set "PS5_IP=192.168.100.113"
if not defined PS5_PORT   set "PS5_PORT=2121"
if not defined DRIVE      set "DRIVE=P:"
if not defined PROXY_PORT set "PROXY_PORT=2122"

set "PROXY=%ROOT%\bin\ps5-ftp-proxy.exe"
set "RCLONE=%ROOT%\bin\rclone.exe"
set "RCLONECFG=%ROOT%\rclone.conf"

if not exist "%RCLONE%" (
  echo [ERRO] rclone nao encontrado em bin\. Rode instalar.cmd primeiro.
  if "%~1" neq "/auto" pause
  exit /b 1
)

rem ---------- 1) PS5 esta ligado? ----------
ping -n 1 -w 1500 %PS5_IP% >nul 2>&1
if errorlevel 1 (
  echo [ERRO] PS5 nao respondeu em %PS5_IP%.
  echo Verifique se ele esta ligado e se o ftpsrv.elf esta rodando na porta %PS5_PORT%.
  if "%~1" neq "/auto" pause
  exit /b 1
)

rem ---------- 2) compila o tradutor se necessario ----------
if not exist "%PROXY%" (
  powershell -NoProfile -ExecutionPolicy Bypass -File "%ROOT%\build.ps1" >nul 2>&1
)
if not exist "%PROXY%" (
  echo [ERRO] bin\ps5-ftp-proxy.exe nao existe e nao foi possivel compilar.
  if "%~1" neq "/auto" pause
  exit /b 1
)

rem ---------- 3) sobe o tradutor (se ainda nao estiver rodando) ----------
netstat -ano | findstr /c:"127.0.0.1:%PROXY_PORT%" | findstr /i "LISTENING" >nul 2>&1
if errorlevel 1 (
  start "" "%PROXY%" --host %PS5_IP% --port %PS5_PORT% --listen-port %PROXY_PORT% --log "%ROOT%\logs\ps5-proxy.log"
)

set /a _w=0
:waitproxy
netstat -ano | findstr /c:"127.0.0.1:%PROXY_PORT%" | findstr /i "LISTENING" >nul 2>&1
if not errorlevel 1 goto proxyup
set /a _w+=1
if %_w% geq 30 goto proxynofail
ping -n 1 -w 200 127.0.0.1 >nul
goto waitproxy

:proxynofail
echo [ERRO] o tradutor FTP nao subiu na porta %PROXY_PORT%.
if "%~1" neq "/auto" pause
exit /b 1

:proxyup
rem ---------- 4) ja esta montado? ----------
if exist %DRIVE%\ (
  echo A unidade %DRIVE% ja esta montada.
  if /i "%~1" neq "/auto" start "" explorer.exe %DRIVE%\
  exit /b 0
)

rem ---------- 5) monta a raiz do PS5 ----------
echo Montando a raiz do PS5 em %DRIVE% ... ^(deixe esta janela minimizada^)

"%RCLONE%" mount ps5: %DRIVE% ^
  --config "%RCLONECFG%" ^
  --network-mode ^
  --volname "PS5 ftpsrv" ^
  --links ^
  --vfs-cache-mode writes ^
  --vfs-cache-max-age 2h ^
  --vfs-write-back 2s ^
  --dir-cache-time 30s ^
  --attr-timeout 30s ^
  --transfers 2 ^
  --checkers 2 ^
  --buffer-size 16M ^
  --log-level INFO ^
  --log-file "%ROOT%\logs\ps5-mount.log"

echo.
echo Montagem encerrada.
if "%~1" neq "/auto" pause
exit /b 0

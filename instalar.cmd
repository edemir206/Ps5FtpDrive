@echo off
setlocal
cd /d "%~dp0"

rem WinFsp (driver) so precisa de administrador na primeira vez.
net session >nul 2>&1
if not errorlevel 1 goto instalar
if exist "%ProgramFiles(x86)%\WinFsp\bin\winfsp-x64.dll" goto instalar
if exist "%ProgramFiles%\WinFsp\bin\winfsp-x64.dll" goto instalar

echo Solicitando permissao de administrador...
powershell -NoProfile -Command "Start-Process -FilePath '%~f0' -Verb RunAs"
exit /b

:instalar
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0instalar.ps1"
if errorlevel 1 (
  echo.
  echo [ERRO] a instalacao falhou. Veja as mensagens acima.
  pause
  exit /b 1
)

pause

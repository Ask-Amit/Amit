@echo off
rem Check_My_Computer.cmd - double-click to SEE what Amit already has on this computer
rem and what is missing. It changes NOTHING and installs NOTHING.
setlocal
set "HERE=%~dp0"
if exist "%HERE%Install_Amit.ps1" (
  powershell -NoProfile -ExecutionPolicy Bypass -File "%HERE%Install_Amit.ps1" -Check
) else (
  powershell -NoProfile -ExecutionPolicy Bypass -Command "try { Invoke-WebRequest -UseBasicParsing -Uri 'https://raw.githubusercontent.com/Ask-Amit/Amit/main/AmitInstall/Install_Amit.ps1' -OutFile $env:TEMP\Install_Amit.ps1 } catch { Write-Host 'Could not download the checker. Check the internet connection.'; exit 1 }"
  if errorlevel 1 ( pause & exit /b 1 )
  powershell -NoProfile -ExecutionPolicy Bypass -File "%TEMP%\Install_Amit.ps1" -Check
)
echo.
pause

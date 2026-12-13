@echo off
rem Install_Amit.cmd - double-click to install Amit on this computer.
rem Uses the installer next to this file if there is one, otherwise downloads the current one from the Amit site.
setlocal
set "HERE=%~dp0"
if exist "%HERE%Install_Amit.ps1" (
  powershell -NoProfile -ExecutionPolicy Bypass -File "%HERE%Install_Amit.ps1" %*
) else (
  set "TMPPS=%TEMP%\Install_Amit.ps1"
  powershell -NoProfile -ExecutionPolicy Bypass -Command "try { Invoke-WebRequest -UseBasicParsing -Uri 'https://raw.githubusercontent.com/Ask-Amit/Amit/main/AmitInstall/Install_Amit.ps1' -OutFile $env:TEMP\Install_Amit.ps1 } catch { Write-Host 'Could not download the installer. Check the internet connection.'; exit 1 }"
  if errorlevel 1 ( pause & exit /b 1 )
  powershell -NoProfile -ExecutionPolicy Bypass -File "%TMPPS%" %*
)
echo.
pause

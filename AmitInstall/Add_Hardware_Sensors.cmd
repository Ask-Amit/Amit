@echo off
rem Add_Hardware_Sensors.cmd - double-click to ADD the optional hardware sensor reader (72 MB) for Computer Health.
rem It lets Amit read temperatures, fans and power. Everything already installed is left alone.
setlocal
set "HERE=%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%HERE%Install_Amit.ps1" -WithSensors
echo.
pause

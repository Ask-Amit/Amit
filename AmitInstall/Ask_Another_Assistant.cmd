@echo off
rem Ask_Another_Assistant.cmd - double-click: writes Amit_Install_For_AI.txt to your Desktop and copies it.
rem Paste it into any assistant you trust and ask it to explain and check the Amit install. Changes NOTHING on your computer.
setlocal
set "HERE=%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%HERE%Install_Amit.ps1" -ForAI
echo.
pause

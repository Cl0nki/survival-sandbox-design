@echo off
if exist "%~dp0Woodland.exe" (
  start "" "%~dp0Woodland.exe"
  exit /b 0
)
echo Woodland.exe fehlt im Projektstamm. Zuerst bauen mit Build.cmd oder tools\woodland.ps1 -Build
pause
exit /b 1

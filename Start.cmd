@echo off
setlocal EnableDelayedExpansion
set "BASE=%~dp0Game\Builds\Woodland"
set "FOLDER=Client"
if exist "%BASE%\active-client.txt" (
  set /p FOLDER=<"%BASE%\active-client.txt"
)
if /I not "!FOLDER!"=="PreviewClient" set "FOLDER=Client"
if not exist "%BASE%\!FOLDER!\Woodland.exe" (
  echo Client fehlt. Zuerst bauen mit tools\woodland.ps1 -Build oder tools\launcher.ps1
  pause
  exit /b 1
)
start "" "%BASE%\!FOLDER!\Woodland.exe"

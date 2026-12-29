@echo off
setlocal
set "UNITY=D:\Unity\6000.7.1f1\Editor\Unity.exe"
if not exist "%UNITY%" set "UNITY=C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe"
if exist "%~dp0Game\Assets\Resources\Animpic\Editor\RestoredAssetImport.cs" (
    echo Pruefe lokale Unity-Ressourcen...
    start "" /wait "%UNITY%" -batchmode -nographics -quit -projectPath "%~dp0Game" -executeMethod RestoredAssetImport.VerifyAndPrepare -logFile "%~dp0Game\AssetRestoreUnity.log"
    if errorlevel 1 (
        echo Asset-Pruefung fehlgeschlagen. Log: "%~dp0Game\AssetRestoreUnity.log"
        pause
        exit /b 1
    )
)
echo Baue Dedicated Server und Spielclient...
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\woodland.ps1" -Build
if errorlevel 1 (
    echo Build fehlgeschlagen. Logs unter "%~dp0Game\WoodlandServer.log" und "%~dp0Game\WoodlandClient.log" pruefen.
    pause
    exit /b 1
)
echo Server und Client gebaut. Zum Spielen Woodland.exe im Projektstamm oeffnen.
pause

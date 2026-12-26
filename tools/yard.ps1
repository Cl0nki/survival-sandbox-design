param(
    [switch]$ExportProps,
    [switch]$Build,
    [switch]$Capture,
    [switch]$Play,
    [string]$Unity = 'C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe',
    [string]$Blender = 'C:\Program Files\Blender Foundation\Blender 5.2\blender.exe'
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$game = Join-Path $root 'Game'
$player = Join-Path $game 'Builds\Windows\NexusYard.exe'

if ($ExportProps) {
    $source = Join-Path $root 'assets\POLY_LiteSurvivalCollection_Blender\POLY_LiteSurvivalCollection_Blender.blend'
    & $Blender --background --factory-startup --disable-autoexec $source --python-exit-code 1 --python "$PSScriptRoot\export_props.py"
    if ($LASTEXITCODE) { throw "Blender export failed ($LASTEXITCODE)" }
    $nature = Join-Path $root 'assets\POLY_NaturePack_Blender\BlenderData\Models'
    if (Test-Path $nature) {
        & $Blender --background --factory-startup --disable-autoexec --python-exit-code 1 --python "$PSScriptRoot\export_nature.py"
        if ($LASTEXITCODE) { throw "Nature export failed ($LASTEXITCODE)" }
    }
    $collection = Join-Path $root 'assets\POLY_Collection3'
    if (Test-Path $collection) {
        python "$PSScriptRoot\extract_collection.py"
        if ($LASTEXITCODE) { throw "Collection extract failed ($LASTEXITCODE)" }
        & $Blender --background --factory-startup --disable-autoexec --python-exit-code 1 --python "$PSScriptRoot\export_survival.py"
        if ($LASTEXITCODE) { throw "Survival export failed ($LASTEXITCODE)" }
        & $Blender --background --factory-startup --disable-autoexec --python-exit-code 1 --python "$PSScriptRoot\animate_character.py"
        if ($LASTEXITCODE) { throw "Character animation export failed ($LASTEXITCODE)" }
    }
}
if ($Build) {
    & $Unity -batchmode -nographics -quit -projectPath $game -executeMethod PreviewBuild.Build -logFile "$game\Build.log" | Out-Null
    if ($LASTEXITCODE) { throw "Build failed: see $game\Build.log" }
}
if ($Capture) {
    $log = "$game\Capture.log"
    $shots = "$game\Builds\Shots"
    $started = Get-Date
    $proc = Start-Process -FilePath $player -ArgumentList "-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile `"$log`" -yardShots `"$shots`"" -PassThru
    if (!$proc.WaitForExit(120000)) {
        $proc.Kill()
        throw "Capture timed out: see $log"
    }
    if ($proc.ExitCode -ne 0 -or (Select-String -Path $log -Pattern 'Exception:|Shader error|Failed to load')) {
        throw "Player errors: see $log"
    }
    foreach ($n in 0..7) {
        $file = Get-Item "$shots\yard-$n.png"
        if ($file.LastWriteTime -lt $started -or $file.Length -eq 0) { throw "Missing fresh shot $n" }
    }
    Write-Output "Captured eight views in $shots"
}
if ($Play) { Start-Process -FilePath $player }

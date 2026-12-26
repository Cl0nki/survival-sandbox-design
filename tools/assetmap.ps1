param(
    [switch]$Build,
    [switch]$Capture,
    [switch]$Play,
    [string]$Unity = 'C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe'
)
$ErrorActionPreference = 'Stop'

function Write-Gallery([string]$folder) {
    $items = Get-ChildItem "$folder\thumbs\*.png" | Sort-Object Name
    $cards = foreach ($file in $items) {
        $name = [IO.Path]::GetFileNameWithoutExtension($file.Name)
        @"
<figure>
  <img src="thumbs/$($file.Name)" alt="$name">
  <figcaption>$name</figcaption>
</figure>
"@
    }
    $groups = foreach ($file in (Get-ChildItem "$folder\group-*.png" | Sort-Object Name)) {
        $name = [IO.Path]::GetFileNameWithoutExtension($file.Name)
        @"
<h2>$name</h2>
<img class="overview" src="$($file.Name)" alt="$name">
"@
    }
    $html = @"
<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <title>Asset map</title>
  <style>
    body { margin: 24px; font: 14px/1.4 Segoe UI, sans-serif; background: #1c2118; color: #e8eedc; }
    h1 { margin: 0 0 8px; font-size: 28px; }
    h2 { margin: 28px 0 8px; font-size: 18px; }
    p { margin: 0 0 20px; color: #b7c2a6; }
    img.overview { width: 100%; max-width: 1400px; border: 1px solid #3b4632; }
    .grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(180px, 1fr)); gap: 14px; margin-top: 24px; }
    figure { margin: 0; background: #262d20; padding: 8px; }
    figure img { width: 100%; height: 160px; object-fit: contain; background: #adc4c4; }
    figcaption { margin-top: 6px; font-size: 12px; word-break: break-all; }
  </style>
</head>
<body>
  <h1>Asset map</h1>
  <p>Every imported tree, wall, prop, and character mesh. Open AssetMap.exe to walk the 3D layout.</p>
  <img class="overview" src="overview.png" alt="Asset map overview">
  $($groups -join "`n")
  <div class="grid">
$($cards -join "`n")
  </div>
</body>
</html>
"@
    Set-Content -Path (Join-Path $folder 'index.html') -Value $html -Encoding utf8
}
$root = Split-Path -Parent $PSScriptRoot
$game = Join-Path $root 'Game'
$player = Join-Path $game 'Builds\AssetMap\AssetMap.exe'
$shots = Join-Path $game 'Builds\AssetMap\Shots'

if ($Build) {
    New-Item -ItemType Directory -Force (Join-Path $game 'Builds\AssetMap') | Out-Null
    & $Unity -batchmode -nographics -quit -projectPath $game -executeMethod AssetMapBuild.Build -logFile "$game\AssetMapBuild.log" | Out-Null
    if ($LASTEXITCODE) { throw "Asset map build failed: see $game\AssetMapBuild.log" }
}
if ($Capture) {
    $log = "$game\AssetMapCapture.log"
    $started = Get-Date
    if (Test-Path $shots) { Remove-Item $shots -Recurse -Force }
    $proc = Start-Process -FilePath $player -ArgumentList "-screen-fullscreen 0 -screen-width 1600 -screen-height 900 -logFile `"$log`" -assetMapShots `"$shots`"" -PassThru
    if (!$proc.WaitForExit(180000)) {
        $proc.Kill()
        throw "Asset map capture timed out: see $log"
    }
    if ($proc.ExitCode -ne 0 -or (Select-String -Path $log -Pattern 'Exception:|Shader error|Failed to load|Asset map missing')) {
        throw "Asset map player errors: see $log"
    }
    $overview = Get-Item "$shots\overview.png"
    if ($overview.LastWriteTime -lt $started -or $overview.Length -eq 0) { throw "Missing overview shot" }
    $thumbs = @(Get-ChildItem "$shots\thumbs\*.png")
    if ($thumbs.Count -lt 80) { throw "Expected a thumbnail for every catalog item, found $($thumbs.Count)" }
    Write-Gallery $shots
    Write-Output "Captured asset map in $shots"
}
if ($Play) { Start-Process -FilePath $player }

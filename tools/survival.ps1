param(
    [ValidateRange(1,2)][int]$Clients = 1,
    [int]$Seed = 2031,
    [ValidateRange(1000,4000)][int]$Size = 2000,
    [ValidateRange(1024,65535)][int]$Port = 7792,
    [string]$Unity = $(if (Test-Path 'D:\Unity\6000.7.1f1\Editor\Unity.exe') { 'D:\Unity\6000.7.1f1\Editor\Unity.exe' } else { 'C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe' })
)
$ErrorActionPreference = 'Stop'
$game = Join-Path (Split-Path -Parent $PSScriptRoot) 'Game'
$base = "$game\Builds\Woodland"

$server = "$base\Server\WoodlandServer.exe"
if ((Test-Path "$base\active-server.txt") -and (Get-Content "$base\active-server.txt") -eq 'PreviewServer') {
    $server = "$base\PreviewServer\WoodlandServer.exe"
}
$clientFolder = 'Client'
if ((Test-Path "$base\active-client.txt") -and (Get-Content "$base\active-client.txt") -eq 'PreviewClient') {
    $clientFolder = 'PreviewClient'
}
$client = "$base\$clientFolder\Woodland.exe"
if (!(Test-Path $server) -or !(Test-Path $client)) {
    throw "Build the woodland first: .\tools\woodland.ps1 -Build"
}

$run = "$base\Runs\survival-$(Get-Date -Format 'yyyyMMdd-HHmmss-fff')"
New-Item -ItemType Directory -Path $run | Out-Null
$save = "$base\Worlds\survival-$Seed-$Size"
$common = "-batchmode -nographics -woodlandSurvival -woodlandSave `"$save`" -woodlandSeed $Seed -woodlandSize $Size -woodlandPort $Port"
$log = "$run\server.log"
Write-Output "Session logs: $run"
$hostProcess = Start-Process $server -ArgumentList "$common -localSession -logFile `"$log`"" -PassThru
$limit = (Get-Date).AddSeconds(40)
do {
    if ($hostProcess.WaitForExit(200) -or (Get-Date) -gt $limit) { throw "Survival server startup failed: $log" }
} until ((Test-Path $log) -and (Select-String -Path $log -Pattern '^LAYOUT |^LISTEN '))
foreach ($i in 1..$Clients) {
    $token = "survival-$($i-1)"
    $options = "-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -woodlandPort $Port -woodlandToken $token -logFile `"$run\$i.log`""
    Start-Process $client -ArgumentList $options | Out-Null
}
Write-Output "Local survival running. Esc opens the menu. Quit from the menu closes a client. The server exits after the last client leaves."

param(
    [string]$Unity = $(if (Test-Path 'D:\Unity\6000.7.1f1\Editor\Unity.exe') { 'D:\Unity\6000.7.1f1\Editor\Unity.exe' } else { 'C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe' })
)

$ErrorActionPreference = 'Stop'
$game = Join-Path (Split-Path -Parent $PSScriptRoot) 'Game'
$logRoot = Join-Path $game 'Logs\autobuild'
$run = Join-Path $logRoot "$(Get-Date -Format 'yyyyMMdd-HHmmss-fff')-$PID"
New-Item -ItemType Directory -Force $run | Out-Null
$status = Join-Path $run 'status.txt'
$mutex = [System.Threading.Mutex]::new($false, 'Local\ClonkiWoodlandAutoBuild')
$acquired = $false
$result = 1

function Set-BuildStatus([string]$Message) {
    Set-Content -LiteralPath $status -Value "$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss') $Message"
    Write-Output $Message
}

try {
    Set-BuildStatus 'QUEUED'
    try { $acquired = $mutex.WaitOne() }
    catch [System.Threading.AbandonedMutexException] { $acquired = $true }
    Set-Content -LiteralPath (Join-Path $logRoot 'latest.txt') -Value $run
    if (!(Test-Path -LiteralPath $Unity -PathType Leaf)) { throw "Unity not found: $Unity" }

    if (Test-Path -LiteralPath (Join-Path $game 'Assets\Resources\Animpic\Editor\RestoredAssetImport.cs')) {
        Set-BuildStatus 'RUNNING: verifying local Unity resources'
        $assetLog = Join-Path $run 'AssetRestoreUnity.log'
        & $Unity -batchmode -nographics -quit -projectPath $game -executeMethod RestoredAssetImport.VerifyAndPrepare -logFile $assetLog | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "Asset verification failed: $assetLog" }
    }
    Set-BuildStatus 'RUNNING: building Dedicated Server and Client'
    & (Join-Path $PSScriptRoot 'woodland.ps1') -Build -Unity $Unity
    Set-BuildStatus 'SUCCESS: Dedicated Server and Client built'
    $result = 0
} catch {
    Set-BuildStatus "FAILED: $($_.Exception.Message)"
} finally {
    if ($acquired) { $mutex.ReleaseMutex() }
    $mutex.Dispose()
}
exit $result

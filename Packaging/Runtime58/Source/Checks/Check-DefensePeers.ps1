param([string]$SavePath, [ValidateSet('graceful','abrupt')][string]$ExitStyle='graceful')
$ErrorActionPreference='Stop'
$game=(Resolve-Path (Join-Path $PSScriptRoot '../../Game')).Path
if (!$SavePath) {$SavePath=(Resolve-Path (Join-Path $PSScriptRoot '../../../../SharedPlayProfile/saves/slot0.gdf')).Path}
$root=(New-Item -ItemType Directory (Join-Path $env:TEMP ('ZombieEngineer-Coop-'+[guid]::NewGuid()))).FullName
function Start-Peer([string]$role) {
    $profile=Join-Path $root $role
    New-Item -Type Directory (Join-Path $profile 'saves') -Force | Out-Null
    Copy-Item -LiteralPath $SavePath -Destination (Join-Path $profile 'saves/slot0.gdf')
    $arguments=@('-batchmode','-nographics','-fuel-grid-check','-ze-profile',('"'+$profile+'"'),'-coop-scene-check',('"'+$root+'"'),'-coop-check-role',$role,'-coop-check-exit',$ExitStyle,'-logFile',('"'+(Join-Path $root ($role+'.log'))+'"'))
    return Start-Process -FilePath (Join-Path $game 'Zombie Engineer.exe') -WorkingDirectory $game -ArgumentList $arguments -WindowStyle Hidden -PassThru
}
$one=Start-Peer 'host'
try {
    $two=Start-Peer 'client'
    $deadline=[DateTime]::UtcNow.AddSeconds(125)
    $killed=$false
    while (!$two.HasExited -and [DateTime]::UtcNow -lt $deadline) {
        if ($ExitStyle -eq 'abrupt' -and !$killed -and (Test-Path (Join-Path $root 'crash-ready'))) {
            if($one.HasExited){throw "Host exited before crash test. $root"}
            $one.Kill()
            $one.WaitForExit()
            [IO.File]::WriteAllText((Join-Path $root 'transferred'),'22')
            $killed=$true
        }
        if ($one.HasExited -and !$killed -and $one.ExitCode -ne 0) {break}
        Start-Sleep -Milliseconds 150
    }
    if ($ExitStyle -eq 'graceful' -and !$one.HasExited) { $null=$one.WaitForExit(3000) }
    $clientLog=Join-Path $root 'client.log'
    if (!$two.HasExited -or $two.ExitCode -ne 0 -or !(Select-String -Quiet -Path $clientLog -Pattern 'COOP-SCENE CLIENT COMPLETE')) {
        throw "Unity peer integration failed. Logs: $root"
    }
    if ($ExitStyle -eq 'graceful' -and (!$one.HasExited -or $one.ExitCode -ne 0 -or !(Select-String -Quiet -Path (Join-Path $root 'host.log') -Pattern 'COOP-SCENE HOST COMPLETE'))) { throw "Host handoff failed. $root" }
    Select-String -Path $clientLog -Pattern 'COOP-SCENE PASS' | ForEach-Object Line
    Write-Output "$ExitStyle verified. $root"
} finally {
    if ($two -and !$two.HasExited) {$two.Kill()}
    if (!$one.HasExited) {$one.Kill()}
}


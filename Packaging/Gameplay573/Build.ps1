param(
    [Parameter(Mandatory)][string]$BaseZip,
    [Parameter(Mandatory)][string]$Destination,
    [Parameter(Mandatory)][string]$Cecil,
    [string]$Compiler,
    [string]$OriginalAssembly
)
$ErrorActionPreference='Stop'
$baseHash=(Get-FileHash -LiteralPath $BaseZip).Hash
$baseVersion=switch ($baseHash) {
    '6D1330FF9915FD175F4AC0CE83F7897D8C613C05A4D0A946C193A2CCD12BBE46' {'5.7.1.1'}
    '85ED20E0A70FA79573FB925108E02BF1D82A6E29BB13E4E818CA79C6F39BF976' {'5.7.2'}
    default {throw 'Expected the published Windows ZIP for 5.7.1.1 or 5.7.2'}
}
if (!$Compiler) {
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
    $Compiler = & $vswhere -all -products '*' -find 'MSBuild\Current\Bin\Roslyn\csc.exe' | Select-Object -First 1
    if (!$Compiler) {
        $Compiler=(Get-Item 'C:/Program Files*/Microsoft Visual Studio/2022/*/MSBuild/Current/Bin/Roslyn/csc.exe' -ErrorAction SilentlyContinue | Select-Object -First 1).FullName
    }
}
if (!(Test-Path -LiteralPath $Compiler -PathType Leaf)) { throw 'Roslyn csc.exe is required' }
$Destination=[IO.Path]::GetFullPath($Destination)
$toolDir=Join-Path $Destination 'tools'
$player=Join-Path $Destination 'Engineer Defense 5.7.5'
$managed=Join-Path $player 'Zombie Engineer_Data/Managed'
$original=Join-Path $toolDir 'Assembly-CSharp.dll'
if (!(Test-Path -LiteralPath $original)) {
    if (Test-Path -LiteralPath $player) { throw 'A fresh output directory is required' }
    New-Item -ItemType Directory -Force $toolDir | Out-Null
    Expand-Archive -LiteralPath $BaseZip -DestinationPath $toolDir
    Move-Item -LiteralPath (Join-Path $toolDir "Engineer Defense $baseVersion") -Destination $player
    if ($baseVersion -eq '5.7.1.1') {$OriginalAssembly=Join-Path $managed 'Assembly-CSharp.dll'}
    Copy-Item -LiteralPath $OriginalAssembly -Destination $original
}
if ((Get-FileHash -LiteralPath $original).Hash -ne '0BAF2B37368A2F1DA4753488C7EE136B0872476B6BC3164079F2B7FDEBDFF745') { throw 'Wrong runtime' }
# SerializedFile v22, BuildSettings (class 141, path ID 11). Its final field lists the Windows graphics devices.
# Prefer D3D11 for frame presentation; keep D3D12 available for an explicit -force-d3d12 launch.
$settings=Join-Path $player 'Zombie Engineer_Data/globalgamemanagers'
$data=[IO.File]::ReadAllBytes($settings)
$apiOffset=168056
if([BitConverter]::ToInt32($data,$apiOffset) -ne 2){throw 'Unexpected graphics device count'}
$reference=[byte[]]$data.Clone()
[BitConverter]::GetBytes([int]18).CopyTo($reference,$apiOffset+4)
[BitConverter]::GetBytes([int]2).CopyTo($reference,$apiOffset+8)
$sha=[Security.Cryptography.SHA256]::Create()
try {$digest=[BitConverter]::ToString($sha.ComputeHash($reference)).Replace('-','')}
finally {$sha.Dispose()}
if($digest -ne '8CAA904DC652677007CCF443BE6BE1C9601664FC3B27C86417C1C53169C9958E'){throw 'Unknown player BuildSettings payload'}
[BitConverter]::GetBytes([int]2).CopyTo($data,$apiOffset+4)
[BitConverter]::GetBytes([int]18).CopyTo($data,$apiOffset+8)
[IO.File]::WriteAllBytes($settings,$data)
$refs=@('mscorlib','System','System.Core','System.Xml','System.Xml.Linq','System.IO.Compression','netstandard','UnityEngine','UnityEngine.CoreModule','UnityEngine.AudioModule','UnityEngine.IMGUIModule','UnityEngine.PhysicsModule','UnityEngine.TextRenderingModule','UnityEngine.ParticleSystemModule','UnityEngine.InputLegacyModule','UnityEngine.ImageConversionModule','UnityEngine.ScreenCaptureModule') | ForEach-Object { '/reference:'+(Join-Path $managed "$_.dll") }
$extension=Join-Path $managed 'EngineerDefense.FieldGameplay.dll'
$sources=Get-ChildItem -LiteralPath $PSScriptRoot -Filter 'Field*.cs' | Select-Object -Expand FullName
Copy-Item -LiteralPath $Cecil -Destination (Join-Path $toolDir 'Mono.Cecil.dll') -Force
$patcher=Join-Path $toolDir 'PatchPlayer.exe'
& $Compiler /nologo /target:exe "/reference:$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/netstandard.dll" "/reference:$Cecil" "/out:$patcher" (Join-Path $PSScriptRoot 'PatchPlayer.cs')
if ($LASTEXITCODE) { throw 'Player integration compilation failed' }
$reference=Join-Path $toolDir 'GameplayReference.dll'
& $patcher $original --reference $reference $managed
if ($LASTEXITCODE) { throw 'Compilation reference failed' }
$art=Get-ChildItem -Path "$PSScriptRoot/Field*.jpg","$PSScriptRoot/Field*.png" | ForEach-Object {"/resource:"+$_.FullName+","+$_.Name}
& $Compiler /nologo /nostdlib /deterministic /optimize /target:library "/out:$extension" "/reference:$reference" @art @refs @sources
if ($LASTEXITCODE) { throw 'Gameplay compilation failed' }
& $patcher $original $extension (Join-Path $managed 'Assembly-CSharp.dll') $managed
if ($LASTEXITCODE) { throw 'Player integration failed' }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'ReleaseNotes.txt') -Destination $player -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'ReleaseNotes.txt') -Destination (Join-Path $player 'README.txt') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot '../../docs/GAME-GUIDE-RU.md') -Destination $player -Force
New-Item -Type Directory -Force (Join-Path $player 'PrinterSamples') | Out-Null
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Spiral.3mf') -Destination (Join-Path $player 'PrinterSamples') -Force
Write-Output $player

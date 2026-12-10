param([string]$Compiler)
$ErrorActionPreference = 'Stop'
$managed = (Resolve-Path (Join-Path $PSScriptRoot '../Game/Zombie Engineer_Data/Managed')).Path
if (!$Compiler) {
    $vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
    $installation = & $vswhere -latest -products '*' -requires Microsoft.Component.MSBuild -property installationPath
    $Compiler = Join-Path $installation 'MSBuild/Current/Bin/Roslyn/csc.exe'
}
$work = New-Item -ItemType Directory (Join-Path $env:TEMP ('ZombieEngineerBuild-' + [guid]::NewGuid()))
function Compile([string]$assembly, [string]$source, [string]$peer) {
    $response = @('/nologo','/unsafe','/langversion:preview','/target:library','/nostdlib','/nowarn:0436,0618,0162,0649,0169,1701,1702')
    $response += '/out:"' + (Join-Path $work ($assembly+'.dll')) + '"'
    foreach ($file in (Get-ChildItem $managed -Filter '*.dll')) {
        if ($file.Name -in @('UnityEngine.dll',($assembly+'.dll'))) { continue }
        if ($file.Name -eq 'EngineerDefense.ZombieArt.dll') {
            if ($assembly -eq 'Assembly-CSharp') {$response += '/r:ZombieVisuals="' + $file.FullName + '"'}
            continue
        }
        $path = $file.FullName
        if (($file.Name -eq $peer -or $file.Name -eq 'EngineerDefense.Coop.dll') -and (Test-Path (Join-Path $work $file.Name))) {$path = Join-Path $work $file.Name}
        $response += '/r:"' + $path + '"'
    }
    if ($assembly -ne 'EngineerDefense.Coop' -and !(Test-Path (Join-Path $managed 'EngineerDefense.Coop.dll'))) {
        $response += '/r:"' + (Join-Path $work 'EngineerDefense.Coop.dll') + '"'
    }
    $folder = Join-Path $PSScriptRoot $source
    foreach ($file in (Get-ChildItem $folder -Filter '*.cs' -Recurse)) {$response += '"' + $file.FullName + '"'}
    if ($source -eq 'Gameplay') {
        foreach ($file in (Get-ChildItem $PSScriptRoot -Filter '*.cs')) {$response += '"' + $file.FullName + '"'}
    }
    $resources = Join-Path $folder 'resources.json'
    if (Test-Path $resources) {
        foreach ($entry in (Get-Content $resources -Raw | ConvertFrom-Json)) {
            $response += '/res:"' + (Join-Path $folder $entry.path) + '",' + $entry.name
        }
    }
    $rsp = Join-Path $work ($assembly+'.rsp')
    [IO.File]::WriteAllLines($rsp,$response,[Text.UTF8Encoding]::new($true))
    & $Compiler /noconfig ("@"+$rsp)
    if ($LASTEXITCODE) {throw "Compilation failed for $assembly. Response file: $rsp"}
}
Compile 'EngineerDefense.Coop' 'Coop' 'Steamworks.NET.dll'
Compile 'Assembly-CSharp' 'Gameplay' 'EngineerDefense.FieldGameplay.dll'
Compile 'EngineerDefense.FieldGameplay' 'Field' 'Assembly-CSharp.dll'
Compile 'Assembly-CSharp' 'Gameplay' 'EngineerDefense.FieldGameplay.dll'
$test = Join-Path $work 'CoopCheck.exe'
& $Compiler /nologo /target:exe ("/out:"+$test) ("/r:"+(Join-Path $work 'EngineerDefense.Coop.dll')) (Join-Path $PSScriptRoot 'Checks/CoopCheck.cs')
if ($LASTEXITCODE) { throw 'Coop test build failed' }
Copy-Item -LiteralPath (Join-Path $managed 'Steamworks.NET.dll') -Destination $work
& $test
if ($LASTEXITCODE) { throw 'Coop tests failed' }

Copy-Item -LiteralPath (Join-Path $work 'EngineerDefense.Coop.dll') -Destination $managed -Force
Copy-Item -LiteralPath (Join-Path $work 'Assembly-CSharp.dll'),(Join-Path $work 'EngineerDefense.FieldGameplay.dll') -Destination $managed -Force

$art = New-Item -ItemType Directory -Force (Join-Path (Split-Path $managed) 'StreamingAssets/LoadingArt')
$rendering = New-Item -ItemType Directory -Force (Join-Path (Split-Path $managed) 'StreamingAssets/Rendering')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Rendering/postergrade.assets') -Destination $rendering.FullName -Force
$extraArt = Get-Content (Join-Path $PSScriptRoot 'LoadingArt/carousel-sources.json') -Raw | ConvertFrom-Json
$themes = @('oil','power','defense','line','vehicle','zombies','coop','sandbox') + @($extraArt.PSObject.Properties.Name) + @('windfarm','refineryworks','fortwall','sentryline','oilchain')
foreach ($theme in $themes) {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot "LoadingArt/Layers/$theme.layers") -Destination $art.FullName -Force
}



$surfaces = Join-Path (Split-Path $managed) 'StreamingAssets/EngineerSurfaceAssets'
Copy-Item -Path (Join-Path $PSScriptRoot 'Rendering/original-track-ballast*') -Destination $surfaces -Force

$menuArt = New-Item -ItemType Directory -Force (Join-Path (Split-Path $managed) 'StreamingAssets/EngineerMenuArt')
Copy-Item -Path (Join-Path $PSScriptRoot 'MenuArt/*.png') -Destination $menuArt.FullName -Force

# The prebuilt Unity player stores its version in PlayerSettings as an aligned string.
$settingsPath = Join-Path (Split-Path $managed) 'globalgamemanagers'
$settingsBytes = [IO.File]::ReadAllBytes($settingsPath)
$encoding = [Text.Encoding]::GetEncoding(28591)
$settingsText = $encoding.GetString($settingsBytes)
$versionField = [regex]::Matches($settingsText, '\x03\x00\x00\x001\.0\x00\x03\x00\x00\x001\.0\x00\x05\x00\x00\x00(5\.8\.[34])\x00\x00\x00')
if ($versionField.Count -ne 1) { throw 'Unexpected Unity PlayerSettings version field' }
$releaseBytes = [Text.Encoding]::ASCII.GetBytes('5.8.4')
$releaseBytes.CopyTo($settingsBytes, $versionField[0].Groups[1].Index)
[IO.File]::WriteAllBytes($settingsPath, $settingsBytes)

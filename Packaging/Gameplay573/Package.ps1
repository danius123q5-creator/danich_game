param([Parameter(Mandatory)][string]$Player,[Parameter(Mandatory)][string]$Output)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$Player=(Resolve-Path -LiteralPath $Player).Path
$Output=[IO.Path]::GetFullPath($Output)
New-Item -ItemType Directory -Force $Output | Out-Null
# Use the distribution allow-list. QA logs, preferences, autosaves and user-specific paths never enter the ZIP.
$manifest=Join-Path $Player 'SHA256-MANIFEST.json'
$paths=@((Get-Content -LiteralPath $manifest -Raw | ConvertFrom-Json).path)
$paths+= 'Zombie Engineer_Data/Managed/EngineerDefense.FieldGameplay.dll'
$paths+= 'GAME-GUIDE-RU.md'
$paths=$paths | Sort-Object -Unique | Where-Object {$_ -notlike 'PrinterSamples/*' -and $_ -notmatch 'EngineerMenuArt/[^/]*traveler'}
$rows=foreach($rel in $paths) {
    $file=Get-Item -LiteralPath (Join-Path $Player $rel)
    [ordered]@{path=$rel;bytes=$file.Length;sha256=(Get-FileHash -LiteralPath $file.FullName).Hash.ToLowerInvariant()}
}
$utf8=[Text.UTF8Encoding]::new($false)
[IO.File]::WriteAllText($manifest,(ConvertTo-Json -Depth 3 -InputObject @($rows)),$utf8)
$zip=Join-Path $Output 'EngineerDefense_5.7.6_Windows_x64.zip'
$stream=[IO.File]::Open($zip,[IO.FileMode]::Create)
try {
    $archive=[IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach($rel in @($paths)+@('SHA256-MANIFEST.json')) {
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,(Join-Path $Player $rel),"Engineer Defense 5.7.6/$rel",[IO.Compression.CompressionLevel]::Optimal) | Out-Null
        }
    } finally {$archive.Dispose()}
} finally {$stream.Dispose()}
$hash=(Get-FileHash -LiteralPath $zip).Hash
$temp=Join-Path $env:TEMP ("EngineerInstaller-"+[guid]::NewGuid()+".cs")
try {
    [IO.File]::WriteAllText($temp,(Get-Content "$PSScriptRoot/Installer.cs" -Raw).Replace('PACKAGE_SHA256',$hash),$utf8)
    $compiler="$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe"
    $setup=Join-Path $Output 'ZombieShooterSetup_5.7.6.exe'
    & $compiler /nologo /target:winexe "/out:$setup" "/resource:$zip,game.zip" /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Windows.Forms.dll /r:Microsoft.CSharp.dll $temp
    if($LASTEXITCODE){throw 'Installer compilation failed'}
} finally {if(Test-Path -LiteralPath $temp){Remove-Item -LiteralPath $temp}}
$sums=@($zip,$setup) | ForEach-Object { (Get-FileHash -LiteralPath $_).Hash.ToLowerInvariant()+'  '+[IO.Path]::GetFileName($_) }
[IO.File]::WriteAllLines((Join-Path $Output 'SHA256SUMS_5.7.6.txt'),[string[]]$sums,$utf8)
$sums

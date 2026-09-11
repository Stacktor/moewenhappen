$ErrorActionPreference='Stop'
$projectRoot=Split-Path -Parent $PSScriptRoot
$version=(Get-Content -Raw (Join-Path $projectRoot 'Data/demo-version.json')|ConvertFrom-Json).version
$out=Join-Path $projectRoot 'dist'
if(-not(Test-Path -LiteralPath (Join-Path $out 'Moewenhappen-Sortierdemo/Moewenhappen.exe'))){throw 'Zuerst Build-Demo.ps1 ausführen.'}
$gameFiles=Get-ChildItem -LiteralPath (Join-Path $out 'Moewenhappen-Sortierdemo') | Where-Object {$_.Name -notin 'artifacts','logs','editor_data','.godot','_sc_'}
Compress-Archive -Path $gameFiles.FullName -DestinationPath (Join-Path $out "Moewenhappen-Sortierdemo-$version-win-x64.zip") -Force
Add-Type -AssemblyName System.IO.Compression
$zip=Join-Path $out "Moewenhappen-Sortierdemo-$version-Quellprojekt.zip"
$stream=[IO.File]::Open($zip,[IO.FileMode]::Create)
$archive=[IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Create)
try {
    $paths=@(Get-ChildItem -LiteralPath $projectRoot -File -Force)
    foreach($folder in @('Assets','ArtSource','Data','Scenes','Scripts','Tests','tools','docs','licenses','Updater','.github')){
        $paths+=Get-ChildItem -LiteralPath (Join-Path $projectRoot $folder) -Recurse -File -Force | Where-Object {$_.FullName -notmatch '[\\/](bin|obj)[\\/]'}
    }
    foreach($file in $paths){
        if($file.Extension -in '.pem','.key','.pfx','.user','.blend1','.blend2' -or $file.Name -eq 'launchSettings.json'){continue}
        $relative=$file.FullName.Substring($projectRoot.Length+1).Replace('\','/')
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,$file.FullName,"Moewenhappen-Sortierdemo/$relative",[IO.Compression.CompressionLevel]::Optimal)|Out-Null
    }
} finally {$archive.Dispose();$stream.Dispose()}
Get-Item -LiteralPath (Join-Path $out "Moewenhappen-Sortierdemo-$version-win-x64.zip"),$zip | Select-Object Name,Length

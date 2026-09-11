$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$outputRoot = Join-Path $projectRoot 'dist'
$version = (Get-Content -Raw (Join-Path $projectRoot 'Data/version.json') | ConvertFrom-Json).version
if (-not (Test-Path -LiteralPath (Join-Path $outputRoot 'Moewenhappen-0.2\Moewenhappen.exe'))) {
    throw 'Zuerst Build.ps1 -Export ausfuehren.'
}
Compress-Archive -Path (Join-Path $outputRoot 'Moewenhappen-0.2\*') -DestinationPath (Join-Path $outputRoot "Moewenhappen-$version-win-x64.zip") -Force
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$sourceZip = Join-Path $outputRoot "Moewenhappen-$version-Quellprojekt.zip"
$stream = [System.IO.File]::Open($sourceZip, [System.IO.FileMode]::Create)
$archive = New-Object System.IO.Compression.ZipArchive($stream, [System.IO.Compression.ZipArchiveMode]::Create)
try {
    $files = @(Get-ChildItem -LiteralPath $projectRoot -File -Force)
    foreach ($folder in @('Assets','Data','Scenes','Scripts','Properties','Tests','tools','docs','licenses','Updater','.github')) {
        $files += Get-ChildItem -LiteralPath (Join-Path $projectRoot $folder) -File -Recurse -Force | Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' }
    }
    foreach ($file in $files) {
        if ($file.Name -eq 'launchSettings.json' -or $file.Extension -in '.pem','.pfx','.key','.user') { continue }
        $relative = $file.FullName.Substring($projectRoot.Length + 1).Replace('\', '/')
        [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $file.FullName, "Moewenhappen/$relative", [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null
    }
} finally { $archive.Dispose(); $stream.Dispose() }
Get-Item -LiteralPath (Join-Path $outputRoot "Moewenhappen-$version-win-x64.zip"), $sourceZip | Select-Object Name,Length


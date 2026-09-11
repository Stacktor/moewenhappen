param([switch]$ExportTemplates)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$toolRoot = Join-Path $projectRoot '.tools'
$version = '4.7.2-stable'
$godotDir = Join-Path $toolRoot "godot\Godot_v${version}_mono_win64"
$godotExe = Join-Path $godotDir "Godot_v${version}_mono_win64.exe"
New-Item -ItemType Directory -Force -Path $toolRoot | Out-Null
if (-not (Test-Path -LiteralPath $godotExe)) {
    Write-Host 'Godot .NET wird portabel in .tools eingerichtet (ca. 117 MB).'
    $zip = Join-Path $toolRoot 'godot.zip'
    Invoke-WebRequest -Uri "https://github.com/godotengine/godot/releases/download/$version/Godot_v${version}_mono_win64.zip" -OutFile $zip
    Expand-Archive -LiteralPath $zip -DestinationPath (Join-Path $toolRoot 'godot') -Force
}
if ($ExportTemplates) {
    $templateRoot = Join-Path $toolRoot 'templates'
    if (-not (Test-Path -LiteralPath (Join-Path $templateRoot 'templates\windows_release_x86_64.exe'))) {
        Write-Host 'Offizielle .NET-Exportvorlagen werden geladen (ca. 1,2 GB).'
        $zip = Join-Path $toolRoot 'templates.zip'
        Invoke-WebRequest -Uri "https://github.com/godotengine/godot/releases/download/$version/Godot_v${version}_mono_export_templates.tpz" -OutFile $zip
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $archive = [System.IO.Compression.ZipFile]::OpenRead($zip)
        try {
            foreach ($entry in $archive.Entries) {
                if ($entry.FullName -match '^templates/(windows_(debug|release)_x86_64(_console)?\.exe|version\.txt)$') {
                    $target = Join-Path $templateRoot $entry.FullName
                    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $target) | Out-Null
                    [System.IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $target, $true)
                }
            }
        } finally { $archive.Dispose() }
    }
}
$profiles = @{ profiles = @{ 'Möwenhappen spielen' = @{ commandName = 'Executable'; executablePath = $godotExe; commandLineArgs = '--path .'; workingDirectory = $projectRoot } } }
New-Item -ItemType Directory -Force -Path (Join-Path $projectRoot 'Properties') | Out-Null
$profiles | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $projectRoot 'Properties\launchSettings.json') -Encoding UTF8
Write-Host 'Fertig. Moewenhappen.sln in Visual Studio öffnen; F5 startet das Spiel.'

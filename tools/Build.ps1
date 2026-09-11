param([switch]$Export, [switch]$SkipTests)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
& (Join-Path $PSScriptRoot 'Setup.ps1') -ExportTemplates:$Export
Push-Location $projectRoot
try {
    dotnet build Moewenhappen.sln --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Build fehlgeschlagen.' }
    if (-not $SkipTests) {
        dotnet run --project Tests/Moewenhappen.Tests.csproj --no-build
        if ($LASTEXITCODE -ne 0) { throw 'Spieltests fehlgeschlagen.' }
    }
    $engine = Join-Path $projectRoot '.tools\godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
    & $engine --headless --editor --path $projectRoot --import
    if ($LASTEXITCODE -ne 0) { throw 'Godot-Import fehlgeschlagen.' }
    if ($Export) {
        New-Item -ItemType Directory -Force -Path (Join-Path $projectRoot 'dist\Moewenhappen-0.2') | Out-Null
        & $engine --headless --path $projectRoot --export-release 'Windows Desktop'
        if ($LASTEXITCODE -ne 0) { throw 'Windows-Export fehlgeschlagen.' }
        dotnet publish Updater/Moewenhappen.Updater.csproj -c Release -o dist/updater --nologo
        if ($LASTEXITCODE -ne 0) { throw 'Updater-Build fehlgeschlagen.' }
        Copy-Item -LiteralPath 'dist/updater/Moewenhappen.Updater.exe' -Destination 'dist/Moewenhappen-0.2'
        Set-Content -LiteralPath 'dist/Moewenhappen-0.2/install.id' -Value 'moewenhappen'
        Copy-Item -LiteralPath 'docs/ALPHA-0.2.md' -Destination 'dist/Moewenhappen-0.2/ALPHA-0.2.md'
        Copy-Item -LiteralPath 'Data/version.json' -Destination 'dist/Moewenhappen-0.2/version.json'
        Copy-Item -LiteralPath (Join-Path $projectRoot 'docs\SPIELEN.txt') -Destination (Join-Path $projectRoot 'dist\Moewenhappen-0.2\SPIELEN.txt')
        Copy-Item -LiteralPath (Join-Path $projectRoot 'THIRD_PARTY_NOTICES.txt') -Destination (Join-Path $projectRoot 'dist\Moewenhappen-0.2\THIRD_PARTY_NOTICES.txt')
        Copy-Item -LiteralPath (Join-Path $projectRoot 'licenses') -Destination (Join-Path $projectRoot 'dist\Moewenhappen-0.2') -Recurse -Force
    }
} finally { Pop-Location }


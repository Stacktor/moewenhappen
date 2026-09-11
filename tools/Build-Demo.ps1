param([switch]$SkipTests)
$ErrorActionPreference='Stop'
$projectRoot=Split-Path -Parent $PSScriptRoot
Push-Location $projectRoot
try {
    & ./tools/Setup.ps1 -ExportTemplates
    dotnet build Moewenhappen.sln --nologo
    if($LASTEXITCODE -ne 0){throw 'Kompilierung fehlgeschlagen.'}
    if(-not $SkipTests){dotnet run --project Tests/Moewenhappen.Tests.csproj --no-build;if($LASTEXITCODE -ne 0){throw 'Logikprüfungen fehlgeschlagen.'}}
    $engine=Join-Path $projectRoot '.tools/godot/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe'
    # Keep the editor runtime portable; build machines need no roaming Godot installation.
    New-Item -ItemType File -Force -Path (Join-Path (Split-Path $engine) '_sc_') | Out-Null
    & $engine --headless --editor --path $projectRoot --import
    if($LASTEXITCODE -ne 0){throw 'Godot-Import fehlgeschlagen.'}
    $out=Join-Path $projectRoot 'dist/Moewenhappen-Sortierdemo'
    New-Item -ItemType Directory -Force -Path $out | Out-Null
    & $engine --headless --path $projectRoot --export-release 'Windows Sortierdemo' (Join-Path $out 'Moewenhappen.exe')
    if($LASTEXITCODE -ne 0){throw 'Windows-Export fehlgeschlagen.'}
    dotnet publish Updater/Moewenhappen.Updater.csproj -c Release -o dist/demo-updater --nologo
    if($LASTEXITCODE -ne 0){throw 'Updater-Build fehlgeschlagen.'}
    Copy-Item -LiteralPath 'dist/demo-updater/Moewenhappen.Updater.exe' -Destination $out
    Set-Content -LiteralPath (Join-Path $out 'install.id') -Value 'moewenhappen-sorting-demo' -Encoding utf8NoBOM
    Copy-Item -LiteralPath 'Data/demo-version.json' -Destination (Join-Path $out 'version.json')
    Copy-Item -LiteralPath 'docs/SORTIERDEMO.md','THIRD_PARTY_NOTICES.txt' -Destination $out
    Copy-Item -LiteralPath 'licenses' -Destination $out -Recurse -Force
    & ./tools/Package-Demo.ps1
} finally {Pop-Location}

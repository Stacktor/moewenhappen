param([string]$Tag,[string]$KeyPath)
$ErrorActionPreference='Stop'
$projectRoot=Split-Path -Parent $PSScriptRoot
$info=Get-Content -Raw (Join-Path $projectRoot 'Data/demo-version.json')|ConvertFrom-Json
if(-not $Tag){$Tag=$info.tagPrefix+$info.version}
if($Tag -ne ($info.tagPrefix+$info.version)){throw 'Demo-Tag und Versionsdaten stimmen nicht überein.'}
$zip=Join-Path $projectRoot "dist/Moewenhappen-Sortierdemo-$($info.version)-win-x64.zip"
$package=[ordered]@{Version=$info.version;Url="https://github.com/Stacktor/moewenhappen/releases/download/$Tag/$(Split-Path -Leaf $zip)";Sha256=(Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash;Size=(Get-Item -LiteralPath $zip).Length;ProductId=$info.productId;Channel=$info.channel}
$bytes=[Text.Encoding]::UTF8.GetBytes(($package|ConvertTo-Json -Compress))
$key=[Security.Cryptography.ECDsa]::Create()
try {
    $pem=if($KeyPath){[IO.File]::ReadAllText((Resolve-Path -LiteralPath $KeyPath))}else{$env:UPDATE_SIGNING_KEY}
    if(-not $pem){throw 'Signaturschlüssel fehlt.'}
    $key.ImportFromPem($pem)
    $signature=$key.SignData($bytes,[Security.Cryptography.HashAlgorithmName]::SHA256)
    [ordered]@{Payload=[Convert]::ToBase64String($bytes);Signature=[Convert]::ToBase64String($signature)}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $projectRoot 'dist/demo-update.json') -Encoding utf8NoBOM
} finally {$key.Dispose();$pem=$null}
@("# $($info.title)",'',($info.changes|ForEach-Object{'- '+$_}),'','Windows-ZIP in einen eigenen Ordner entpacken und Moewenhappen.exe starten. Die Demo hat eigene Spielstände und einen separaten Updatekanal.','', 'Enthalten: Original-Blender-Modelle, C#-Quellprojekt und deutsche Anleitung.')|Set-Content -LiteralPath (Join-Path $projectRoot 'dist/demo-release-notes.md') -Encoding utf8NoBOM

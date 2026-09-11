param([string]$Tag,[string]$KeyPath)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$version=Get-Content -Raw (Join-Path $root 'Data/version.json') | ConvertFrom-Json
if (-not $Tag) { $Tag='v'+$version.version }
if ($Tag -ne ('v'+$version.version)) { throw 'Git-Tag und Versionsdatei stimmen nicht überein.' }
$zip=Join-Path $root "dist/Moewenhappen-$($version.version)-win-x64.zip"
$package=[ordered]@{Version=$version.version;Url="https://github.com/Stacktor/moewenhappen/releases/download/$Tag/$(Split-Path -Leaf $zip)";Sha256=(Get-FileHash -Algorithm SHA256 -LiteralPath $zip).Hash;Size=(Get-Item -LiteralPath $zip).Length}
$bytes=[Text.Encoding]::UTF8.GetBytes(($package | ConvertTo-Json -Compress))
$key=[Security.Cryptography.ECDsa]::Create()
try {
  $pem=if ($KeyPath) { [IO.File]::ReadAllText((Resolve-Path -LiteralPath $KeyPath)) } else { $env:UPDATE_SIGNING_KEY }
  if (-not $pem) { throw 'Der private Signaturschlüssel fehlt.' }
  $key.ImportFromPem($pem)
  $signature=$key.SignData($bytes,[Security.Cryptography.HashAlgorithmName]::SHA256)
  [ordered]@{Payload=[Convert]::ToBase64String($bytes);Signature=[Convert]::ToBase64String($signature)} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $root 'dist/update.json') -Encoding utf8NoBOM
} finally { $key.Dispose(); $pem=$null }
@("# $($version.title)",'',($version.changes | ForEach-Object { '- '+$_ }),'','Erstinstallation: Windows-ZIP entpacken und Moewenhappen.exe starten. Alpha 0.1 bleibt unverändert.') | Set-Content -LiteralPath (Join-Path $root 'dist/release-notes.md') -Encoding utf8NoBOM

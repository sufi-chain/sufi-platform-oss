$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$props = Get-Content -LiteralPath (Join-Path $root 'versions.props') -Raw
if ($props -notmatch '<SufiVersion>([^<]+)</SufiVersion>') {
  throw 'versions.props does not name SufiVersion.'
}
$version = $Matches[1]
$release = Join-Path $root 'artifacts\release'
if (Test-Path -LiteralPath $release) { Remove-Item -LiteralPath $release -Recurse -Force }
New-Item -ItemType Directory -Force -Path $release | Out-Null

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

function Add-ZipTree([System.IO.Compression.ZipArchive]$archive, [string]$source, [string]$prefix) {
  Get-ChildItem -LiteralPath $source -Recurse -File | ForEach-Object {
    $relative = $_.FullName.Substring($source.Length).TrimStart('\', '/').Replace('\', '/')
    [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $_.FullName, "$prefix/$relative") | Out-Null
  }
}

$packages = @()
foreach ($rid in @('win-x64', 'linux-x64', 'linux-arm64')) {
  $payload = Join-Path $root "artifacts\native\$rid"
  $hostDir = Join-Path $payload 'host'
  $migratorDir = Join-Path $payload 'migrator'
  $edgeDir = Join-Path $payload 'edge'
  $versionFile = Join-Path $payload 'version.json'
  if (-not ((Test-Path -LiteralPath $hostDir) -and (Test-Path -LiteralPath $migratorDir) -and (Test-Path -LiteralPath $edgeDir) -and (Test-Path -LiteralPath $versionFile))) {
    throw "Publish $rid before packing the native release."
  }
  $fileName = "sufioss-$version-$rid.zip"
  $zipPath = Join-Path $release $fileName
  $archive = [System.IO.Compression.ZipFile]::Open($zipPath, 'Create')
  try {
    Add-ZipTree $archive $hostDir 'host'
    Add-ZipTree $archive $migratorDir 'migrator'
    Add-ZipTree $archive $edgeDir 'edge'
    [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $versionFile, 'version.json') | Out-Null
  }
  finally {
    $archive.Dispose()
  }
  $hash = (Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash.ToLowerInvariant()
  $packages += [ordered]@{
    rid = $rid
    file = $fileName
    size = (Get-Item -LiteralPath $zipPath).Length
    sha256 = $hash
  }
}

$manifest = [ordered]@{
  version = $version
  packages = $packages
}
$manifestPath = Join-Path $release 'sufioss-manifest.json'
$packageJson = ($packages | ForEach-Object {
  '    { "rid": "' + $_.rid + '", "file": "' + $_.file + '", "size": ' + $_.size + ', "sha256": "' + $_.sha256 + '" }'
}) -join ",`n"
$manifestJson = "{`n  `"version`": `"$version`",`n  `"packages`": [`n$packageJson`n  ]`n}`n"
[IO.File]::WriteAllText($manifestPath, $manifestJson, [Text.UTF8Encoding]::new($false))
Write-Host "Packed SufiOSS $version native release in $release"

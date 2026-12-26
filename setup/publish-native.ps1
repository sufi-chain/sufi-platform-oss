param(
  [ValidateSet('win-x64', 'linux-x64', 'linux-arm64')]
  [string]$Rid = 'win-x64'
)

$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$hostProject = Join-Path $root 'src\SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp\SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp.csproj'
$migratorProject = Join-Path $root 'src\SufiChain.SufiPlatform.SufiOSS.DbMigrator\SufiChain.SufiPlatform.SufiOSS.DbMigrator.csproj'
$out = Join-Path $root "artifacts\native\$Rid"
$hostOut = Join-Path $out 'host'
$migratorOut = Join-Path $out 'migrator'

function Assert-SelfContained([string]$runtimeConfig, [string]$label) {
  if (-not (Test-Path -LiteralPath $runtimeConfig)) {
    throw "The published SufiOSS $label is missing $runtimeConfig."
  }
  $json = Get-Content -LiteralPath $runtimeConfig -Raw | ConvertFrom-Json
  if (-not $json.runtimeOptions.includedFrameworks) {
    throw "The published SufiOSS $label is not self-contained."
  }
}

$props = Get-Content -LiteralPath (Join-Path $root 'versions.props') -Raw
if ($props -notmatch '<SufiVersion>([^<]+)</SufiVersion>') {
  throw 'versions.props does not name SufiVersion.'
}
$version = $Matches[1]

Write-Host "Publishing self-contained SufiOSS host and migrator for $Rid..."
if (Test-Path -LiteralPath $hostOut) { Remove-Item -LiteralPath $hostOut -Recurse -Force }
if (Test-Path -LiteralPath $migratorOut) { Remove-Item -LiteralPath $migratorOut -Recurse -Force }
New-Item -ItemType Directory -Force -Path $hostOut, $migratorOut | Out-Null

dotnet publish $hostProject -c Release -r $Rid --self-contained true -p:PublishTrimmed=false -o $hostOut
if ($LASTEXITCODE -ne 0) { throw "SufiOSS host publish failed with exit code $LASTEXITCODE" }
dotnet publish $migratorProject -c Release -r $Rid --self-contained true -p:PublishTrimmed=false -o $migratorOut
if ($LASTEXITCODE -ne 0) { throw "SufiOSS migrator publish failed with exit code $LASTEXITCODE" }

Assert-SelfContained (Join-Path $hostOut 'SufiChain.SufiPlatform.SufiOSS.Blazor.WebApp.runtimeconfig.json') 'host'
Assert-SelfContained (Join-Path $migratorOut 'SufiChain.SufiPlatform.SufiOSS.DbMigrator.runtimeconfig.json') 'migrator'

$versionJson = "{`n  `"version`": `"$version`",`n  `"rid`": `"$Rid`"`n}`n"
[IO.File]::WriteAllText((Join-Path $out 'version.json'), $versionJson)

if ($Rid -eq 'win-x64') {
  $legacyHost = Join-Path $root 'artifacts\native-host'
  $legacyMigrator = Join-Path $root 'artifacts\native-migrator'
  if (Test-Path -LiteralPath $legacyHost) { Remove-Item -LiteralPath $legacyHost -Recurse -Force }
  if (Test-Path -LiteralPath $legacyMigrator) { Remove-Item -LiteralPath $legacyMigrator -Recurse -Force }
  Copy-Item -LiteralPath $hostOut -Destination $legacyHost -Recurse
  Copy-Item -LiteralPath $migratorOut -Destination $legacyMigrator -Recurse
}

Write-Host "Self-contained SufiOSS $version for $Rid is ready in $out"

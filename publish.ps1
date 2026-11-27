[CmdletBinding()]
param(
  [Parameter(Position = 0)]
  [ValidateSet('all', 'win', 'linux')]
  [string]$Platform = 'all',

  [switch]$Clean,
  [switch]$SkipFrontendBuild,

  [string]$BasePath = ''
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
Set-Location $root

function Normalize-BasePath {
  param([string]$Value)

  if ([string]::IsNullOrWhiteSpace($Value) -or $Value.Trim() -eq '/') {
    return ''
  }

  $normalized = $Value.Trim()
  if (-not $normalized.StartsWith('/')) {
    $normalized = "/$normalized"
  }

  return $normalized.TrimEnd('/')
}

$normalizedBasePath = Normalize-BasePath $BasePath
$viteBasePath = if ($normalizedBasePath) { "$normalizedBasePath/" } else { '/' }
$env:VITE_BASE_PATH = $viteBasePath

Write-Host "Frontend base path: $viteBasePath"
Write-Host "Application PathBase: $(if ($normalizedBasePath) { $normalizedBasePath } else { '' })"

if ($SkipFrontendBuild -and $normalizedBasePath) {
  Write-Warning 'BasePath was specified with -SkipFrontendBuild. Make sure the frontend was already built with the same VITE_BASE_PATH.'
}

function Assert-Command {
  param(
    [string]$Name,
    [string]$Hint
  )

  if (-not (Get-Command $Name -ErrorAction SilentlyContinue)) {
    throw "Required command '$Name' was not found. $Hint"
  }
}

Assert-Command dotnet 'Install the .NET 11 SDK from https://dotnet.microsoft.com/download.'

if (-not $SkipFrontendBuild) {
  Assert-Command bun 'Install Bun from https://bun.sh/.'

  Push-Location (Join-Path $root 'src/Sb.Nuget.Web/ClientApp')
  try {
    Write-Host 'Installing frontend dependencies...'
    bun install --frozen-lockfile
    if ($LASTEXITCODE -ne 0) {
      throw 'bun install failed.'
    }

    Write-Host 'Building frontend...'
    bun run build
    if ($LASTEXITCODE -ne 0) {
      throw 'bun run build failed.'
    }
  }
  finally {
    Pop-Location
  }
}

$targets = switch ($Platform) {
  'all' { @('win-x64', 'linux-x64') }
  'win' { @('win-x64') }
  'linux' { @('linux-x64') }
}

function Move-LegacyData {
  param([string]$Output)

  if (-not (Test-Path $Output)) {
    return
  }

  $dataRoot = Join-Path $Output 'Data'

  foreach ($name in @('DataBase', 'packages', 'symbols', '.tmp')) {
    $source = Join-Path $Output $name
    if (-not (Test-Path $source) -or -not (Get-Item $source).PSIsContainer) {
      continue
    }

    $destination = Join-Path $dataRoot $name
    New-Item -ItemType Directory $destination -Force | Out-Null

    foreach ($item in Get-ChildItem $source -Force) {
      $target = Join-Path $destination $item.Name
      if (Test-Path $target) {
        Write-Warning "Keeping existing '$target'; skipping '$($item.FullName)'."
        continue
      }

      try {
        Move-Item -LiteralPath $item.FullName -Destination $target -ErrorAction Stop
      }
      catch {
        Write-Warning "Could not move '$($item.FullName)' to '$target': $($_.Exception.Message)"
      }
    }

    if (-not (Get-ChildItem $source -Force -ErrorAction SilentlyContinue)) {
      Remove-Item $source -Force -ErrorAction SilentlyContinue
    }
    else {
      Write-Warning "Some files under '$source' could not be moved."
    }
  }
}

Move-LegacyData $root
foreach ($runtime in $targets) {
  Move-LegacyData (Join-Path 'artifacts' $runtime)
}

if ($Clean -and (Test-Path 'artifacts')) {
  Write-Host 'Cleaning generated files (preserving Data, Logs and legacy data directories)...'

  $preservedNames = @('Data', 'Logs', 'DataBase', 'packages', 'symbols', '.tmp')

  foreach ($runtime in $targets) {
    $output = Join-Path 'artifacts' $runtime
    if (-not (Test-Path $output)) {
      continue
    }

    Get-ChildItem $output -Force |
      Where-Object { $preservedNames -notcontains $_.Name } |
      ForEach-Object {
        try {
          Remove-Item -Recurse -Force $_.FullName -ErrorAction Stop
        }
        catch {
          Write-Warning "Could not remove '$($_.FullName)': $($_.Exception.Message)"
        }
      }
  }
}

foreach ($runtime in $targets) {
  $output = Join-Path 'artifacts' $runtime

  Write-Host "Publishing $runtime..."

  $publishArgs = @(
    'publish',
    'src/Sb.Nuget/Sb.Nuget.csproj',
    '--configuration', 'Release',
    '--runtime', $runtime,
    '--self-contained',
    '--output', $output,
    '-p:PublishSingleFile=true',
    '-p:IncludeNativeLibrariesForSelfExtract=true',
    '-p:EnableCompressionInSingleFile=true',
    '-p:DebugType=None',
    '-p:DebugSymbols=false',
    '-p:GenerateDocumentationFile=false',
    '-p:StaticWebAssetsEnabled=false',
    '-p:IsTransformWebConfigDisabled=true',
    '--nologo'
  )

  dotnet @publishArgs
  if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed for $runtime."
  }

  $executableName = if ($runtime.StartsWith('win-')) { 'Sb.Nuget.exe' } else { 'Sb.Nuget' }
  $executablePath = Join-Path $output $executableName

  if (-not (Test-Path $executablePath)) {
    throw "Publish completed but '$executablePath' was not found."
  }

  if (Test-Path (Join-Path $output 'wwwroot')) {
    Write-Warning "The publish output for $runtime contains wwwroot. Frontend assets should be embedded."
  }

  $configPath = Join-Path $output 'appsettings.json'
  if (Test-Path $configPath) {
    $config = Get-Content $configPath -Raw | ConvertFrom-Json
    $config | Add-Member -NotePropertyName PathBase -NotePropertyValue $normalizedBasePath -Force
    $config |
      ConvertTo-Json -Depth 20 |
      Set-Content -Path $configPath -Encoding utf8 -NoNewline
  }
  else {
    Write-Warning "appsettings.json was not found in '$output'. PathBase was not applied."
  }

  if ($runtime.StartsWith('win-')) {
    $launcher = @'
@echo off
cd /d "%~dp0"
if exist "%~dp0.bundle" rmdir /s /q "%~dp0.bundle"
if exist "%~dp0Data\.bundle" rmdir /s /q "%~dp0Data\.bundle"
if not exist "%~dp0Data\.tmp" mkdir "%~dp0Data\.tmp"
set "TMP=%~dp0Data\.tmp"
set "TEMP=%~dp0Data\.tmp"
set "DOTNET_BUNDLE_EXTRACT_BASE_DIR=%~dp0Data\.bundle"
"%~dp0Sb.Nuget.exe" %*
'@
    Set-Content -Path (Join-Path $output 'Sb.Nuget.cmd') -Value $launcher -Encoding ascii
  }
  else {
    $launcher = @'
#!/usr/bin/env sh
set -eu
DIR=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
cd "$DIR"
rm -rf "$DIR/.bundle" "$DIR/Data/.bundle"
mkdir -p "$DIR/Data/.tmp"
export TMPDIR="$DIR/Data/.tmp"
export TMP="$DIR/Data/.tmp"
export TEMP="$DIR/Data/.tmp"
export DOTNET_BUNDLE_EXTRACT_BASE_DIR="$DIR/Data/.bundle"
exec "$DIR/Sb.Nuget" "$@"
'@
    [System.IO.File]::WriteAllText(
      (Join-Path $output 'Sb.Nuget.sh'),
      $launcher.Replace("`r`n", "`n"),
      [System.Text.UTF8Encoding]::new($false)
    )
  }

  $sizeMb = [Math]::Round((Get-Item $executablePath).Length / 1MB, 2)
  Write-Host "  Output: $output"
  Write-Host "  Size:   $sizeMb MB"
}

Write-Host ''
Write-Host 'Publish complete.'
if ($targets -contains 'win-x64') {
  Write-Host '  Windows: artifacts/win-x64/Sb.Nuget.cmd'
}
if ($targets -contains 'linux-x64') {
  Write-Host '  Linux:   artifacts/linux-x64/Sb.Nuget.sh'
}

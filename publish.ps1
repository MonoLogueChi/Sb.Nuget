[CmdletBinding()]
param(
  [Parameter(Position = 0)]
  [ValidateSet('all', 'win', 'linux')]
  [string]$Platform = 'all',

  [switch]$Clean,
  [switch]$SkipFrontendBuild
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
Set-Location $root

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

if ($Clean -and (Test-Path 'artifacts')) {
  Write-Host 'Cleaning artifacts...'
  try {
    Get-ChildItem 'artifacts' -Force | Remove-Item -Recurse -Force -ErrorAction Stop
  }
  catch {
    throw "Could not clean artifacts. Close any running Sb.Nuget process and retry. $($_.Exception.Message)"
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

  if ($runtime.StartsWith('win-')) {
    $launcher = @'
@echo off
cd /d "%~dp0"
set "DOTNET_BUNDLE_EXTRACT_BASE_DIR=%~dp0.bundle"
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
export DOTNET_BUNDLE_EXTRACT_BASE_DIR="$DIR/.bundle"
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

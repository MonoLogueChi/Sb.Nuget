[CmdletBinding()]
param(
  [Parameter(Position = 0)]
  [string]$Path = (Get-Location).Path,

  [Parameter(Mandatory = $true)]
  [ValidateNotNullOrWhiteSpace()]
  [string]$Source,

  [string]$ApiKey,

  [switch]$AllowInsecureConnections,
  [switch]$SkipDuplicate,
  [switch]$IncludeSymbols
)

$ErrorActionPreference = 'Stop'

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
  throw 'dotnet was not found. Install the .NET SDK first.'
}

if (-not (Test-Path -LiteralPath $Path -PathType Container)) {
  throw "Directory not found: $Path"
}

$packages = @(
  Get-ChildItem -LiteralPath $Path -File -Recurse -Filter '*.nupkg' |
    Sort-Object FullName
)

if ($packages.Count -eq 0) {
  Write-Warning "No .nupkg files found under '$Path'."
  exit 0
}

Write-Host "Source: $Source"
Write-Host "Packages: $($packages.Count)"
if (-not $ApiKey -and $env:NUGET_API_KEY) {
  Write-Host 'Using NUGET_API_KEY from the environment.'
}

$succeeded = 0
$failed = [System.Collections.Generic.List[string]]::new()
$index = 0

foreach ($package in $packages) {
  $index++
  Write-Host ''
  Write-Host "[$index/$($packages.Count)] $($package.FullName)"

  $pushArgs = @(
    'nuget', 'push', $package.FullName,
    '--source', $Source
  )

  if ($ApiKey) {
    $pushArgs += @('--api-key', $ApiKey)
  }
  if ($AllowInsecureConnections) {
    $pushArgs += '--allow-insecure-connections'
  }
  if ($SkipDuplicate) {
    $pushArgs += '--skip-duplicate'
  }
  if (-not $IncludeSymbols) {
    $pushArgs += '--no-symbols'
  }

  try {
    & dotnet @pushArgs
    if ($LASTEXITCODE -eq 0) {
      $succeeded++
      Write-Host '  Success.'
    }
    else {
      $failed.Add($package.FullName)
      Write-Warning "  Failed with exit code $LASTEXITCODE."
    }
  }
  catch {
    $failed.Add($package.FullName)
    Write-Warning "  Failed: $($_.Exception.Message)"
  }
}

Write-Host ''
Write-Host "Done. Succeeded: $succeeded; Failed: $($failed.Count)."

if ($failed.Count -gt 0) {
  Write-Host 'Failed packages:'
  foreach ($item in $failed) {
    Write-Host "  $item"
  }
  exit 1
}

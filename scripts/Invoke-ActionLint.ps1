#Requires -Version 7.0
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$version = '1.7.12'
$architecture = [System.Runtime.InteropServices.RuntimeInformation]::ProcessArchitecture.ToString()
$platform = if ($IsWindows) { 'windows' } elseif ($IsLinux) { 'linux' } else { throw 'actionlint wrapper supports Windows and Linux.' }
$architecture = switch ($architecture) {
  'X64' { 'amd64' }
  'Arm64' { 'arm64' }
  default { throw "Unsupported actionlint architecture: $architecture" }
}

# Published v1.7.12 archive digests, checked against its release checksums.
# https://github.com/rhysd/actionlint/releases/tag/v1.7.12
$checksums = @{
  'windows_amd64' = '6e7241b51e6817ea6a047693d8e6fed13b31819c9a0dd6c5a726e1592d22f6e9'
  'windows_arm64' = 'cadcf7ea4efe3a68728893813643cebe1185e5b1d4be5b96245f65c9a4d5ea41'
  'linux_amd64' = '8aca8db96f1b94770f1b0d72b6dddcb1ebb8123cb3712530b08cc387b349a3d8'
  'linux_arm64' = '325e971b6ba9bfa504672e29be93c24981eeb1c07576d730e9f7c8805afff0c6'
}

$repositoryRoot = Split-Path $PSScriptRoot -Parent
$toolDirectory = Join-Path $repositoryRoot "artifacts/tools/actionlint/$version/$($platform)_$architecture"
$extension = if ($IsWindows) { 'zip' } else { 'tar.gz' }
$archiveName = "actionlint_$($version)_$($platform)_$architecture.$extension"
$archivePath = Join-Path $toolDirectory $archiveName
New-Item -ItemType Directory -Path $toolDirectory -Force | Out-Null
if (-not (Test-Path -LiteralPath $archivePath -PathType Leaf)) {
  Invoke-WebRequest -Uri "https://github.com/rhysd/actionlint/releases/download/v$version/$archiveName" -OutFile $archivePath
}

# Verify on every invocation and re-extract, rather than trusting a cached binary.
$actualChecksum = (Get-FileHash -LiteralPath $archivePath -Algorithm SHA256).Hash
if ($actualChecksum -ne $checksums["$($platform)_$architecture"]) {
  throw "actionlint archive checksum mismatch. Remove '$archivePath' and retry the download."
}

if ($IsWindows) {
  Expand-Archive -LiteralPath $archivePath -DestinationPath $toolDirectory -Force
} else {
  & tar -xzf $archivePath -C $toolDirectory actionlint
  if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

$executable = Join-Path $toolDirectory $(if ($IsWindows) { 'actionlint.exe' } else { 'actionlint' })
Push-Location $repositoryRoot
try {
  & $executable -version
  if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
  # Optional external linters are disabled so installed host tools cannot change the gate.
  & $executable '-shellcheck=' '-pyflakes='
  exit $LASTEXITCODE
} finally {
  Pop-Location
}

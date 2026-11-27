[CmdletBinding()]
param([string]$OutFile)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$cover = Join-Path $root 'module\preview.png'
if (-not $OutFile) { $OutFile = Join-Path $root 'workshop\preview.png' }
if ([IO.Path]::GetFullPath($OutFile) -ne [IO.Path]::GetFullPath($cover)) {
    Copy-Item -LiteralPath $cover -Destination $OutFile -Force
}

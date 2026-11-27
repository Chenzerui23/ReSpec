<#
.SYNOPSIS
    Builds tools\WorkshopItemUpdater\bin\UpdateItem.exe.

.DESCRIPTION
    Compiles UpdateItem.cs with the .NET Framework 4.8 compiler (no NuGet needed)
    against the Steamworks.NET assembly shipped with Mount & Blade II: Bannerlord,
    then copies Steamworks.NET.dll / steam_api64.dll / steam_appid.txt next to it.
#>
[CmdletBinding()]
param(
    [string]$BannerlordDir = $env:BANNERLORD_DIR
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

$candidates = @(
    $BannerlordDir,
    'D:\Steam\steamapps\common\Mount & Blade II Bannerlord',
    'C:\Program Files (x86)\Steam\steamapps\common\Mount & Blade II Bannerlord',
    'C:\Program Files\Steam\steamapps\common\Mount & Blade II Bannerlord',
    'D:\SteamLibrary\steamapps\common\Mount & Blade II Bannerlord',
    'E:\SteamLibrary\steamapps\common\Mount & Blade II Bannerlord'
)

$game = $null
foreach ($candidate in $candidates) {
    if (-not $candidate) { continue }
    if (Test-Path -LiteralPath (Join-Path $candidate 'bin\Win64_Shipping_Client\Steamworks.NET.dll')) {
        $game = $candidate
        break
    }
}

if (-not $game) {
    throw 'Mount & Blade II Bannerlord not found. Pass -BannerlordDir "<game folder>".'
}

$bin = Join-Path $game 'bin\Win64_Shipping_Client'
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    throw "C# compiler not found: $csc"
}

$outDir = Join-Path $root 'bin'
New-Item -ItemType Directory -Force $outDir | Out-Null

& $csc /nologo /platform:x64 /target:exe /optimize+ `
    "/out:$outDir\UpdateItem.exe" `
    "/r:$bin\Steamworks.NET.dll" `
    (Join-Path $root 'UpdateItem.cs')

if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed (exit $LASTEXITCODE)."
}

Copy-Item (Join-Path $bin 'Steamworks.NET.dll') $outDir -Force
Copy-Item (Join-Path $bin 'steam_api64.dll') $outDir -Force
Set-Content -Path (Join-Path $outDir 'steam_appid.txt') -Value '261550' -NoNewline

Write-Host "OK: $outDir\UpdateItem.exe"

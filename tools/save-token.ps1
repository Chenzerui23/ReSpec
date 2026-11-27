<#
.SYNOPSIS
    Stores (or rotates) a service token for reuse by other sessions and agents.

.DESCRIPTION
    Writes the token to a per-user folder and registers it with Git Credential Manager:
        %USERPROFILE%\.config\bannerlord-mods\<service>.token   (ACL: current user only)
    Never put tokens into a repository.

.EXAMPLE
    .\save-token.ps1 -Service github -Token "github_pat_..." -UserName Chenzerui23
    .\save-token.ps1 -Service gitee  -Token "..."             -UserName chenzerui23
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('github', 'gitee')]
    [string]$Service,

    [Parameter(Mandatory = $true)]
    [string]$Token,

    [string]$UserName
)

$ErrorActionPreference = 'Stop'
$dir = Join-Path $env:USERPROFILE '.config\bannerlord-mods'
New-Item -ItemType Directory -Force -Path $dir | Out-Null

$file = Join-Path $dir "$Service.token"
[System.IO.File]::WriteAllText($file, $Token.Trim())
icacls $dir /inheritance:r /grant:r "$($env:USERNAME):(F)" | Out-Null
icacls $file /inheritance:r /grant:r "$($env:USERNAME):(F)" | Out-Null

$hostName = if ($Service -eq 'github') { 'github.com' } else { 'gitee.com' }
if (-not $UserName) { $UserName = if ($Service -eq 'github') { 'Chenzerui23' } else { 'chenzerui23' } }

$input = Join-Path $dir '.approve.in'
[System.IO.File]::WriteAllText($input, "protocol=https`nhost=$hostName`nusername=$UserName`npassword=$($Token.Trim())`n`n")
cmd /c "git credential approve < `"$input`"" | Out-Null
Remove-Item -LiteralPath $input -Force

Write-Host "Saved $Service token to $file and registered it with Git Credential Manager."

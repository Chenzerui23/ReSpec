<#
.SYNOPSIS
    Prints the stored token for a service (github / gitee).

.DESCRIPTION
    Tokens live outside the repository, in a folder only the current Windows user can read:
        %USERPROFILE%\.config\bannerlord-mods\github.token
        %USERPROFILE%\.config\bannerlord-mods\gitee.token
    They are also registered with Git Credential Manager, so plain "git push" works
    without the token appearing in the remote URL.

.EXAMPLE
    .\get-token.ps1 -Service github
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('github', 'gitee')]
    [string]$Service
)

$path = Join-Path $env:USERPROFILE ".config\bannerlord-mods\$Service.token"
if (-not (Test-Path -LiteralPath $path)) {
    throw "No token stored for '$Service' (expected $path). Run save-token.ps1 first."
}

(Get-Content -LiteralPath $path -Raw).Trim()

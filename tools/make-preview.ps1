<#
.SYNOPSIS
    Generates workshop\preview.png (512x512 Steam Workshop preview image).
#>
[CmdletBinding()]
param(
    [string]$OutFile
)

$ErrorActionPreference = 'Stop'
if (-not $OutFile) { $OutFile = Join-Path (Split-Path -Parent $PSScriptRoot) 'workshop\preview.png' }
$size = 512

Add-Type -AssemblyName System.Drawing

$bitmap = New-Object System.Drawing.Bitmap $size, $size
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
$graphics.SmoothingMode = 'AntiAlias'
$graphics.TextRenderingHint = 'AntiAliasGridFit'
$graphics.Clear([System.Drawing.Color]::FromArgb(255, 24, 20, 16))

# Warm vignette / banner
$brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
    (New-Object System.Drawing.Point 0, 0),
    (New-Object System.Drawing.Point $size, $size),
    [System.Drawing.Color]::FromArgb(255, 46, 36, 26),
    [System.Drawing.Color]::FromArgb(255, 16, 13, 10))
$graphics.FillRectangle($brush, 0, 0, $size, $size)

$gold = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(255, 198, 160, 92)), 3
$graphics.DrawRectangle($gold, 14, 14, $size - 29, $size - 29)

$titleFont = New-Object System.Drawing.Font 'Galahad', 64, ([System.Drawing.FontStyle]::Bold)
$subFont = New-Object System.Drawing.Font 'Microsoft YaHei', 22
$smallFont = New-Object System.Drawing.Font 'Microsoft YaHei', 15, ([System.Drawing.FontStyle]::Regular)
$buttonFont = New-Object System.Drawing.Font 'Microsoft YaHei', 20, ([System.Drawing.FontStyle]::Bold)

$titleBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 232, 205, 148))
$textBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 214, 200, 176))
$buttonBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 92, 70, 40))
$buttonTextBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 240, 226, 198))

$graphics.DrawString('ReSpec', $titleFont, $titleBrush, 48, 92)
$graphics.DrawString('洗点 · 属性点 / 专精点', $subFont, $textBrush, 52, 190)
$graphics.DrawString('Mount & Blade II: Bannerlord v1.5.7', $smallFont, $textBrush, 52, 240)

# Mock button
$rect = New-Object System.Drawing.Rectangle 52, 330, 320, 74
$graphics.FillRectangle($buttonBrush, $rect)
$graphics.DrawRectangle($gold, $rect)
$graphics.DrawString('洗点 ReSpec', $buttonFont, $buttonTextBrush, 78, 350)

$graphics.DrawString('requires Harmony', $subFont, $textBrush, 52, 430)

$graphics.Dispose()
$directory = Split-Path -Parent $OutFile
if (-not (Test-Path -LiteralPath $directory)) { New-Item -ItemType Directory -Force -Path $directory | Out-Null }
$bitmap.Save($OutFile, [System.Drawing.Imaging.ImageFormat]::Png)
$bitmap.Dispose()
Write-Host "Wrote $OutFile"

<#
.SYNOPSIS
    ыЃхЪ MessengerProbe.dll фИчхЎяМцЕшщЎчЈщщЁу

.DESCRIPTION
    х ЅшНхИИцИцЏхЅНцИВчЎхКуTaleWorlds фЅххЇяМчЖххЅНхЗхЛКч MessengerProbe.dllяМ
    чДцЅфИшНшАшЎЁчЎуцЖщДхАфИфМшЏхЄчБЛх АцяМфИщшІхЏЈхЏцИИу

.EXAMPLE
    .\simulate-messenger.ps1
#>
[CmdletBinding()]
param(
    [string]$BannerlordDir = "D:\Steam\steamapps\common\Mount & Blade II Bannerlord",
    [string]$ModuleDll = "D:\deepseek\messenger-p0\dist\MessengerProbe\bin\Win64_Shipping_Client\MessengerProbe.dll"
)

$ErrorActionPreference = 'Stop'
$bin = Join-Path $BannerlordDir 'bin\Win64_Shipping_Client'
Get-ChildItem $bin -Filter 'TaleWorlds.*.dll' | Where-Object { $_.Name -ne 'TaleWorlds.Native.dll' } | ForEach-Object {
    try { [System.Reflection.Assembly]::LoadFrom($_.FullName) | Out-Null } catch { }
}

$mod = [System.Reflection.Assembly]::Load([System.IO.File]::ReadAllBytes($ModuleDll))
$engine = $mod.GetType('MessengerProbe.MessengerEngine')
$flags = [System.Reflection.BindingFlags]'Static,NonPublic'
$cost = $engine.GetMethod('ComputeCost', $flags)
$days = $engine.GetMethod('ComputeDays', $flags)
$fail = $engine.GetMethod('GetFailureReason', $flags)

Write-Host '=== cost (distance / normal / clan / ruler / at-war / relation+50) ==='
foreach ($d in 100, 300, 600, 1000) {
    $values = @(
        $cost.Invoke($null, @([float]$d, 0, $false, $false, $false)),
        $cost.Invoke($null, @([float]$d, 0, $false, $true, $false)),
        $cost.Invoke($null, @([float]$d, 0, $true, $false, $false)),
        $cost.Invoke($null, @([float]$d, 0, $false, $false, $true)),
        $cost.Invoke($null, @([float]$d, 50, $false, $false, $false))
    )
    Write-Host ("  d={0,-5} {1,-5} {2,-5} {3,-5} {4,-5} {5}" -f $d, $values[0], $values[1], $values[2], $values[3], $values[4])
}

Write-Host '=== days ==='
foreach ($d in 100, 300, 600, 1000, 3000) {
    Write-Host ("  d={0,-5} -> {1}" -f $d, $days.Invoke($null, @([float]$d, $false)))
}

$camp = [System.Reflection.Assembly]::LoadFrom((Join-Path $bin 'TaleWorlds.CampaignSystem.dll'))
$heroType = $camp.GetType('TaleWorlds.CampaignSystem.Hero')
$states = $camp.GetType('TaleWorlds.CampaignSystem.Hero+CharacterStates')

function New-Hero([string]$state) {
    $hero = [System.Runtime.Serialization.FormatterServices]::GetUninitializedObject($heroType)
    $field = $heroType.GetField('_heroState', [System.Reflection.BindingFlags]'Instance,NonPublic')
    $field.SetValue($hero, [Enum]::Parse($states, $state))
    return $hero
}

Write-Host '=== failure reasons ==='
foreach ($case in @('Dead', 'Prisoner', 'Active')) {
    $hero = New-Hero $case
    $reason = $fail.Invoke($null, @($hero))
    $text = if ($reason) { $reason } else { '(null: can talk)' }
    Write-Host ("  {0,-10} -> {1}" -f $case, $text)
}
Write-Host '(battle / siege need a real party object and are verified in game only)'

<#
.SYNOPSIS
    按真实物品数值（护甲/武器/箭/马）给远程兵种评分。

.DESCRIPTION
    数据源：Modules\SandBoxCore\ModuleData\
      - spnpccharacters.xml  兵种（技能、装备方案）
      - items\*.xml          物品数值（护甲、武器伤害、箭、马）
    输出：tools\ranged-scores.csv 与 docs\ranged-scores.md

    评分口径（0-100）：
      输出 OUT  = 100 * W * (0.15 + 0.85*S) / 0.50
                  W = (伤害/100) * (精度/100) * (弹速/100) * (攻速/100)
                  S = min(1, 技能/220)
      护甲 ARM  = min(100, (头*1.2 + 身 + 腿*0.8 + 臂*0.6) / 160 * 100)
      弹药 AMMO = min(100, 箭数/32*70 + 箭头伤害/5*30)
      坐骑 MNT  = min(100, 马速/60*50 + 机动/60*30 + 冲撞/20*20)
      成本 COST = 100 - (等级-11)/20*100
    综合：步弓 = 0.40OUT+0.25ARM+0.20AMMO+0.15COST
          弩手 = 0.45OUT+0.25ARM+0.15AMMO+0.15COST
          骑射 = 0.35OUT+0.20ARM+0.20MNT+0.15AMMO+0.10COST
#>
[CmdletBinding()]
param(
    [string]$GameDir = "D:\Steam\steamapps\common\Mount & Blade II Bannerlord",
    [string]$OutCsv = "D:\deepseek\tools\ranged-scores.csv",
    [string]$OutMd = "D:\deepseek\docs\ranged-scores.md"
)

$ErrorActionPreference = 'Stop'
$base = Join-Path $GameDir 'Modules\SandBoxCore\ModuleData'

$items = @{}
Get-ChildItem (Join-Path $base 'items') -Filter '*.xml' | ForEach-Object {
    $doc = [xml](Get-Content $_.FullName -Raw -Encoding UTF8)
    foreach ($it in $doc.SelectNodes('//Item')) { $items[$it.id] = $it }
}

$chars = [xml](Get-Content (Join-Path $base 'spnpccharacters.xml') -Raw -Encoding UTF8)
$rows = foreach ($n in $chars.SelectNodes('//NPCCharacter')) {
    if ($n.occupation -ne 'Soldier' -or $n.default_group -notin @('Ranged', 'HorseArcher')) { continue }

    $skills = @{}
    foreach ($s in $n.skills.skill) { $skills[$s.id] = [int]$s.value }
    $bow = [int]$skills['Bow']; $xbow = [int]$skills['Crossbow']
    if ($bow -eq 0 -and $xbow -eq 0) { continue }

    $acc = @{ H = 0.0; B = 0.0; L = 0.0; A = 0.0; Dmg = 0.0; Spd = 0.0; Acc = 0.0; Mis = 0.0
              AmmoDmg = 0.0; AmmoCount = 0.0; HorseSpd = 0.0; HorseMan = 0.0; HorseCharge = 0.0; N = 0 }

    foreach ($roster in $n.Equipments.EquipmentRoster) {
        $h = 0; $b = 0; $l = 0; $a = 0
        $dmg = 0; $spd = 0; $accv = 0; $mis = 0
        $ammoDmg = 0; $ammoCount = 0
        $horseSpd = 0; $horseMan = 0; $horseCharge = 0

        foreach ($e in $roster.equipment) {
            $id = $e.id -replace '^Item\.', ''
            if (-not $items.ContainsKey($id)) { continue }
            $it = $items[$id]

            $arm = $it.SelectSingleNode('.//Armor')
            if ($arm) {
                if ($e.slot -eq 'Head') { $h += [int]$arm.head_armor }
                if ($e.slot -eq 'Body') { $b += [int]$arm.body_armor; $l += [int]$arm.leg_armor; $a += [int]$arm.arm_armor }
                if ($e.slot -eq 'Leg') { $l += [int]$arm.leg_armor }
                if ($e.slot -eq 'Arm') { $a += [int]$arm.arm_armor }
                if ($e.slot -eq 'Cape') { $b += [int]$arm.body_armor }
            }

            $w = $it.SelectSingleNode('.//Weapon')
            if ($w) {
                if ($w.weapon_class -match 'Bow|Crossbow') {
                    $dmg = [int]$w.thrust_damage; $spd = [int]$w.speed_rating
                    $accv = [int]$w.accuracy; $mis = [int]$w.missile_speed
                }
                elseif ($w.weapon_class -match 'Arrow|Bolt') {
                    $ammoDmg = [int]$w.thrust_damage; $ammoCount = [int]$w.stack_amount
                }
            }

            $hh = $it.SelectSingleNode('.//Horse')
            if ($hh) {
                $horseSpd = [int]$hh.speed
                $horseMan = [int]$hh.maneuver
                $horseCharge = [int]$hh.charge_damage
            }
        }

        $acc.H += $h; $acc.B += $b; $acc.L += $l; $acc.A += $a
        $acc.Dmg += $dmg; $acc.Spd += $spd; $acc.Acc += $accv; $acc.Mis += $mis
        $acc.AmmoDmg += $ammoDmg; $acc.AmmoCount += $ammoCount
        $acc.HorseSpd += $horseSpd; $acc.HorseMan += $horseMan; $acc.HorseCharge += $horseCharge
        $acc.N++
    }

    $c = [math]::Max(1, $acc.N)
    $name = $n.id; if ($n.name -match '\}(.+)$') { $name = $matches[1] }
    [pscustomobject]@{
        Culture = $n.culture -replace '^Culture\.', ''
        Name = $name; Id = $n.id; Level = [int]$n.level; Group = $n.default_group
        Bow = $bow; Xbow = $xbow
        H = [math]::Round($acc.H / $c, 1); B = [math]::Round($acc.B / $c, 1)
        L = [math]::Round($acc.L / $c, 1); A = [math]::Round($acc.A / $c, 1)
        Dmg = [math]::Round($acc.Dmg / $c, 1); Spd = [math]::Round($acc.Spd / $c, 1)
        Acc = [math]::Round($acc.Acc / $c, 1); Mis = [math]::Round($acc.Mis / $c, 1)
        AmmoDmg = [math]::Round($acc.AmmoDmg / $c, 1); AmmoCount = [math]::Round($acc.AmmoCount / $c, 1)
        HorseSpd = [math]::Round($acc.HorseSpd / $c, 1); HorseMan = [math]::Round($acc.HorseMan / $c, 1)
        HorseCharge = [math]::Round($acc.HorseCharge / $c, 1)
    }
}

# 部分骑射兵种（如库塞特）的装备槽里没有马，游戏会按文化给默认马；这里用同文化马补齐。
foreach ($r in $rows) {
    if ($r.Group -eq 'HorseArcher' -and [double]$r.HorseSpd -eq 0) {
        $candidate = "$($r.Culture)_horse"
        if (-not $items.ContainsKey($candidate)) { $candidate = 'khuzait_horse' }
        if ($items.ContainsKey($candidate)) {
            $hh = $items[$candidate].SelectSingleNode('.//Horse')
            if ($hh) {
                $r.HorseSpd = [int]$hh.speed; $r.HorseMan = [int]$hh.maneuver; $r.HorseCharge = [int]$hh.charge_damage
            }
        }
    }
}

$scores = foreach ($r in $rows) {
    $skill = [math]::Max([double]$r.Bow, [double]$r.Xbow)
    if ($r.Group -eq 'HorseArcher' -or [double]$r.Xbow -le [double]$r.Bow) { $skill = [double]$r.Bow }
    $cat = if ($r.Group -eq 'HorseArcher') { '骑射手' } elseif ([double]$r.Xbow -gt [double]$r.Bow) { '弩手' } else { '步弓' }

    $w = ([double]$r.Dmg / 100) * ([double]$r.Acc / 100) * ([double]$r.Mis / 100) * ([double]$r.Spd / 100)
    $s = [math]::Min(1.0, $skill / 220)
    $out = [math]::Min(100, 100 * $w * (0.15 + 0.85 * $s) / 0.50)

    $armRaw = [double]$r.H * 1.2 + [double]$r.B + [double]$r.L * 0.8 + [double]$r.A * 0.6
    $arm = [math]::Min(100, $armRaw / 160 * 100)
    $ammo = [math]::Min(100, [double]$r.AmmoCount / 32 * 70 + [double]$r.AmmoDmg / 5 * 30)
    $mnt = if ([double]$r.HorseSpd -gt 0) {
        [math]::Min(100, [double]$r.HorseSpd / 60 * 50 + [double]$r.HorseMan / 60 * 30 + [double]$r.HorseCharge / 20 * 20)
    } else { 0 }
    $cost = [math]::Max(0, 100 - (([double]$r.Level - 11) / 20 * 100))

    $total = if ($cat -eq '步弓') { 0.40 * $out + 0.25 * $arm + 0.20 * $ammo + 0.15 * $cost }
             elseif ($cat -eq '弩手') { 0.45 * $out + 0.25 * $arm + 0.15 * $ammo + 0.15 * $cost }
             else { 0.35 * $out + 0.20 * $arm + 0.20 * $mnt + 0.15 * $ammo + 0.10 * $cost }

    [pscustomobject]@{
        Cat = $cat; Culture = $r.Culture; Name = $r.Name; Level = $r.Level; Skill = [int]$skill
        Dmg = $r.Dmg; Spd = $r.Spd; Acc = $r.Acc
        Armor = [math]::Round($armRaw, 0)
        Out = [math]::Round($out, 0); Arm = [math]::Round($arm, 0)
        Ammo = [math]::Round($ammo, 0); Mount = [math]::Round($mnt, 0); Cost = [math]::Round($cost, 0)
        Total = [math]::Round($total, 1)
    }
}

$scores | Sort-Object Cat, @{ Expression = 'Total'; Descending = $true } |
    Export-Csv $OutCsv -NoTypeInformation -Encoding UTF8

$md = @('# 远程兵种评分（数据驱动）', '')
foreach ($cat in @('步弓', '弩手', '骑射手')) {
    $md += "## $cat"
    $md += ''
    $md += '| 势力 | 兵种 | 等级 | 技能 | 伤害 | 攻速 | 精度 | 护甲 | 输出 | 护甲分 | 弹药 | 坐骑 | 成本 | 总分 |'
    $md += '| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |'
    foreach ($s in ($scores | Where-Object { $_.Cat -eq $cat } | Sort-Object Total -Descending)) {
        $md += "| $($s.Culture) | $($s.Name) | $($s.Level) | $($s.Skill) | $($s.Dmg) | $($s.Spd) | $($s.Acc) | $($s.Armor) | $($s.Out) | $($s.Arm) | $($s.Ammo) | $($s.Mount) | $($s.Cost) | **$($s.Total)** |"
    }
    $md += ''
}
New-Item -ItemType Directory -Force -Path (Split-Path $OutMd) | Out-Null
$md -join "`r`n" | Set-Content $OutMd -Encoding UTF8

Write-Output "CSV: $OutCsv"
Write-Output "MD : $OutMd"

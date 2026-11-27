<#
.SYNOPSIS
    远程兵种评分 v2：补上盾牌与近战（近战为刃部估算）。

.DESCRIPTION
    新增字段：
      ShieldHp / ShieldArmor   盾牌耐久与格挡护甲（远程对射关键）
      MeleeFactor              近战武器刃部 damage_factor（估算用）
      MeleeLength              近战武器长度
    新增分数：
      TotalPure   纯远程分（同 v1）
      TotalMix    综合分 = 0.40远程输出 + 0.25护甲 + 0.15近战 + 0.10弹药 + 0.10成本
                  骑射 = 0.35远程 + 0.20护甲 + 0.20坐骑 + 0.10近战 + 0.10弹药 + 0.05成本
      TotalDuel   对射分 = 0.55远程输出 + 0.45×(0.6护甲 + 0.4盾牌)
#>
[CmdletBinding()]
param(
    [string]$GameDir = "D:\Steam\steamapps\common\Mount & Blade II Bannerlord",
    [string]$OutCsv = "D:\deepseek\tools\ranged-scores-v5.csv"
)
$ErrorActionPreference = 'Stop'
$base = Join-Path $GameDir 'Modules\SandBoxCore\ModuleData'
$native = Join-Path $GameDir 'Modules\Native\ModuleData'

$items = @{}
Get-ChildItem (Join-Path $base 'items') -Filter '*.xml' | ForEach-Object {
    $doc = [xml](Get-Content $_.FullName -Raw -Encoding UTF8)
    foreach ($it in $doc.SelectNodes('//Item')) { $items[$it.id] = $it }
    foreach ($it in $doc.SelectNodes('//CraftedItem')) { $items[$it.id] = $it }
}

$pieces = @{}
$cp = [xml](Get-Content (Join-Path $native 'crafting_pieces.xml') -Raw -Encoding UTF8)
foreach ($p in $cp.SelectNodes('//CraftingPiece')) { $pieces[$p.id] = $p }

$cnNames = @{}
$cnFile = Join-Path $base 'Languages\CNs\std_spnpccharacters_xml-zho-CN.xml'
if (Test-Path $cnFile) {
    $cnDoc = [xml](Get-Content $cnFile -Raw -Encoding UTF8)
    foreach ($s in $cnDoc.SelectNodes('//string')) { $cnNames[$s.id] = $s.text }
}

$chars = [xml](Get-Content (Join-Path $base 'spnpccharacters.xml') -Raw -Encoding UTF8)
$rows = foreach ($n in $chars.SelectNodes('//NPCCharacter')) {
    if ($n.occupation -ne 'Soldier' -or $n.default_group -notin @('Ranged', 'HorseArcher')) { continue }
    $skills = @{}
    foreach ($s in $n.skills.skill) { $skills[$s.id] = [int]$s.value }
    $bow = [int]$skills['Bow']; $xbow = [int]$skills['Crossbow']
    if ($bow -eq 0 -and $xbow -eq 0) { continue }

    $acc = @{ H = 0.0; B = 0.0; L = 0.0; A = 0.0; Dmg = 0.0; Spd = 0.0; Acc = 0.0; Mis = 0.0
              AmmoDmg = 0.0; AmmoCount = 0.0; horseSpd = 0.0; horseMan = 0.0; horseCharge = 0.0
              ShieldHp = 0.0; ShieldArmor = 0.0; MeleeFactor = 0.0; MeleeLen = 0.0; N = 0 }

    foreach ($roster in $n.Equipments.EquipmentRoster) {
        $h = 0; $b = 0; $l = 0; $a = 0
        $dmg = 0; $spd = 0; $accv = 0; $mis = 0; $ammoDmg = 0; $ammoCount = 0
        $hs = 0; $hm = 0; $hc = 0; $shp = 0; $sarm = 0; $mfac = 0; $mlen = 0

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
                elseif ($w.weapon_class -match 'Shield' -or $it.Type -eq 'Shield') {
                    $shp = [int]$w.hit_points; $sarm = [int]$w.body_armor
                }
                elseif ($w.weapon_class -match 'Sword|Axe|Mace|Polearm|Dagger|Club') {
                    $swing = [int]$w.swing_damage; $thrust = [int]$w.thrust_damage
                    $wlen = [int]$w.weapon_length
                    $mfac = [math]::Max($swing, $thrust); $mlen = $wlen
                }
            }

            $hh = $it.SelectSingleNode('.//Horse')
            if ($hh) { $hs = [int]$hh.speed; $hm = [int]$hh.maneuver; $hc = [int]$hh.charge_damage }

            # CraftedItem: 用刃部 damage_factor 估算近战强度
            if ($it.LocalName -eq 'CraftedItem' -and $mfac -eq 0) {
                $blade = $it.SelectSingleNode("./Pieces/Piece[@Type='Blade']")
                if ($blade) {
                    $piece = $pieces[$blade.id]
                    if ($piece) {
                        $th = $piece.SelectSingleNode('.//Thrust')
                        $sw = $piece.SelectSingleNode('.//Swing')
                        $tf = if ($th) { [double]$th.damage_factor } else { 0 }
                        $sf = if ($sw) { [double]$sw.damage_factor } else { 0 }
                        $mfac = [math]::Max($tf, $sf) * 10
                        $mlen = [double]$piece.length
                    }
                }
            }
        }

        $acc.H += $h; $acc.B += $b; $acc.L += $l; $acc.A += $a
        $acc.Dmg += $dmg; $acc.Spd += $spd; $acc.Acc += $accv; $acc.Mis += $mis
        $acc.AmmoDmg += $ammoDmg; $acc.AmmoCount += $ammoCount
        $acc.horseSpd += $hs; $acc.horseMan += $hm; $acc.horseCharge += $hc
        $acc.ShieldHp += $shp; $acc.ShieldArmor += $sarm
        $acc.MeleeFactor += $mfac; $acc.MeleeLen += $mlen
        $acc.N++
    }

    $c = [math]::Max(1, $acc.N)
    $name = $n.id; $nameCn = $null
    if ($n.name -match '\{=([^}]+)\}(.+)$') {
        $key = $matches[1]; $name = $matches[2]
        if ($cnNames.ContainsKey($key)) { $nameCn = $cnNames[$key] }
    }
    if (-not $nameCn) { $nameCn = $name }
    [pscustomobject]@{
        Culture = $n.culture -replace '^Culture\.', ''; Name = $name; NameCn = $nameCn; Id = $n.id
        Level = [int]$n.level; Group = $n.default_group; Bow = $bow; Xbow = $xbow
        H = [math]::Round($acc.H/$c,1); B = [math]::Round($acc.B/$c,1)
        L = [math]::Round($acc.L/$c,1); A = [math]::Round($acc.A/$c,1)
        Dmg = [math]::Round($acc.Dmg/$c,1); Spd = [math]::Round($acc.Spd/$c,1)
        Acc = [math]::Round($acc.Acc/$c,1); Mis = [math]::Round($acc.Mis/$c,1)
        AmmoDmg = [math]::Round($acc.AmmoDmg/$c,1); AmmoCount = [math]::Round($acc.AmmoCount/$c,1)
        HorseSpd = [math]::Round($acc.horseSpd/$c,1); HorseMan = [math]::Round($acc.horseMan/$c,1)
        HorseCharge = [math]::Round($acc.horseCharge/$c,1)
        ShieldHp = [math]::Round($acc.ShieldHp/$c,1); ShieldArmor = [math]::Round($acc.ShieldArmor/$c,1)
        MeleeFactor = [math]::Round($acc.MeleeFactor/$c,1); MeleeLen = [math]::Round($acc.MeleeLen/$c,1)
    }
}

foreach ($r in $rows) {
    if ($r.Group -eq 'HorseArcher' -and [double]$r.HorseSpd -eq 0) {
        $cand = "$($r.Culture)_horse"
        if (-not $items.ContainsKey($cand)) { $cand = 'khuzait_horse' }
        if ($items.ContainsKey($cand)) {
            $hh = $items[$cand].SelectSingleNode('.//Horse')
            if ($hh) { $r.HorseSpd = [int]$hh.speed; $r.HorseMan = [int]$hh.maneuver; $r.HorseCharge = [int]$hh.charge_damage }
        }
    }
}

$scores = foreach ($r in $rows) {
    $skill = [math]::Max([double]$r.Bow, [double]$r.Xbow)
    if ($r.Group -eq 'HorseArcher' -or [double]$r.Xbow -le [double]$r.Bow) { $skill = [double]$r.Bow }
    $cat = if ($r.Group -eq 'HorseArcher') { '骑射手' } elseif ([double]$r.Xbow -gt [double]$r.Bow) { '弩手' } else { '步弓' }

    $w = ([double]$r.Dmg/100)*([double]$r.Acc/100)*([double]$r.Mis/100)*([double]$r.Spd/100)
    $s = [math]::Min(1.0, $skill/220)
    $out = [math]::Min(100, 100*$w*(0.15+0.85*$s)/0.50)

    $armRaw = [double]$r.H*1.2 + [double]$r.B + [double]$r.L*0.8 + [double]$r.A*0.6
    $arm = [math]::Min(100, $armRaw/160*100)
    $ammo = [math]::Min(100, [double]$r.AmmoCount/32*70 + [double]$r.AmmoDmg/5*30)
    $mnt = if ([double]$r.HorseSpd -gt 0) { [math]::Min(100, [double]$r.HorseSpd/60*50 + [double]$r.HorseMan/60*30 + [double]$r.HorseCharge/20*20) } else { 0 }
    $cost = [math]::Max(0, 100 - (([double]$r.Level-11)/20*100))
    $melee = [math]::Min(100, [double]$r.MeleeFactor/45*70 + [double]$r.MeleeLen/250*30)
    $shield = [math]::Min(100, [double]$r.ShieldHp/500*60 + [double]$r.ShieldArmor/30*40)

    # v3：去掉成本，弓手输出权重拉到 60%
    $pure = if ($cat -eq '步弓') { 0.60*$out+0.25*$arm+0.15*$ammo }
            elseif ($cat -eq '弩手') { 0.55*$out+0.25*$arm+0.20*$ammo }
            else { 0.45*$out+0.20*$arm+0.20*$mnt+0.15*$ammo }

    # 肉搏分：近战武器 + 盾牌（背盾近战时可用）
    $brawl = 0.70*$melee + 0.30*$shield

    $mix = if ($cat -eq '步弓') { 0.50*$out+0.20*$arm+0.15*$brawl+0.15*$ammo }
           elseif ($cat -eq '弩手') { 0.50*$out+0.20*$arm+0.15*$brawl+0.15*$ammo }
           else { 0.40*$out+0.18*$arm+0.18*$mnt+0.12*$brawl+0.12*$ammo }

    # 背盾在射击时不挡箭：对射只看输出与护甲
    $duel = 0.60*$out + 0.40*$arm

    [pscustomobject]@{
        Cat = $cat; Culture = $r.Culture; Name = $r.Name; NameCn = $r.NameCn; Level = $r.Level; Skill = [int]$skill
        H = $r.H; B = $r.B; L = $r.L; A = $r.A
        AmmoDmg = $r.AmmoDmg; AmmoCount = $r.AmmoCount
        HorseSpd = $r.HorseSpd; HorseMan = $r.HorseMan; HorseCharge = $r.HorseCharge
        MeleeLen = $r.MeleeLen; W = [math]::Round($w, 4); S = [math]::Round($s, 4)
        ArmRaw = [math]::Round($armRaw, 1)
        Dmg = $r.Dmg; Spd = $r.Spd; Acc = $r.Acc; Armor = [math]::Round($armRaw,0)
        Out = [math]::Round($out,0); Arm = [math]::Round($arm,0); Ammo = [math]::Round($ammo,0)
        Mount = [math]::Round($mnt,0); Cost = [math]::Round($cost,0)
        Melee = [math]::Round($melee,0); Shield = [math]::Round($shield,0); Brawl = [math]::Round($brawl,0)
        ShieldHp = $r.ShieldHp; MeleeFactor = $r.MeleeFactor
        TotalPure = [math]::Round($pure,1); TotalMix = [math]::Round($mix,1); TotalDuel = [math]::Round($duel,1)
    }
}

$scores | Sort-Object Cat, @{ Expression = 'TotalPure'; Descending = $true } |
    Export-Csv $OutCsv -NoTypeInformation -Encoding UTF8
Write-Output "CSV: $OutCsv"

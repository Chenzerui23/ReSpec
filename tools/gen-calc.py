# -*- coding: utf-8 -*-
"""生成逐兵种计算过程文档 docs/ranged-calc.md"""
import csv
from collections import defaultdict

CSV = r"D:\deepseek\tools\ranged-scores-v2.csv"
OUT = r"D:\deepseek\docs\ranged-calc.md"

CAT_ORDER = ["步弓", "弩手", "骑射手"]


def num(v):
    try:
        return float(v)
    except Exception:
        return 0.0


def compute(r):
    skill = num(r["Skill"])
    dmg, spd, acc = num(r["Dmg"]), num(r["Spd"]), num(r["Acc"])
    mis = num(r.get("Mis", 0)) or 1.0
    # Mis 列没有导出时用 1.0 占位；实际 W 已由脚本给出
    w = num(r["W"])
    s = num(r["S"])
    out = 100 * w * (0.15 + 0.85 * s) / 0.50

    h, b, l, a = num(r["H"]), num(r["B"]), num(r["L"]), num(r["A"])
    arm_raw = h * 1.2 + b + l * 0.8 + a * 0.6
    arm = min(100, arm_raw / 160 * 100)

    ammo = min(100, num(r["AmmoCount"]) / 32 * 70 + num(r["AmmoDmg"]) / 5 * 30)
    horse = num(r["HorseSpd"])
    mount = min(100, horse / 60 * 50 + num(r["HorseMan"]) / 60 * 30 + num(r["HorseCharge"]) / 20 * 20) if horse else 0
    cost = max(0, 100 - (num(r["Level"]) - 11) / 20 * 100)
    melee = min(100, num(r["MeleeFactor"]) / 45 * 70 + num(r["MeleeLen"]) / 250 * 30)
    shield = min(100, num(r["ShieldHp"]) / 500 * 60 + num(r["ShieldHp"]) / 30 * 0)

    cat = r["Cat"]
    if cat == "步弓":
        pure = 0.40 * out + 0.25 * arm + 0.20 * ammo + 0.15 * cost
        mix = 0.40 * out + 0.25 * arm + 0.15 * melee + 0.10 * ammo + 0.10 * cost
    elif cat == "弩手":
        pure = 0.45 * out + 0.25 * arm + 0.15 * ammo + 0.15 * cost
        mix = 0.40 * out + 0.25 * arm + 0.15 * melee + 0.10 * ammo + 0.10 * cost
    else:
        pure = 0.35 * out + 0.20 * arm + 0.20 * mount + 0.15 * ammo + 0.10 * cost
        mix = 0.35 * out + 0.20 * arm + 0.20 * mount + 0.10 * melee + 0.10 * ammo + 0.05 * cost
    duel = 0.55 * out + 0.45 * (0.6 * arm + 0.4 * shield)
    return dict(out=out, arm=arm, arm_raw=arm_raw, ammo=ammo, mount=mount, cost=cost,
                melee=melee, shield=shield, pure=pure, mix=mix, duel=duel)


def block(r):
    c = compute(r)
    name = r["NameCn"] or r["Name"]
    lv = int(num(r["Level"]))
    tier = {11: "T2", 16: "T3", 21: "T4", 26: "T5", 31: "T6"}.get(lv, f"Lv{lv}")
    lines = [f"### {name}（{r['Cat']} · {tier}）", ""]

    lines.append(f"- 输入：技能 {int(num(r['Skill']))}｜伤害 {r['Dmg']}｜攻速 {r['Spd']}｜精度 {r['Acc']}｜"
                 f"护甲 头{r['H']}/身{r['B']}/腿{r['L']}/臂{r['A']}｜"
                 f"箭 {r['AmmoCount']} 支×伤害 {r['AmmoDmg']}")
    if num(r["HorseSpd"]):
        lines.append(f"- 坐骑：速度 {r['HorseSpd']}｜机动 {r['HorseMan']}｜冲撞 {r['HorseCharge']}")
    if num(r["ShieldHp"]):
        lines.append(f"- 盾牌：耐久 {r['ShieldHp']}")
    lines.append("")

    lines.append(f"- **输出**：W = {num(r['W']):.3f}，S = {num(r['S']):.3f}")
    lines.append(f"  OUT = 100 × {num(r['W']):.3f} × (0.15 + 0.85 × {num(r['S']):.3f}) / 0.50 = **{c['out']:.1f}**")
    lines.append(f"- **护甲**：{r['H']}×1.2 + {r['B']} + {r['L']}×0.8 + {r['A']}×0.6 = {c['arm_raw']:.1f}")
    lines.append(f"  ARM = {c['arm_raw']:.1f} / 160 × 100 = **{c['arm']:.1f}**")
    lines.append(f"- **弹药**：{r['AmmoCount']}/32×70 + {r['AmmoDmg']}/5×30 = **{c['ammo']:.1f}**")
    if r["Cat"] == "骑射手":
        lines.append(f"- **坐骑**：{r['HorseSpd']}/60×50 + {r['HorseMan']}/60×30 + {r['HorseCharge']}/20×20 = **{c['mount']:.1f}**")
    lines.append(f"- **成本**：100 − ({lv}−11)/20×100 = **{c['cost']:.1f}**")
    lines.append(f"- **近战**：{r['MeleeFactor']}/45×70 + {r['MeleeLen']}/250×30 = **{c['melee']:.1f}**")
    if num(r["ShieldHp"]):
        lines.append(f"- **盾牌**：{r['ShieldHp']}/500×60 = **{c['shield']:.1f}**")
    lines.append("")

    if r["Cat"] == "步弓":
        lines.append(f"- 纯远程 = 0.40×{c['out']:.1f} + 0.25×{c['arm']:.1f} + 0.20×{c['ammo']:.1f} + 0.15×{c['cost']:.1f} = **{c['pure']:.1f}**")
        lines.append(f"- 综合 = 0.40×{c['out']:.1f} + 0.25×{c['arm']:.1f} + 0.15×{c['melee']:.1f} + 0.10×{c['ammo']:.1f} + 0.10×{c['cost']:.1f} = **{c['mix']:.1f}**")
    elif r["Cat"] == "弩手":
        lines.append(f"- 纯远程 = 0.45×{c['out']:.1f} + 0.25×{c['arm']:.1f} + 0.15×{c['ammo']:.1f} + 0.15×{c['cost']:.1f} = **{c['pure']:.1f}**")
        lines.append(f"- 综合 = 0.40×{c['out']:.1f} + 0.25×{c['arm']:.1f} + 0.15×{c['melee']:.1f} + 0.10×{c['ammo']:.1f} + 0.10×{c['cost']:.1f} = **{c['mix']:.1f}**")
    else:
        lines.append(f"- 纯远程 = 0.35×{c['out']:.1f} + 0.20×{c['arm']:.1f} + 0.20×{c['mount']:.1f} + 0.15×{c['ammo']:.1f} + 0.10×{c['cost']:.1f} = **{c['pure']:.1f}**")
        lines.append(f"- 综合 = 0.35×{c['out']:.1f} + 0.20×{c['arm']:.1f} + 0.20×{c['mount']:.1f} + 0.10×{c['melee']:.1f} + 0.10×{c['ammo']:.1f} + 0.05×{c['cost']:.1f} = **{c['mix']:.1f}**")
    lines.append(f"- 对射 = 0.55×{c['out']:.1f} + 0.45×(0.6×{c['arm']:.1f} + 0.4×{c['shield']:.1f}) = **{c['duel']:.1f}**")
    lines.append("")
    return "\n".join(lines)


def main():
    with open(CSV, encoding="utf-8-sig") as f:
        rows = list(csv.DictReader(f))

    rows.sort(key=lambda r: (CAT_ORDER.index(r["Cat"]), -compute(r)["mix"]))
    parts = ["# 远程兵种评分：逐兵种计算过程", "",
             "数据来自游戏 XML（兵种技能 + 物品数值），公式见文末。", ""]
    current = None
    for r in rows:
        if r["Cat"] != current:
            current = r["Cat"]
            parts.append(f"## {current}")
            parts.append("")
        parts.append(block(r))

    parts += ["## 公式汇总", "",
              "```",
              "W     = 伤害/100 × 精度/100 × 弹速/100 × 攻速/100",
              "S     = min(1, 技能/220)",
              "输出  = 100 × W × (0.15 + 0.85×S) / 0.50",
              "护甲  = 头×1.2 + 身 + 腿×0.8 + 臂×0.6，再 /160×100",
              "弹药  = 箭数/32×70 + 箭头伤害/5×30",
              "坐骑  = 马速/60×50 + 机动/60×30 + 冲撞/20×20",
              "成本  = 100 − (等级−11)/20×100",
              "近战  = 刃部伤害因子/45×70 + 长度/250×30",
              "盾牌  = 盾耐久/500×60",
              "步弓：纯 = 0.40输出+0.25护甲+0.20弹药+0.15成本",
              "      综 = 0.40输出+0.25护甲+0.15近战+0.10弹药+0.10成本",
              "弩手：纯 = 0.45输出+0.25护甲+0.15弹药+0.15成本",
              "      综 = 0.40输出+0.25护甲+0.15近战+0.10弹药+0.10成本",
              "骑射：纯 = 0.35输出+0.20护甲+0.20坐骑+0.15弹药+0.10成本",
              "      综 = 0.35输出+0.20护甲+0.20坐骑+0.10近战+0.10弹药+0.05成本",
              "对射  = 0.55输出 + 0.45×(0.6护甲 + 0.4盾牌)",
              "```", ""]

    with open(OUT, "w", encoding="utf-8") as f:
        f.write("\n".join(parts))
    print(OUT)


if __name__ == "__main__":
    main()

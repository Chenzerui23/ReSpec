# -*- coding: utf-8 -*-
"""v3（无成本、弓手输出权重 60%）逐兵种计算过程 → docs/ranged-calc-v5.md"""
import csv

CSV = r"D:\deepseek\tools\ranged-scores-v5.csv"
OUT = r"D:\deepseek\docs\ranged-calc-v5.md"
CAT_ORDER = ["步弓", "弩手", "骑射手"]


def num(v):
    try:
        return float(v)
    except Exception:
        return 0.0


def compute(r):
    w, s = num(r["W"]), num(r["S"])
    out = 100 * w * (0.15 + 0.85 * s) / 0.50

    h, b, l, a = num(r["H"]), num(r["B"]), num(r["L"]), num(r["A"])
    arm_raw = h * 1.2 + b + l * 0.8 + a * 0.6
    arm = min(100, arm_raw / 160 * 100)

    ammo = min(100, num(r["AmmoCount"]) / 32 * 70 + num(r["AmmoDmg"]) / 5 * 30)
    horse = num(r["HorseSpd"])
    mount = min(100, horse / 60 * 50 + num(r["HorseMan"]) / 60 * 30 + num(r["HorseCharge"]) / 20 * 20) if horse else 0
    melee = min(100, num(r["MeleeFactor"]) / 45 * 70 + num(r["MeleeLen"]) / 250 * 30)
    shield = min(100, num(r["ShieldHp"]) / 500 * 60)
    brawl = 0.70 * melee + 0.30 * shield

    cat = r["Cat"]
    if cat == "步弓":
        pure = 0.60 * out + 0.25 * arm + 0.15 * ammo
        mix = 0.50 * out + 0.20 * arm + 0.15 * brawl + 0.15 * ammo
    elif cat == "弩手":
        pure = 0.55 * out + 0.25 * arm + 0.20 * ammo
        mix = 0.50 * out + 0.20 * arm + 0.15 * brawl + 0.15 * ammo
    else:
        pure = 0.45 * out + 0.20 * arm + 0.20 * mount + 0.15 * ammo
        mix = 0.40 * out + 0.18 * arm + 0.18 * mount + 0.12 * brawl + 0.12 * ammo
    duel = 0.60 * out + 0.40 * arm
    return dict(out=out, arm=arm, arm_raw=arm_raw, ammo=ammo, mount=mount,
                melee=melee, shield=shield, brawl=brawl, pure=pure, mix=mix, duel=duel)


def block(r):
    c = compute(r)
    name = r["NameCn"] or r["Name"]
    lv = int(num(r["Level"]))
    tier = {11: "T2", 16: "T3", 21: "T4", 26: "T5", 31: "T6"}.get(lv, f"Lv{lv}")
    L = [f"### {name}（{r['Cat']} · {tier}）", ""]
    L.append(f"- 输入：技能 {int(num(r['Skill']))}｜伤害 {r['Dmg']}｜攻速 {r['Spd']}｜精度 {r['Acc']}｜"
             f"护甲 头{r['H']}/身{r['B']}/腿{r['L']}/臂{r['A']}｜箭 {r['AmmoCount']} 支×伤害 {r['AmmoDmg']}")
    if num(r["HorseSpd"]):
        L.append(f"- 坐骑：速度 {r['HorseSpd']}｜机动 {r['HorseMan']}｜冲撞 {r['HorseCharge']}")
    if num(r["ShieldHp"]):
        L.append(f"- 盾牌：耐久 {r['ShieldHp']}")
    L.append("")
    L.append(f"- **输出**：W = {num(r['W']):.3f}，S = {num(r['S']):.3f}")
    L.append(f"  OUT = 100 × {num(r['W']):.3f} × (0.15 + 0.85 × {num(r['S']):.3f}) / 0.50 = **{c['out']:.1f}**")
    L.append(f"- **护甲**：{r['H']}×1.2 + {r['B']} + {r['L']}×0.8 + {r['A']}×0.6 = {c['arm_raw']:.1f}")
    L.append(f"  ARM = {c['arm_raw']:.1f} / 160 × 100 = **{c['arm']:.1f}**")
    L.append(f"- **弹药**：{r['AmmoCount']}/32×70 + {r['AmmoDmg']}/5×30 = **{c['ammo']:.1f}**")
    if r["Cat"] == "骑射手":
        L.append(f"- **坐骑**：{r['HorseSpd']}/60×50 + {r['HorseMan']}/60×30 + {r['HorseCharge']}/20×20 = **{c['mount']:.1f}**")
    L.append(f"- **近战**：{r['MeleeFactor']}/45×70 + {r['MeleeLen']}/250×30 = **{c['melee']:.1f}**")
    L.append(f"- **肉搏**：0.70×{c['melee']:.1f} + 0.30×{c['shield']:.1f} = **{c['brawl']:.1f}**")
    if num(r["ShieldHp"]):
        L.append(f"- **盾牌**：{r['ShieldHp']}/500×60 = **{c['shield']:.1f}**")
    L.append("")
    if r["Cat"] == "步弓":
        L.append(f"- 纯远程 = 0.60×{c['out']:.1f} + 0.25×{c['arm']:.1f} + 0.15×{c['ammo']:.1f} = **{c['pure']:.1f}**")
        L.append(f"- 综合 = 0.50×{c['out']:.1f} + 0.20×{c['arm']:.1f} + 0.15×{c['brawl']:.1f} + 0.15×{c['ammo']:.1f} = **{c['mix']:.1f}**")
    elif r["Cat"] == "弩手":
        L.append(f"- 纯远程 = 0.55×{c['out']:.1f} + 0.25×{c['arm']:.1f} + 0.20×{c['ammo']:.1f} = **{c['pure']:.1f}**")
        L.append(f"- 综合 = 0.50×{c['out']:.1f} + 0.20×{c['arm']:.1f} + 0.15×{c['brawl']:.1f} + 0.15×{c['ammo']:.1f} = **{c['mix']:.1f}**")
    else:
        L.append(f"- 纯远程 = 0.45×{c['out']:.1f} + 0.20×{c['arm']:.1f} + 0.20×{c['mount']:.1f} + 0.15×{c['ammo']:.1f} = **{c['pure']:.1f}**")
        L.append(f"- 综合 = 0.40×{c['out']:.1f} + 0.18×{c['arm']:.1f} + 0.18×{c['mount']:.1f} + 0.12×{c['brawl']:.1f} + 0.12×{c['ammo']:.1f} = **{c['mix']:.1f}**")
    L.append(f"- 对射 = 0.60×{c['out']:.1f} + 0.40×{c['arm']:.1f} = **{c['duel']:.1f}**（背盾不挡正面箭）")
    L.append("")
    return "\n".join(L)


def main():
    with open(CSV, encoding="utf-8-sig") as f:
        rows = list(csv.DictReader(f))
    rows.sort(key=lambda r: (CAT_ORDER.index(r["Cat"]), -compute(r)["mix"]))
    parts = ["# 远程兵种评分 v5：逐兵种计算过程（无成本 + 肉搏分含盾）", "",
             "数据来自游戏 XML（兵种技能 + 物品数值）。", ""]
    cur = None
    for r in rows:
        if r["Cat"] != cur:
            cur = r["Cat"]
            parts += [f"## {cur}", ""]
        parts.append(block(r))
    parts += ["## 公式汇总", "", "```",
              "W     = 伤害/100 × 精度/100 × 弹速/100 × 攻速/100",
              "S     = min(1, 技能/220)",
              "输出  = 100 × W × (0.15 + 0.85×S) / 0.50",
              "护甲  = 头×1.2 + 身 + 腿×0.8 + 臂×0.6，再 /160×100",
              "弹药  = 箭数/32×70 + 箭头伤害/5×30",
              "坐骑  = 马速/60×50 + 机动/60×30 + 冲撞/20×20",
              "近战  = 刃部伤害因子/45×70 + 长度/250×30",
              "盾牌  = 盾耐久/500×60",
              "步弓：纯 = 0.60输出+0.25护甲+0.15弹药",
              "      综 = 0.50输出+0.20护甲+0.15肉搏+0.15弹药",
              "弩手：纯 = 0.55输出+0.25护甲+0.20弹药",
              "      综 = 0.50输出+0.20护甲+0.15肉搏+0.15弹药",
              "骑射：纯 = 0.45输出+0.20护甲+0.20坐骑+0.15弹药",
              "      综 = 0.40输出+0.18护甲+0.18坐骑+0.12肉搏+0.12弹药",
              "对射  = 0.60输出 + 0.40护甲（背盾不计）",
              "```", ""]
    with open(OUT, "w", encoding="utf-8") as f:
        f.write("\n".join(parts))
    print(OUT)


if __name__ == "__main__":
    main()

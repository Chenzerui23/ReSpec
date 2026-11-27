# -*- coding: utf-8 -*-
"""生成完整评分表图片与逐兵种计算过程表图片（v5）。"""
import csv
import os
from PIL import Image, ImageDraw, ImageFont

CSV = r"D:\deepseek\tools\ranged-scores-v5.csv"
OUT_DIR = r"D:\deepseek\docs"
FONT = r"C:\Windows\Fonts\msyh.ttc"
CAT_ORDER = ["步弓", "弩手", "骑射手"]
CAT_COLORS = {"步弓": (232, 240, 252), "弩手": (252, 240, 230), "骑射手": (232, 246, 236)}


def font(size):
    try:
        return ImageFont.truetype(FONT, size)
    except Exception:
        return ImageFont.load_default()


def num(v):
    try:
        return float(v)
    except Exception:
        return 0.0


def load():
    with open(CSV, encoding="utf-8-sig") as f:
        rows = list(csv.DictReader(f))
    return rows


def calc(r):
    w, s = num(r["W"]), num(r["S"])
    out = 100 * w * (0.15 + 0.85 * s) / 0.50
    arm_raw = num(r["H"]) * 1.2 + num(r["B"]) + num(r["L"]) * 0.8 + num(r["A"]) * 0.6
    arm = min(100, arm_raw / 160 * 100)
    ammo = min(100, num(r["AmmoCount"]) / 32 * 70 + num(r["AmmoDmg"]) / 5 * 30)
    melee = min(100, num(r["MeleeFactor"]) / 45 * 70 + num(r["MeleeLen"]) / 250 * 30)
    shield = min(100, num(r["ShieldHp"]) / 500 * 60)
    brawl = 0.70 * melee + 0.30 * shield
    return out, arm, ammo, melee, shield, brawl


def render_table(headers, rows, path, title, align=None, row_h=42, font_size=20, header_size=22,
                 title_size=34, col_pad=16):
    f_cell = font(font_size)
    f_head = font(header_size)
    f_title = font(title_size)
    tmp = Image.new("RGB", (10, 10))
    d = ImageDraw.Draw(tmp)

    widths = [int(d.textlength(h, font=f_head)) for h in headers]
    for row in rows:
        if isinstance(row, str):
            continue
        for i, cell in enumerate(row):
            widths[i] = max(widths[i], int(d.textlength(str(cell), font=f_cell)))
    widths = [w + col_pad * 2 for w in widths]
    W = sum(widths) + 40
    H = 90 + len(rows) * row_h + 2 * row_h  # 额外给分类标题
    img = Image.new("RGB", (W, H), "white")
    d = ImageDraw.Draw(img)

    d.text((W / 2 - int(d.textlength(title, font=f_title)) / 2, 20), title, font=f_title, fill=(20, 20, 20))

    x0, y = 20, 80
    # 表头
    d.rectangle([x0, y, x0 + sum(widths), y + row_h], fill=(52, 73, 94))
    x = x0
    for i, h in enumerate(headers):
        d.text((x + col_pad, y + 8), h, font=f_head, fill="white")
        x += widths[i]
    y += row_h

    for row in rows:
        if isinstance(row, str):  # 分类分隔行
            d.rectangle([x0, y, x0 + sum(widths), y + row_h], fill=(230, 230, 230))
            d.text((x0 + col_pad, y + 8), row, font=f_head, fill=(40, 40, 40))
            y += row_h
            continue
        cat = row[0] if row and row[0] in CAT_COLORS else None
        if cat:
            d.rectangle([x0, y, x0 + sum(widths), y + row_h], fill=CAT_COLORS[cat])
        x = x0
        for i, cell in enumerate(row):
            text = str(cell)
            if i > 0:
                tw = d.textlength(text, font=f_cell)
                d.text((x + widths[i] - col_pad - tw, y + 9), text, font=f_cell, fill=(30, 30, 30))
            else:
                d.text((x + col_pad, y + 9), text, font=f_cell, fill=(30, 30, 30))
            x += widths[i]
        y += row_h

    img.save(path)
    return path


def main():
    rows = load()
    rows.sort(key=lambda r: (CAT_ORDER.index(r["Cat"]), -num(r["TotalMix"])))

    # 完整评分表
    table_rows = []
    idx = 0
    for cat in CAT_ORDER:
        table_rows.append(f"【{cat}】")
        for r in [x for x in rows if x["Cat"] == cat]:
            idx += 1
            out, arm, ammo, melee, shield, brawl = calc(r)
            table_rows.append([str(idx), r["NameCn"], r["Level"], f"{out:.0f}", f"{arm:.0f}",
                               f"{ammo:.0f}", f"{brawl:.0f}", r["TotalPure"], r["TotalMix"], r["TotalDuel"]])
    print(render_table(
        ["#", "兵种", "等级", "输出", "护甲", "弹药", "肉搏", "纯远程", "综合", "对射"],
        table_rows,
        os.path.join(OUT_DIR, "table-scores-v5.png"),
        "远程兵种完整评分表（v5：无成本｜对射不含盾｜肉搏含盾）"))

    # 计算过程表
    calc_rows = []
    for cat in CAT_ORDER:
        calc_rows.append(f"【{cat}】")
        for r in [x for x in rows if x["Cat"] == cat]:
            out, arm, ammo, melee, shield, brawl = calc(r)
            w, s = num(r["W"]), num(r["S"])
            out_expr = f"100×{w:.3f}×(0.15+0.85×{s:.3f})/0.5={out:.1f}"
            arm_expr = f"{r['H']}×1.2+{r['B']}+{r['L']}×0.8+{r['A']}×0.6={num(r['H'])*1.2+num(r['B'])+num(r['L'])*0.8+num(r['A'])*0.6:.1f}→{arm:.1f}"
            ammo_expr = f"{r['AmmoCount']}/32×70+{r['AmmoDmg']}/5×30={ammo:.1f}"
            brawl_expr = f"0.7×{melee:.1f}+0.3×{shield:.1f}={brawl:.1f}"
            calc_rows.append([r["NameCn"], f"{w:.3f}/{s:.3f}", out_expr, arm_expr, ammo_expr,
                              brawl_expr, r["TotalPure"], r["TotalMix"], r["TotalDuel"]])
    print(render_table(
        ["兵种", "W / S", "输出算式", "护甲算式", "弹药算式", "肉搏算式", "纯远程", "综合", "对射"],
        calc_rows,
        os.path.join(OUT_DIR, "table-calc-v5.png"),
        "逐兵种计算过程（v5）",
        font_size=17, header_size=20, row_h=38, title_size=34))

    # Markdown 完整表
    lines = ["# 远程兵种完整评分表（v5）", "",
             "| # | 类别 | 兵种 | 等级 | 输出 | 护甲 | 弹药 | 肉搏 | 纯远程 | 综合 | 对射 |",
             "| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |"]
    i = 0
    for cat in CAT_ORDER:
        for r in [x for x in rows if x["Cat"] == cat]:
            i += 1
            out, arm, ammo, melee, shield, brawl = calc(r)
            lines.append(f"| {i} | {cat} | {r['NameCn']} | {r['Level']} | {out:.0f} | {arm:.0f} | {ammo:.0f} | {brawl:.0f} | {r['TotalPure']} | {r['TotalMix']} | {r['TotalDuel']} |")
    with open(os.path.join(OUT_DIR, "ranged-table-v5.md"), "w", encoding="utf-8") as f:
        f.write("\n".join(lines))
    print(os.path.join(OUT_DIR, "ranged-table-v5.md"))


if __name__ == "__main__":
    main()

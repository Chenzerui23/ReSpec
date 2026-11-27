# -*- coding: utf-8 -*-
"""用 Pillow 画远程兵种散点图（无需 matplotlib）。"""
import csv
import math
import os
from PIL import Image, ImageDraw, ImageFont

CSV = r"D:\deepseek\tools\ranged-scores-v2.csv"
OUT_DIR = r"D:\deepseek\docs"
FONT = r"C:\Windows\Fonts\msyh.ttc"

COLORS = {"步弓": (52, 120, 200), "弩手": (220, 120, 40), "骑射手": (60, 160, 90)}
W, H = 1500, 950
MARGIN = dict(left=110, right=60, top=90, bottom=90)


def load_font(size):
    try:
        return ImageFont.truetype(FONT, size)
    except Exception:
        return ImageFont.load_default()


def read_rows():
    with open(CSV, encoding="utf-8-sig") as f:
        return list(csv.DictReader(f))


def scatter(rows, x_key, y_key, title, x_label, y_label, out_name, label_count=2):
    img = Image.new("RGB", (W, H), "white")
    d = ImageDraw.Draw(img)
    f_title = load_font(30)
    f_axis = load_font(22)
    f_tick = load_font(16)
    f_label = load_font(15)

    xs = [float(r[x_key]) for r in rows]
    ys = [float(r[y_key]) for r in rows]
    x_max = max(xs) * 1.15 or 1
    y_max = max(ys) * 1.15 or 1

    px0, py0 = MARGIN["left"], H - MARGIN["bottom"]
    px1, py1 = W - MARGIN["right"], MARGIN["top"]

    def sx(v):
        return px0 + (v / x_max) * (px1 - px0)

    def sy(v):
        return py0 - (v / y_max) * (py0 - py1)

    # 网格
    for i in range(0, 11):
        gx = px0 + (px1 - px0) * i / 10
        d.line([(gx, py1), (gx, py0)], fill=(230, 230, 230))
        d.text((gx - 10, py0 + 8), f"{x_max*i/10:.0f}", font=f_tick, fill=(90, 90, 90))
        gy = py0 - (py0 - py1) * i / 10
        d.line([(px0, gy), (px1, gy)], fill=(230, 230, 230))
        d.text((px0 - 45, gy - 8), f"{y_max*i/10:.0f}", font=f_tick, fill=(90, 90, 90))

    d.line([(px0, py0), (px1, py0)], fill=(60, 60, 60), width=2)
    d.line([(px0, py0), (px0, py1)], fill=(60, 60, 60), width=2)

    d.text((px0 + (px1 - px0) / 2 - 150, H - 55), x_label, font=f_axis, fill=(40, 40, 40))
    # 纵轴标题竖排
    yl = Image.new("RGBA", (420, 40), (255, 255, 255, 0))
    ImageDraw.Draw(yl).text((0, 0), y_label, font=f_axis, fill=(40, 40, 40))
    yl = yl.rotate(90, expand=True)
    img.paste(yl, (8, py1 - 260), yl)
    d.text((px0 + (px1 - px0) / 2 - 320, 20), title, font=f_title, fill=(20, 20, 20))

    # 点
    for r in rows:
        x = sx(float(r[x_key]))
        y = sy(float(r[y_key]))
        color = COLORS.get(r["Cat"], (100, 100, 100))
        d.ellipse([x - 5, y - 5, x + 5, y + 5], fill=color, outline=(255, 255, 255))

    # 标注：每类按总分取前 N
    for cat in COLORS:
        subset = sorted([r for r in rows if r["Cat"] == cat],
                        key=lambda r: float(r["TotalPure"]), reverse=True)[:label_count]
        for r in subset:
            x = sx(float(r[x_key]))
            y = sy(float(r[y_key]))
            text = r["Name"]
            d.text((x + 8, y - 16), text, font=f_label, fill=(30, 30, 30))

    # 图例
    lx, ly = px0 + 20, py0 - 110
    for i, (cat, color) in enumerate(COLORS.items()):
        yy = ly + i * 26
        d.ellipse([lx, yy, lx + 12, yy + 12], fill=color)
        d.text((lx + 20, yy - 3), cat, font=f_tick, fill=(40, 40, 40))

    path = os.path.join(OUT_DIR, out_name)
    img.save(path)
    return path


def main():
    rows = read_rows()
    print(scatter(rows, "Arm", "Out",
                  "远程兵种：输出 vs 护甲（纯远程口径）",
                  "护甲分（头×1.2 + 身 + 腿×0.8 + 臂×0.6，归一化）",
                  "输出分",
                  "ranged-scatter-pure.png"))
    print(scatter(rows, "Shield", "Out",
                  "对射场景：输出 vs 盾牌（盾牌挡箭，护甲另算）",
                  "盾牌分（耐久 + 格挡护甲）",
                  "输出分",
                  "ranged-scatter-duel.png"))
    print(scatter(rows, "Melee", "Out",
                  "综合口径：远程输出 vs 近战能力",
                  "近战分（刃部伤害因子 + 长度，估算）",
                  "输出分",
                  "ranged-scatter-melee.png"))


if __name__ == "__main__":
    main()

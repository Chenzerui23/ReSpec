# -*- coding: utf-8 -*-
"""远程兵种散点图：步弓/弩手同图，骑射手单独一张，中文标签。"""
import csv
import os
from PIL import Image, ImageDraw, ImageFont

CSV = r"D:\deepseek\tools\ranged-scores-v3.csv"
OUT_DIR = r"D:\deepseek\docs"
FONT = r"C:\Windows\Fonts\msyh.ttc"

W, H = 1500, 950
MARGIN = dict(left=120, right=60, top=90, bottom=90)


def load_font(size):
    try:
        return ImageFont.truetype(FONT, size)
    except Exception:
        return ImageFont.load_default()


def read_rows():
    with open(CSV, encoding="utf-8-sig") as f:
        return list(csv.DictReader(f))


def scatter(rows, colors, x_key, y_key, title, x_label, y_label, out_name,
            label_count=4, label_key="NameCn"):
    img = Image.new("RGB", (W, H), "white")
    d = ImageDraw.Draw(img)
    f_title = load_font(30)
    f_axis = load_font(20)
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

    for i in range(0, 11):
        gx = px0 + (px1 - px0) * i / 10
        d.line([(gx, py1), (gx, py0)], fill=(232, 232, 232))
        d.text((gx - 12, py0 + 8), f"{x_max*i/10:.0f}", font=f_tick, fill=(90, 90, 90))
        gy = py0 - (py0 - py1) * i / 10
        d.line([(px0, gy), (px1, gy)], fill=(232, 232, 232))
        d.text((px0 - 48, gy - 8), f"{y_max*i/10:.0f}", font=f_tick, fill=(90, 90, 90))

    d.line([(px0, py0), (px1, py0)], fill=(60, 60, 60), width=2)
    d.line([(px0, py0), (px0, py1)], fill=(60, 60, 60), width=2)

    d.text((px0 + (px1 - px0) / 2 - 260, 18), title, font=f_title, fill=(20, 20, 20))
    d.text((px0 + (px1 - px0) / 2 - 120, H - 55), x_label, font=f_axis, fill=(40, 40, 40))

    yl = Image.new("RGBA", (300, 40), (255, 255, 255, 0))
    ImageDraw.Draw(yl).text((0, 0), y_label, font=f_axis, fill=(40, 40, 40))
    yl = yl.rotate(90, expand=True)
    img.paste(yl, (14, int(py1 + (py0 - py1) / 2 - 150)), yl)

    for r in rows:
        x = sx(float(r[x_key]))
        y = sy(float(r[y_key]))
        color = colors.get(r["Cat"], (100, 100, 100))
        d.ellipse([x - 5, y - 5, x + 5, y + 5], fill=color, outline=(255, 255, 255))

    placed = []
    for cat in colors:
        subset = sorted([r for r in rows if r["Cat"] == cat],
                        key=lambda r: float(r["TotalMix"]), reverse=True)[:label_count]
        for r in subset:
            x = sx(float(r[x_key]))
            y = sy(float(r[y_key]))
            text = r[label_key] or r["Name"]
            tw = d.textlength(text, font=f_label)
            for attempt in range(6):
                ty = y - 16 + attempt * 18
                rect = (x + 9, ty - 2, x + 9 + tw, ty + 18)
                if not any(not (rect[2] < o[0] or rect[0] > o[2] or rect[3] < o[1] or rect[1] > o[3]) for o in placed):
                    placed.append(rect)
                    d.text((x + 9, ty), text, font=f_label, fill=(30, 30, 30))
                    break

    lx, ly = px0 + 24, py0 - 100
    for i, (cat, color) in enumerate(colors.items()):
        yy = ly + i * 26
        d.ellipse([lx, yy, lx + 12, yy + 12], fill=color)
        d.text((lx + 20, yy - 3), cat, font=f_tick, fill=(40, 40, 40))

    path = os.path.join(OUT_DIR, out_name)
    img.save(path)
    return path


def main():
    rows = read_rows()
    foot = [r for r in rows if r["Cat"] in ("步弓", "弩手")]
    ha = [r for r in rows if r["Cat"] == "骑射手"]

    foot_colors = {"步弓": (52, 120, 200), "弩手": (220, 120, 40)}
    ha_colors = {"骑射手": (60, 160, 90)}

    print(scatter(foot, foot_colors, "Arm", "Out",
                  "步弓与弩手：输出 vs 护甲（无成本，输出权重 60%）",
                  "护甲分（头×1.2 + 身 + 腿×0.8 + 臂×0.6）",
                  "远程输出分",
                  "ranged-scatter-v3-foot.png"))
    print(scatter(foot, foot_colors, "Shield", "Out",
                  "步弓与弩手：对射（无成本口径）",
                  "盾牌分（耐久 + 格挡护甲）",
                  "远程输出分",
                  "ranged-scatter-v3-duel.png"))
    print(scatter(ha, ha_colors, "Arm", "Out",
                  "骑射手（单独统计，无成本）：输出 vs 护甲",
                  "护甲分",
                  "远程输出分",
                  "ranged-scatter-v3-ha.png"))


if __name__ == "__main__":
    main()

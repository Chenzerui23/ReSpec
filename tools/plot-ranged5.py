# -*- coding: utf-8 -*-
"""全标注散点图：每个点都标名称+总分，自动避让 + 引线。"""
import csv
import os
from PIL import Image, ImageDraw, ImageFont

CSV = r"D:\deepseek\tools\ranged-scores-v5.csv"
OUT_DIR = r"D:\deepseek\docs"
FONT = r"C:\Windows\Fonts\msyh.ttc"

COLORS = {"步弓": (52, 120, 200), "弩手": (220, 120, 40), "骑射手": (60, 160, 90)}


def load_font(size):
    try:
        return ImageFont.truetype(FONT, size)
    except Exception:
        return ImageFont.load_default()


def read_rows():
    with open(CSV, encoding="utf-8-sig") as f:
        return list(csv.DictReader(f))


def overlaps(a, b):
    return not (a[2] < b[0] or a[0] > b[2] or a[3] < b[1] or a[1] > b[3])


def scatter(rows, x_key, y_key, title, x_label, y_label, out_name, size=(2800, 1800)):
    W, H = size
    img = Image.new("RGB", (W, H), "white")
    d = ImageDraw.Draw(img)
    f_title = load_font(40)
    f_axis = load_font(26)
    f_tick = load_font(20)
    f_label = load_font(17)

    left, right, top, bottom = 170, 80, 120, 120
    xs = [float(r[x_key]) for r in rows]
    ys = [float(r[y_key]) for r in rows]
    x_max = max(xs) * 1.10 or 1
    y_max = max(ys) * 1.10 or 1

    px0, py0 = left, H - bottom
    px1, py1 = W - right, top

    def sx(v):
        return px0 + (v / x_max) * (px1 - px0)

    def sy(v):
        return py0 - (v / y_max) * (py0 - py1)

    for i in range(0, 11):
        gx = px0 + (px1 - px0) * i / 10
        d.line([(gx, py1), (gx, py0)], fill=(233, 233, 233))
        d.text((gx - 18, py0 + 12), f"{x_max*i/10:.0f}", font=f_tick, fill=(90, 90, 90))
        gy = py0 - (py0 - py1) * i / 10
        d.line([(px0, gy), (px1, gy)], fill=(233, 233, 233))
        d.text((px0 - 70, gy - 10), f"{y_max*i/10:.0f}", font=f_tick, fill=(90, 90, 90))

    d.line([(px0, py0), (px1, py0)], fill=(60, 60, 60), width=3)
    d.line([(px0, py0), (px0, py1)], fill=(60, 60, 60), width=3)

    d.text((W / 2 - len(title) * 12, 30), title, font=f_title, fill=(20, 20, 20))
    d.text((W / 2 - 260, H - 60), x_label, font=f_axis, fill=(40, 40, 40))

    yl = Image.new("RGBA", (400, 50), (255, 255, 255, 0))
    ImageDraw.Draw(yl).text((0, 0), y_label, font=f_axis, fill=(40, 40, 40))
    yl = yl.rotate(90, expand=True)
    img.paste(yl, (18, int(py1 + (py0 - py1) / 2 - 190)), yl)

    # 数据点
    pts = []
    for r in rows:
        x, y = sx(float(r[x_key])), sy(float(r[y_key]))
        color = COLORS.get(r["Cat"], (100, 100, 100))
        d.ellipse([x - 7, y - 7, x + 7, y + 7], fill=color, outline=(255, 255, 255), width=2)
        pts.append((x, y, r, color))

    # 标签避让：按 y 从上到下排
    placed = [(x - 9, y - 9, x + 9, y + 9) for x, y, _, _ in pts]
    offsets = [(14, -10), (14, 12), (-14, -10), (-14, 12),
               (14, -30), (14, 32), (-14, -30), (-14, 32),
               (14, -50), (14, 52), (-14, -50), (-14, 52)]
    for x, y, r, color in sorted(pts, key=lambda p: p[1]):
        name = r["NameCn"] or r["Name"]
        text = f"{name} {float(r['TotalMix']):.0f}"
        tw = d.textlength(text, font=f_label)
        th = 22
        chosen = None
        leader = False
        for dx, dy in offsets:
            if dx < 0:
                rect = (x + dx - tw, y + dy, x + dx, y + dy + th)
            else:
                rect = (x + dx, y + dy, x + dx + tw, y + dy + th)
            if not any(overlaps(rect, o) for o in placed):
                chosen = rect
                break
        if chosen is None:
            # 沿右侧继续下移找空位
            for k in range(1, 30):
                rect = (x + 14, y - 10 + k * 24, x + 14 + tw, y - 10 + k * 24 + th)
                if not any(overlaps(rect, o) for o in placed):
                    chosen = rect
                    leader = True
                    break
        if chosen is None:
            continue
        placed.append(chosen)
        if leader:
            d.line([(x + 7, y), (chosen[0], (chosen[1] + chosen[3]) / 2)], fill=(170, 170, 170), width=1)
        d.text((chosen[0] + 2, chosen[1]), text, font=f_label, fill=(30, 30, 30))

    # 图例
    lx, ly = px0 + 30, py0 - 80
    for i, cat in enumerate(sorted(set(r["Cat"] for r in rows))):
        yy = ly + i * 30
        d.ellipse([lx, yy, lx + 14, yy + 14], fill=COLORS.get(cat, (100, 100, 100)))
        count = sum(1 for r in rows if r["Cat"] == cat)
        d.text((lx + 24, yy - 2), f"{cat}（{count} 个）", font=f_tick, fill=(40, 40, 40))

    path = os.path.join(OUT_DIR, out_name)
    img.save(path)
    return path


def main():
    rows = read_rows()
    foot = [r for r in rows if r["Cat"] in ("步弓", "弩手")]
    ha = [r for r in rows if r["Cat"] == "骑射手"]

    print(scatter(foot, "Arm", "Out",
                  "步弓与弩手：输出 vs 护甲（v5 综合分（肉搏含盾））",
                  "护甲分（头×1.2 + 身 + 腿×0.8 + 臂×0.6）",
                  "远程输出分",
                  "scatter-all-foot-v5.png"))
    print(scatter(ha, "Arm", "Out",
                  "骑射手：输出 vs 护甲（v5 综合分（肉搏含盾））",
                  "护甲分",
                  "远程输出分",
                  "scatter-all-ha-v5.png",
                  size=(1800, 1200)))


if __name__ == "__main__":
    main()

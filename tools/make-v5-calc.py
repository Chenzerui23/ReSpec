# -*- coding: utf-8 -*-
"""把 gen-calc-v4.py 改造成 v5（肉搏分含盾）。"""
import io

src = r"D:\deepseek\tools\gen-calc-v4.py"
dst = r"D:\deepseek\tools\gen-calc-v5.py"

with io.open(src, encoding="utf-8") as f:
    t = f.read()

t = t.replace("ranged-scores-v4.csv", "ranged-scores-v5.csv")
t = t.replace("ranged-calc-v4.md", "ranged-calc-v5.md")
t = t.replace("# 远程兵种评分 v4：逐兵种计算过程（无成本 + 背盾修正）",
              "# 远程兵种评分 v5：逐兵种计算过程（无成本 + 肉搏分含盾）")

t = t.replace('    shield = min(100, num(r["ShieldHp"]) / 500 * 60)',
              '    shield = min(100, num(r["ShieldHp"]) / 500 * 60)\n    brawl = 0.70 * melee + 0.30 * shield')

t = t.replace("0.15 * melee", "0.15 * brawl")
t = t.replace("0.12 * melee", "0.12 * brawl")
t = t.replace("c['melee']", "c['brawl']")

anchor = '''    L.append(f"- **近战**：{r['MeleeFactor']}/45×70 + {r['MeleeLen']}/250×30 = **{c['melee']:.1f}**")'''
repl = anchor + '''
    L.append(f"- **肉搏**：0.70×{c['melee']:.1f} + 0.30×{c['shield']:.1f} = **{c['brawl']:.1f}**")'''
t = t.replace(anchor, repl)

t = t.replace('"      综 = 0.50输出+0.20护甲+0.15近战+0.15弹药"',
              '"      综 = 0.50输出+0.20护甲+0.15肉搏+0.15弹药"')
t = t.replace('"      综 = 0.40输出+0.18护甲+0.18坐骑+0.12近战+0.12弹药"',
              '"      综 = 0.40输出+0.18护甲+0.18坐骑+0.12肉搏+0.12弹药"')

with io.open(dst, "w", encoding="utf-8") as f:
    f.write(t)
print(dst)

# -*- coding: utf-8 -*-
import io

p = r"D:\deepseek\tools\gen-calc-v5.py"
with io.open(p, encoding="utf-8") as f:
    t = f.read()

t = t.replace("melee=melee, shield=shield,", "melee=melee, shield=shield, brawl=brawl,")
t = t.replace(
    '''-**近战**：{r['MeleeFactor']}/45×70 + {r['MeleeLen']}/250×30 = **{c['brawl']:.1f}**''',
    '''-**近战**：{r['MeleeFactor']}/45×70 + {r['MeleeLen']}/250×30 = **{c['melee']:.1f}**''')

with io.open(p, "w", encoding="utf-8") as f:
    f.write(t)
print("patched")

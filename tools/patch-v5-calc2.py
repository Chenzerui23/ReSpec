# -*- coding: utf-8 -*-
import io

p = r"D:\deepseek\tools\gen-calc-v5.py"
with io.open(p, encoding="utf-8") as f:
    lines = f.readlines()

out = []
for ln in lines:
    if "**近战**" in ln and "c['brawl']" in ln:
        ln = ln.replace("c['brawl']", "c['melee']")
        out.append(ln)
        indent = ln[: len(ln) - len(ln.lstrip())]
        out.append(
            indent
            + '''L.append(f"- **肉搏**：0.70×{c['melee']:.1f} + 0.30×{c['shield']:.1f} = **{c['brawl']:.1f}**")\n'''
        )
    else:
        out.append(ln)

with io.open(p, "w", encoding="utf-8") as f:
    f.writelines(out)
print("patched2")

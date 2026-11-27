# -*- coding: utf-8 -*-
from docx import Document
from docx.shared import Pt

path = r"C:\Users\q1429\Desktop\新专利内容\专利技术交底书-多类型电子资料的智能分类方法.docx"
doc = Document(path)

def fmt(p):
    pf = p.paragraph_format
    info = {
        "style": p.style.name,
        "first_line": pf.first_line_indent,
        "left": pf.left_indent,
        "space_before": pf.space_before,
        "space_after": pf.space_after,
        "line_spacing": pf.line_spacing,
        "align": pf.alignment,
    }
    print(f"[{p.index if hasattr(p,'index') else ''}] {p.text[:30]!r}")
    print("   ", info)
    for r in p.runs[:4]:
        print("    run:", repr(r.text[:25]), "font=", r.font.name, "size=", r.font.size,
              "bold=", r.bold, "eastasia=", r._element.rPr.rFonts.get('{http://schemas.openxmlformats.org/wordprocessingml/2006/main}eastAsia') if r._element.rPr is not None and r._element.rPr.rFonts is not None else None)

for i in [11, 14, 15, 24, 25, 60, 63, 103, 106, 114, 116, 118, 133]:
    fmt(doc.paragraphs[i])
    print()

print("=== style xwc1 ===")
st = doc.styles['xwc1']
print(st.font.name, st.font.size, st.paragraph_format.first_line_indent, st.paragraph_format.line_spacing, st.paragraph_format.space_after)
print("=== style 缺省文本 ===")
st = doc.styles['缺省文本']
print(st.font.name, st.font.size, st.paragraph_format.first_line_indent, st.paragraph_format.line_spacing, st.paragraph_format.space_after)

print("=== sectPr / numbering info ===")
print(doc.paragraphs[11]._p.xml[:1500])

# -*- coding: utf-8 -*-
import sys
from docx import Document

path = r"C:\Users\q1429\Desktop\新专利内容\专利技术交底书-多类型电子资料的智能分类方法.docx"
doc = Document(path)

print("=== PARAGRAPHS ===")
for i, p in enumerate(doc.paragraphs):
    t = p.text
    print(f"[{i}] <{p.style.name}> {t}")

print("=== TABLES ===")
for ti, tbl in enumerate(doc.tables):
    print(f"--- table {ti}: rows={len(tbl.rows)} cols={len(tbl.columns)}")
    for ri, row in enumerate(tbl.rows):
        cells = [c.text.replace("\n", " / ") for c in row.cells]
        print(f"  r{ri}: " + " | ".join(cells))

print("=== SECTIONS ===")
for s in doc.sections:
    print(s.page_width, s.page_height, s.left_margin, s.right_margin)

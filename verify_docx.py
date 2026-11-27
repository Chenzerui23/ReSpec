# -*- coding: utf-8 -*-
from docx import Document

OUT = r"D:\deepseek\out\专利技术交底书-多类型电子资料的智能分类方法-补充幂等重试.docx"
doc = Document(OUT)

for i, p in enumerate(doc.paragraphs):
    runs = p.runs
    bold = [r.bold for r in runs[:1]]
    print(f"[{i}] <{p.style.name}> bold={bold} {p.text}")

print("TABLES:", len(doc.tables))

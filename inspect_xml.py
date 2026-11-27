# -*- coding: utf-8 -*-
from docx import Document

path = r"C:\Users\q1429\Desktop\新专利内容\专利技术交底书-多类型电子资料的智能分类方法.docx"
doc = Document(path)

def show(p):
    print("TEXT:", p.text[:40])
    print("PPR:", p._p.pPr.xml if p._p.pPr is not None else None)
    for r in p.runs[:3]:
        print("RPR:", r._element.rPr.xml if r._element.rPr is not None else None)

for i in [11, 25, 106]:
    show(doc.paragraphs[i])
    print("-"*40)

st = doc.styles['xwc1']
print("STYLE xwc1 rPr:", st.element.rPr.xml if st.element.rPr is not None else None)
print("STYLE xwc1 pPr:", st.element.pPr.xml if st.element.pPr is not None else None)
st2 = doc.styles['缺省文本']
print("STYLE 缺省文本 rPr:", st2.element.rPr.xml if st2.element.rPr is not None else None)
print("default doc font:", doc.styles['Normal'].font.name, doc.styles['Normal'].font.size)

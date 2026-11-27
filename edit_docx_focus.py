# -*- coding: utf-8 -*-
"""仅在第五部分第9条补充幂等重试规则与差异点，其余部分保持原样。"""
import os
import shutil

from docx import Document

SRC = r"C:\Users\q1429\Desktop\新专利内容\专利技术交底书-多类型电子资料的智能分类方法.docx"
OUT_DIR = r"D:\deepseek\out"
OUT = os.path.join(OUT_DIR, "专利技术交底书-多类型电子资料的智能分类方法-补充幂等重试.docx")

doc = Document(SRC)

hits = [p for p in doc.paragraphs if p.text.strip().startswith("9、当任一分类接口调用失败时")]
assert len(hits) == 1, f"定位失败: {len(hits)}"
p = hits[0]

new_text = (
    "9、当任一分类接口调用失败时，按照分类任务标识对失败任务进行独立重试或者转入人工处理，"
    "重试满足幂等约束：以分类任务标识、接口标识和输入内容摘要构成幂等请求标识，"
    "重试前查询幂等记录，已完成的任务复用已有结果，受理中的任务不重复提交，仅可重试失败的任务重新调用接口；"
    "重试不改变分类任务标识，分类结果与PDF页码或者图像序号的绑定关系保持不变。"
    "区别于按文件或者批次整批重试的现有技术，本发明将幂等约束细化到分类任务一级，"
    "并以内容摘要是否变化确定复用原任务或者派生新任务。"
)

# 保留首个 run 的格式，整体替换文字
for r in list(p.runs)[1:]:
    r._element.getparent().remove(r._element)
p.runs[0].text = new_text

doc.save(OUT)
print("saved:", OUT)

# ---- 校验：仅该段落发生变化 ----
old = Document(SRC)
new = Document(OUT)
o = [x.text for x in old.paragraphs]
n = [x.text for x in new.paragraphs]
print("段落数一致:", len(o) == len(n), len(o), len(n))
changed = [i for i in range(min(len(o), len(n))) if o[i] != n[i]]
print("变化段落索引:", changed)
for i in changed:
    print("旧:", o[i][:60])
    print("新:", n[i][:60])
print("表格数:", len(old.tables), len(new.tables))

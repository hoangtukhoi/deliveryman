"""Mặt cười cho mẹ bé Na: sửa từ portrait-khach-nu (miệng, chân mày, má). Ra: final/people/portraits/portrait-me-be-na.png"""
from pathlib import Path
from PIL import Image
P = Path(__file__).resolve().parents[1] / "final/people/portraits"
im = Image.open(P / "portrait-khach-nu.png").convert("RGBA")
def px(c, *pts):
    for x, y in pts: im.putpixel((x, y), tuple(int(c[i:i + 2], 16) for i in (0, 2, 4)) + (255,))
SK, SH, INK, LIP, LIPD, PINK = "f5cfa8", "e0a47c", "2a2026", "c23b3b", "a4493a", "f7c6cd"
px(SK, *[(x, y) for x in range(34, 45) for y in range(42, 48)])                                  # xoá miệng cũ
px(LIPD, (35, 43), (43, 43), (36, 44), (42, 44)); px(LIP, *[(x, 45) for x in range(37, 42)])     # cười mỉm
px(SH, *[(x, 47) for x in range(38, 41)])
px(SK, *[(x, y) for x in range(31, 48) for y in range(26, 31)], (30, 28), (30, 29), (48, 29))    # xoá nét cau mày
px(INK, (30, 28), (31, 27), (32, 26), (33, 26), (34, 26), (35, 26), (36, 27))
px(INK, (43, 27), (44, 26), (45, 26), (46, 26), (47, 26), (48, 27), (49, 28))
px(PINK, (29, 36), (30, 36), (31, 36), (47, 36), (48, 36), (49, 36))
im.save(P / "portrait-me-be-na.png")

"""Mèo kiểu mới cho cảnh trong nhà: đúng dáng 26x26 của make_cats_v20.py, chỉ pha bảng màu lông khác (như make_cats_v21.py).
Hình mèo nào trong game cũng lấy từ dáng này. Không dùng animated_cat hay mèo trong tờ Halloween của LimeZu nữa (kiểu cũ, lệch với mèo ngoài phố).
"""
from pathlib import Path

_F = Path(__file__).resolve().parent / "make_cats_v20.py"
V = {"__file__": str(_F), "__name__": "v20"}
exec(compile(_F.read_text(encoding="utf8").rsplit("\nmain()", 1)[0], "make_cats_v20.py", "exec"), V)
pal, DANG = V["pal"], {"ngang": 0, "xuong": 1, "len": 2, "ngoi": 3, "liem": 4, "ngu": 5, "an": 6}
MEO = {
    # mèo nhà chú Tư Râu: mướp nâu, mặt với bụng trắng
    "tu": pal("a07f5c", "c19f7a", "7b6047", "33201c", stripe="664c35", stripe2="543d2b", muzzle="fcf7ec", muz2="d9ccb6", chest="fcf7ec", leg="fcf7ec", leg2="cbbba4", blaze="fcf7ec", flank="fcf7ec", tip="fcf7ec", iris="86b04a"),
    # mèo đen trong thư viện nhà ma
    "ma": pal("3a3550", "544c70", "292539", "110d1a", muzzle="4a4364", muz2="342f48", paw="4a4364", paw2="292539", tip="544c70", ear="7d6a94", iris="b6f04a", lid="b6f04a", eye="110d1a", nose="8d7ca6"),
}


def khung(ten, dang):
    """sáu khung của một dáng, cắt chung một khung bao"""
    fr = [V["render"](V["ROWS"][DANG[dang]](k), MEO[ten]) for k in range(6)]; b = [f.getbbox() for f in fr]
    b = (min(q[0] for q in b), min(q[1] for q in b), max(q[2] for q in b), max(q[3] for q in b)); return [f.crop(b) for f in fr]

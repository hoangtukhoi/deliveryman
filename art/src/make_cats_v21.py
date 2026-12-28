"""Bản 2.1: 20 con mèo ghé phòng (Sổ mèo ghé, MeoGhe.cs). Dùng lại đúng dáng mèo 26x26 của bản 2.0 (make_cats_v20.py), chỉ pha bảng màu lông mới + vài nét riêng.

Chạy:  python -X utf8 art/src/make_cats_v21.py [--final]    (không có --final: chỉ ra ảnh xem trước art/work/v21/xem/meo21.png)
Ra: props/cath-<mã>.png (42 khung như catw-*). 15 con có chủ thì đeo vòng cổ màu riêng, 5 con sau là mèo hoang.
"""
import sys
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SRC = (ROOT / "art/src/make_cats_v20.py").read_text(encoding="utf8").rsplit("\nmain()", 1)[0]      # lấy dáng, hàm vẽ; không chạy main của bản cũ
V = {"__file__": str(ROOT / "art/src/make_cats_v20.py"), "__name__": "v20"}
exec(compile(SRC, "make_cats_v20.py", "exec"), V)
pal, N, ROWS, render, hexc = V["pal"], V["N"], V["ROWS"], V["render"], V["hexc"]

CATS = {
    # có chủ (theo thứ tự 15 bộ đồ)
    "do-re": pal("33384c", "4b526a", "242838", "15121f", stripe="33384c", muzzle="fbfaf6", muz2="ccd0da", chest="fbfaf6", leg="fbfaf6", leg2="c3c7d2", blaze="fbfaf6", flank="fbfaf6", tip="fbfaf6", iris="f2c33c", collar="3f7fd0"),
    "tra-lai": pal("f4ecd2", "fffaea", "d6c79e", "5d4a35", muzzle="fffdf4", muz2="e2d8b8", tail="e6d6a6", tailb="d8c48c", earc="e6d6a6", iris="79b356", collar="5fa65a"),
    "phan": pal("f4f4f1", "ffffff", "cfd2da", "4b4860", muzzle="ffffff", muz2="d9dbe4", earc="474c60", ear="8a7f96", tail="474c60", tailb="3a3e50", tip="474c60", iris="4fa06a", collar="d83a3a"),
    "lem": pal("f6f0e6", "ffffff", "d3c9c4", "4a2c30", muzzle="ffffff", muz2="ded4cc", mask="ec9440", earc="3c3644", ear="8d7788", head="f6f0e6", stripe="ec9440", stripe2="3c3644", flank="3c3644", blaze="f6f0e6", tail="ec9440", tailb="3c3644", tip="3c3644", iris="7fae3c", collar="8a5fc8"),
    "tep": pal("a98a68", "c5a884", "856746", "33211c", stripe="6e5236", stripe2="5c432b", muzzle="f3e5cc", muz2="cfbc9c", iris="9cc24a", collar="2f8fa0"),
    "so-tam": pal("2b2c3a", "42445a", "1e1f2a", "0f0d16", muzzle="474a5e", muz2="34364a", chest="f6f6f2", flank="f6f6f2", paw="474a5e", paw2="1e1f2a", tip="2b2c3a", ear="74708e", iris="6fd66a", lid="6fd66a", eye="0f0d16", nose="8d86a2", collar="e0a62c"),
    "ba-cu": pal("b7b0b6", "d3ced2", "8f8892", "463a4c", stripe="958d98", stripe2="857d8a", muzzle="f0ebe8", muz2="ccc4c6", iris="d8a640", collar="b5507a"),
    "may": pal("cdd2e8", "eaedf9", "a5abcb", "4f4d72", muzzle="f8f9ff", muz2="cfd3e8", iris="8f6fe0", tail="b9c0de", tailb="aab2d4", tip="f8f9ff", collar="ee86ae"),
    "rau-ma": pal("8c7550", "a9916a", "6b5638", "2a2018", stripe="554328", stripe2="46371f", muzzle="ecdfc2", muz2="c4b592", iris="8fd64e", chest="ecdfc2", collar="4e9a46"),
    "bac-xiu": pal("c89b6c", "e2bd92", "9d7148", "472420", chest="fff2de", muzzle="fff2de", muz2="e2ccae", leg="fff2de", leg2="d8c0a0", mask="a87a4e", tail="8a5a38", tailb="7b4e2f", tip="fff2de", earc="8a5a38", ear="d79a86", iris="63b0d8", collar="7a4630"),
    "oc-que": pal("f3c684", "ffe0a8", "d19e58", "5e2c22", stripe="db9c4c", stripe2="c4863a", muzzle="fff8ec", muz2="ead9bc", head="fff8ec", blaze="fff8ec", mask="fff8ec", earc="f3c684", iris="c07028", collar="f07898"),
    "bi-ve": pal("8d6f64", "ad8d80", "6c5249", "2c1a1c", muzzle="f6ece4", muz2="cfc0b6", chest="f6ece4", leg="f6ece4", leg2="c9b8ae", blaze="f6ece4", iris="54c4ea", lid="54c4ea", tail="6c5249", tailb="5b443c", tip="f6ece4", collar="f0c030"),
    "cuc-ta": pal("4c3c40", "66525a", "38292e", "1a1016", stripe="b9713a", stripe2="9c5c2c", mask="8c5a3c", muzzle="e8cfae", muz2="b99c7c", flank="b9713a", iris="f0b030", tailb="b9713a", tip="b9713a", collar="d04a2a"),
    "khoi": pal("595a72", "7d7f9c", "41415a", "1d1a2c", muzzle="9c9db8", muz2="74758f", chest="9c9db8", tip="9c9db8", ear="8a86a4", iris="ff9440", lid="ff9440", nose="3c3850", collar="26222f"),
    "co-vat": pal("dcb46c", "f2d292", "b48c48", "3f2718", stripe="8f6830", stripe2="7b5826", muzzle="f8e8c0", muz2="d8c08c", tailb="7b5826", tip="5f4320", iris="58c8b8", collar="2f9fc4"),
    # mèo hoang
    "mua": pal("8a9bae", "abbac9", "687a90", "2c2c44", muzzle="fbfcfd", muz2="ccd5de", chest="fbfcfd", leg="fbfcfd", leg2="bcc7d2", blaze="fbfcfd", iris="58b4e6", tail="74879c", tailb="687a90"),
    "cu-dem": pal("4a3730", "654c42", "352620", "160e10", stripe="35261f", stripe2="2a1d18", muzzle="7c6052", muz2="574239", paw="7c6052", paw2="352620", tip="654c42", ear="8a6c68", iris="ffe23a", lid="ffe23a", eye="160e10", nose="a27c74"),
    "them": pal("fbf3e8", "ffffff", "d8c8bc", "5a3330", muzzle="ffffff", muz2="e2d6cc", earc="ec9444", ear="f0b0a0", tail="ec9444", tailb="cf742e", tip="ec9444", stripe="fbf3e8", iris="4aa8d4"),
    "giam-khao": pal("eeeae4", "ffffff", "c6c0c4", "4a4254", muzzle="ffffff", muz2="d6d0d4", earc="6c6474", ear="b48c98", tail="6c6474", tailb="5c5464", tip="6c6474", iris="b0883c"),
    "trang": pal("f6e09a", "fff4c8", "d6b96c", "5c4226", muzzle="fffbe8", muz2="e6d8a8", tail="ecce7c", tailb="dcb860", tip="fffbe8", iris="ec9a20"),
}
OWNED = list(CATS)[:15]


def touch(cid, r, k, c):
    """nét riêng: mắt lim dim của bà cụ, má xù, vòng đen quanh mắt giám khảo, tai sứt"""
    def at(x, y, ch):
        if 0 <= x < N and 0 <= y < N and c[y][x] != ".":
            c[y][x] = ch
    f = {1: (6, 4 + (1, 0, 0, 1, 0, 0)[k]), 3: (4, 2), 4: (4, 2 + (0, 1, 1, 1, 1, 0)[k])}.get(r)     # góc mặt nhìn thẳng
    shut = r == 3 and k == 4 or r == 4 and 0 < k < 5
    side = 4 + (0, 0, 1, 0, 0, 1)[k] if r == 0 else None
    if cid in ("ba-cu", "may"):                                      # mắt lim dim
        if f and not shut:
            for ex in (2, 10):
                V["put"](c, "oo\nzz\nii", f[0] + ex, f[1] + 7)
        if side is not None:
            V["put"](c, "oo\nzz\nii", 2, side + 7)
    if cid in ("may", "cuc-ta") and f:                               # má xù
        for dx, dy in ((-1, 9), (-1, 11), (14, 9), (14, 11)):
            if 0 <= f[0] + dx < N and c[f[1] + dy][f[0] + dx] == ".":
                c[f[1] + dy][f[0] + dx] = "#"
        for dx, dy in ((0, 9), (0, 11), (13, 9), (13, 11)):
            at(f[0] + dx, f[1] + dy, "o")
    if cid == "giam-khao":                                           # khoang xám quanh một mắt
        def dye(x, y):
            if 0 <= x < N and 0 <= y < N and c[y][x] in "ouksfl":
                c[y][x] = "Y"
        if f:
            for dy, a, b in ((5, 9, 12), (6, 8, 13), (7, 8, 13), (8, 8, 13), (9, 8, 13), (10, 9, 12)):
                for x in range(a, b + 1):
                    dye(f[0] + x, f[1] + dy)
        if side is not None:
            for dy, a, b in ((5, 2, 4), (6, 1, 5), (7, 1, 5), (8, 1, 5), (9, 2, 5)):
                for x in range(a, b + 1):
                    dye(x, side + dy)
    if cid == "mua" and f:                                           # tai sứt một miếng
        c[f[1]][f[0] + 11] = "."; c[f[1] + 1][f[0] + 11] = "#"; c[f[1] + 1][f[0] + 12] = "."
    return c


def strip(cid):
    im = Image.new("RGBA", (N * 42, N), (0, 0, 0, 0))
    for r, f in enumerate(ROWS):
        for k in range(6):
            im.paste(render(touch(cid, r, k, f(k)), CATS[cid]), ((r * 6 + k) * N, 0))
    return im


def main():
    out = ROOT / "art/final/props" if "--final" in sys.argv else ROOT / "art/work/v21/meo"
    out.mkdir(parents=True, exist_ok=True)
    pick = (0, 7, 18, 25, 30, 36)
    allc = Image.new("RGBA", (N * len(pick) * 2 + 8, N * 10), (150, 146, 140, 255))
    for i, cid in enumerate(CATS):
        a = strip(cid); a.save(out / f"cath-{cid}.png")
        for j, k in enumerate(pick):
            allc.alpha_composite(a.crop((k * N, 0, k * N + N, N)), ((j + i // 10 * len(pick)) * N + i // 10 * 8, i % 10 * N))
    allc.resize((allc.width * 4, allc.height * 4), 0).convert("RGB").save(ROOT / "art/work/v21/xem/meo21.png")
    print(len(CATS), "con", "final" if "--final" in sys.argv else "xem truoc")


main()

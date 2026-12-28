"""Gà trống nhìn ngang (đầu quay phải) cho minigame bắt gà, cùng bảng màu với anim/rooster (nhìn sau lưng).
Vẽ bằng code (bản đồ ký tự), lật ngang khi gà chạy sang trái.
Ra: art/final/anim/rooster-side/f0..f5.png (0-3 chạy, 4 cúi mổ, 5 đứng)
Chạy: python -X utf8 art/src/make_rooster_side.py"""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "art/final/anim/rooster-side"
OUT.mkdir(parents=True, exist_ok=True)


def C(h):
    return (h >> 16 & 255, h >> 8 & 255, h & 255, 255)


PAL = {
    "o": C(0x1f1a24),  # viền
    "R": C(0xc23b3b),  # đỏ (mào, yếm, ngực)
    "D": C(0x7a1f2b),  # đỏ sẫm
    "O": C(0xdf7a2c),  # cam (cổ, lưng)
    "L": C(0xf6ab48),  # cam sáng
    "B": C(0xa4493a),  # nâu đỏ (cánh)
    "G": C(0x2c6340),  # lông đuôi xanh
    "K": C(0x2e2c35),  # lông đuôi đen
    "k": C(0x45434d),  # lông đuôi xám
    "Y": C(0xe8c25a),  # mỏ, chân
}

# thân + đầu (không chân), đầu quay phải
BODY = """
...............R.R.....
..............oRRRRo...
.............oRRRRo....
.............oOOOOOo...
............oOOLoOOo...
............oOOLOOOYYo.
...KK.......oOOOOORRo..
..KkKK.......oOOOORRo..
.KkGkKK......oOOOOOo...
oKGkGkKo....oOLOOOo....
oKGGkGKKo..oOLOOOOo....
.oKGGkGKKooOLOOORRo....
..oKGRRRRRRROOORRRRo...
..oKRRBBBBBBRRRRRRRo...
...oRBDDDDDDBRRRRRRo...
...oRRBDDDDDBRRRRRo....
....oRRBBBBBRRRRRo.....
.....oooRRRRRRRoo......
........ooooooo........
"""

# chân: (cột chân trước, cột chân sau, độ nhấc) theo từng khung chạy
LEGS = [
    ((9, 0), (13, 0)),
    ((8, 0), (14, 1)),
    ((10, 1), (12, 0)),
    ((9, 0), (14, 0)),
]


def grid(s):
    rows = [r for r in s.strip("\n").split("\n")]
    w = max(len(r) for r in rows)
    return [r.ljust(w, ".") for r in rows]


def draw(rows, legs, bob=0, H=24):
    w = len(rows[0])
    im = Image.new("RGBA", (w, H))
    top = H - 3 - len(rows) + bob  # bob = -1: nhún lên
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if ch != ".":
                im.putpixel((x, top + y), PAL[ch])
    for (lx, lift) in legs:  # chân vàng 3 px + ngón
        y0 = top + len(rows) - 1
        for k in range(3 - lift):
            im.putpixel((lx, y0 + 1 + k), PAL["Y"])
        im.putpixel((lx + 1, y0 + 3 - lift), PAL["Y"])
        im.putpixel((lx - 1, y0 + 3 - lift), PAL["Y"])
    return im


def peck(rows):
    """cúi mổ: đầu + cổ dời xuống 5 hàng, sang phải 2 cột"""
    g = [list(r) for r in rows]
    w = len(g[0])
    head = [(y, x, g[y][x]) for y in range(0, 11) for x in range(11, w) if g[y][x] != "."]
    for y, x, _ in head:
        g[y][x] = "."
    for y, x, ch in head:
        ny, nx = y + 5, x + 2
        if 0 <= ny < len(g) and nx < w and (g[ny][nx] == "." or ch != "o"):
            g[ny][nx] = ch
    return ["".join(r) for r in g]


rows = grid(BODY)
frames = [draw(rows, LEGS[i], bob=-1 if i % 2 else 0) for i in range(4)]
frames.append(draw(peck(rows), LEGS[0]))
frames.append(draw(rows, LEGS[0]))
W = max(f.width for f in frames)
for i, f in enumerate(frames):
    f.save(OUT / f"f{i}.png")
prev = Image.new("RGBA", (len(frames) * (W + 4), 24), (90, 120, 90, 255))
for i, f in enumerate(frames):
    prev.alpha_composite(f, (i * (W + 4), 0))
prev.resize((prev.width * 6, prev.height * 6), Image.NEAREST).save(ROOT / "art/work/mock/rooster-side.png")
print("ok", W)

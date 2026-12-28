"""Bãi Sông Lau bản lớn: ảnh Gemini 1024x1024 (art/raw/props/river-map_gemini_v2.png)
-> art/final/props/river-map.png (1408x1408 điểm màn, pixel 2x2),
   art/final/props/river-map-walk.png (352x352, trắng = đi được, 1 px = 4 điểm màn),
   art/final/props/river-map.json (bố cục cho RiverScene, toạ độ điểm màn).
Toạ độ đồ vật đo trên ảnh gốc 1024, nhân S = 1408/1024."""
import json
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
SRC = ROOT / "raw/props/river-map_gemini_v2.png"
OUT = ROOT / "final/props"
SIZE = 1408
S = SIZE / 1024
MASK = 4

im = Image.open(SRC).convert("RGB")
assert im.size == (1024, 1024), im.size

# xoá logo lấp lánh của Gemini (góc dưới phải, giữa nước): chép mảng nước bên trái đè lên
patch = im.crop((800, 875, 860, 935))
im.paste(patch, (875, 875))

low = im.resize((SIZE // 2, SIZE // 2), Image.BOX)
big = low.resize((SIZE, SIZE), Image.NEAREST)
OUT.mkdir(parents=True, exist_ok=True)
big.save(OUT / "river-map.png")


def P(x, y):
    return [round(x * S), round(y * S)]


def R(x0, y0, x1, y1):
    return [round(x0 * S), round(y0 * S), round((x1 - x0) * S), round((y1 - y0) * S)]


dock = (222, 735, 300, 960)  # cầu gỗ (ảnh gốc)

# mask: ô nào phần lớn là nước thì chặn
n = SIZE // MASK
cell = 1024 / n
walk = Image.new("L", (n, n), 255)
px = im.load()
for my in range(n):
    for mx in range(n):
        x0, y0 = int(mx * cell), int(my * cell)
        x1, y1 = max(x0 + 1, int((mx + 1) * cell)), max(y0 + 1, int((my + 1) * cell))
        water = tot = 0
        for yy in range(y0, y1):
            for xx in range(x0, x1):
                r, g, b = px[xx, yy]
                tot += 1
                if yy > 700 and b > r + 15 and b >= g - 6:  # sông chỉ ở phần dưới
                    water += 1
        cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
        on_dock = dock[0] + 4 <= cx <= dock[2] - 4 and dock[1] <= cy <= dock[3] - 10
        if (water / tot > .45 or cy > 990) and not on_dock:
            walk.putpixel((mx, my), 0)
walk.save(OUT / "river-map-walk.png")

# vườn: 4 khu ô trồng (mỗi khu 4x3 ô 34 px, cỡ ngang người, một loại cây) giữa bãi đất trong rào (124..525, 158..412 điểm màn)
CELL = 34
plots = []
for by in (168, 300):
    for bx in (164, 350):
        plots.append([bx, by, 4 * CELL, 3 * CELL])

TREES = ((98, 505), (208, 590), (362, 570), (90, 705))
trees = [P(x, y) for x, y in TREES]
solids = [
    R(58, 70, 414, 96),    # rào trên
    R(56, 62, 70, 350),    # rào trái
    R(402, 62, 416, 350),  # rào phải
    R(56, 318, 192, 350),  # rào dưới trái (cổng 192..283)
    R(283, 318, 416, 350), # rào dưới phải
    R(680, 70, 880, 192),  # lán tôn
    R(882, 100, 945, 160), # thùng phuy
    R(885, 155, 930, 232), # tủ lạnh cũ
    R(605, 118, 675, 172), # chồng lốp
]
for tx, ty in TREES:
    solids.append(R(tx - 10, ty - 18, tx + 10, ty + 4))  # gốc cây

layout = {
    "size": [SIZE, SIZE],
    "mask": MASK,
    "exit": P(510, 6),
    "spawn": P(510, 50),
    "dock": P(261, 925),
    "bobber": P(165, 925),
    "garden": R(56, 62, 416, 350),
    "junk": [round(790 * S), round(255 * S), round(200 * S), round(120 * S)],
    "plots": plots,
    "cell": CELL,
    "trees": trees,
    # cọc lờ: 3 cọc có sẵn trong ảnh, 2 cọc game tự vẽ (số thứ 3 = 1)
    "traps": [P(752, 830) + [0], P(799, 838) + [0], P(857, 830) + [0], P(680, 848) + [1], P(935, 848) + [1]],
    "solids": solids,
}
(OUT / "river-map.json").write_text(json.dumps(layout), encoding="utf-8")
print("ok", big.size, walk.size)

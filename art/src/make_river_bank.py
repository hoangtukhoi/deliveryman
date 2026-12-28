"""Nền Bãi Sông Lau (PLAN_DOISONG.md mục 11): một màn 640x360 nhìn từ trên xuống, vẽ bằng code từ bảng màu.

Chạy:  python art/src/make_river_bank.py
Xuất:  art/final/props/river-bank.png (640 x 360), art/work/river-bank-layout.json (toạ độ cho game, đã nhân 2)

Vẽ ở 320 x 180 rồi phóng 2 lần (cùng cỡ pixel với phòng trọ, người đi bộ phóng 2).
Bố cục (toạ độ 320x180):
  - đường đất từ mép trên (x 196-216) xuống bờ sông: lối vào / ra;
  - vườn rào tre bên trái: 6 luống (2 hàng x 3), cổng ở giữa cạnh dưới;
  - cây xoài giữa vườn và đường đất;
  - bãi phế liệu bên phải: lốp xe, tôn, lon, chai, tủ lạnh hỏng;
  - bờ sông (bùn cát) và sông ở dưới, lau sậy dọc bờ;
  - cầu câu gỗ bên trái chìa ra sông; 3 cọc tre đặt lờ bên phải.
Game vẽ thêm lên trên: rau trong luống, trái xoài, lờ, phao câu, người.
"""
import json
import math
import random
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
PAL = json.loads((ROOT / "art/palette.json").read_text(encoding="utf-8"))["colors"]
C = {k: tuple(int(v[i:i + 2], 16) for i in (1, 3, 5)) + (255,) for k, v in PAL.items()}
W, H = 320, 180
SHORE = 118   # mép trên bờ bùn
WATER = 128   # mép nước (trung bình)
PATH_X0, PATH_X1 = 196, 216
BEDS = [(22 + i * 36, 32 + r * 32, 30, 24) for r in range(2) for i in range(3)]  # x, y, w, h
FENCE = (14, 22, 126, 96)                                                        # x0, y0, x1, y1
TREE = (156, 46)          # gốc cây xoài
DOCK = (30, 54, 106, 160)  # x0, x1, y0 (trên bờ), y1 (đầu cầu ngoài sông)
TRAPS = [(250, 138), (276, 141), (302, 137)]
SCRAP = (236, 24, 312, 98)

rnd = random.Random(20261214)
im = Image.new("RGBA", (W, H), C["leaf"])
px = im.load()


def put(x, y, c):
    if 0 <= x < W and 0 <= y < H:
        px[x, y] = c


def rect(x, y, w, h, c):
    for j in range(y, y + h):
        for i in range(x, x + w):
            put(i, j, c)


def box(x, y, w, h, fill, edge=C["outline"]):
    rect(x, y, w, h, edge)
    rect(x + 1, y + 1, w - 2, h - 2, fill)


def water_y(x):
    return WATER + round(2 * math.sin(x / 11) + math.sin(x / 4.3))


# ---------- cỏ ----------
grass = Image.open(ROOT / "art/final/tiles/tiles-park.png").convert("RGBA")
for ty in range(0, H, 16):
    for tx in range(0, W, 16):
        k = rnd.randrange(4)
        im.paste(grass.crop((k * 16, 0, k * 16 + 16, 16)), (tx, ty))
for _ in range(260):  # khóm cỏ sáng tối lấm tấm
    x, y = rnd.randrange(W), rnd.randrange(SHORE)
    put(x, y, rnd.choice([C["leaf-light"], C["leaf-dark"]]))

# ---------- bờ bùn và sông ----------
for x in range(W):
    wy = water_y(x)
    top = SHORE + round(1.5 * math.sin(x / 9 + 1))
    for y in range(top, wy):
        c = C["skin-mid"] if y < top + 2 else C["wall-yellow-dark"] if (x * 7 + y * 3) % 13 else C["skin-mid"]
        if y == top:
            c = C["leaf-dark"]
        put(x, y, c)
    for y in range(wy, H):
        d = y - wy
        c = C["blue-dark"] if d < 22 else C["blue-deep"]
        if d < 2:
            c = C["glass"] if d == 0 else C["blue"]
        put(x, y, c)
for _ in range(70):  # gợn sóng
    x, y = rnd.randrange(W), rnd.randrange(WATER + 6, H - 2)
    L = rnd.randrange(3, 8)
    for i in range(L):
        put(x + i, y, C["blue"] if y < 158 else C["blue-dark"])
    if rnd.random() < .4:
        put(x + 1, y - 1, C["glass"])

# ---------- đường đất ----------
for y in range(0, SHORE + 2):
    wob = round(math.sin(y / 9) * 2)
    x0, x1 = PATH_X0 + wob, PATH_X1 + wob
    for x in range(x0, x1):
        c = C["wall-yellow-dark"] if (x + y * 2) % 9 else C["skin-mid"]
        if x in (x0, x1 - 1):
            c = C["skin-mid"]
        put(x, y, c)
    put(x0 - 1, y, C["leaf-dark"]); put(x1, y, C["leaf-dark"])
for _ in range(40):  # sỏi
    y = rnd.randrange(SHORE)
    x = PATH_X0 + 2 + rnd.randrange(PATH_X1 - PATH_X0 - 4) + round(math.sin(y / 9) * 2)
    put(x, y, rnd.choice([C["concrete-light"], C["skin-dark"]]))

# ---------- vườn: rào tre, luống đất ----------
fx0, fy0, fx1, fy1 = FENCE
gate0, gate1 = (fx0 + fx1) // 2 - 7, (fx0 + fx1) // 2 + 7
for x in range(fx0, fx1 + 1):
    for y in (fy0, fy1):
        if y == fy1 and gate0 <= x <= gate1:
            continue
        put(x, y, C["wall-yellow-dark"]); put(x, y + 1, C["skin-dark"])
for y in range(fy0, fy1 + 2):
    for x in (fx0, fx1):
        put(x, y, C["wall-yellow-dark"]); put(x + 1, y, C["skin-dark"])
for x in list(range(fx0, fx1 + 1, 8)) + [fx1]:  # cọc rào
    for y in (fy0, fy1):
        if y == fy1 and gate0 <= x <= gate1:
            continue
        box(x - 1, y - 2, 3, 5, C["wall-yellow"])
for y in range(fy0, fy1, 8):
    for x in (fx0, fx1):
        box(x - 1, y - 1, 3, 5, C["wall-yellow"])
for (x, y, w, h) in BEDS:
    box(x - 1, y - 1, w + 2, h + 2, C["skin-mid"])
    rect(x + 1, y + 1, w - 2, h - 2, C["skin-dark"])
    for r in range(y + 3, y + h - 2, 4):  # rãnh luống
        rect(x + 2, r, w - 4, 1, C["hair"])
# lối đi giữa vườn xuống cổng
for y in range(fy0 + 2, fy1 + 2):
    for x in range(gate0 + 3, gate1 - 2):
        if px[x, y] == C["leaf"] or px[x, y][:3] in [c[:3] for c in (C["leaf-light"], C["leaf-dark"])]:
            pass
# ---------- bãi phế liệu ----------
sx0, sy0, sx1, sy1 = SCRAP
for y in range(sy0, sy1):
    for x in range(sx0, sx1):
        dx, dy = (x - (sx0 + sx1) / 2) / ((sx1 - sx0) / 2), (y - (sy0 + sy1) / 2) / ((sy1 - sy0) / 2)
        r = dx * dx + dy * dy + .15 * math.sin(x * .7) * math.cos(y * .5)
        if r < 1:
            put(x, y, C["concrete"] if (x * 3 + y * 5) % 11 else C["asphalt-light"])
        elif r < 1.12:
            put(x, y, C["skin-mid"])


def tire(cx, cy, r=5):
    for y in range(cy - r, cy + r + 1):
        for x in range(cx - r, cx + r + 1):
            d = math.hypot(x - cx, y - cy)
            if d <= r:
                put(x, y, C["outline"] if d > r - 1 or d < r - 3.2 else C["asphalt-deep"] if d < r - 2 else C["asphalt"])
    put(cx - 2, cy - r + 1, C["asphalt-light"])


def sheet(x, y, w, h):  # tấm tôn gợn sóng
    box(x, y, w, h, C["metal"])
    for i in range(x + 2, x + w - 1, 3):
        rect(i, y + 1, 1, h - 2, C["metal-light"])
    rect(x + 1, y + h - 2, w - 2, 1, C["metal-dark"])


sheet(244, 34, 22, 12)
sheet(282, 62, 18, 14)
box(290, 30, 14, 20, C["white"]); rect(291, 39, 12, 1, C["concrete-light"]); rect(301, 33, 1, 4, C["metal-dark"])  # tủ lạnh hỏng
tire(258, 66); tire(270, 72, 4); tire(304, 82, 4)
box(246, 80, 16, 8, C["brick"]); rect(247, 81, 14, 2, C["brick-light"])  # thùng gỗ
for (x, y, c) in [(268, 50, C["red"]), (276, 46, C["glass"]), (284, 86, C["leaf-light"]), (240, 58, C["orange"]),
                  (296, 54, C["red"]), (262, 88, C["glass"]), (278, 34, C["orange-light"]), (252, 50, C["leaf-light"])]:
    box(x, y, 4, 5, c)  # lon, chai
for _ in range(50):
    x, y = rnd.randrange(sx0 + 6, sx1 - 6), rnd.randrange(sy0 + 6, sy1 - 6)
    if px[x, y][:3] in (C["concrete"][:3], C["asphalt-light"][:3]):
        put(x, y, rnd.choice([C["metal-light"], C["metal-dark"], C["brick-light"], C["skin-dark"]]))

# ---------- cây xoài ----------
tree = Image.open(ROOT / "art/final/props/tree-round.png").convert("RGBA")
tx, ty = TREE
shadow = [(x, y) for y in range(ty - 4, ty + 6) for x in range(tx - 22, tx + 22) if ((x - tx) / 22) ** 2 + ((y - ty - 1) / 5) ** 2 <= 1]
for (x, y) in shadow:
    p = px[x, y]
    put(x, y, (p[0] * 3 // 4, p[1] * 3 // 4, p[2] * 3 // 4, 255))
im.alpha_composite(tree, (tx - tree.width // 2, ty - tree.height + 6))

# ---------- cầu câu gỗ ----------
dx0, dx1, dy0, dy1 = DOCK
for (x, y) in [(dx0 - 1, dy1 - 2), (dx1 - 2, dy1 - 2), (dx0 - 1, dy0 + 24), (dx1 - 2, dy0 + 24)]:
    box(x, y, 4, 6, C["skin-dark"])  # cọc
rect(dx0, dy0, dx1 - dx0, dy1 - dy0, C["outline"])
for y in range(dy0 + 1, dy1 - 1):
    c = C["wall-yellow-dark"] if (y - dy0) % 4 else C["skin-mid"]
    rect(dx0 + 1, y, dx1 - dx0 - 2, 1, c)
    if (y - dy0) % 4 == 2:
        put(dx0 + 3, y, C["skin-dark"]); put(dx1 - 4, y, C["skin-dark"])
for y in range(dy1, dy1 + 3):  # bóng dưới mép cầu
    for x in range(dx0, dx1):
        if px[x, y][2] > 100:
            put(x, y, C["blue-deep"])

# ---------- cọc đặt lờ ----------
for (x, y) in TRAPS:
    for (ox, h) in [(-5, 10), (5, 9)]:
        rect(x + ox, y - h, 2, h, C["outline"]); rect(x + ox, y - h, 1, h - 1, C["wall-yellow"])
    for i in range(-4, 5):
        put(x + i, y + 1, C["glass"])

# ---------- lau sậy dọc bờ ----------
def reed(x, y):
    h = rnd.randrange(8, 14)
    for k in range(h):
        put(x + (1 if k > h * .7 and x % 2 else 0), y - k, C["leaf-dark"] if k < h - 3 else C["leaf"])
    for (ox, oy) in [(0, -h), (1, -h - 1), (-1, -h + 1), (0, -h - 1), (1, -h)]:
        put(x + ox, y + oy, C["paint-line"] if oy < -h else C["concrete-light"])


skip = [(dx0 - 4, dx1 + 4), (PATH_X0 - 6, PATH_X1 + 8)] + [(x - 10, x + 10) for x, _ in TRAPS]
for x in range(2, W - 2, 3):
    if any(a <= x <= b for a, b in skip) or rnd.random() < .25:
        continue
    reed(x, water_y(x) + rnd.randrange(-1, 3))

big = im.resize((W * 2, H * 2), Image.NEAREST)
out = ROOT / "art/final/props/river-bank.png"
big.save(out)
layout = {
    "_doc": "Toạ độ màn 640x360 (đã nhân 2) cho RiverScene. beds: x,y,w,h luống; tree: gốc cây xoài; dock: điểm đứng câu; traps: chỗ đặt lờ; scrap: tâm bãi phế liệu; path: x lối ra mép trên.",
    "beds": [[x * 2, y * 2, w * 2, h * 2] for x, y, w, h in BEDS],
    "tree": [TREE[0] * 2, TREE[1] * 2],
    "dock": [(dx0 + dx1), (dy1 - 6) * 2],
    "traps": [[x * 2, y * 2] for x, y in TRAPS],
    "scrap": [(sx0 + sx1), (sy0 + sy1)],
    "path": [(PATH_X0 + PATH_X1), 0],
    "fence": [v * 2 for v in FENCE],
    "water": WATER * 2,
}
(ROOT / "art/work/river-bank-layout.json").write_text(json.dumps(layout, ensure_ascii=False, indent=1), encoding="utf-8")
print("ok", out, layout)

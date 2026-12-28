"""Bãi Sông Lau v4: dựng hoàn toàn bằng bộ LimeZu Modern Exteriors (credit LimeZu bắt buộc).

Mặt đất ghép từ autotile 47 ô (GameMaker singles) của bộ asset: cỏ/đất cam (#2), bờ cỏ có vách đất xuống
nước (#3), nước sâu (#16). Script tự đọc từng ô xem góc nào là địa hình nào (không cần biết thứ tự ô),
rồi chọn ô khớp với 8 ô xung quanh. Cầu gỗ ghép tấm ván Pier_*, hàng rào vườn ghép khung 3x4 ô của
17_Garden. Đồ vật: art/final/props/river/lz/*.png (make_limezu_river_props.py), engine vẽ xen theo chiều sâu.

Ra:  art/final/props/river-map.png       mặt đất, phóng 2 lần
     art/final/props/river-map-walk.png  mặt nạ đi lại, 1 px = 4 điểm màn (trắng = đi được)
     art/final/props/river-map.json      bố cục (điểm màn)
Chạy: python -X utf8 art/src/make_limezu_river_props.py && python -X utf8 art/src/make_river_world.py
"""
import json
import math
import random
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
ME = Path("F:/modernexteriors-win/Modern_Exteriors_16x16")
TS = ME / "ME_Theme_Sorter_16x16"
AUTO = str(ME / "Autotiles_16x16/Game_Maker_Studio_Autotiles_Singles_16x16/Game_Maker_Studio_Autotiles_Singles_16x16_%d.png")
OUT = ROOT / "art/final/props"
W = H = 720          # px art
Z = 2                # phóng khi hiển thị
MASK = 4             # điểm màn mỗi px mặt nạ
T = 16
NT = W // T
rnd = random.Random(7)

# ---------------- bố cục (px art) ----------------
ROAD = [(362, -10), (362, 60), (356, 140), (340, 220), (300, 300), (250, 360), (200, 420), (160, 480), (144, 548)]
BRANCH = [(336, 210), (290, 250), (240, 262), (160, 262), (160, 236)]   # rẽ vào cổng vườn (đủ 2 ô rộng)
JUNK_PATH = [(360, 120), (430, 130), (500, 150)]
FENCE = (40, 48, 296, 240)          # khung hàng rào, khớp lưới 16 (cạnh dưới: thanh ở 224..240, chân cột tới 256)
GATE = (144, 176)                   # khe cổng ở cạnh dưới
BLOCKS = [(72, 80), (184, 80), (72, 152), (184, 152)]   # khu ô trồng, mỗi khu 4x3 ô 16 px
CELL = 16
JUNK = (560, 160, 140, 96)          # tâm x, y, bán trục: đất nện bãi phế liệu
PIER = (128, 560, 160, 656)         # cầu gỗ x0, y0, x1, y1


def shore(x):  # mép nước (y), sóng nhẹ
    return 586 + 6 * math.sin(x / 47) + 3 * math.sin(x / 17 + 1)


def dist_seg(px, py, a, b):
    ax, ay = a; bx, by = b
    dx, dy = bx - ax, by - ay
    t = max(0, min(1, ((px - ax) * dx + (py - ay) * dy) / (dx * dx + dy * dy or 1)))
    return math.hypot(px - ax - t * dx, py - ay - t * dy)


def dist_path(px, py, pts):
    return min(dist_seg(px, py, pts[i], pts[i + 1]) for i in range(len(pts) - 1))


# ---------------- loại đất từng ô 16 px ----------------
G, D, WA = range(3)
fx0, fy0, fx1, fy1 = FENCE
ter = [[G] * NT for _ in range(NT)]
deep = [[False] * NT for _ in range(NT)]
for ty in range(NT):
    for tx in range(NT):
        cx, cy = tx * T + 8, ty * T + 8
        if fx0 <= cx < fx1 and fy0 <= cy < fy1:
            continue                                   # trong vườn: cỏ
        if cy > shore(cx) + 2:
            ter[ty][tx] = WA
            deep[ty][tx] = cy - shore(cx) > 60
        elif dist_path(cx, cy, ROAD) < 22 or dist_path(cx, cy, BRANCH) < 16 or dist_path(cx, cy, JUNK_PATH) < 16:
            ter[ty][tx] = D
        else:
            jx, jy, rx, ry = JUNK
            if ((cx - jx) / rx) ** 2 + ((cy - jy) / ry) ** 2 < 1:
                ter[ty][tx] = D


def at(grid, tx, ty, dflt):
    tx = min(NT - 1, max(0, tx)); ty = min(NT - 1, max(0, ty))
    return grid[ty][tx]


# ---------------- đọc autotile ----------------
DIRS = [(0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1)]  # N NE E SE S SW W NW
BLK = {(0, -1): (5, 0, 11, 5), (1, -1): (11, 0, 16, 5), (1, 0): (11, 5, 16, 11), (1, 1): (11, 11, 16, 16),
       (0, 1): (5, 11, 11, 16), (-1, 1): (0, 11, 5, 16), (-1, 0): (0, 5, 5, 11), (-1, -1): (0, 0, 5, 5), (0, 0): (5, 5, 11, 11)}


def load_set(n, blob):
    im = Image.open(AUTO % n).convert("RGBA")
    tiles = []
    for i in range(im.width // T * (im.height // T)):
        t = im.crop((i % 12 * T, i // 12 * T, i % 12 * T + T, i // 12 * T + T))
        if t.getextrema()[3][0] == 0:
            continue                                   # ô trống / có chỗ trong suốt
        px = t.load()

        def frac(b):
            x0, y0, x1, y1 = b
            k = sum(1 for y in range(y0, y1) for x in range(x0, x1) if blob(px[x, y]))
            return k / ((x1 - x0) * (y1 - y0))
        fr = tuple(frac(BLK[d]) for d in DIRS)
        tiles.append((int(frac(BLK[(0, 0)]) > .5), tuple(int(f > .5) for f in fr), t, fr))
    return tiles


# Quy ước của bộ: blob (ô số 1 là blob đặc) là địa hình "thấp": đất, nước, nước sâu; mép chuyển tiếp nằm trong ô blob,
# ô địa hình "cao" (cỏ) luôn là ô thuần.
SET_DIRT = load_set(2, lambda p: p[0] > p[1])                       # blob = đất cam, nền = cỏ
SET_BANK = load_set(3, lambda p: p[2] > p[0] + 30)                  # blob = nước, nền = bờ cỏ
SET_DEEP = load_set(16, lambda p: p[0] < 0x30 and p[1] < 0x80)      # blob = nước sâu, nền = nước nông


def pick(tset, center, want):
    # khớp sát nhất theo tỉ lệ điểm ảnh (ô góc trong nhỏ xíu cũng bị loại khi cần ô thuần)
    cand = [t for t in tset if t[0] == center]
    return min(cand, key=lambda t: sum(abs(f - w) for f, w in zip(t[3], want)))[2]


def want_mask(tx, ty, is_blob):
    n = {d: is_blob(tx + d[0], ty + d[1]) for d in DIRS}
    out = []
    for d in DIRS:
        if d[0] and d[1]:   # góc: chỉ là blob khi cả hai cạnh kề và ô chéo đều là blob
            out.append(int(n[d] and n[(d[0], 0)] and n[(0, d[1])]))
        else:
            out.append(int(n[d]))
    return tuple(out)


def single(path):
    im = Image.open(path).convert("RGBA")
    return im


TER = TS / "1_Terrains_and_Fences_Singles_16x16"
WATER_DECO = [single(TER / f"ME_Singles_Terrains_and_Fences_16x16_Props_Water_{i}.png") for i in range(1, 11)]
LILY = [single(TER / f"ME_Singles_Terrains_and_Fences_16x16_Props_Water_{i}.png") for i in (11, 12, 13)]
GRASS_DECO = [single(TER / f"ME_Singles_Terrains_and_Fences_16x16_Props_Grass_{i}.png") for i in range(9, 14)]  # 1-8 là ô hố/đất


def plain_grass():
    """Ô cỏ trơn 16x16 trong bộ địa hình: kín, gần như toàn màu cỏ."""
    out = []
    for f in sorted(TER.glob("*.png")):
        im = Image.open(f).convert("RGBA")
        if im.size != (T, T) or im.getextrema()[3][0] < 255:
            continue
        px = list(im.getdata())
        if sum(1 for p in px if p[1] > p[0] + 20 and p[1] > p[2] + 20) / len(px) > .97:
            out.append(im)
    return out


GRASS = plain_grass()
print("ô cỏ trơn:", len(GRASS))
DIRT_DECO = [single(TER / f"ME_Singles_Terrains_and_Fences_16x16_Props_Dirt_{i}.png") for i in range(1, 31)]

# ---------------- tô nền ----------------
img = Image.new("RGBA", (W, H))
lily_spots = {(17, 39), (22, 38), (30, 41), (38, 39), (43, 40), (5, 40)}
for ty in range(NT):
    for tx in range(NT):
        k = ter[ty][tx]
        nb = [at(ter, tx + d[0], ty + d[1], k) for d in DIRS]
        if k == G:
            t = rnd.choice(GRASS) if GRASS else pick(SET_DIRT, 0, (0,) * 8)
        elif k == D:
            t = pick(SET_DIRT, 1, want_mask(tx, ty, lambda x, y: at(ter, x, y, G) != G))
        else:
            pure = all(v == WA for v in nb)
            if deep[ty][tx]:
                t = pick(SET_DEEP, 1, want_mask(tx, ty, lambda x, y: at(deep, x, y, False)))
            elif not pure:
                t = pick(SET_BANK, 1, want_mask(tx, ty, lambda x, y: at(ter, x, y, G) == WA))
            elif (tx, ty) in lily_spots:
                t = rnd.choice(LILY)
            elif rnd.random() < .14:
                t = rnd.choice(WATER_DECO)
            else:
                t = pick(SET_BANK, 1, (1,) * 8)
        img.alpha_composite(t, (tx * T, ty * T))
        # điểm xuyết: hoa cỏ trên cỏ, sỏi trên đất (chỉ ô thuần, không đè mép)
        if k == G and all(v == G for v in nb) and rnd.random() < .16:
            d = rnd.choice(GRASS_DECO)
            img.alpha_composite(d, (tx * T + (T - d.width) // 2, ty * T + (T - d.height) // 2))
        if k == D and all(v == D for v in nb) and rnd.random() < .18:
            d = rnd.choice(DIRT_DECO)
            img.alpha_composite(d, (tx * T + rnd.randrange(0, T - d.width + 1), ty * T + rnd.randrange(0, T - d.height + 1)))

# ---------------- cầu gỗ (vẽ vào nền: đi lên được) ----------------
CAMP = TS / "11_Camping_Singles_16x16"
cam = lambda n: single(CAMP / f"ME_Singles_Camping_16x16_{n}.png")
planks = [cam(f"Pier_{i}") for i in (7, 8, 9, 10)]
px0, py0, px1, py1 = PIER
for y in range(py0, py1, T):
    for x in range(px0, px1, T):
        img.alpha_composite(rnd.choice(planks), (x, y))
pole = cam("Pier_Pole_1")
pb = pole.getbbox()
pole = pole.crop(pb)
for y in (592, 618):
    img.alpha_composite(pole, (px0 - pole.width + 2, y))
    img.alpha_composite(pole, (px1 - 2, y))

# ---------------- hàng rào vườn (khung 3x4 ô trong 17_Garden, góc 160,608) ----------------
gsheet = Image.open(TS / "17_Garden_16x16.png").convert("RGBA")
ft = lambda c, r: gsheet.crop((160 + c * T, 608 + r * T, 176 + c * T, 624 + r * T))
g0, g1 = GATE
for x in range(fx0, fx1, T):
    img.alpha_composite(ft(0 if x == fx0 else 2 if x == fx1 - T else 1, 0), (x, fy0))
for y in range(fy0 + T, fy1 - T, T):
    img.alpha_composite(ft(0, 1), (fx0, y))
    img.alpha_composite(ft(2, 1), (fx1 - T, y))
for x in range(fx0, fx1, T):
    if g0 <= x < g1:
        continue
    c = 0 if x in (fx0, g1) else 2 if x in (fx1 - T, g0 - T) else 1
    img.alpha_composite(ft(c, 2), (x, fy1 - T))  # hàng 3 của khung là mẩu cột cụt thò thanh ngang: không dùng

# ---------------- lưu nền ----------------
OUT.mkdir(parents=True, exist_ok=True)
rgb = img.convert("RGB")
rgb.resize((W * Z, H * Z), Image.NEAREST).save(OUT / "river-map.png")
rgb.resize((W * 2, H * 2), Image.NEAREST).crop((0, 0, 1280, 720)).save(ROOT / "art/work/river-world_x2_crop.png")

# ---------------- đồ vật (px art: chân ở x, y), chặn theo khung chân ----------------
S = lambda v: round(v * Z)
props = []


def prop(name, x, y, solid=None):
    props.append({"img": name, "x": S(x), "y": S(y), "solid": [S(solid[0]), S(solid[1])] if solid else None})


trees = [(72, 300), (164, 330), (250, 298), (108, 404)]
for (x, y) in trees:
    prop("props/river/tree-mango", x, y + 4, (12, 6))   # xoài (có bản -ripe khi chín)
LZ = "props/river/lz/"
for n, x, y, s in [
    # cây, bụi, đá
    ("tree-big-1", 612, 312, (14, 6)), ("tree-round-2", 692, 430, (12, 6)), ("pine-1", 22, 478, (10, 6)),
    ("tree-round-1", 446, 36, (12, 6)), ("tree-big-2", 694, 46, (14, 6)), ("pine-2", 16, 310, (10, 6)),
    ("tree-round-3", 340, 440, (12, 6)), ("pine-1", 470, 520, (10, 6)), ("tree-wide", 270, 560, (20, 6)),
    ("bush-big-1", 476, 340, (30, 8)), ("bush-big-2", 600, 480, (30, 8)), ("bush-1", 300, 480, (14, 6)),
    ("bush-2", 50, 566, (14, 6)), ("bush-3", 380, 572, (14, 6)), ("bush-1", 640, 566, (14, 6)), ("bush-2", 220, 400, (14, 6)),
    ("berry-1", 330, 262, (12, 6)), ("berry-2", 26, 120, (12, 6)), ("bush-3", 20, 230, (14, 6)),
    ("rock-1", 410, 410, (12, 6)), ("rock-2", 702, 510, (12, 6)), ("rock-3", 236, 470, (12, 6)), ("rock-4", 560, 560, None),
    ("stump", 610, 412, (10, 6)), ("cut-wood", 530, 412, (14, 6)), ("mushrooms", 64, 446, None),
    ("sign", 196, 270, (6, 4)), ("sign", 404, 108, (6, 4)),
    # cầu câu
    ("fish-crate", 186, 574, (18, 6)), ("fish-bucket", 104, 572, None), ("boat", 186, 646, None), ("floating-wood", 420, 690, None),
    # bãi phế liệu
    ("shack", 604, 120, (72, 18)), ("wreck-stack", 470, 156, (56, 14)), ("wreck-1", 664, 214, (56, 12)), ("wreck-3", 540, 256, (56, 12)),
    ("pile-1", 690, 160, (50, 10)), ("pile-2", 566, 196, (50, 10)), ("scrap-pile", 448, 222, (64, 10)), ("pipes", 632, 254, (44, 10)),
    ("barrels", 530, 104, (26, 8)), ("tire", 590, 230, (12, 6)), ("small-pile-1", 470, 96, (22, 6)), ("dumpster", 694, 104, (26, 8)),
    ("small-pile-2", 410, 250, (22, 6)), ("barrel", 506, 196, (12, 6)),
]:
    prop(LZ + n, x, y, s)

# ---------------- mặt nạ đi lại ----------------
n = W * Z // MASK
walk = Image.new("L", (n, n), 255)
for my in range(n):
    for mx in range(n):
        ax, ay = (mx * MASK + MASK // 2) / Z, (my * MASK + MASK // 2) / Z
        k = ter[min(NT - 1, int(ay) // T)][min(NT - 1, int(ax) // T)]
        on_pier = PIER[0] + 2 <= ax <= PIER[2] - 2 and PIER[1] <= ay <= PIER[3] - 4
        if k == WA and not on_pier:
            walk.putpixel((mx, my), 0)
walk.save(OUT / "river-map-walk.png")

solids = [
    [S(fx0), S(fy0 + 2), S(fx1 - fx0), S(12)],                 # thanh trên
    [S(fx0 + 2), S(fy0), S(10), S(fy1 - fy0)],                 # hai bên
    [S(fx1 - 12), S(fy0), S(10), S(fy1 - fy0)],
    [S(fx0), S(fy1 - 12), S(g0 - fx0), S(10)],                 # thanh dưới, chừa cổng (khớp hình rào, không lố xuống cỏ)
    [S(g1), S(fy1 - 12), S(fx1 - g1), S(10)],
]
for p in props:
    if p["solid"]:
        w, h = p["solid"]
        solids.append([p["x"] - w // 2, p["y"] - h, w, h])

props.sort(key=lambda p: p["y"])  # engine vẽ theo thứ tự chân từ trên xuống
plots = [[S(x), S(y), S(4 * CELL), S(3 * CELL)] for x, y in BLOCKS]
traps = [[S(x), S(shore(x) + 18), 1] for x in (420, 470, 520, 570, 620)]
layout = {
    "size": [W * Z, H * Z], "mask": MASK, "scale": Z,
    "exit": [S(362), S(4)], "spawn": [S(362), S(70)],
    "dock": [S(144), S(642)], "bobber": [S(104), S(652)],
    "garden": [S(fx0), S(fy0), S(fx1 - fx0), S(fy1 - fy0)],
    "junk": [S(JUNK[0]), S(JUNK[1]), S(JUNK[2]), S(JUNK[3])],
    "plots": plots, "cell": S(CELL),
    "trees": [[S(x), S(y + 4)] for x, y in trees],
    "traps": traps, "solids": solids, "props": props,
}
(OUT / "river-map.json").write_text(json.dumps(layout, ensure_ascii=False), encoding="utf-8")
print("ok", img.size, len(props), "props")

"""Map 7 Hồ Trăng Rằm: cái hồ trong công viên (bãi cắm trại), ghép bằng autotile nước LimeZu Modern Exteriors.

Cách ghép giống make_river_world.py: bộ 3 (nước / bờ cỏ) và bộ 16 (nước sâu / nước nông), chọn ô khớp 8 ô xung quanh.
Ô cỏ thuần để trong suốt (nền cỏ công viên đã có sẵn). Cầu ván Pier_7..10 nhô ra từ lối đi dọc ở giữa.
Điểm xuyết: lá sen (Props_Water_11..13), gỗ trôi, phao (Camping). Toàn bộ là ảnh LimeZu, không vẽ tay.

Ra:  art/final/props/m7-lake.png   224 x 112 (14 x 7 ô), đặt góc trên trái ở ô (2, 1) của khối công viên
     art/final/props/m7-lake.json  vùng nước (để chặn xe), tính theo ô trong ảnh
Chạy: python -X utf8 art/src/make_lz_lake7.py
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
T = 16
NX, NY = 14, 7
PIER_X = (6, 8)       # cột ô của cầu ván (khớp lối đi dọc lx 8..9 của khối: ảnh đặt từ lx 2)
PIER_Y0 = 3           # cầu chạy từ hàng này xuống mép dưới
rnd = random.Random(20261221)

G, WA = 0, 1
ter = [[G] * NX for _ in range(NY)]
deep = [[False] * NX for _ in range(NY)]
cx, cy, rx, ry = NX / 2, NY / 2 - .3, NX / 2 - .4, NY / 2 - .2
for ty in range(NY):
    for tx in range(NX):
        x, y = tx + .5, ty + .5
        wob = .08 * math.sin(tx * 1.7) + .06 * math.sin(ty * 2.3 + 1)
        d = ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2
        if d < 1 + wob:
            ter[ty][tx] = WA
            deep[ty][tx] = d < .38
# lối xuống cầu: mép dưới giữa hồ là nước (cầu bắc qua)
for ty in range(PIER_Y0, NY):
    for tx in range(PIER_X[0], PIER_X[1]):
        if ty < NY - 1:
            ter[ty][tx] = WA


def at(grid, tx, ty, dflt):
    if tx < 0 or ty < 0 or tx >= NX or ty >= NY:
        return dflt
    return grid[ty][tx]


DIRS = [(0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1)]
BLK = {(0, -1): (5, 0, 11, 5), (1, -1): (11, 0, 16, 5), (1, 0): (11, 5, 16, 11), (1, 1): (11, 11, 16, 16),
       (0, 1): (5, 11, 11, 16), (-1, 1): (0, 11, 5, 16), (-1, 0): (0, 5, 5, 11), (-1, -1): (0, 0, 5, 5), (0, 0): (5, 5, 11, 11)}


def load_set(n, blob):
    im = Image.open(AUTO % n).convert("RGBA")
    tiles = []
    for i in range(im.width // T * (im.height // T)):
        t = im.crop((i % 12 * T, i // 12 * T, i % 12 * T + T, i // 12 * T + T))
        if t.getextrema()[3][0] == 0:
            continue
        px = t.load()

        def frac(b):
            x0, y0, x1, y1 = b
            k = sum(1 for y in range(y0, y1) for x in range(x0, x1) if blob(px[x, y]))
            return k / ((x1 - x0) * (y1 - y0))
        fr = tuple(frac(BLK[d]) for d in DIRS)
        tiles.append((int(frac(BLK[(0, 0)]) > .5), tuple(int(f > .5) for f in fr), t, fr))
    return tiles


SET_BANK = load_set(3, lambda p: p[2] > p[0] + 30)
SET_DEEP = load_set(16, lambda p: p[0] < 0x30 and p[1] < 0x80)


def pick(tset, center, want):
    cand = [t for t in tset if t[0] == center]
    return min(cand, key=lambda t: sum(abs(f - w) for f, w in zip(t[3], want)))[2]


def want_mask(tx, ty, is_blob):
    n = {d: is_blob(tx + d[0], ty + d[1]) for d in DIRS}
    out = []
    for d in DIRS:
        if d[0] and d[1]:
            out.append(int(n[d] and n[(d[0], 0)] and n[(0, d[1])]))
        else:
            out.append(int(n[d]))
    return tuple(out)


TER = TS / "1_Terrains_and_Fences_Singles_16x16"
CAMP = TS / "11_Camping_Singles_16x16"
single = lambda p: Image.open(p).convert("RGBA")
WATER_DECO = [single(TER / f"ME_Singles_Terrains_and_Fences_16x16_Props_Water_{i}.png") for i in range(1, 11)]
LILY = [single(TER / f"ME_Singles_Terrains_and_Fences_16x16_Props_Water_{i}.png") for i in (11, 12, 13)]
cam = lambda n: single(CAMP / f"ME_Singles_Camping_16x16_{n}.png")

img = Image.new("RGBA", (NX * T, NY * T))
for ty in range(NY):
    for tx in range(NX):
        if ter[ty][tx] != WA:
            continue                       # cỏ: để trong suốt, nền công viên lộ ra
        nb = [at(ter, tx + d[0], ty + d[1], G) for d in DIRS]
        if deep[ty][tx]:
            t = pick(SET_DEEP, 1, want_mask(tx, ty, lambda x, y: at(deep, x, y, False)))
        elif not all(v == WA for v in nb):
            t = pick(SET_BANK, 1, want_mask(tx, ty, lambda x, y: at(ter, x, y, G) == WA))
        else:
            t = pick(SET_BANK, 1, (1,) * 8)
        img.alpha_composite(t, (tx * T, ty * T))
        pure = all(v == WA for v in nb) and not deep[ty][tx]
        inpier = PIER_X[0] - 1 <= tx <= PIER_X[1] and ty >= PIER_Y0 - 1
        if pure and not inpier:
            r = rnd.random()
            if r < .22:
                img.alpha_composite(rnd.choice(LILY), (tx * T, ty * T))
            elif r < .32:
                img.alpha_composite(rnd.choice(WATER_DECO), (tx * T, ty * T))

# cầu ván: từ hàng PIER_Y0 xuống mép dưới
planks = [cam(f"Pier_{i}") for i in (7, 8, 9, 10)]
for ty in range(PIER_Y0, NY):
    for tx in range(PIER_X[0], PIER_X[1]):
        img.alpha_composite(rnd.choice(planks), (tx * T, ty * T))

# phao, gỗ trôi rải trên nước sâu
for name, (tx, ty) in (("Buoy_1", (3, 2)), ("Floating_Wood_1", (10, 2)), ("Buoy_3", (11, 4))):
    p = CAMP / f"ME_Singles_Camping_16x16_{name}.png"
    if p.exists() and ter[ty][tx] == WA:
        im = single(p)
        img.alpha_composite(im, (tx * T + (T - im.width) // 2, ty * T + (T - im.height) // 2))

img.save(OUT / "m7-lake.png")
water = [[1 if ter[ty][tx] == WA and not (PIER_X[0] <= tx < PIER_X[1] and ty >= PIER_Y0) else 0 for tx in range(NX)] for ty in range(NY)]
(OUT / "m7-lake.json").write_text(json.dumps({"w": NX, "h": NY, "pier": [PIER_X[0], PIER_Y0, PIER_X[1], NY], "water": water}))
print("ok", img.size)
for row in water:
    print("".join("~" if v else "." for v in row))

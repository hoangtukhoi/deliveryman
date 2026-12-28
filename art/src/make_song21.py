"""Bãi Sông Lau 2.1: dựng lại mặt đất (chỉ bản giờ thật dùng, bản thường giữ river-map cũ).

Tất cả ghép từ LimeZu Modern Exteriors (credit bắt buộc): cỏ/đất/nước là bộ ô 47 (GameMaker singles 1, 3, 16),
chỗ bờ và đường đi chéo dùng 4 miếng chéo của tờ 1_Terrains_and_Fences nên không còn gãy bậc thang.
Bụi bông lau là ảnh Gemini có sẵn (art/raw/props/river/river-edge_v1.png), thu về đúng cỡ điểm LimeZu.

Ra:  art/final/props/song21.png        mặt đất (px art, KHÔNG phóng)
     art/final/props/song21-walk.png   mặt nạ đi lại, 1 px = 4 điểm màn (trắng = đi được)
     art/final/props/song21.json       bố cục (điểm màn = px art x 2)
     art/work/song21/xem.png           hình ghép xem thử cả map
Chạy: python -X utf8 art/src/make_song21.py
"""
import json
import math
import random
import sys
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
ME = Path("F:/modernexteriors-win/Modern_Exteriors_16x16")
TS = ME / "ME_Theme_Sorter_16x16"
AUTO = str(ME / "Autotiles_16x16/Game_Maker_Studio_Autotiles_Singles_16x16/Game_Maker_Studio_Autotiles_Singles_16x16_%d.png")
OUT = ROOT / "art/final/props"
WORK = ROOT / "art/work/song21"
WORK.mkdir(parents=True, exist_ok=True)
T, Z, MASK = 16, 2, 4
NX, NY = 45, 42
W, H = NX * T, NY * T
rnd = random.Random(2112)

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
            return sum(1 for y in range(y0, y1) for x in range(x0, x1) if blob(px[x, y])) / ((x1 - x0) * (y1 - y0))
        tiles.append((int(frac(BLK[(0, 0)]) > .5), t, tuple(frac(BLK[d]) for d in DIRS)))
    return tiles


sheet = Image.open(TS / "1_Terrains_and_Fences_16x16.png").convert("RGBA")


def diag_set(x0, y0):
    """2 cột x 4 hàng miếng chéo: blob ở giữa hình thoi. Khoá: góc còn lại (không phải blob) + tầng trên/dưới."""
    c = lambda i, j: sheet.crop((x0 + i * T, y0 + j * T, x0 + i * T + T, y0 + j * T + T))
    return {"TL": (c(0, 0), c(0, 1)), "TR": (c(1, 0), c(1, 1)), "BL": (c(0, 2), c(0, 3)), "BR": (c(1, 2), c(1, 3))}


def block_set(x0, y0):
    """8 ô viền + 4 góc trong lấy thẳng từ tờ gốc (góc tròn đẹp hơn ô GameMaker). Khoá: hướng nào là đất cao."""
    c = lambda i, j: sheet.crop((x0 + i * T, y0 + j * T, x0 + i * T + T, y0 + j * T + T))
    return {"N": c(1, 0), "W": c(0, 1), "E": c(2, 1), "S": c(1, 2), "NW": c(0, 0), "NE": c(2, 0), "SW": c(0, 2), "SE": c(2, 2),
            "full": c(1, 1), "nw": c(4, 1), "ne": c(3, 1), "sw": c(4, 0), "se": c(3, 0)}


is_dirt = lambda p: p[0] > p[1]
is_water = lambda p: p[2] > p[0] + 30
is_deep = lambda p: p[0] < 0x30 and p[1] < 0x80
PIECES = ["N", "NE", "E", "SE", "S", "SW", "W", "NW", "nw", "ne", "sw", "se", "TL0", "TL1", "TR0", "TR1", "BL0", "BL1", "BR0", "BR1"]   # hàng trong tờ sóng ven bờ
DIRT = (load_set(1, is_dirt), diag_set(80, 480), block_set(0, 480), False)
CLAY = (load_set(2, is_dirt), diag_set(208, 480), block_set(128, 480), False)
BANK = (load_set(3, is_water), diag_set(80, 560), block_set(0, 560), False)
DEEP = (load_set(16, is_deep), diag_set(336, 176), block_set(256, 176), True)   # True: hình thoi ngược (nông nằm trong sâu)


def pick(tset, center, want):
    cand = [t for t in tset if t[0] == center]
    return min(cand, key=lambda t: sum(abs(f - w) for f, w in zip(t[2], want)))[1]


def quarters(blk, n):
    """bộ không có tờ 47 ô: ghép ô từ bốn góc 8 px của mấy miếng viền"""
    t = Image.new("RGBA", (T, T))
    for v, dy in (("N", -1), ("S", 1)):
        for h, dx in (("W", -1), ("E", 1)):
            a, b, c = n[(0, dy)], n[(dx, 0)], n[(dx, dy)]
            k = v + h if not a and not b else v if not a else h if not b else (v + h).lower() if not c else "full"
            x0, y0 = (0 if dx < 0 else 8), (0 if dy < 0 else 8)
            t.paste(blk[k].crop((x0, y0, x0 + 8, y0 + 8)), (x0, y0))
    return t


def compose(img, blob, kit):
    """blob[ty][tx] True = địa hình thấp (đất, nước, nước sâu). Bậc thang 1 ô được thay bằng miếng chéo. Trả về {ô đã vẽ: tên miếng} (tên None: ô GameMaker, không có khung động)."""
    tset, diag, blk, inv = kit
    B = lambda x, y: blob[min(NY - 1, max(0, y))][min(NX - 1, max(0, x))]
    put = {}
    for y in range(NY):
        for x in range(NX):
            if B(x, y):
                continue
            n, s, w, e = B(x, y - 1), B(x, y + 1), B(x - 1, y), B(x + 1, y)
            if n + s + w + e != 2 or (n and s) or (w and e):
                continue
            if inv:
                put[(x, y)] = ("T" if n else "B") + ("L" if w else "R"), 1 if n else 0
            else:
                put[(x, y)] = ("T" if s else "B") + ("L" if e else "R"), 0 if s else 1
    for (x, y), (key, k) in list(put.items()):
        vy = 1 if key[0] == "T" else -1
        side = -1 if key[1] == "L" else 1
        if inv:
            q, o = (x, y - vy), (x - side, y - vy)
        else:
            q, o = (x, y + vy), (x + side, y + vy)
        if q in put or not B(*q):
            continue
        if B(*o) or o in put:
            put[q] = (key, 1 - k)
    drawn = {}
    for y in range(NY):
        for x in range(NX):
            if (x, y) in put:
                key, k = put[(x, y)]
                t = diag[key][k]; nm = f"{key}{k}"
            elif B(x, y):
                def low(d):
                    q = (x + d[0], y + d[1])
                    if B(*q):
                        return True
                    if q not in put:
                        return False
                    key = put[q][0]
                    cy, cx = (-1 if key[0] == "T" else 1), (-1 if key[1] == "L" else 1)
                    if inv:
                        cx, cy = -cx, -cy
                    return d[0] in (0, cx) and d[1] in (0, cy)
                n = {d: low(d) for d in DIRS}
                hi = ("" if n[(0, -1)] else "N") + ("" if n[(0, 1)] else "S") + ("" if n[(-1, 0)] else "W") + ("" if n[(1, 0)] else "E")
                inner = [nm for nm, d in (("nw", (-1, -1)), ("ne", (1, -1)), ("sw", (-1, 1)), ("se", (1, 1)))
                         if n[(d[0], 0)] and n[(0, d[1])] and not n[d]]
                nm = None
                if hi in blk and not inner:
                    t = blk[hi]; nm = hi
                elif not hi and len(inner) <= 1:
                    t = blk[inner[0]] if inner else blk["full"]; nm = inner[0] if inner else None
                else:
                    want = tuple(int(n[d] and n[(d[0], 0)] and n[(0, d[1])]) if d[0] and d[1] else int(n[d]) for d in DIRS)
                    t = pick(tset, 1, want) if tset else quarters(blk, n)
            else:
                continue
            img.alpha_composite(t, (x * T, y * T))
            drawn[(x, y)] = nm
    return drawn


def shore_atlas():
    """sóng ven bờ LimeZu: 8 khung ngang x 20 miếng dọc (thứ tự PIECES). Khung 0 trùng ô tĩnh."""
    A = ME / "Animated_16x16/Animated_Terrains_16x16"
    w, d, o = [Image.open(A / f"Water_Tileset{n}_16x16.png").convert("RGBA") for n in ("", "_Diagonals", "_Outer_Corners")]
    pos = {"NW": (w, 48, 0, 0), "N": (w, 48, 1, 0), "NE": (w, 48, 2, 0), "W": (w, 48, 0, 1), "E": (w, 48, 2, 1), "SW": (w, 48, 0, 2), "S": (w, 48, 1, 2), "SE": (w, 48, 2, 2),
           "se": (o, 32, 0, 0), "sw": (o, 32, 1, 0), "ne": (o, 32, 0, 1), "nw": (o, 32, 1, 1),
           "TL0": (d, 32, 0, 0), "TL1": (d, 32, 0, 1), "TR0": (d, 32, 1, 0), "TR1": (d, 32, 1, 1), "BL0": (d, 32, 0, 2), "BL1": (d, 32, 0, 3), "BR0": (d, 32, 1, 2), "BR1": (d, 32, 1, 3)}
    out = Image.new("RGBA", (8 * T, len(PIECES) * T))
    for r, n in enumerate(PIECES):
        im, fw, i, j = pos[n]
        for f in range(8):
            out.paste(im.crop((f * fw + i * T, j * T, f * fw + i * T + T, j * T + T)), (f * T, r * T))
    return out


if __name__ == "__main__":
    from song21_layout import build
    build(sys.modules[__name__])

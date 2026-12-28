"""Bày đồ lên Bãi Sông Lau mới, xuất json + mặt nạ đi lại + hình xem thử. Toạ độ px art, chân ở (x, y)."""
import json
import math
import random

import numpy as np
from PIL import Image

from song21_layout import SHORE, FAR, ISLE, BLOCKS, FENCE, GATE, PIER_X, PLAT

N, LZ = "props/song21/", "props/river/lz/"


def place(M, img, land, water, sp, frames):
    P = []

    def prop(name, x, y, solid=None, **kw):
        P.append(dict(img=name, x=x, y=y, solid=solid, **kw))
    rnd = random.Random(5)
    # ---- hàng cây trên cùng
    for n, x, y in [("tree-round-2", 14, 40), ("tree-big-1", 66, 45), ("tree-round-1", 126, 40), ("tree-wide", 188, 42), ("tree-big-2", 252, 45), ("tree-round-3", 310, 38),
                    ("tree-round-2", 408, 38), ("tree-big-1", 462, 46), ("tree-round-1", 520, 38), ("tree-wide", 640, 38), ("tree-round-3", 704, 46)]:
        prop(LZ + n, x, y, (16, 6))
    # ---- bãi phế liệu
    for n, x, y, s in [("shack", 590, 92, (72, 18)), ("wreck-stack", 484, 126, (56, 14)), ("wreck-1", 664, 176, (56, 12)), ("wreck-3", 556, 214, (56, 12)),
                       ("pile-1", 676, 124, (50, 10)), ("pile-2", 572, 152, (50, 10)), ("scrap-pile", 470, 184, (64, 10)), ("pipes", 628, 220, (44, 10)),
                       ("barrels", 526, 84, (26, 8)), ("tire", 604, 186, (12, 6)), ("small-pile-1", 440, 112, (22, 6)), ("dumpster", 660, 84, (26, 8)),
                       ("small-pile-2", 498, 212, (22, 6)), ("barrel", 520, 160, (12, 6)), ("tree-round-2", 706, 226, (12, 6)), ("bush-1", 420, 82, (14, 6))]:
        prop(LZ + n, x, y, s)
    # ---- vườn
    prop(N + "xe-go", 262, 200, (24, 8)); prop(N + "binh-tuoi", 152, 150, None)
    prop(LZ + "bush-3", 304, 120, (12, 6)); prop(LZ + "berry-1", 20, 150, (12, 6)); prop(LZ + "bush-2", 306, 206, (12, 6)); prop(LZ + "bush-1", 14, 96, (12, 6))
    # ---- bốn cây xoài
    trees = [(54, 318), (138, 344), (222, 316), (26, 412)]
    for x, y in trees:
        prop("props/river/tree-mango", x, y, (12, 6))
    # ---- nhà Chú Tư Râu
    prop(N + "nha", 566, 378, None)
    solids = [[466, 338, 196, 34]]
    prop(N + "lu2", 474, 386, (10, 5)); prop(N + "lu1", 485, 389, (7, 4)); prop(N + "lu3", 464, 391, (8, 4))
    prop(N + "cui-de", 646, 388, (18, 6)); prop(N + "thung", 520, 390, (20, 8))
    prop(N + "quan-ao", 654, 416, (56, 4), f=frames["quan-ao"], fps=4)
    D = "props/m5-palm-3"
    for x, y in ((440, 372), (708, 392), (394, 440), (482, 444), (704, 300), (232, 432)):
        prop(D, x, y, (10, 5))
    prop(LZ + "bush-big-1", 420, 262, (30, 8)); prop(LZ + "tree-round-3", 372, 300, (12, 6)); prop(LZ + "bush-1", 398, 348, (12, 6)); prop(LZ + "bush-3", 640, 262, (12, 6))
    prop(LZ + "berry-2", 350, 236, (12, 6)); prop(LZ + "rock-1", 344, 330, (12, 6)); prop(LZ + "rock-3", 92, 262, (12, 6)); prop(LZ + "bush-big-2", 34, 262, (30, 8)); prop(LZ + "stump", 178, 286, (12, 6))
    # ---- mỏm đất: bếp lửa, ghế gỗ
    prop(N + "ghe-go", 426, 442, (34, 5)); prop(N + "cui", 426, 468, (14, 6), night=1); prop(LZ + "stump", 396, 466, (12, 6)); prop(LZ + "stump", 456, 466, (12, 6)); prop(N + "cui-de", 398, 446, (16, 6))
    prop(N + "bang", 396, 66, (20, 6))
    # ---- cầu
    prop(N + "ghe", 337, 496, None, f=frames["ghe"], fps=5, flat=1)
    prop(N + "xo-ca", 306, 540, (8, 4)); prop(N + "thung", 250, 438, (26, 8)); prop(N + "den", 330, 524, None); prop(N + "den", 247, 524, None)
    # ---- hoa dại thành cụm
    for cx, cy, n, r in [(92, 352, 7, 26), (190, 374, 6, 22), (356, 272, 5, 16), (404, 322, 6, 20), (330, 392, 4, 12), (676, 268, 6, 18), (24, 206, 5, 14), (456, 236, 6, 18), (600, 424, 5, 14), (250, 262, 4, 14)]:
        c = rnd.choice(["red", "white", "yellow", "pink", "lightblue"])
        for _ in range(n):
            x, y = cx + rnd.gauss(0, r * .5), cy + rnd.gauss(0, r * .35)
            prop(N + "hoa-" + (c if rnd.random() < .75 else "white"), round(x), round(y), None)
    # ---- lau sậy
    isw = lambda x, y: 0 <= x < M.W and 0 <= y < M.H and water[int(y) // 16][int(x) // 16]
    shore_y = lambda x: next((y for y in range(380, 560) if tuple(land.getpixel((int(min(M.W - 1, max(0, x))), y)))[2] > tuple(land.getpixel((int(min(M.W - 1, max(0, x))), y)))[0] + 30), 560)
    far_y = lambda x: next((y for y in range(660, 560, -1) if tuple(land.getpixel((int(min(M.W - 1, max(0, x))), y)))[2] > tuple(land.getpixel((int(min(M.W - 1, max(0, x))), y)))[0] + 30), 640)
    kinds = [("lau-to", 5), ("lau-nho", 4), ("say2", 1), ("say3", 2), ("say5", 1), ("say6", 1), ("bac1", 1), ("bac2", 1), ("co1", 1)]
    bag = [k for k, w in kinds for _ in range(w)]

    def reed(x, y, only=None):
        n = only or rnd.choice(bag)
        prop(N + n, round(x), round(y), None, sway=1)
    # đoạn bờ có lau: (x đầu, x cuối, bước, độ dày ngoài nước)
    for a, b, step, inw in [(2, 62, 13, .8), (66, 128, 20, .5), (376, 392, 15, 0), (488, 508, 13, .8), (596, 632, 13, .8), (632, 718, 15, .8)]:
        x = a
        while x < b:
            sy = shore_y(x)
            reed(x + rnd.uniform(-3, 3), sy - rnd.uniform(6, 12))
            if rnd.random() < inw:
                reed(x + rnd.uniform(-6, 6), sy + rnd.uniform(16, 26), rnd.choice(["lau-to", "lau-nho", "say3", "bac1", "bac2", "co1", "say2"]))
            x += step * rnd.uniform(.8, 1.25)
    for x in range(554, 640, 15):          # cù lao
        reed(x + rnd.uniform(-4, 4), 556 + rnd.uniform(-10, 8), rnd.choice(["lau-to", "lau-nho", "lau-to"]))
    prop(LZ + "bush-1", 604, 562, None)
    # ---- bờ bên kia
    x = 6
    while x < M.W:
        fy = far_y(x)
        palm = rnd.random() < .3 and not 206 < x < 372           # chừa khoảng trước cầu, khỏi che người ngồi câu
        prop(*( (D, round(x), fy + 30) if palm else (LZ + rnd.choice(["tree-round-1", "tree-round-2", "bush-big-1", "tree-wide", "tree-round-1"]), round(x), fy + 34)))
        if rnd.random() < .75:
            reed(x + rnd.uniform(14, 26), fy + rnd.uniform(6, 12), rnd.choice(["lau-to", "lau-nho", "lau-to"]))
        x += rnd.uniform(38, 56)
    # ---- đầm sen trong vịnh, bèo, đá
    for n, x, y in [("sen", 536, 470), ("sen", 578, 484), ("la3", 560, 456), ("la2", 520, 492), ("la4", 602, 466), ("la1", 556, 502), ("beohoa3", 610, 488), ("beo1", 506, 474), ("beohoa2", 592, 452),
                    ("la1", 40, 470), ("la4", 96, 446), ("beo2", 78, 452), ("beohoa1", 118, 462), ("la2", 20, 500), ("beo3", 676, 480), ("la3", 700, 496), ("da1", 186, 494), ("da3", 366, 520), ("da2", 484, 508), ("beo1", 396, 516), ("da5" if "da5" in sp else "da3", 652, 500)]:
        prop(N + n, x, y, None, flat=1)
    prop(N + "go-troi", 180, 588, None, f=frames["go-troi"], fps=4, flat=1)

    for p in P:
        p.setdefault("flat", 0)
    P.sort(key=lambda p: (0 if p["flat"] else 1, p["y"]))

    # ---- mặt nạ đi lại (1 px = 2 px art)
    a = np.asarray(land.convert("RGB")).astype(int)
    blue = (a[..., 2] > a[..., 0] + 30) & (a[..., 2] >= a[..., 1]) & (a[..., 2] > 110)
    pad = blue.copy()
    for j in range(-4, 5):
        for i in range(-3, 4):
            pad |= np.roll(np.roll(blue, j, 0), i, 1)
    walk = ~pad
    walk[430:PLAT[1] + 10, PIER_X[0] + 5:PIER_X[1] - 4] = True
    walk[PLAT[1] + 6:PLAT[3] - 2, PLAT[0] + 7:PLAT[2] - 6] = True
    walk[600:, :] = False                      # bờ bên kia
    for x, y in ISLE:
        walk[y * 16 - 8:y * 16 + 24, x * 16 - 8:x * 16 + 24] = False
    fx0, fy0, fx1, fy1 = [v * 16 for v in FENCE]
    g0, g1 = GATE[0] * 16, GATE[1] * 16
    solids += [[fx0, fy0 + 4, fx1 - fx0, 12], [fx0, fy0, 8, fy1 - fy0], [fx1 - 8, fy0, 8, fy1 - fy0], [fx0, fy1 - 10, g0 - fx0, 10], [g1, fy1 - 10, fx1 - g1, 10]]
    for p in P:
        if p["solid"]:
            w, h = p["solid"]; solids.append([p["x"] - w // 2, p["y"] - h, w, h])
    for x, y, w, h in solids:
        walk[max(0, y):y + h, max(0, x):x + w] = False
    small = np.asarray(Image.fromarray((walk * 255).astype(np.uint8)).resize((M.W // 2, M.H // 2), Image.NEAREST)) > 127
    # chỉ giữ chỗ đi tới được từ lối vào (tô loang), bỏ mấy hốc kẹt sau cây
    seen = np.zeros_like(small); st = [(181, 35)]
    while st:
        i, j = st.pop()
        if 0 <= i < small.shape[1] and 0 <= j < small.shape[0] and small[j, i] and not seen[j, i]:
            seen[j, i] = True; st += [(i + 1, j), (i - 1, j), (i, j + 1), (i, j - 1)]
    print("bỏ hốc kẹt:", int(small.sum() - seen.sum()), "điểm")
    m = Image.fromarray((seen * 255).astype(np.uint8))
    m.save(M.OUT / "song21-walk.png")

    S = lambda v: round(v * 2)
    beds = [[S(x * 16), S(y * 16), S(64), S(48)] for x, y in BLOCKS]
    traps = [(150, 470), (174, 474), (198, 470), (222, 474), (126, 474)]
    lay = {
        "size": [M.W * 2, M.H * 2], "mask": 4, "scale": 2, "one": 1,
        "exit": [S(362), S(4)], "spawn": [S(362), S(70)], "dock": [S(258), S(548)], "bobber": [S(218), S(560)],
        "garden": [S(fx0), S(fy0), S(fx1 - fx0), S(fy1 - fy0)], "junk": [S(566), S(133), S(134), S(80)],
        "plots": beds, "cell": 32, "trees": [[S(x), S(y)] for x, y in trees], "traps": [[S(x), S(y), 1] for x, y in traps],
        "solids": [], "edge": M.EDGE, "seat": [S(426), S(440)], "fire": [S(426), S(466)], "tu": [S(322), S(548)], "door": [S(590), S(384)], "sign": [S(396), S(66)],
        "props": [{k: (S(v) if k in ("x", "y") else v) for k, v in p.items() if k != "solid" and not (k == "flat" and not v)} for p in P],
    }
    (M.OUT / "song21.json").write_text(json.dumps(lay, ensure_ascii=False), encoding="utf-8")

    # ---- xem thử
    v = img.copy()
    crops = ["rau-muong", "cai", "ca-chua", "kho-qua"]
    for b, (bx, by) in enumerate(BLOCKS):
        for j in range(3):
            for i in range(4):
                im = Image.open(M.OUT / f"song21/crop-{crops[b]}-2.png").convert("RGBA")
                v.alpha_composite(im, (bx * 16 + i * 16 + 8 - im.width // 2, by * 16 + j * 16 + 14 - im.height))
    for x, y in traps:
        im = Image.open(M.OUT / "river/stakes.png").convert("RGBA"); v.alpha_composite(im, (x - im.width // 2, y + 3 - im.height))
    for p in P:
        im = Image.open(M.ROOT / "art/final" / (p["img"] + ".png")).convert("RGBA")
        if p.get("f"):
            im = im.crop((0, 0, im.width // p["f"], im.height))
        x0, y0 = p["x"] - im.width // 2, p["y"] - im.height
        cx, cy = max(0, -x0), max(0, -y0)
        im = im.crop((cx, cy, min(im.width, M.W - x0), min(im.height, M.H - y0)))
        if im.width > 0 and im.height > 0:
            v.alpha_composite(im, (x0 + cx, y0 + cy))
    v.convert("RGB").save(M.WORK / "xem.png")
    k = np.asarray(v.convert("RGB")).copy(); wm = np.asarray(m.resize((M.W, M.H), Image.NEAREST)) < 128
    k[wm] = (k[wm] * .5 + np.array([128, 0, 0])).astype(np.uint8)
    Image.fromarray(k).save(M.WORK / "xem-di.png")
    print("đồ vật", len(P), "đi được", round(walk.mean(), 3))

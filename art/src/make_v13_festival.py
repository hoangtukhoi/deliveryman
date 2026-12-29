# -*- coding: utf-8 -*-
"""Hình cho bản 1.3 "Lễ hội". Lấy từ bộ LimeZu đang dùng (Modern Interiors/Exteriors, đã mua, có ghi credit); thứ bộ không có
(đèn ông sao, đầu lân, câu đối, quất, mai, đào, pháo hoa, vé, bánh...) vẽ bằng code, cùng cỡ điểm 1x.
Ra:  art/final/fest/*.png              trang trí phố, sạp, gian hội chợ, đầu lân
     art/final/props/room2-<id>.png    đồ trưng phòng trọ
     art/final/icons/items-32.*        nối thêm icon (sau make_v12_limezu.py)
     anim/ped-{batu,bena,lan,chunam,chimai,santa,masheet,drum}-*   người trong cảnh lễ
     vehicles/moto/santa.png           ông già Noel chạy xe ship
Chạy:  python -X utf8 art/src/make_v13_festival.py
"""
import contextlib
import io
import json
import math
import random
import re
import sys
from pathlib import Path

from PIL import Image, ImageDraw

sys.path.insert(0, str(Path(__file__).parent))
with contextlib.redirect_stdout(io.StringIO()):
    import make_npcs_limezu as N

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "art/final"
FEST = OUT / "fest"
FEST.mkdir(exist_ok=True)
SING = Path("F:/moderninteriors-win/1_Interiors/16x16/Theme_Sorter_Singles")
GARD = Path("F:/modernexteriors-win/Modern_Exteriors_16x16/ME_Theme_Sorter_16x16/17_Garden_Singles_16x16")
H = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4)) + (255,)
K = H("3a3a50")          # viền của LimeZu
INK = H("1f1a24")
random.seed(13)


def single(theme, n):
    d = next(p for p in SING.iterdir() if p.name.startswith(f"{theme}_"))
    f = next(p for p in d.glob("*.png") if re.search(rf"(?<!\d){n}\.png$", p.name))
    im = Image.open(f).convert("RGBA")
    return im.crop(im.getbbox())


def vase(name):
    im = Image.open(next(GARD.glob(f"*{name}.png"))).convert("RGBA")
    return im.crop(im.getbbox())


def pix(rows, pal):
    w = max(map(len, rows))
    im = Image.new("RGBA", (w, len(rows)))
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if ch != "." and ch != " ":
                im.putpixel((x, y), pal[ch])
    return im


def mirror(rows):
    return [r + r[-2::-1] for r in rows]


def outline(im, col=K):
    """viền 1 điểm quanh hình"""
    o = Image.new("RGBA", (im.width + 2, im.height + 2))
    a = im.getchannel("A").load()
    for y in range(im.height):
        for x in range(im.width):
            if a[x, y] > 100:
                for dx, dy in ((0, 1), (2, 1), (1, 0), (1, 2)):
                    o.putpixel((x + dx, y + dy), col)
    o.alpha_composite(im, (1, 1))
    return o


def recolor(im, fn):
    im = im.copy()
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a:
                c = fn(x, y, r, g, b)
                if c:
                    px[x, y] = tuple(int(max(0, min(255, v))) for v in c) + (a,)
    return im


def put(base, im, cx, bottom):
    base.alpha_composite(im, (max(0, cx - im.width // 2), max(0, bottom - im.height)))


def canvas(w, h):
    im = Image.new("RGBA", (w, h))
    return im, ImageDraw.Draw(im)


RED, RED_D, RED_L = H("d23a3a"), H("962638"), H("f0705a")
GOLD, GOLD_D, GOLD_L = H("f6c94a"), H("c98a2e"), H("ffec9a")
GRN, GRN_D, GRN_L = H("4a9a44"), H("2c6a48"), H("8dc65c")
WHT, PNK, BRN, BRN_D = H("f6f2ec"), H("ee86a8"), H("84503a"), H("5a3434")


# ---------- đèn lồng ----------
def lantern(c, cd, cl):
    rows = ["....y....", "....y....", "...yyy...", "..ccccc..", ".clcccdc.", "clccccddc", "clcccccdc", "cccccccdc", "cdccccddc", ".cdcccdc.", "..ccccc..", "...yyy...", "....o....", "...o.o...", "....o...."]
    return outline(pix(rows, {"c": c, "d": cd, "l": cl, "y": GOLD, "o": GOLD_D}))


def star(r=9, c=RED, cd=RED_D, cl=RED_L, ring=True):
    s = r * 2 + 3
    im, d = canvas(s, s + (5 if ring else 0))
    m = s // 2
    pts = [(m + (r if i % 2 == 0 else r * .42) * math.sin(i * math.pi / 5), m - (r if i % 2 == 0 else r * .42) * math.cos(i * math.pi / 5)) for i in range(10)]
    d.polygon(pts, fill=c)
    for i in range(0, 10, 2):       # mỗi cánh nửa sáng nửa tối
        d.polygon([(m, m), pts[i], pts[(i + 1) % 10]], fill=cd)
    for i in range(5):
        x, y = pts[i * 2]
        d.line((m, m, x, y), fill=cl)
    d.ellipse((m - 1, m - 1, m + 1, m + 1), fill=GOLD_L)
    if ring:
        d.ellipse((1, 1, s - 2, s - 2), outline=GOLD)
        for k in (-2, 0, 2):
            d.line((m + k, s - 1, m + k, s + 2 + (k == 0)), fill=GOLD_D)
    return outline(im)


def carp():
    rows = ["......rrrr......", "....rrllrrr.....", "w..rlrrrrrrrr...", "rw.rrorrorrwwr..", "rrrrrrrrrrwkwrr.", ".rrorrorrrwwwryy", "rrrrrrrrrrrrrrr.", "rw.rrorrorrrrr..", "w..drrrrrrrr....", "....ddrrdd......", "......ww........"]
    return outline(pix(rows, {"r": H("f08a32"), "l": H("ffd08a"), "o": RED, "d": H("b8542c"), "w": WHT, "k": INK, "y": GOLD}))


def couplet(glyphs):
    im, d = canvas(8, 30)
    d.rectangle((0, 0, 7, 29), fill=K)
    d.rectangle((1, 1, 6, 28), fill=RED)
    d.line((1, 1, 6, 1), fill=GOLD); d.line((1, 28, 6, 28), fill=GOLD)
    for i, g in enumerate(glyphs):     # nét chữ thư pháp nhỏ, gợi hình thôi
        y = 4 + i * 6
        for x0, y0, x1, y1 in g:
            d.line((2 + x0, y + y0, 2 + x1, y + y1), fill=GOLD_L)
    return im


G1 = [(0, 0, 3, 0), (1, 0, 1, 3), (0, 2, 3, 2)]
G2 = [(0, 1, 3, 1), (2, 0, 2, 4), (0, 4, 1, 3)]
G3 = [(0, 0, 0, 3), (3, 0, 3, 3), (0, 1, 3, 1), (1, 4, 2, 4)]
G4 = [(1, 0, 2, 0), (0, 2, 3, 2), (1, 2, 0, 4), (2, 2, 3, 4)]


def pot(w=14, h=9, c=H("b5563c"), cd=H("7a3434"), cl=H("e08a5c")):
    im, d = canvas(w, h)
    d.rectangle((0, 0, w - 1, 2), fill=K); d.rectangle((1, 1, w - 2, 1), fill=cl)
    d.polygon([(1, 2), (w - 2, 2), (w - 4, h - 1), (3, h - 1)], fill=c, outline=K)
    d.line((w - 5, 4, w - 6, h - 2), fill=cd)
    return im


def blossom_tree(w, h, c, cl, cd, leaf, seed, pw=14):
    """mai / đào: thân gầy chia nhánh, hoa từng chùm nhỏ"""
    rnd = random.Random(seed)
    im, d = canvas(w, h)
    base = h - 8
    tips = []

    def branch(x, y, a, ln, t):
        x1, y1 = x + math.cos(a) * ln, y - math.sin(a) * ln
        d.line((x, y, x1, y1), fill=BRN_D, width=2 if t > 1 else 1)
        if t > 1:
            d.line((x, y, x1, y1), fill=BRN)
        tips.append(((x + x1) / 2, (y + y1) / 2)); tips.append((x1, y1))
        if t > 0:
            for s in (-1, 1):
                branch(x1, y1, a + s * rnd.uniform(.35, .75), ln * rnd.uniform(.62, .8), t - 1)
    branch(w / 2, base, math.pi / 2 + .12, h * .27, 3)
    for x, y in tips[2:]:
        for _ in range(3):
            fx, fy = int(x + rnd.uniform(-3, 3)), int(y + rnd.uniform(-3, 3))
            if rnd.random() < .22:
                d.point((fx, fy), fill=leaf); d.point((fx + 1, fy), fill=leaf); continue
            if not (2 <= fx < w - 2 and 2 <= fy < h - 12):
                continue
            for dx, dy in ((0, -1), (-1, 0), (1, 0), (0, 1)):
                im.putpixel((fx + dx, fy + dy), c if dy < 1 and dx < 1 else cd)
            im.putpixel((fx, fy), cl)
    im = outline(im)
    o = Image.new("RGBA", (im.width, im.height + 2))
    o.alpha_composite(im)
    p = pot(pw)
    o.alpha_composite(p, ((o.width - pw) // 2, o.height - p.height))
    return o


def kumquat():
    rnd = random.Random(5)
    im, d = canvas(22, 36)
    for y in range(0, 26):
        hw = int(2 + 7.5 * math.sin(min(1, (y + 3) / 22) * math.pi * .62))
        for x in range(11 - hw, 11 + hw + 1):
            n = rnd.random()
            im.putpixel((x, y + 1), GRN_L if n < .16 and x < 12 else GRN_D if n > .74 or x > 11 + hw - 2 else GRN)
    for _ in range(26):
        y = rnd.randint(4, 24); x = rnd.randint(4, 18)
        if im.getpixel((x, y))[3] and im.getpixel((min(21, x + 1), y + 1))[3]:
            d.rectangle((x, y, x + 1, y + 1), fill=H("f08a2c")); d.point((x, y), fill=GOLD_L)
    im = outline(im)
    p = pot(15, 10, RED, RED_D, RED_L)
    o = Image.new("RGBA", (24, 38)); o.alpha_composite(im, (0, 0)); o.alpha_composite(p, (5, 27))
    return o


def string_line(w, sag, items, gap):
    """dây treo võng: items = danh sách hình nhỏ treo lần lượt"""
    h = sag + 3 + max(i.height for i in items)
    im, d = canvas(w, h)
    f = lambda x: int(1 + sag * (1 - ((x - w / 2) / (w / 2)) ** 2))
    for x in range(w):
        d.point((x, f(x)), fill=K)
    for k, x in enumerate(range(gap // 2, w, gap)):
        i = items[k % len(items)]
        im.alpha_composite(i, (x - i.width // 2, f(x)))
    return im


def bulb(c, cl):
    return pix([".k.", "kck", "clc", "ccc", ".c."], {"k": K, "c": c, "l": cl})


def flag(c, cd):
    return pix(["ccccc", "ccccd", ".ccd.", ".ccd.", "..c.."], {"c": c, "d": cd})


# ---------- sạp ----------
HEART = single(16, 474)


def stall(main, dark, lite, w=46, sign=None, items=()):
    """kéo rộng quầy 16_474, đổi màu mái, thay hình trái tim bằng biển riêng; items: (ảnh, x giữa, y đáy)"""
    b = HEART
    cut = 4
    im = Image.new("RGBA", (w, b.height))
    im.alpha_composite(b.crop((0, 0, cut, b.height)), (0, 0))
    for x in range(cut, w - cut):
        k = 8 + (x - cut) % 3 if 9 < x < w - 10 else x if x <= 9 else b.width - (w - x)   # giữ cột hai bên, lặp phần giữa
        im.alpha_composite(b.crop((k, 0, k + 1, b.height)), (x, 0))
    im.alpha_composite(b.crop((b.width - cut, 0, b.width, b.height)), (w - cut, 0))

    def f(x, y, r, g, bl):
        if r > 150 and g < 110 and bl < 110:
            return main[:3] if r > 200 else dark[:3]
        if r > 220 and 110 <= g < 190 and bl < 190 and y > 20:
            return lite[:3]
    im = recolor(im, f)
    o = Image.new("RGBA", (w, b.height + 8))
    o.alpha_composite(im, (0, 8))
    d = ImageDraw.Draw(o)
    for x in range(1, w - 1):                     # diềm mái sọc
        if (x // 4) % 2:
            for y in range(9, 17):
                if o.getpixel((x, y))[:3] == main[:3]:
                    d.point((x, y), fill=lite)
    for i, x, y in items:
        put(o, i, x, y)
    if sign:
        put(o, sign, w // 2, 12 + sign.height // 2)
    return o


def can(c=H("c8ccd8"), cd=H("8c92a8")):
    return pix(["kkkkk", "klcck", "krrrk", "kcccd", "kcccd", "kkkkk"], {"k": K, "c": c, "d": cd, "l": WHT, "r": RED})


def balloon(c, cd, cl):
    return pix([".kkkk.", "kcccck", "klccdk", "klccdk", "kcccdk", ".kcdk.", "..kk..", "...k.."], {"k": K, "c": c, "d": cd, "l": cl})


def goldfish(c=H("f08a32"), cl=H("ffd08a")):
    return pix(["c..ccc..", "cccclckc", "ccccccc.", "c..cc..."], {"c": c, "l": cl, "k": INK})


def teddy(s=24):
    """gấu bông to, vẽ tay: đầu, thân, bụng sáng, nơ đỏ"""
    im, d = canvas(28, 34)
    A, B, C, L = H("c08a5c"), H("97643f"), H("e3bd8c"), H("d6a273")
    E = lambda box, f: d.ellipse(box, fill=f)
    E((3, 1, 10, 8), B); E((17, 1, 24, 8), B); E((5, 3, 8, 6), C); E((19, 3, 22, 6), C)
    E((1, 24, 10, 33), B); E((17, 24, 26, 33), B); E((3, 26, 8, 31), C); E((19, 26, 24, 31), C)
    E((5, 15, 22, 32), A); E((9, 19, 18, 30), C)
    E((1, 16, 8, 24), B); E((19, 16, 26, 24), B)
    E((4, 3, 23, 19), A); E((5, 4, 14, 10), L)
    E((9, 10, 18, 18), C)
    d.rectangle((8, 9, 9, 11), fill=INK); d.rectangle((18, 9, 19, 11), fill=INK)
    d.rectangle((12, 11, 15, 12), fill=INK); d.line((13, 13, 13, 15), fill=B)
    d.polygon([(9, 18), (13, 20), (9, 23)], fill=RED); d.polygon([(18, 18), (14, 20), (18, 23)], fill=RED); d.rectangle((12, 19, 15, 21), fill=RED_D)
    return outline(im)


# ---------- đầu lân ----------
LION = mirror([
    ".............k",
    "............ky",
    "............ky",
    ".....kkkkkkkyy",
    "...kkwwwwkrrrr",
    "..kwwyyyywkrrr",
    ".kwwyrrrryykgg",
    ".kwyrwwwwryrgw",
    "kwwrwwkkwwrrgg",
    "kwwrwkkkkwrrrr",
    "kwwrwwkkwwrroo",
    "kwwyrwwwwryroo",
    ".kwwyyyyyyrokk",
    ".kwwwrrrrrrooo",
    "..kwwwkkkkkkkk",
    "..kwwkwwkwwkww",
    "..kwwkdddddppp",
    "...kwkdddddppp",
    "...kwwkwwkwwkw",
    "...kwwyyyyyyyy",
    "....kwwrrrrrrr",
    ".....kwwwwwwww",
    "......kkwwkwww",
    "........kk.kww",
    "............kk",
])
LION_PAL = {"k": INK, "y": GOLD, "r": RED, "w": WHT, "g": GRN_L, "o": H("f08a32"), "d": H("6e1f2c"), "p": PNK}


def lion(frame, yel=False):
    """lân nhìn nghiêng: thân vải bên trái, đầu ngoảnh ra trước bên phải; 4 khung"""
    main, dark, lite = (GOLD, GOLD_D, GOLD_L) if yel else (RED, RED_D, RED_L)
    pal = dict(LION_PAL)
    if yel:
        pal.update(r=H("f0a52c"), y=RED)
    head = pix(LION, pal)
    if frame in (1, 3):                       # há miệng: kéo hàm xuống 2 điểm
        up, lo = head.crop((0, 0, head.width, 17)), head.crop((0, 17, head.width, head.height))
        h2 = Image.new("RGBA", (head.width, head.height + 2)); h2.alpha_composite(up)
        for i in range(2):
            h2.alpha_composite(head.crop((0, 16, head.width, 17)), (0, 17 + i))
        h2.alpha_composite(lo, (0, 19)); head = h2
    im, d = canvas(64, 44)
    up = [0, -3, 0, -1][frame]
    L = 40
    for leg, (x, ph) in enumerate(((7, 0), (15, 2), (33, 1), (41, 3))):    # chân hai người múa
        s = [(0, 0), (2, 0), (0, 0), (-2, 0)][(frame + ph) % 4][0]
        lift = 1 if (frame + ph) % 4 == 1 else 0
        d.rectangle((x + s, 28, x + s + 4, 38 - lift), fill=GOLD if not yel else RED, outline=INK)
        d.rectangle((x + s - 1, 38 - lift, x + s + 5, 41 - lift), fill=RED_D if not yel else GOLD_D, outline=INK)
    for x in range(2, L + 6):
        top = 13 + int(round(2.2 * math.sin(x / 5.5 + frame * 1.57))) + (up if x > 26 else 0)
        bot = 29 + int(round(1.4 * math.sin(x / 4 + frame * 1.57)))
        if x < 5:
            top += (5 - x) * 2
        d.line((x, top, x, bot), fill=main)
        d.line((x, top, x, top + 1), fill=WHT)                       # lông trắng sống lưng
        d.point((x, top - 1), fill=INK if x % 5 else WHT)
        d.line((x, top + 2, x, top + 3), fill=lite)
        d.line((x, bot - 3, x, bot - 2), fill=dark)
        d.line((x, bot - 1, x, bot + (x % 3 != 0)), fill=WHT)         # tua trắng
        d.point((x, bot + 1 + (x % 3 != 0)), fill=INK)
        if x % 7 == 3:
            d.rectangle((x, top + 6, x + 1, top + 8), fill=GOLD if not yel else RED)
    d.line((1, 24, 1, 27), fill=INK)
    d.polygon([(0, 16), (4, 20), (3, 24), (0, 22)], fill=WHT, outline=INK)
    im.alpha_composite(head, (64 - head.width, 4 + up + (3 if frame == 1 else 0)))
    return im


def drum():
    rows = ["...kkkkkkkkkk...", "..kwwwwwwwwwwk..", ".kwwssssssssssk.", ".krkkkkkkkkkkrk.", "krryrrryrrryrrdk", "kryyyryyyryyyrdk", "krryrrryrrryrrdk", "krrrrrrrrrrrrddk", "krrrrrrrrrrrrddk", ".kyyyyyyyyyyyok.", "..krrrrrrrrrdk..", ".kbkkkkkkkkkkbk.", ".kbk........kbk.", "kbk..........kbk", "kk............kk"]
    return pix(rows, {"k": INK, "w": H("f3e6c4"), "s": H("d8c294"), "r": RED, "d": RED_D, "y": GOLD, "o": GOLD_D, "b": BRN})


# ---------- lưu trang trí ----------
F = {}
F["lantern-red"] = lantern(RED, RED_D, RED_L)
F["lantern-yellow"] = lantern(H("f6a93a"), H("c9742e"), H("ffe08a"))
F["star-red"] = star()
F["star-yellow"] = star(9, GOLD, GOLD_D, GOLD_L)
F["star-green"] = star(8, H("5cb86a"), H("2f7a56"), H("a8e08a"))
F["carp"] = carp()
F["tt-string"] = string_line(72, 4, [F["lantern-red"], F["star-yellow"], F["lantern-yellow"]], 24)
F["hw-pumpkin"] = single(11, 8); F["hw-pumpkins"] = single(11, 11); F["hw-pumpkins2"] = single(11, 10)
F["hw-ghost"] = single(11, 74); F["hw-web"] = single(11, 24); F["hw-garland"] = single(11, 58)
g1 = single(11, 1); g2 = single(11, 2); g3 = single(11, 3)
hs = Image.new("RGBA", (72, 14))
for i, g in enumerate((g3, g1, g2, g3)):
    hs.alpha_composite(g, (i * 18 + (18 - g.width) // 2, 0))
F["hw-string"] = hs
F["xm-tree"] = single(15, 7); F["xm-tree2"] = single(15, 17); F["xm-gifts"] = single(15, 21); F["xm-gifts2"] = single(15, 22)
F["xm-wreath"] = single(15, 60); F["xm-sack"] = single(15, 90); F["xm-nut"] = single(15, 69)
F["xm-string"] = string_line(72, 5, [bulb(RED, RED_L), bulb(GOLD, GOLD_L), bulb(H("4a9ad8"), H("a8e0ff")), bulb(GRN, GRN_L)], 8)
F["tet-mai"] = blossom_tree(30, 42, H("ffd84a"), H("fff2a8"), H("e8aa30"), GRN_L, 3)
F["tet-dao"] = blossom_tree(30, 42, H("f29ac0"), GOLD_L, H("cc5a88"), GRN_L, 11)
F["tet-quat"] = kumquat()
F["tet-doi-l"], F["tet-doi-r"] = couplet([G1, G2, G3, G4]), couplet([G3, G1, G4, G2])
F["tet-string"] = string_line(72, 4, [flag(RED, RED_D), flag(GOLD, GOLD_D), F["lantern-red"], flag(GOLD, GOLD_D), flag(RED, RED_D)], 14)
F["tet-mai-vase"] = vase("Big_Yellow_Flower_Vase"); F["tet-dao-vase"] = vase("Big_Pink_Flower_Vase")
# sạp lễ và hội chợ
mooncake = pix([".kkkkk.", "kcccccd", "kclclcd", "kcccccd", ".kkkkk."], {"k": BRN_D, "c": H("d8944a"), "l": H("f6c97a"), "d": H("a8642e")})
F["stall-tt"] = stall(RED, RED_D, GOLD_L, 46, F["star-yellow"].crop((0, 0, 23, 22)), [(mooncake, 11, 34), (mooncake, 20, 34), (mooncake, 15, 31), (F["lantern-red"].crop((0, 0, 11, 14)), 35, 35)])
F["stall-hw"] = stall(H("e07a2c"), H("a04e28"), H("5a3a78"), 46, single(11, 5), [(single(11, 71), 14, 35), (single(11, 67), 33, 35)])
F["stall-xm"] = stall(H("2f8a5a"), H("1f5a4a"), WHT, 46, F["xm-wreath"], [(single(15, 25), 11, 35), (single(15, 24), 21, 35), (single(15, 122), 34, 35)])
F["stall-tet"] = stall(RED, RED_D, GOLD, 46, None, [(single(15, 25), 10, 35), (pix(["kkkkkkk", "kgyggyd", "kyyyyyy", "kgyggyd", "kgyggyd", "kkkkkkk"], {"k": GRN_D, "g": GRN, "y": GOLD_L, "d": GRN_D}), 22, 35), (F["tet-quat"].crop((5, 12, 19, 38)).crop((0, 0, 14, 26)).crop((0,6,14,26)), 35, 35)])
F["fair-can"] = stall(H("3f78c8"), H("2a4f8a"), WHT, 46, can(), [(can(), 15, 35), (can(), 21, 35), (can(), 27, 35), (can(), 18, 30), (can(), 24, 30), (can(), 21, 25)])
bl = [balloon(RED, RED_D, RED_L), balloon(GOLD, GOLD_D, GOLD_L), balloon(H("4a9ad8"), H("2f6a9c"), H("a8e0ff")), balloon(GRN, GRN_D, GRN_L), balloon(PNK, H("b8587c"), WHT)]
F["fair-balloon"] = stall(H("d0558f"), H("7a2a4f"), WHT, 46, bl[1], [(bl[i % 5], 8 + i * 7, 27) for i in range(5)] + [(bl[(i + 2) % 5], 11 + i * 7, 35) for i in range(4)])
tank = Image.new("RGBA", (36, 12)); td = ImageDraw.Draw(tank)
td.rectangle((0, 0, 35, 11), fill=K); td.rectangle((1, 1, 34, 10), fill=H("5ab4dc")); td.line((1, 1, 34, 1), fill=WHT); td.line((1, 10, 34, 10), fill=H("3a86b4"))
for i, (x, y) in enumerate(((3, 3), (13, 5), (23, 3))):
    tank.alpha_composite(goldfish(*((H("f08a32"), H("ffd08a")) if i != 1 else (RED, WHT))), (x, y))
F["fair-fish"] = stall(H("2a9d8f"), H("1b6a64"), WHT, 46, goldfish(), [(tank, 23, 36)])
t1 = single(4, 301); t2 = single(4, 307)
F["fair-prize"] = stall(H("f0b03a"), H("b8742a"), RED, 46, star(5, RED, RED_D, RED_L, False), [(t1, 11, 35), (t2, 23, 35), (single(4, 313), 35, 35)])
F["drum"] = drum()
for i in range(4):
    F[f"lion{i}"] = lion(i); F[f"lion-b{i}"] = lion(i, True)
F["can"], F["fish-red"], F["fish-orange"], F["fish-gold"] = can(), goldfish(RED, WHT), goldfish(), goldfish(GOLD, WHT)
for i, b in enumerate(bl):
    F[f"balloon{i}"] = b
MOI = {"tet-mai", "tet-dao", "tet-quat", "tet-doi-l", "tet-doi-r", "carp", "stall-tet", "stall-tt", "cay-mai", "cau-doi", "den-ca-chep", "d-banh-chung"} | {f"lion{a}{i}" for a in ("", "-b") for i in range(4)}
# bản 2.1.1 vẽ lại mấy món trong MOI (make_lan_v22.py, make_le_v22.py): chạy lại file này thì không ghi đè lên
for k, im in F.items():
    if k not in MOI:
        im.save(FEST / f"{k}.png")

# ---------- đồ trưng phòng ----------
wide = Image.new("RGBA", (62, 34)); wide.alpha_composite(F["tet-doi-l"], (0, 2)); wide.alpha_composite(F["tet-doi-r"], (54, 2))
tankL, tankR = single(16, 382), single(16, 383)
aq = Image.new("RGBA", (tankL.width - 6 + tankR.width, max(tankL.height, tankR.height)))
aq.alpha_composite(tankL.crop((0, 0, 24, tankL.height)), (0, aq.height - tankL.height)); aq.alpha_composite(tankR, (24, aq.height - tankR.height)); aq = aq.crop(aq.getbbox())
wa = [(x, y) for x in range(aq.width) for y in range(aq.height) if aq.getpixel((x, y))[2] > 200 and aq.getpixel((x, y))[0] < 120]
x0, x1, y0, y1 = min(p[0] for p in wa), max(p[0] for p in wa), min(p[1] for p in wa), max(p[1] for p in wa)
ImageDraw.Draw(aq).rectangle((x0, y0 + 2, x1, y1), fill=H("4aa8e8"))
for i, (fx, fy) in enumerate(((2, 4), (13, 7), (22, 3))):
    aq.alpha_composite((F["fish-orange"], F["fish-gold"], F["fish-red"])[i], (x0 + fx, y0 + fy))
ImageDraw.Draw(aq).line((x0, y1, x1, y1), fill=H("d8c294"))
ROOM = {"den-ong-sao": F["star-red"], "den-ca-chep": F["carp"], "dau-bi": F["hw-pumpkins"], "ma-treo": single(11, 74), "cay-thong": F["xm-tree"], "vong-noel": F["xm-wreath"],
        "cay-mai": blossom_tree(38, 52, H("ffd84a"), H("fff2a8"), H("e8aa30"), GRN_L, 8, 17), "cau-doi": wide, "gau-bong": teddy(), "be-ca": aq}
for k, im in ROOM.items():
    if k not in MOI:
        im.save(OUT / f"props/room2-{k}.png"); print(k, im.size)


# ---------- icon ----------
def bag(body, dark, lite, deco=None):
    im, d = canvas(20, 24)
    d.polygon([(3, 5), (16, 5), (18, 9), (19, 22), (0, 22), (1, 9)], fill=body, outline=K)
    d.polygon([(5, 0), (14, 0), (13, 5), (6, 5)], fill=lite, outline=K)
    d.line((5, 6, 14, 6), fill=RED); d.rectangle((15, 10, 17, 21), fill=dark)
    d.line((3, 9, 3, 20), fill=lite)
    if deco:
        put(im, deco, 9, 19)
    return im


def sm(rows, **p):
    return pix(rows, {"k": K, **p})


bean = sm(["..kkk.kkk.", ".kglkkglk.", ".kggkkggk.", "..kkkkkk..", "kglk.kglk.", "kggk.kggk.", ".kk...kk.."], g=GRN, l=GRN_L)
wheat = sm(["..y..", "y.y.y", ".yyy.", "y.y.y", ".yyy.", "..y..", "..y.."], y=GOLD_D)
rice = sm([".w.w.", "w.w.w", ".w.w.", "w.w.w"], w=GOLD_D)


def ticket():
    im, d = canvas(24, 16)
    d.rectangle((0, 0, 23, 15), fill=K); d.rectangle((1, 1, 22, 14), fill=H("f29a4a")); d.rectangle((3, 3, 20, 12), outline=WHT)
    for y in (4, 8, 12):
        d.point((0, y), fill=(0, 0, 0, 0)); d.point((23, y), fill=(0, 0, 0, 0))
    s = star(4, GOLD_L, GOLD, WHT, False); im.alpha_composite(s, (12 - s.width // 2, 8 - s.height // 2))
    return im


def cakebox(top, side):
    im, d = canvas(26, 22)
    d.ellipse((0, 6, 25, 21), fill=BRN_D); d.ellipse((0, 1, 25, 16), fill=K); d.ellipse((1, 2, 24, 15), fill=top); d.ellipse((4, 4, 21, 13), outline=side)
    d.line((12, 5, 12, 12), fill=side); d.line((7, 8, 18, 8), fill=side); d.point((5, 4), fill=GOLD_L); d.line((6, 3, 11, 3), fill=H("ffd89a"))
    d.ellipse((9, 6, 16, 11), outline=side)
    return im


def banhchung():
    im, d = canvas(26, 24)
    d.polygon([(2, 7), (6, 2), (25, 2), (21, 7)], fill=GRN_L, outline=K); d.polygon([(21, 7), (25, 2), (25, 17), (21, 22)], fill=GRN_D, outline=K)
    d.rectangle((2, 7, 21, 22), fill=GRN, outline=K)
    for x in (8, 15):
        d.line((x, 8, x, 21), fill=H("f3dfa6")); d.line((x, 7, x + 4, 3), fill=H("f3dfa6"))
    for y in (12, 17):
        d.line((3, y, 20, y), fill=H("f3dfa6")); d.line((22, y, 24, y - 4), fill=H("d8c294"))
    d.line((4, 9, 6, 9), fill=GRN_L)
    return im


def yulelog():
    im, d = canvas(28, 18)
    d.rounded_rectangle((0, 4, 27, 16), 5, fill=K); d.rounded_rectangle((1, 5, 26, 15), 4, fill=H("7a4630"))
    d.line((8, 7, 24, 7), fill=H("a8684a")); d.line((10, 11, 22, 11), fill=H("5a3028")); d.line((12, 14, 25, 14), fill=H("5a3028"))
    d.ellipse((1, 5, 9, 15), fill=H("f3dfb6"), outline=K); d.arc((3, 7, 7, 13), 0, 300, fill=H("a8684a"))
    d.line((11, 5, 25, 5), fill=WHT); d.point((13, 6), fill=WHT); d.point((19, 6), fill=WHT)
    d.ellipse((15, 1, 18, 4), fill=RED, outline=K); d.polygon([(19, 3), (24, 0), (24, 4)], fill=GRN, outline=K)
    return im


def soup():
    im, d = canvas(28, 20)
    d.pieslice((1, -4, 26, 19), 0, 180, fill=H("4a78b8"), outline=K); d.ellipse((0, 3, 27, 11), fill=WHT, outline=K); d.ellipse((2, 4, 25, 10), fill=H("f0923a"))
    d.arc((8, 5, 18, 9), 20, 260, fill=WHT); d.point((20, 6), fill=GRN); d.point((7, 7), fill=GRN); d.point((21, 7), fill=GRN_L)
    d.line((5, 14, 8, 16), fill=H("8ab0e0"))
    return im


def leafs():
    im, d = canvas(26, 24)
    for i, c in enumerate((GRN_D, GRN, GRN_L)):
        d.ellipse((i * 3, 1 + i * 2, 18 + i * 3, 13 + i * 4), fill=c, outline=K)
    d.line((8, 8, 22, 16), fill=GRN_D)
    for k in range(4):
        d.line((10 + k * 3, 9 + k * 2, 13 + k * 3, 7 + k * 2), fill=GRN_D)
    d.rectangle((8, 17, 18, 19), fill=H("d8c294"), outline=K)
    return im


def choco():
    im, d = canvas(20, 24)
    d.rectangle((1, 0, 18, 23), fill=K); d.rectangle((2, 1, 17, 12), fill=H("7a4630"))
    for x in (2, 7, 12):
        for y in (1, 7):
            d.rectangle((x, y, x + 4, y + 4), fill=H("8f563a")); d.line((x, y, x + 4, y), fill=H("b87a52"))
    d.rectangle((2, 12, 17, 22), fill=RED); d.polygon([(2, 12), (5, 10), (8, 12), (11, 10), (14, 12), (17, 10), (17, 13), (2, 13)], fill=H("d8dce8"))
    d.rectangle((5, 16, 14, 19), fill=GOLD)
    return im


def hornic(c, cd, cl):
    im, d = canvas(26, 18)
    d.ellipse((0, 4, 9, 13), fill=c, outline=K); d.arc((1, 5, 6, 10), 180, 270, fill=cl)
    d.rectangle((9, 7, 16, 10), fill=GOLD, outline=K); d.polygon([(16, 7), (25, 0), (25, 17), (16, 10)], fill=GOLD, outline=K); d.line((18, 7, 23, 3), fill=GOLD_L); d.line((23, 4, 23, 14), fill=GOLD_D)
    return im


def lixi():
    im, d = canvas(16, 24)
    d.rectangle((0, 0, 15, 23), fill=K); d.rectangle((1, 1, 14, 22), fill=RED); d.polygon([(1, 1), (14, 1), (7, 8)], fill=RED_D, outline=K)
    d.ellipse((4, 10, 11, 17), fill=GOLD, outline=GOLD_D); d.rectangle((6, 12, 9, 15), fill=RED); d.line((3, 20, 12, 20), fill=GOLD)
    return im


src = {"ve": ticket(), "li-xi": lixi(), "bot-mi": bag(H("efe6d2"), H("c8b898"), WHT, wheat), "dau-xanh": bag(H("cfe0a8"), H("9ab878"), H("ecf6cc"), bean), "gao-nep": bag(WHT, H("c8ccd8"), WHT, rice),
       "bi-do": single(11, 8), "socola": choco(), "la-dong": leafs(), "keo": single(11, 71),
       "d-banh-trung-thu": cakebox(H("d8944a"), H("9a5a2e")), "d-sup-bi-do": soup(), "d-banh-khuc-cay": yulelog(), "d-banh-chung": banhchung(),
       "coi-vit": hornic(GOLD, GOLD_D, GOLD_L), "coi-ga": hornic(RED, RED_D, RED_L), "coi-tau": hornic(H("4a78b8"), H("2f4f8a"), H("8ab0e0")),
       **ROOM}
src["cau-doi"] = Image.new("RGBA", (24, 32)); src["cau-doi"].alpha_composite(F["tet-doi-l"], (2, 1)); src["cau-doi"].alpha_composite(F["tet-doi-r"], (14, 1))
P = OUT / "icons/items-32.png"
meta = json.loads((OUT / "icons/items-32.json").read_text(encoding="utf8"))
sheet = Image.open(P).convert("RGBA")
old = {k: v for k, v in meta["icons"].items() if k not in src}
cols = sheet.width // 32
first = max(v[1] // 32 * cols + v[0] // 32 for v in old.values()) + 1
rows = (first + len(src) + cols - 1) // cols
new = Image.new("RGBA", (sheet.width, rows * 32))
new.alpha_composite(sheet.crop((0, 0, sheet.width, min(sheet.height, rows * 32))))
for i in range(first, rows * cols):
    new.paste((0, 0, 0, 0), (i % cols * 32, i // cols * 32, i % cols * 32 + 32, i // cols * 32 + 32))
for i, (k, im) in enumerate(src.items()):
    n = first + i
    if im.height > 32 or im.width > 32:
        im = im.crop(((im.width - min(32, im.width)) // 2, 0, (im.width + min(32, im.width)) // 2, min(32, im.height)))
    x, y = n % cols * 32, n // cols * 32
    new.alpha_composite(im, (x + (32 - im.width) // 2, y + (32 - im.height) // 2))
    old[k] = [x, y]
new.save(P)
meta["icons"] = old
(OUT / "icons/items-32.json").write_text(json.dumps(meta, ensure_ascii=False, indent=1), encoding="utf8")


# ---------- người ----------
def santa_hat(f):
    cx, top = N.head(f)
    d = ImageDraw.Draw(f)
    d.polygon([(cx - 6, top + 4), (cx - 3, top - 3), (cx + 3, top - 4), (cx + 6, top + 4)], fill=RED, outline=K)
    d.line((cx - 3, top - 1, cx - 2, top + 2), fill=RED_L)
    d.rectangle((cx - 8, top + 3, cx + 7, top + 6), fill=K); d.rectangle((cx - 7, top + 4, cx + 6, top + 5), fill=WHT)
    d.ellipse((cx + 3, top - 6, cx + 7, top - 2), fill=WHT, outline=K)
    return f


def headband(f):
    cx, top = N.head(f)
    ImageDraw.Draw(f).line((cx - 6, top + 5, cx + 5, top + 5), fill=RED)
    return f


def dump(kind, sets):
    allf = N.trim([f for v in sets.values() for f in v])
    k = 0
    for suf, v in sets.items():
        N.save_set(OUT / f"anim/ped-{kind}-{suf}", allf[k:k + len(v)]); k += len(v)
    allf[5].save(OUT / f"people/ped-{kind}.png")


for kind, (b, e, o, h, acc, deco) in {
    "batu": (2, 1, "25_03", "12_05", (), ()), "lan": (2, 1, "11_04", "15_04", (), ()), "chunam": (4, 1, "04_03", "01_05", ("12_Mustache_05",), ()),
    "chimai": (2, 1, "08_02", "11_07", ("15_Glasses_05",), ()), "santa": (2, 1, "16_03", "01_05", ("13_Beard_05",), (santa_hat,)), "drum": (3, 1, "01_04", "01_07", (), (headband,)),
}.items():
    sh = N.sheet(b, e, o, h, acc)
    dump(kind, {"walk": N.walk_frames(sh, N.U, deco), "walk-down": N.walk_frames(sh, N.D, deco), "walk-side": N.walk_frames(sh, N.R, deco),
                "idle": N.idle_frames(sh, N.U, deco), "idle-down": N.idle_frames(sh, N.D, deco), "idle-side": N.idle_frames(sh, N.R, deco)})

# trẻ con: bộ Legacy chỉ có hàng chạy và thở, thứ tự phải, lên, trái, xuống
LEG = Path("F:/moderninteriors-win/2_Characters/Old/Single_Characters_Legacy/16x16")


def skin(im):
    """da nâu của bé trong bộ -> màu da chung của game"""
    def f(x, y, r, g, b):
        if r > g > b and r - b > 45:
            l = (r * 3 + g * 6 + b) / 10
            return (255, 214, 182) if l > 110 else (236, 170, 140) if l > 85 else (196, 120, 104)
    return recolor(im, f)


for kind, name, fix in (("bena", "Kid_Karen", skin), ("masheet", "Halloween_Kid_1", None), ("masheet2", "Halloween_Kid_2", None)):
    run, idle = (Image.open(LEG / f"{name}_{s}_16x16.png").convert("RGBA") for s in ("run", "idle_anim"))
    if fix:
        run, idle = fix(run), fix(idle)
    g = lambda im, d, i: im.crop(((d * 6 + i) * 16, 0, (d * 6 + i) * 16 + 16, 32))
    sets = {}
    for suf, d in (("", N.U), ("-down", N.D), ("-side", N.R)):
        sets["walk" + suf] = [g(run, d, 1), g(idle, d, 0), g(run, d, 4), g(run, d, 3)]
        sets["idle" + suf] = [g(idle, d, i) for i in range(6)]
    dump(kind, sets)

# Noel chạy xe ship: đổi màu xe đối thủ sang đỏ, viền nón trắng
riv = Image.open(OUT / "vehicles/moto/rival-1.png").convert("RGBA")


def red(x, y, r, g, b):
    if g > r + 18 and g > b + 10:
        l = g / 200
        return (235 * l + 10, 62 * l, 62 * l)


san = recolor(riv, red)
sd = ImageDraw.Draw(san)
for d in range(8):
    f = san.crop((d * 56, 0, d * 56 + 56, 48))
    a = f.getchannel("A").load()
    top = next(y for y in range(48) if any(a[x, y] for x in range(56)))
    xs = [x for x in range(56) if a[x, top] or a[x, top + 1]]
    cx = d * 56 + (min(xs) + max(xs)) // 2
    sd.polygon([(cx - 4, top + 1), (cx, top - 4), (cx + 4, top + 1)], fill=RED, outline=INK); sd.ellipse((cx + 1, top - 7, cx + 5, top - 3), fill=WHT, outline=INK)
    sd.line((cx - 5, top + 2, cx + 5, top + 2), fill=WHT); sd.line((cx - 5, top + 3, cx + 5, top + 3), fill=H("c8ccd8"))
san.save(OUT / "vehicles/moto/santa.png")

# ---------- xem thử ----------
if "--xem" in sys.argv:
    S = Image.new("RGB", (1500, 1500), (120, 140, 120)); d = ImageDraw.Draw(S); x = y = rh = 0
    allim = {**F, **{"room:" + k: v for k, v in ROOM.items()}, **{"i:" + k: v for k, v in src.items() if k not in ROOM}}
    for k in ("batu", "lan", "chunam", "chimai", "santa", "drum", "bena", "masheet", "masheet2"):
        allim["p:" + k] = Image.open(OUT / f"anim/ped-{k}-walk-down/sheet.png"); allim["s:" + k] = Image.open(OUT / f"anim/ped-{k}-walk-side/sheet.png")
    allim["santa-moto"] = san
    for k, im in allim.items():
        im = im.resize((im.width * 3, im.height * 3), 0)
        if x + im.width + 8 > 1500: x = 0; y += rh + 14; rh = 0
        S.paste(im, (x, y + 11), im); d.text((x, y), k, fill=(255, 255, 0)); x += max(im.width, len(k) * 6) + 8; rh = max(rh, im.height)
    S.crop((0, 0, 1500, y + rh + 14)).save(ROOT / "art/work/v13/z_fest.png")

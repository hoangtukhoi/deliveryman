"""Bố cục Bãi Sông Lau mới (gọi từ make_song21.py). Đơn vị ô = 16 px art, đồ vật tính theo px art (chân ở x, y)."""
import colorsys
import json
import math
import random
from pathlib import Path

import numpy as np
from PIL import Image

SHORE = [28, 28, 28, 27, 26, 26, 26, 26, 27, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 28, 29, 30, 31, 31, 31, 31, 30, 29, 28, 27, 27, 27, 27, 27, 27, 28, 29, 29, 29, 28, 28, 28]
FAR = [39, 39, 39, 40, 40, 40, 40, 39, 39, 39, 39, 40, 40, 40, 40, 40, 39, 38, 38, 38, 38, 39, 40, 40, 40, 40, 40, 40, 39, 39, 39, 39, 39, 40, 40, 40, 40, 40, 39, 39, 38, 38, 38, 38, 39]
ISLE = {(x, 33) for x in range(35, 39)} | {(x, 34) for x in range(34, 40)} | {(x, 35) for x in range(35, 39)}
MAIN = [(22.6, -1), (22.6, 5.5), (21.2, 10.5), (19.4, 15.5), (18.6, 20), (18, 24), (18, 28.6)]
PATHS = [(MAIN, 1.25), ([(19.6, 15), (14, 15.3), (10, 15), (10, 13.6)], .95), ([(22.6, 8), (30, 8.6)], 1.05),
         ([(18, 24.8), (28, 25), (36.2, 24.9)], .95), ([(18.4, 25.4), (22, 26.8), (26.6, 28.8)], .85)]
YARD = (35.4, 8.3, 8.4, 4.9)
CAMP = (26.6, 28.4, 2.4, 1.7)
FENCE = (2, 3, 18, 14)
GATE = (9, 11)
BLOCKS = [(4, 5), (11, 5), (4, 9), (11, 9)]
PIER_X = (272, 304)               # lối cầu
PLAT = (240, 512, 336, 560)       # sàn cầu cuối lối đi


def seg(px, py, a, b):
    ax, ay = a; bx, by = b
    dx, dy = bx - ax, by - ay
    t = max(0, min(1, ((px - ax) * dx + (py - ay) * dy) / (dx * dx + dy * dy or 1)))
    return math.hypot(px - ax - t * dx, py - ay - t * dy)


def dist(px, py, pts):
    return min(seg(px, py, pts[i], pts[i + 1]) for i in range(len(pts) - 1))


def tidy(m, NX, NY, keep=lambda x, y: False):
    for _ in range(5):
        ch = 0
        for y in range(NY):
            for x in range(NX):
                g = lambda a, b: m[min(NY - 1, max(0, b))][min(NX - 1, max(0, a))]
                n = [g(x, y - 1), g(x + 1, y), g(x, y + 1), g(x - 1, y)]
                if m[y][x] and (sum(n) <= 1 or (not n[0] and not n[2]) or (not n[1] and not n[3])) and not keep(x, y):
                    m[y][x] = False; ch += 1
                elif not m[y][x] and (sum(n) >= 3 or (n[0] and n[2]) or (n[1] and n[3])):
                    m[y][x] = True; ch += 1
        if not ch:
            break
    return m


def terrain(M):
    NX, NY = M.NX, M.NY
    water = [[SHORE[x] <= y < FAR[x] and (x, y) not in ISLE for x in range(NX)] for y in range(NY)]

    def dw(x, y):
        best = 9
        for j in range(-4, 5):
            for i in range(-4, 5):
                q, r = min(NX - 1, max(0, x + i)), min(NY - 1, max(0, y + j))
                if not water[r][q]:
                    best = min(best, math.hypot(i, j))
        return best

    def near_pier(x, y):
        cx, cy = x * 16 + 8, y * 16 + 8
        return math.hypot((cx - 292) / 1.05, (cy - 520) * 1.0) < 92 + 14 * math.sin(math.atan2(cy - 520, cx - 292) * 3 + .8)
    deep = [[water[y][x] and not near_pier(x, y) and dw(x, y) > 2.8 + .55 * math.sin(x * .9 + 1) + .3 * math.sin(x * 2.1 + y) for x in range(NX)] for y in range(NY)]
    tidy(deep, NX, NY)
    dirt = [[False] * NX for _ in range(NY)]
    for y in range(NY):
        for x in range(NX):
            cx, cy = x + .5, y + .5
            lim = min(SHORE[min(NX - 1, max(0, x + i))] for i in (-2, -1, 0, 1, 2))
            if y >= (SHORE[x] if 16 <= x <= 19 else lim - 1):
                continue
            if any(dist(cx, cy, p) < w for p, w in PATHS):
                dirt[y][x] = True
            for ex, ey, rx, ry in (YARD, CAMP):
                if ((cx - ex) / rx) ** 2 + ((cy - ey) / ry) ** 2 < 1 + .12 * math.sin(x * 1.3 + y):
                    dirt[y][x] = True
    fx0, fy0, fx1, fy1 = FENCE
    for y in range(fy0, fy1):
        for x in range(fx0, fx1):
            dirt[y][x] = GATE[0] <= x < GATE[1] and y >= fy1 - 1
    tidy(dirt, NX, NY, lambda x, y: y < 1 or (GATE[0] <= x < GATE[1] and y == fy1 - 1))
    beds = [[any(bx <= x < bx + 4 and by <= y < by + 3 for bx, by in BLOCKS) for x in range(NX)] for y in range(NY)]
    return water, deep, dirt, beds


def tone(im, f):
    a = np.asarray(im.convert("RGBA")).astype(float).copy()
    a[..., :3] = f(a[..., :3])
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))


# ---------------- ảnh rời ----------------
def reeds(M):
    """bông lau, sen (Gemini có sẵn): lấy đúng điểm gốc 11 px, bỏ viền hồng, kéo màu lá về tông LimeZu"""
    a = np.asarray(Image.open(M.ROOT / "art/raw/props/river/river-edge_v1.png").convert("RGB")).astype(int)
    s = a[5::11, 5::11]
    r, g, b = s[..., 0], s[..., 1], s[..., 2]
    key = (r > 150) & (g < 110) & (b > 150) & (abs(r - b) < 70)
    out = {}
    for n, (x0, y0, x1, y1) in {"lau-to": (0, 0, 64, 64), "lau-nho": (64, 0, 128, 64), "sen": (128, 0, 192, 64)}.items():
        m = ~key[y0:y1, x0:x1]
        ys, xs = np.where(m)
        bx = (x0 + xs.min(), y0 + ys.min(), x0 + xs.max() + 1, y0 + ys.max() + 1)
        rgb = s[bx[1]:bx[3], bx[0]:bx[2]].astype(float); al = ~key[bx[1]:bx[3], bx[0]:bx[2]]
        h, w = al.shape
        im = np.zeros((h, w, 4), np.uint8)
        for y in range(h):
            for x in range(w):
                if not al[y, x]:
                    continue
                c = rgb[y, x]
                pinkish = c[0] - c[1] > 30 and c[2] - c[1] > 25
                if pinkish and n != "sen":
                    nb = [rgb[j, i] for j in range(max(0, y - 1), min(h, y + 2)) for i in range(max(0, x - 1), min(w, x + 2))
                          if al[j, i] and not (rgb[j, i][0] - rgb[j, i][1] > 30 and rgb[j, i][2] - rgb[j, i][1] > 25)]
                    if not nb:
                        continue
                    c = np.mean(nb, 0)
                if c[1] >= c[0] - 6 and c[1] > c[2] and not (c.min() > 150):   # lá, thân
                    hh, ss, vv = colorsys.rgb_to_hsv(*(c / 255))
                    hh = hh + (.36 - hh) * .45; ss = min(1, ss * 1.3 + .08); vv = min(1, vv * 1.12)
                    c = np.array(colorsys.hsv_to_rgb(hh, ss, vv)) * 255
                im[y, x, :3] = c; im[y, x, 3] = 255
        q = Image.fromarray(im)
        if n == "sen":                       # giữ nguyên màu cánh hồng
            out[n] = q; continue
        pal = q.convert("RGB").quantize(18, Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert("RGB")
        res = Image.new("RGBA", q.size); res.paste(pal, (0, 0), q.getchannel("A"))
        out[n] = res
    return out


def crop(im):
    return im.crop(im.getbbox())


def strip(path, fw, fh, n, sel=None):
    """tờ khung ngang -> cắt chung một khung chữ nhật chứa mọi khung hình"""
    im = Image.open(path).convert("RGBA")
    fr = [im.crop((i * fw, 0, i * fw + fw, fh)) for i in (sel or range(n))]
    bb = [f.getbbox() for f in fr if f.getbbox()]
    b = (min(x[0] for x in bb), min(x[1] for x in bb), max(x[2] for x in bb), max(x[3] for x in bb))
    o = Image.new("RGBA", ((b[2] - b[0]) * len(fr), b[3] - b[1]))
    for i, f in enumerate(fr):
        o.paste(f.crop(b), (i * (b[2] - b[0]), 0))
    return o, len(fr)


def sprites(M):
    TSM = M.TS
    cam = Image.open(TSM / "11_Camping_16x16.png").convert("RGBA")
    C = lambda n: Image.open(TSM / f"11_Camping_Singles_16x16/ME_Singles_Camping_16x16_{n}.png").convert("RGBA")
    GA = lambda n: Image.open(TSM / f"17_Garden_Singles_16x16/ME_Singles_Garden_16x16_{n}.png").convert("RGBA")
    HO = lambda n: Image.open(TSM / f"24_Additional_Houses_Singles_16x16/24_Additional_Houses_{n}_16x16.png").convert("RGBA")
    AN = M.ME / "Animated_16x16/Animated_sheets_16x16"
    sp = dict(reeds(M))
    for i in range(6):
        sp[f"say{i + 1}"] = crop(cam.crop((176 + i * 16, 2848, 192 + i * 16, 2896)))
    sp["bac1"] = crop(cam.crop((112, 2720, 128, 2752))); sp["bac2"] = crop(cam.crop((128, 2720, 144, 2752)))
    sp["co1"] = crop(cam.crop((112, 2704, 128, 2720))); sp["co2"] = crop(cam.crop((128, 2704, 144, 2720)))
    sp["la1"] = crop(cam.crop((112, 2752, 144, 2768))); sp["la2"] = crop(cam.crop((112, 2768, 144, 2784)))
    sp["la3"] = crop(cam.crop((160, 2752, 192, 2768))); sp["la4"] = crop(cam.crop((160, 2768, 192, 2784)))
    for i, y in enumerate((2704, 2720, 2736)):
        sp[f"da{i + 1}"] = crop(cam.crop((144, y, 160, y + 16))); sp[f"beo{i + 1}"] = crop(cam.crop((176, y, 192, y + 16)))
        sp[f"beohoa{i + 1}"] = crop(cam.crop((160, y, 176, y + 16)))
    sp["nha"] = crop(HO("Post_Apocalyptic_House_1"))
    for i in (1, 2, 3):
        sp[f"lu{i}"] = crop(HO(f"Japanese_House_Pot_{i}"))
    sp["ghe-go"] = crop(C("Cut_Wood_Bench_2")); sp["cui"] = crop(C("Campfire_1")); sp["cui-de"] = crop(C("Cut_Wood_3"))
    sp["den"] = crop(C("Lantern_1")); sp["xo-ca"] = crop(C("Fish_Bucket_2")); sp["thung"] = crop(C("Pier_Crates_5"))
    sp["xe-go"] = crop(GA("Small_Wood_Cart_Full_3")); sp["binh-tuoi"] = crop(GA("Yellow_Watering_Can_Full_Left"))
    sp["bang"] = crop(C("Wood_Board_1"))
    f = {}
    sp["ghe"], f["ghe"] = strip(AN / "Boat_1_left_2_16x16.png", 80, 32, 8)
    sp["ghe-di"], f["ghe-di"] = strip(AN / "Boat_1_right_1_16x16.png", 64, 32, 8)
    sp["quan-ao"], f["quan-ao"] = strip(AN / "Clothes_Hanging_2_16x16.png", 64, 48, 6)
    sp["go-troi"], f["go-troi"] = strip(AN / "Floating_Trunk_16x16.png", 48, 16, 8)
    # bóng cá, đốm nắng, gợn tròn: bỏ màu nước nền, chỉ chừa điểm khác màu
    def key(im):
        a = np.asarray(im.convert("RGBA")).copy(); a[(a[..., :3] == np.array(M.BANK[2]["full"].getpixel((8, 8))[:3])).all(-1), 3] = 0
        return Image.fromarray(a)
    for i, k in ((1, 12), (2, 14), (3, 14)):
        sp[f"ca{i}"], f[f"ca{i}"] = key(Image.open(AN / f"Fishes_{i}_16x16.png")), k
    W = Image.new("RGBA", (7 * 16, 16))
    for i, k in enumerate((3, 4, 5, 9, 10, 1, 2)):
        W.paste(key(Image.open(TSM / f"1_Terrains_and_Fences_Singles_16x16/ME_Singles_Terrains_and_Fences_16x16_Props_Water_{k}.png")), (i * 16, 0))
    sp["gon"] = W; f["gon"] = 7
    sp["bo"] = M.shore_atlas(); f["bo"] = 8
    # rau trong vườn (Gemini có sẵn): viền đen đậm đổi sang xanh sậm cho hợp cây cỏ LimeZu
    for c in ("rau-muong", "cai", "ca-chua", "kho-qua"):
        for k in range(3):
            q = np.asarray(Image.open(M.OUT / f"river/crop-{c}-{k}.png").convert("RGBA")).copy()
            lum = q[..., :3].astype(float).mean(-1); dk = (lum < 52) & (q[..., 3] > 0)
            q[dk, :3] = (0x1f, 0x4e, 0x3c)
            sp[f"crop-{c}-{k}"] = Image.fromarray(q)
    for c in ("Red", "White", "Yellow", "Pink", "Light_Blue"):
        sp["hoa-" + c.lower().replace("_", "")] = crop(GA(f"Small_{c}_Flower"))
    sp["chim"], f["chim"] = strip(AN / "Beach_Seagull_Idle_Right_16x16.png", 32, 32, 6)
    sp["sao"], f["sao"] = strip(AN / "Crow_idle_Right_16x16.png", 32, 16, 6)          # con sáo đậu lưng trâu
    return sp, f


# ---------------- nền ----------------
def ground(M, water, deep, dirt, beds):
    rnd = random.Random(77)
    img = Image.new("RGBA", (M.W, M.H), M.DIRT[2]["N"].getpixel((0, 0)))
    sheet = M.sheet
    # mảng cỏ sáng rải thành cụm, túm cỏ thưa
    tone_big = [sheet.crop((400, 16, 432, 32)), sheet.crop((432, 16, 464, 32))]
    tone_small = [sheet.crop((x, 32, x + 16, 48)) for x in (400, 416, 432)]
    free = lambda x, y: 0 <= x < M.NX and 0 <= y < M.NY and not water[y][x] and not dirt[y][x] and not beds[y][x]
    clear = lambda x, y: all(free(x + i, y + j) for i in (-1, 0, 1) for j in (-1, 0, 1))
    noise = lambda x, y: math.sin(x * .55 + 1.3) + math.sin(y * .7 + .4) + math.sin((x + y) * .33)
    for y in range(M.NY):
        for x in range(M.NX):
            if clear(x, y) and noise(x, y) > .5:
                r = rnd.random()
                jx, jy = rnd.randrange(-7, 8), rnd.randrange(-7, 8)
                if x < 1 or y < 1:
                    continue
                if r < .17 and clear(x + 1, y):
                    img.alpha_composite(rnd.choice(tone_big), (x * 16 + jx, y * 16 + jy))
                elif r < .36:
                    img.alpha_composite(rnd.choice(tone_small), (x * 16 + jx, y * 16 + jy))
    tuft = M.load_set(1, M.is_dirt)
    tufts = [t for c, t, f in tuft if c == 0]
    ter = M.TS / "1_Terrains_and_Fences_Singles_16x16"
    grass = []
    g0 = img.getpixel((0, 0))
    for p in sorted(ter.glob("*Grass*.png")):
        im = Image.open(p).convert("RGBA")
        if im.size != (16, 16) or im.getextrema()[3][0] < 255:
            continue
        px = list(im.getdata())
        same = sum(1 for q in px if q == g0) / 256
        if .8 < same < .985 and all(q[1] > q[0] + 20 and q[1] > q[2] for q in px):
            grass.append(im)
    for y in range(M.NY):
        for x in range(M.NX):
            if clear(x, y) and grass:
                pr = .30 if noise(x * 1.7, y * 1.3 + 2) > .3 else .07
                if rnd.random() < pr:
                    t = rnd.choice(grass)
                    a = np.asarray(t).copy(); a[(a[..., :3] == np.array(g0[:3])).all(-1), 3] = 0
                    img.alpha_composite(Image.fromarray(a), (max(0, x * 16 + rnd.randrange(-6, 7)), max(0, y * 16 + rnd.randrange(-6, 7))))
    shore = M.compose(img, water, M.BANK)
    M.compose(img, deep, M.DEEP)
    M.compose(img, dirt, M.DIRT)
    # luống rau: đất đỏ xới, tông nâu đậm
    soil = lambda c: np.where((c[..., 0:1] > c[..., 1:2]), c * np.array([.72, .70, .74]) + np.array([6, 4, 6]), c)
    bed = Image.new("RGBA", img.size)
    M.compose(bed, beds, M.CLAY)
    img.alpha_composite(tone(bed, soil))
    # sỏi trên đất
    D = [Image.open(ter / f"ME_Singles_Terrains_and_Fences_16x16_Props_Dirt_{i}.png").convert("RGBA") for i in range(1, 11)]
    for y in range(M.NY):
        for x in range(M.NX):
            if dirt[y][x] and all(0 <= x + i < M.NX and 0 <= y + j < M.NY and dirt[y + j][x + i] for i in (-1, 0, 1) for j in (-1, 0, 1)) and rnd.random() < .16:
                d = crop(rnd.choice(D)); img.alpha_composite(d, (x * 16 + rnd.randrange(0, max(1, 17 - d.width)), y * 16 + rnd.randrange(0, max(1, 17 - d.height))))
    return img, shore


def pier(M, img):
    cam = Image.open(M.TS / "11_Camping_16x16.png").convert("RGBA")
    deck = cam.crop((64, 240, 96, 288))
    front = cam.crop((64, 288, 96, 304))
    x0, x1 = PIER_X
    # bóng nước dưới mép cầu: lấy viền trước của bộ, nền nước nhạt bỏ đi
    a = np.asarray(front).copy(); wc = np.array([60, 163, 180])
    base = a[-1, 5, :3].astype(int)
    a[(abs(a[..., :3].astype(int) - base).sum(-1) < 6), 3] = 0
    front = Image.fromarray(a)
    y = 440
    while y < PLAT[1]:
        h = min(48, PLAT[1] - y)
        img.alpha_composite(deck.crop((0, 0, 32, h)), (x0, y)); y += h
    def seam(im, l, r):                       # sàn ghép ba tấm: bỏ vạch viền tối ở chỗ giáp nhau
        im = im.copy()
        if l:
            im.paste(im.crop((2, 0, 3, im.height)), (0, 0)); im.paste(im.crop((2, 0, 3, im.height)), (1, 0))
        if r:
            im.paste(im.crop((im.width - 3, 0, im.width - 2, im.height)), (im.width - 1, 0)); im.paste(im.crop((im.width - 3, 0, im.width - 2, im.height)), (im.width - 2, 0))
        return im
    for i in range(3):
        img.alpha_composite(seam(deck, i > 0, i < 2), (PLAT[0] + i * 32, PLAT[1]))
        img.alpha_composite(front, (PLAT[0] + i * 32, PLAT[3]))
    # mép trên của sàn (chỗ nhô ra hai bên lối đi): viền tối 1 px như mép bên
    edge = deck.getpixel((0, 10))
    for x in range(PLAT[0], PLAT[2]):
        if not (x0 <= x < x1):
            img.putpixel((x, PLAT[1]), edge)
    return img


def build(M):
    OUT, WORK = M.OUT, M.WORK
    water, deep, dirt, beds = terrain(M)
    img, shore = ground(M, water, deep, dirt, beds)
    land = img.copy()
    sp, frames = sprites(M)
    dst = OUT / "song21"; dst.mkdir(parents=True, exist_ok=True)
    for n, im in sp.items():
        im.save(dst / f"{n}.png")
    pier(M, img)
    cam = Image.open(M.TS / "11_Camping_16x16.png").convert("RGBA")
    pole = crop(Image.open(M.TS / "11_Camping_Singles_16x16/ME_Singles_Camping_16x16_Pier_Pole_1.png").convert("RGBA"))
    pa = np.asarray(pole).copy(); wb = np.array(M.BANK[2]["full"].getpixel((8, 8))[:3]).astype(int)
    pa[abs(pa[..., :3].astype(int) - wb).sum(-1) < 12, 3] = 0
    pole = crop(Image.fromarray(pa))
    # ô bờ có sóng động: bỏ mấy ô dính cầu và cọc cầu
    M.EDGE = [[x, y, M.PIECES.index(n)] for (x, y), n in sorted(shore.items(), key=lambda q: (q[0][1], q[0][0]))
              if n in M.PIECES and not (PIER_X[0] - 26 < x * 16 + 8 < PIER_X[1] + 14 and 432 <= y * 16 + 8 <= 500)]
    for x, y in ((263, 456), (303, 456), (263, 484), (231, 514), (231, 542), (335, 514), (335, 542)):
        img.alpha_composite(pole, (x, y))
    # hàng rào gỗ quanh vườn
    fx0, fy0, fx1, fy1 = [v * 16 for v in FENCE]
    F = lambda x, y: M.sheet.crop((x, y, x + 16, y + 16))
    TLf, Tf, TRf, Lf, Rf, BLf, Bf, BRf, GL, GR = F(432, 1120), F(448, 1120), F(464, 1120), F(432, 1136), F(464, 1136), F(432, 1152), F(448, 1152), F(464, 1152), F(432, 1168), F(464, 1168)
    for x in range(fx0, fx1, 16):
        img.alpha_composite(TLf if x == fx0 else TRf if x == fx1 - 16 else Tf, (x, fy0))
    for y in range(fy0 + 16, fy1 - 16, 16):
        img.alpha_composite(Lf, (fx0, y)); img.alpha_composite(Rf, (fx1 - 16, y))
    for x in range(fx0, fx1, 16):
        c = x // 16
        if GATE[0] <= c < GATE[1]:
            continue
        img.alpha_composite(BLf if x == fx0 else BRf if x == fx1 - 16 else GL if c == GATE[0] - 1 else GR if c == GATE[1] else Bf, (x, fy1 - 16))
    img.convert("RGB").save(OUT / "song21.png")
    img.convert("RGB").save(WORK / "nen.png")
    print("nền", img.size, "bờ", len(shore))
    from song21_props import place
    place(M, img, land, water, sp, frames)


if __name__ == "__main__":
    print("chạy make_song21.py")

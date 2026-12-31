"""Trò chơi riêng của bảy lễ một tuần (bản giờ thật, LeKhu.cs mở): nướng xiên với kẹo dẻo (MgNuong.cs)...
Ghép từ LimeZu Modern Interiors / Exteriors (bắt buộc credit), dùng chung bộ hàm của make_mg_v22.py. Cảnh cận thì vẽ 160 x 90 rồi nhân đôi, game phóng thêm 2 lần: cả cảnh cùng một cỡ điểm 4.
Chạy:  python -X utf8 art/src/make_mg_le_v23.py [nuong|keo...]   rồi  python -X utf8 art/work/v21/sync.py"""
import random
import sys

from PIL import Image

import make_mg_v22 as M
import map21
from make_mg_v22 import INK, ROOT, TOI, cham, co, dan, dem, hinh, luu

FEST = ROOT / "art/final/fest"
PROPS = ROOT / "art/final/props"
MG = {}
V, B, C, P = "e:vu:", "e:bi:21_Beach_16x16_", "e:tr:", "e:tp:"


def mg(f):
    MG[f.__name__] = f; return f


def fest(k):
    return Image.open(FEST / f"{k}.png").convert("RGBA")


def doi_mau(im, bang):
    """đổi màu đúng từng điểm: {"ffe57b": "ffc4b8"}"""
    h = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4)); b = {h(a): h(c) for a, c in bang.items()}; o = im.copy(); p = o.load()
    for y in range(o.height):
        for x in range(o.width):
            q = p[x, y]
            if q[3] and q[:3] in b:
                p[x, y] = b[q[:3]] + (q[3],)
    return o


def doi2(im):
    """nhân đôi cho nền cận cảnh"""
    return im.resize((im.width * 2, im.height * 2), 0)


def lat_da(im, y0):
    """đường đá lát của công viên từ hàng y0 xuống, mép trên có gờ"""
    for y in range(y0, im.height, 16):
        for x in range(0, im.width, 16):
            im.paste(map21.STONE[(x // 16) % 2 + ((y - y0) // 16) % 2 * 2], (x, y))
    p = im.load()
    for x in range(im.width):
        p[x, y0 - 1] = (120, 92, 84, 255); p[x, y0 - 2] = (176, 150, 120, 255); p[x, y0 - 3] = (120, 92, 84, 255)


def khac(a, b):
    """mấy điểm của a khác với b: lấy riêng món đồ đặt trên nền"""
    o = Image.new("RGBA", a.size); p = o.load()
    for y in range(a.height):
        for x in range(a.width):
            q = a.getpixel((x, y))
            if q[3] and q != b.getpixel((x, y)):
                p[x, y] = q
    return o


# ---------------- nướng xiên ----------------
XIEN = {"song": {"ffe57b": "ffc9bd", "e0b870": "f2a097", "ca8854": "cf7078", "f8d239": "f7b3a8"},
        "vang": {},
        "sem": {"ffe57b": "d99a4e", "e0b870": "b8703a", "ca8854": "8c4c2c", "f8d239": "c98434", "9bc246": "7f9a3c"},
        "khet": {"ffe57b": "6e5450", "e0b870": "523f42", "ca8854": "3c2e38", "f8d239": "604a48", "9bc246": "50583c", "4e6e61": "343c40", "e63f38": "7a3436"}}


@mg
def nuong():
    """Lễ ẩm thực: góc nướng xiên ở công viên, cận cảnh. nx-nen(-dem): đường đá, sạp phía sau. nx-lo: cái lò có than với vỉ (23x27). nx-xien-<song|vang|sem|khet>: một phần hai xiên. nx-ban: bàn để xiên sống"""
    im = Image.new("RGBA", (160, 90)); co(im); lat_da(im, 50)
    for h, x, y in ((PROPS / "m2-tree-4.png", 62, 44), (PROPS / "m2-tree-3.png", 104, 40)):
        dan(im, Image.open(h).convert("RGBA"), x, y, True)
    dan(im, fest("stall-an"), 26, 50, True); dan(im, B + "Bamboo_Bar_Counter_1", 134, 50, True); dan(im, fest("an-chum"), 98, 50, True); dan(im, fest("an-thung"), 72, 51, True)
    goc = im.copy(); day = fest("an-string")
    for x in (20, 92, 164):
        dan(goc, day, x, 22)
    for ten, a in (("nx-nen", goc), ("nx-nen-dem", dem(goc, [(54, 66, 70, 1.0, (1.08, .96, .80)), (108, 66, 70, 1.0, (1.08, .96, .80)), (26, 30, 34, .9, (1.05, .96, .82)), (134, 30, 34, .9, (1.05, .96, .82))]))):
        luu(doi2(a), ten)
    # lò: vỏ kt:192, than hồng cắt từ lò sưởi jp:46, vỉ kt:193
    lo, vi, day_du = hinh("kt:192").copy(), hinh("kt:193"), hinh("kt:194"); than = hinh("jp:46").crop((3, 8, 12, 13)); L = lo.load(); R = random.Random(4)
    for nua in (2, 12):                                      # mỗi nửa lò lòng 9 x 13
        for y in range(2, 14):
            for x in range(nua, nua + 9):
                q = than.getpixel(((x - nua) % 9, (y - 2) % 5)); L[x, y] = q if R.random() < .72 else (92, 40, 44, 255)
    lo.alpha_composite(khac(vi, hinh("kt:192"))); luu(lo, "nx-lo")
    doc = Image.new("RGBA", lo.size); g = khac(day_du, hinh("kt:192")); xien = g.crop((3, 3, 10, 18))
    x2 = xien.load()                                         # bỏ mấy điểm lưới sắt dính theo, chừa hai que với viền
    for y in range(xien.height):
        for x in range(7):
            q = x2[x, y][:3]
            if x == 3 and q in ((0x56, 0x59, 0x72), (0x6c, 0x6e, 0x85), (0xd4, 0xde, 0xe6), (0xb9, 0xc3, 0xd5), (0x80, 0x81, 0x9e)):
                x2[x, y] = (0, 0, 0, 0)
    for k, b in XIEN.items():
        luu(doi_mau(xien, b), "nx-xien-" + k)
    luu(fest("ban-an"), "nx-ban"); xem = goc.copy()
    for i, x in enumerate((53, 108)):
        dan(xem, lo, x, 79)
        for j, k in enumerate(("song", "vang") if i == 0 else ("sem", "khet")):
            dan(xem, doi_mau(xien, XIEN[k]), x - 5 + j * 10 + (j == 0) * 0, 72)
    return xem


# ---------------- kẹo dẻo ----------------
DEO = ["..kkkkk..", ".kaaaaak.", "kaaaaaabk", "khaaaaabk", "khaaaabbk", "kaaaabbbk", ".kbbbbbk.", "..kkkkk.."]
MAU_DEO = [("fdf6ee", "d9cfe0", "ffffff"), ("f8e2bc", "dcb890", "fff4dc"), ("f0b85c", "c8823c", "ffe0a0"), ("a8683a", "744028", "cc8c54"), ("4a3a40", "30262e", "665458")]


@mg
def keo():
    """Lửa trại Hồ Trăng Rằm, cận cảnh: kd-nen(-dem) hồ với rừng thông phía sau, kd-keo-0..4 viên kẹo từ trắng tới cháy đen. Lửa: props/m7-campfire có sẵn"""
    im = Image.new("RGBA", (160, 90)); co(im); ho = Image.open(PROPS / "m7-lake.png").convert("RGBA"); y = 9
    for x0, rong, a, b in ((146, 12, 0, 13), (98, 24, 14, 26), (100, 24, 40, 47), (146, 12, 70, 97)):      # bờ xa, mép nước sâu, chỗ sâu, bờ gần: mỗi khúc lật qua lật lại cho dài
        lat = ho.crop((x0, a, x0 + rong, b))
        for i in range(160 // rong + 1):
            im.alpha_composite(lat if i % 2 else lat.transpose(Image.FLIP_LEFT_RIGHT), (i * rong, y))
        y += b - a
    sen = ho.crop((63, 16, 80, 32)); p = sen.load()
    for j in range(sen.height):                              # chỉ lấy lá súng, bỏ nước dính theo
        for i in range(sen.width):
            if p[i, j][1] < p[i, j][2] + 12:
                p[i, j] = (0, 0, 0, 0)
    im.alpha_composite(sen, (12, 24)); im.alpha_composite(sen.transpose(Image.FLIP_LEFT_RIGHT), (120, 38))
    for i, x in enumerate(range(4, 170, 18)):                # rừng thông bên kia hồ
        dan(im, Image.open(PROPS / f"m2-tree-{4 if i % 3 else 3}.png").convert("RGBA"), x, 13 - i % 2 * 2)
    for h, x, y in ((C + "Rock_1", 146, 70), (C + "Mushrooms_1", 12, 78), (C + "Lantern_4", 28, 68)):
        dan(im, h, x, y, True)
    goc = im.copy()
    for ten, a in (("kd-nen", goc), ("kd-nen-dem", dem(goc, [(80, 78, 78, 1.0, (1.14, .92, .70)), (28, 62, 24, .8, (1.08, .95, .75))]))):
        luu(doi2(a), ten)
    xem = goc.copy()
    for i, (a, b, h) in enumerate(MAU_DEO):
        m = cham(DEO, {"k": "3a3a50" if i < 4 else "1c161e", "a": a, "b": b, "h": h}); luu(m, f"kd-keo-{i}"); dan(xem, m, 40 + i * 18, 60)
    dan(xem, C + "Campfire_3", 80, 86); return xem


# ---------------- gói bông ----------------
VIEN = (58, 58, 80, 255)
GIAY = [((250, 246, 236), (226, 216, 208), (190, 178, 186)), ((255, 206, 214), (240, 160, 180), (198, 112, 142)), ((222, 178, 126), (196, 146, 98), (150, 104, 76)), ((190, 232, 214), (138, 200, 184), (90, 150, 146))]  # trắng, hồng, nâu, xanh: sáng, vừa, đậm


def vien(im):
    """thêm một đường viền đậm quanh hình"""
    o = Image.new("RGBA", (im.width + 2, im.height + 2)); a, p = im.load(), o.load()
    for y in range(im.height):
        for x in range(im.width):
            if a[x, y][3]:
                for i, j in ((0, 1), (2, 1), (1, 0), (1, 2)):
                    if not p[x + i, y + j][3]:
                        p[x + i, y + j] = VIEN
    o.alpha_composite(im, (1, 1)); return o


def quat(R, goc, k, sam=False):
    """tờ giấy xoè: rẻ quạt bán kính R, nửa góc goc (độ), xếp nếp như cánh dù LimeZu. Đỉnh quạt ở giữa cạnh đáy"""
    import math
    A, B, D = GIAY[k]; A, B, D = (B, D, tuple(int(v * .8) for v in D)) if sam else (A, B, D)
    w = R * 2 + 1; im = Image.new("RGBA", (w, R + 1)); p = im.load(); n = 7
    for y in range(R + 1):
        for x in range(w):
            dx, dy = x - R, R - y; r = math.hypot(dx, dy); g = math.degrees(math.atan2(dx, dy + .001))
            if r > R + .3 or abs(g) > goc or dy < 0:
                continue
            nep = (g + goc) / (2 * goc) * n; q = nep % 1; mau = D if q < .16 and r > 5 else A if int(nep) % 2 == 0 else B
            if r > R - 1.2:
                mau = A if not sam else B                    # mép giấy sáng
            p[x, y] = mau + (255,)
    return im


@mg
def goi():
    """8/3: bàn gói bông của chị Thảo, cận cảnh. gb-nen(-dem), gb-ban (cái bàn), gb-xo-<màu> (xô bông), gb-hoa-<màu> (một đầu bông), gb-giay-<k> với gb-sau-<k> (tờ giấy phía trước, phía sau), gb-to-<k> (xấp giấy trên bàn), gb-no (cái nơ).
    Màu bông: 0 đỏ, 1 hồng, 2 trắng, 3 xanh, 4 vàng, 5 tím"""
    im = Image.new("RGBA", (160, 90)); co(im); lat_da(im, 50)
    for h, x, y in ((PROPS / "m2-tree-4.png", 8, 40), (PROPS / "m2-tree-3.png", 150, 40)):
        dan(im, Image.open(h).convert("RGBA"), x, y, True)
    dan(im, fest("stall-p8"), 118, 50, True); dan(im, V + "Flowers_Bench_Horizontal", 40, 49, True); dan(im, fest("p8-hong"), 150, 52, True); dan(im, fest("p8-phan"), 9, 53, True)
    goc = im.copy(); day = fest("p8-string")
    for x in (20, 92, 164):
        dan(goc, day, x, 22)
    for ten, a in (("gb-nen", goc), ("gb-nen-dem", dem(goc, [(80, 62, 84, 1.0, (1.08, .96, .82)), (118, 30, 36, .9, (1.05, .96, .84)), (30, 30, 34, .7, (1.05, .96, .84))]))):
        luu(doi2(a), ten)
    # bàn gỗ dài: hai đầu của bàn bếp, giữa lặp lại
    b = hinh("kt:311"); W = 124; ban = Image.new("RGBA", (W, b.height)); giua = b.crop((9, 0, b.width - 9, b.height))
    for x in range(9, W - 9, giua.width):
        ban.paste(giua, (x, 0))
    ban.paste((0, 0, 0, 0), (W - 9, 0, W, b.height)); ban.paste(b.crop((0, 0, 9, b.height)), (0, 0)); ban.paste(b.crop((b.width - 9, 0, b.width, b.height)), (W - 9, 0))
    luu(ban, "gb-ban")
    # đầu bông: hồng đỏ, cúc hồng, cúc trắng, cúc xanh, hướng dương nhỏ, oải hương
    bon = hinh(V + "Blue_Vase_1_Four_Flowers"); hong = bon.crop((8, 7, 14, 13)); xanh = bon.crop((7, 0, 13, 6))
    for q in (hong, xanh):                                  # mấy góc dính viền tối thì bỏ, lát nữa kẻ viền lại
        w = q.load()
        for y in range(6):
            for x in range(6):
                if sum(w[x, y][:3]) < 270 or (x in (0, 5) and y in (0, 5)):
                    w[x, y] = (0, 0, 0, 0)
    dem_mau = lambda q: sorted({q.getpixel((x, y))[:3] for x in range(q.width) for y in range(q.height) if q.getpixel((x, y))[3]}, key=sum)
    he = lambda c: "%02x%02x%02x" % c
    ds = [c for c in dem_mau(hong) if c[0] > c[1] + 20 and c[2] > 90]; tr = doi_mau(hong, dict(zip(map(he, ds), [he(c) for c in ((176, 184, 212), (206, 214, 232), (232, 236, 246), (252, 252, 255), (255, 255, 255))][-len(ds):])))
    dx = [c for c in dem_mau(xanh) if c[2] > c[0] + 20]; nhuy = [c for c in dem_mau(xanh) if c not in dx]
    vang = doi_mau(xanh, dict(zip(map(he, dx), ["d88a20", "f0a124", "f8c832", "f8d850", "fbe880", "fff2a8"][-len(dx):]))); vang = doi_mau(vang, dict(zip(map(he, nhuy), ["66451e", "84542a", "9c6a36", "9c6a36"])))   # hướng dương: cúc đổi cánh vàng, nhuỵ nâu
    do = hinh("gr:476").crop((14, 4, 20, 10)); w = do.load()
    for y in range(6):
        for x in range(6):
            if w[x, y][3] and sum(w[x, y][:3]) < 190:
                w[x, y] = (0, 0, 0, 0)
    tim = hinh("gr:440").crop((0, 0, 10, 7)); H = [vien(q.crop(q.getbbox())) for q in (do, hong, tr, xanh, vang)] + [tim.crop(tim.getbbox())]; xo = hinh(V + "Blue_Vase_1_Empty"); xam = [he(c) for c in dem_mau(xo)]
    for i, q in enumerate(H):
        luu(q, f"gb-hoa-{i}"); v = Image.new("RGBA", (20, 26)); x0 = (20 - xo.width) // 2; v.alpha_composite(xo, (x0, 26 - xo.height))
        for x, y in ((6, 12), (14, 12), (10, 9), (5, 17), (15, 17), (10, 15)):
            dan(v, q, x, y)
        t = xo.crop((0, 6, xo.width, xo.height)); v.alpha_composite(t, (x0, 26 - t.height)); luu(v.crop(v.getbbox()), f"gb-xo-{i}")
    for k in range(4):
        q = quat(17, 40, k); w = vien(q.crop(q.getbbox())); duoi = quat(6, 38, k).transpose(Image.FLIP_TOP_BOTTOM); duoi = vien(duoi.crop(duoi.getbbox())); o = Image.new("RGBA", (w.width, w.height + duoi.height - 4)); o.alpha_composite(duoi, ((w.width - duoi.width) // 2, w.height - 4)); o.alpha_composite(w); luu(o, f"gb-giay-{k}")
        q = quat(27, 36, k, True); luu(vien(q.crop(q.getbbox())), f"gb-sau-{k}")
        t = Image.new("RGBA", (9, 11)); A, B, D = GIAY[k]
        for y in range(11):
            for x in range(9):
                t.putpixel((x, y), (D if y in (3, 7) else A if x < 7 else B) + (255,))
        luu(vien(t), f"gb-to-{k}")
    no = hinh("by:1").crop((0, 0, 15, 7)); luu(no.crop(no.getbbox()), "gb-no")
    g = lambda t: Image.open(M.OUT / f"{t}.png").convert("RGBA"); xem = goc.copy(); dan(xem, ban, 82, 74, True)          # hình ghép coi thử, chỗ nào giống trong MgGoi.cs
    dan(xem, g("gb-sau-1"), 80, 58); [dan(xem, H[i % 6], 80 + x, 58 - y) for i, (x, y) in enumerate(((-4, 24), (4, 24), (-10, 21), (10, 21), (-6, 17), (6, 17), (0, 18)))]; dan(xem, g("gb-giay-1"), 80, 61); dan(xem, g("gb-no"), 80, 58)
    for k in range(4):
        dan(xem, g(f"gb-to-{k}"), 103 + k * 12, 62)
    for i in range(6):
        dan(xem, g(f"gb-xo-{i}"), 29 + i * 19, 84)
    return xem


# ---------------- chụp hình giùm ----------------
def cong_hoa():
    """cổng cây LimeZu gắn bông nhỏ nhiều màu"""
    a = hinh(V + "Grass_Arch_4").copy(); R = random.Random(7); da = []; hoa = [hinh(V + f"Small_{k}_Flower") for k in ("Pink", "White", "Yellow", "Pink", "Red", "Light_Blue")]; q = a.load()
    for _ in range(900):
        x, y = R.randrange(5, a.width - 5), R.randrange(4, a.height - 3)
        if len(da) >= 34 or not all(q[min(a.width - 1, max(0, x + i)), min(a.height - 1, max(0, y + j))][3] for i, j in ((-4, 0), (4, 0), (0, -3), (0, 2))) or any(abs(x - i) < 7 and abs(y - j) < 6 for i, j in da):
            continue
        dan(a, hoa[len(da) % len(hoa)], x, y + 3); da.append((x, y))
    return a


@mg
def chup():
    """Đường hoa: chỗ chụp hình có con voi, cổng bông, con nai. ch-nen(-dem) 320 x 180, vẽ 2x. Chỗ đứng của từng nhóm ghi trong MgChup.cs"""
    im = Image.new("RGBA", (320, 180)); co(im); lat_da(im, 124); co(im, 154); R = random.Random(3)
    for i, x in enumerate(range(8, 330, 16)):                # hàng rào cây có bông
        dan(im, V + f"Grass_Wall_2_Flowered_{(2, 6, 10, 2, 10, 6)[i % 6]}", x, 56)
    def luong(x0, x1, y, *ten):                              # một luống: mỗi khúc một loại bông, so le hai hàng
        for h, dy in ((0, 0), (1, 9)):
            for i, x in enumerate(range(x0 + h * 6, x1, 12)):
                dan(im, V + ten[(i // 3) % len(ten)], x, y + dy)
    luong(6, 122, 74, "Big_Pink_Flower", "Big_White_Flower", "Big_Red_Flower"); luong(200, 318, 74, "Big_Yellow_Flower", "Big_White_Flower", "Big_Pink_Flower")
    for h, x, y in ((V + "Grass_Statue_1", 54, 106), (V + "Grass_Statue_5", 250, 106), (V + "Bush_Potted_8", 108, 116), (V + "Bush_Potted_8", 212, 116), (V + "Bush_23", 8, 114), (V + "Bush_23", 314, 114)):
        dan(im, h, x, y, True)
    dan(im, cong_hoa(), 160, 114, True)
    for x in range(4, 320, 9):                               # viền bông thấp sát lối đi, phía trước
        if not 100 < x < 0:
            dan(im, V + ("Small_Pink_Flower", "Small_Yellow_Flower", "Small_White_Flower", "Small_Red_Flower")[x // 9 // 4 % 4], x + R.randrange(-1, 2), 162 + R.randrange(3))
    goc = im.copy()
    for ten, a in (("ch-nen", goc), ("ch-nen-dem", dem(goc, [(160, 96, 92, 1.0, (1.08, .97, .82)), (54, 98, 66, 1.0, (1.06, .97, .82)), (250, 98, 66, 1.0, (1.06, .97, .82)), (160, 150, 120, .5, (1.0, .95, .82))]))):
        luu(a, ten)
    return goc


# ---------------- cắt bánh sinh nhật ----------------
def keo_ngang(im, trai, rong):
    """kéo dài hình ra rong điểm: chừa trai điểm mép trái với phần mép phải, khúc giữa lặp cột thứ trai"""
    o = Image.new("RGBA", (rong, im.height)); phai = im.width - trai - 1; giua = im.crop((trai, 0, trai + 1, im.height))
    for x in range(trai, rong - phai):
        o.paste(giua, (x, 0))
    o.paste(im.crop((0, 0, trai, im.height)), (0, 0)); o.paste(im.crop((im.width - phai, 0, im.width, im.height)), (rong - phai, 0)); return o


TIM_X = (8, 19, 29, 41, 51, 62, 74, 84, 95)


def banh_dai(rong, tim=TIM_X):
    """bánh kem dài của Giao Lẹ: bánh trong bàn nặn đất sét kéo ngang ra, trên mặt có một hàng trái tim"""
    o = keo_ngang(Image.open(PROPS / "lam/sn-de1.png").convert("RGBA"), 16, rong); q = Image.open(PROPS / "lam/sn-m2.png").convert("RGBA")
    for x in tim:
        if x + 5 < rong:
            o.alpha_composite(q, (x - 3, 5))
    return o


@mg
def banh():
    """Sinh nhật Giao Lẹ: bàn cắt bánh, cận cảnh. bk-nen(-dem), bk-ban, bk-dia (kéo ngang trong MgBanh.cs), bk-dao"""
    im = Image.new("RGBA", (160, 90)); co(im); lat_da(im, 50)
    for h, x, y in ((PROPS / "m2-tree-4.png", 6, 42), (PROPS / "m2-tree-3.png", 154, 40), (PROPS / "m2-tree-4.png", 84, 30)):
        dan(im, Image.open(h).convert("RGBA"), x, y, True)
    dan(im, fest("sn-bong"), 34, 46); dan(im, fest("sn-bong").transpose(Image.FLIP_LEFT_RIGHT), 128, 46); dan(im, fest("sn-qua"), 58, 50, True); dan(im, fest("sn-qua"), 106, 50, True); dan(im, fest("sn-ech"), 143, 50, True)
    goc = im.copy(); day = fest("sn-string")
    for x in (20, 92, 164):
        dan(goc, day, x, 18)
    for ten, a in (("bk-nen", goc), ("bk-nen-dem", dem(goc, [(84, 60, 92, 1.0, (1.08, .97, .82)), (34, 32, 34, .8, (1.05, .96, .84)), (128, 32, 34, .8, (1.05, .96, .84))]))):
        luu(doi2(a), ten)
    ban = keo_ngang(Image.open(M.OUT / "gb-ban.png").convert("RGBA"), 60, 150); luu(ban, "bk-ban"); dia = hinh("by:12"); luu(dia, "bk-dia"); luu(hinh("kt:209"), "bk-dao")
    xem = goc.copy(); dan(xem, ban, 80, 80, True); dan(xem, keo_ngang(dia, 7, 24), 32, 72); dan(xem, banh_dai(104), 102, 70); dan(xem, hinh("kt:209"), 78, 42); return xem


# ---------------- bóng chuyền bãi biển ----------------
LUOI_Y, SAN = 104, (64, 60, 256, 166)      # chân lưới; mép sân trái, trên, phải, dưới


def luoi(khuc):
    """lưới bóng chuyền: cọc trái, mấy khúc giữa 16 điểm, cọc phải"""
    o = Image.new("RGBA", (64 + 16 * khuc, 48)); g = hinh_tho("Beach_Volley_Net_Middle_Modular")
    o.alpha_composite(hinh_tho("Beach_Volley_Net_Left"), (0, 0)); o.alpha_composite(hinh_tho("Beach_Volley_Net_Right"), (32 + 16 * khuc, 0))
    for i in range(khuc):
        o.alpha_composite(g, (32 + 16 * i, 0))
    return o


def hinh_tho(k):
    """ô LimeZu còn nguyên khung, chưa cắt mép trong suốt: ghép mấy khúc cho khớp"""
    return Image.open(map21.ME / f"ME_Theme_Sorter_16x16/21_Beach_Singles_16x16/21_Beach_16x16_{k}.png").convert("RGBA")


def bien_tren(W, H, BO, ve, tren):
    """cảnh bãi biển, biển nằm phía trên tới hàng BO. ve(im): bày đồ lên cát. Trả về (nền, dải tren hàng trên cùng x 8 khung sóng)"""
    sea = Image.open(map21.ME / "Animated_16x16/Animated_Terrains_16x16/Sea_Water_Tileset_Basic_16x16.png").convert("RGBA"); da = [Image.open(map21.AN / f"Beach_Floating_Rock_{k}_16x16.png").convert("RGBA") for k in (10, 8)]
    def khung(f):
        im = Image.new("RGBA", (W, H), TOI)
        for y in range(0, H, 16):
            for x in range(0, W, 16):
                im.paste(map21.CAT_DAC, (x, y))
        for x in range(0, W, 16):
            i, fx = x // 16 % 2, f * 64
            for y in range(BO - (BO + 15) // 16 * 16, BO, 16):
                im.alpha_composite(sea.crop((fx + 16 + i * 16, 16 + (y // 16 % 2) * 16, fx + 32 + i * 16, 32 + (y // 16 % 2) * 16)), (x, max(0, y)), (0, max(0, -y)))
            im.alpha_composite(map21.nhat(sea.crop((fx + 16 + i * 16, 48, fx + 32 + i * 16, 64))), (x, BO))
        for x, y, k in ((96, 40, 0), (232, 37, 1)):
            q = da[k]; n = q.width // 8; dan(im, q.crop((f * n, 0, f * n + n, q.height)), x, y)
        ve(im); return im
    F = [khung(f) for f in range(8)]; s = Image.new("RGBA", (W, tren * 8))
    for f in range(8):
        s.paste(F[f].crop((0, 0, W, tren)), (0, f * tren))
    return F[0], s


@mg
def chuyen():
    """Đón hè: sân bóng chuyền trên bãi biển, vẽ 2x. bv-nen(-dem) 320 x 180, bv-bien(-dem) tám khung sóng của 60 hàng trên cùng, bv-luoi, bv-banh"""
    x0, y0, x1, y1 = SAN
    def ve(im):
        q = lambda k: hinh(B + k)
        for x in range(x0 + 16, x1 - 16, 16):
            dan(im, q("Beach_Volley_Field_Line_Middle_Up_Modular"), x + 8, y0 + 4); dan(im, q("Beach_Volley_Field_Line_Middle_Down_Modular"), x + 8, y1)
        for y in range(y0 + 16, y1 - 16, 16):
            g = q("Beach_Volley_Field_Line_Left_Middle_Modular"); im.alpha_composite(g, (x0, y)); im.alpha_composite(q("Beach_Volley_Field_Line_Middle_Right_Modular"), (x1 - 4, y))
        for k, x, y in (("Left_Up", x0, y0), ("Right_Up", x1 - 16, y0), ("Left_Down", x0, y1 - 16), ("Right_Down", x1 - 16, y1 - 16)):
            im.alpha_composite(hinh_tho("Beach_Volley_Field_Line_" + k), (x, y))
        dan(im, q("Yellow_Beach_Umbrella_Opened"), 26, 118); dan(im, q("Blue_Beach_Umbrella_Opened"), 296, 112)
        dan(im, q("Purple_Beach_Towel_1"), 24, 132); dan(im, q("Green_Beach_Towel_1"), 292, 128)
        dan(im, q("Sand_Castle_2_Vers_2"), 290, 160); dan(im, q("Small_Red_Bucket_Sand"), 268, 160)
        dan(im, Image.open(PROPS / "m3-palm-1.png").convert("RGBA"), 12, 180); dan(im, q("Seagull_Right"), 44, 160)
        for k, x, y in (("Yellow_Big_Starfish", 54, 134), ("Pink_Shell_1_Vers_1", 264, 122), ("Gold_Shell_1_Vers_1", 54, 172), ("Purple_Small_Starfish", 312, 142), ("Brown_Shell_2_Vers_1", 262, 142)):
            dan(im, q(k), x, y)
    nen, song = bien_tren(320, 180, 44, ve, 60)
    den = [(160, 116, 120, 1.0, (1.06, .97, .82)), (26, 104, 50, .8, (1.05, .96, .84)), (296, 100, 50, .8, (1.05, .96, .84))]
    toi = dem(nen, den); luu(nen, "bv-nen"); luu(toi, "bv-nen-dem"); luu(song, "bv-bien")
    s = Image.new("RGBA", song.size)
    for f in range(8):
        k = nen.copy(); k.paste(song.crop((0, f * 60, 320, f * 60 + 60)), (0, 0)); s.paste(dem(k, den).crop((0, 0, 320, 60)), (0, f * 60))
    luu(s, "bv-bien-dem"); l = luoi((x1 - x0) // 16 - 2); luu(l, "bv-luoi"); luu(hinh(B + "Ball"), "bv-banh")
    xem = nen.copy()
    from make_le_khu_v23 import nguoi
    dan(xem, nguoi("be"), 116, 88); dan(xem, nguoi("nhoc"), 206, 88); xem.alpha_composite(l, (x0 - 16, LUOI_Y - 46)); dan(xem, nguoi("shipper", "idle-cycle"), 120, 150); dan(xem, nguoi("tit", "idle"), 206, 144); dan(xem, hinh(B + "Ball"), 150, 70); return xem


# ---------------- hát với ban nhạc của Duy ----------------
SAN_KHAU = (32, 90, 288, 146)              # mặt sân khấu: trái, mép sau, phải, chân mép trước
MAN = (56, 30, 264, 92)                    # màn LED sau lưng: lòng màn
LE_DAN = {"c8a9ac": "de414e", "d9c8c6": "e15847", "c87079": "e15847", "b57972": "f6ae9f", "bf8b78": "ffcbb0", "647e99": "de414e", "7b6562": "ece3dd"}      # tay áo, da, quần của người ôm đàn LimeZu đổi thành của Duy


def om_dan():
    """Duy đứng ôm đàn: tay với cây đàn lấy của người hát rong LimeZu (Subway_Busker_2), đầu là của Duy. 12 khung 32x32, chân ở hàng 30"""
    b = Image.open(map21.ME / "Animated_16x16/Animated_sheets_16x16/Subway_Busker_2_16x16.png").convert("RGBA"); ra = []
    for f in range(12):
        len_ = f % 6 in (2, 3); r = 21 if len_ else 22; o = Image.new("RGBA", (32, 32)); o.paste(b.crop((f * 32, r, f * 32 + 32, 32)), (0, r)); o = doi_mau(o, LE_DAN)
        d = Image.open(ROOT / f"art/final/anim/ped-duy-idle-down/f{f % 6}.png").convert("RGBA"); k = 14 if len_ else 15; o.paste(d.crop((0, 0, 16, k)), (8, r - k)); ra.append(o)
    return ra


def cam_mic():
    """mình đứng cầm micro: micro với bàn tay lấy của ca sĩ LimeZu (Beach_Concert_Singer). 6 khung 16 x 25"""
    g = Image.open(map21.ME / "Animated_16x16/Animated_sheets_16x16/Beach_Concert_Singer_16x16.png").convert("RGBA"); ra = []
    DA = {(0xf0, 0xae, 0x80): (0xff, 0xcb, 0xb0, 255), (0xe6, 0x97, 0x6d): (0xf6, 0xae, 0x9f, 255)}
    for f in range(6):
        o = Image.open(ROOT / f"art/final/anim/shipper-idle-down/f{f}.png").convert("RGBA"); n = 1 if f in (2, 3) else 0; h = o.height
        for y in (18, 19, 20):                               # bỏ bàn tay phải đang buông
            for x in ((14, 15) if y < 20 else (14,)):
                if y - n >= 0:
                    o.putpixel((x, y - n), (0, 0, 0, 0))
        for y, xs in ((22, (9, 10)), (23, (8, 9, 10, 11)), (24, (8, 9, 10, 11)), (25, (9, 10, 11, 12, 13, 14)), (26, (10, 11, 12, 13, 14)), (27, (12, 13, 14))):
            for x in xs:
                q = g.getpixel((f * 16 + x, y - n)); yy = y - 7 - n
                if q[3] and 0 <= yy < h:
                    o.putpixel((x, yy), DA.get(q[:3], q))
        ra.append(o)
    return ra


def loa_to():
    """dàn loa đứng ngoài trời, bỏ vệt cát dưới chân"""
    o = hinh(B + "Big_Loudspeaker_Sand").convert("RGBA").copy(); p = o.load()
    for y in range(o.height):
        for x in range(o.width):
            r, g, b, a = p[x, y]
            if a and r > 150 and r - b > 50:
                p[x, y] = (0, 0, 0, 0)
    return o.crop(o.getbbox())


def dai_khung(ks):
    o = Image.new("RGBA", (sum(k.width for k in ks), max(k.height for k in ks))); x = 0
    for k in ks:
        o.paste(k, (x, o.height - k.height)); x += k.width
    return o


@mg
def hat():
    """Lễ âm nhạc: sân khấu gỗ ở công viên, giàn đèn, màn LED chạy nốt nhạc. ht-nen(-dem) 320 x 180; ht-trong, ht-mic; ht-duy: 12 khung Duy ôm đàn 32x32; ht-minh: 6 khung mình cầm micro 16x25"""
    x0, y0, x1, y1 = SAN_KHAU; a, b, c, d = MAN; W, H = 320, 180; im = Image.new("RGBA", (W, H)); co(im); q = lambda k: hinh(B + k)
    for h, x, y in (("m2-tree-4", 14, 66), ("m2-tree-3", 306, 64), ("m2-tree-1", 36, 82), ("m2-tree-4", 288, 84)):
        dan(im, Image.open(PROPS / f"{h}.png").convert("RGBA"), x, y)
    g = lambda k: Image.open(map21.ME / f"ME_Theme_Sorter_16x16/21_Beach_Singles_16x16/21_Beach_16x16_{k}.png").convert("RGBA")
    p = im.load()                                            # màn LED: nền tím than, chấm bóng đèn, viền kim loại
    for y in range(b - 3, d + 4):
        for x in range(a - 3, c + 3):
            v = min(x - (a - 3), c + 2 - x, y - (b - 3), d + 3 - y); p[x, y] = INK if v == 0 else (96, 94, 124, 255) if v == 1 else (58, 56, 80, 255) if v == 2 else (50, 38, 84, 255) if x % 2 == 0 and y % 2 == 0 else (36, 27, 62, 255)
    tru = g("Stage_Structure_Left"); tru = tru.crop(tru.getbbox()).crop((0, 0, 14, 136))
    for x in (a - 16, c + 2):
        o = Image.new("RGBA", (14, 90)); o.paste(tru.crop((0, 0, 14, 66)), (0, 0)); o.paste(tru.crop((0, 112, 14, 136)), (0, 66)); im.alpha_composite(o, (x, 12))
    n = (c + 2 - (a - 2)) // 16 + 1
    for i in range(n):
        k = {2: "Spotlight_Modular_Left_1", 4: "Spotlight_Modular_Left_2", n - 5: "Spotlight_Modular_Right_1", n - 3: "Spotlight_Modular_Right_2"}.get(i, f"Middle_Modular_{i % 2 + 1}"); m = hinh(B + "Stage_Structure_" + k); w = min(16, c + 2 - (a - 2 + i * 16))
        im.alpha_composite(m.crop((0, 0, w, m.height)), (a - 2 + i * 16, 4))
    san = Image.new("RGBA", (x1 - x0, 96)); L, G, R = g("Left_Side_Stage_1"), g("Middle_Modular_Stage_1"), g("Right_Side_Stage_1")
    san.paste(L.crop((0, 0, 64, 96)), (0, 0)); x = 64
    while x < x1 - x0 - 48:
        san.paste(G, (x, 0)); x += 48
    san.paste(R.crop((0, 0, 48, 96)), (x1 - x0 - 48, 0))
    cao = y1 - y0; go = Image.new("RGBA", (x1 - x0, cao)); go.paste(san.crop((0, 0, san.width, cao - 14)), (0, 0)); go.paste(san.crop((0, 80, san.width, 94)), (0, cao - 14)); im.alpha_composite(go, (x0, y0))
    for x in (16, 304):
        dan(im, loa_to(), x, 150)
    trong, mic = (Image.open(PROPS / f"room2-nhac-{k}.png").convert("RGBA") for k in ("trong", "mic")); luu(trong, "ht-trong"); luu(mic, "ht-mic")
    den = [(160, 110, 130, 1.0, (1.05, .95, .95)), (70, 100, 60, .8, (1.1, .84, .98)), (250, 100, 60, .8, (.92, .9, 1.12))]
    toi = dem(im, den); p, t = im.load(), toi.load()
    for y in range(26, 42):                                  # tối thì mặt bốn cái đèn rọi vẫn sáng
        for x in range(a, c):
            if min(p[x, y][:3]) > 215:
                t[x, y] = (255, 246, 214, 255)
    luu(im, "ht-nen"); luu(toi, "ht-nen-dem"); D = om_dan(); M_ = cam_mic(); luu(dai_khung(D), "ht-duy"); luu(dai_khung(M_), "ht-minh")
    xem = im.copy(); xem.alpha_composite(D[0], (84, 92)); dan(xem, M_[0], 160, 126)
    from make_le_khu_v23 import nguoi
    dan(xem, nguoi("drum"), 232, 100); dan(xem, trong, 232, 116)
    for i, k in enumerate(("girl", "long", "coba", "my", "uncle", "thao", "man", "rau", "phuc", "be", "tit", "nhoc")):
        dan(xem, nguoi(k, "idle"), 24 + i * 25, 172 + i % 2 * 6)
    for y in range(168, 180):
        for x in range(W):
            xem.putpixel((x, y), (180, 100, 60, 255))
    for y in range(0, 21):
        for x in range(W):
            xem.putpixel((x, y), (180, 100, 60, 255))
    return xem


if __name__ == "__main__":
    for ten in sys.argv[1:] or list(MG):
        a = MG[ten](); a.convert("RGB").resize((a.width * 4, a.height * 4), 0).save(ROOT / f"art/work/v23/tam/xem-{ten}.png")

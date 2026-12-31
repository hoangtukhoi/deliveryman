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


if __name__ == "__main__":
    for ten in sys.argv[1:] or list(MG):
        a = MG[ten](); a.convert("RGB").resize((a.width * 4, a.height * 4), 0).save(ROOT / f"art/work/v23/tam/xem-{ten}.png")

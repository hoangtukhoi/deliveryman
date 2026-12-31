"""Bản 2.1.1: bàn làm đồ mùa lễ ở công viên bốn khu phố (LamDo.cs, chỉ bản giờ thật). Lễ nào làm món nấy, bày xong đem về phòng thì hiện đúng như mình bày.
Ghép từ LimeZu Modern Interiors / Exteriors (bắt buộc credit). Cảnh trong trò phóng 3 lần, bằng cỡ đồ trong phòng trọ, nên nền chỉ có 214x120 điểm.
Ra: props/lam/<lễ>-de<k>.png (cái đế: bình, bánh, bảng...), <lễ>-de<k>-t.png (phần đế nằm trước mấy miếng), <lễ>-m<i>.png (từng miếng bày lên);
    props/mg/lam-nen.png, lam-nen-dem.png, lam-ban-<lễ>.png;  fest/ban-<lễ>.png (cái bàn ngoài phố);  props/room2-le-lam-<lễ>.png (hình bày sẵn).
Chạy:  python -X utf8 art/src/make_lam_v23.py [tên phần...]   rồi  python -X utf8 art/work/v21/sync.py"""
import random
import sys

from PIL import Image

import make_mg_v22 as M
import map21
from make_mg_v22 import INK, ROOT, TOI, cham, co, dan, dem, den_sang, hinh, quay_keo
from make_mg_v23 import FEST, P, V, doi, lat

LAM = ROOT / "art/final/props/lam"
LAM.mkdir(parents=True, exist_ok=True)
MGO = ROOT / "art/final/props/mg"
PHONG = ROOT / "art/final/props"
W, H = 214, 120
MG = {}


def mg(f):
    MG[f.__name__] = f; return f


def luu(im, thu_muc, ten):
    im.save(thu_muc / (ten + ".png")); print(ten, im.size)


def gon(im):
    return im.crop(im.getbbox())


@mg
def nen():
    """góc công viên nhìn từ chỗ mình đứng: hàng rào cây, hai gốc cây, cột đèn, lối lát đá. Dây cờ, sạp lễ phía sau thì game vẽ theo mùa"""
    im = Image.new("RGBA", (W, H), TOI); co(im)
    for x in range(-4, W, 16):
        dan(im, V + ("Grass_Wall_2_Flowered_10" if (x // 16) % 3 else "Grass_Wall_2_Flowered_11"), x + 8, 34)
    d = im.load()
    for x in range(W):                                       # bóng hàng rào đổ xuống cỏ
        for y in range(34, 37):
            q = d[x, y]; d[x, y] = tuple(int(v * (.72 + .08 * (y - 34))) for v in q[:3]) + (255,)
    lat(im, map21.STONE, 0, 64, W, H); d = im.load()
    for x in range(W):
        d[x, 63] = (92, 84, 92, 255); d[x, 64] = tuple(int(v * .8) for v in d[x, 64][:3]) + (255,)
    dan(im, f"{P}Tree_3", 8, 58, True); dan(im, f"{P}Tree_1", 208, 58, True)
    for x, k in ((36, 1), (98, 2), (122, 1), (182, 2)):
        dan(im, f"{P}Flower_Bush_{k}", x, 47, True)
    for x in (24, 192):
        dan(im, P + "Street_Lamp_5", x, 72, True)
    goc = im.copy()
    luu(goc, MGO, "lam-nen")
    a = dem(goc, [(107, 60, 96, 1.0, (1.05, .98, .87)), (24, 40, 46, .9, (1.05, .98, .84)), (192, 40, 46, .9, (1.05, .98, .84)), (107, 100, 120, .9, (1.0, .93, .85))]); den_sang(a, 72, 24, 192); luu(a, MGO, "lam-nen-dem")
    return goc


def ban(w, khan, sau=30, ru=13):
    """bàn dài nhìn 3/4: mặt ván sâu `sau` điểm, khăn rủ trước mặt. khan: bảng đổi màu khăn sọc của quầy hội chợ"""
    _, q = quay_keo("fair-can", w); q = q.crop((0, q.height - ru, w, q.height)); q = doi(q, khan) if khan else q
    van = hinh("e:gs:Table_1").crop((3, 2, 39, 14)); o = Image.new("RGBA", (w, sau + ru + 4))
    for y in range(1, sau):
        for x in range(1, w - 1):
            o.putpixel((x, y), van.getpixel(((x - 1) % 36, (y - 1) % 12)))
    for x in range(1, w - 1):
        o.putpixel((x, 0), INK)
    for y in range(1, sau):
        o.putpixel((0, y), INK); o.putpixel((w - 1, y), INK)
    o.alpha_composite(q, (0, sau))
    for x in (3, 4, 5, w - 6, w - 5, w - 4):                 # chân bàn ló dưới khăn
        for y in range(sau + ru, sau + ru + 4):
            o.putpixel((x, y), INK if x in (3, 5, w - 6, w - 4) or y == sau + ru + 3 else (146, 92, 66, 255))
    return o


def ma(t):
    return tuple(int(t[i:i + 2], 16) for i in (0, 2, 4))


# khăn Tết: cả tấm đỏ, viền dưới sọc đỏ sọc vàng
DO = {ma(a): ma(b) for a, b in (("e2daee", "d23c3c"), ("dbd2eb", "ca3439"), ("d8d0e0", "ca3439"), ("c6bdd5", "b22b35"), ("b2aecb", "9c2531"), ("8b8bab", "8e222e"), ("6c6e85", "7a1c2c"), ("565972", "6a1828"),
                                ("3f78c8", "d23c3c"), ("2a4f8a", "8e222e"), ("f6f2ec", "ffcf57"), ("94566f", "c07a2c"))}
DE_BONG = ((49, "xanh"), (47, "hong"), (44, "dat"))          # bình gốm hai quai trong bộ bảo tàng
G = "e:vu:"


@mg
def tet():
    """Tết: cắm bình bông. Ba màu bình, tám thứ bông với cành lá"""
    for k, (n, _) in enumerate(DE_BONG):
        b = gon(hinh(f"mu:{n}")); assert b.size == (20, 18), b.size; luu(b, LAM, f"tet-de{k}")
        t = b.copy()
        for y in range(6):                                   # miệng bình: cành bông chạy vô sau vành trước
            for x in range(5, 15):
                t.putpixel((x, y), (0, 0, 0, 0))
        luu(t, LAM, f"tet-de{k}-t")
    F = lambda t: Image.open(FEST / f"{t}.png").convert("RGBA"); mau = {}
    for t in ("mai", "dao"):                                 # nhánh cắt từ chậu, bỏ cái chậu với miệng chậu
        c = F("tet-" + t).crop((0, 0, 22, 19))
        for x in range(22):
            if x not in (10, 11):
                c.putpixel((x, 18), (0, 0, 0, 0))
        mau[t] = c
    ds = [mau["mai"], mau["dao"], hinh(G + "Big_Yellow_Flower"), hinh(G + "Big_Red_Flower").crop((0, 0, 9, 17)), hinh(G + "Medium_Sunflower").crop((0, 0, 13, 18)), hinh(G + "Medium_White_Flower").crop((0, 0, 11, 12)), hinh(G + "Big_Pink_Flower").crop((0, 0, 8, 17)), hinh(G + "Big_Sprout_4").crop((0, 0, 11, 16))]
    for i, m in enumerate(ds):
        luu(m, LAM, f"tet-m{i}")
    # cái bàn trong cảnh: thau cúc, thau vạn thọ hai đầu, bình trống chờ cắm
    b = ban(168, DO); o = Image.new("RGBA", (168, 62)); o.alpha_composite(b, (0, 62 - b.height)); y = 62 - b.height
    for h, x, day in ((F("tet-cuc"), 14, 24), (F("tet-van-tho"), 154, 24), (gon(hinh("mu:51")), 34, 14), (gon(hinh("mu:53")), 134, 14), (hinh(G + "Green_Watering_Can_Left_Full"), 132, 29)):
        dan(o, h, x, y + day, True)
    luu(o, MGO, "lam-ban-tet")
    # cái bàn ngoài phố
    n = Image.new("RGBA", (62, 46)); b = ban(44, DO, 14, 8); n.alpha_composite(b, (9, 46 - b.height)); y = 46 - b.height
    dan(n, F("tet-cuc"), 12, 45); dan(n, F("tet-van-tho"), 50, 45)
    v = gon(hinh("mu:51")); t = 31
    for h, dx, dy in ((mau["mai"], 0, 13), (ds[3], -6, 11), (ds[2], 5, 11)):
        dan(n, h, t + dx, y + 11 - dy)
    dan(n, v, t, y + 11); luu(gon(n), FEST, "ban-tet")
    xem = Image.open(MGO / "lam-nen.png").convert("RGBA"); dan(xem, o, 107, 93); s = Image.new("RGBA", (W, 240), (83, 166, 93, 255)); s.paste(xem, (0, 0)); dan(s, gon(n), 40, 190); x = 80
    for i, m in enumerate(ds):
        dan(s, m, x + 8, 190); x += 17
    return s


CUONG = (11, 11, 6, 4, 6, 5, 3, 5)                          # cuống nằm ở cột nào, giống Lam.Do trong LamDo.cs
MAU = {True: ((74, 44, 48), (132, 72, 62)), False: ((28, 92, 76), (76, 170, 48))}


def ghep_binh(de, canh, mieng=13):
    """ghép bình bông y như Lam.Ghep trong LamDo.cs. canh: (thứ mấy, lệch x, chân cành cao y)"""
    o = Image.new("RGBA", (48, 48)); cx, my = 24, 48 - mieng; p = o.load(); H = lambda n: Image.open(LAM / f"tet-{n}.png").convert("RGBA")
    b, t = H(f"de{de}"), H(f"de{de}-t"); o.alpha_composite(b, (cx - b.width // 2, 48 - b.height)); canh = sorted(canh, key=lambda c: -c[2])
    for m, x, y in canh:
        mep, giua = MAU[m < 2]; hx, hy = cx + x, my - y; tx = cx + max(-4, min(4, round(x * .3)))
        for j in range(hy, my + 1):
            q = round(tx + (hx - tx) * ((my - j) / max(1, my - hy)) ** 1.5)
            for i, c in ((-1, mep), (0, giua), (1, mep)):
                p[q + i, j] = c + (255,)
    o.alpha_composite(t, (cx - b.width // 2, 48 - b.height))
    for m, x, y in canh:
        h = H(f"m{m}"); n = CUONG[m]
        if x < 0:
            h = h.transpose(Image.FLIP_LEFT_RIGHT); n = h.width - 1 - n
        o.alpha_composite(h, (max(0, cx + x - n), max(0, my - y - h.height + 1)))
    x0, y0, x1, _ = o.getbbox(); e = max(cx - x0, x1 - cx); return o.crop((cx - e, y0, cx + e, 48))


@mg
def phong():
    """hình bày sẵn của món tự làm (bài thử, mấy chỗ coi hình khi chưa làm)"""
    a = ghep_binh(0, [(0, -9, 14), (0, 9, 16), (2, 0, 8), (4, -8, 3), (3, 9, 4), (7, -14, 5), (7, 14, 7)]); luu(a, PHONG, "room2-le-lam-tet")
    return a


if __name__ == "__main__":
    for ten in sys.argv[1:] or list(MG):
        a = MG[ten](); a.convert("RGB").resize((a.width * 4, a.height * 4), 0).save(ROOT / f"art/work/v23/tam/xem-lam-{ten}.png")

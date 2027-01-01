"""Bản 2.1.2: cảnh của bảy chuyện lễ mới (ChuyenLe.cs, chỉ bản giờ thật). Ghép từ LimeZu Modern Interiors / Exteriors (bắt buộc credit) bằng bộ hàm của make_mg_v22.py, make_mg_le_v23.py.
Ra: art/final/props/cl/*.png, anim/ped-batam-*, anim/ped-baduy-*. Cảnh thường nền 320x180 vẽ 2x; cảnh cận nền 160x90 vẽ 4x (người cũng 4x) nên trong một cảnh chỉ có một cỡ điểm.
Chạy:  python -X utf8 art/src/make_chuyen_le_v24.py [p8|hoa|sn|he|nhac|trai|an|nguoi...]   rồi  python -X utf8 art/work/v21/sync.py"""
import json
import random
import sys

import numpy as np
from PIL import Image

import make_mg_le_v23 as L
import make_mg_v22 as M
import map21
from make_mg_le_v23 import PROPS, bien_tren, doi2, doi_mau, fest, khac, lat_da, loa_to
from make_mg_v22 import INK, ROOT, TOI, cham, co, dan, dem, hinh, o_duong, rut_mai

OUT = ROOT / "art/final/props/cl"
OUT.mkdir(parents=True, exist_ok=True)
AN = map21.ME / "Animated_16x16/Animated_sheets_16x16"
V, B, C, P, X = "e:vu:", "e:bi:21_Beach_16x16_", "e:tr:", "e:tp:", "e:xe:"
CL = {}


def cl(f):
    CL[f.__name__] = f; return f


def luu(im, ten):
    im.save(OUT / (ten + ".png")); print("cl/" + ten, im.size)


def anh(duong):
    return Image.open(ROOT / "art/final" / (duong + ".png")).convert("RGBA")


def gon(im):
    return im.crop(im.getbbox())


def bong_tuong(im, x0, x1, y):
    p = im.load()
    for i in range(max(0, x0), min(im.width, x1)):
        for j in range(y, y + 3):
            q = p[i, j]; p[i, j] = (int(q[0] * .78), int(q[1] * .76), int(q[2] * .84), 255)


# ---------------- người ----------------
@cl
def nguoi():
    """Bà Tám (tóc bạc búi, áo bà ba tím), ba của Duy (áo sơ mi nâu, đội nón lưỡi trai); hai ông bà hồi trẻ chỉ đứng trong tấm hình cũ"""
    s = (ROOT / "art/src/make_guests_v20.py").read_text(encoding="utf-8").split("\n# kind: (")[0]      # chỉ lấy phần hàm, đừng chạy phần ghi file
    ns = {"__file__": str(ROOT / "art/src/make_guests_v20.py"), "__name__": "nap"}; exec(compile(s, "g", "exec"), ns)
    sheet, ped = ns["sheet"], ns["ped"]
    for ten, v in (("batam", (2, 1, "24_04", "09_05", ())), ("baduy", (3, 1, "14_02", "16_04", ("04_Snapback_06",)))):
        ped(ten, sheet(*v))
    xanh()
    return None


@cl
def xanh():
    """ba người văn phòng Giao Lẹ mặc áo xanh của app (ped-gl0..2: từ ped-girl, ped-man, ped-thao), chỉ đổi màu áo từ cổ trở xuống"""
    sang, vua, dam = (98, 208, 184), (27, 154, 139), (15, 90, 88); ao = {"f8f8f8": sang, "ebe4f2": sang, "d8d0e0": vua, "c6bdd5": vua, "b2aecb": vua, "a6b6e9": vua, "c1d2ee": sang, "c87079": sang, "d0847c": sang, "c8a9ac": vua, "d9c8c6": sang, "7b6562": dam}
    import json as J
    for i, k in enumerate(("girl", "man", "thao")):
        for d in ("walk", "walk-down", "walk-side", "idle", "idle-down", "idle-side"):
            vao = ROOT / f"art/final/anim/ped-{k}-{d}"; ra = ROOT / f"art/final/anim/ped-gl{i}-{d}"; ra.mkdir(exist_ok=True)
            for f in vao.iterdir():
                if f.suffix == ".json": (ra / f.name).write_bytes(f.read_bytes()); continue
                if f.suffix != ".png" or not f.stem.startswith("f"): continue
                im = Image.open(f).convert("RGBA"); q = im.load()
                for y in range(13, im.height):
                    for x in range(im.width):
                        m = ao.get("%02x%02x%02x" % q[x, y][:3]) if q[x, y][3] else None
                        if m: q[x, y] = m + (255,)
                im.save(ra / f.name)
    o = Image.new("RGBA", (80, 30), (110, 170, 90, 255)); [dan(o, anh(f"anim/ped-gl{i}-{d}/f0"), 12 + (i * 2 + j) * 13, 28) for i in range(3) for j, d in enumerate(("idle-down", "idle-side"))]; return o


@cl
def tre():
    """ba đứa nhỏ tắm biển với Tít (ped-tre0..2: từ ped-nhoc, ped-be đổi màu áo cho khác nhau)"""
    from collections import Counter
    ra_ = []
    for i, (k, mau) in enumerate((("nhoc", (226, 84, 84)), ("be", (108, 180, 96)), ("nhoc", (246, 196, 72)))):
        goc = anh(f"anim/ped-{k}-idle-down/f0"); da = {(255, 203, 176), (246, 174, 159), (225, 179, 155), (246, 151, 132), (58, 58, 80), (70, 70, 94), (53, 101, 98), (51, 51, 71)}
        dem_ = Counter(goc.getpixel((x, y))[:3] for y in range(12, goc.height) for x in range(goc.width) if goc.getpixel((x, y))[3]); ao = [c for c, _ in dem_.most_common(12) if c not in da and sum(c) > 330]
        for d in ("walk", "walk-down", "walk-side", "idle", "idle-down", "idle-side"):
            vao = ROOT / f"art/final/anim/ped-{k}-{d}"; ra = ROOT / f"art/final/anim/ped-tre{i}-{d}"; ra.mkdir(exist_ok=True)
            for f in vao.iterdir():
                if f.suffix == ".json": (ra / f.name).write_bytes(f.read_bytes()); continue
                if f.suffix != ".png" or not f.stem.startswith("f"): continue
                im = Image.open(f).convert("RGBA"); q = im.load()
                for y in range(11, im.height):
                    for x in range(im.width):
                        c = q[x, y][:3]
                        if q[x, y][3] and c in ao: l = (c[0] * .3 + c[1] * .59 + c[2] * .11) / 215; q[x, y] = tuple(min(255, int(m * (l * .6 + .42))) for m in mau) + (255,)
                im.save(ra / f.name)
        ra_.append(i)
    o = Image.new("RGBA", (90, 30), (110, 170, 90, 255)); [dan(o, anh(f"anim/ped-tre{i}-{d}/f0"), 12 + (i * 2 + j) * 14, 28) for i in range(3) for j, d in enumerate(("idle-down", "idle-side"))]; return o


# ---------------- 8/3: sân dãy trọ ----------------
@cl
def p8():
    """tro-nen: sân dãy trọ buổi chiều. Cửa phòng ở x 52, 148, 244 chân cửa y 86. tro-phoi0..2: dây phơi treo mền, treo đồ, trống. tro-phuy: mấy cái phuy nước. bo-bong: bó bông gói giấy hồng. ly-bong0..2: ly cắm một bông"""
    W, H, G = 320, 180, 86; im = Image.new("RGBA", (W, H), TOI); co(im); gach = map21.M.block_set(304, 672)["full"]; do = rut_mai(anh("buildings/m1-nha-10"), 88)
    for x in range(0, W, 16):
        for y in range(G - 16, H, 16):
            im.alpha_composite(gach, (x, y))
    for x in (13, 109, 205, 301):
        dan(im, do, x + do.width / 2, G); bong_tuong(im, x, x + do.width, G)
    dan(im, do, -35, G)
    for h, x, y in ((M.xe_dung("-wave", 3), 184, 95), (M.xe_dung("", 3), 200, 96), (V + "Bush_Potted_7", 124, 92), (V + "Bush_Potted_4", 28, 92), (P + "Small_Full_Trash_Can", 288, 93), (V + "Bush_Potted_9", 220, 92)):
        dan(im, h, x, y, True)
    luu(im, "tro-nen")
    for i, k in enumerate((3, 5, 1)):
        luu(hinh(P + f"Hanging_Clothes_{k}"), f"tro-phoi{i}")
    luu(hinh(P + "Barrel_3"), "tro-phuy"); luu(hinh("bt:97"), "tro-gio"); luu(hinh("bt:95"), "tro-gio0")
    g = Image.open(M.OUT / "gb-giay-1.png").convert("RGBA"); o = Image.new("RGBA", (g.width + 4, g.height + 8)); o.alpha_composite(g, (2, 8))
    for k, x, y in ((1, 8, 0), (4, 14, 1), (0, 2, 4), (2, 18, 5), (0, 11, 5), (3, 6, 7), (1, 15, 8)):
        h = Image.open(M.OUT / f"gb-hoa-{k}.png").convert("RGBA"); o.alpha_composite(h, (min(x, o.width - h.width), y))
    o = gon(o); hang = list(range(0, 14)) + list(range(15, 25, 2)) + list(range(26, o.height)); q = Image.new("RGBA", (o.width, len(hang)))   # giấy gói bớt dài cho vừa tay ôm
    for i, r in enumerate(hang):
        q.paste(o.crop((0, r, o.width, r + 1)), (0, i))
    luu(q, "bo-bong")
    ly = hinh("kt:264")
    for i, k in enumerate((0, 1, 4)):
        h = Image.open(M.OUT / f"gb-hoa-{k}.png").convert("RGBA"); o = Image.new("RGBA", (11, 20)); q = o.load()
        for y in range(5, 15):
            q[5, y] = (86, 128, 62, 255)
        q[6, 9] = (110, 156, 74, 255); q[4, 11] = (110, 156, 74, 255); o.alpha_composite(h, ((11 - h.width) // 2, 0)); o.alpha_composite(ly, ((11 - ly.width) // 2, 20 - ly.height)); luu(gon(o), f"ly-bong{i}")
    xem = im.copy(); dan(xem, P + "Hanging_Clothes_3", 92, 150); dan(xem, P + "Barrel_3", 228, 152, True); dan(xem, anh("anim/ped-dinga-idle-side/f0"), 180, 118, True); dan(xem, anh("anim/shipper-idle-side/f0"), 150, 140, True)
    dan(xem, Image.open(OUT / "bo-bong.png"), 138, 138); [dan(xem, Image.open(OUT / f"ly-bong{i}.png"), 66 + i * 96, 92) for i in range(3)]; return xem


# ---------------- đường hoa: tấm hình cũ ----------------
@cl
def hoa():
    """hinh-cu: tấm hình trắng đen chụp ở chợ bông Tết 1979 (116 x 84): bà bên trái ngó máy, ông bên phải ngó qua chiếc xe đạp"""
    im = Image.new("RGBA", (116, 84)); co(im); lat_da(im, 52)
    for x in (4, 58, 112):
        dan(im, anh("props/m2-tree-4"), x, 46)
    dan(im, fest("stall-p8"), 22, 54, True); dan(im, fest("tet-dao"), 62, 54, True); dan(im, fest("tet-mai"), 46, 54, True)
    for i, x in enumerate((72, 84, 96)):
        dan(im, fest(f"kl-p8-xo{i}"), x, 54, True)
    dan(im, Image.open(M.OUT / "bicycle.png").convert("RGBA"), 100, 72, True)
    s = (ROOT / "art/src/make_guests_v20.py").read_text(encoding="utf-8").split("\ndef save_set(")[0]; ns = {"__file__": str(ROOT / "art/src/make_guests_v20.py")}; exec(compile(s, "g", "exec"), ns)
    ba, ong = ns["sheet"](2, 1, "24_04", "09_07"), ns["sheet"](2, 1, "11_02", "02_01")
    dan(im, gon(ns["cell"](ba, 1, 18)), 42, 74, True); dan(im, gon(ns["cell"](ong, 1, 0)), 70, 74, True)
    a = np.asarray(im).astype(float); g = a[..., 0] * .3 + a[..., 1] * .59 + a[..., 2] * .11; g = np.clip((g - 118) * 1.12 + 132, 20, 250)      # ngả vàng, mép tối như hình để lâu
    Y, X_ = np.mgrid[0:84, 0:116]; r = np.sqrt(((X_ - 58) / 66) ** 2 + ((Y - 42) / 50) ** 2); g = g * (1 - np.clip(r - .72, 0, 1) * .8); g = np.round(g / 14) * 14
    o = np.zeros(a.shape, np.uint8); o[..., 0] = np.clip(g * 1.0 + 6, 0, 255); o[..., 1] = np.clip(g * .94 + 4, 0, 255); o[..., 2] = np.clip(g * .80, 0, 255); o[..., 3] = 255
    hinh_cu = Image.fromarray(o); luu(hinh_cu, "hinh-cu"); return hinh_cu


# ---------------- sinh nhật: chở Long ôm hộp bánh ----------------
def xe_khong_thung(mau=""):
    """xe máy nhìn ngang (hướng đông) bỏ thùng hàng, với phần người lái tách riêng"""
    f = lambda t: anh(f"anim/shipper-bike{mau}-moto{t}").crop((0, 0, 56, 48)); xe, nguoi_lai = f("-empty"), khac(f(""), f("-empty")); q = xe.load()
    for y in range(48):                                      # thùng hàng màu xanh ngọc nằm sau yên
        for x in range(0, 24):
            if y < 22 and q[x, y][3]:
                q[x, y] = (0, 0, 0, 0)
    return xe, nguoi_lai


@cl
def sn():
    """pho-nen(-dem): khúc phố chạy ngang, lặp được, 512x90, vẽ 4x. xe-ba0..1: mình chở Long (chưa có hộp bánh); xe-long: xe của Long cán đinh; banh0..8: hộp bánh nghiêng từ trái qua phải; o-ga: ổ gà; quan-nuoc: quán nước ven đường"""
    W, LE = 512, 60; R = random.Random(7); im = Image.new("RGBA", (W, 90), TOI); le, bn = o_duong("sidewalk-grey"), o_duong("edge-s"); A = [o_duong(f"road-{i}") for i in range(4)]
    for x in range(0, W, 16):
        for y in (LE - 48, LE - 32):
            im.paste(le, (x, y))
        im.paste(bn, (x, LE - 16))
        for y in range(LE, 90, 16):
            im.paste(R.choice(A), (x, y))
    x = 0
    for ten in ("m2-q-pho", "m2-shop-9", "m2-q-tea", "m1-nha-6", "m2-q-flower"):
        h = anh("buildings/" + ten); y = 38 - h.height; im.alpha_composite(h.crop((0, max(0, -y), min(h.width, W - x), h.height)), (x, max(0, y))); bong_tuong(im, x, x + h.width, 38); x += h.width + 2
        print("  ", ten, h.size, "toi", x)
    for h, x0, y in ((P + "Street_Lamp_5", 100, 48), (P + "Street_Lamp_5", 356, 48), (V + "Bush_Potted_7", 210, 44), (P + "Small_Closed_Trash_Can", 330, 44), (X + "Street_Food_Table_6", 150, 50), (V + "Bush_Potted_4", 470, 44)):
        dan(im, h, x0, y, True)
    luu(im, "pho-nen"); d = dem(im, [(100, 30, 60, 1, (1.1, .96, .74)), (356, 30, 60, 1, (1.1, .96, .74)), (228, 26, 60, .9, (1.08, .95, .76)), (40, 26, 52, .9, (1.08, .95, .76)), (470, 26, 52, .9, (1.08, .95, .76)), (160, 26, 46, .8, (1.08, .95, .76))], (.52, .48, .66))
    M.kinh_sang(d, im, (0, 8, W, 36)); luu(d, "pho-nen-dem")
    xe, lai = xe_khong_thung(); long_ = anh("anim/ped-long-sit-side/f0"); ra = []
    for f in range(2):
        o = Image.new("RGBA", (56, 48)); o.alpha_composite(xe); t = long_.crop((0, 0, 16, long_.height - 5)); o.alpha_composite(t, (9, 27 - t.height - f)); o.alpha_composite(lai, (4, 0) if f == 0 else (4, 0)); ra.append(o); luu(o, f"xe-ba{f}")
    hang = doi_mau(anh("anim/shipper-bike-wave-moto-empty").crop((0, 0, 56, 48)), {"62d0b9": "ffb45e", "1b9a8c": "ef7f2e", "0f5a5a": "b4501e"}); luu(hang, "xe-long")
    hop = hinh("by:7"); to = Image.new("RGBA", (14, 12))   # hộp bánh giấy trắng cột nơ: nới hộp quà trắng của LimeZu cho rộng bằng ổ bánh
    for x in range(14):
        sx = x if x < 4 else 4 if x < 6 else x - 2 if x < 9 else hop.width - 1 - (13 - x) if 13 - x < 3 else 5
        for y in range(min(12, hop.height)):
            to.putpixel((x, y + 12 - min(12, hop.height)), hop.getpixel((min(hop.width - 1, max(0, sx)), y)))
    for i, g in enumerate((-34, -25, -17, -8, 0, 8, 17, 25, 34)):
        k = Image.new("RGBA", (22 * 8, 20 * 8)); k.paste(to.resize((14 * 8, 12 * 8), 0), (4 * 8, 7 * 8)); k = k.rotate(-g, Image.NEAREST, center=(11 * 8, 19 * 8)); luu(k.resize((22, 20), Image.NEAREST), f"banh{i}")
    luu(hinh(P + "Holes_9"), "o-ga"); luu(hinh("by:9"), "banh-kem")
    xem = im.crop((0, 0, 320, 90)); dan(xem, ra[0], 60, 92); dan(xem, Image.open(OUT / "banh4.png"), 62, 76); dan(xem, hang, 130, 92); dan(xem, Image.open(OUT / "o-ga.png"), 200, 84); return doi2(xem)


# ---------------- đón hè: vùi cát ----------------
@cl
def he():
    """cat-nen: bãi cát cận cảnh 160x90 vẽ 4x. cat-dap0..4: lớp cát đắp lên người (lấy tấm mền trên người nằm ngủ của mình, đổi màu cát). cat-dai0..3: lâu đài đắp dần. cong0..9: con còng đi. dep0..4: năm đôi dép"""
    def ve(im):
        dan(im, hinh(B + "Yellow_Beach_Umbrella_Opened"), 140, 70); dan(im, hinh(B + "Purple_Beach_Towel_1"), 141, 82)
        for k, x, y in (("Yellow_Big_Starfish", 14, 46), ("Pink_Shell_1_Vers_1", 118, 42), ("Gold_Shell_1_Vers_1", 30, 84)):
            dan(im, hinh(B + k), x, y)
    nen, song = bien_tren(160, 90, 24, ve, 30); luu(nen, "cat-nen"); luu(song, "cat-bien")
    ngu = anh("anim/shipper-ngu0/f0").crop((8, 18, 24, 40)); CAT = [(150, 104, 66), (206, 150, 92), (222, 176, 110), (235, 199, 126), (246, 217, 150)]      # viền, tối, vừa, sáng, rìa sáng
    def doi(p):                                              # mền xanh thành cát
        t = p[0] * .3 + p[1] * .59 + p[2] * .11; return CAT[0] if t < 72 else CAT[1] if t < 98 else CAT[2] if t < 128 else CAT[3]
    rong = 26; men = Image.new("RGBA", (rong, 22)); q = men.load()
    for y in range(22):
        for x in range(rong):
            sx = x if x < 6 else 15 - (rong - 1 - x) if rong - 1 - x < 6 else 6 + (x - 6) % 4
            r = ngu.getpixel((sx, y))
            if r[3]:
                q[x, y] = doi(r) + (255,)
    R = random.Random(5)
    for cao in range(1, 6):                                  # lớp i: cát phủ từ chân lên tới ngang hàng nào
        h = (7, 11, 15, 19, 22)[cao - 1]; o = Image.new("RGBA", (rong, 22)); o.alpha_composite(men.crop((0, 22 - h, rong, 22)), (0, 22 - h)); k = o.load()
        for x in range(rong):                                # mép trên lồi lõm với viền đậm, rìa sáng
            top = 22 - h + (2 if x in (0, rong - 1) else 1 if x in (1, 2, rong - 3, rong - 2) else 0) + (R.random() < .3)
            for y in range(22 - h, top):
                k[x, y] = (0, 0, 0, 0)
            if k[x, top][3]:
                k[x, top] = CAT[0] + (255,)
                if top + 1 < 22:
                    k[x, top + 1] = CAT[4] + (255,)
        for _ in range(h):                                   # hột cát lấm tấm
            x, y = R.randrange(3, rong - 3), R.randrange(22 - h + 2, 21); k[x, y] = CAT[R.choice((1, 4))] + (255,)
        luu(o, f"cat-dap{cao - 1}")
    nut = Image.new("RGBA", (11, 9)); z = nut.load()          # vết nứt trên lớp cát
    for x, y in ((0, 2), (1, 3), (2, 3), (3, 4), (4, 3), (5, 4), (6, 5), (7, 5), (8, 6), (9, 6), (10, 7), (4, 5), (4, 6), (3, 7), (7, 4), (8, 3), (8, 2), (9, 1)):
        z[x, y] = (120, 78, 54, 255)
    luu(nut, "cat-nut")
    dung = gon(anh("anim/shipper-idle-down/f0")); chan = dung.crop((0, dung.height - 4, dung.width, dung.height)); k = chan.load()
    for y in range(chan.height):                             # cởi giày: bàn chân với mấy ngón
        for x in range(chan.width):
            if k[x, y][3] and k[x, y][:3] not in ((58, 58, 80), (70, 70, 94)):
                k[x, y] = (255, 203, 176, 255) if y < 3 else (246, 174, 159, 255)
    luu(gon(chan), "cat-chan"); luu(dung, "xem-dung")
    for i, t in enumerate(("Sand_Castle_Vers_1_Tower_1", "Sand_Castle_Vers_1_Tower_2", "Sand_Castle_2_Vers_1", "Sand_Castle_Red_Flag_Vers_1")):
        luu(hinh(B + t), f"cat-dai{i}")
    d = anh("props/hap/dep"); a = np.asarray(d).astype(float); sang = (a[..., 0] * .3 + a[..., 1] * .59 + a[..., 2] * .11) / 190
    for i, m in enumerate(((226, 84, 84), (74, 140, 214), (246, 196, 72), (108, 180, 96), (236, 138, 178))):      # năm đôi năm màu
        o = a.copy(); ngoai = sang < .42
        for c in range(3):
            o[..., c] = np.where(ngoai, a[..., c], np.clip(m[c] * (sang * .62 + .45), 0, 255))
        luu(gon(Image.fromarray(o.astype(np.uint8))), f"dep{i}")
    cr = Image.open(AN / "Crabs_16x16.png").convert("RGBA")
    k = [cr.crop((i * 32, 0, i * 32 + 32, 16)) for i in range(10)]; b = (min(q.getbbox()[0] for q in k), min(q.getbbox()[1] for q in k), max(q.getbbox()[2] for q in k), max(q.getbbox()[3] for q in k))
    for i, q in enumerate(k):
        luu(q.crop(b), f"cong{i}")
    xem = nen.copy(); dan(xem, dung, 80, 74); xem.alpha_composite(Image.open(OUT / "cat-dap4.png"), (67, 56)); dan(xem, Image.open(OUT / "cat-dai3.png"), 80, 74); [dan(xem, Image.open(OUT / f"dep{i}.png"), 20 + i * 14, 62) for i in range(5)]
    dan(xem, Image.open(OUT / "cong0.png"), 110, 60); dan(xem, anh("anim/ped-tit-idle-side/f0"), 50, 76); return doi2(xem)


# ---------------- âm nhạc ----------------
@cl
def nhac():
    """nhac-ngoai(-dem): bên hông sân khấu, có chiếc xe tải trắng đậu dưới tán cây. nhac-sau(-dem): phía sau màn LED, thùng đồ với loa. to-giay: tờ giấy gấp tư"""
    im = Image.new("RGBA", (320, 180)); co(im); lat_da(im, 118)
    for x, y, k in ((16, 64, 4), (196, 62, 3), (236, 60, 4), (276, 62, 3), (312, 60, 4), (160, 60, 4)):
        dan(im, anh(f"props/m2-tree-{k}"), x, y)
    san = Image.open(M.OUT / "ht-nen.png").convert("RGBA").crop((178, 0, 292, 148)); k = khac(san, L_co(114, 148)); im.alpha_composite(k, (0, 0))
    xe = anh("vehicles/lz/truck-1-2"); dan(im, xe, 262, 116, True); dan(im, P + "Street_Lamp_5", 186, 122, True); dan(im, loa_to(), 128, 150); dan(im, V + "Bush_23", 312, 120)
    luu(im, "nhac-ngoai"); luu(dem(im, [(60, 100, 90, 1, (1.06, .92, .98)), (186, 92, 62, 1, (1.1, .96, .74)), (128, 140, 50, .7, (1.06, .96, .86)), (262, 110, 46, .5, (1.0, .95, .86))], (.48, .46, .68)), "nhac-ngoai-dem"); a = im.copy()
    im = Image.new("RGBA", (320, 180)); co(im); lat_da(im, 126)
    for x, y, k in ((14, 70, 4), (304, 70, 3), (40, 62, 3), (284, 60, 4)):
        dan(im, anh(f"props/m2-tree-{k}"), x, y)
    p = im.load()
    for y in range(12, 96):                                  # lưng màn LED: khung sắt với mấy tấm lưng xám
        for x in range(64, 256):
            u, v = (x - 64) % 32, (y - 12) % 28; p[x, y] = INK if x in (64, 255) or y in (12, 95) else (70, 68, 92, 255) if u in (0, 31) or v in (0, 27) else (96, 94, 122, 255) if v == 1 or u == 1 else (84, 82, 108, 255)
    for x in range(64, 256, 32):
        for y in range(12, 95, 28):
            for i in range(10, 22):
                for j in (10, 13, 16):
                    p[x + i, y + j] = (58, 56, 78, 255)
    q = lambda k: hinh(B + k); tru = q("Stage_Structure_Left").crop((0, 0, 14, 136))
    for x in (50, 256):
        im.alpha_composite(tru.crop((0, 0, 14, 118)), (x, 4))
    for i in range(12):
        im.alpha_composite(q(f"Stage_Structure_Middle_Modular_{i % 2 + 1}"), (64 + i * 16, 2))
    for h, x, y in ((q("Big_Loudspeaker_Sand") if False else loa_to(), 90, 122), ("e:gs:Box_9", 236, 122), (q("Stage_Tool_1"), 146, 118), (q("Stage_Tool_3"), 190, 120), (q("Mixer"), 276, 130), ("e:tr:Cut_Wood_Bench_2", 36, 132), (fest("nhac-loa"), 116, 122)):
        dan(im, h, x, y, True)
    luu(im, "nhac-sau"); luu(dem(im, [(160, 120, 110, 1, (1.05, .95, .86)), (64, 60, 46, .5, (1.1, .86, .98)), (256, 60, 46, .5, (.94, .92, 1.1))], (.48, .46, .68)), "nhac-sau-dem")
    giay = cham(["kkkkkkkkk", "kwwwlwwwk", "kwwwlwwwk", "kwwwlwwwk", "klllglllk", "kwwwlwwwk", "kwwwlwwwk", "kkkkkkkkk"], {"k": "3a3a50", "w": "f8f8f8", "l": "d8d8e4", "g": "c0c0d0"}); luu(giay, "to-giay")
    nc = Image.open(M.OUT / "chai-nuoc.png").convert("RGBA"); print("  chai", nc.size); bich = Image.new("RGBA", (nc.width * 2 + 3, nc.height + 3)); bich.alpha_composite(nc, (0, 0)); bich.alpha_composite(nc, (nc.width + 3, 0)); bich.alpha_composite(nc, (nc.width // 2 + 1, 3)); luu(bich, "bich-nuoc")
    o = Image.new("RGBA", (648, 180)); o.paste(a, (0, 0)); o.paste(im, (328, 0)); return o


def L_co(w, h):
    """mảng cỏ trơn cùng gốc với nền ht-nen để tách riêng sân khấu"""
    im = Image.new("RGBA", (320, 180)); co(im); return im.crop((178, 0, 178 + w, h))


# ---------------- cắm trại ----------------
@cl
def trai():
    """trai-nen(-dem): bờ Hồ Trăng Rằm, trại bên trái, cầu ván bên phải chạy ra hồ (giữa cầu x 250, đầu cầu y 30, chân cầu y 104). ngu-chung: hai đứa ngủ đắp chung cái áo khoác"""
    im = Image.new("RGBA", (320, 180)); co(im); ho = anh("props/m7-lake"); y = 12
    for x0, rong, a, b in ((146, 12, 0, 13), (98, 24, 14, 26), (100, 24, 40, 47), (100, 24, 40, 47), (146, 12, 70, 97), ):
        lat = ho.crop((x0, a, x0 + rong, b))
        for i in range(320 // rong + 1):
            im.alpha_composite(lat if i % 2 else lat.transpose(Image.FLIP_LEFT_RIGHT), (i * rong, y)) if i * rong < 320 else None
        y += b - a
    print("  bo gan", y); sen = ho.crop((63, 16, 80, 32)); p = sen.load()
    for j in range(sen.height):
        for i in range(sen.width):
            if p[i, j][1] < p[i, j][2] + 12:
                p[i, j] = (0, 0, 0, 0)
    for x, yy in ((40, 34), (150, 46), (196, 30), (292, 50)):
        im.alpha_composite(sen, (x, yy))
    for i, x in enumerate(range(4, 330, 18)):
        dan(im, anh(f"props/m2-tree-{4 if i % 3 else 3}"), x, 15 - i % 2 * 2)
    cau = ho.crop((96, 60, 128, 100)); o = Image.new("RGBA", (32, 72))
    for j in range(72):
        o.paste(cau.crop((0, j % 32, 32, j % 32 + 1)), (0, j))
    im.alpha_composite(o, (234, 30)); q = im.load()
    for x in range(234, 266):                                # mép cầu: đầu ván với bóng xuống nước
        for j, k in ((30, .7), (101, .8)):
            c = q[x, j]; q[x, j] = tuple(int(v * k) for v in c[:3]) + (255,)
    for h, x, yy in ((C + "Tent_2", 38, 138), (C + "Tent_1", 130, 132), (C + "Rock_1", 206, 112), (C + "Mushrooms_1", 292, 128), (C + "Lantern_4", 214, 108), (C + "Cut_Wood_Bench_2", 84, 168), (C + "Cut_Wood_2", 176, 136), (fest("kl-trai-noi"), 156, 150)):
        dan(im, h, x, yy, True)
    luu(im, "trai-nen"); luu(dem(im, [(92, 142, 96, 1, (1.14, .92, .70)), (214, 100, 44, .9, (1.08, .95, .75)), (250, 40, 40, .6, (.95, 1, 1.1))], (.42, .42, .66)), "trai-nen-dem")
    a, b = gon(anh("anim/ped-bena-idle-down/f0")).crop((0, 0, 16, 15)), gon(anh("anim/ped-be-idle-down/f0")).crop((0, 0, 16, 15)); men = anh("anim/shipper-ngu0/f0").crop((8, 18, 24, 40)); o = Image.new("RGBA", (34, 34)); f = Image.new("RGBA", (34, 20)); q = f.load()
    for h, x in ((a, 1), (b, 17)):
        for j in range(h.height):                            # nhắm mắt: hai chấm mắt thành nét ngang
            for i in range(h.width):
                pass
        o.alpha_composite(h, (x, 0))
    do = {True: None}
    for j in range(20):
        for i in range(34):
            r = men.getpixel((i if i < 6 else 15 - (33 - i) if 33 - i < 6 else 6 + (i - 6) % 4, j if j < 14 else j + 2))
            if r[3]:
                t = r[0] * .3 + r[1] * .59 + r[2] * .11; q[i, j] = ((58, 58, 80) if t < 72 else (150, 58, 66) if t < 98 else (190, 78, 76) if t < 128 else (214, 102, 90)) + (255,)
    o.alpha_composite(f, (0, 13)); luu(o, "ngu-chung"); luu(hinh(C + "Campfire_1") if False else anh("props/m7-campfire").crop((0, 0, 16, 32)), "xem-lua")
    return im


# ---------------- ẩm thực ----------------
@cl
def an():
    """an-nen(-dem): dãy ba xe đồ ăn: lò nướng của cô Út (x 54), xe bánh xèo của Dì Tám (x 160), xe hủ tiếu của Anh Bảy (x 262), người bán đứng sau xe chân y 92. thung-phieu. ban-dem: mặt bàn gỗ cận cảnh 160x90. phieu-<0..2><d>: lá phiếu có hình món (d là lá dính dơ). mon0..2: xiên nướng, bánh xèo, tô hủ tiếu"""
    im = Image.new("RGBA", (320, 180)); co(im); lat_da(im, 90)
    for x, k in ((6, 4), (106, 3), (212, 4), (314, 3), (56, 4), (162, 3), (266, 4)):
        dan(im, anh(f"props/m2-tree-{k}"), x, 72 if k == 4 else 66)
    dan(im, fest("an-thung"), 22, 92, True); dan(im, fest("an-chum"), 104, 92, True); dan(im, fest("an-gio"), 210, 92, True); dan(im, fest("an-thung"), 306, 92, True); goc = im.copy()
    day = fest("an-string")
    for x in range(0, 340, day.width - 2):
        dan(im, day, x + 20, 34)
    luu(im, "an-nen"); luu(dem(im, [(54, 96, 76, 1, (1.1, .96, .76)), (160, 96, 76, 1, (1.1, .96, .76)), (262, 96, 76, 1, (1.1, .96, .76)), (160, 150, 130, .5, (1.04, .95, .82))], (.50, .47, .66)), "an-nen-dem")
    hop = hinh("e:gs:Box_2").copy(); t = Image.new("RGBA", (14, 9)); z = t.load()
    for y in range(9):
        for x in range(14):
            z[x, y] = (58, 58, 80, 255) if x in (0, 13) or y in (0, 8) else (248, 248, 248, 255)
    for x in range(3, 11):
        z[x, 3] = (150, 150, 170, 255); z[x, 5] = (150, 150, 170, 255)
    hop.alpha_composite(t, ((hop.width - 14) // 2, hop.height - 12)); k = hop.load()
    for x in range(hop.width // 2 - 4, hop.width // 2 + 4):
        k[x, 3] = (58, 58, 80, 255); k[x, 4] = (58, 58, 80, 255)
    luu(hop, "thung-phieu")
    xien = Image.open(M.OUT / "nx-xien-vang.png").convert("RGBA"); mon = [xien, hinh("kt:386"), hinh("kt:387")]; print("  mon", [m.size for m in mon]); [luu(m, f"mon{i}") for i, m in enumerate(mon)]
    go = hinh("kt:341") if hinh("kt:341").width == 16 else hinh("kt:340"); ban = Image.new("RGBA", (160, 90)); nen = go.crop((1, 1, go.width - 1, go.height - 1)); print("  go", go.size)
    for y in range(0, 90, nen.height):
        for x in range(0, 160, nen.width):
            ban.paste(nen, (x, y))
    luu(ban, "ban-dem")
    for i, m in enumerate(mon):
        for d in (0, 1):
            o = Image.new("RGBA", (22, 22)); z = o.load()
            for y in range(22):
                for x in range(22):
                    v = min(x, y, 21 - x, 21 - y); z[x, y] = (0, 0, 0, 0) if (x in (0, 21) and y in (0, 21)) else (58, 58, 80, 255) if v == 0 else (226, 222, 232, 255) if v == 1 and (x == 20 or y == 20) else (252, 250, 244, 255)
            o.alpha_composite(m, ((22 - m.width) // 2, (22 - m.height) // 2))
            if d:                                            # lá cho xiên dính nước lèo, lá cho bánh xèo dính bụi than, lá cho hủ tiếu dính bột nghệ
                c, c2 = (((206, 150, 84, 255), (184, 124, 66, 255)), ((86, 80, 92, 255), (58, 54, 66, 255)), ((246, 198, 52, 255), (222, 160, 30, 255)))[i]; R = random.Random(i + 3)
                for ox, oy, r in ((5, 16, 3), (16, 5, 2), (9, 18, 2)):
                    for y in range(-r, r + 1):
                        for x in range(-r, r + 1):
                            if x * x + y * y <= r * r + 1 and 1 < ox + x < 20 and 1 < oy + y < 20 and R.random() < .86:
                                z[ox + x, oy + y] = c2 if x * x + y * y >= r * r else c
            luu(o, f"phieu-{i}{'d' if d else ''}")
    xem = im.copy()
    dan(xem, anh("anim/ped-ut-idle-down/f0"), 54, 88); dan(xem, fest("kl-an-lo0"), 54, 104, True); dan(xem, anh("anim/ped-nonla-idle-down/f0"), 150, 88); dan(xem, fest("kl-an-xe0"), 160, 108, True); dan(xem, anh("anim/ped-man-idle-down/f0"), 252, 88); dan(xem, fest("kl-an-xe1"), 262, 108, True); dan(xem, Image.open(OUT / "thung-phieu.png"), 108, 130, True); return xem


# ---------------- món để dành trong phòng (LeChuyen.cs) ----------------
@cl
def ky():
    """bảy món để dành, mỗi chuyện một món: props/room2-le-ky-<lễ>. Món treo tường thì lồng khung y như hình thưởng đủ sổ (make_le_khu_v23.khung)"""
    import make_le_khu_v23 as K
    R = {}
    def ra(ten, im):
        im = gon(im); im.save(ROOT / f"art/final/props/room2-le-ky-{ten}.png"); R[ten] = im; print("room2-le-ky-" + ten, im.size)
    def giay(im, le=3):                                       # dán tờ giấy lên nền kem rồi lồng khung
        o = Image.new("RGBA", (im.width + le * 2, im.height + le * 2), (236, 222, 196, 255)); o.alpha_composite(im, (le, le)); return K.khung(o)
    mo = lambda t: Image.open(OUT / (t + ".png")).convert("RGBA")
    ra("p8", mo("ly-bong0"))
    # hai ông bà ở cổng bông, bây giờ có màu
    n = Image.open(ROOT / "art/final/props/mg/ch-nen.png").convert("RGBA"); dan(n, anh("anim/ped-batam-idle-down/f0"), 151, 123); dan(n, anh("anim/ped-ongtam-idle-down/f0"), 170, 123); ra("hoa", K.khung(n.crop((140, 100, 180, 123))))
    n = Image.open(ROOT / "art/final/props/mg/bk-nen.png").convert("RGBA").resize((160, 90), 0)
    for a, x in (("shipper", 62), ("ped-long", 82)):
        dan(n, anh(f"anim/{a}-{'idle-down' if a != 'shipper' else 'idle-down'}/f0"), x, 64)
    dan(n, mo("banh-kem"), 72, 70); ra("sn", K.khung(n.crop((52, 42, 92, 65))))
    # chiếc dép lẻ: màu tím, không trùng đôi nào trong năm đôi của tụi nhỏ
    d = mo("dep1"); a = np.asarray(d.crop((0, 0, d.width // 2, d.height))).copy()
    m = a[..., 2].astype(int) > a[..., 0].astype(int) + 30; a[..., 0][m] = np.clip(a[..., 2][m].astype(int) * .72, 0, 255); a[..., 1][m] = np.clip(a[..., 1][m].astype(int) * .55, 0, 255); ra("he", Image.fromarray(a))
    ra("nhac", giay(mo("to-giay")))
    q = Image.new("RGBA", (12, 24)); ly = gon(mo("ly-bong0").crop((0, 11, 8, 20))); keo = Image.open(ROOT / "art/final/props/mg/kd-keo-2.png").convert("RGBA")      # que kẹo dẻo nướng cắm trong ly
    for y in range(5, 20):
        q.putpixel((5, y), (150, 96, 52, 255)); q.putpixel((6, y), (110, 66, 40, 255))
    dan(q, ly, 6, 24); dan(q, keo, 6, 8); ra("trai", q)
    k = Image.new("RGBA", (9, 16)); [k.putpixel((4, y), (150, 96, 52, 255)) for y in range(6, 16)]; dan(k, keo, 4, 8); luu(k, "keo-que")
    ra("an", mo("thung-phieu"))
    luu(cham(["....kkkkkkk...", "..kkhhhhhsskk.", ".khhnnnhhssssk", "khhnnnnhhssssk", "khhnnnnhhsssdk", "khhhnnhhsssddk", ".khhhhhsssddk.", "..kkssssdddk..", "....kkkkkkk..."], {"k": "3a3a50", "h": "ffcbb0", "n": "ffe6d6", "s": "f6ae9f", "d": "d98f84"}), "ngon-tay")   # ngón cái của Long che góc hình
    x = Image.new("RGBA", (200, 60), (150, 120, 100, 255)); u = 4
    for im in R.values():
        x.alpha_composite(im, (u, 56 - im.height)); u += im.width + 6
    return x


if __name__ == "__main__":
    T = ROOT / "art/work/v23/tam"
    for ten in sys.argv[1:] or list(CL):
        x = CL[ten]()
        if x is not None:
            x.resize((x.width * 3, x.height * 3), 0).save(T / f"cl-{ten}.png")

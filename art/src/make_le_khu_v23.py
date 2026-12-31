"""Khu chơi riêng của mỗi lễ (LeKhu.cs, chỉ bản giờ thật): ô trong sổ lễ (props/so/<lễ>-<số>), món thưởng đủ sổ (props/room2-le-so-<lễ>), đồ dựng ngoài khu lễ (fest/kl-*).
Ghép từ LimeZu Modern Interiors / Exteriors (bắt buộc credit), không vẽ tay.
Chạy:  python -X utf8 art/src/make_le_khu_v23.py [trai an ...] [xem]   rồi  python -X utf8 art/work/v21/sync.py"""
import json
import sys

from PIL import Image, ImageDraw

from make_le_bo_v23 import FEST, PHONG, gon, khong_bong, nen, xep
from make_mg_v22 import ROOT, hinh

SO = PHONG / "so"
RA = {}


def o_so(le, *ds):
    """icon ô sổ lễ, lọt trong 34 x 34: mỗi món một mã hình, hoặc ảnh"""
    SO.mkdir(exist_ok=True)
    for i, k in enumerate(ds):
        im = khong_bong((hinh(k) if isinstance(k, str) else k).convert("RGBA"))
        assert im.width <= 34 and im.height <= 34, (le, i, im.size)
        im.save(SO / f"{le}-{i}.png"); RA[f"so-{le}-{i}"] = im


def nguoi(ten, dang="idle-down", lat=False):
    im = Image.open(ROOT / f"art/final/anim/{ten if ten == 'shipper' else 'ped-' + ten}-{dang}/f0.png").convert("RGBA"); im = im.crop(im.getbbox())
    return im.transpose(Image.FLIP_LEFT_RIGHT) if lat else im


def dat(nen, h, x, y, lat=False):
    """dán hình h, giữa đáy ở (x, y); lọt ra ngoài thì cắt"""
    im = (hinh(h) if isinstance(h, str) else Image.open(h) if hasattr(h, "exists") else h).convert("RGBA"); im = im.transpose(Image.FLIP_LEFT_RIGHT) if lat else im
    a, b = round(x - im.width / 2), y - im.height; q = Image.new("RGBA", nen.size); q.paste(im, (a, b)); nen.alpha_composite(q)


def co(im, y0=0):
    """lát cỏ công viên từ hàng y0 trở xuống"""
    o = Image.open(ROOT / "art/final/tiles/tiles-park.png").convert("RGBA")
    for y in range(y0, im.height, 16):
        for x in range(0, im.width, 16):
            k = (x * 3 + y * 5) // 16 % 4 * 16; im.paste(o.crop((k, 0, k + 16, 16)), (x, y))


# khung gỗ như mấy tấm hình đang treo trong phòng (room2-poster): viền đậm, gỗ cam sáng trên tối dưới
V, G1, G2, G3 = (60, 48, 74, 255), (232, 168, 92, 255), (214, 140, 78, 255), (150, 84, 62, 255)
def khung(im):
    w, h = im.width + 6, im.height + 6; o = Image.new("RGBA", (w, h), V); d = ImageDraw.Draw(o)
    d.rectangle((1, 1, w - 2, h - 2), fill=G2); d.line((1, 1, w - 2, 1), fill=G1); d.line((1, h - 2, w - 2, h - 2), fill=G3); d.rectangle((2, 2, w - 3, h - 3), fill=V); o.paste(im, (3, 3)); return o


def thuong(le, ve):
    """tấm hình chụp chung, thưởng khi đủ sổ. Vẽ trên lòng 40 x 28 rồi bỏ 5 hàng trên: cả khung 46 x 29, vách phòng mới thuê chỉ vừa cỡ đó"""
    im = Image.new("RGBA", (40, 28), (110, 170, 90, 255)); ve(im); im = khung(im.convert("RGB").convert("RGBA").crop((0, 5, 40, 28))); im.save(PHONG / f"room2-le-so-{le}.png"); RA["thuong-" + le] = im


def ngoai(ten, im):
    im = khong_bong(im.convert("RGBA")); im = im.crop(im.getbbox()); im.save(FEST / f"kl-{ten}.png"); RA["kl-" + ten] = im


# ---------- dùng chung cho mấy lễ ở công viên thị trấn ----------
def fest(k):
    return Image.open(FEST / f"{k}.png").convert("RGBA")


def lam(le, *ds, w=30, h=26):
    """món tự làm xếp gọn trong ô sổ: mỗi miếng (số, x giữa, y chân)"""
    o = Image.new("RGBA", (w, h))
    for k, x, y in ds:
        dat(o, PHONG / f"lam/{le}-{k}.png", x, y)
    return o.crop(o.getbbox())


def don():
    """thùng hàng sau xe (đơn lễ)"""
    x, y, w, h = json.loads((ROOT / "art/final/icons/items-32.json").read_text(encoding="utf8"))["icons"]["box"]
    im = Image.open(ROOT / "art/final/icons/items-32.png").convert("RGBA").crop((x, y, x + w, y + h)); return im.crop(im.getbbox())


TANG, TRO = "by:1", "xm:84"


def doi_mau(im, bang):
    h = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4)); b = {h(a): h(c) for a, c in bang.items()}; o = im.convert("RGBA").copy(); p = o.load()
    for y in range(o.height):
        for x in range(o.width):
            q = p[x, y]
            if q[3] and q[:3] in b:
                p[x, y] = b[q[:3]] + (q[3],)
    return o


def xe(mau, *do):
    """xe bán đồ ăn: cái xe kẹo LimeZu đổi màu mái (nền, bóng, bóng đậm, sáng, viền), đồ bày trên mặt quầy (mã, x giữa, y chân)"""
    o = doi_mau(hinh("e:tp:Candies_Cart_1"), dict(zip(("eea5b8", "e88dad", "d6779d", "f8c7cf", "94566f"), mau)))
    for h, x, y in do:
        dat(o, h, x, y)
    return o


def rieng(a, b):
    """mấy điểm của a khác b: lấy riêng món đồ đặt trên nền"""
    a, b = hinh(a).convert("RGBA"), hinh(b).convert("RGBA"); o = Image.new("RGBA", a.size); p = o.load()
    for y in range(min(a.height, b.height)):
        for x in range(a.width):
            q = a.getpixel((x, y))
            if q[3] and (x >= b.width or q != b.getpixel((x, y))):
                p[x, y] = q
    return o.crop(o.getbbox())


def an():
    """lễ ẩm thực: lò nướng của cô Út, xe bánh xèo, xe hủ tiếu, gánh tàu hũ, bàn ăn"""
    MGA = PHONG / "mg"; lo = Image.open(MGA / "nx-lo.png").convert("RGBA"); vang, sem = (Image.open(MGA / f"nx-xien-{k}.png").convert("RGBA") for k in ("vang", "sem"))
    def lo_xien(*x):
        o = Image.new("RGBA", (lo.width, lo.height + 6)); o.alpha_composite(lo, (0, 6))
        for i, k in enumerate(x):
            if k:
                dat(o, k, 7 + i * 10, 22)
        return o
    chao = rieng("kt:150", "kt:148")
    ngoai("an-lo0", lo_xien(vang, sem)); ngoai("an-lo1", lo_xien(vang, vang))
    ngoai("an-xe0", xe(("f6c94a", "eaae3c", "cc8a2e", "fbe08a", "7a5230"), (chao, 17, 24), ("kt:386", 30, 23), ("kt:384", 33, 25)))
    ngoai("an-xe1", xe(("5cc0b0", "42a596", "2f8678", "96dccc", "2c5c58"), ("jp:41", 16, 24), ("kt:399", 27, 24), ("kt:401", 34, 24)))
    g = Image.new("RGBA", (18, 22)); dat(g, doi_mau(hinh("e:tr:Basket_1"), {}), 9, 21); dat(g, "kt:195", 9, 17); ngoai("an-ganh0", g.crop(g.getbbox()))
    g = Image.new("RGBA", (18, 22)); dat(g, "e:tr:Basket_1", 9, 21); dat(g, "kt:397", 9, 15); ngoai("an-ganh1", g.crop(g.getbbox()))
    ngoai("an-ban0", hinh("e:tr:Benched_Table_2")); ngoai("an-ban1", hinh("e:tr:Benched_Table_4")); ngoai("an-du", hinh("e:ho:Umbrella_2"))
    dia = Image.new("RGBA", (22, 21)); dat(dia, "kt:382", 11, 20); dat(dia, vang, 7, 16); dat(dia, sem, 15, 16)
    thu = Image.new("RGBA", (30, 24)); dat(thu, "kt:386", 8, 13); dat(thu, "kt:399", 22, 13); dat(thu, "kt:264", 15, 23)
    o_so("an", dia.crop(dia.getbbox()), "kt:194", thu.crop(thu.getbbox()), lam("an", ("m0", 8, 13), ("m1", 20, 13), ("m2", 14, 24)), don(), fest("treo-thung-an"), TANG, TRO)

    def hinh_chung(im):                                      # mình với cô Út đứng sau lò, khói bay lên
        co(im); dat(im, PHONG / "tree-round.png", 4, 14); dat(im, PHONG / "tree-round.png", 37, 13)
        dat(im, nguoi("ut"), 11, 31); dat(im, nguoi("shipper"), 29, 31); dat(im, lo_xien(vang, sem), 20, 51)
    thuong("an", hinh_chung)


def bo_bong(giay, *h, cam=((0, 18), (-7, 19), (7, 19), (-11, 21), (11, 21))):
    """bó bông gói giấy trong trò gói bông (MgGoi.cs), h là màu từng bông"""
    A = PHONG / "mg"; o = Image.new("RGBA", (33, 46))
    dat(o, A / f"gb-sau-{giay}.png", 16, 43)
    for i, (x, y) in sorted(enumerate(cam[:len(h)]), key=lambda q: -q[1][1]):
        dat(o, A / f"gb-hoa-{h[i]}.png", 16 + x, 43 - y)
    dat(o, A / f"gb-giay-{giay}.png", 16, 46); dat(o, A / "gb-no.png", 16, 43); return o.crop(o.getbbox())


def p8():
    """tuần lễ 8/3: quầy bông của chị Thảo, xe quà cho Tít chọn"""
    A = PHONG / "mg"; bong = bo_bong(1, 0, 2, 1, 3, 4)
    ngoai("p8-xe0", xe(("eea5b8", "e88dad", "d6779d", "f8c7cf", "94566f"), ("gr:438", 14, 23), ("gr:436", 22, 23), ("gr:440", 30, 23)))
    ngoai("p8-ke0", hinh("gr:417")); ngoai("p8-ke1", hinh("gr:418"))
    for i in range(6):
        ngoai(f"p8-xo{i}", Image.open(A / f"gb-xo-{i}.png"))
    ngoai("p8-xe1", xe(("b9a2e0", "a288d0", "866ab4", "d8c8f0", "5c4a80"), ("xm:84", 15, 25), ("by:7", 26, 23), ("by:8", 34, 23)))
    ngoai("p8-ghe", hinh("e:tp:Bench_2"))
    o_so("p8", bong, "e:tp:Kiosk_Mushroom_Props_4", nguoi("tit"), lam("p8", ("de0", 15, 25), ("m0", 9, 15), ("m3", 21, 15), ("m1", 15, 13), ("de0-t", 15, 25)), don(), fest("treo-thung-p8"), TANG, TRO)

    def hinh_chung(im):                                      # mình với chị Thảo đứng sau quầy bông
        co(im); mai = fest("stall-p8").crop((0, 0, 46, 13)); dat(im, nguoi("thao"), 11, 33); dat(im, nguoi("shipper"), 29, 33); dat(im, mai, 20, 8)
        for i, x in ((0, 1), (3, 20), (4, 39)):
            dat(im, A / f"gb-xo-{i}.png", x, 45)
    thuong("p8", hinh_chung)


def giay_anh(*ds):
    """xấp hình mới rửa: nền cỏ, trong hình là mấy khuôn mặt (người, x)"""
    o = Image.new("RGBA", (24, 28), (60, 48, 74, 255)); o.paste((250, 246, 240, 255), (1, 1, 23, 27)); t = Image.new("RGBA", (18, 19)); co(t)
    for n, x in ds:
        dat(t, nguoi(n), x, 26)
    o.paste(t, (3, 3)); return o


def hoa():
    """đường hoa: cổng bông với góc chụp hình của anh Phúc, ba bồn bông cần tưới"""
    from make_mg_le_v23 import cong_hoa
    vu = "e:vu:"; ngoai("hoa-xecong", cong_hoa()); ngoai("hoa-voi", hinh(vu + "Grass_Statue_1")); ngoai("hoa-gau", hinh(vu + "Bush_Potted_9"))
    for i, k in enumerate(("gr:419", "gr:417", "gr:416", "gr:418")):     # chưa tưới, rồi ba màu bông khi đã tưới
        ngoai(f"hoa-bon{i}", hinh(k))
    binh = khong_bong(hinh(vu + "Red_Watering_Can_Full_Left")); ngoai("hoa-binh", binh)
    a, b = giay_anh(("my", 5), ("girl", 14)), giay_anh(("ongtam", 5), ("be", 14)); hai = Image.new("RGBA", (33, 34)); hai.alpha_composite(b, (9, 0)); hai.alpha_composite(a, (0, 6))
    o_so("hoa", a, hai, binh, lam("hoa", ("de0", 15, 25), ("m0", 8, 20), ("m1", 22, 21), ("m4", 15, 22)), don(), fest("treo-thung-hoa"), TANG, TRO)

    def hinh_chung(im):                                      # Dì Nga với mình đứng dưới cổng bông
        co(im); c = cong_hoa(); w = c.width; q = Image.new("RGBA", (44, c.height)); q.paste(c.crop((0, 0, 22, c.height)), (0, 0)); q.paste(c.crop((w - 22, 0, w, c.height)), (22, 0))
        dat(im, q, 20, 66); dat(im, nguoi("dinga"), 13, 34); dat(im, nguoi("shipper"), 27, 34)
    thuong("hoa", hinh_chung)


def bong(im, i, x, y):
    """buộc một trái bong bóng, chân dây ở (x, y); i: đỏ, hồng, xanh, trắng"""
    dat(im, "by:" + str((21, 19, 23, 17)[i]), x, y)


def sn():
    """sinh nhật Giao Lẹ: bàn bánh dài, xe bong bóng, bốn màu bong bóng cầm tay"""
    from make_mg_le_v23 import banh_dai, keo_ngang
    MGA = PHONG / "mg"; b = Image.open(MGA / "bk-ban.png").convert("RGBA"); ban = Image.new("RGBA", (74, b.height)); ban.paste(b.crop((0, 0, 37, b.height)), (0, 0)); ban.paste(b.crop((b.width - 37, 0, b.width, b.height)), (37, 0)); dai = banh_dai(48, (8, 19, 29, 40))
    o = Image.new("RGBA", (74, 44)); dat(o, ban, 37, 44); dat(o, "by:13", 62, 34); dat(o, dai, 27, 37); ngoai("sn-xebanh", o)
    x = xe(("8ec8f0", "6fb0e0", "4f90c8", "bfe0f8", "34587c"), ("by:26", 16, 24), ("by:9", 30, 25)); o = Image.new("RGBA", (x.width + 16, x.height + 20)); w, h = o.size
    for i, a, b in ((3, 8, 38), (2, w - 8, 38), (0, 15, 34), (1, w - 15, 34), (2, 5, 46), (0, w - 5, 46)):
        bong(o, i, a, b)
    dat(o, x, w // 2, h); ngoai("sn-xebong", o)
    for i in range(4):
        q = Image.new("RGBA", (15, 32)); bong(q, i, 7, 31); ngoai(f"sn-bong{i}", q)
    ngoai("sn-ghe", hinh("e:tp:Bench_2"))
    mieng = banh_dai(48, (8, 19, 29, 40)).crop((2, 0, 14, 28)); m = Image.new("RGBA", (22, 32)); dat(m, keo_ngang(Image.open(MGA / "bk-dia.png").convert("RGBA"), 7, 20), 11, 32); dat(m, mieng, 11, 29)
    hai = Image.new("RGBA", (34, 32)); dat(hai, m.crop((0, 0, 22, 32)), 11, 32); dat(hai, m.crop((0, 0, 22, 32)), 23, 32)
    dat_set = Image.new("RGBA", (34, 34)); dat(dat_set, keo_ngang(Image.open(PHONG / "lam/sn-de1.png").convert("RGBA"), 16, 32), 17, 34); dat(dat_set, PHONG / "lam/sn-m0.png", 12, 14); dat(dat_set, PHONG / "lam/sn-m2.png", 23, 14); dat_set = dat_set.crop(dat_set.getbbox())
    o_so("sn", m.crop(m.getbbox()), hai.crop(hai.getbbox()), fest("sn-bong"), dat_set, don(), fest("treo-thung-sn"), TANG, TRO)

    def hinh_chung(im):                                      # mình với một đứa nhỏ đứng cạnh ổ bánh kem, bong bóng sau lưng
        co(im); bong(im, 0, 28, 27); bong(im, 2, 38, 28); bong(im, 1, 4, 29)
        dat(im, nguoi("be"), 7, 32); dat(im, nguoi("shipper"), 19, 31); dat(im, "by:9", 32, 29)
    thuong("sn", hinh_chung)


def he():
    """đón hè: sân bóng chuyền với quầy kem trên bãi cát Biển Hạnh Phúc. Lưới với banh cắt từ hình trong trò (MgChuyen.cs)"""
    from make_mg_le_v23 import luoi
    B = "e:bi:21_Beach_16x16_"; BANH = hinh(B + "Ball"); l = luoi(0); ngoai("he-luoi", l.crop((8, 0, 56, 48))); ngoai("he-banh", BANH)
    q = hinh(B + "Bamboo_Bar_Counter_2_Sand").copy(); dat(q, "ic:5", 38, 45); ngoai("he-xequay", q)
    ngoai("he-du", hinh(B + "Blue_Beach_Umbrella_Opened")); ngoai("he-khan", hinh(B + "Purple_Beach_Towel_1")); ngoai("he-dai", hinh(B + "Sand_Castle_1_Vers_2")); ngoai("he-xo", hinh(B + "Small_Yellow_Bucket_Sand"))
    a = Image.new("RGBA", (30, 34)); a.alpha_composite(l.crop((8, 0, 32, 34)), (0, 0)); dat(a, BANH, 20, 33)
    so = Image.new("RGBA", (26, 22))
    for k, x, y in (("pink-1", 6, 21), ("star-yellow", 18, 21), ("white-3", 8, 10), ("gold_blue-1", 19, 11)):
        dat(so, PHONG / f"shells/{k}.png", x, y)
    lau = Image.new("RGBA", (30, 30))
    for x, y in ((6, 28), (12, 16), (19, 9), (25, 20)):
        dat(lau, BANH, x, y)
    o_so("he", a, lau, "ic:19", so, "e:tr:Fish_Bucket_2", lam("he", ("m0", 7, 21), ("m0", 23, 21), ("m1", 15, 24), ("m2", 16, 10)), don(), TRO)

    def hinh_chung(im):                                      # mình với hai đứa nhỏ ôm trái banh, sau lưng là biển
        nen = Image.open(PHONG / "mg/bv-nen.png").convert("RGBA"); im.paste(nen.crop((140, 26, 180, 54)), (0, 0)); im.paste(nen.crop((140, 116, 180, 130)), (0, 28 - 6))
        dat(im, nguoi("be"), 7, 32); dat(im, nguoi("nhoc"), 33, 32); dat(im, nguoi("shipper"), 20, 31); dat(im, BANH, 27, 28)
    thuong("he", hinh_chung)


def nhac():
    """tuần âm nhạc: sân khấu nhỏ có màn LED ở công viên thị trấn, tấm trải ngồi nghe, cây organ để ngoài trời. Cảnh trong trò (MgHat.cs) vẽ ở make_mg_le_v23.py hat()"""
    from make_mg_le_v23 import cam_mic, hinh_tho, loa_to, om_dan
    W, S, D = 78, 28, 58; L, R = hinh_tho("Left_Side_Stage_1"), hinh_tho("Right_Side_Stage_1"); san = Image.new("RGBA", (W, S + 14))
    for q, x0, x1, x in ((L, 0, 40, 0), (R, 10, 48, 40)):
        san.paste(q.crop((x0, 0, x1, S)), (x, 0)); san.paste(q.crop((x0, 80, x1, 94)), (x, S))
    ngoai("nhac-san", san)
    m = Image.new("RGBA", (W, D)); p = m.load()               # màn LED treo giữa hai trụ giàn
    for y in range(17, 54):
        for x in range(12, W - 12):
            v = min(x - 12, W - 13 - x, y - 17, 53 - y); p[x, y] = V if v == 0 else (96, 94, 124, 255) if v == 1 else (50, 38, 84, 255) if x % 2 == 0 and y % 2 == 0 else (36, 27, 62, 255)
    d = ImageDraw.Draw(m)
    for x, y, w, mau in ((17, 40, 7, 0), (25, 34, 6, 0), (32, 38, 5, 0), (38, 31, 9, 1), (48, 36, 6, 1), (55, 41, 6, 1)):      # mấy vạch nốt nhạc
        d.rectangle((x, y, x + w - 1, y + 2), fill=((255, 196, 88, 255), (146, 124, 216, 255))[mau]); d.line((x, y, x + w - 1, y), fill=((255, 232, 160, 255), (188, 168, 242, 255))[mau])
    t = hinh_tho("Stage_Structure_Left"); t = t.crop(t.getbbox())
    for x in (0, W - 14):
        m.paste(t.crop((0, 0, 14, D - 24)), (x, 0)); m.paste(t.crop((0, 112, 14, 136)), (x, D - 24))
    for i, k in enumerate(("Spotlight_Modular_Left_1", "Middle_Modular_1", "Spotlight_Modular_Right_1")):
        q = hinh("e:bi:21_Beach_16x16_Stage_Structure_" + k); m.alpha_composite(q, (15 + i * 16, 0))
    m.alpha_composite(hinh("e:bi:21_Beach_16x16_Stage_Structure_Middle_Modular_1").crop((0, 0, 2, 21)), (62, 0)); ngoai("nhac-xeman", m)
    P2 = lambda k: Image.open(PHONG / f"room2-nhac-{k}.png").convert("RGBA")
    ngoai("nhac-mic", P2("mic")); ngoai("nhac-trong", P2("trong")); ngoai("nhac-organ", P2("organ")); ngoai("nhac-tham", hinh("e:vi:Picnic_5")); ngoai("nhac-loa", loa_to())
    dan = om_dan(); (ROOT / "art/final/anim/ped-duy-dan").mkdir(exist_ok=True)
    for i in range(6):
        dan[i].crop((0, 0, 32, 31)).save(ROOT / f"art/final/anim/ped-duy-dan/f{i}.png")
    a = Image.new("RGBA", (34, 34)); dat(a, cam_mic()[0], 11, 33); a = a.crop(a.getbbox())
    hay = Image.new("RGBA", (34, 24)); d = ImageDraw.Draw(hay); d.rectangle((0, 0, 33, 23), fill=V); d.rectangle((1, 1, 32, 22), fill=(36, 27, 62, 255))
    for x, y, w in ((3, 16, 7), (11, 11, 6), (18, 6, 6), (25, 10, 6)):
        d.rectangle((x, y, x + w - 1, y + 2), fill=(255, 196, 88, 255)); d.line((x, y, x + w - 1, y), fill=(255, 232, 160, 255))
    ngh = Image.new("RGBA", (34, 32)); dat(ngh, hinh("e:vi:Picnic_1"), 17, 32); dat(ngh, nguoi("ongtam", "sit-side"), 12, 27); ngh = ngh.crop(ngh.getbbox())
    o_so("nhac", a, hay, ngh, P2("organ"), ap_phich(), don(), fest("treo-thung-nhac"), TRO)

    def hinh_chung(im):                                      # mình cầm micro, Duy ôm đàn đứng kế bên, sau lưng là màn LED
        im.paste((36, 27, 62, 255), (0, 0, 40, 28)); q = ImageDraw.Draw(im)
        for x, y, w, k in ((2, 9, 6, 0), (30, 8, 7, 1), (17, 7, 5, 0)):
            q.rectangle((x, y, x + w - 1, y + 1), fill=((255, 196, 88, 255), (146, 124, 216, 255))[k])
        im.paste(san.crop((4, 2, 44, 12)), (0, 20)); dat(im, dan[0].crop((0, 0, 32, 31)), 11, 31); dat(im, cam_mic()[0], 30, 32)
    thuong("nhac", hinh_chung)


def ap_phich():
    """tấm áp phích tự dán, thu gọn cho lọt ô sổ"""
    n = Image.open(PHONG / "lam/nhac-de1.png").convert("RGBA").crop((4, 6, 33, 38)); o = n.copy(); dat(o, PHONG / "lam/nhac-m0.png", 10, 31); dat(o, PHONG / "lam/nhac-m4.png", 22, 22); dat(o, PHONG / "lam/nhac-m5.png", 22, 30); return o


def trai():
    T = "e:tr:"
    can = T + "Fish_Bucket_3"
    o_so("trai", T + "Campfire_Marshmallow_1", "ms:209", T + "Campfire_3", T + "Life_Buoy_1", can, T + "Cut_Wood_2", T + "Lantern_4", T + "Sign_4")

    def hinh_chung(im):                                      # Tít với mình ngồi cạnh đống lửa, sau lưng là hồ, bên kia hồ là rừng thông
        ho = Image.open(PHONG / "m7-lake.png").convert("RGBA"); co(im)
        for x, y in ((10, 11), (30, 11), (0, 14), (20, 14), (40, 14)):
            dat(im, PHONG / "m2-tree-4.png", x, y)
        im.paste(ho.crop((86, 40, 126, 47)), (0, 9)); im.alpha_composite(ho.crop((38, 82, 78, 98)), (0, 11))
        dat(im, T + "Campfire_3", 32, 27); dat(im, nguoi("tit", "sit-down"), 7, 29); dat(im, nguoi("shipper", "sit-down"), 20, 31)
    thuong("trai", hinh_chung)
    ngoai("trai-noi", hinh("kt:196"))


def xem():
    W, x, y, h = 1400, 6, 6, 0; o = Image.new("RGBA", (W, 1400), (120, 150, 110, 255)); d = ImageDraw.Draw(o)
    for n, im in RA.items():
        im = im.resize((im.width * 2, im.height * 2), 0)
        if x + max(im.width, 60) > W:
            x, y, h = 6, y + h + 18, 0
        o.alpha_composite(im, (x, y)); d.text((x, y + im.height + 2), f"{n} {im.width // 2}x{im.height // 2}", fill="white"); x += max(im.width, 7 * len(n) + 36) + 10; h = max(h, im.height)
    o.crop((0, 0, W, y + h + 22)).save(ROOT / "art/work/v23/tam/khu.png")


if __name__ == "__main__":
    for f in sys.argv[1:] or ["trai"]:
        globals()[f]() if f != "xem" else None
    xem()

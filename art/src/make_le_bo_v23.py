"""Đồ của bảy lễ một tuần (LeBo.cs, chỉ bản giờ thật): 8/3, đường hoa, sinh nhật Giao Lẹ, đón hè, âm nhạc, cắm trại, ẩm thực.
Mỗi lễ: bộ tám món bày phòng (props/room2-le-*), món treo trước nhà với dây giăng, sạp, thùng đồ, cái bàn làm đồ (fest/*). Ghép từ LimeZu Modern Interiors / Exteriors (bắt buộc credit).
Chạy:  python -X utf8 art/src/make_le_bo_v23.py [phong nha ban xem]   rồi  python -X utf8 art/work/v21/sync.py"""
import colorsys
import sys

from PIL import Image

import make_lam_v23 as LB
import make_le_v22 as LE
from make_mg_v22 import INK, ROOT, dan, hinh

PHONG = ROOT / "art/final/props"
FEST = ROOT / "art/final/fest"
LAM = PHONG / "lam"
MGO = PHONG / "mg"
B = "e:bi:21_Beach_16x16_"
THUNG = "F:/modernexteriors-win/Modern_Exteriors_16x16/ME_Theme_Sorter_16x16/6_Garage_Sales_Singles_16x16/ME_Singles_Garage_Sales_16x16_Box_3.png"
V, T, R = "e:vu:", "e:tp:", "e:tr:"


def gon(im):
    return im.crop(im.getbbox())


def cat(k, *o):
    return gon(hinh(k).convert("RGBA").crop(o))


def khong_bong(im):
    """bỏ bóng mờ dính theo hình (game tự lo bóng)"""
    im = im.copy(); p = im.load()
    for y in range(im.height):
        for x in range(im.width):
            if p[x, y][3] < 250:
                p[x, y] = (0, 0, 0, 0)
    return gon(im)


def nen(w, h):
    return Image.new("RGBA", (w, h))


def xep(w, h, *ds):
    """xếp nhiều hình vô một khung: (hình, x giữa, y đáy)"""
    o = nen(w, h)
    for k, x, y in ds:
        dan(o, hinh(k) if isinstance(k, str) else k, x, y)
    return gon(o)


def day(w, vong, *mon, mau=(94, 62, 52, 255)):
    """sợi dây võng xuống giữa, món treo lên theo x: (hình, x). Trả về hình rộng w"""
    o = nen(w, 40); p = o.load(); Y = lambda x: round(1 + vong * (1 - ((x - w / 2) / (w / 2)) ** 2))
    for x in range(w):
        p[x, Y(x)] = mau
    for im, x in mon:
        im = hinh(im) if isinstance(im, str) else im; o.alpha_composite(im, (round(x - im.width / 2), Y(min(w - 1, max(0, x)))))
    return o.crop((0, 0, w, o.getbbox()[3]))


def bo_mau(im, f):
    """gỡ mấy điểm màu nền dính theo hình cắt"""
    im = im.copy(); p = im.load()
    for y in range(im.height):
        for x in range(im.width):
            if p[x, y][3] and f(*p[x, y][:3]):
                p[x, y] = (0, 0, 0, 0)
    return gon(im)


def bo_cat(im):
    """gỡ cát dính quanh đồ ngoài biển"""
    return bo_mau(im, lambda r, g, b: r > 190 and 90 < g < 200 and b < 110 and r - b > 90)


def oc(n):
    return bo_cat(hinh(B + n).convert("RGBA"))


def truoc(im, k, y):
    """phần trước của quầy (từ hàng y trở xuống) nằm đè lên chân đồ bày"""
    q = hinh(k); im.alpha_composite(q.crop((0, y, q.width, q.height)), (0, im.height - q.height + y)); return im


def gian(im, w, h, cx, cy, n=3):
    """nới hình rộng ra w x h bằng cách lặp n cột quanh cx, n hàng quanh cy"""
    im = im.convert("RGBA"); a = w - im.width; o = nen(w, im.height); o.paste(im.crop((0, 0, cx, im.height)), (0, 0))
    for i in range(a):
        o.paste(im.crop((cx + i % n, 0, cx + i % n + 1, im.height)), (cx + i, 0))
    o.paste(im.crop((cx, 0, im.width, im.height)), (cx + a, 0)); im = o; b = h - im.height; o = nen(w, h); o.paste(im.crop((0, 0, w, cy)), (0, 0))
    for i in range(b):
        o.paste(im.crop((0, cy + i % n, w, cy + i % n + 1)), (0, cy + i))
    o.paste(im.crop((0, cy, w, im.height)), (0, cy + b)); return o


def doi_day(k, w):
    """hai khúc dây cờ nối nhau"""
    im = hinh(k); o = nen(im.width * 2 - 1, im.height); o.paste(im, (0, 0)); o.alpha_composite(im, (im.width - 1, 0)); n = o.width - w; return o.crop((n // 2, 0, n // 2 + w, o.height)) if n > 0 else o


def tiec():
    """bàn tiệc: bánh kem, hộp quà, chồng dĩa trên bàn trải khăn hồng"""
    b = gian(hinh("e:tr:Tiny_Table_1"), 44, 22, 6, 6); return xep(44, 44, (b, 22, 44), ("by:10", 22, 33), ("by:1", 8, 32), ("by:12", 36, 31))


def lav(r, g, b):
    return b > 190 or (b > 120 and r < 190 and abs(r - g) < 25)


def phong():
    """bộ đồ của từng lễ"""
    d = {}
    # 8/3
    d["baby"] = "gr:475"; d["tucau"] = "gr:471"; d["socola"] = cat("gr:469", 5, 20, 25, 31); d["dentim"] = T + "Kiosk_Mushroom_Props_4"; d["oaihuong"] = "gr:426"; d["ketim"] = "gr:466"; d["socola"] = xep(24, 14, (bo_mau(hinh("gr:469").convert("RGBA").crop((6, 21, 14, 30)), lav), 5, 11), (bo_mau(hinh("gr:469").convert("RGBA").crop((14, 23, 26, 30)), lav), 16, 12)); d["quaybong"] = xep(30, 38, ("gr:468", 15, 38), (cat("gr:470", 0, 0, 14, 17), 7, 32), (cat("gr:475", 0, 0, 15, 16), 21, 32)); d["quaybong"] = truoc(d["quaybong"], "gr:468", 28)
    d["daybong"] = day(46, 5, *[(cat(V + f"Big_{m}_Flower", 0, 0, 9, 9), x) for m, x in (("Pink", 5), ("White", 14), ("Yellow", 23), ("Pink", 32), ("White", 41))])
    # đường hoa
    d["xobong"] = V + "Red_Vase_1_Four_Flowers"; d["nhachim"] = V + "Blue_Big_Bird_House"; d["kechau"] = V + "Flowers_Shelf_1"; d["batang"] = V + "Bush_Potted_8"; d["gaucay"] = V + "Bush_Potted_9"; d["xebong"] = V + "Big_Wood_Cart_Full_1"; d["voicay"] = V + "Grass_Statue_1"; d["dainuoc"] = T + "Fountain_2"
    # sinh nhật Giao Lẹ
    d["chongqua"] = xep(40, 40, ("by:3", 12, 38), ("by:5", 27, 39), ("by:1", 19, 26)); d["daycosn"] = doi_day("by:16", 46); d["echbong"] = "cl:459"; d["bkem"] = "by:9"; d["bantiec"] = tiec(); d["tukem"] = xep(40, 40, ("ic:28", 8, 40), ("ic:27", 23, 40)); d["xekeo"] = T + "Candies_Cart_3"
    d["congbong"] = xep(60, 60, *[(f"by:{17 + i % 8}", 8 + i * 9, 50) for i in range(5)])
    # đón hè
    d["xocat"] = B + "Example_Bucket_With_Shovel"; d["banhbien"] = "e:ho:Toy_1"; d["honghac"] = "e:ho:Toy_14"; d["ghebo"] = "e:ho:Sunbed_4"; d["khunglong"] = "e:ho:Toy_15"; d["dubien"] = "e:ho:Umbrella_2"; d["ghecuuho"] = "e:ho:Lifeguard_Chair_1"
    d["dayoc"] = day(46, 4, *[(oc(n), x) for n, x in (("White_Shell_2_Vers_1", 6), ("Blue_Big_Starfish", 17), ("Pink_Shell_2_Vers_1", 28), ("Purple_Big_Starfish", 40))])
    # âm nhạc
    d["bongo"] = "ms:236"; d["giandn"] = xep(46, 10, ("tv:37", 8, 9), ("tv:37", 23, 9), ("tv:37", 38, 9)); d["loa"] = "Music_Box"; d["mixer"] = "Mixer"; d["danhac"] = "ms:214"; d["dj"] = "DJ_Set"; d["piano"] = "ms:196"; d["danloa"] = bo_cat(cat(B + "Big_Loudspeaker_Sand", 0, 0, 32, 38))
    # cắm trại
    d["cui"] = R + "Cut_Wood_3"; d["balo"] = R + "Backpack_5"; d["gocriu"] = R + "Stump_2"; d["tuingu"] = R + "Sleeping_Bag_2"; d["ghenam"] = R + "Armchair_7"; d["lonuong"] = R + "Barbecue_2"; d["noitreo"] = R + "Hanging_Cooking_Pot_4"; d["bantrai"] = R + "Benched_Table_4"
    # ẩm thực
    d["daytoi"] = xep(46, 30, ("gr:388", 14, 24), ("gr:389", 34, 19)); d["mayxay"] = "kt:200"; d["traicay"] = "lr:48"; d["giocho"] = "bs:84"; d["thungca"] = R + "Fish_Crate_1"; d["kebanh"] = "gr:252"; d["tumat"] = "gr:57"; d["quaytre"] = B + "Bamboo_Bar_Counter_2"
    # ba lễ hai tuần: Trung Thu, Halloween, Giáng Sinh (bộ mười món, mã có đầu lễ)
    L = lambda k: Image.open(FEST / f"{k}.png").convert("RGBA"); giua = lambda im: im.crop(((im.width - 46) // 2, 0, (im.width - 46) // 2 + 46, im.height))
    d["tt-dia"] = xep(30, 24, (gian(hinh("by:12"), 24, 12, 6, 4, 1), 15, 23), ("kt:212", 10, 19), ("kt:210", 21, 19)); d["tt-trong"] = L("drum"); d["tt-tra"] = L("tt-tra"); d["tt-vang"] = L("lantern-coc-vang"); d["tt-day"] = giua(L("tt-string")); d["tt-sao"] = L("star-coc"); d["tt-ban"] = "jp:34"; d["tt-lan"] = L("lion-b0").crop((27, 0, 56, 31)); d["tt-ong"] = L("ong-dia0"); d["tt-sap"] = L("stall-tt")
    M_ = "e:ma:"; d["hw-keo"] = "hw:68"; d["hw-non"] = "hw:72"; d["hw-qua"] = M_ + "Crow_Right"; d["hw-day"] = giua(L("hw-string")); d["hw-phone"] = "hw:127"; d["hw-gau"] = "hw:141"; d["hw-nen"] = M_ + "Candle_Holder_On"; d["hw-mo"] = M_ + "Marble_Grey_Tombstone_1"; d["hw-sach"] = "hw:168"; d["hw-cay"] = M_ + "Big_Tree_Pumpkins_"
    d["xm-cau"] = "xm:101"; d["xm-nho"] = "xm:77"; d["xm-banh"] = "xm:122"; d["xm-vo"] = day(46, 4, *[(f"xm:{n}", 6 + i * 11) for i, n in enumerate((56, 57, 58, 55))]); d["xm-tranh"] = "xm:65"; d["xm-qua"] = "xm:21"; d["xm-loc"] = "xm:84"; d["xm-bao"] = "xm:90"; d["xm-vua"] = "xm:71"; d["xm-lo"] = "xm:68"
    ok = {}
    for k, v in d.items():
        if isinstance(v, str):
            for t in (v, B + v, "e:sc:" + v, "e:ho:" + v, T + v):
                try:
                    v = hinh(t); break
                except (Exception, SystemExit):
                    pass
            else:
                print("thiếu", k, v); continue
        v = khong_bong(v.convert("RGBA")); ok[k] = v; v.save(PHONG / f"room2-le-{k}.png")
    return ok


def H(t):
    return tuple(int(t[i:i + 2], 16) for i in (0, 2, 4)) + (255,)


def doi(im, f):
    """đổi màu từng điểm theo hsv: f(h, s, v) -> (h, s, v)"""
    im = im.convert("RGBA").copy(); p = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = p[x, y]
            if a:
                q = colorsys.hsv_to_rgb(*f(*colorsys.rgb_to_hsv(r / 255, g / 255, b / 255))); p[x, y] = tuple(max(0, min(255, round(v * 255))) for v in q) + (a,)
    return im


def dau(k):
    """bó bông bỏ cái bình"""
    return cat(k, 0, 0, 99, 11)


def hong():
    return cat("gr:476", 11, 0, 21, 13)


def tim(k):
    return cat("gr:463", *((1, 4, 7, 12) if k else (8, 6, 15, 14)))


def vong(*bong):
    """vòng lá treo cửa, cài thêm bông nhỏ"""
    o = doi(gon(hinh("xm:61").convert("RGBA").crop((0, 2, 16, 16))), lambda h, s, v: (.33, min(1, s * 1.5), min(1, v * 1.35)) if v > .3 else (h, s, v)); r = nen(20, 19); r.alpha_composite(o, (2, 2))
    for i, (x, y) in enumerate(((10, 19), (4, 15), (16, 15), (4, 8), (16, 8), (10, 6))):
        dan(r, hinh(V + f"Small_{bong[i % len(bong)]}_Flower").crop((0, 0, 7, 5)), x, y)
    return gon(r)


def den_mau():
    """dây đèn sân khấu: bóng tròn nhiều màu, lấy bóng của dây đèn Noel"""
    return Image.open(FEST / "xm-string.png").convert("RGBA")


def co(im, w):
    return im.crop((0, 0, min(w, im.width), im.height))


# mỗi lễ: màu mái sạp (sáng, đậm, sọc), hai màu khăn bàn (sáng, đậm)
MAU = {"p8": ("f06a92", "c43f6c", "ffe3ea"), "hoa": ("5fb04a", "3d8038", "f4f0c8"), "sn": ("3fa06a", "2a7550", "ffd75a"), "he": ("3fb4d8", "2680b0", "fff3d0"), "nhac": ("7a5cc8", "553c98", "f2a8dc"), "trai": ("b8743c", "8a5028", "8cc05a"), "an": ("e8743a", "b84e28", "fff0c8"),
       "tt": ("d23c3c", "8e222e", "ffcf57"), "hw": ("6a4a9a", "46307a", "f29a3c"), "xm": ("c83a3a", "8e222e", "f4f4f8")}


def mon_nha():
    """món treo trước nhà, đứng trước nhà. Mỗi lễ có: giữa cửa, hai bên tường hoặc dưới đất, sợi dây"""
    F = lambda m: cat(V + f"Big_{m}_Flower", 0, 0, 9, 9); d = {}
    d["p8-vong"] = vong("Red", "Pink", "White"); d["p8-hong"] = hinh("gr:470"); d["p8-phan"] = hinh("gr:474"); d["p8-ke"] = hinh("gr:425"); d["p8-string"] = day(72, 6, *[(tim(i % 2), 6 + i * 12) for i in range(6)], mau=H("e8dcea"))
    d["hoa-vong"] = vong("Yellow", "White", "Light_Blue"); d["hoa-chau"] = hinh(V + "Red_Vase_1_Four_Flowers"); d["hoa-xanh"] = hinh(V + "Blue_Vase_1_Three_Flowers"); d["hoa-kieng"] = hinh(V + "Bush_Potted_8")
    d["hoa-string"] = day(72, 6, *[(F(("Pink", "Yellow", "White")[i % 3]), 6 + i * 12) for i in range(6)])
    d["sn-bong"] = xep(30, 34, ("by:21", 8, 32), ("by:17", 21, 32), ("by:19", 15, 29)); d["sn-qua"] = gon(ok_phong("chongqua")); d["sn-hop"] = hinh("by:2"); d["sn-ech"] = ok_phong("echbong"); d["sn-string"] = doi_day("by:16", 72) if hinh("by:16").width * 2 >= 73 else ba_day("by:16", 72)
    d["he-phao"] = hinh("e:ho:Toy_13"); d["he-xo"] = ok_phong("xocat"); d["he-banh"] = hinh(R + "Ball_4"); d["he-hac"] = ok_phong("honghac"); d["he-string"] = day(72, 6, *[(oc(n), x) for n, x in (("White_Shell_2_Vers_1", 6), ("Blue_Big_Starfish", 20), ("Pink_Shell_2_Vers_1", 36), ("Purple_Big_Starfish", 52), ("White_Shell_2_Vers_1", 66))])
    d["nhac-dan"] = hinh("ms:210"); d["nhac-dan2"] = hinh("ms:205"); d["nhac-loa"] = bo_cat(hinh(B + "Small_Loudspeaker").convert("RGBA")); d["nhac-trong"] = hinh("ms:71"); d["nhac-string"] = den_mau()
    d["trai-den"] = hinh(R + "Lantern_4"); d["trai-cui"] = ok_phong("cui"); d["trai-balo"] = hinh(R + "Backpack_1"); d["trai-ghe"] = hinh(R + "Chair_1"); d["trai-lua"] = hinh(R + "Campfire_3"); d["trai-string"] = day(72, 6, *[(hinh(R + "Lantern_4"), x) for x in (10, 36, 62)])
    toi, ot = cat("gr:388", 4, 8, 10, 18), cat("gr:388", 12, 8, 19, 23)
    d["an-toi"] = hinh("gr:388"); d["an-gio"] = hinh("bs:84"); d["an-rau"] = ok_phong("traicay"); d["an-thung"] = ok_phong("thungca"); d["an-chum"] = hinh(R + "Pier_Barrel_1"); d["an-string"] = day(72, 6, *[((toi, ot)[i % 2], 7 + i * 12) for i in range(6)])
    r = {}
    for k, v in d.items():
        r[k] = v = khong_bong(v.convert("RGBA")) if not k.endswith("string") else v; v.save(FEST / f"{k}.png")
    return r


def ba_day(k, w):
    im = hinh(k); o = nen(w, im.height)
    for i in range(3):
        o.alpha_composite(im, (i * (im.width - 1) - 2, 0)) if i else o.alpha_composite(im.crop((2, 0, im.width, im.height)), (0, 0))
    return o


def ok_phong(k):
    return Image.open(PHONG / f"room2-le-{k}.png").convert("RGBA")


def sap():
    """sạp đổi tem, thùng đồ của nhà đang treo"""
    st = LE.v13()["stall"]; L = lambda k: Image.open(FEST / f"{k}.png").convert("RGBA"); r = {}
    hang = {"p8": [(L("p8-hong"), 14, 38), (L("p8-phan"), 32, 38)], "hoa": [(L("hoa-chau"), 14, 38), (L("hoa-xanh"), 32, 38)], "sn": [(hinh("by:9"), 14, 38), (hinh("by:1"), 33, 37)], "he": [(L("he-xo"), 13, 38), (L("he-banh"), 32, 38)],
            "nhac": [(hinh("ms:231"), 14, 38), (hinh("ms:71"), 31, 38)], "trai": [(hinh(R + "Lantern_4"), 12, 37), (L("trai-balo"), 32, 38)], "an": [(L("an-gio"), 14, 38), (L("an-rau"), 32, 38)]}
    for k, (a, b, c) in list(MAU.items())[:7]:
        r["stall-" + k] = im = st(H(a), H(b), H(c), 46, None, hang[k]); im.save(FEST / f"stall-{k}.png")
    thung = {"p8": (("p8-vong", -5, 16), ("p8-hong", 5, 14)), "hoa": (("hoa-vong", -5, 16), ("hoa-chau", 5, 14)), "sn": (("sn-bong", -4, 20), ("sn-hop", 6, 11)), "he": (("he-phao", -3, 17), ("he-xo", 6, 13)), "nhac": (("nhac-dan", -5, 22), ("nhac-trong", 4, 11)), "trai": (("trai-den", -5, 14), ("trai-cui", 4, 16)), "an": (("an-gio", -4, 14), ("an-rau", 5, 11))}
    hop = khong_bong(Image.open(THUNG).convert("RGBA")); w, h = hop.size
    for k, ds in thung.items():
        o = nen(w + 14, h + 22); o.alpha_composite(hop, (7, 22))
        for n, dx, nho in ds:
            im = L(n); c = min(im.height, nho); o.alpha_composite(im.crop((0, 0, im.width, c)), (7 + w // 2 + dx - im.width // 2, 22 + 13 - c))
        o.alpha_composite(hop.crop((0, 13, w, h)), (7, 35)); r["thung-" + k] = o = gon(o); o.save(FEST / f"treo-thung-{k}.png")
    return r


def o_nen(khung, hop, mau):
    """lót lòng khung bằng hoa văn lặp: hop là khung chữ nhật trong hình, mau là miếng hoa văn"""
    o = khung.copy(); x0, y0, x1, y1 = hop
    for y in range(y0, y1):
        for x in range(x0, x1):
            o.putpixel((x, y), mau.getpixel(((x - x0) % mau.width, (y - y0) % mau.height)))
    return o


def nhuom(im, h, s=None, v=1):
    return doi(im, lambda a, b, c: (h, b if s is None else s if c > .3 else b, min(1, c * v)))


def bang_trai():
    b = khong_bong(hinh(R + "Signboard_1").convert("RGBA")); b = b.crop((0, 0, 88, 60)); o = nen(46, 41); chan = b.crop((10, 26, 17, 60)).crop((0, 19, 7, 34))
    o.alpha_composite(chan, (7, 26)); o.alpha_composite(chan, (32, 26))
    for x in range(46):
        o.paste(b.crop((x, 0, x + 1, 26)) if x < 8 else b.crop((88 - (46 - x), 0, 89 - (46 - x), 26)) if x >= 40 else b.crop((5 + (x * 7 // 5) % 3, 0, 6 + (x * 7 // 5) % 3, 26)), (x, 0))
    return o


def khan(k):
    """màu khăn trải bàn: đổi khăn sọc của quầy hội chợ sang màu của lễ"""
    a, b, c = (H(t)[:3] for t in MAU[k]); m = lambda q, f: tuple(round(v * f) for v in q)
    return dict(zip([H(t)[:3] for t in ("e2daee", "dbd2eb", "d8d0e0", "c6bdd5", "b2aecb", "8b8bab", "6c6e85", "565972", "3f78c8", "2a4f8a", "f6f2ec", "94566f")], (a, m(a, .97), m(a, .97), m(a, .88), b, m(b, .9), m(b, .75), m(b, .62), a, b, c, m(b, .8))))


def lam():
    """đế với tám miếng của món tự làm"""
    dat = hinh(V + "Vase_Full").convert("RGBA").crop((5, 3, 11, 7)); cat_ = hinh(B + "Example_Single_Small_Sand_Mountain").convert("RGBA").crop((10, 8, 42, 34)); D, M = {}, {}
    g = gian(hinh(R + "Basket_1").crop((0, 0, 16, 11)), 26, 15, 7, 8, 2); D["p8"] = [g, nhuom(g, .93), nhuom(g, .55)]
    c = gian(hinh("e:tp:Flower_Bush_6").convert("RGBA"), 44, 24, 20, 13, 1); c = o_nen(c, (3, 3, 40, 18), dat); c.paste(gian(hinh("e:tp:Flower_Bush_6").convert("RGBA"), 44, 24, 20, 13, 1).crop((0, 20, 44, 24)), (0, 20))
    for y in (18, 19):
        for x in range(3, 40):
            c.putpixel((x, y), hinh("e:tp:Flower_Bush_6").convert("RGBA").getpixel((x, 11 if y == 18 else 12)))
    vien = lambda h, s_: (lambda im: [im.putpixel((x, y), n.getpixel((x, y))) for n in [nhuom(c, h, s_)] for y in range(24) for x in range(44) if not (3 <= x < 40 and 3 <= y < 18)] and im)(c.copy())
    D["hoa"] = [c, vien(.05, .6), vien(.57, .45)]
    k = gian(hinh("by:13").convert("RGBA"), 36, 26, 6, 3, 1); k = gian(k, 36, 28, 6, 24, 1); D["sn"] = [k, nhuom(k, .95, .3), nhuom(k, .06, .5, .78)]
    kh = gian(hinh("mu:91").convert("RGBA"), 44, 27, 10, 10, 4); s = o_nen(kh, (4, 5, 39, 22), cat_); D["he"] = [s, o_nen(nhuom(kh, .55, .45), (4, 5, 39, 22), cat_)]
    a = gian(hinh("mu:91").convert("RGBA"), 38, 44, 10, 10, 4); D["nhac"] = [to_long(a, t, (4, 5, 33, 39)) for t in ("f3e6c8", "2e2a52", "f2a0b4")]
    D["trai"] = [bang_trai(), nhuom(bang_trai(), .33, .35, .9)]
    D["an"] = [gian(hinh(f"bs:{i}").convert("RGBA"), 44, 27, 10, 9, 2) for i in (3, 2, 1)]
    F = lambda n, h=99: cat(V + n, 0, 0, 99, h)
    M["p8"] = [dau("gr:474"), dau("gr:470"), dau("gr:475"), dau("gr:471"), hong(), F("Big_Red_Flower", 17), F("Big_Pink_Flower", 17), F("Big_Sprout_3")]
    M["hoa"] = [hinh(V + "Bush_4"), hinh(V + "Bush_12"), hinh("e:ma:Stone_4"), hinh(R + "Mushrooms_5"), hinh(V + "Medium_White_Flower"), hinh(V + "Medium_Yellow_Flower"), hinh("mu:252"), hinh(V + "Pink_Little_Bird_House")]
    M["sn"] = [hinh(R + "Apples_3"), hinh("kt:212"), tim(0), tim(1), hinh("xm:123"), hinh("xm:120"), hinh("by:25"), cat("by:21", 0, 0, 99, 22)]
    M["he"] = [hinh(B + f"Sand_Castle_Vers_1_Tower_{i}") for i in (1, 2)] + [co_do(), oc("Pink_Shell_2_Vers_1"), oc("White_Shell_2_Vers_1"), oc("Blue_Big_Starfish"), hinh(B + "Small_Red_Bucket_1"), hinh("e:bi:21_Beach_16x16_Small_Red_Shovel_To_Insert")]
    M["nhac"] = [hinh("ms:210"), hinh("ms:205"), hinh("ms:71"), hinh("ms:61"), hinh("ms:231"), tim(0), hinh("ms:86"), F("Medium_Sunflower", 11)]
    M["trai"] = [hinh(R + "Mushrooms_1"), hinh(R + "Pine_Cone_1"), hinh(R + "Lantern_1"), hinh(R + "Campfire_1"), hinh(R + "Rope_2"), hinh(R + "Rock_2"), F("Medium_Sunflower", 11), F("Big_Sprout_3")]
    M["an"] = [hinh(f"kt:{i}") for i in (384, 386, 387, 390, 401)] + [hinh("kt:214"), hinh("kt:397"), hinh("kt:266")]
    FE = lambda k: Image.open(FEST / f"{k}.png").convert("RGBA"); m = "e:ma:"
    b = hinh("by:12").convert("RGBA"); b = gian(gian(b, 40, 11, 6, 3, 1), 40, 24, 6, 4, 2); D["tt"] = [b, nhuom(b, .0, .55, .92), nhuom(b, .1, .5, .95)]
    M["tt"] = [FE("tt-tra"), hinh("kt:212"), hinh(R + "Apples_3"), hinh("kt:210"), FE("lantern-red"), FE("lantern-yellow"), dau("gr:471"), hinh("bs:61")]
    D["hw"] = [vien(.75, .35), vien(.06, .7), c]; M["hw"] = [hinh(m + "Marble_Grey_Tombstone_1"), hinh(m + "Small_Grey_Tombstone_2"), hinh(m + "Little_Yellow_Lights_Pumpkin_1"), FE("hw-ma"), hinh(m + "Crow_Front"), hinh(m + "Big_Red_Candle"), hinh(m + "Brown_1_Mushrooms"), hinh(m + "Little_Pumpkin_1")]
    ct = hinh("xm:1").convert("RGBA"); D["xm"] = [ct, doi(ct, lambda a, b_, v: (a, b_ * .25, min(1, v * 1.7)) if v > .32 else (a, b_, v)), nhuom(ct, .55)]
    M["xm"] = [cat("xm:77", 0, 0, 12, 6), hinh("xm:123"), hinh("xm:33"), hinh("xm:24"), hinh("by:25"), tim(0), hinh("xm:56"), hinh("xm:57")]
    r = {}
    for le in D:
        for i, im in enumerate(D[le]):
            r[f"{le}-de{i}"] = im = khong_bong(im); im.save(LAM / f"{le}-de{i}.png")
            if le == "p8":                                       # vành trước của giỏ che chân bông
                t = im.copy()
                for y in range(9):
                    for x in range(3, im.width - 3):
                        t.putpixel((x, y), (0, 0, 0, 0))
                t.save(LAM / f"p8-de{i}-t.png")
        for i, im in enumerate(M[le]):
            r[f"{le}-m{i}"] = im = khong_bong(im.convert("RGBA")); im.save(LAM / f"{le}-m{i}.png")
        print(le, "rộng khay", sum(max(48, M[le][i].width * 3 + 14) + 4 for i in range(8)))
    return r


def to_long(im, t, hop):
    """tô lòng khung một màu, chừa bóng ở mép trên"""
    q = H(t); o = im.copy()
    for y in range(hop[1], hop[3]):
        for x in range(hop[0], hop[2]):
            o.putpixel((x, y), q if y > hop[1] + 1 else tuple(round(v * .82) for v in q[:3]) + (255,))
    return o


def co_do():
    """cờ cắm trên lâu đài cát"""
    im = hinh(B + "Sand_Castle_Red_Flag_Vers_1").convert("RGBA").crop((9, 0, 17, 10)); return bo_mau(im, lambda r, g, b: g > 60 and r > g)


def ban():
    """cái bàn trong cảnh (lam-ban-*) với cái bàn ngoài phố (ban-*)"""
    L = lambda k: Image.open(FEST / f"{k}.png").convert("RGBA"); P_ = lambda k, i: Image.open(LAM / f"{k}-m{i}.png").convert("RGBA"); r = {}
    hai = {"p8": ("p8-ke", "p8-hong", "p8-phan"), "hoa": ("hoa-kieng", "hoa-chau", "hoa-xanh"), "sn": ("sn-bong", "sn-hop", "sn-ech"), "he": ("he-hac", "he-xo", "he-banh"), "nhac": ("nhac-dan", "nhac-trong", "nhac-loa"), "trai": ("trai-lua", "trai-balo", "trai-den"), "an": ("an-thung", "an-gio", "an-rau"),
           "tt": ("lantern-coc-vang", "lantern-red", "drum"), "hw": ("hw-pumpkins", "hw-pumpkin", "hw-ma"), "xm": ("xm-tree2", "xm-gifts", "xm-nut")}
    for k, (to, a, b) in hai.items():
        q = LB.ban(168, khan(k)); o = nen(168, 74); y = 74 - q.height; o.alpha_composite(q, (0, y))
        for h, x, day_ in ((L(to), 17, 24), (L(a), 152, 24), (L(b), 134, 14), (P_(k, 0), 132, 28), (P_(k, 4), 40, 28)):
            dan(o, h, x, y + day_, True)
        o = gon(o); r["trong-" + k] = o; o.save(MGO / f"lam-ban-{k}.png")
        n = nen(66, 60); q = LB.ban(44, khan(k), 14, 8); y = 60 - q.height; n.alpha_composite(q, (11, y)); dan(n, L(a), 12, 59); dan(n, L(b), 54, 59); d = Image.open(LAM / f"{k}-de0.png").convert("RGBA")
        dan(n, d if d.height < 20 else P_(k, 0), 33, y + 11); r["ngoai-" + k] = n = gon(n); n.save(FEST / f"ban-{k}.png")
    return r


# số đo giống Lam.Do trong LamDo.cs: miệng (từ chân đế lên mép trước mặt bày), nửa bề ngang, sâu
DO = {"p8": (9, 12, 12), "hoa": (7, 17, 13), "sn": (17, 14, 7), "he": (6, 16, 15), "nhac": (6, 13, 26), "trai": (17, 17, 9), "an": (11, 17, 13), "tt": (8, 15, 12), "hw": (7, 17, 13), "xm": (7, 11, 23)}
def san():
    """hình bày sẵn của món tự làm (lúc chưa làm, hình trong bài thử)"""
    r = {}; BAY = {"p8": ((7, -10, 6), (7, 10, 6), (0, 0, 9), (4, -7, 3), (1, 7, 3)), "nhac": ((0, -7, 3), (4, 8, 4), (5, 7, 25), (7, 0, 0)), "xm": ((0, 0, 23), (1, -4, 12), (5, 5, 9), (3, -7, 2), (2, 7, 1))}
    for k, (m, w, c) in DO.items():
        d = Image.open(LAM / f"{k}-de0.png").convert("RGBA"); o = nen(64, 80); o.alpha_composite(d, (32 - d.width // 2, 80 - d.height))
        for i, x, y in sorted(BAY.get(k, ((0, -w + 4, c - 2), (1, w - 5, c - 1), (2, 0, c // 2), (3, -w // 2, 1), (4, w // 2 + 1, 1))), key=lambda t: -t[2]):
            dan(o, Image.open(LAM / f"{k}-m{i}.png").convert("RGBA"), 32 + x, 80 - m - y)
        if k == "p8":
            t = Image.open(LAM / "p8-de0-t.png").convert("RGBA"); o.alpha_composite(t, (32 - t.width // 2, 80 - t.height))
        r["lam-" + k] = o = gon(o); o.save(PHONG / f"room2-le-lam-{k}.png")
    return r


def xem():
    """vùng bày trên từng cái đế (ô đỏ)"""
    r = {}
    for k, (m, w, c) in DO.items():
        im = Image.open(LAM / f"{k}-de0.png").convert("RGBA"); o = nen(im.width, im.height); o.alpha_composite(im); x = im.width // 2; y = im.height - m
        for i in range(-w, w + 1):
            for q in (y, y - c):
                if 0 <= x + i < im.width and 0 <= q < im.height: o.putpixel((x + i, q), (255, 0, 0, 255))
        r[k] = o
    return r


if __name__ == "__main__":
    from PIL import ImageDraw
    for ten in sys.argv[1:] or ["phong", "mon_nha", "sap", "lam", "ban", "san", "xem"]:
        r = globals()[ten](); o = Image.new("RGB", (1500, 1400), (120, 150, 110)); c = ImageDraw.Draw(o); x = y = 8; rh = 0
        for k, im in r.items():
            b = im.resize((im.width * 3, im.height * 3), 0)
            if x + b.width > 1490:
                x = 8; y += rh + 18; rh = 0
            o.paste(b, (x, y), b); c.text((x, y + b.height + 2), f"{k} {im.width}x{im.height}", fill=(255, 255, 255)); x += max(b.width, 86) + 8; rh = max(rh, b.height)
        o.crop((0, 0, 1500, min(1400, y + rh + 22))).save(ROOT / f"art/work/v23/tam/bo-{ten}.png")

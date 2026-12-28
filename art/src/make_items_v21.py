"""Bản 2.1 "Nhà mình": đồ cũ sưu tầm, kỷ vật, giấy dán tường, gạch lát, nền các phòng. Tất cả CẮT / GHÉP từ LimeZu (đã mua, bắt buộc credit), không vẽ tay.

Ra:
  art/final/props/room2-<mã>.png     từng món, cỡ 1x như đồ trong phòng (Home.cs phóng 2 lần)
  art/final/props/wall21.png         giấy dán tường: mỗi ô 16x35, xếp ngang theo thứ tự WALLS
  art/final/props/floor21.png        gạch lát: mỗi ô 48x64, xếp ngang theo thứ tự FLOORS
  art/final/props/home-over<k>.png   lớp phủ của phòng k: viền tường, cửa sổ, thảm cửa (phòng 0 thêm bếp); chỗ tường và sàn để trong suốt
  art/work/v21/xem/*.png             bảng xem thử từng bộ
Chạy:  python -X utf8 art/src/make_items_v21.py   rồi  python -X utf8 art/work/v21/sync.py
"""
import re
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "art/final/props"
XEM = ROOT / "art/work/v21/xem"
MI = Path("F:/moderninteriors-win/1_Interiors/16x16")
SG = MI / "Theme_Sorter_Shadowless_Singles"
RB = MI / "Room_Builder_subfiles"
XEM.mkdir(parents=True, exist_ok=True)

DIR = {"liv": "2_Living", "bath": "3_Bath", "bed": "4_Bed", "cls": "5_Class", "mus": "6_Music", "art": "7_Art", "gym": "8_Gym", "fish": "9_Fish",
       "bday": "10_Birth", "hall": "11_Hall", "kit": "12_Kit", "conf": "13_Conf", "base": "14_Base", "xmas": "15_Christ", "gro": "16_Groc",
       "jp": "20_Jap", "mu": "22_Mus", "tv": "23_Tele", "ice": "24_Ice", "condo": "26_Condo"}
_files = {}


def raw(theme, n):
    """ảnh gốc còn nguyên khung ô 16 px (để ghép mấy mảnh của một món lớn cho khít)"""
    if theme not in _files:
        d = [x for x in SG.iterdir() if x.name.startswith(DIR[theme])][0]
        _files[theme] = {int(re.findall(r"(\d+)$", p.stem)[0]): p for p in d.glob("*.png")}
    return Image.open(_files[theme][n]).convert("RGBA")


def one(theme, n):
    im = raw(theme, n)
    return im.crop(im.getbbox())


def row(theme, *ns):
    """mấy mảnh liền nhau theo hàng ngang (LimeZu cắt món lớn thành từng mảnh 2 ô): ghép khít theo khung gốc"""
    ims = [raw(theme, n) for n in ns]
    h = max(i.height for i in ims)
    o = Image.new("RGBA", (sum(i.width for i in ims), h))
    x = 0
    for i in ims:
        o.alpha_composite(i, (x, h - i.height))
        x += i.width
    return o.crop(o.getbbox())


def put(*parts, pad=0):
    """xếp nhiều món thành một: (ảnh, x giữa, đáy) tính theo px, vẽ theo thứ tự"""
    x0 = min(cx - im.width // 2 for im, cx, b in parts)
    y0 = min(b - im.height for im, cx, b in parts)
    x1 = max(cx - im.width // 2 + im.width for im, cx, b in parts)
    y1 = max(b for im, cx, b in parts)
    o = Image.new("RGBA", (x1 - x0, y1 - y0))
    for im, cx, b in parts:
        o.alpha_composite(im, (cx - im.width // 2 - x0, b - im.height - y0))
    return o


def zen(roll=10):
    """vườn đá: LimeZu chỉ có hai góc trên của khung. Ghép hai nửa, nửa phải cuộn lệch cho mấy hòn đá đừng trùng nhau, lật khung trên xuống làm khung dưới"""
    a, b = one("jp", 116), one("jp", 115)
    top = 5
    q = b.crop((0, top, b.width - 3, b.height)); n = Image.new("RGBA", q.size)
    n.paste(q, (0, roll)); n.paste(q, (0, roll - q.height))
    b = b.copy(); b.paste(n, (0, top))
    o = Image.new("RGBA", (a.width + b.width, a.height + 4)); o.paste(a, (0, 0)); o.paste(b, (a.width, 0))
    f = o.crop((0, 0, o.width, 4)).transpose(Image.FLIP_TOP_BOTTOM)
    o.paste(f, (0, a.height))
    return o


# ---------- 15 bộ đồ cũ, mỗi bộ 6 món ----------
SETS = {
    "nhac": [("piano", one("mus", 12)), ("trong", row("mus", 41, 42)), ("organ", one("mus", 176)), ("dien", one("mus", 204)),
             ("mic", one("mus", 64)), ("loa", put((one("mus", 184), 0, 32), (one("mus", 183), 16, 32)))],
    "tra": [("chieu", one("jp", 5)), ("ban", one("jp", 24)), ("bonsai", one("jp", 58)), ("tranh", one("jp", 105)),
            ("binhphong", row("jp", 61, 62)), ("vuonda", zen())],
    "truong": [("bang", one("cls", 39)), ("ban", one("cls", 9)), ("bancogiao", one("cls", 26)), ("bando", one("cls", 31)),
               ("tusach", one("cls", 58)), ("tusat", one("cls", 40))],
    "ve": [("gia", one("art", 40)), ("dodang", one("art", 38)), ("ban", one("art", 23)), ("son", one("art", 20)),
           ("gom", one("art", 9)), ("tranh", one("art", 41))],
    "song": [("can", one("fish", 15)), ("ghe", one("fish", 23)), ("thungda", one("fish", 27)), ("du", one("fish", 76)),
             ("ca", one("fish", 56)), ("xe", one("fish", 73))],
    "game": [("thung", one("base", 218)), ("dua", one("base", 222)), ("bida", row("base", 76, 77)), ("tv", row("base", 194, 195)),
             ("luoi", one("base", 199)), ("co", one("base", 72))],
    "ngoai": [("tuao", one("liv", 38)), ("banphan", one("liv", 25)), ("tuchen", one("liv", 91)), ("khanren", one("liv", 35)),
              ("den", one("liv", 84)), ("ghe", put((one("liv", 92), 0, 20), (one("liv", 93), 16, 20)))],
    "mo": [("tham", one("bed", 383)), ("thubong", put((one("bed", 305), 0, 14), (one("bed", 303), 13, 15), (one("bed", 313), 26, 14))),
           ("bupbe", one("bed", 334)), ("bongbay", put((one("bday", 23), 0, 30), (one("bday", 19), 10, 26), (one("bday", 21), 20, 31))),
           ("daytim", one("gro", 463)), ("hoahong", one("gro", 474))],
    "vuon": [("co", one("liv", 14)), ("leo", one("liv", 18)), ("xuongrong", one("gro", 456)), ("kehoa", one("gro", 421)),
             ("cattron", one("gro", 444)), ("bang", one("mu", 197))],
    "caphe": [("quay", put((one("kit", 311), 0, 24), (one("kit", 177), -6, 12), (one("kit", 379), 8, 9))), ("banh", put((one("kit", 311), 0, 26), (one("kit", 408), 0, 14))),
              ("ban", put((one("kit", 372), -19, 22), (one("kit", 368), 19, 22), (one("kit", 336), 0, 22))), ("bang", one("cls", 36)),
              ("open", one("gro", 2)), ("giatreo", one("kit", 377))],
    "kem": [("quay", row("ice", 55, 44, 66)), ("oc", one("ice", 19)), ("bang", one("ice", 12)), ("muong", one("ice", 7)),
            ("ban", put((one("ice", 77), -13, 22), (one("ice", 76), 13, 22), (one("ice", 94), 0, 22))), ("ke", one("ice", 102))],
    "choi": [("tau", one("bed", 461)), ("nha", one("bed", 505)), ("tham", row("bed", 452, 453)), ("hiepsi", put((one("bed", 508), 0, 20), (one("bed", 509), 16, 20))),
             ("dan", one("mus", 188)), ("xe", put((one("bed", 454), 0, 8), (one("bed", 456), 14, 8), (one("bed", 458), 7, 17)))],
    "tap": [("chay", one("gym", 186)), ("bao", one("gym", 180)), ("ta", one("gym", 172)), ("ghe", one("gym", 193)),
            ("bong", one("gym", 120)), ("ro", one("mus", 243))],
    "ma": [("hom", one("hall", 48)), ("tv", one("hall", 66)), ("sach", one("hall", 124)), ("guong", one("hall", 88)),
           ("bi", one("hall", 10)), ("matna", put((one("hall", 114), 0, 14), (one("hall", 117), 15, 14), (one("hall", 119), 30, 14)))],
    "baotang": [("basung", one("mu", 357)), ("codai", one("mu", 368)), ("tranh", one("mu", 123)), ("binh", one("mu", 57)),
                ("buom", one("mu", 178)), ("tuong", one("mu", 256))],
}

EXT = Path("F:/modernexteriors-win/Modern_Exteriors_16x16/ME_Theme_Sorter_16x16")


def ext(d, n):
    im = Image.open(EXT / d / f"ME_Singles_{n}.png").convert("RGBA")
    return im.crop(im.getbbox())


def tank(kind):
    """hồ cá không có cá (cá do HoCa.cs thả vô): khung LimeZu, xoá cá / tôm vẽ sẵn, trả lại màu nước và cát của chính món đó"""
    sm = Image.open(ROOT / "art/final/props/room2-be-ca.png").convert("RGBA")
    if kind == "big":
        im = Image.open("F:/moderninteriors-win/3_Animated_objects/16x16/spritesheets/animated_fishmonger_fish_tank.png").convert("RGBA").crop((0, 0, 48, 48)); im = im.crop(im.getbbox())
    else: im = sm.copy()
    p, q = im.load(), sm.load()
    glass, wood = {(0x4a, 0xa8, 0xe8), (0x50, 0xa7, 0xe8), (0xb7, 0xff, 0xee)}, {(0x56, 0x59, 0x72), (0x46, 0x46, 0x5e), (0x3a, 0x3a, 0x50), (0xac, 0xaf, 0xbf), (0x6c, 0x6e, 0x85), (0x83, 0x88, 0x97)}
    l = next(x for x in range(im.width) if p[x, 5][:3] in glass); r = next(x for x in range(im.width - 1, 0, -1) if p[x, 5][:3] in glass)  # hàng 5 toàn nước, không có cá
    for y in range(7, 17):
        for x in range(l, r + 1): p[x, y] = (0x4a, 0xa8, 0xe8, 255) if y < 16 else (0xd8, 0xc2, 0x94, 255)
        for x in range(r + 1, im.width - 2):
            if p[x, y][:3] not in wood: p[x, y] = p[x, 6]  # đầu con cá đỏ lấn lên khung kính
    return im


# ---------- kỷ vật: không bán, tự kiếm được (Market.cs, bảng KEEP) ----------
KEEP = {
    "cup100": one("mus", 132), "thang": one("conf", 55), "cup1000": one("mus", 147), "camap": one("fish", 52), "duoica": one("fish", 57), "toroi": one("mu", 33),
    "chao": one("kit", 376), "mayquay": one("tv", 2), "huychuong": one("mus", 108), "tau": one("bed", 460), "leu": ext("11_Camping_Singles_16x16", "Camping_16x16_Tent_1"),
    "ma": one("hall", 75), "chiakhoa": one("hall", 204), "anhkhach": one("cls", 32), "bonghoa": one("gro", 478), "khunglongbong": row("mu", 436, 437),
    "ghenoel": one("xmas", 88), "diorama": one("mu", 364), "danhac": one("mus", 60), "hoca": tank("big"),
}
KEEPWALL = {"thang", "camap", "toroi", "chao", "huychuong", "chiakhoa", "anhkhach"}
# kiện hàng chờ khui trong phòng
BOX = {"kien": ext("6_Garage_Sales_Singles_16x16", "Garage_Sales_16x16_Box_1"), "kien2": ext("6_Garage_Sales_Singles_16x16", "Garage_Sales_16x16_Box_10"),
       "kien-mo": ext("6_Garage_Sales_Singles_16x16", "Garage_Sales_16x16_Box_3")}

# ---------- 15 người bán (theo thứ tự SETS): Character Generator, dải 6 khung đứng nhìn thẳng, mỗi người một hàng 32 px ----------
CG = Path("F:/moderninteriors-win/2_Characters/Character_Generator")
SELLER = [  # (thân, áo quần, tóc, phụ kiện)
    (2, "26_03", "19_06", ("15_Glasses_01",)),          # thầy Khôi
    (2, "23_02", "14_05", ()),                         # bà Hai Sen
    (2, "33_02", "09_06", ("15_Glasses_02",)),          # cô Hạnh
    (2, "09_02", "21_02", ("11_Beanie_05",)),           # Khang
    (4, "10_01", "12_05", ("08_Detective_Hat_03", "12_Mustache_04")),  # bác Ba ghe
    (3, "19_02", "24_07", ("04_Snapback_02",)),         # anh Tín
    (2, "03_02", "04_04", ()),                         # chị Ngân
    (2, "01_07", "11_04", ()),                         # Thư
    (3, "04_02", "20_07", ()),                         # anh Lâm
    (2, "13_04", "06_04", ()),                         # Trinh (vợ chồng Hậu – Trinh)
    (3, "13_01", "12_05", ("18_Chef_01", "12_Mustache_04")),  # chú Phước kem
    (2, "12_02", "16_07", ("15_Glasses_04",)),          # anh Quân
    (4, "07_01", "01_04", ()),                         # anh Hùng
    (2, "28_01", "25_07", ()),                         # chị Kiều
    (2, "22_01", "13_05", ("13_Beard_04", "15_Glasses_06")),  # ông Tám Cổ
    (4, "04_03", "01_01", ("04_Snapback_06", "12_Mustache_01")),  # anh Bảy ba gác (không bán, chỉ chở hàng)
]


def sellers():
    o = Image.new("RGBA", (96, 32 * len(SELLER)))
    for r, (b, of, ha, acc) in enumerate(SELLER):
        ps = [f"Bodies/16x16/Body_{b:02d}.png", "Eyes/16x16/Eyes_01.png", f"Outfits/16x16/Outfit_{of}.png", f"Hairstyles/16x16/Hairstyle_{ha}.png"] + [f"Accessories/16x16/Accessory_{a}.png" for a in acc]
        for p in ps:
            im = Image.open(CG / p).convert("RGBA").crop((18 * 16, 32, 24 * 16, 64))  # hàng 1 = đứng thở, khung 18..23 = nhìn thẳng
            o.alpha_composite(im, (0, r * 32))
    return o


# ---------- giấy dán tường (cột, hàng) trong Room_Builder_Walls; gạch (cột, hàng, số hàng) trong Room_Builder_Floors ----------
SETWF = {
    "nhac": ((2, 1), (2, 5)), "tra": ((0, 13), (0, 10)), "truong": ((2, 12), (1, 7)), "ve": ((0, 0), (0, 5)), "song": ((2, 4), (0, 6)),
    "game": ((1, 18), (2, 14)), "ngoai": ((1, 0), (1, 4)), "mo": ((1, 13), (2, 4)), "vuon": ((2, 14), (3, 16)), "caphe": ((0, 8), (3, 2)),
    "kem": ((2, 9), (2, 12)), "choi": ((2, 15), (3, 14)), "tap": ((1, 17), (3, 12)), "ma": ((1, 5), (1, 8)), "baotang": ((2, 6), (0, 15)),
}
# bán sẵn (mua lẻ, khỏi cần đủ bộ)
SELLW = [(0, 3), (2, 0), (2, 2), (1, 14), (2, 8), (0, 10), (1, 8), (2, 7)]
SELLF = [(0, 1), (1, 3), (1, 12), (2, 3), (2, 7), (3, 13), (3, 15), (1, 10)]
WALLS = [(0, 9)] + [SETWF[k][0] for k in SETS] + SELLW
FLOORS = [(1, 2)] + [SETWF[k][1] for k in SETS] + SELLF
TWO = {(1, 8), (1, 12), (0, 8)}  # hoa văn cao 2 hàng (64 px)

TOP, WB, FB = 5, 40, 112
H = WB - TOP
walls = Image.open(RB / "Room_Builder_Walls_16x16.png").convert("RGBA")
floors = Image.open(RB / "Room_Builder_Floors_16x16.png").convert("RGBA")
INK, CAP, DARK, NIGHT = (58, 58, 80, 255), (247, 247, 247, 255), (31, 26, 36, 255), (15, 20, 55, 255)


def wall_col(c, r):
    """một dải 16x35: nét + mép trắng + thân + chân tường, nhân đôi hàng giữa thân cho đủ cao (như home-room2)"""
    s = walls.crop((c * 176 + 8, r * 32, c * 176 + 24, r * 32 + 32))
    ex = H - 32
    # tường có hoa văn theo ô thì nhân đúng hàng nối giữa hai ô, tường trơn thì nhân hàng 17
    k = 17
    seq = list(range(0, k + 1)) + [k] * ex + list(range(k + 1, 32))
    o = Image.new("RGBA", (16, H))
    for j, y in enumerate(seq):
        o.paste(s.crop((0, y, 16, y + 1)), (0, j))
    return o


def floor_tile(c, r):
    if (c, r) in TWO:
        return floors.crop((c * 64, 32 * r, c * 64 + 48, 32 * r + 64))
    t = floors.crop((c * 64, 32 * r, c * 64 + 48, 32 * r + 32))
    o = Image.new("RGBA", (48, 64))
    o.paste(t, (0, 0)); o.paste(t, (0, 32))
    return o


# ---------- phòng: lớp phủ ----------
AW, AH, X0, X1, GAP = 213, 120, 10, 202, (96, 128)
SIDE = (62, 86)  # khe cửa hông sang phòng bên (y trên, y dưới)


def gen(box):
    im = Image.open(MI / "Theme_Sorter/1_Generic_16x16.png").convert("RGBA").crop(box)
    return im.crop(im.getbbox())


def window():
    w = Image.new("RGBA", (48, 48))
    s = MI / "Theme_Sorter_Singles/4_Bedroom_Singles"
    w.alpha_composite(Image.open(s / "Bedroom_Singles_425.png").convert("RGBA"), (0, 0))
    w.alpha_composite(Image.open(s / "Bedroom_Singles_426.png").convert("RGBA"), (32, 0))
    w = w.crop(w.getbbox())
    p = w.load()
    for y in range(w.height):
        for x in range(w.width):
            r, g, b, a = p[x, y]
            if a and b > r + 25 and b > 150:
                p[x, y] = NIGHT
    return w


WINS = {0: [110], 1: [58, 150], 2: [106], 3: [40, 106, 172]}  # tâm cửa sổ từng phòng


def over(k):
    o = Image.new("RGBA", (AW, AH), DARK)
    d = ImageDraw.Draw(o)
    d.rectangle((X0 - 6, TOP, X1 + 5, FB - 1), fill=(0, 0, 0, 0))
    d.rectangle((X0 - 6, TOP, X0 - 1, FB + 6), fill=CAP, outline=INK)
    d.rectangle((X1, TOP, X1 + 5, FB + 6), fill=CAP, outline=INK)
    d.rectangle((X0 - 6, FB, GAP[0] - 1, FB + 6), fill=CAP, outline=INK)
    d.rectangle((GAP[1], FB, X1 + 5, FB + 6), fill=CAP, outline=INK)
    d.rectangle((GAP[0], FB, GAP[1] - 1, AH - 1), fill=DARK)
    d.line((X0 - 6, TOP, X1 + 5, TOP), fill=INK)
    mat = gen((148, 169, 172, 187))
    o.alpha_composite(mat, ((GAP[0] + GAP[1]) // 2 - mat.width // 2, FB + 3 - mat.height))
    w = window()
    for cx in WINS[k]:
        o.alpha_composite(w, (cx - w.width // 2, 35 - w.height))
    if k == 0:
        s = MI / "Theme_Sorter_Singles/12_Kitchen_Singles"
        for i, n in enumerate((99, 94)):
            c = Image.open(s / f"Kitchen_Singles_{n}.png").convert("RGBA"); c = c.crop(c.getbbox())
            o.alpha_composite(c, (154 + i * 16, 52 - c.height))
        st = Image.open(s / "Kitchen_Singles_148.png").convert("RGBA"); st = st.crop(st.getbbox())
        o.alpha_composite(st, (186, 53 - st.height))
    return o


def compose(wi, fi, k=1):
    """ghép phòng giống Home.cs"""
    room = Image.new("RGBA", (AW, AH), DARK)
    wc, ft = wall_col(*WALLS[wi]), floor_tile(*FLOORS[fi])
    for x in range(X0 - 6, X1 + 6, 1):
        room.paste(wc.crop(((x - 4) % 16, 0, (x - 4) % 16 + 1, H)), (x, TOP))
    for y in range(WB, FB):
        for x in range(X0, X1, 48):
            room.paste(ft.crop((0, (y - WB) % 64, 48, (y - WB) % 64 + 1)), (x, y))
    px = room.load()
    for y in range(WB, WB + 3):
        for x in range(X0, X1):
            r, g, b, a = px[x, y]; q = (.72, .82, .9)[y - WB]
            px[x, y] = (int(r * q), int(g * q), int(b * q), 255)
    room.alpha_composite(over(k))
    return room


WALLHUNG = {"tra-tranh", "truong-bando", "ve-tranh", "song-can", "song-ca", "mo-daytim", "caphe-bang", "caphe-open", "caphe-giatreo", "kem-oc", "kem-bang", "kem-muong", "tap-ro",
            "ma-guong", "ma-matna", "baotang-tranh", "baotang-buom"}
UNDER = {"tra-chieu", "mo-tham", "choi-tham"}


def main():
    F = ImageFont.truetype("arial.ttf", 11)
    total = 0
    for k, items in SETS.items():
        for n, im in items:
            im.save(OUT / f"room2-{k}-{n}.png"); total += 1
    for n, im in KEEP.items(): im.save(OUT / f"room2-kv-{n}.png")
    tank("small").save(OUT / "be-ca-trong.png")
    for n, im in BOX.items(): im.save(OUT / f"{n}21.png")
    sl = sellers(); sl.save(OUT / "ban21.png")
    Image.open(OUT / "home-room2.png").convert("RGBA").crop((15, 44, 47, 76)).save(OUT / "chieu21.png")  # chiếu ngủ có sẵn trong ảnh phòng cũ
    pg = Image.new("RGB", (16 * 74, 140), (92, 100, 112)); dr = ImageDraw.Draw(pg)
    for r, k in enumerate(list(SETS) + ["anh Bay"]):
        q = sl.crop((0, r * 32, 16, r * 32 + 32)).resize((64, 128), 0); pg.paste(q, (r * 74 + 4, 10), q); dr.text((r * 74 + 4, 0), k, font=F, fill=(255, 255, 120))
    pg.save(XEM / "nguoiban.png")
    w = Image.new("RGBA", (16 * len(WALLS), H))
    for i, s in enumerate(WALLS): w.paste(wall_col(*s), (i * 16, 0))
    w.save(OUT / "wall21.png")
    f = Image.new("RGBA", (48 * len(FLOORS), 64))
    for i, s in enumerate(FLOORS): f.paste(floor_tile(*s), (i * 48, 0))
    f.save(OUT / "floor21.png")
    for k in WINS: over(k).save(OUT / f"home-over{k}.png")
    print("mon", total, "tuong", len(WALLS), "gach", len(FLOORS))
    # ---------- xem thử: mỗi bộ một phòng ----------
    keys = list(SETS)
    for part in range(3):
        ks = keys[part * 5:part * 5 + 5]
        pg = Image.new("RGB", (AW * 3 * 2 + 30, (AH * 3 + 14) * 3), (40, 40, 48)); dr = ImageDraw.Draw(pg)
        for j, k in enumerate(ks):
            i = keys.index(k)
            room = compose(i + 1, i + 1, 1)
            fx, wx, low = 26, 92, 0
            slots = [(30, 66), (74, 66), (116, 70), (165, 66), (40, 104), (165, 104)]
            ws = [92, 122, 188, 24]
            for n, im in [x for x in SETS[k] if f"{k}-{x[0]}" in UNDER]:
                room.alpha_composite(im, (106 - im.width // 2, 108 - im.height))
            wi = 0; si = 0
            for n, im in SETS[k]:
                t = f"{k}-{n}"
                if t in UNDER: continue
                if t in WALLHUNG:
                    cx = [104, 22, 186, 104][wi]; wi += 1
                    room.alpha_composite(im, (max(10, cx - im.width // 2), max(8, 34 - im.height)))
                else:
                    cx, b = slots[si]; si += 1
                    room.alpha_composite(im, (max(10, min(202 - im.width, cx - im.width // 2)), max(6, b - im.height)))
            x, y = 6 + (j % 2) * (AW * 3 + 12), (j // 2) * (AH * 3 + 14)
            pg.paste(room.convert("RGB").resize((AW * 3, AH * 3), 0), (x, y + 13)); dr.text((x, y), k, font=F, fill=(255, 255, 120))
        pg.save(XEM / f"bo{part}.png")
    # kỷ vật bày thử trong phòng 3
    room = compose(16, 16, 3)
    fl = [n for n in KEEP if n not in KEEPWALL]; x = 14; y = 66
    for n in fl:
        im = KEEP[n]
        if x + im.width > 200: x = 14; y += 44
        room.alpha_composite(im, (x, max(6, min(110, y) - im.height))); x += im.width + 4
    x = 12
    for n in KEEPWALL:
        im = KEEP[n]; room.alpha_composite(im, (x, max(8, 32 - im.height))); x += im.width + 4
    room.convert("RGB").resize((AW * 4, AH * 4), 0).save(XEM / "kyvat.png")
    for n, im in list(KEEP.items()) + list(BOX.items()): print(n, im.size, end="; ")
    print()


if __name__ == "__main__":
    main()

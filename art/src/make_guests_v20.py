"""Bản 2.0: khách ghé phòng trọ và đồ Góp xóm ở công viên. Tất cả GHÉP / CẮT từ LimeZu (đã mua, bắt buộc credit), không vẽ tay.

1. Người: Character Generator của Modern Interiors, chọn áo, tóc cho khớp chân dung (portrait-<mặt>.png).
   anim/ped-<kind>-walk|idle{,-down,-side}  người đi lại (cùng kiểu make_npcs_limezu.py)
   anim/gs/<kind>.png                       3 hàng x 6 khung 16x32: ngồi bệt, cầm điện thoại, đọc sách
2. Đồ khách tặng: props/room2-<mã>.png (Modern Interiors, cỡ 1x như đồ trong phòng)
3. Đồ Góp xóm: props/xom/<mã>.png (Modern Exteriors)
Chạy:  python -X utf8 art/src/make_guests_v20.py   rồi  python -X utf8 art/work/v20/sync.py
"""
import importlib.util
import sys
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "art/final"
CG = Path("F:/moderninteriors-win/2_Characters/Character_Generator")
MI = Path("F:/moderninteriors-win/1_Interiors/16x16/Theme_Sorter_Shadowless_Singles")
ME = Path("F:/modernexteriors-win/Modern_Exteriors_16x16")
EX = ME / "ME_Theme_Sorter_16x16"
AN = ME / "Animated_16x16/Animated_sheets_16x16"

_c = {}
def layer(p):
    if p not in _c:
        _c[p] = Image.open(CG / p).convert("RGBA")
    return _c[p]


def sheet(body, eyes, outfit, hair, acc=()):
    base = layer(f"Bodies/16x16/Body_{body:02d}.png").copy()
    for p in [f"Eyes/16x16/Eyes_{eyes:02d}.png", f"Outfits/16x16/Outfit_{outfit}.png", f"Hairstyles/16x16/Hairstyle_{hair}.png"] + [f"Accessories/16x16/Accessory_{a}.png" for a in acc]:
        im = layer(p)
        base.alpha_composite(im.crop((0, 0) + base.size) if im.size != base.size else im)
    return base


def kid(body, eyes, outfit, hair):
    base = layer(f"Bodies_kids/16x16/Body_{body}_kid.png").copy()
    for p in (f"Eyes_kids/16x16/Eyes_kids_{eyes}.png", f"Outfits_kids/16x16/Outfit_kid_{outfit}.png", f"Hairstyles_kids/16x16/Hairstyle_kid_{hair}.png"):
        base.alpha_composite(layer(p).crop((0, 0) + base.size))
    return base


R, U, L, D = 0, 1, 2, 3
def cell(sh, row, i):
    return sh.crop((i * 16, row * 32, i * 16 + 16, row * 32 + 32))


def save_set(d, frames):
    d.mkdir(parents=True, exist_ok=True)
    for i, f in enumerate(frames):
        f.save(d / f"f{i}.png")


def ped(kind, sh):
    def walk(dn):
        w = [cell(sh, 2, dn * 6 + i) for i in range(6)]
        return [w[1], cell(sh, 1, dn * 6), w[4], w[3]]
    def idle(dn):
        return [cell(sh, 1, dn * 6 + i) for i in range(6)]
    sets = {"walk": walk(U), "walk-down": walk(D), "walk-side": walk(R), "idle": idle(U), "idle-down": idle(D), "idle-side": idle(R)}
    allf = [f for v in sets.values() for f in v]
    bs = [f.getbbox() for f in allf]
    top, bot = min(b[1] for b in bs), max(b[3] for b in bs)
    for suf, v in sets.items():
        save_set(OUT / f"anim/ped-{kind}-{suf}", [f.crop((0, top, 16, bot)) for f in v])
    sets["idle-down"][0].crop((0, top, 16, bot)).save(OUT / f"people/ped-{kind}.png")


def poses(kind, sh):
    s = Image.new("RGBA", (16 * 6, 32 * 3))
    for r, (row, f0) in enumerate(((4, 0), (6, 3), (7, 0))):
        fr = [cell(sh, row, f0 + i) for i in range(6)]
        bot = max(f.getbbox()[3] for f in fr)
        for i, f in enumerate(fr):
            s.alpha_composite(f, (i * 16, r * 32 + 32 - bot))
    s.save(OUT / f"anim/gs/{kind}.png")


# kind: (thân, mắt, áo quần, tóc, phụ kiện). Khớp chân dung: xem art/work/v20/xom/guests.png
NEW = {
    "dinga": (2, 1, "01_06", "08_03", ()),                         # tóc nâu xoăn, áo cam đỏ
    "sau": (2, 1, "11_02", "12_05", ("13_Beard_04",)),            # ông Sáu: tóc bạc, râu, áo nâu nhạt
    "ut": (2, 1, "24_03", "08_07", ()),                            # cô Út: tóc đen xoăn, áo bông xanh ngọc
    "rau": (4, 1, "02_02", "01_07", ("12_Mustache_04",)),          # chú Tư Râu
    "my": (2, 1, "17_03", "10_07", ()),                            # tóc dài mái bằng, áo khoác xanh nhạt
    "duy": (2, 1, "16_03", "05_07", ()),                           # áo đỏ
    "long": (3, 1, "16_02", "17_04", ()),                          # áo cam, tóc bù xù
    "phuc": (3, 1, "10_05", "19_07", ("15_Glasses_01",)),          # đeo kính, áo sọc xanh
    "thao": (2, 1, "14_01", "04_07", ()),                          # áo hồng cam
    "coba": (2, 1, "23_04", "08_05", ()),                          # cô Ba vé số: tóc hoa râm, áo bông xanh lá
    "leu": (4, 1, "20_03", "01_05", ("12_Mustache_05",)),          # chú Năm Lều: áo khoác xanh lá
}
# người có sẵn, chỉ cần thêm tư thế ngồi / đọc / điện thoại (công thức cũ ở make_v13_festival.py)
OLD = {"batu": (2, 1, "25_03", "12_05", ()), "lan": (2, 1, "11_04", "15_04", ()), "chunam": (4, 1, "04_03", "01_05", ("12_Mustache_05",)),
       "chimai": (2, 1, "08_02", "11_07", ("15_Glasses_05",)), "uncle": (4, 1, "05_05", "02_05", ("12_Mustache_01",)),
       "man": (2, 1, "01_02", "01_07", ()), "girl": (2, 1, "08_01", "09_07", ())}

(OUT / "anim/gs").mkdir(parents=True, exist_ok=True)
for k, v in NEW.items():
    s = sheet(*v)
    ped(k, s); poses(k, s)
for k, v in OLD.items():
    poses(k, sheet(*v))
for k, v in {"tit": (3, 1, 2, "4_5"), "nhoc": (3, 1, 5, "6_5"), "be": (2, 1, 4, "1_5")}.items():   # con nít: Tít, một bé trai, một bé gái
    ped(k, kid(*v))
print("nguoi", len(NEW) + 3, "tu the", len(NEW) + len(OLD))


def single(theme, n):
    for p in (MI / theme).glob("*.png"):
        if p.stem.split("_")[-1] == str(n):
            return Image.open(p).convert("RGBA")
    raise SystemExit(f"thieu {theme} {n}")


def ex(theme, name):
    pre = {"3_City_Props": "City_Props", "17_Garden": "Garden", "8_Worksite": "Worksite", "13_School": "School", "11_Camping": "Camping"}[theme]
    return Image.open(EX / f"{theme}_Singles_16x16/ME_Singles_{pre}_16x16_{name}.png").convert("RGBA")


def put(im, path):
    im = im.crop(im.getbbox())
    path.parent.mkdir(parents=True, exist_ok=True)
    im.save(path)
    return im.size


BR, LR, MU, FI, LB, JP, AR, XM = ("4_Bedroom_Singles_Shadowless", "2_Living_Room_Singles_Shadowless", "6_Music_and_Sport_Shadowless", "9_Fishing_Singles_Shadowless",
                                  "5_Classroom_and_Library_Singles_Shadowless", "20_Japanese_Interiors_Singles_Shadowless", "7_Art_Singles_Shadowless", "15_Christmas_Singles_Shadowless")
KEEP = {
    "binh-bong": ex("17_Garden", "Blue_Vase_1_Four_Flowers"), "ban-tra": single(JP, 24), "hu-dua": single(AR, 2), "ca-go": single(FI, 55),
    "day-sao": single(BR, 463), "trong": single(MU, 71), "van-truot": single(BR, 474), "anh-chieu": single(FI, 50), "den-cay": single(LR, 87),
    "moc-ao": single("21_Clothing_Store_Singles_Shadowless", 429), "robot-tit": single(BR, 508), "den-bao": ex("11_Camping", "Lantern_1"), "dia-cau": single(LB, 34), "linh-go": single(XM, 71),
    "giay-khen": single(MU, 108), "bang-ghim": single(LB, 33),
}
for k, im in KEEP.items():
    print(k, put(im, OUT / f"props/room2-{k}.png"), end="  ")
print()

X = OUT / "props/xom"
city = {"den": "Street_Lamp_5", "hoa1": "Flower_Bush_4", "hoa2": "Flower_Bush_5", "hoa3": "Flower_Bush_6", "hoa4": "Flower_Bush_1", "hoa5": "Flower_Bush_2",
        "co1": "Flowers_1", "co2": "Flowers_2", "co3": "Flowers_3", "co4": "Flowers_5", "bocau": "Pigeon_1", "bocau2": "Pigeon_2"}
for k, n in city.items():
    put(ex("3_City_Props", n), X / f"{k}.png")
for k, n in {"cautuot": "School_Yard_Toy_1", "xichdu": "School_Yard_Toy_3", "bapbenh": "School_Yard_Toy_9", "caucong": "School_Yard_Toy_5", "lau": "School_Yard_Toy_13", "bang-choi": "School_Yard_Toy_7"}.items():
    put(ex("13_School", n), X / f"{k}.png")
for k, n in {"gian": "Pergola_Structure", "gian-day": "Pergola_Example", "ghe-hoa": "Flowers_Bench_Horizontal", "ghe-vuong": "Square_Bench", "chau": "Bush_Potted_3"}.items():
    put(ex("17_Garden", n), X / f"{k}.png")
for k, n in {"rao1": "Fence_2_1", "rao2": "Fence_2_2", "rao3": "Fence_2_3", "go": "Stacked_Material_1", "gach": "Stacked_Material_5", "do-nghe": "Tool_Box_1", "xo": "Bucket_1"}.items():
    put(ex("8_Worksite", n), X / f"{k}.png")
put(single(LB, 64), X / "tu-sach.png")
put(single(LB, 69), X / "tu-sach2.png")
# bảng tin: khung bảng trắng (Military Base) + tờ giấy ghim (City Props Info_Sign_5, 6)
b = Image.open(EX / "23_MIlitary_Base_Singles_16x16/23_MIlitary_Base_16x16_Military_Tent_Whiteboard_Blank.png").convert("RGBA")
b = b.crop(b.getbbox())
cork = single(LB, 33); cork = cork.crop(cork.getbbox())
b.alpha_composite(cork.crop((1, 1, min(cork.width - 1, b.width - 5), cork.height - 1)), (3, 3))
b.save(X / "bang.png")
print("bang", b.size, "bang ghim", cork.size)
# đài phun nước chạy nước: khung ngang
f = Image.open(AN / "Fountain_16x16.png").convert("RGBA")
print("fountain sheet", f.size)
f.save(X / "nuoc.png")
sw = Image.open(AN / "Park_Swing_1.png").convert("RGBA"); print("swing", sw.size); sw.save(X / "xichdu-anim.png")
sp = Image.open(AN / "Spring_Swing_1.png").convert("RGBA"); print("spring", sp.size); sp.save(X / "loxo-anim.png")
for n in ("Street_Lamp_16x16", "Street_Lamp_2_16x16", "Street_Lamp_3_16x16", "Pigeon_16x16"):
    im = Image.open(AN / f"{n}.png").convert("RGBA"); print(n, im.size, end=" ")
print()

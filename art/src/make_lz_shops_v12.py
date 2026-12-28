"""Vỏ quán đúng nghề cho map 2, map 3 và thị trấn (trước đây vỏ bốc ngẫu nhiên: nhà thuốc ra tiệm súng, tiệm phở ra phòng gym).
Khung nhà và đồ bày trước cửa đều từ LimeZu; chỉ bảng hiệu là ghép icon món của game (ui/sign-icons.png).
Ra: art/final/buildings/{m2,m3}-q-<mã món>.png, town-{cafe,household,tools,eatery}.png.  Chạy: python -X utf8 art/src/make_lz_shops_v12.py"""
import re
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
ME = Path("F:/modernexteriors-win/Modern_Exteriors_16x16/ME_Theme_Sorter_16x16")
FM = ME / "5_Floor_Modular_Building_Singles_16x16"
MK = ME / "9_Shopping_Center_and_Markets_Singles_16x16"
SING = Path("F:/moderninteriors-win/1_Interiors/16x16/Theme_Sorter_Singles")
OUT = ROOT / "art/final/buildings"
INK = (58, 58, 80, 255)
icons = Image.open(ROOT / "art/final/ui/sign-icons.png").convert("RGBA")
crop = lambda im: im.crop(im.getbbox())


def single(theme, n):
    d = next(p for p in SING.iterdir() if p.name.startswith(f"{theme}_"))
    return crop(Image.open(next(p for p in d.glob("*.png") if re.search(rf"(?<!\d){n}\.png$", p.name))).convert("RGBA"))


def market(i):
    return crop(Image.open(MK / f"ME_Singles_Shopping_Center_and_Markets_16x16_Market_Small_{i}.png").convert("RGBA"))


def board(icon, back):
    """bảng hiệu: khung tối, mép trên sáng, nền một màu, icon ở giữa (kiểu bảng MARKET của bộ)"""
    im = Image.new("RGBA", (44, 22))
    d = ImageDraw.Draw(im)
    d.rectangle((0, 2, 43, 21), fill=INK); d.rectangle((4, 0, 7, 2), fill=INK); d.rectangle((36, 0, 39, 2), fill=INK)
    d.rectangle((1, 3, 42, 20), fill=(202, 206, 224, 255)); d.rectangle((2, 4, 41, 19), fill=back)
    d.line((2, 4, 41, 4), fill=tuple(min(255, c + 30) for c in back[:3]) + (255,)); d.line((2, 19, 41, 19), fill=tuple(int(c * .78) for c in back[:3]) + (255,))
    im.alpha_composite(icon, ((44 - icon.width) // 2, 3 + (18 - icon.height) // 2))
    return im


def shop(base, sign=None, front=(), roof=None):
    b = market(base) if isinstance(base, int) else base
    out = b.copy()
    # che bảng STORE có sẵn: kéo dải tường bên cạnh qua
    if isinstance(base, int):
        y0 = b.height - 50
        strip = b.crop((b.width // 2 - 3, y0, b.width // 2 - 1, y0 + 12))
    if roof is not None:
        out.alpha_composite(roof, ((b.width - roof.width) // 2, 14))
    if sign is not None:
        out.alpha_composite(sign, ((b.width - sign.width) // 2 if not isinstance(base, int) else 2, b.height - 58))
    pad = 6 if front else 0   # đồ bày nhô ra vỉa hè một chút
    r = Image.new("RGBA", (out.width, out.height + pad))
    r.alpha_composite(out)
    for im, x in front:
        r.alpha_composite(im, (x, r.height - im.height))
    return r


ic = lambda k: icons.crop((k * 16, 0, k * 16 + 16, 16))
S = lambda h: tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,)
stool = single(2, 93)
fruit = [single(16, 409 + k) for k in (0, 2, 3)]
bait = [crop(Image.open(FM / f"ME_Singles_Floor_Modular_Building_16x16_Roof_Props_{i}.png").convert("RGBA")) for i in range(1, 17)]
for i, p in enumerate(bait): print("roof prop", i + 1, p.size)
bak = {}
for m, g, r in (("m2", 1, 3), ("m3", 5, 1)):
    gf = Image.open(FM / f"ME_Singles_Floor_Modular_Building_16x16_Ground_Floor_Bakery_{g}.png").convert("RGBA")
    gf = gf.crop((0, gf.getbbox()[1], gf.width, gf.height))
    rf = Image.open(FM / f"ME_Singles_Floor_Modular_Building_16x16_Roof_{r}.png").convert("RGBA")
    rf = rf.crop((0, rf.getbbox()[1], rf.width, rf.height))
    im = Image.new("RGBA", (rf.width, 60 + 48))
    im.alpha_composite(rf.crop((0, 0, rf.width, 12))); im.alpha_composite(rf.crop((0, rf.height - 48, rf.width, rf.height)), (0, 12)); im.alpha_composite(gf, (0, im.height - gf.height))
    bak[m] = im
for m, v in (("m2", dict(tea=3, com=10, pho=11, flower=1, pizza=9, med=2, parcel=12)), ("m3", dict(tea=10, com=7, pho=5, flower=2, pizza=6, med=8, parcel=4))):
    stalls = single(16, 423), single(16, 424)
    q = {
        "tea": shop(v["tea"], board(ic(2), S("f2a3bb")), ((stool, 48), (stool, 62))),
        "com": shop(v["com"], board(ic(0), S("c9483c")), ((stool, 46), (stool, 62))),
        "pho": shop(v["pho"], board(ic(1), S("e0913c")), ((stool, 46), (stool, 62))),
        "flower": shop(v["flower"], board(ic(7), S("8cc65c")), ((stalls[0], 44), (single(16, 441), 2), (single(16, 445), 30))),
        "pizza": shop(v["pizza"], board(ic(4), S("f1e3c2"))),
        "med": shop(v["med"], board(ic(5), S("f4f4f8")), ()),
        "parcel": shop(v["parcel"], board(ic(6), S("5a86c9")), ((fruit[0], 42), (fruit[1], 54), (fruit[2], 66))),
        "cake": bak[m],
    }
    for k, im in q.items():
        crop(im).save(OUT / f"{m}-q-{k}.png")

cup = single(19, 103)
shop(9, board(cup, S("8a5a3c")), ((stool, 46), (stool, 62))).save(OUT / "town-cafe.png")
shop(3, board(crop(single(2, 72)), S("9fd3e6")), ((single(2, 81), 44), (single(2, 116), 62))).save(OUT / "town-household.png")
crop(Image.open(ME / "4_Generic_Building_Singles_16x16/ME_Singles_Generic_Building_16x16_Hardware_Store_Example.png").convert("RGBA")).save(OUT / "town-tools.png")
e = crop(Image.open(next((ME / "24_Additional_Houses_Singles_16x16").glob("*Japanese_House*16x16.png"))).convert("RGBA")) if not (ROOT / "art/work/v12/eatery0.png").exists() else Image.open(ROOT / "art/work/v12/eatery0.png")
if not (ROOT / "art/work/v12/eatery0.png").exists():
    e = Image.open(OUT / "town-eatery.png").convert("RGBA"); e.save(ROOT / "art/work/v12/eatery0.png")
e = e.convert("RGBA"); e.alpha_composite(board(ic(0), S("c9483c")), (34, e.height - 62)); e.save(OUT / "town-eatery.png")

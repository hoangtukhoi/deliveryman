"""Bản 1.5: vỏ quán đúng nghề cho map 5 Phố Mới Sao Mai (giống make_lz_shops_v12.py cho map 2/3).
Khung là tiệm vừa Market_Medium của LimeZu (đã hạ mái như m5-market-*), bảng MARKET được che bằng bảng hiệu icon món
(ui/sign-icons.png); đồ bày trước cửa lấy từ LimeZu Interiors. Tiệm bánh ghép tầng trệt Bakery + mái Floor-Modular.
Ra: art/final/buildings/m5-q-<mã món>.png, art/work/v15/m5_shops.png (ảnh soát).
Chạy: python -X utf8 art/src/make_lz_shops_v15.py"""
import re
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
ME = Path("F:/modernexteriors-win/Modern_Exteriors_16x16/ME_Theme_Sorter_16x16")
FM = ME / "5_Floor_Modular_Building_Singles_16x16"
MK = ME / "9_Shopping_Center_and_Markets_Singles_16x16"
SING = Path("F:/moderninteriors-win/1_Interiors/16x16/Theme_Sorter_Singles")
OUT = ROOT / "art/final/buildings"
WORK = ROOT / "art/work/v15"
INK = (58, 58, 80, 255)
MAXH = 124
icons = Image.open(ROOT / "art/final/ui/sign-icons.png").convert("RGBA")
crop = lambda im: im.crop(im.getbbox())
ic = lambda k: icons.crop((k * 16, 0, k * 16 + 16, 16))
S = lambda h: tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,)


def single(theme, n):
    d = next(p for p in SING.iterdir() if p.name.startswith(f"{theme}_"))
    return crop(Image.open(next(p for p in d.glob("*.png") if re.search(rf"(?<!\d){n}\.png$", p.name))).convert("RGBA"))


def low_roof(im, maxh=MAXH):
    if im.height <= maxh:
        return im
    cut = im.height - maxh
    out = Image.new("RGBA", (im.width, maxh))
    out.alpha_composite(im.crop((0, 0, im.width, 14)), (0, 0))
    out.alpha_composite(im.crop((0, 14 + cut, im.width, im.height)), (0, 14))
    return out


def medium(i):
    return low_roof(crop(Image.open(MK / f"ME_Singles_Shopping_Center_and_Markets_16x16_Market_Medium_{i}.png").convert("RGBA")))


def board(icon, back, w=48, h=24):
    """bảng hiệu cùng kiểu map 2/3, to hơn chút cho vừa chỗ bảng MARKET"""
    im = Image.new("RGBA", (w, h))
    d = ImageDraw.Draw(im)
    d.rectangle((0, 2, w - 1, h - 1), fill=INK); d.rectangle((5, 0, 8, 2), fill=INK); d.rectangle((w - 9, 0, w - 6, 2), fill=INK)
    d.rectangle((1, 3, w - 2, h - 2), fill=(202, 206, 224, 255)); d.rectangle((2, 4, w - 3, h - 3), fill=back)
    d.line((2, 4, w - 3, 4), fill=tuple(min(255, c + 30) for c in back[:3]) + (255,))
    d.line((2, h - 3, w - 3, h - 3), fill=tuple(int(c * .78) for c in back[:3]) + (255,))
    im.alpha_composite(icon, ((w - icon.width) // 2, 3 + (h - 4 - icon.height) // 2))
    return im


def shop(i, sign, front=()):
    b = medium(i)
    out = b.copy()
    out.alpha_composite(sign, ((b.width - sign.width) // 2, 56))
    pad = 6 if front else 0  # đồ bày nhô ra vỉa hè một chút
    r = Image.new("RGBA", (out.width, out.height + pad))
    r.alpha_composite(out)
    for im, x in front:
        r.alpha_composite(im, (x, r.height - im.height))
    return r


def bakery(g, rf_i):
    gf = Image.open(FM / f"ME_Singles_Floor_Modular_Building_16x16_Ground_Floor_Bakery_{g}.png").convert("RGBA")
    gf = gf.crop((0, gf.getbbox()[1], gf.width, gf.height))
    rf = Image.open(FM / f"ME_Singles_Floor_Modular_Building_16x16_Roof_{rf_i}.png").convert("RGBA")
    rf = rf.crop((0, rf.getbbox()[1], rf.width, rf.height))
    im = Image.new("RGBA", (rf.width, 60 + 48))
    im.alpha_composite(rf.crop((0, 0, rf.width, 12))); im.alpha_composite(rf.crop((0, rf.height - 48, rf.width, rf.height)), (0, 12))
    im.alpha_composite(gf, (0, im.height - gf.height))
    return im


stool = single(2, 93)
fruit = [single(16, 409 + k) for k in (0, 2, 3)]
stalls = single(16, 423)
q = {
    "tea": shop(3, board(ic(2), S("f2a3bb")), ((stool, 6), (stool, 20), (stool, 82), (stool, 96))),
    "com": shop(9, board(ic(0), S("c9483c")), ((stool, 8), (stool, 22), (stool, 84))),
    "pho": shop(10, board(ic(1), S("e0913c")), ((stool, 8), (stool, 86), (stool, 98))),
    "flower": shop(1, board(ic(7), S("8cc65c")), ((stalls, 2), (single(16, 441), 84), (single(16, 445), 96))),
    "pizza": shop(5, board(ic(4), S("f1e3c2"))),
    "med": shop(7, board(ic(5), S("f4f4f8"))),
    "parcel": shop(11, board(ic(6), S("5a86c9")), ((fruit[0], 4), (fruit[1], 16), (fruit[2], 88))),
    "cake": bakery(8, 7),
}
sheet = Image.new("RGBA", (sum(im.width + 6 for im in q.values()), max(im.height for im in q.values())), (60, 60, 70, 255))
x = 0
for k, im in q.items():
    im = crop(im)
    im.save(OUT / f"m5-q-{k}.png")
    print(f"m5-q-{k}", im.size)
    sheet.alpha_composite(im, (x, sheet.height - im.height)); x += im.width + 6
sheet.resize((sheet.width * 2, sheet.height * 2), Image.NEAREST).save(WORK / "m5_shops.png")

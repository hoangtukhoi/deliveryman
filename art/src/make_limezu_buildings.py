"""Nhà cửa lấy từ bộ LimeZu Modern Exteriors (đã mua; cho dùng thương mại, bắt buộc ghi credit LimeZu).

Chỉ lấy nhà vừa dãy phố của map 1: cao <= ~122 px (dãy nhà cao 7 ô = 112 px, cao hơn thì mái che hẻm).
Ra art/final/buildings/lz-*.png, cắt sát.
  lz-store-1..12 : cửa hàng nhỏ (Market_Small), 80 x ~120
  lz-house-1     : nhà nâu 1 tầng, bồn hoa (Condo_3_44), 96 x 115
  lz-house-2     : nhà nâu 2 tầng, mái phẳng cắt mỏng lại cho vừa (96 x 119)
Chạy:  python -X utf8 art/src/make_limezu_buildings.py
"""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
ME = Path("F:/modernexteriors-win/Modern_Exteriors_16x16/ME_Theme_Sorter_16x16")
OUT = ROOT / "art/final/buildings"


def tight(im):
    return im.crop(im.getbbox())


def save(name, im):
    im.save(OUT / f"{name}.png")
    print(name, im.size)


for i in range(1, 13):
    im = Image.open(ME / f"9_Shopping_Center_and_Markets_Singles_16x16/ME_Singles_Shopping_Center_and_Markets_16x16_Market_Small_{i}.png")
    save(f"lz-store-{i}", tight(im.convert("RGBA")))

save("lz-house-1", tight(Image.open(ME / "4_Generic_Building_Singles_16x16/ME_Singles_Generic_Building_16x16_Condo_3_44.png").convert("RGBA")))

sheet = Image.open(ME / "4_Generic_Buildings_16x16.png").convert("RGBA")
two = tight(sheet.crop((360, 390, 470, 560)))  # 96 x 160: mái 0-72, tầng 2, tầng trệt
# giữ viền trên của mái (0-14) rồi nối thẳng vào mép dưới mái (56-...): mái còn một dải mỏng như lan can sân thượng
top, rest = two.crop((0, 0, two.width, 15)), two.crop((0, 56, two.width, two.height))
out = Image.new("RGBA", (two.width, top.height + rest.height))
out.alpha_composite(top, (0, 0))
out.alpha_composite(rest, (0, top.height))
save("lz-house-2", out)

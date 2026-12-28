"""Bản 1.8: vật cản minigame Bắt gà, thay mâm/ghế vẽ AI bằng thúng và thùng rau LimeZu Modern Exteriors (không vẽ tay).
Ra: art/final/props/mini/chick-basket.png, chick-crate.png.  Chạy: python -X utf8 art/src/make_lz_chicken_v18.py"""
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "art/final/props/mini"
ME = Path("F:/modernexteriors-win/Modern_Exteriors_16x16/ME_Theme_Sorter_16x16")


def crop(p):
    im = Image.open(p).convert("RGBA")
    return im.crop(im.getbbox())


crop(ME / "11_Camping_Singles_16x16/ME_Singles_Camping_16x16_Basket_2.png").save(OUT / "chick-basket.png")
crop(ME / "17_Garden_Singles_16x16/ME_Singles_Garden_16x16_Wood_Box_Full_2.png").save(OUT / "chick-crate.png")
for n in ("chick-basket", "chick-crate"):
    print(n, Image.open(OUT / f"{n}.png").size)

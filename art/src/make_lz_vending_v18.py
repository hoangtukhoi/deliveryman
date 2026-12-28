"""Bản 1.8: máy bán nước ở ga Sao Mai, cắt từ LimeZu Modern Exteriors bộ Subway and Train Station (không vẽ tay).
Ra: art/final/props/vending-front.png, vending-left.png.  Chạy: python -X utf8 art/src/make_lz_vending_v18.py"""
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SB = Path("F:/modernexteriors-win/Modern_Exteriors_16x16/ME_Theme_Sorter_16x16/20_Subway_and_Train_Station_Singles_16x16")
P = "ME_Singles_Subway_and_Train_Station_16x16_Drink_Machine_"
for side in ("Front", "Left"):
    im = Image.open(SB / (P + side + ".png")).convert("RGBA")
    im.crop(im.getbbox()).save(ROOT / f"art/final/props/vending-{side.lower()}.png")
print("ok")

"""Bản 1.8: chậu cây cửa sổ trong phòng trọ, cắt từ LimeZu Modern Exteriors bộ Garden (không vẽ tay).
Ra: art/final/props/pot/<giai đoạn>.png.  Chạy: python -X utf8 art/src/make_lz_pot_v18.py"""
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "art/final/props/pot"
GA = Path("F:/modernexteriors-win/Modern_Exteriors_16x16/ME_Theme_Sorter_16x16/17_Garden_Singles_16x16")
P = "ME_Singles_Garden_16x16_"
OUT.mkdir(parents=True, exist_ok=True)

files = {"s0": "Big_Sprout_Vase_2", "s1": "Big_Sprout_Vase_6", "s2": "Big_Sprout_Vase_7",
         "blue": "Big_Light_Blue_Flower_Vase", "pink": "Big_Pink_Flower_Vase", "red": "Big_Red_Flower_Vase",
         "white": "Big_White_Flower_Vase", "yellow": "Big_Yellow_Flower_Vase", "sun": "Big_Sunflower_Vase"}
for k, f in files.items():
    Image.open(GA / (P + f + ".png")).convert("RGBA").save(OUT / f"{k}.png")  # giữ nguyên khung 16x32 để chậu đứng cùng chỗ
print(len(files), "files")

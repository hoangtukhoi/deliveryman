"""Bản 1.8: ghế nghỉ trong công viên, cắt từ LimeZu Modern Exteriors bộ City Props (không vẽ tay).
Ra: art/final/props/bench.png.  Chạy: python -X utf8 art/src/make_lz_bench_v18.py"""
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
G = Path("F:/modernexteriors-win/Modern_Exteriors_16x16/ME_Theme_Sorter_16x16/3_City_Props_Singles_16x16")
for src, dst in (("Bench_2", "bench"),):
    im = Image.open(G / f"ME_Singles_City_Props_16x16_{src}.png").convert("RGBA")
    im.crop(im.getbbox()).save(ROOT / f"art/final/props/{dst}.png")
print("ok")

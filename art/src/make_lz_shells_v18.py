"""Bản 1.8: vỏ sò, sao biển cho Sổ vỏ sò ở Biển Hạnh Phúc, cắt từ LimeZu Modern Exteriors bộ Beach (không vẽ tay).
Ra: art/final/props/shells/<mã>.png.  Chạy: python -X utf8 art/src/make_lz_shells_v18.py"""
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "art/final/props/shells"
BE = Path("F:/modernexteriors-win/Modern_Exteriors_16x16/ME_Theme_Sorter_16x16/21_Beach_Singles_16x16")
P = "21_Beach_16x16_"
OUT.mkdir(parents=True, exist_ok=True)


def crop(name):
    im = Image.open(BE / (P + name + ".png")).convert("RGBA")
    return im.crop(im.getbbox())


n = 0
for col in ("Brown", "Grey", "White", "Pink", "Ice_White", "Gold", "Gold_Blue"):
    for shape, f in (("1", "Shell_1_Vers_1"), ("2", "Shell_2_Vers_1"), ("3", "Shell_3")):
        crop(f"{col}_{f}").save(OUT / f"{col.lower()}-{shape}.png"); n += 1
for col in ("Blue", "Green", "Purple", "Yellow"):
    crop(f"{col}_Big_Starfish").save(OUT / f"star-{col.lower()}.png"); n += 1
print(n, "files", Image.open(OUT / "brown-1.png").size, Image.open(OUT / "star-blue.png").size)

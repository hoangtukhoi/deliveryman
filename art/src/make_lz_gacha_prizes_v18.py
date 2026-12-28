"""Bản 1.8: 12 món trong trứng nhựa máy gacha ga Sao Mai. CẮT TỪ LimeZu Modern Interiors (không vẽ tay):
Bedroom (gấu bông, xe đồ chơi), Music and Sport (bóng, cúp), Museum (tượng gỗ).
Ra: art/final/props/gacha/<id>.png.  Chạy: python -X utf8 art/src/make_lz_gacha_prizes_v18.py"""
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
B = Path("F:/moderninteriors-win/1_Interiors/16x16/Theme_Sorter_Shadowless_Singles")
D = {p.name.split("_")[0]: p for p in B.iterdir()}
PICK = {"bear": ("4", 301), "bear_pink": ("4", 302), "bear_red": ("4", 304), "wbear": ("4", 305), "wbear_pink": ("4", 306),
        "wbear_green": ("4", 313), "car_blue": ("4", 455), "car_red": ("4", 456), "globe": ("6", 78), "ball": ("6", 90),
        "cup": ("6", 138), "statue": ("22", 292)}
out = ROOT / "art/final/props/gacha"
out.mkdir(parents=True, exist_ok=True)
for id_, (t, n) in PICK.items():
    im = Image.open(next(D[t].glob(f"*_{n}.png"))).convert("RGBA")
    im.crop(im.getbbox()).save(out / f"{id_}.png")
print("ok", len(PICK))

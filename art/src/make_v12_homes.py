"""Nhà dân cho cả 4 map: gỡ bảng STORE và cây ATM khỏi vỏ LimeZu, thêm vài màu tường, để nhà khách không còn giống cửa hàng.
Ra: art/final/buildings/{lz-home-1..6, town-home-1..5, m2-home-1..12}.png.  Chạy: python -X utf8 art/src/make_v12_homes.py (sau các script tạo vỏ gốc)"""
import colorsys
from pathlib import Path
from PIL import Image

OUT = Path(__file__).resolve().parents[2] / "art/final/buildings"
load = lambda n: Image.open(OUT / f"{n}.png").convert("RGBA")


def no_sign(n):
    """che bảng STORE bằng mái hiên cắt từ mái hiên cửa sổ của chính căn đó"""
    im = load(n); b = 0
    y = 73 + b
    for x0, x1, to in ((40, 56, 9), (60, 74, 25)):
        im.paste(im.crop((x0, y, x1, y + 15)), (to, 67 + b))
    return im


def no_atm(im):
    im.paste(im.crop((78, 91, 105, 124)), (6, 91)); return im


def tint(im, dh, ds, dv):
    im = im.copy(); px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if a and s > .3 and (h < .06 or h > .93):  # chỉ đổi gạch đỏ, giữ cửa gỗ và viền xanh
                r, g, b = (round(c * 255) for c in colorsys.hsv_to_rgb((h + dh) % 1, min(1, s * ds), min(1, v * dv)))
                px[x, y] = (r, g, b, a)
    return im


for i, n in enumerate((1, 3, 5, 7, 9, 11)): no_sign(f"lz-store-{n}").save(OUT / f"lz-home-{i + 1}.png")
for i in range(1, 6): no_sign(f"town-small-{i}").save(OUT / f"town-home-{i}.png")
k = 0
for dh, ds, dv in ((0, 1, 1), (.08, .62, 1.12), (.56, .5, .95)):  # gạch đỏ, vàng đất, xanh xám
    for n in (21, 22, 23, 24):
        im = load(f"m2-shop-{n}")
        if n in (21, 24): no_atm(im)
        k += 1; tint(im, dh, ds, dv).save(OUT / f"m2-home-{k}.png")
print("xong", k)

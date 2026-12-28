"""Đeo vòng cổ đỏ + chuông vàng cho 10 con mèo: props/catw-<mã>.png -> props/catc-<mã>.png (cùng dải 42 khung).

Chạy:  python -X utf8 art/src/make_cat_collar_v19.py
Đường vòng cổ lấy theo cái vòng Gemini đã vẽ sẵn trên con Sushi (10 con cùng dáng). Chỗ móc dây ở CatPet.Ring phải khớp với đây.
"""
from pathlib import Path
from PIL import Image

P = Path(__file__).resolve().parents[2] / "art/final/props"
RED, DARK, GOLD, GOLD2 = (226, 50, 56, 255), (128, 24, 44, 255), (255, 214, 82, 255), (190, 124, 40, 255)
SIDE = ([(11, 14), (11, 15), (10, 15), (10, 16), (9, 16), (9, 17), (8, 17), (7, 17), (7, 18), (6, 18)], [(12, 15), (11, 16), (10, 17), (9, 18), (8, 18)], (7, 19))
DOWN = ([(8, 18), (9, 19), (10, 19), (11, 19), (12, 19), (13, 19), (14, 19), (15, 19), (16, 18)], [(9, 20), (10, 20), (11, 20), (14, 20), (15, 20)], (12, 20))
UP = ([(8, 12), (9, 13), (10, 13), (11, 13), (12, 13), (13, 13), (14, 13), (15, 13), (16, 13), (17, 12)], [(x, 14) for x in range(9, 17)], None)
SIT = ([(6, 15), (7, 15), (8, 16), (9, 16), (10, 16), (11, 16), (12, 16), (13, 16), (14, 15), (15, 15)], [(8, 17), (9, 17), (12, 17), (13, 17)], (10, 17))
# liếm lông: chân đưa lên che bớt phần giữa vòng
L0 = ([(6, 15), (7, 16), (8, 16), (9, 16), (10, 16), (11, 16), (12, 16), (13, 15)], [(11, 17), (12, 17)], None)
L1 = ([(6, 15), (7, 16), (12, 16), (13, 16), (14, 15)], [(12, 17), (13, 17)], None)
L4 = ([(7, 16), (8, 17), (9, 17), (10, 17), (11, 17)], [(9, 18), (10, 18)], None)
ROWS = [[SIDE] * 6, [DOWN] * 6, [UP] * 6, [SIT] * 6, [L0, L1, L1, L1, L4, SIT]]

for f in sorted(P.glob("catw-*.png")):
    im = Image.open(f).convert("RGBA")
    for r, row in enumerate(ROWS):
        for k, (main, sh, bell) in enumerate(row):
            ox = (r * 6 + k) * 26
            for pts, c in ((sh, DARK), (main, RED)):
                for x, y in pts:
                    if im.getpixel((ox + x, y))[3]:
                        im.putpixel((ox + x, y), c)
            if bell:
                x, y = bell
                for dx, dy, c in ((0, 0, GOLD), (1, 0, GOLD), (0, 1, GOLD), (1, 1, GOLD2)):
                    im.putpixel((ox + x + dx, y + dy), c)
    im.save(P / f.name.replace("catw-", "catc-"))

"""Icon hạt mèo, pate (Gemini vẽ) -> art/final/icons/i-<mã>.png 32x32, cùng cách thu nhỏ với make_item_icons.py.
Chạy: python -X utf8 art/src/make_cat_food_icons_v19.py"""
from PIL import Image
from make_item_icons import OUT, RAW, icon
for n in ("hat-meo", "pate"):
    im = Image.open(RAW / f"cat-{n}_v1.png").convert("RGB")
    if n == "pate":   # nút của trang web dính ở mép trên
        im.paste((255, 0, 255), (0, 0, 220, 21))
    icon(im.resize((880, 880), 0)).save(OUT / f"i-{n}.png")

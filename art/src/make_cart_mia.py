"""Xe nước mía vẽ tay bằng bản đồ ký tự (bản Gemini thu nhỏ bị nhòe máy ép).

Mẫu: art/raw/props/vendor-carts_v2.png (nửa phải). Cùng dáng với xe bánh mì đã duyệt (19 x 28, đứng thẳng,
bánh xe 2 bên, chân khung dưới): bó mía vàng xanh trên nóc, thùng thép xám, bánh ép tròn có trục,
vòi rót và ly nước mía, kệ dưới.
Ra: art/final/props/cart-mia.png. Chạy: python art/src/make_cart_mia.py
"""
import json
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
PAL = {}


def _walk(d):
    for k, v in d.items():
        if isinstance(v, str) and v.startswith("#"):
            PAL[k] = tuple(int(v[i:i + 2], 16) for i in (1, 3, 5)) + (255,)
        elif isinstance(v, dict):
            _walk(v)


_walk(json.loads((ROOT / "art/palette.json").read_text(encoding="utf8")))

CODE = {"#": "outline", "L": "metal-light", "M": "metal", "m": "metal-dark", "g": "leaf-light", "G": "leaf",
        "Y": "wall-yellow-light", "y": "wall-yellow", "Z": "wall-yellow-dark", "w": "white", "C": "concrete-light",
        "c": "concrete", "k": "asphalt-deep", "a": "asphalt", "A": "asphalt-light"}

MAP = [
    "...................",
    "...#############...",
    "..#gYgggggYggggg#..",
    ".#GGGyGGGGGGyGGGG#.",
    ".#ggggggYgggggggYg#",
    ".#GGyGGGGGGGyGGGG#.",
    "..#LLLLLLLLLLLLL#..",
    "..#LMMMMMMMMMMMm#..",
    "..#L#####MMMMMMm#..",
    "..#L#mmm#MMMMMMm#..",
    ".##L#mCm#MMMMMMm##.",
    "#a#L#CkC#MM#M#Mm#a#",
    "#k#L#mCm#M#wYw#m#k#",
    "#a#L#####M#yyy#m#a#",
    "#k#LM#k#MM#ZyZ#m#k#",
    ".##LMM#MMMM###Mm##.",
    "..#LMMMMMMMMMMMm#..",
    "..#LMMMMMMMMMMMm#..",
    "..#mmmmmmmmmmmmm#..",
    "..#kkkkkkkkkkkkk#..",
    "..#aAAAAAAAAAAAa#..",
    "..#M###########M#..",
    "..#M#..####...#M#..",
    "..#M#..#yZ#...#M#..",
    "..#M#..####...#M#..",
    "..#M#.........#M#..",
    "..###.........###..",
    "...................",
]


def main():
    h, w = len(MAP), len(MAP[0])
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    for y, r in enumerate(MAP):
        assert len(r) == w, (y, r)
        for x, c in enumerate(r):
            if c != ".":
                im.putpixel((x, y), PAL[CODE[c]])
    out = ROOT / "art/final/props"
    im.save(out / "cart-mia.png")
    print("cart-mia", im.size)


if __name__ == "__main__":
    main()

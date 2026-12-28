"""Cá trong trò Vớt cá (hội chợ): 16x9, vẽ ở cỡ điểm 2x như cả game, 2 khung vẫy đuôi.  python -X utf8 art/src/make_v13_fish.py"""
from pathlib import Path
from PIL import Image
OUT = Path(__file__).resolve().parents[1] / "final/fest"
ROWS = ["......ddd.......", "dd...dcccdd.....", "dcd.dclllccdd...", ".dcdclllllcccd..", "..dcccccccwkccd.", ".dcdccccccwkccd.", "dcd.dccbbbbbbd..", "dd...ddbbbdd....", "......ddd......."]
COL = {"orange": ("a8481c", "f08a32", "ffc06a", "ffe6c0"), "red": ("7c1c28", "d23c3c", "f47a5c", "ffd8c8"), "gold": ("a8741c", "f6c63c", "ffec94", "fff6d0")}
h = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4)) + (255,)
for n, (d, c, l, b) in COL.items():
    pal = {"d": h(d), "c": h(c), "l": h(l), "b": h(b), "w": (255, 255, 255, 255), "k": h("1c1a26")}
    for f in range(2):
        im = Image.new("RGBA", (16, 10))
        for y, r in enumerate(ROWS):
            for x, ch in enumerate(r):
                if ch != ".": im.putpixel((x, y + (f if x < 4 else 0)), pal[ch])
        im.save(OUT / f"pondfish-{n}{f}.png")

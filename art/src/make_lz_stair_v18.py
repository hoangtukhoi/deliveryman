"""Bản 1.8: hình cho minigame Leo 25 tầng (StairClimb), cắt từ LimeZu Modern Interiors (không vẽ tay).
Ra: art/final/props/mini/stair-wall.png (ô tường 16x16), stair-door.png, stair-door2.png, stair-mat.png.
Chạy: python -X utf8 art/src/make_lz_stair_v18.py"""
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "art/final/props/mini"
MI = Path("F:/moderninteriors-win/1_Interiors/16x16")
CONDO = MI / "Theme_Sorter_Singles/26_Condominium_Singles"


def load(p):
    return Image.open(p).convert("RGBA")


def crop(im):
    return im.crop(im.getbbox())


walls = load(MI / "Room_Builder_subfiles/Room_Builder_Walls_16x16.png")
WALL_ROW = 224                         # tường vữa be có hạt (cột 1, hàng 8)
walls.crop((16, WALL_ROW + 8, 32, WALL_ROW + 24)).save(OUT / "stair-wall.png")
crop(load(CONDO / "Condominium_Singles_85.png")).save(OUT / "stair-door.png")
crop(load(CONDO / "Condominium_Singles_86.png")).save(OUT / "stair-door2.png")
crop(load(CONDO / "Condominium_Singles_65.png")).save(OUT / "stair-mat.png")
for n in ("stair-wall", "stair-door", "stair-door2", "stair-mat"):
    print(n, Image.open(OUT / f"{n}.png").size)

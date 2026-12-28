"""Đồ vật Bãi Sông Lau lấy từ bộ LimeZu Modern Exteriors (credit LimeZu bắt buộc).

Ra art/final/props/river/lz/*.png (cắt sát) và cây xoài props/river/tree-mango(-ripe).png.
Mặt đất, cầu gỗ, hàng rào: make_river_world.py dán thẳng từ bộ asset vào nền.
Chạy:  python -X utf8 art/src/make_limezu_river_props.py
"""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
ME = Path("F:/modernexteriors-win/Modern_Exteriors_16x16/ME_Theme_Sorter_16x16")
OUT = ROOT / "art/final/props/river/lz"
OUT.mkdir(parents=True, exist_ok=True)

CAMP = "11_Camping_Singles_16x16/ME_Singles_Camping_16x16_"
CITY = "3_City_Props_Singles_16x16/ME_Singles_City_Props_16x16_"
VEH = "10_Vehicles_Singles_16x16/ME_Singles_Vehicles_16x16_"

PICK = {
    # cây, bụi, đá
    "tree-big-1": CAMP + "Tree_157", "tree-big-2": CAMP + "Tree_158",
    "tree-round-1": CAMP + "Tree_38", "tree-round-2": CAMP + "Tree_50", "tree-round-3": CAMP + "Tree_73",
    "tree-wide": CAMP + "Tree_133", "pine-1": CAMP + "Tree_182", "pine-2": CAMP + "Tree_183",
    "bush-big-1": CAMP + "Tree_121", "bush-big-2": CAMP + "Tree_122",
    "bush-1": CAMP + "Tree_170", "bush-2": CAMP + "Tree_171", "bush-3": CAMP + "Tree_172",
    "berry-1": CAMP + "Tree_254", "berry-2": CAMP + "Tree_256",
    "rock-1": CAMP + "Rock_2", "rock-2": CAMP + "Rock_3", "rock-3": CAMP + "Rock_8", "rock-4": CAMP + "Rock_5",
    "stump": CAMP + "Stump_1", "cut-wood": CAMP + "Cut_Wood_1", "mushrooms": CAMP + "Mushrooms_1",
    "sign": CAMP + "Sign_1", "floating-wood": CAMP + "Floating_Wood_3",
    # cầu câu
    "buoy": CAMP + "Life_Buoy_1", "fish-bucket": CAMP + "Fish_Bucket_1", "fish-crate": CAMP + "Fish_Crate_1",
    "pier-barrel": CAMP + "Pier_Barrel_3", "pier-pole": CAMP + "Pier_Pole_1",
    "boat": VEH + "Boat_1_Down_1",
    # bãi phế liệu
    "shack": CITY + "Junk_Shack_1",
    "wreck-1": CITY + "Car_Wreck_1", "wreck-2": CITY + "Car_Wreck_3", "wreck-3": CITY + "Car_Wreck_10", "wreck-stack": CITY + "Car_Wreck_5",
    "pile-1": CITY + "Trash_Pile_1", "pile-2": CITY + "Trash_Pile_3", "pile-3": CITY + "Trash_Pile_5",
    "scrap-pile": CITY + "Scrap_Metal_Pile_1", "small-pile-1": CITY + "Small_Trash_Pile_1", "small-pile-2": CITY + "Small_Trash_Pile_3",
    "pipes": CITY + "Stacked_Barrels_1", "barrels": CITY + "Barrel_3", "barrel": CITY + "Barrel_1",
    "tire": CITY + "Tire_1", "dumpster": CITY + "Dumpster_5", "container": CITY + "Container_3",
}

for name, src in PICK.items():
    p = ME / (src + ".png")
    if not p.exists():
        print("thiếu", p.name)
        continue
    im = Image.open(p).convert("RGBA")
    im.crop(im.getbbox()).save(OUT / f"{name}.png")

# Xoài: cùng một dáng cây, bản chưa chín (Tree_97, không quả) và bản chín (Tree_100, quả đỏ -> vàng cam như xoài)
raw = Image.open(ME / (CAMP + "Tree_97.png")).convert("RGBA")
ripe = Image.open(ME / (CAMP + "Tree_100.png")).convert("RGBA")
box = raw.getbbox()
raw.crop(box).save(ROOT / "art/final/props/river/tree-mango.png")
px = ripe.load()
for y in range(ripe.height):
    for x in range(ripe.width):
        r, g, b, a = px[x, y]
        if a and r > 150 and r > g + 60 and r > b + 50:          # quả đỏ
            px[x, y] = (246, 196, 72, a) if r > 220 else (226, 138, 52, a)
ripe.crop(box).save(ROOT / "art/final/props/river/tree-mango-ripe.png")
print("ok", len(PICK))

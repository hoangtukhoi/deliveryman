"""Bản 1.7: hình cho map 7 Hồ Trăng Rằm (khu cắm trại ven hồ, chỉ mở đêm trăng tròn và mùa Trung Thu). Toàn bộ cắt từ LimeZu, không vẽ tay.
  Nhà: lều (11_Camping Tent_1..6) + nhà di động lớn (Mobile_House_Big_1..4; nhỏ, vừa đã có ở map 3)
  Toà riêng: Nhà xe Trưởng Trại (Mobile_House_Big_5, có hiên gỗ), Sạp Đèn Trời (mái lều Tent_4 + bàn Benched_Table + đèn lồng)
  Cây: Tree_1..6 bộ Camping. Bãi lửa trại (khối công viên): lửa trại động, ghế khúc gỗ, túi ngủ, nồi treo, bàn ghế dã ngoại, ba lô.
  Đèn trời: khung động Camping_Lantern (đèn có quầng sáng) bay lên trời.
Ra: art/final/buildings/m7-*.png, art/final/props/m7-*.png, art/final/props/m7/*.png
Chạy: python -X utf8 art/src/make_lz_map7.py"""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
ME = Path("F:/modernexteriors-win/Modern_Exteriors_16x16")
CS = ME / "ME_Theme_Sorter_16x16/11_Camping_Singles_16x16"
AN = ME / "Animated_16x16/Animated_sheets_16x16"
OUTB, OUTP = ROOT / "art/final/buildings", ROOT / "art/final/props"
OUTC = OUTP / "m7"
WORK = ROOT / "art/work/v17"
for d in (OUTC, WORK):
    d.mkdir(parents=True, exist_ok=True)


def load(p):
    return Image.open(p).convert("RGBA")


def crop(im):
    return im.crop(im.getbbox())


def cs(n, keep=False):
    im = load(CS / f"ME_Singles_Camping_16x16_{n}.png")
    return im if keep else crop(im)


# ---------- nhà ----------
houses = []
for i in range(1, 7):
    cs(f"Tent_{i}").save(OUTB / f"m7-tent-{i}.png"); houses.append(f"m7-tent-{i}")
for i in range(1, 5):
    cs(f"Mobile_House_Big_{i}").save(OUTB / f"m7-trailer-{i}.png"); houses.append(f"m7-trailer-{i}")
cs("Mobile_House_Big_5").save(OUTB / "m7-leader.png")

# Sạp Đèn Trời: mái lều xanh che bàn dã ngoại, đèn lồng (khung đầu của đèn động) treo hai bên, bảng chỉ đường cắm trước
canopy, table = cs("Tent_4"), cs("Benched_Table_3")
lan = crop(load(AN / "Camping_Lantern_1.png").crop((0, 0, 48, 48)))
W, H = 96, 76
st = Image.new("RGBA", (W, H))
st.alpha_composite(canopy, ((W - canopy.width) // 2, H - table.height - canopy.height + 14))
st.alpha_composite(table, ((W - table.width) // 2, H - table.height))
for x in (0, W - lan.width):
    st.alpha_composite(lan, (x, H - lan.height - 8))
sign = cs("Sign_7")
st.alpha_composite(sign, (W // 2 + 22, H - sign.height))
crop(st).save(OUTB / "m7-lantern-stall.png")

# ---------- cây ----------
trees = []
for i in range(1, 7):
    cs(f"Tree_{i}").save(OUTP / f"m7-tree-{i}.png"); trees.append(f"m7-tree-{i}")

# ---------- đồ bãi lửa trại ----------
props = ["Cut_Wood_Bench_1", "Cut_Wood_Bench_2", "Sleeping_Bag_1", "Sleeping_Bag_2", "Sleeping_Bag_3", "Sleeping_Bag_4", "Sleeping_Bag_5",
         "Hanging_Cooking_Pot_1", "Barbecue_1", "Benched_Table_1", "Benched_Table_2", "Benched_Table_4", "Stump_1", "Stump_2",
         "Backpack_1", "Backpack_2", "Backpack_3", "Binoculars_1", "Basket_1", "Apples_1", "Cut_Wood_1", "Cut_Wood_2",
         "Sign_1", "Sign_4", "Signboard_1", "Rock_1", "Rock_2", "Mushrooms_1", "Mushrooms_2", "Chair_1", "Chair_2", "Armchair_1", "Campfire_Marshmallow_1",
         "Bottle_1", "Bottle_3", "Bottle_5", "Floating_Wood_2", "Floating_Wood_3", "Fish_Bucket_1", "Life_Buoy_1", "Lantern_2", "Lantern_4", "Lantern_6"]  # đồ trôi trên hồ (thuyền vớt)
for n in props:
    p = CS / f"ME_Singles_Camping_16x16_{n}.png"
    if p.exists():
        crop(load(p)).save(OUTC / f"{n.lower()}.png")
    else:
        print("thiếu", n)

# ---------- hình động ----------
load(AN / "Campfire_16x16.png").save(OUTP / "m7-campfire.png")          # 6 khung 16x32
load(AN / "Campfire_2_16x16.png").save(OUTP / "m7-campfire-pot.png")    # 9 khung 32x32: lửa trại có nồi treo
load(AN / "Camping_Lantern_1.png").save(OUTP / "m7-lantern.png")        # 4 khung 48x48: đèn có quầng sáng (đèn trời)
for d in ("left", "right"):                                              # thuyền chèo trên hồ: 8 khung 64x32 nhấp nhô
    load(AN / f"Boat_1_{d}_1_16x16.png").save(OUTP / f"m7-boat-{d}.png")

# xem nhanh
prev = [load(OUTB / f"{n}.png") for n in ("m7-tent-1", "m7-tent-4", "m7-trailer-1", "m7-leader", "m7-lantern-stall")]
cw = sum(p.width for p in prev) + 40
c = Image.new("RGBA", (cw, max(p.height for p in prev)), (70, 100, 70, 255))
x = 0
for p in prev:
    c.alpha_composite(p, (x, c.height - p.height)); x += p.width + 8
c.resize((c.width * 2, c.height * 2), Image.NEAREST).save(WORK / "map7-buildings.png")
print("Houses m7 = { " + ", ".join(f'"{h}"' for h in houses) + " }")
print("Trees m7 = { " + ", ".join(f'"{t}"' for t in trees) + " }")

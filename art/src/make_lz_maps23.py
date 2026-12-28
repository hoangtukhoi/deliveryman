"""Nhà cửa, toà nhà riêng, cây cho map 2 (Xóm Hẻm Rối, phố LimeZu) và map 3 (Bến Nước Lên, phố biển).
Toàn bộ từ LimeZu Modern Exteriors (đã mua; credit LimeZu ở màn hình chính).

Nhà dãy phố (cao <= ~128 px: dãy phía bắc không lấn ra đường):
  ghép kiểu Floor-Modular: mái phẳng / mái ngói nhìn từ trên (cắt còn MAI px) + mặt tiền tầng trệt 48 px,
  bảng hiệu của tầng trệt nhô đè lên mái.
Toà nhà riêng cao (> 150 px): World bỏ dãy nhà phía bắc của khối đó cho đủ chỗ.
Ra: art/final/buildings/m2-*.png, m3-*.png; art/final/props/m2-tree-*.png, m3-*.png
Chạy: python -X utf8 art/src/make_lz_maps23.py"""
import random
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
ME = Path("F:/modernexteriors-win/Modern_Exteriors_16x16/ME_Theme_Sorter_16x16")
OUTB = ROOT / "art/final/buildings"
OUTP = ROOT / "art/final/props"
FM = ME / "5_Floor_Modular_Building_Singles_16x16"
rnd = random.Random(23)


def img(p):
    im = Image.open(p).convert("RGBA")
    return im.crop(im.getbbox())


def fm(name):
    return Image.open(FM / f"ME_Singles_Floor_Modular_Building_16x16_{name}.png").convert("RGBA")


def roof_band(n, h):
    r = fm(f"Roof_{n}")
    r = r.crop((0, r.getbbox()[1], r.width, r.height))
    top = r.crop((0, 0, r.width, 12))
    bot = r.crop((0, r.height - (h - 12), r.width, r.height))
    out = Image.new("RGBA", (r.width, h))
    out.alpha_composite(top, (0, 0))
    out.alpha_composite(bot, (0, 12))
    return out


PROPS = [fm(f"Roof_Props_{i}") for i in range(1, 17)]


def shop(ground, roof, h=60, middle=None, props=True):
    """mái (h px) [+ tầng giữa] + tầng trệt; bảng hiệu tầng trệt đè lên phần dưới mái."""
    g = fm(ground)
    g = g.crop((0, g.getbbox()[1], g.width, g.height))
    face = 48
    mid = fm(middle) if middle else None
    mh = mid.height if mid else 0
    band = roof_band(roof, h)
    W, H = g.width, h + mh + face
    out = Image.new("RGBA", (W, H))
    out.alpha_composite(band, (0, 0))
    if props and h >= 48:  # máy lạnh, ống thông gió trên mái phẳng
        for _ in range(rnd.randint(0, 2)):
            p = rnd.choice(PROPS)
            p = p.crop(p.getbbox())
            if p.width < W - 24 and p.height < h - 20:
                out.alpha_composite(p, (rnd.randint(12, W - 12 - p.width), rnd.randint(14, h - 6 - p.height)))
    if mid:
        out.alpha_composite(mid, (0, h))
    out.alpha_composite(g, (0, H - g.height))
    return out


def save(name, im, folder=OUTB):
    im.save(folder / f"{name}.png")
    return name


FLAT = [1, 3, 5, 7, 10]
TILED = [2, 4, 6]
made = {"m2": [], "m3": []}

# ---------------- MAP 2: phố cửa hàng LimeZu ----------------
kinds2 = [("Ground_Floor_Bakery", 12), ("Ground_Floor_Butchery", 12), ("Ground_Floor_Gym", 12), ("Ground_Floor_Music_Store", 12),
          ("Ground_Floor_Ice_Cream_Shop", 6), ("Ground_Floor_Gun_Store", 3), ("Ground_Floor_Shop", 36), ("Ground_Floor_Condo", 12)]
n = 0
for kind, cnt in kinds2:
    picks = list(range(1, cnt + 1))
    rnd.shuffle(picks)
    take = 8 if kind in ("Ground_Floor_Shop",) else 4 if kind == "Ground_Floor_Condo" else 2
    for i in picks[:take]:
        n += 1
        roof = rnd.choice(FLAT + TILED)
        if kind == "Ground_Floor_Condo":  # nhà ở: thêm tầng giữa, mái mỏng
            im = shop(f"{kind}_{i}", roof, h=16, middle=f"Middle_Floor_{rnd.randint(1, 18)}", props=False)
        else:
            im = shop(f"{kind}_{i}", roof, h=rnd.choice((56, 60, 64)))
        made["m2"].append(save(f"m2-shop-{n}", im))
# nhà nhỏ chen giữa: container, chòi phế liệu, trạm điện
CP = ME / "3_City_Props_Singles_16x16"
made["m2"].append(save("m2-container", img(CP / "ME_Singles_City_Props_16x16_Container_House_1.png")))
made["m2"].append(save("m2-junk-shack", img(CP / "ME_Singles_City_Props_16x16_Junk_Shack_1.png")))
save("m2-power-house", img(CP / "ME_Singles_City_Props_16x16_Power_House_1.png"))

# toà nhà riêng
save("m2-coffee-kiosk", img(CP / "ME_Singles_City_Props_16x16_Kiosk_Coffee_Cup.png"))
save("m2-market", img(ME / "9_Shopping_Center_and_Markets_Singles_16x16/ME_Singles_Shopping_Center_and_Markets_16x16_Market_Big_2.png"))
save("m2-apartment", img(ME / "4_Generic_Building_Singles_16x16/ME_Singles_Generic_Building_16x16_Condo_9_Example.png"))
save("m2-post-office", img(ME / "22_Post_Office_Singles_16x16/22_Post_Office_16x16_Building_1.png"))
save("m2-police", img(ME / "15_Police_Station_Singles_16x16/ME_Singles_Police_Station_16x16_Police_Station_Small_1.png"))
save("m2-fire-station", img(ME / "18_Fire_Station_Singles_16x16/ME_Singles_Fire_Station_16x16_Building.png"))
save("m2-hardware", img(ME / "4_Generic_Building_Singles_16x16/ME_Singles_Generic_Building_16x16_Hardware_Store_Example.png"))
save("m2-worksite", img(ME / "8_Worksite_Singles_16x16/ME_Singles_Worksite_16x16_Building_Skeleton_1.png"))

# cây phố
for i in range(1, 16):
    save(f"m2-tree-{i}", img(CP / f"ME_Singles_City_Props_16x16_Tree_{i}.png"), OUTP)
# cây 15 của bộ là mảnh hàng rào ghép nối tiếp, đứng lẻ thì cụt hai bên: thay bằng hai cây số 5 nguyên vẹn
_t = img(CP / "ME_Singles_City_Props_16x16_Tree_5.png").convert("RGBA"); _t = _t.crop(_t.getbbox())
_d = Image.new("RGBA", (_t.width + 21, _t.height + 3)); _d.alpha_composite(_t, (21, 0)); _d.alpha_composite(_t, (0, 3))
save("m2-tree-15", _d, OUTP)

# ---------------- MAP 3: phố biển ----------------
CA = ME / "11_Camping_Singles_16x16"
for size in ("Small", "Medium"):
    for i in range(1, 9):
        made["m3"].append(save(f"m3-mobile-{size.lower()}-{i}", img(CA / f"ME_Singles_Camping_16x16_Mobile_House_{size}_{i}.png")))
n = 0
for kind, cnt in (("Ground_Floor_Bait_Shop", 18), ("Ground_Floor_Ice_Cream_Shop", 6), ("Ground_Floor_Shop", 36)):
    picks = list(range(1, cnt + 1))
    rnd.shuffle(picks)
    for i in picks[:4]:
        n += 1
        made["m3"].append(save(f"m3-shop-{n}", shop(f"{kind}_{i}", rnd.choice((1, 3, 5)), h=rnd.choice((52, 56, 60)))))
made["m3"].append(save("m3-container", img(CP / "ME_Singles_City_Props_16x16_Container_House_1.png")))

BE = ME / "21_Beach_Singles_16x16"
save("m3-ship-bar", img(BE / "21_Beach_16x16_Ship_Bar.png"))
save("m3-market", img(ME / "9_Shopping_Center_and_Markets_Singles_16x16/ME_Singles_Shopping_Center_and_Markets_16x16_Market_Medium_5.png"))
save("m3-junk-shack", img(CP / "ME_Singles_City_Props_16x16_Junk_Shack_1.png"))
save("m3-lighthouse", img(BE / "21_Beach_16x16_Example_Lighthouse.png"))
save("m3-villa", img(ME / "7_Villas_Singles_16x16/ME_Singles_Villas_16x16_Villa_2.png"))
save("m3-icecream-kiosk", img(CP / "ME_Singles_City_Props_16x16_Kiosk_Icecream.png"))
save("m3-tree-house", img(ME / "7_Villas_Singles_16x16/ME_Singles_Villas_16x16_Tree_House_1.png"))
save("m3-stage", img(BE / "21_Beach_16x16_Example_Small_Stage_1.png"))

# cây / đồ trang trí vỉa hè biển
save("m3-palm-1", img(BE / "21_Beach_16x16_Palm_Tree.png"), OUTP)
for i in (1, 2, 3):
    save(f"m3-palm-{i + 1}", img(ME / f"14_Swimming_Pool_Singles_16x16/ME_Singles_Swimming_Pool_16x16_Palm_{i}.png"), OUTP)
for c in ("Blue", "Yellow", "Green", "Lightblue"):
    save(f"m3-umbrella-{c.lower()}", img(BE / f"21_Beach_16x16_{c}_Beach_Umbrella_Opened.png"), OUTP)

for k, v in made.items():
    print(k, len(v), "nhà dãy phố")
print('Houses m2 = { ' + ", ".join(f'"{x}"' for x in made["m2"]) + " }")
print('Houses m3 = { ' + ", ".join(f'"{x}"' for x in made["m3"]) + " }")

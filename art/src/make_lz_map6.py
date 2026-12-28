"""Bản 1.7: hình cho map 6 Đồi Sương Mù (đồi ma, chỉ tới bằng chuyến tàu đêm). Toàn bộ cắt từ LimeZu, không vẽ tay.

Nhà (Modern Exteriors / 24_Additional_Houses):
  - nhà Victoria 1..7: mái đá đen cao quá thì bỏ bớt một đoạn mái (seam_cut chọn chỗ hai mép khớp nhất), rộng quá thì cắt bớt đoạn lặp lại
  - nhà hoang Post-Apocalyptic 1, 2
  - Biệt thự ma (Haunted House) làm toà riêng; Nhà nguyện Grace Chapel (19_Graveyard)
  - Tiệm Bí Ngô: nhà hoang mái đỏ + bí ngô, đèn bí ngô của bộ Graveyard bày trước cửa
Cây: cây khô, cây bí ngô của bộ Graveyard; cây ma: thân Big_Tree + lớp mặt chớp mắt / cười (Animated_sheets).
Nghĩa trang (khối công viên): bia mộ, thánh giá, nến, quan tài, quạ, cổng sắt của bộ Graveyard.
Ma bay, ma chui lên từ mộ, ma thân thiện (Ghost_Friendly), nến đứng: Animated_sheets.
Người: ma trắng / ma xanh (Character_Generator_Addons Body_10_Ghost), ma đưa thư (thân ma + mũ túi đưa thư),
       con nít đội đầu bí ngô (thân Interiors + Accessory_24_Pumpkin_Head). Cùng khung 16x32 như người đi đường.
Ra: art/final/buildings/m6-*.png, art/final/props/m6-*.png, art/final/props/m6g/*.png, art/final/anim/ped-ghost*-*,
    art/final/people/portraits/portrait-{ma-mo,ba-bay,anh-tu}.png, art/work/v17/*.png (xem nhanh)
Chạy: python -X utf8 art/src/make_lz_map6.py"""
import sys
from pathlib import Path

from PIL import Image

sys.path.insert(0, str(Path(__file__).parent))
ROOT = Path(__file__).resolve().parents[2]
ME = Path("F:/modernexteriors-win/Modern_Exteriors_16x16")
TS = ME / "ME_Theme_Sorter_16x16"
AH = TS / "24_Additional_Houses_Singles_16x16"
GY = TS / "19_Graveyard_Singles_16x16"
AN = ME / "Animated_16x16/Animated_sheets_16x16"
ADD = ME / "Character_Generator_Addons_16x16"
CG = Path("F:/moderninteriors-win/2_Characters/Character_Generator")
OUTB, OUTP, OUTA = ROOT / "art/final/buildings", ROOT / "art/final/props", ROOT / "art/final/anim"
OUTG = OUTP / "m6g"
WORK = ROOT / "art/work/v17"
for d in (OUTG, WORK):
    d.mkdir(parents=True, exist_ok=True)

from make_lz_map5 import seam_cut  # noqa: E402  (chạy lại map 5 một lần khi import: chỉ ghi đè đúng các file cũ)


def load(p):
    return Image.open(p).convert("RGBA")


def crop(im):
    return im.crop(im.getbbox())


def ah(n):
    return crop(load(AH / f"24_Additional_Houses_{n}_16x16.png"))


def gy(n, keep=False):
    im = load(GY / f"ME_Singles_Graveyard_16x16_{n}.png")
    return im if keep else crop(im)


def fit(im, maxw, maxh, name):
    print(name, im.size, end=" -> ")
    if im.width > maxw:
        L = im.width - maxw
        im = seam_cut(im, 0, 24, im.width - 24 - L, L, L + 16)
    if im.height > maxh:
        L = im.height - maxh
        # chỉ cắt trong phần mái (nửa trên), mặt tiền giữ nguyên
        im = seam_cut(im, 1, 12, max(13, im.height // 2 - L), L, L + 12)
    print(im.size)
    return im


# ---------- nhà ----------
houses = []
for i, (mw, mh) in {1: (256, 232), 2: (96, 220), 3: (140, 224), 4: (232, 232), 5: (200, 200), 6: (192, 228), 7: (96, 200)}.items():
    im = fit(ah(f"Victorian_House_{i}"), mw, mh, f"vic-{i}")
    im.save(OUTB / f"m6-vic-{i}.png"); houses.append(f"m6-vic-{i}")
for i in (1, 2):
    ah(f"Post_Apocalyptic_House_{i}").save(OUTB / f"m6-shack-{i}.png"); houses.append(f"m6-shack-{i}")

haunt = fit(ah("Haunted_House"), 252, 250, "haunted")
haunt.save(OUTB / "m6-haunted.png")
gy("Grace_Chapel").save(OUTB / "m6-chapel.png")

# Tiệm Bí Ngô: nhà hoang mái đỏ, bí ngô xếp trước hiên (đồ bộ Graveyard)
shop = ah("Post_Apocalyptic_House_2")
canvas = Image.new("RGBA", (shop.width, shop.height))
canvas.alpha_composite(shop, (0, 0))
for n, x in (("Big_Yellow_Lights_Pumpkin_1", 6), ("Long_Yellow_Lights_Pumpkin_2", 40), ("Medium_Pumpkin_1", 150), ("Big_Pumpkin_2", 176)):
    p = gy(n)
    canvas.alpha_composite(p, (x, shop.height - p.height))
canvas.save(OUTB / "m6-shop.png")

# ---------- cây ----------
trees = []
for n, o in (("Big_Tree_", "big"), ("Big_Tree_Pumpkins_", "pump"), ("Medium_Tree_1", "med1"), ("Medium_Tree_2", "med2"), ("Medium_Tree_3", "med3"), ("Small_Tree_1", "small")):
    gy(n).save(OUTP / f"m6-tree-{o}.png"); trees.append(f"m6-tree-{o}")
# cây ma: thân 64x64 (giữ nguyên khung để lớp mặt chồng khớp) + 4 khung mặt
gy("Big_Tree_", keep=True).save(OUTP / "m6-htree.png")
load(AN / "Graveyard_Haunted_Tree_Blink_16x16.png").save(OUTP / "m6-htree-blink.png")
load(AN / "Graveyard_Haunted_Tree_Laugh_16x16.png").save(OUTP / "m6-htree-laugh.png")

# ---------- nghĩa trang ----------
graves = ["Small_Grey_Tombstone_2", "Small_Grey_Tombstone_3", "Small_Grey_Tombstone_4", "Small_Grey_Tombstone_5", "Small_Grey_Tombstone_6",
          "Small_Brown_Tombstone_1", "Small_Brown_Tombstone_3", "Small_Black_Tombstone_2", "Grey_Cross_1", "Grey_Cross_3", "Brown_Cross_2",
          "Wood_Cross_1", "Wood_Large_Cross_2", "Marble_Grey_Tombstone_1", "Marble_Brown_Tombstone_2", "Long_Tombstone_1", "Long_Tombstone_2",
          "Wood_Grave_1_Brown_1_Vers_1", "Wood_Grave_2_Brown_2_Vers_1", "Wood_Grave_3_Brown_3_Vers_2"]
deco = ["Big_Red_Candle", "Medium_Brown_Candle", "Small_Red_Candle", "Candle_Holder_On", "Little_Yellow_Lights_Pumpkin_1", "Medium_Yellow_Lights_Pumpkin_2",
        "Long_Pumpkin_1", "Tiny_Pumpkin_1", "Skull", "Bones", "Pile_Of_Dirt", "Shovel_Big_Pile_Of_Dirt", "Grass_Tufts", "Red_Mushrooms",
        "Brown_2_Mushrooms", "White_Group_Flowers", "Violet_Group_Flowers", "Stone_3", "Stone_6", "Pebbles_2", "Skeleton", "Squared_Open_Coffin",
        "Silver_Coffin", "Dirt_Ditch_2_Red_Coffin", "Grave_Cage", "Big_Gate", "Medium_Gate", "High_Gate", "Crow_Front", "Crow_Left", "Crow_Right", "Crow_Back"]
for n in graves + deco:
    gy(n).save(OUTG / f"{n.lower().rstrip('_')}.png")
print("Graves = { " + ", ".join(f'"{n.lower()}"' for n in graves) + " }")

# ---------- hình động ----------
load(AN / "Graveyard_Ghosts_4_16x16.png").save(OUTP / "m6-ghostfly.png")      # 17 khung 64x48: ma bay ngang
load(AN / "Graveyard_Ghosts_2_16x16.png").save(OUTP / "m6-ghostrise.png")     # 17 khung 32x64: ma chui lên từ mộ rồi tan
fr = load(AN / "Ghost_Friendly_16x16.png")
fr.crop((0, 32, 768, 64)).save(OUTP / "m6-mamo.png")                           # 24 khung 32x32: ma nhỏ bồng bềnh
fr.crop((0, 64, 512, 96)).save(OUTP / "m6-mamo-talk.png")                      # 16 khung: quay qua nói chuyện
load(AN / "Graveyard_Candle_Standing_16x16.png").save(OUTP / "m6-candle.png")  # 4 khung 16x48
load(AN / "Graveyard_Candle_1_16x16.png").save(OUTP / "m6-candle-s.png")       # 4 khung 16x16

# ---------- người: ma đi bộ, ma đưa thư, con nít đầu bí ngô ----------
import make_npcs_limezu as npc  # noqa: E402  (import là chạy lại bộ người đi đường cũ: cùng kết quả)


def sheet_of(parts):
    base = None
    for p in parts:
        im = load(p)
        if base is None:
            base = Image.new("RGBA", (896, 640))
        base.alpha_composite(im.crop((0, 0, 896, 640)))
    return base


SETS = {
    "ghost": [ADD / "Body_10_Ghost_White_16x16.png"],
    "ghostg": [ADD / "Body_10_Ghost_Green_16x16.png"],
    "ghostship": [ADD / "Body_10_Ghost_White_16x16.png", ADD / "Accessory_26_Postman_Hat_and_Bag_16x16.png"],
    "pumpkin": [CG / "Bodies/16x16/Body_03.png", CG / "Outfits/16x16/Outfit_08_03.png", ADD / "Accessory_24_Pumpkin_Head_16x16.png"],
}
U, D, R = npc.U, npc.D, npc.R
for kind, parts in SETS.items():
    sh = sheet_of(parts)
    sets = {"walk": npc.walk_frames(sh, U, ()), "walk-down": npc.walk_frames(sh, D, ()), "walk-side": npc.walk_frames(sh, R, ()),
            "idle": npc.idle_frames(sh, U, ()), "idle-down": npc.idle_frames(sh, D, ()), "idle-side": npc.idle_frames(sh, R, ())}
    allf = npc.trim([f for v in sets.values() for f in v])
    k = 0
    for suf, v in sets.items():
        npc.save_set(OUTA / f"ped-{kind}-{suf}", allf[k:k + len(v)])
        k += len(v)
    allf[5].save(ROOT / f"art/final/people/ped-{kind}.png")
    print("ped", kind, allf[0].size)

# ---------- chân dung 80x80: phóng 4 lần nửa trên sprite (không vẽ thêm) ----------
PORT = ROOT / "art/final/people/portraits"


def portrait(src, name, top=0, scale=4):
    s = crop(src)
    s = s.crop((0, top, s.width, min(s.height, top + 80 // scale)))
    s = s.resize((s.width * scale, s.height * scale), Image.NEAREST)
    out = Image.new("RGBA", (80, 80))
    out.alpha_composite(s, ((80 - s.width) // 2, 80 - s.height))
    out.save(PORT / f"portrait-{name}.png")


portrait(fr.crop((0, 64, 32, 96)), "ma-mo", 0, 3)
portrait(load(OUTA / "ped-ghost-idle-down/f0.png"), "ba-bay")
portrait(load(OUTA / "ped-ghostship-idle-down/f0.png"), "anh-tu")

# cây cười: thân cây + khung mặt cười, phóng 2 lần phần giữa; quạ, bộ xương: phóng 4 lần; con nít đầu bí ngô như ma
tree = gy("Big_Tree_", keep=True)
tree.alpha_composite(load(AN / "Graveyard_Haunted_Tree_Laugh_16x16.png").crop((0, 0, 64, 64)))
t2 = tree.crop((12, 16, 52, 56)).resize((80, 80), Image.NEAREST)
t2.save(PORT / "portrait-cay-cuoi.png")
for n, o in (("Crow_Front", "qua"), ("Skeleton", "bo-xuong")):
    portrait(gy(n, keep=True), o)
portrait(load(OUTA / "ped-pumpkin-idle-down/f0.png"), "bi-ngo")
portrait(load(OUTA / "ped-ghostg-idle-down/f0.png"), "ma-xanh")

print("Houses m6 = { " + ", ".join(f'"{x}"' for x in houses) + " }")
print("Trees m6 = { " + ", ".join(f'"{x}"' for x in trees) + " }")

# xem nhanh
ims = [load(OUTB / f"{n}.png") for n in ["m6-haunted", "m6-chapel", "m6-shop"] + houses] + [load(OUTP / f"{t}.png") for t in trees]
W = sum(i.width + 6 for i in ims); H = max(i.height for i in ims)
pv = Image.new("RGBA", (W, H + 4), (60, 80, 70, 255)); x = 0
for i in ims:
    pv.alpha_composite(i, (x, H - i.height)); x += i.width + 6
pv.save(WORK / "m6_preview.png")
peds = [load(OUTA / f"ped-{k}-idle-down/f0.png") for k in SETS] + [load(PORT / f"portrait-{n}.png") for n in ("ma-mo", "ba-bay", "anh-tu")]
W = sum(i.width + 6 for i in peds); H = max(i.height for i in peds)
pv = Image.new("RGBA", (W, H), (60, 80, 70, 255)); x = 0
for i in peds:
    pv.alpha_composite(i, (x, 0)); x += i.width + 6
pv.resize((pv.width * 3, pv.height * 3), Image.NEAREST).save(WORK / "m6_peds.png")

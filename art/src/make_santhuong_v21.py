"""Sân thượng khu trọ (bản 2.1 đợt 4): ghép từ LimeZu Modern Exteriors 16x16 (F:/modernexteriors-win, đã mua, bắt buộc credit).
Mọi hình 1x, game phóng 2 lần (320x180 -> 640x360).
  st-nen.png   320x180  mái gạch + lan can + đồ đứng yên (phần trời để trong)
  st-xa.png    320x96   nhà hàng xóm phía sau lan can, st-cua.png: số thứ tự từng ô cửa kính để đêm bật đèn
  st-tum.png   52x48x7  tum cầu thang, cửa mở dần
  st-cay.png   16x32    13 hàng cây x 4 cỡ (đất, nhỏ, vừa, lớn): 7 rau rồi 6 bông
  st-do.png    64x48    dây phơi: 7 hàng x 6 khung (trống, 3 bộ đồ LimeZu có gió, ga trắng, khăn đỏ, khăn xanh)
  st-*.png              món lẻ
Chạy: python -X utf8 art/src/make_santhuong_v21.py"""
from pathlib import Path
from PIL import Image

EX = Path("F:/modernexteriors-win/Modern_Exteriors_16x16")
SG = EX / "ME_Theme_Sorter_16x16"
AN = EX / "Animated_16x16/Animated_sheets_16x16"
B = Path("F:/game/art/final/buildings")
OUT = Path("F:/game/art/final/props")
W, H = 320, 180
TOP = 62            # mép trên lan can sau
FLOOR = TOP + 19    # sàn bắt đầu
CAP = 164           # lan can trước


def one(name, crop=True):
    f = list(SG.glob(f"*_Singles_16x16/*{name}.png"))
    f = [p for p in f if p.stem.endswith(name)]
    assert f, name
    im = Image.open(sorted(f, key=lambda p: len(p.stem))[0]).convert("RGBA")
    return im.crop(im.getbbox()) if crop else im


def condo(n):
    return Image.open(SG / f"4_Generic_Building_Singles_16x16/ME_Singles_Generic_Building_16x16_Condo_4_{n}.png").convert("RGBA")


a, r = condo(38), condo(12)
bg = Image.new("RGBA", (W, H))
# lan can sau: một cột thẳng kéo ngang, hai góc giữ nguyên
for x in range(W):
    bg.paste(a.crop((60, 0, 61, 19)), (x, TOP))
bg.paste(a.crop((0, 0, 19, 19)), (0, TOP))
bg.paste(a.crop((245, 0, 256, 19)), (W - 11, TOP))
# sàn gạch: khối 80x60 lặp ngang (đúng nhịp vữa 16x15), băng dưới lệch 48 cho khỏi thấy lặp
FH = CAP - FLOOR
top = a.crop((60, 19, 61, 25))
blk = a.crop((34, 25, 114, 85))
for x in range(11, W - 11):
    bg.paste(top, (x, FLOOR))
for j, off in ((0, 0), (60, 48)):
    h = min(60, FH - 6 - j)
    if h <= 0:
        break
    for x in range(-80, W, 80):
        bg.paste(blk.crop((0, 0, 80, h)), (x + 18 + off, FLOOR + 6 + j))
# viền sàn bên trái có bóng của lan can, hai thành bên
side = a.crop((0, 50, 16, 51))
for y in range(FLOOR + 1, CAP):
    bg.paste(side, (0, y))
    bg.paste(r.crop((69, 50, 80, 51)), (W - 11, y))
bg.paste(a.crop((0, 19, 16, 20)), (0, FLOOR))
bg.paste(r.crop((69, 19, 80, 20)), (W - 11, FLOOR))
# lan can trước: nắp trắng rồi mặt ngoài
capc = a.crop((60, 95, 61, 111))
for x in range(W):
    bg.paste(capc, (x, CAP))
bg.paste(a.crop((0, 95, 11, 111)), (0, CAP))
bg.paste(r.crop((69, 95, 80, 111)), (W - 11, CAP))


def put(im, cx, feet):
    bg.alpha_composite(im, (cx - im.width // 2, feet - im.height))


# đồ đứng yên sát lan can sau
put(one("Garage_Sales_16x16_Antenna_2"), 286, 101)
put(one("Shopping_Center_and_Markets_16x16_Air_Conditioner_Unit_4"), 252, 98)
put(one("City_Props_16x16_Barrel_3"), 89, 103)
bg.save(OUT / "st-nen.png")

# ---------- nhà hàng xóm ----------
FH2 = 96
far = Image.new("RGBA", (W, FH2))
rowb = [("m2-home-9", 62, 5), ("m5-condo-5", -20, 14), ("m5-condo-2", 268, 8), ("m5-condo-7", 346, 2)]
rowf = [("tube-house-a", 4, 51), ("lz-home-3", 62, 53), ("apartment", 131, 34), ("lz-house-2", 182, 46), ("tube-house-b-tile", 236, 50), ("lz-home-1", 286, 52), ("tube-house-a-tile", 330, 50)]
win = Image.new("L", (W, FH2))
n = 0


def nha(name, cx, ytop, haze):
    global n
    im = Image.open(B / f"{name}.png").convert("RGBA")
    im = im.crop(im.getbbox())
    x0 = cx - im.width // 2
    px, fp, wp = im.load(), far.load(), win.load()
    glass = set()
    for y in range(im.height):
        for x in range(im.width):
            X, Y = x0 + x, ytop + y
            if not (0 <= X < W and 0 <= Y < FH2):
                continue
            p = px[x, y]
            if p[3] == 0:
                continue
            q = tuple(int(p[k] * (1 - haze) + (150, 170, 196)[k] * haze) for k in range(3)) + (255,)
            fp[X, Y] = q
            wp[X, Y] = 0
            if p[2] > p[0] + 24 and p[2] > 155 and p[1] > p[0] and y > 14:
                glass.add((X, Y))
    while glass:  # gom từng ô kính
        st = [glass.pop()]
        comp = list(st)
        while st:
            cx0, cy0 = st.pop()
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                t = (cx0 + dx, cy0 + dy)
                if t in glass:
                    glass.remove(t)
                    st.append(t)
                    comp.append(t)
        if len(comp) < 6:
            continue
        n += 1
        for t in comp:
            wp[t] = n % 255 or 255


for b in rowb:
    nha(*b, .42)
for b in rowf:
    nha(*b, .12)
far.save(OUT / "st-xa.png")
win.save(OUT / "st-cua.png")

# ---------- tum cầu thang: 7 khung cửa mở ----------
t = Image.open(AN / "Metropolis_Building_1_Door_Roof_16x16.png").convert("RGBA")
tum = Image.new("RGBA", (52 * 7, 48))
for k in range(7):
    tum.paste(t.crop((k * 64, 0, k * 64 + 52, 48)), (k * 52, 0))
tum.save(OUT / "st-tum.png")

# ---------- chậu cây ----------
rows = [f"Garden_16x16_%s_Sprout_Vase_{k}" for k in range(1, 8)] + [f"Garden_16x16_%s_{c}_Vase" for c in ("Yellow_Flower", "White_Flower", "Red_Flower", "Pink_Flower", "Light_Blue_Flower", "Sunflower")]
cay = Image.new("RGBA", (64, 32 * len(rows)))
soil = one("Garden_16x16_Vase_Full")
for j, nm in enumerate(rows):
    cay.alpha_composite(soil, (0, j * 32 + 32 - soil.height))
    for k, s in enumerate(("Small", "Medium", "Big")):
        im = one(nm % s)
        cay.alpha_composite(im, ((k + 1) * 16 + (16 - im.width) // 2, j * 32 + 32 - im.height))
cay.save(OUT / "st-cay.png")

# ---------- dây phơi ----------
do = Image.new("RGBA", (64 * 6, 48 * 7))
for k in range(6):
    im = one("City_Props_16x16_Hanging_Clothes_1", False)
    e = Image.new("RGBA", (64, 48))
    e.paste(im.crop(im.getbbox()), (0, 48 - 38 - 0))
    do.paste(e, (k * 64, 0))
for j in (1, 2, 3):
    do.paste(Image.open(AN / f"Clothes_Hanging_{j}_16x16.png").convert("RGBA"), (0, j * 48))
for j, s in ((4, 2), (5, 3), (6, 4)):
    im = one(f"City_Props_16x16_Hanging_Clothes_{s}")
    for k in range(6):
        do.paste(im, (k * 64, j * 48 + 48 - im.height))
do.save(OUT / "st-do.png")

# ---------- món lẻ ----------
for out, nm in {"ghe-xanh": "Camping_16x16_Chair_2", "ghe-vang": "Camping_16x16_Chair_3", "ghe-nam": "Camping_16x16_Armchair_5", "ban-nho": "Camping_16x16_Tiny_Table_1", "den": "Camping_16x16_Lantern_4", "den-tat": "Camping_16x16_Lantern_3",
                "binh-tuoi": "Garden_16x16_Green_Watering_Can_Left_Full", "chau": "Garden_16x16_Vase_Empty", "chiec-keo": "Garden_16x16_Scissors"}.items():
    one(nm).save(OUT / f"st-{out}.png")
pg = Image.new("RGBA", (96, 32))
for j, nm in enumerate(("Pigeon_16x16", "Pigeon_2_16x16")):
    pg.paste(Image.open(AN / f"{nm}.png").convert("RGBA"), (0, j * 16))
pg.save(OUT / "st-bocau.png")
print("cua kinh:", n)

# ---------- hai kỷ vật ngắm sao ----------
import re
SI = Path("F:/moderninteriors-win/1_Interiors/16x16/Theme_Sorter_Shadowless_Singles")


def trong(theme, n):
    d = [x for x in SI.iterdir() if x.name.startswith(theme)][0]
    p = [p for p in d.glob("*.png") if int(re.findall(r"(\d+)$", p.stem)[0]) == n][0]
    im = Image.open(p).convert("RGBA")
    return im.crop(im.getbbox())


trong("22_Museum", 121).save(OUT / "room2-kv-tranhsao.png")
ban, ong = one("Tiny_Table_1"), one("Binoculars_1")
im = Image.new("RGBA", (ban.width, ban.height + 5))
im.paste(ban, (0, 5))
im.alpha_composite(ong, ((ban.width - ong.width) // 2, 0))
im.save(OUT / "room2-kv-ongnhom.png")
print("ky vat", im.size, Image.open(OUT / "room2-kv-tranhsao.png").size)

# bình tưới, đèn bão đồng để trong phòng; sáu chậu bông trổ (hàng 7..12 của st-cay, cỡ lớn)
Image.open(OUT / "st-binh-tuoi.png").save(OUT / "room2-kv-binhtuoi.png")
Image.open(OUT / "st-den.png").save(OUT / "room2-kv-dendong.png")
cay = Image.open(OUT / "st-cay.png")
for k, ten in enumerate(("vantho", "lai", "maoga", "layon", "daubiec", "huongduong")):
    q = cay.crop((48, (7 + k) * 32, 64, (8 + k) * 32))
    q.crop(q.getbbox()).save(OUT / f"room2-st-{ten}.png")

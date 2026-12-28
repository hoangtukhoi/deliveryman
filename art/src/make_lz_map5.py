"""Bản 1.5: hình cho map 5 Phố Mới Sao Mai (khu đô thị mới bên kia cầu vượt biển). Toàn bộ từ LimeZu Modern Exteriors.

Nhà dãy phố (cao <= ~124 px để dãy phía bắc không lấn ra đường):
  - tiệm kính Market_Small (bộ Shopping Center), cắt bớt mái phẳng
  - tiệm vừa Market_Medium, cắt mái cho thấp
  - chung cư mới: ghép Floor-Modular (mái mỏng + tầng giữa + tầng trệt Condo)
Toà riêng: dãy nhà chỉ rộng 256 px, toà nào rộng / cao quá thì cắt bớt một đoạn lặp lại (tầng, ô cửa kính),
  đường cắt chọn tự động chỗ hai mép khớp nhau nhất (seam_cut).
Ra: art/final/buildings/m5-*.png, art/final/props/m5-*.png, art/final/race/metro.png (lối xuống tàu điện cho mọi map),
    art/work/v15/m5_preview.png
Chạy: python -X utf8 art/src/make_lz_map5.py"""
import random
from pathlib import Path

from PIL import Image, ImageChops

ROOT = Path(__file__).resolve().parents[2]
ME = Path("F:/modernexteriors-win/Modern_Exteriors_16x16/ME_Theme_Sorter_16x16")
OUTB = ROOT / "art/final/buildings"
OUTP = ROOT / "art/final/props"
OUTR = ROOT / "art/final/race"
WORK = ROOT / "art/work/v15"
WORK.mkdir(parents=True, exist_ok=True)
FM = ME / "5_Floor_Modular_Building_Singles_16x16"
SC = ME / "9_Shopping_Center_and_Markets_Singles_16x16"
CP = ME / "3_City_Props_Singles_16x16"
rnd = random.Random(55)
MAXH = 124


def img(p):
    im = Image.open(p).convert("RGBA")
    return im.crop(im.getbbox())


def fm(name):
    return Image.open(FM / f"ME_Singles_Floor_Modular_Building_16x16_{name}.png").convert("RGBA")


def diff(a, b):
    d = ImageChops.difference(a, b).convert("L")
    return sum(d.getdata())


def seam_cut(im, axis, lo, hi, lmin, lmax):
    """bỏ một đoạn dài L (lmin..lmax) bắt đầu trong [lo, hi) theo trục (0 = cột, 1 = hàng), chọn chỗ hai mép khớp nhất"""
    best = None
    W, H = im.size
    for L in range(lmin, lmax + 1):
        for s in range(lo, hi):
            e = s + L
            if axis == 0 and e + 2 > W or axis == 1 and e + 2 > H:
                continue
            # dải trước chỗ cắt và dải ngay sau đoạn bị bỏ phải giống nhau (ghép vào không lộ mối)
            if axis == 0:
                a, b = im.crop((s - 2, 0, s + 2, H)), im.crop((e - 2, 0, e + 2, H))
            else:
                a, b = im.crop((0, s - 2, W, s + 2)), im.crop((0, e - 2, W, e + 2))
            sc = diff(a, b)
            if best is None or sc < best[0]:
                best = (sc, s, e)
    _, s, e = best
    if axis == 0:
        out = Image.new("RGBA", (W - (e - s), H))
        out.alpha_composite(im.crop((0, 0, s, H)), (0, 0))
        out.alpha_composite(im.crop((e, 0, W, H)), (s, 0))
    else:
        out = Image.new("RGBA", (W, H - (e - s)))
        out.alpha_composite(im.crop((0, 0, W, s)), (0, 0))
        out.alpha_composite(im.crop((0, e, W, H)), (0, s))
    print(f"  seam axis={axis} cắt {s}..{e} (lệch {best[0]})")
    return out


def low_roof(im, maxh=MAXH):
    """nhà cao quá: bỏ bớt phần giữa mái phẳng (giữ 14 px mép trên), mặt tiền giữ nguyên"""
    if im.height <= maxh:
        return im
    cut = im.height - maxh
    out = Image.new("RGBA", (im.width, maxh))
    out.alpha_composite(im.crop((0, 0, im.width, 14)), (0, 0))
    out.alpha_composite(im.crop((0, 14 + cut, im.width, im.height)), (0, 14))
    return out


def save(name, im, folder=OUTB):
    im.save(folder / f"{name}.png")
    return name


houses, shops = [], []

# ---------- tiệm kính nhỏ / vừa ----------
for i in range(1, 13):
    shops.append(save(f"m5-store-{i}", low_roof(img(SC / f"ME_Singles_Shopping_Center_and_Markets_16x16_Market_Small_{i}.png"), 112)))
for i in range(1, 13):
    shops.append(save(f"m5-market-{i}", low_roof(img(SC / f"ME_Singles_Shopping_Center_and_Markets_16x16_Market_Medium_{i}.png"))))


# ---------- chung cư mới: mái mỏng + 1 tầng giữa + tầng trệt ----------
def condo(ground, mid, roof):
    g = fm(ground); g = g.crop((0, g.getbbox()[1], g.width, g.height))
    m = fm(mid); m = m.crop((0, m.getbbox()[1], m.width, m.getbbox()[3]))
    r = fm(f"Roof_{roof}"); r = r.crop((0, r.getbbox()[1], r.width, r.height))
    r = r.crop((0, 0, r.width, 12)) if r.height > 12 else r
    W, H = g.width, r.height + m.height + g.height
    out = Image.new("RGBA", (W, H))
    out.alpha_composite(r, (0, 0)); out.alpha_composite(m, (0, r.height)); out.alpha_composite(g, (0, r.height + m.height))
    return low_roof(out)


for n in range(1, 9):
    houses.append(save(f"m5-condo-{n}", condo(f"Ground_Floor_Condo_{rnd.randint(1, 12)}", f"Middle_Floor_{rnd.randint(1, 18)}", rnd.choice((1, 3, 5, 7, 10)))))
houses += shops[:12]  # nhà dãy: chung cư xen tiệm nhỏ

# ---------- toà riêng ----------
print("mall")
mall = img(SC / "ME_Singles_Shopping_Center_and_Markets_16x16_Mall_1.png")
if mall.width > 252:
    mall = seam_cut(mall, 0, 120, mall.width - 60, mall.width - 252, mall.width - 252 + 24)
save("m5-mall", mall)

print("office")
office = img(ME / "16_Office_Singles_16x16/ME_Singles_Office_16x16_Example_1.png")
office = seam_cut(office, 1, 150, 240, 30, 44)  # bỏ một tầng
if office.height > 244:
    office = seam_cut(office, 1, 30, 100, office.height - 244, office.height - 244 + 12)  # mái phẳng
# biển "LIME CORP" của bộ LimeZu: phủ màu nền biển cho thành bảng trơn, game tự ghi chữ
save("m5-office", office)

print("hotel")
hot = img(ME / "12_Hotel_and_Hospital_Singles_16x16/ME_Singles_Hotel_and_Hospital_16x16_Hotel_Modular_1.png")
if hot.width > 252:
    hot = seam_cut(hot, 0, 40, hot.width - 60, hot.width - 252, hot.width - 252 + 24)
sign = img(ME / "12_Hotel_and_Hospital_Singles_16x16/ME_Singles_Hotel_and_Hospital_16x16_Hotel_Signboard_1.png")
H2 = hot.height + 0
hotel = Image.new("RGBA", (hot.width, H2))
hotel.alpha_composite(hot, (0, 0))
sg = sign.resize((sign.width, sign.height))
if sg.width < hot.width:
    hotel.alpha_composite(sg, ((hot.width - sg.width) // 2, max(0, hot.height - 48 - sg.height + 10)))
save("m5-hotel", low_roof(hotel, 150))

print("school")
save("m5-school", img(ME / "13_School_Singles_16x16/ME_Singles_School_16x16_Clock_Tower_1.png"))

print("station")
stairs = img(ME / "20_Subway_and_Train_Station_Singles_16x16/ME_Singles_Subway_and_Train_Station_16x16_ Stairs_Structure_1.png")
save("m5-station", stairs)  # bản 1.8: bị ghi đè bởi art/src/make_lz_station_v18.py (cầu thang + mũi tên)
# lối xuống tàu điện đặt trong công viên ở mọi map: cầu thang đi xuống có lan can + biển mũi tên xanh chỉ xuống
# (khối "Stairs_Structure" nhìn từ trên xuống khó hiểu là gì, user hỏi nên đổi)
SUB = ME / "20_Subway_and_Train_Station_Singles_16x16"
down = img(SUB / "ME_Singles_Subway_and_Train_Station_16x16_Stairs_Complete_1.png")
arrow = img(SUB / "ME_Singles_Subway_and_Train_Station_16x16_Arrow_Down_Green_Sign.png")
metro = Image.new("RGBA", (down.width, down.height + 12))
metro.alpha_composite(down, (0, 12))
metro.alpha_composite(arrow, ((down.width - arrow.width) // 2, 0))
save("metro", metro, OUTR)

court = img(ME / "13_School_Singles_16x16/ME_Singles_School_16x16_Basketball_Court_3.png")
save("m5-court", court, OUTP)

# ---------- cây, đồ vỉa hè ----------
trees = []
for i in (1, 2, 3):
    trees.append(save(f"m5-palm-{i}", img(ME / f"14_Swimming_Pool_Singles_16x16/ME_Singles_Swimming_Pool_16x16_Palm_{i}.png"), OUTP))
for i in (2, 4, 6, 9, 11):
    p = CP / f"ME_Singles_City_Props_16x16_Tree_{i}.png"
    if p.exists():
        trees.append(save(f"m5-tree-{i}", img(p), OUTP))

print("Houses m5 = { " + ", ".join(f'"{x}"' for x in houses) + " }")
print("Shops m5 = { " + ", ".join(f'"{x}"' for x in shops) + " }")
print("Trees m5 = { " + ", ".join(f'"{x}"' for x in trees) + " }")

# xem nhanh
ims = [Image.open(OUTB / f"{n}.png") for n in ("m5-mall", "m5-office", "m5-hotel", "m5-school", "m5-station")] + [Image.open(OUTB / f"{n}.png") for n in houses[:10]]
W = sum(i.width + 6 for i in ims); H = max(i.height for i in ims)
pv = Image.new("RGBA", (W, H + 4), (110, 150, 110, 255)); x = 0
for i in ims:
    pv.alpha_composite(i, (x, H - i.height)); x += i.width + 6
pv.save(WORK / "m5_preview.png")
for n in ("m5-mall", "m5-office", "m5-hotel"):
    print(n, Image.open(OUTB / f"{n}.png").size)

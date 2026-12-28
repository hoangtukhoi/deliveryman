"""Xe cộ và đồ đường phố từ LimeZu Modern Exteriors (đã mua; credit LimeZu ở màn hình chính).

LimeZu vẽ góc 3/4, mỗi xe 4 hình cho 4 hướng (không xoay ảnh như xe nhìn thẳng từ trên cũ).
Ra:
  art/final/vehicles/lz/<loại>-<mẫu>-<hướng>.png   hướng 0 = đông (phải), 1 = nam (xuống), 2 = tây (trái), 3 = bắc (lên)
      car-1..26, bus-1..6, truck-1 (xe tải giao hàng), garbage-1..2 (xe rác xanh, cam),
      ambulance-1..2, camper-1, fire-1
  art/final/props/traffic-light.png (+json)  4 khung 15x41: tắt, đỏ, vàng, xanh
  art/final/props/cone.png, barrier.png, excavator.png
  art/final/props/tree-{round,yellow,young,flame}.png   cây vỉa hè
Xe máy: bộ LimeZu không có, giữ ảnh cũ.
Chạy: python -X utf8 art/src/make_limezu_vehicles_props.py"""
import json
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
EX = Path("F:/modernexteriors-win/Modern_Exteriors_16x16")
TS = EX / "ME_Theme_Sorter_16x16"
VEH = TS / "10_Vehicles_Singles_16x16"
CITY = TS / "3_City_Props_Singles_16x16"
WORK = TS / "8_Worksite_Singles_16x16"
OUTV = ROOT / "art/final/vehicles/lz"
OUTP = ROOT / "art/final/props"
OUTV.mkdir(parents=True, exist_ok=True)
DIRS = ["Right", "Down", "Left", "Up"]


def tight(im):
    im = im.convert("RGBA")
    return im.crop(im.getbbox())


def save4(kind, v, ims):
    for d, im in enumerate(ims):
        tight(im).save(OUTV / f"{kind}-{v}-{d}.png")


for v in range(1, 27):
    save4("car", v, [Image.open(VEH / f"ME_Singles_Vehicles_16x16_Car_{d}_{v}.png") for d in DIRS])
for v in range(1, 7):
    save4("bus", v, [Image.open(VEH / f"ME_Singles_Vehicles_16x16_Bus_{d}_{v}.png") for d in DIRS])
for v, col in enumerate(("Green", "Orange"), 1):
    save4("garbage", v, [Image.open(CITY / f"ME_Singles_City_Props_16x16_{col}_Trash_Truck_{d}.png") for d in DIRS])
# xe tải giao hàng: sheet động, hàng 0 có 4 khung tĩnh 144x144: phải, lên, trái, xuống
dt = Image.open(EX / "Animated_16x16/Vehicles_16x16/Delivery_Truck_16x16.png").convert("RGBA")
cell = lambda i: dt.crop((i * 144, 0, i * 144 + 144, 144))
save4("truck", 1, [cell(0), cell(3), cell(2), cell(1)])

# xe cứu thương (2 kiểu), xe cắm trại, xe cứu hoả (sheet chạy 6 khung, lấy khung đầu)
for v in (1, 2):
    save4("ambulance", v, [Image.open(VEH / f"ME_Singles_Vehicles_16x16_Ambulance_{d}_{v}.png") for d in DIRS])
save4("camper", 1, [Image.open(VEH / f"ME_Singles_Vehicles_16x16_Camper_{d}_1.png") for d in DIRS])
FT = EX / "Animated_16x16/Vehicles_16x16/Fire_Truck_16x16"
fts = []
for d in DIRS:
    sh = Image.open(FT / f"Fire_Truck_2_Going_{d}_16x16.png").convert("RGBA")
    w = sh.width // 6
    fts.append(sh.crop((0, 0, w, sh.height)))
save4("fire", 1, fts)

# ---------- đèn giao thông: cột ngắn 3 đèn ----------
mods = {k: tight(Image.open(CITY / f"ME_Singles_City_Props_16x16_Traffic_Lights_{k}_Mod_2.png")) for k in ("Red", "Yellow", "Green", "Colours")}
off = mods["Red"].copy()
px = off.load()
ref = mods["Green"].load()
for y in range(off.height):
    for x in range(off.width):
        r, g, b, a = px[x, y]
        if a and (r, g, b) != ref[x, y][:3]:  # điểm đèn đỏ đang sáng -> tắt
            px[x, y] = (62, 58, 70, a)
fw, fh = max(m.width for m in mods.values()), max(m.height for m in mods.values())
sheet = Image.new("RGBA", (fw * 4, fh))
for i, im in enumerate((off, mods["Red"], mods["Yellow"], mods["Green"])):
    sheet.alpha_composite(im, (i * fw + (fw - im.width) // 2, fh - im.height))
sheet.save(OUTP / "traffic-light.png")
meta = json.loads((OUTP / "traffic-light.json").read_text(encoding="utf-8"))
meta["frame_size"], meta["anchor"] = [fw, fh], [fw // 2, fh - 1]
(OUTP / "traffic-light.json").write_text(json.dumps(meta, ensure_ascii=False, indent=2), encoding="utf-8")

# ---------- công trường ----------
tight(Image.open(WORK / "ME_Singles_Worksite_16x16_Cone_1.png")).save(OUTP / "cone.png")
tight(Image.open(CITY / "ME_Singles_City_Props_16x16_Traffic_Barrier_1.png")).save(OUTP / "barrier.png")
tight(Image.open(WORK / "ME_Singles_Worksite_16x16_Excavator_2.png")).save(OUTP / "excavator.png")

# ---------- cây vỉa hè ----------
tree = lambda n: tight(Image.open(CITY / f"ME_Singles_City_Props_16x16_Tree_{n}.png"))
tree(11).save(OUTP / "tree-round.png")
tree(12).save(OUTP / "tree-yellow.png")
tree(2).save(OUTP / "tree-young.png")
# cây phượng: lấy tán cây 13, rải hoa đỏ lên các điểm lá sáng
fl = tree(13)
px = fl.load()
for y in range(fl.height):
    for x in range(fl.width):
        r, g, b, a = px[x, y]
        if a and g > r + 30 and g > 150 and ((x * 7 + y * 13) % 5 < 2):
            px[x, y] = (232, 72, 52, a) if (x + y) % 3 else (255, 128, 80, a)
fl.save(OUTP / "tree-flame.png")
print("ok", sheet.size)

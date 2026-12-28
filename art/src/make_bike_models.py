"""Xe nâng cấp ở gara (Wave đời mới, Exciter, xe điện): sơn lại thân xe shipper đã duyệt, giữ nguyên người lái và thùng.

Chạy:  python art/src/make_bike_models.py
Xuất:  art/final/vehicles/shipper-bike-<mẫu>.png (20 x 36, cùng khung với shipper-bike.png)
       art/final/anim/shipper-bike-<mẫu>-{lean,brake,idle,crash}/        (chạy lại 4 script animation)
       art/final/anim/shipper-bike-<mẫu>-raincoat-{lean,brake,idle,crash}/ (bản mặc áo mưa)
       art/work/bike_models_x6.png (xem nhanh)

Chỉ sơn vùng THÂN XE: đầu xe + gương (hàng 0-9), yếm hai bên (hàng 10-21, cột 0-4 và 15-19), yên (hàng 22-24), đuôi + đèn hậu (hàng 31-34).
Người lái (hàng 10-21) và thùng hàng (hàng 25-30) giữ nguyên, nên màu áo (shop quần áo) vẫn đổi được như cũ.
Toạ độ đo trên art/final/vehicles/shipper-bike.png (20 x 36).
"""
import importlib
import shutil
import sys
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(Path(__file__).parent))
BASE = ROOT / "art/final/vehicles/shipper-bike.png"
COAT = ROOT / "art/work/vehicles/shipper-bike-raincoat.png"

h = lambda v: (int(v[1:3], 16), int(v[3:5], 16), int(v[5:7], 16), 255)
# màu thân xe gốc (xám): c = sáng vừa, d = tối, e = sáng, h = bóng
C, D, E, HH = h("#54606b"), h("#45434d"), h("#5e5c66"), h("#7d7b84")
ROWS = list(range(0, 10)) + [22, 23, 24] + list(range(31, 35))

MODELS = {
    # Wave đời mới: dàn áo đỏ, yên đen bóng
    "wave": {C: h("#c23b3b"), D: h("#6e1f22"), E: h("#ec6a50"), HH: h("#f2c6a8")},
    # Exciter: xanh dương thể thao, sọc trắng giữa đầu xe
    "exciter": {C: h("#3a6fc4"), D: h("#1d3f73"), E: h("#7fb0ee"), HH: h("#e8eef6")},
    # xe điện: thân trắng sữa, viền xanh chuối
    "dien": {C: h("#e6e1d6"), D: h("#a9a397"), E: h("#fbf8f0"), HH: h("#9ad45a")},
}


def paint(src, cmap, model):
    im = Image.open(src).convert("RGBA")
    px = im.load()
    for y in ROWS:
        for x in range(im.width):
            p = px[x, y]
            if p in cmap:
                px[x, y] = cmap[p]
    for y in range(10, 22):  # yếm hai bên hông (cột ngoài cùng), không đụng tay người lái
        for x in list(range(0, 5)) + list(range(15, 20)):
            p = px[x, y]
            if p in cmap:
                px[x, y] = cmap[p]
    if model == "exciter":  # sọc trắng dọc giữa đầu xe
        for y in range(4, 9):
            for x in (9, 10):
                if px[x, y][3] and px[x, y] != h("#1f1a24") and px[x, y] != h("#2e2c35"):
                    px[x, y] = h("#e8eef6")
    if model == "dien":  # yên có tia sét xanh chuối
        for x, y in ((9, 23), (10, 23), (8, 24), (9, 24)):
            if px[x, y][3]:
                px[x, y] = h("#9ad45a")
    return im


def anims(src, name):
    for mod, an in [("make_lean_frames", "lean"), ("make_brake_frames", "brake"),
                    ("make_idle_frames", "idle"), ("make_crash_frames", "crash")]:
        m = importlib.import_module(mod)
        m.SRC = src
        work = ROOT / f"art/work/anim/{name}-{an}"
        m.OUT = work
        m.main()
        fin = ROOT / f"art/final/anim/{name}-{an}"
        fin.mkdir(parents=True, exist_ok=True)
        for f in work.iterdir():
            if f.suffix in (".png", ".json"):
                shutil.copy(f, fin / f.name)


def main():
    tiles = []
    for model, cmap in MODELS.items():
        out = ROOT / f"art/final/vehicles/shipper-bike-{model}.png"
        im = paint(BASE, cmap, model)
        im.save(out)
        tiles.append(im)
        anims(out, f"shipper-bike-{model}")
        if COAT.exists():
            cout = ROOT / f"art/work/vehicles/shipper-bike-{model}-raincoat.png"
            paint(COAT, cmap, model).save(cout)
            anims(cout, f"shipper-bike-{model}-raincoat")
        tiles.append(Image.open(ROOT / f"art/final/anim/shipper-bike-{model}-crash/bike-empty.png").convert("RGBA"))
    W = sum(t.width for t in tiles) + 4 * (len(tiles) + 1)
    sheet = Image.new("RGBA", (W, 44), (90, 90, 100, 255))
    x = 4
    for t in tiles:
        sheet.paste(t, (x, 4), t)
        x += t.width + 4
    sheet.resize((W * 6, 44 * 6), Image.NEAREST).save(ROOT / "art/work/bike_models_x6.png")
    print("ok")


if __name__ == "__main__":
    main()

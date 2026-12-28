"""Đánh dấu 3 món đồ của shipper (áo khoác, mũ bảo hiểm, thùng hàng) để shop quần áo đổi màu từng món riêng.

Chạy:  python art/src/mark_outfit_slots.py
Cách đánh dấu: ảnh gốc dùng 3 màu xanh ngọc (đậm 0f5a58, vừa 1b9a8a, sáng 62d0b7) cho cả áo, mũ, thùng.
  - ÁO giữ nguyên 3 màu đó;
  - MŨ: kênh xanh dương +1 (0f5a59, 1b9a8b, 62d0b8);
  - THÙNG: kênh xanh dương +2 (0f5a5a, 1b9a8c, 62d0b9).
Lệch 1-2 đơn vị nên mắt không thấy khác, nhưng game (Art.cs) nhận ra món nào để thay màu.

Xe (art/final/vehicles/shipper-bike.png, 20 x 36): mũ = hàng 13-15, thùng = hàng 24-31.
Sau đó chạy lại 4 script hoạt ảnh xe, áo mưa và các mẫu xe (make_bike_models.py) để dấu theo sang mọi frame.
Người đi bộ / trao hàng / ngã (anim/shipper-walk-*, shipper-handover, shipper-fallen): mỗi frame, mảng xanh ngọc
liền nhau chứa pixel xanh ngọc cao nhất là MŨ; phần còn lại là áo.
Chạy lại nhiều lần vẫn đúng (pixel đã đánh dấu không còn trùng màu gốc).
"""
import importlib
import json
import shutil
import sys
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(Path(__file__).parent))
TEAL = [(0x0f, 0x5a, 0x58), (0x1b, 0x9a, 0x8a), (0x62, 0xd0, 0xb7)]
HELM, BOX = 1, 2


def mark(p, slot):
    return (p[0], p[1], p[2] + slot, p[3])


def is_teal(p):
    return p[3] > 0 and p[:3] in TEAL


def mark_bike():
    path = ROOT / "art/final/vehicles/shipper-bike.png"
    im = Image.open(path).convert("RGBA")
    px = im.load()
    n = 0
    for y in range(im.height):
        slot = HELM if 13 <= y <= 15 else BOX if 24 <= y <= 31 else 0
        if not slot:
            continue
        for x in range(im.width):
            if is_teal(px[x, y]):
                px[x, y] = mark(px[x, y], slot); n += 1
    im.save(path)
    print("xe:", n, "pixel")


def mark_frame(im, x0, w):
    """Mảng xanh ngọc liền nhau (4 hướng) chứa pixel xanh ngọc cao nhất trong frame -> mũ."""
    px = im.load()
    top = None
    for y in range(im.height):
        for x in range(x0, x0 + w):
            if is_teal(px[x, y]):
                top = (x, y); break
        if top:
            break
    if not top:
        return 0
    seen, st = {top}, [top]
    while st:
        x, y = st.pop()
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if x0 <= nx < x0 + w and 0 <= ny < im.height and (nx, ny) not in seen and is_teal(px[nx, ny]):
                seen.add((nx, ny)); st.append((nx, ny))
    for x, y in seen:
        px[x, y] = mark(px[x, y], HELM)
    return len(seen)


def mark_people():
    for name in ("shipper-walk-cycle", "shipper-walk-down", "shipper-walk-side", "shipper-handover", "shipper-fallen"):
        d = ROOT / "art/final/anim" / name
        for f in sorted(d.glob("f*.png")):
            im = Image.open(f).convert("RGBA")
            mark_frame(im, 0, im.width)
            im.save(f)
        sh = d / "sheet.png"
        if sh.exists():
            fw = json.loads((d / "sheet.json").read_text(encoding="utf-8"))["frame_size"][0]
            im = Image.open(sh).convert("RGBA")
            for x0 in range(0, im.width, fw):
                mark_frame(im, x0, fw)
            im.save(sh)
        print("người:", name)


def copy_final(name):
    work, fin = ROOT / f"art/work/anim/{name}", ROOT / f"art/final/anim/{name}"
    fin.mkdir(parents=True, exist_ok=True)
    for f in work.iterdir():
        if f.suffix in (".png", ".json"):
            shutil.copy(f, fin / f.name)


def rebuild_bike():
    for mod, an in [("make_lean_frames", "lean"), ("make_brake_frames", "brake"),
                    ("make_idle_frames", "idle"), ("make_crash_frames", "crash")]:
        importlib.import_module(mod).main()
        copy_final(f"shipper-bike-{an}")
    rc = importlib.import_module("make_raincoat")
    b = rc.build(); rc.anims(); rc.preview(b)
    for an in ("lean", "brake", "idle", "crash"):
        copy_final(f"shipper-bike-raincoat-{an}")
    importlib.import_module("make_bike_models").main()


if __name__ == "__main__":
    mark_bike()
    mark_people()
    rebuild_bike()
    print("ok")

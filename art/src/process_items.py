"""Tách sheet Gemini (nền magenta, lưới COLSxROWS) thành sprite, MỖI Ô MỘT CHIỀU CAO ĐÍCH riêng (px 1x).
Dùng cho sheet đồ vật khác cỡ nhau (process_sheet.py thì cùng một chiều cao).
Chạy: python art/src/process_items.py <raw.png> <thư_mục_ra> --grid 4x2 --items "tên:cao[:p],tên:cao,..."
  ':p' = giữ mảnh rời. Tên '-' = bỏ ô đó. Màu teal/tím/hồng bị loại (đồ vật không được có teal, hồng là nền)."""
import argparse
import sys
from pathlib import Path
import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).parent))
from process_ai_sprite import process, subject_mask, BG  # noqa: E402

EXCL = ("teal-dark", "teal", "teal-light", "purple-dark", "purple", "neon-pink")

ap = argparse.ArgumentParser()
ap.add_argument("src"); ap.add_argument("out")
ap.add_argument("--grid", required=True); ap.add_argument("--items", required=True)
ap.add_argument("--keep-pink", action="store_true", help="cho phép tông hồng (hoa sen...)")
ap.add_argument("--exclude", default="", help="thêm màu palette bị loại, cách nhau dấu phẩy")
a = ap.parse_args()
cols, rows = map(int, a.grid.lower().split("x"))
items = [s.split(":") for s in a.items.split(",")]
excl = (EXCL if a.keep_pink else EXCL + ("pink-dark", "pink", "pink-light")) + tuple(e for e in a.exclude.split(",") if e)
im = Image.open(a.src).convert("RGB")
W, H = im.size
out = Path(a.out); out.mkdir(parents=True, exist_ok=True)
tmpd = Path(__file__).resolve().parents[1] / "work/_items"; tmpd.mkdir(parents=True, exist_ok=True)
for k, it in enumerate(items):
    name = it[0]
    if name == "-":
        continue
    target, parts = float(it[1]), len(it) > 2 and it[2] == "p"
    c, r = k % cols, k // cols
    x0, x1, y0, y1 = W * c // cols, W * (c + 1) // cols, H * r // rows, H * (r + 1) // rows
    cell = np.asarray(im.crop((x0 + 6, y0 + 6, x1 - 6, y1 - 6))).copy()
    if c == cols - 1 and r == rows - 1:  # logo ✦ góc dưới phải
        h, w = cell.shape[:2]
        cell[int(h * .7):, int(w * .7):] = (255, 0, 255)
    m = subject_mask(cell.astype(float), np.array(BG["magenta"]), parts)
    ys = np.where(m.any(1))[0]
    block = max(1, round((ys.max() - ys.min() + 1) / target))
    p = tmpd / f"{name}.png"
    Image.fromarray(cell).save(p)
    print(name, process(p, out / f"{name}.png", block=block, keep_parts=parts, exclude=excl))

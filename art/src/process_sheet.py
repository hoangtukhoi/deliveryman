"""Xử lý ảnh AI có nhiều vật xếp theo lưới (người, xe đẩy, sheet animation) và đưa về cùng một chiều cao đích.

Chạy:  python art/src/process_sheet.py <raw.png> <thư_mục_ra> --grid COLSxROWS --height H [--names a,b,c]
                                        [--keep-parts] [--exclude teal,...] [--same-block]

- Cắt ảnh thành COLS x ROWS ô, mỗi ô lấy vật trong ô (bỏ logo Gemini ở góc dưới phải).
- Cỡ khối pixel = chiều cao vật trên ảnh / H, nên vật ra đúng H px (ví dụ 20 = shipper đứng).
  --same-block: dùng CHUNG một cỡ khối cho mọi ô (lấy theo ô cao nhất), cho sheet animation để các frame cùng tỉ lệ.
- Mỗi ô qua process_ai_sprite.process (ép palette, viền 1 px). Ra <tên>.png từng ô.
"""
import argparse
import sys
from pathlib import Path

import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).parent))
from process_ai_sprite import process  # noqa: E402

MAGENTA = np.array([255, 0, 255])


def cell_mask(a):
    return np.sqrt(((a - MAGENTA) ** 2).sum(-1)) > 90


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("src")
    ap.add_argument("out")
    ap.add_argument("--grid", required=True)
    ap.add_argument("--height", type=float, required=True)
    ap.add_argument("--names", default="")
    ap.add_argument("--keep-parts", action="store_true")
    ap.add_argument("--exclude", default="")
    ap.add_argument("--same-block", action="store_true")
    a = ap.parse_args()
    cols, rows = map(int, a.grid.lower().split("x"))
    im = Image.open(a.src).convert("RGB")
    arr = np.asarray(im).astype(float)
    W, H = im.size
    m = cell_mask(arr)
    m[int(H * 0.84):int(H * 0.94), int(W * 0.84):int(W * 0.94)] = False  # logo ✦
    out = Path(a.out)
    out.mkdir(parents=True, exist_ok=True)
    names = [n for n in a.names.split(",") if n] or [f"c{i}" for i in range(cols * rows)]
    cells = []
    for r in range(rows):
        for c in range(cols):
            x0, x1 = W * c // cols, W * (c + 1) // cols
            y0, y1 = H * r // rows, H * (r + 1) // rows
            sub = m[y0:y1, x0:x1]
            if sub.sum() < 500:
                continue
            ys, xs = np.where(sub)
            cells.append((x0, y0, x1, y1, ys.max() - ys.min() + 1))
    blocks = [h / a.height for *_, h in cells]
    if a.same_block:
        blocks = [max(blocks)] * len(blocks)
    excl = tuple(e for e in a.exclude.split(",") if e)
    for (x0, y0, x1, y1, h), b, n in zip(cells, blocks, names):
        crop = im.crop((x0, y0, x1, y1))
        cm = m[y0:y1, x0:x1]
        ca = np.asarray(crop).copy()
        ca[~cm] = MAGENTA  # xoá logo và rác ngoài vật
        tmp = out / f"_{n}_cell.png"
        Image.fromarray(ca.astype(np.uint8)).save(tmp)
        bi = max(1, int(round(b)))
        r = process(tmp, out / f"{n}.png", block=bi, keep_parts=a.keep_parts, exclude=excl)
        tmp.unlink()
        print(n, r)


if __name__ == "__main__":
    main()

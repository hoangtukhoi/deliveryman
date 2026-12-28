"""Tile cỏ công viên 16×16, 4 biến thể, vẽ bằng code (bảng màu leaf-*), lặp liền mạch.

Chạy:  python art/src/make_park_tiles.py  ->  art/final/tiles/tiles-park.png (64×16) + tiles-park.json
Cỏ nền `leaf`, khóm cỏ chữ V `leaf-dark`, đầu ngọn sáng `leaf-light`; biến thể 3 có hoa nhỏ.
Không có viền: mép cỏ giáp lối đi lát gạch do màu tương phản tự tách.
"""
import json
import random
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
PAL = json.loads((ROOT / "art/palette.json").read_text(encoding="utf-8"))["colors"]
C = {k: tuple(int(v[i:i + 2], 16) for i in (1, 3, 5)) + (255,) for k, v in PAL.items()}
T = 16


def tile(seed, flowers=0):
    rnd = random.Random(seed)
    im = Image.new("RGBA", (T, T), C["leaf"])
    px = im.load()
    # đốm màu nền lệch nhẹ cho đỡ phẳng
    for _ in range(10):
        px[rnd.randrange(T), rnd.randrange(T)] = C["leaf-dark"]
    # khóm cỏ: chữ V 3 px rộng, 2 px cao, ngọn sáng
    for _ in range(4):
        x, y = rnd.randrange(1, T - 2), rnd.randrange(1, T - 1)
        px[x, y] = C["leaf-dark"]
        px[x + 2, y] = C["leaf-dark"]
        px[x + 1, y] = C["leaf-dark"]
        px[x, y - 1] = C["leaf-light"]
        px[x + 2, y - 1] = C["leaf-light"]
    for _ in range(flowers):
        x, y = rnd.randrange(1, T - 1), rnd.randrange(1, T - 1)
        col = rnd.choice(["white", "wall-yellow", "pink"])
        px[x, y] = C[col]
        px[x, y + 1] = C["leaf-dark"]
    return im


def main():
    out = ROOT / "art/final/tiles"
    sheet = Image.new("RGBA", (T * 4, T))
    for i, (seed, fl) in enumerate([(11, 0), (23, 0), (37, 0), (51, 2)]):
        sheet.paste(tile(seed, fl), (i * T, 0))
    sheet.save(out / "tiles-park.png")
    meta = {"tile_size": T, "tiles": {f"grass-{i}": [i, 0] for i in range(4)},
            "_doc": "Cỏ công viên, sinh bởi art/src/make_park_tiles.py"}
    (out / "tiles-park.json").write_text(json.dumps(meta, ensure_ascii=False, indent=1), encoding="utf-8")
    sheet.resize((T * 4 * 8, T * 8), Image.NEAREST).save(ROOT / "art/work/tiles-park_x8.png")
    print("ok", out / "tiles-park.png")


if __name__ == "__main__":
    main()

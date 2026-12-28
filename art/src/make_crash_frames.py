"""Tạo animation ngã xe (ANIM A4, phần XE) từ xe shipper đã duyệt, không dùng ảnh AI.

Chạy:  python art/src/make_crash_frames.py
Xuất:  art/work/anim/shipper-bike-crash/f0..f3.png, sheet.png, sheet.json, preview.gif
       art/work/anim/shipper-bike-crash/bike-empty.png  (xe không người, dùng cho frame xe nằm)

Cảnh ngã được GHÉP trong engine, không vẽ thành 1 tấm:
  - XE (file này): f0 trượt, quay 20 độ -> f1 quay 55 độ -> f2 đổ, xe trống quay 80 độ -> f3 nằm yên 90 độ.
  - NGƯỜI: sprite riêng `shipper-fallen` (Gemini, ANIM A4), xuất hiện ở f2, văng sang TRÁI.
  - ĐỒ: icon hàng hoá văng ra từ thùng + `fx-impact` lúc chạm đất (+ `fx-spill` nếu là trà sữa).

Cách xoay: phóng to 8 lần, xoay NEAREST, thu nhỏ bằng màu chiếm đa số mỗi ô 8x8 (giữ nét pixel,
không sinh màu mới), rồi vá viền. Toạ độ đo trên art/final/vehicles/shipper-bike.png (20 x 36).
"""
import json
from collections import Counter
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "art/final/vehicles/shipper-bike.png"
OUT = ROOT / "art/work/anim/shipper-bike-crash"
PAL = json.loads((ROOT / "art/palette.json").read_text(encoding="utf-8"))["colors"]


def rgb(name):
    h = PAL[name]
    return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)) + (255,)


OUTLINE = rgb("outline")
CANVAS = 40
SCALE = 8
FRAMES = [  # (góc quay ngược chiều kim đồng hồ: đầu xe sang trái, đuôi văng phải; có người lái?)
    (20, True),
    (55, True),
    (80, False),
    (90, False),
]


def empty_bike(src):
    """Xoá người lái: tay nắm thay tay, sàn để chân (hàng 12-15) và yên xe (hàng 16-21)."""
    im = src.copy()
    p = im.load()
    for x in (4, 15):
        p[x, 10] = rgb("metal-dark")
    for x in (4, 15):
        p[x, 11] = rgb("asphalt-light")
    for y in range(12, 16):
        for x in range(4, 16):
            p[x, y] = rgb("asphalt-light") if (y == 12 or x == 4) else rgb("asphalt")
    for y in range(16, 22):
        for x in range(5, 15):
            p[x, y] = rgb("asphalt") if x == 5 else rgb("asphalt-deep")
    return im


def outline_fix(im):
    p = im.load()
    W, H = im.size
    fix = []
    for y in range(H):
        for x in range(W):
            if p[x, y][3]:
                continue
            for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if 0 <= nx < W and 0 <= ny < H and p[nx, ny][3] and p[nx, ny] != OUTLINE:
                    fix.append((x, y))
                    break
    for x, y in fix:
        p[x, y] = OUTLINE
    return im


def rotate(src, angle):
    big = Image.new("RGBA", (CANVAS * SCALE, CANVAS * SCALE), (0, 0, 0, 0))
    s = src.resize((src.width * SCALE, src.height * SCALE), Image.NEAREST)
    big.paste(s, ((big.width - s.width) // 2, (big.height - s.height) // 2))
    big = big.rotate(angle, Image.NEAREST)
    bp = big.load()
    out = Image.new("RGBA", (CANVAS, CANVAS), (0, 0, 0, 0))
    op = out.load()
    for y in range(CANVAS):
        for x in range(CANVAS):
            cnt = Counter(bp[x * SCALE + i, y * SCALE + j] for i in range(SCALE) for j in range(SCALE))
            opaque = sum(n for c, n in cnt.items() if c[3])
            if opaque * 2 <= SCALE * SCALE:
                continue
            op[x, y] = max(((c, n) for c, n in cnt.items() if c[3]), key=lambda t: t[1])[0]
    return outline_fix(out)


def main():
    src = Image.open(SRC).convert("RGBA")
    empty = empty_bike(src)
    OUT.mkdir(parents=True, exist_ok=True)
    empty.save(OUT / "bike-empty.png")
    frames = [rotate(src if rider else empty, a) for a, rider in FRAMES]
    for i, f in enumerate(frames):
        f.save(OUT / f"f{i}.png")
    sheet = Image.new("RGBA", (CANVAS * len(frames), CANVAS), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        sheet.paste(f, (i * CANVAS, 0))
    sheet.save(OUT / "sheet.png")
    meta = {"frames": len(frames), "frame_size": [CANVAS, CANVAS], "fps": 10, "loop": False,
            "anchor": [CANVAS // 2, CANVAS // 2],
            "_doc": "Chỉ là phần XE. f0-f1: xe trượt quay, người còn trên xe. f2: xe đổ (không người) -> lúc này "
                    "engine sinh sprite shipper-fallen văng sang trái, icon hàng văng ra, fx-impact. f3: xe nằm "
                    "yên, giữ tới khi người đứng dậy. Engine tự trượt xe vài px trong f2. Rẽ phải thì lật ngang cả cảnh."}
    (OUT / "sheet.json").write_text(json.dumps(meta, ensure_ascii=False, indent=2), encoding="utf-8")
    gif = []
    for k in [None, None, 0, 1, 2, 3, 3, 3, 3, 3]:
        f = Image.new("RGBA", (CANVAS * 6, CANVAS * 6), (69, 67, 77, 255))
        layer = src if k is None else frames[k]
        if k is None:
            tmp = Image.new("RGBA", (CANVAS, CANVAS), (0, 0, 0, 0))
            tmp.paste(src, ((CANVAS - src.width) // 2, (CANVAS - src.height) // 2))
            layer = tmp
        f.alpha_composite(layer.resize((CANVAS * 6, CANVAS * 6), Image.NEAREST))
        gif.append(f.convert("P"))
    gif[0].save(OUT / "preview.gif", save_all=True, append_images=gif[1:], duration=110, loop=0)
    print("ok")


if __name__ == "__main__":
    main()

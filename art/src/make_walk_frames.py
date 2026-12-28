"""Shipper đi bộ xách túi (ANIM B1): thân trên lấy từ ảnh Gemini đã xử lý, chân vẽ lại bằng code.

Chạy:  python art/src/make_walk_frames.py
Vào:   art/work/anim/shipper-walk/f1.png  (frame đứng thẳng của Gemini, túi ở tay PHẢI)
Xuất:  art/work/anim/shipper-walk-cycle/f0..f3.png, sheet.png, sheet.json, preview.gif

Vì sao: bản Gemini để túi nhảy sang tay trái ở frame 3, và chân thu về 20 px bị lem.
Chân: 2 cột, mỗi chân 2 px. Chân bước lên trước (về phía trên ảnh) ngắn hơn 1 px, chân sau dài hơn 1 px.
"""
import json
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "art/work/anim/shipper-walk/f1.png"
OUT = ROOT / "art/work/anim/shipper-walk-cycle"
PAL = json.loads((ROOT / "art/palette.json").read_text(encoding="utf-8"))["colors"]


def C(n):
    h = PAL[n]
    return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)) + (255,)


OUTLINE = C("outline")
HIP = 14          # hàng bắt đầu chân
LEG_X = {"L": (4, 5), "R": (7, 8)}
BAG_X0 = 10       # cột từ đây sang phải là túi, giữ nguyên
W, H = 14, 22


def outline(im):
    p = im.load()
    add = [(x, y) for y in range(H) for x in range(W) if not p[x, y][3] and any(
        0 <= nx < W and 0 <= ny < H and p[nx, ny][3] and p[nx, ny] != OUTLINE
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)))]
    for x, y in add:
        p[x, y] = OUTLINE
    return im


def strip_outline(im):
    """Bỏ viền cũ để vẽ lại sau khi đổi hình."""
    p = im.load()
    for y in range(H):
        for x in range(W):
            if p[x, y] == OUTLINE:
                p[x, y] = (0, 0, 0, 0)


def frame(base, left_len, right_len, bag_dy):
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    im.paste(base, (0, 0))
    strip_outline(im)
    p = im.load()
    bag = {}
    for y in range(HIP - 1, H):
        for x in range(W):
            if x >= BAG_X0 and p[x, y][3]:
                bag[(x, y)] = p[x, y]
            if y >= HIP:
                p[x, y] = (0, 0, 0, 0)
    for (x, y), c in bag.items():
        if 0 <= y + bag_dy < H:
            p[x, y + bag_dy] = c
    for side, n in (("L", left_len), ("R", right_len)):
        x0, x1 = LEG_X[side]
        for y in range(HIP, HIP + n):
            p[x0, y] = C("asphalt")
            p[x1, y] = C("asphalt-deep")
        p[x0, HIP + n] = C("skin-dark")   # giày nâu
        p[x1, HIP + n] = C("skin-dark")
    return outline(im)


def main():
    base = Image.open(SRC).convert("RGBA")
    OUT.mkdir(parents=True, exist_ok=True)
    # (chân trái dài, chân phải dài, túi lệch dọc)
    spec = [(3, 5, 0), (4, 4, -1), (5, 3, 0), (4, 4, -1)]
    frames = [frame(base, *s) for s in spec]
    sheet = Image.new("RGBA", (W * 4, H), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        f.save(OUT / f"f{i}.png")
        sheet.alpha_composite(f, (i * W, 0))
    sheet.save(OUT / "sheet.png")
    (OUT / "sheet.json").write_text(json.dumps(
        {"frames": 4, "frame_size": [W, H], "fps": 8, "loop": True, "anchor": [7, 20],
         "_doc": "Shipper đi bộ về phía trên ảnh, túi ở tay phải. f0 chân trái bước lên, f1 đứng (túi nảy), "
                 "f2 chân phải bước lên, f3 đứng. Đi hướng khác thì engine xoay (người nhìn từ trên xuống)."},
        ensure_ascii=False, indent=2), encoding="utf-8")
    gif = []
    for f in frames * 2:
        g = Image.new("RGBA", (W * 8, H * 8), (69, 67, 77, 255))
        g.alpha_composite(f.resize((W * 8, H * 8), Image.NEAREST))
        gif.append(g.convert("P"))
    gif[0].save(OUT / "preview.gif", save_all=True, append_images=gif[1:], duration=125, loop=0)
    print("ok")


if __name__ == "__main__":
    main()

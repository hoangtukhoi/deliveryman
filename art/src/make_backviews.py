"""Chân dung quay lưng (cho minigame chụp lén), sửa bằng code từ chân dung mặt trước đã duyệt.

Chạy:  python art/src/make_backviews.py
Ra:    art/work/portraits/portrait-<tên>-back.png + preview_backviews_x3.png
Cách làm: giữ nguyên dáng đầu và áo. Vùng mặt (mọi pixel không phải viền trong khung đầu) tô thành tóc
có vệt bóng; tai và gáy giữ da; bỏ hàng nút / dây áo phía trước bằng màu áo bên cạnh.
Dấu hiệu sắp quay lại do game vẽ (đầu giật + dấu "?"), không cần ảnh riêng.
"""
import json
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
PAL = json.loads((ROOT / "art/palette.json").read_text(encoding="utf-8"))["colors"]
C = {k: tuple(int(v[i:i + 2], 16) for i in (1, 3, 5)) + (255,) for k, v in PAL.items()}
INV = {v[:3]: k for k, v in C.items()}
SRC = ROOT / "art/final/people/portraits"
OUT = ROOT / "art/work/portraits"

# tên: (hàng chân tóc sau gáy, [(x0,x1,y0,y1) vùng giữ da: tai / gáy], cột nút áo (x0,x1,y0,y1) hoặc None, màu áo thay nút)
SPEC = {
    "khach-nam": dict(hairline=44, neck=(44, 48), collar=(49, 52), keep=[(21, 25, 29, 38), (55, 60, 29, 38)], placket=(33, 40, 53, 78), shirt=None),
    "co-gai": dict(hairline=50, neck=None, collar=None, keep=[], placket=(38, 44, 50, 78), shirt="wall-yellow-light"),
}
SKINS = {"skin", "skin-light", "skin-mid", "skin-dark", "brick", "brick-light", "brick-dark", "white", "pink", "pink-dark",
         "concrete", "concrete-light", "metal", "metal-light", "paint-line", "red-dark"}


def name(p):
    return INV.get(p[:3])


def back(src, sp, turn=False):
    im = src.copy()
    px = im.load()
    W, H = im.size
    def solid(x, y):
        return 0 <= x < W and 0 <= y < H and px[x, y][3] > 0

    top = min(y for y in range(H) for x in range(W) if solid(x, y))
    for y in range(sp["hairline"]):
        xs = [x for x in range(W) if solid(x, y) and name(px[x, y]) != "outline"]
        if not xs:
            continue
        x0, x1 = min(xs), max(xs)
        for x in range(x0, x1 + 1):
            if not solid(x, y) or any(a <= x <= b and c <= y <= d for a, b, c, d in sp["keep"]):
                continue
            n = name(px[x, y])
            interior = n == "outline" and all(solid(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            if n in SKINS or interior:
                # tóc gáy: nền asphalt-deep, vài điểm sáng phía trên-trái (đèn trên-trái)
                hi = y - top < 12 and x < (x0 + x1) // 2 and (x + y) % 5 == 0
                px[x, y] = C["asphalt"] if hi else C["asphalt-deep"]
    if sp["neck"]:
        # gáy: da phẳng, mép trái tối hơn
        for y in range(sp["neck"][0], sp["neck"][1] + 1):
            xs = [x for x in range(W) if solid(x, y) and name(px[x, y]) != "outline"]
            for x in xs:
                px[x, y] = C["skin-mid"] if x <= min(xs) + 1 else C["skin"]
    if sp["collar"]:
        # cổ áo sau gáy: một dải màu áo đậm thay cho cổ chữ V phía trước
        for y in range(sp["collar"][0], sp["collar"][1] + 1):
            xs = [x for x in range(W) if solid(x, y) and name(px[x, y]) != "outline"]
            for x in xs:
                px[x, y] = C["skin-dark"] if y == sp["collar"][1] else C["skin-mid"]
    if sp["placket"]:
        a, b, c, d = sp["placket"]
        for y in range(c, min(d + 1, H)):
            for x in range(a, b + 1):
                if not px[x, y][3] or name(px[x, y]) == "outline":
                    continue
                if sp["shirt"]:
                    px[x, y] = C[sp["shirt"]]
                else:  # áo sọc: lấy màu pixel ngoài cột nút cùng hàng
                    px[x, y] = px[a - 4, y]
    if turn:
        # nghiêng đầu sang phải: lộ tai phải + một mẩu má (da) sát mép phải đầu ở tầm mắt
        for y in range(26, 40):
            xs = [x for x in range(W) if px[x, y][3] and name(px[x, y]) != "outline"]
            if not xs:
                continue
            x1 = max(xs)
            for x in range(x1 - 3, x1 + 1):
                px[x, y] = C["skin"] if x < x1 else C["skin-mid"]
    return im


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    tiles = []
    for nm, sp in SPEC.items():
        src = Image.open(SRC / f"portrait-{nm}.png").convert("RGBA")
        b = back(src, sp)
        b.save(OUT / f"portrait-{nm}-back.png")
        tiles += [src, b]
    prev = Image.new("RGBA", (84 * len(tiles), 84), C["wall-yellow-dark"])
    for k, im in enumerate(tiles):
        prev.paste(im, (k * 84 + 2, 2), im)
    prev.resize((prev.width * 3, prev.height * 3), Image.NEAREST).save(OUT / "preview_backviews_x3.png")
    print("ok")


if __name__ == "__main__":
    main()

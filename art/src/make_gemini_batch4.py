"""Cắt ảnh Gemini đợt 4 (2026-12-12): chân dung nhân vật sự kiện và tòa nhà sự kiện.

Chạy:  python art/src/make_gemini_batch4.py [--final]   (--final chép từ art/work/batch4/ sang art/final/)
- raw/people/portraits2_v1.png, portraits2-sad_v1.png (lưới 3 x 2) -> people/portraits/portrait-<tên>[-sad].png, 80 x 80
- raw/buildings/<tên>_v1.png -> buildings/<tên>.png, thu theo BUILD (chiều cao đích); thiếu ảnh nào thì bỏ qua ảnh đó
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).parent))
import make_gemini_batch3 as b3  # noqa: E402
from process_ai_sprite import ROOT  # noqa: E402

RAW, OUT, F = ROOT / "art/raw", ROOT / "art/work/batch4", ROOT / "art/final"
b3.OUT = OUT
FACES = ["chu-nam", "minh", "con-trai", "chi-hang", "chi-mai", "an-danh"]
BUILD = {"shop-herbal": 108, "shop-cafe": 108, "warehouse": 110, "apartment": 116, "market": 100}


def clean_star(im):
    """Xóa dấu ✦ của Gemini đè lên vai khách ẩn danh (ô dưới phải)."""
    a = np.asarray(im).astype(int).copy()
    v = a[684:742, 1100:1156]
    r, g, b = v[..., 0], v[..., 1], v[..., 2]
    pink = (r > 170) & (b > 170)
    grey = ~pink & (g > 72)
    v[pink] = b3.MAG
    v[grey] = (46, 44, 50)
    return Image.fromarray(a.astype(np.uint8))


def main(final):
    OUT.mkdir(parents=True, exist_ok=True)
    done = {}
    for suf in ("", "-sad"):
        im = Image.open(RAW / f"people/portraits2{suf}_v1.png").convert("RGB")
        im = clean_star(im)
        W, H = im.size
        for i, n in enumerate(FACES):
            x, y = i % 3 * W // 3, i // 3 * H // 2
            cell = im.crop((x, y, x + W // 3, y + H // 2))
            p = b3.fit(cell, (0, 0) + cell.size, 0, f"p-{n}{suf}", keep=False, scale=76 * b3.K / 376)
            if p.width > 80:
                d = (p.width - 80) // 2
                p = p.crop((d, 0, d + 80, p.height))
            c = Image.new("RGBA", (80, 80))
            c.alpha_composite(p, ((80 - p.width) // 2, 80 - p.height))
            done[f"people/portraits/portrait-{n}{suf}"] = c
    for n, h in BUILD.items():
        src = RAW / f"buildings/{n}_v1.png"
        if not src.exists():
            print("thiếu", src)
            continue
        im = Image.open(src).convert("RGB")
        done[f"buildings/{n}"] = b3.fit(im, (0, 0) + im.size, h, n, keep=False)
    items = list(done.items())
    refs = [Image.open(F / p).convert("RGBA") for p in ("people/portraits/portrait-khach-nam.png", "people/portraits/portrait-khach-nu.png")]
    refb = [Image.open(F / p).convert("RGBA") for p in ("buildings/shop-grocery.png", "buildings/tube-house-a.png")]
    rows = [[i for _, i in items[:6]] + refs, [i for _, i in items[6:12]], [i for _, i in items[12:]] + refb]
    sh = Image.new("RGBA", (max(sum(i.width + 4 for i in r) for r in rows) + 4, sum(max(i.height for i in r) + 4 for r in rows) + 4), (150, 152, 160, 255))
    y = 4
    for r in rows:
        x, h = 4, max(i.height for i in r)
        for i in r:
            sh.alpha_composite(i, (x, y + h - i.height)); x += i.width + 4
        y += h + 4
    sh.resize((sh.width * 2, sh.height * 2), Image.NEAREST).save(OUT / "preview_x2.png")
    print({k: v.size for k, v in done.items()})
    if final:
        for k, v in done.items():
            v.save(F / f"{k}.png")


if __name__ == "__main__":
    main("--final" in sys.argv)

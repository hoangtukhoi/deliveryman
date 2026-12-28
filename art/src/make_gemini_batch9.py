"""Cắt ảnh Gemini đợt 9 (2026-12-13): chân dung nhân vật và cận cảnh cho 11 sự kiện mới trong events.json.

Chạy:  python -X utf8 art/src/make_gemini_batch9.py [--final]   (xem trước ở art/work/batch9/)
- raw/people/portraits3{,-sad}_v1.png, story-closeups_v1.png (lưới 3 x 2) -> people/portraits/portrait-<tên>[-sad].png, 80 x 80
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).parent))
import make_gemini_batch3 as b3  # noqa: E402
from process_ai_sprite import ROOT  # noqa: E402

RAW, OUT, F = ROOT / "art/raw/people", ROOT / "art/work/batch9", ROOT / "art/final/people/portraits"
b3.OUT = OUT
FACES = ["cong-an", "ngoc", "tram", "me-ngoc", "chu-bay", "khang"]
CLOSE = ["cho-gam", "cho-vui", "pizza-20", "mai-dep", "mai-trui", "banh-giau"]
EXCL = b3.EXCL
STRAW = ("#b88a35", "#e8c25a", "#f6df92")
GREEN, PINK = ("#1c3a2b", "#2c6340", "#4c9649"), ("#b8607a", "#ea98a4", "#ea98a4")
CREAM, TEAL, BROWN = ("#b88a35", "#f5cfa8", "#f7f4ee"), ("#0f5a58", "#1b9a8a", "#1b9a8a"), ("#6b4130", "#6b4130", "#a56b4b")


def clean_star(im, tin):
    """Xoá dấu ✦ của Gemini (ô dưới phải): nền về hồng, chỗ đè lên vật thì lấy màu ngay bên cạnh cùng hàng."""
    a = np.asarray(im).astype(int).copy()
    y0, y1, x0, x1 = 682, 744, 1100, 1158
    v = a[y0:y1, x0:x1]
    if tin:
        a[y0:y1, x0:x1] = a[y0:y1, x0 - 58:x1 - 58]
        return Image.fromarray(a.astype(np.uint8))
    r, g, b = v[..., 0], v[..., 1], v[..., 2]
    bg = (r > 150) & (b > 170)
    v[~bg & (r + g + b > 300)] = (74, 92, 128)
    v[bg] = b3.MAG
    return Image.fromarray(a.astype(np.uint8))


def ramp(a, m, cols, cuts):
    """Vùng m: đổi sang dải màu cols (tối -> sáng) theo độ sáng, ngưỡng cuts."""
    lum = a.sum(-1) / 3
    k = np.digitize(lum, cuts)
    a[m] = np.array([tuple(int(c[i:i + 2], 16) for i in (1, 3, 5)) for c in cols])[k][m]


def dye(cell, n):
    """Bảng 44 màu kéo lệch vài màu áo của Gemini: tự chọn dải màu trong bảng cho từng món đồ."""
    a = np.asarray(cell).astype(int).copy()
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    low = np.arange(a.shape[0])[:, None] > a.shape[0] * .66  # vùng áo
    if n == "cong-an":
        ramp(a, (g > r + 6) & (g > b + 25), GREEN, (62, 92))
    elif n == "ngoc":
        ramp(a, low & (r > 190) & (r - g > 85) & (b > 70) & (b < 160), PINK, (125, 148))
    elif n == "tram":
        ramp(a, low & (r > 150) & (g > 130) & (abs(r - g) < 45) & (r - b < 95) & (r - b > 12), CREAM, (165, 205))
        ramp(a, ~low & (b > r + 15) & (g > r + 15), TEAL, (80, 110))
    elif n == "chu-bay":
        low = np.arange(a.shape[0])[:, None] > a.shape[0] * .69
        hat = (np.arange(a.shape[0])[:, None] > a.shape[0] * .4) & (r > 95) & (r - g < 56) & (r - g > 12) & (g - b > 41)
        ramp(a, hat, STRAW, (118, 150))
        ramp(a, low & ~hat & (r > 60) & (r - g > 15) & (r - g < 62) & (r - b > 35), BROWN, (80, 112))
    return Image.fromarray(a.astype(np.uint8))


def main(final):
    OUT.mkdir(parents=True, exist_ok=True)
    done = {}
    for src, names, suf in (("portraits3_v1", FACES, ""), ("portraits3-sad_v1", FACES, "-sad"), ("story-closeups_v1", CLOSE, "")):
        im = clean_star(Image.open(RAW / f"{src}.png").convert("RGB"), names is CLOSE)
        W, H = im.size
        for i, n in enumerate(names):
            x, y = i % 3 * W // 3, i // 3 * H // 2
            cell = dye(im.crop((x, y, x + W // 3, y + H // 2)), n)
            b3.EXCL = [] if n == "me-ngoc" else EXCL  # áo tím: giữ lại các màu tím
            p = b3.fit(cell, (0, 0) + cell.size, 0, f"p-{n}{suf}", keep=names is CLOSE, scale=76 * b3.K / 376)
            if p.width > 80:
                d = (p.width - 80) // 2
                p = p.crop((d, 0, d + 80, p.height))
            c = Image.new("RGBA", (80, 80))
            c.alpha_composite(p, ((80 - p.width) // 2, 80 - p.height - (8 if n == "banh-giau" else 0)))
            done[f"portrait-{n}{suf}"] = c
    ims = list(done.values()) + [Image.open(F / f"portrait-{n}.png").convert("RGBA") for n in ("khach-nam", "chi-hang")]
    sh = Image.new("RGBA", (6 * 84, (len(ims) + 5) // 6 * 84), (235, 230, 220, 255))
    for i, p in enumerate(ims):
        sh.alpha_composite(p, (i % 6 * 84 + 2, i // 6 * 84 + 2))
    sh.resize((sh.width * 3, sh.height * 3), Image.NEAREST).save(OUT / "preview_x3.png")
    if final:
        for k, v in done.items():
            v.save(F / f"{k}.png")
    print(len(done))


if __name__ == "__main__":
    main("--final" in sys.argv)

"""Đồ đặt trong phòng trọ, nhìn chính diện (Gemini web, nền magenta).
art/raw/props/room-fridge_v1.png: trái tủ lạnh, phải thùng xốp -> final/props/room-fridge.png, room-box.png
Thu nhỏ kiểu pixel: lấy trung bình khối, alpha cắt cứng, ép ít màu, viền tối 1 px."""
from pathlib import Path
import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "art/raw/props/room-fridge_v1.png"
OUT = ROOT / "art/final/props"
OUTLINE = (31, 26, 36)
# (tên, chiều cao trong phòng 640x360)
TARGETS = [("room-fridge", 64), ("room-box", 38)]


def main():
    a = np.asarray(Image.open(SRC).convert("RGB")).astype(int)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    bg = (r > 150) & (b > 150) & (g < .6 * np.minimum(r, b))
    fg = ndimage.binary_opening(~bg, iterations=2)
    lab, n = ndimage.label(fg)
    sizes = ndimage.sum(fg, lab, range(1, n + 1))
    big = sorted(range(1, n + 1), key=lambda i: -sizes[i - 1])[:2]  # bỏ dấu lấp lánh góc phải
    objs = sorted(big, key=lambda i: ndimage.center_of_mass(fg, lab, i)[1])  # trái sang phải
    for (name, H), li in zip(TARGETS, objs):
        m = ndimage.binary_fill_holes(lab == li)
        ys, xs = np.where(m)
        y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
        rgb = a.copy(); rgb[~m] = OUTLINE
        crop = Image.fromarray(rgb[y0:y1, x0:x1].astype(np.uint8))
        mk = Image.fromarray((m[y0:y1, x0:x1] * 255).astype(np.uint8))
        k = (H - 2) / crop.height
        w, h = max(1, round(crop.width * k)), H - 2
        crop, mk = crop.resize((w, h), Image.BOX), mk.resize((w, h), Image.BOX)
        crop = crop.quantize(16, method=Image.Quantize.MEDIANCUT).convert("RGB")
        alpha = np.asarray(mk) > 110
        out = np.zeros((h + 2, w + 2, 4), np.uint8)
        al = np.zeros((h + 2, w + 2), bool); al[1:-1, 1:-1] = alpha
        out[1:-1, 1:-1, :3] = np.asarray(crop)
        ring = ndimage.binary_dilation(al) & ~al
        out[ring, :3] = OUTLINE
        out[al | ring, 3] = 255
        OUT.mkdir(parents=True, exist_ok=True)
        Image.fromarray(out).save(OUT / f"{name}.png")
        print(name, out.shape[1], "x", out.shape[0])


if __name__ == "__main__":
    main()

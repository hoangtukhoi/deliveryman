"""Đồ nội thất mua ở Đồ gia dụng Nhà Vui (thị trấn), nhìn chính diện như tủ lạnh (Gemini web, nền magenta, lưới 4 x 3).
Chạy:  python -X utf8 art/src/make_room_furniture.py
art/raw/props/room-furniture_v1.png -> art/final/props/room-<mã>.png (mã như Town.Furn trong Town.cs)
Thu nhỏ kiểu pixel: trung bình khối, alpha cắt cứng, ép 16 màu, viền tối 1 px (như make_room_props.py)."""
from pathlib import Path
import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "art/raw/props/room-furniture_v1.png"
OUT = ROOT / "art/final/props"
OUTLINE = (31, 26, 36)
# theo ô lưới trái->phải, trên->dưới: (mã, cỡ trong phòng 640x360: "h" = cao, "w" = rộng)
CELLS = [("nem", "w", 136), ("giuong", "w", 136), ("quat", "h", 52), ("ban-ghe", "h", 34),
         ("bep-doi", "h", 40), ("lich", "h", 30), ("cay-canh", "h", 36), ("tranh", "h", 24),
         ("den", "h", 26), ("tham", "w", 62), ("poster", "h", 26), ("long-den", "h", 38)]


def main():
    a = np.asarray(Image.open(SRC).convert("RGB")).astype(int)
    H0, W0 = a.shape[:2]
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    bg = (r > 120) & (b > 120) & (g < .55 * np.minimum(r, b))  # hồng magenta, kể cả mép pha màu
    fg = ndimage.binary_opening(~bg, iterations=1)
    cw, ch = W0 // 4, H0 // 3
    for idx, (name, dim, size) in enumerate(CELLS):
        cx, cy = idx % 4, idx // 4
        cell = np.zeros_like(fg)
        cell[cy * ch:(cy + 1) * ch, cx * cw:(cx + 1) * cw] = fg[cy * ch:(cy + 1) * ch, cx * cw:(cx + 1) * cw]
        lab, n = ndimage.label(cell)
        sizes = ndimage.sum(cell, lab, range(1, n + 1))
        keep = [i + 1 for i, s in enumerate(sizes) if s > max(300, sizes.max() * .05)]  # bỏ dấu lấp lánh, đốm lẻ
        m = np.isin(lab, keep)  # không lấp lỗ: nền hồng lọt qua lồng quạt, gầm bàn phải trong suốt
        ys, xs = np.where(m)
        y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
        rgb = a.copy(); rgb[~m] = OUTLINE
        crop = Image.fromarray(rgb[y0:y1, x0:x1].astype(np.uint8))
        mk = Image.fromarray((m[y0:y1, x0:x1] * 255).astype(np.uint8))
        k = (size - 2) / (crop.height if dim == "h" else crop.width)
        w, h = max(1, round(crop.width * k)), max(1, round(crop.height * k))
        crop, mk = crop.resize((w, h), Image.BOX), mk.resize((w, h), Image.BOX)
        crop = crop.quantize(16, method=Image.Quantize.MEDIANCUT).convert("RGB")
        alpha = np.asarray(mk) > 110
        out = np.zeros((h + 2, w + 2, 4), np.uint8)
        al = np.zeros((h + 2, w + 2), bool); al[1:-1, 1:-1] = alpha
        out[1:-1, 1:-1, :3] = np.asarray(crop)
        ring = ndimage.binary_dilation(al) & ~al
        out[ring, :3] = OUTLINE
        out[al | ring, 3] = 255
        Image.fromarray(out).save(OUT / f"room-{name}.png")
        print(name, out.shape[1], "x", out.shape[0])


if __name__ == "__main__":
    main()

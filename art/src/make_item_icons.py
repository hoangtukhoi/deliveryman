"""Icon vật phẩm 32 x 32 từ các tấm Gemini web 4 x 4 (2026-12-13, PLAN_DOISONG.md mục 12: túi đồ, mua bán dạng ô).

Chạy:  python -X utf8 art/src/make_item_icons.py
- art/raw/icons/icons-<tấm>_v1.png (1024 x 1024, nền hồng) -> art/final/icons/items-32.png + items-32.json
- tấm nào chưa có file thì bỏ qua; xem trước phóng 3 lần ở art/work/icons/items-x3.png
"""
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

sys.path.insert(0, str(Path(__file__).parent))
from process_ai_sprite import ROOT  # noqa: E402

RAW, OUT = ROOT / "art/raw/icons", ROOT / "art/final/icons"
S, FIT, COLORS = 32, 28, 14
OUTLINE = (31, 26, 36)
SHEETS = {
    "food": ["com-suon", "com-bicha", "pho-bo", "pho-ga", "pizza", "banh-kem", "tra-sua", "cafe-sua",
             "banhmi-thit", "nuoc-mia", "migoi", "thuoc-tieuhoa", "thuoc-cam", "vitamin", "thuoc-bo", "energy"],
    "gear": ["can", "poncho", "kit", "lotto", "bike", "rack", "shock", "box",
             "tank", "tarp", "phone", "light", "can-tre", "can-may", "lo", "lo-lon"],
    "ingredients": ["gao", "banh-pho", "trung", "thit-heo", "thit-bo", "ga", "ca", "tom",
                    "cua", "dau-hu", "rau-muong", "cai", "ca-chua", "kho-qua", "banhmi", "dau-an"],
    "misc": ["nuoc-mam", "duong", "toi", "gung", "me", "ca-ro", "ca-loc", "xoai",
             "ve-chai", "day-dong", "linh-kien", "bao", "xe-day", "ve-choi", "mon-hong", "mon-canh"],
    "furniture": ["chieu", "nem", "giuong", "bep-don", "bep-doi", "thung-xop", "tu-lanh", "ban-ghe",
                  "quat", "lich", "cay-canh", "tranh", "den", "tham", "poster", "long-den"],
    # món nấu ở bếp: id = "d-" + id công thức trong data/cooking.json
    "dishes-1": ["d-com-trang", "d-trung-luoc", "d-rau-muong-luoc", "d-cai-luoc", "d-tom-luoc", "d-cua-luoc", "d-ga-luoc", "d-thit-luoc",
                 "d-mi-goi-nau", "d-ga-ran", "d-ca-chien", "d-trung-chien", "d-dau-hu-chien", "d-tom-chien", "d-thit-chien", "d-ca-kho"],
    "dishes-2": ["d-thit-kho", "d-tom-rim", "d-ga-kho", "d-dau-hu-kho", "d-bo-kho", "d-rau-muong-xao", "d-cai-xao", "d-bo-xao-cai",
                 "d-bo-xao-rau-muong", "d-kho-qua-xao-trung", "d-cai-xao-tom", "d-ca-chua-xao-trung", "d-canh-cai-thit", "d-canh-rau-muong-thit", "d-canh-ca-chua-trung", "d-canh-kho-qua"],
    "dishes-3": ["d-canh-cai-tom", "d-canh-dau-hu", "d-canh-cua", "d-thit-kho-trung", "d-canh-chua-ca", "d-ga-kho-gung", "d-pho-bo-nha", "d-pho-ga-nha",
                 "d-com-chien-trung", "d-mi-trung", "d-tom-rang-me", "d-cua-rang-me", "d-khet", "d-oi", "d-hop", "d-mam-com"],
}
DARK = np.array([31, 26, 36])


def icon(cell):
    a = np.asarray(cell).astype(int)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    pink = (r > 170) & (b > 150) & (g < 110) & (abs(r - b) < 90)
    lab, _ = ndimage.label(pink)
    edge = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
    bg = np.isin(lab, list(edge)) | (pink & (g < 70))  # hồng nối ra mép ô, hoặc hồng đậm lọt giữa (cánh quạt)
    # hồng còn lọt qua lưới, khe hở (lờ lớn, cánh quạt, khói): cũng là nền
    bg |= (r > 110) & (b > 110) & (g < .55 * np.minimum(r, b))
    fg = ~bg
    fg = ndimage.binary_opening(fg, iterations=2)
    lab2, n = ndimage.label(fg)
    if n:
        sizes = ndimage.sum(fg, lab2, range(1, n + 1))
        fg = np.isin(lab2, [i + 1 for i, s in enumerate(sizes) if s >= .02 * sizes.max()])
    ys, xs = np.where(fg)
    y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
    rgb = a.copy()
    rgb[~fg] = DARK  # mép hoà vào màu viền tối, không ám hồng
    crop = Image.fromarray(rgb[y0:y1, x0:x1].astype(np.uint8))
    m = Image.fromarray((fg[y0:y1, x0:x1] * 255).astype(np.uint8))
    k = FIT / max(crop.size)
    w, h = max(1, round(crop.width * k)), max(1, round(crop.height * k))
    # thu nhỏ kiểu pixel: lấy trung bình khối (BOX), alpha cắt cứng, rồi ép còn ít màu, không chấm nhiễu
    crop, m = crop.resize((w, h), Image.BOX), m.resize((w, h), Image.BOX)
    am = np.asarray(m) >= 128
    q = crop.quantize(COLORS, method=Image.MEDIANCUT, dither=Image.Dither.NONE).convert("RGB")
    px = np.asarray(q).astype(np.uint8)
    out = np.zeros((S, S, 4), np.uint8)
    ox, oy = (S - w) // 2, (S - h) // 2
    out[oy:oy + h, ox:ox + w, :3] = px
    out[oy:oy + h, ox:ox + w, 3] = am * 255
    # viền 1 px màu outline chung bao quanh hình (giống sprite ngoài đường)
    solid = out[..., 3] > 0
    ring = ndimage.binary_dilation(solid) & ~solid
    out[ring] = (*OUTLINE, 255)
    out = Image.fromarray(out)
    return out


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    rows = [(k, v) for k, v in SHEETS.items() if (RAW / f"icons-{k}_v1.png").exists()]
    atlas = Image.new("RGBA", (16 * S, len(rows) * S))
    meta = {"size": S, "icons": {}, "_doc": "Icon vật phẩm (Gemini web, art/src/make_item_icons.py). Mỗi hàng một tấm: " + ", ".join(k for k, _ in rows)}
    for ri, (k, names) in enumerate(rows):
        im = Image.open(RAW / f"icons-{k}_v1.png").convert("RGB")
        c = im.width // 4
        for i, n in enumerate(names):
            ic = icon(im.crop((i % 4 * c, i // 4 * c, i % 4 * c + c, i // 4 * c + c)))
            atlas.paste(ic, (i * S, ri * S))
            meta["icons"][n] = [i * S, ri * S, S, S]
    atlas.save(OUT / "items-32.png")
    (OUT / "items-32.json").write_text(json.dumps(meta, ensure_ascii=False, indent=1), encoding="utf-8")
    prev = Image.new("RGBA", atlas.size, (60, 56, 70, 255))
    prev.alpha_composite(atlas)
    (ROOT / "art/work/icons").mkdir(parents=True, exist_ok=True)
    prev.resize((atlas.width * 3, atlas.height * 3), Image.NEAREST).save(ROOT / "art/work/icons/items-x3.png")
    print("tấm:", [k for k, _ in rows], "->", OUT / "items-32.png")


if __name__ == "__main__":
    main()

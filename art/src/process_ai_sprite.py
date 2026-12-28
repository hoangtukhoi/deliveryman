"""Xử lý ảnh AI (nền magenta) thành sprite game: tách nền -> thu về lưới pixel gốc -> ép palette -> viền 1 px.

Chạy:  python art/src/process_ai_sprite.py <ảnh_raw.png> <ảnh_ra.png> [--block N] [--bg magenta|green] [--keep-parts] [--exclude tên,màu]

- Tách nền: pixel cách màu nền > 90 (khoảng cách RGB) là vật; giữ thành phần liền lớn nhất
  (loại luôn logo ✦ của Gemini ở góc và các đốm rác).
- Lưới pixel: tự đo cỡ khối pixel AI vẽ (thường 8 px trên ảnh 1024) và tìm độ lệch lưới khớp nhất,
  rồi mỗi khối lấy MÀU XUẤT HIỆN NHIỀU NHẤT sau khi ép palette (không trộn màu, không nhòe).
- Viền: mọi pixel đặc giáp nền trong suốt đổi thành màu `outline` (STYLE.md mục 4).
"""
import argparse
import json
from collections import Counter
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = Path(__file__).resolve().parents[2]
PAL = json.loads((ROOT / "art/palette.json").read_text(encoding="utf-8"))["colors"]
NAMES = list(PAL)
P = np.array([[int(h[i:i + 2], 16) for i in (1, 3, 5)] for h in PAL.values()], dtype=float)
OUTLINE = NAMES.index("outline")
BG = {"magenta": (255, 0, 255), "green": (0, 255, 0)}


def subject_mask(a, bg, keep_parts=False):
    """Mặc định giữ mảng liền lớn nhất. keep_parts: giữ thêm mọi mảng >= 1% mảng lớn nhất (ghế, bàn đặt rời)."""
    m = np.sqrt(((a - bg) ** 2).sum(-1)) > 90
    lab, n = ndimage.label(m)
    if n == 0:
        raise SystemExit("không tìm thấy vật trên nền")
    sizes = ndimage.sum(m, lab, range(1, n + 1))
    if not keep_parts:
        return lab == (int(np.argmax(sizes)) + 1)
    keep = [i + 1 for i, s in enumerate(sizes) if s >= 0.01 * sizes.max()]
    return np.isin(lab, keep)


def estimate_block(a, mask):
    ys, xs = np.where(mask)
    runs = []
    for y in np.linspace(ys.min(), ys.max(), 25).astype(int):
        row = a[y, xs.min():xs.max() + 1]
        ch = np.where(np.abs(np.diff(row, axis=0)).sum(-1) > 40)[0]
        runs += list(np.diff(ch))
    runs = [r for r in runs if 3 <= r <= 32]
    return int(round(np.median(runs))) if runs else 8


def quantize(a, exclude=()):
    d = ((a[:, :, None, :] - P[None, None, :, :]) ** 2).sum(-1)
    for n in exclude:  # màu bị cấm cho asset này (vd. teal của "Giao Lẹ" trên xe NPC)
        d[:, :, NAMES.index(n)] = np.inf
    return d.argmin(-1)


def best_phase(q, mask, b):
    """Độ lệch lưới (ox, oy) cho các khối đồng màu nhất."""
    best = None
    for oy in range(b):
        for ox in range(b):
            sub = q[oy:, ox:]
            msk = mask[oy:, ox:]
            h, w = (sub.shape[0] // b) * b, (sub.shape[1] // b) * b
            blocks = sub[:h, :w].reshape(h // b, b, w // b, b).transpose(0, 2, 1, 3).reshape(h // b, w // b, -1)
            mb = msk[:h, :w].reshape(h // b, b, w // b, b).transpose(0, 2, 1, 3).reshape(h // b, w // b, -1)
            use = mb.mean(-1) > 0.5
            if not use.any():
                continue
            bl = blocks[use]
            purity = np.mean([np.bincount(r).max() / len(r) for r in bl[:: max(1, len(bl) // 400)]])
            if best is None or purity > best[0]:
                best = (purity, ox, oy)
    return best


def process(src, dst, block=None, bg="magenta", keep_parts=False, exclude=()):
    a = np.asarray(Image.open(src).convert("RGB")).astype(float)
    mask = subject_mask(a, np.array(BG[bg]), keep_parts)
    b = block or estimate_block(a, mask)
    q = quantize(a, exclude)
    purity, ox, oy = best_phase(q, mask, b)
    ys, xs = np.where(mask)
    x0 = ox + ((xs.min() - ox) // b) * b
    y0 = oy + ((ys.min() - oy) // b) * b
    W = (xs.max() - x0) // b + 1
    H = (ys.max() - y0) // b + 1
    out = np.zeros((H, W, 4), dtype=np.uint8)
    for j in range(H):
        for i in range(W):
            sl = (slice(y0 + j * b, y0 + (j + 1) * b), slice(x0 + i * b, x0 + (i + 1) * b))
            mk = mask[sl]
            if mk.mean() < 0.5:
                continue
            c = Counter(q[sl][mk].tolist()).most_common(1)[0][0]
            out[j, i, :3] = P[c]
            out[j, i, 3] = 255
    # viền: pixel đặc giáp trong suốt (4 hướng) -> outline
    solid = out[:, :, 3] > 0
    pad = np.pad(solid, 1)
    edge = solid & ~(pad[:-2, 1:-1] & pad[2:, 1:-1] & pad[1:-1, :-2] & pad[1:-1, 2:])
    out[edge, :3] = P[OUTLINE]
    Path(dst).parent.mkdir(parents=True, exist_ok=True)
    Image.fromarray(out).save(dst)
    return {"block": b, "phase": (int(ox), int(oy)), "purity": round(float(purity), 3), "size": (int(W), int(H))}


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("src")
    ap.add_argument("dst")
    ap.add_argument("--block", type=int)
    ap.add_argument("--bg", default="magenta", choices=list(BG))
    ap.add_argument("--keep-parts", action="store_true", help="giữ cả các mảnh rời (ghế, bàn)")
    ap.add_argument("--exclude", default="", help="tên màu palette không được dùng, cách nhau dấu phẩy. "
                    "Xe NPC: --exclude teal-dark,teal,teal-light (teal chỉ dành cho shipper người chơi)")
    args = ap.parse_args()
    ex = [n for n in args.exclude.split(",") if n]
    print(process(args.src, args.dst, args.block, args.bg, args.keep_parts, ex))

"""Cắt 10 con mèo Gemini vẽ (art/raw/gemini-cats-v19/catsheet-<mã>.png, lưới 6 x 6, nền hồng) thành ảnh trong game.

Chạy:  python -X utf8 art/src/make_gemini_cats_v19.py [--final]   (không có --final: chỉ ra ảnh xem trước ở art/work/v19)
- props/catw-<mã>.png: dải 42 khung (đi ngang nhìn trái, đi xuống, đi lên, ngồi, liếm lông, ngủ, cúi ăn; mỗi hàng 6 khung)
- catsheet-an.png: 10 con cúi ăn, mỗi con 3 khung; bowl.png: tô trống, tô đầy -> props/room2-to-meo[-day].png
- props/room2-meo-<mã>.png: 1 khung ngồi
Chỉ tách nền, thu nhỏ, gom màu; không vẽ thêm gì.
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
RAW, OUT, FIN = ROOT / "art/raw/gemini-cats-v19", ROOT / "art/work/v19", ROOT / "art/final/props"
IDS = ["muop", "ba-tam", "mun", "tro", "dai-ca", "bong", "ca-kho", "muoi", "sushi", "boss"]
W, H = 26, 26            # ô một khung
S = 152 / 23             # mèo đi ngang rộng 23 điểm
COLORS = 20
EATPOS = {"muop": (0, 0), "ba-tam": (0, 3), "mun": (1, 0), "tro": (1, 3), "dai-ca": (3, 0), "bong": (3, 3), "ca-kho": (4, 0), "muoi": (4, 3), "sushi": (5, 0), "boss": (5, 3)}
CELL = 1024 / 6


def rows_of(m):
    on = np.append(m.sum(1) > 3, False)
    r, s = [], None
    for i, x in enumerate(on):
        if x and s is None:
            s = i
        if not x and s is not None:
            if i - s > 40:
                r.append((s, i))
            s = None
    return r


def load(name):
    a = np.asarray(Image.open(RAW / name).convert("RGB")).astype(float)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    m = ~((r > 130) & (b > 130) & (np.minimum(r, b) - g > 60))
    return a, m


def cut(cid):
    a, m = load(f"catsheet-{cid}.png")
    rows = rows_of(m)
    assert len(rows) == 6, (cid, rows)
    out = np.zeros((42, H, W, 4))
    for ri, (y0, y1) in enumerate(rows):
        # canh giữa theo cả hàng, để các khung không giật qua lại
        cs = []
        for k in range(6):
            xs = np.where(m[y0:y1, int(k * CELL):int((k + 1) * CELL)].sum(0) > 1)[0]
            cs.append((xs[0] + xs[-1]) / 2)
        off = float(np.median(cs))
        for k in range(6):
            src = 4 if ri == 5 and k == 5 else k   # khung cuối hàng ngủ dính dấu sao
            cx = src * CELL + off
            out[ri * 6 + k] = shrink(a, m, cx, y0, y1, src * CELL - 8, (src + 1) * CELL + 8)
    # cúi ăn: 3 khung, lặp 2 lần cho đủ 6
    er, ec = EATPOS[cid]
    a, m = load("catsheet-an.png")
    y0, y1 = rows_of(m)[er]
    cs = []
    for k in range(3):
        xs = np.where(m[y0:y1, int((ec + k) * CELL):int((ec + k + 1) * CELL)].sum(0) > 1)[0]
        cs.append((xs[0] + xs[-1]) / 2)
    for k in range(6):
        j = ec + (0, 0, 1, 0, 0, 2 if cid != "boss" else 0)[k]
        out[36 + k] = shrink(a, m, j * CELL + float(np.median(cs)), y0, y1, j * CELL - 8, (j + 1) * CELL + 8)
    strip = out.transpose(1, 0, 2, 3).reshape(H, W * 42, 4)
    return colors(strip)


def shrink(a, m, cx, y0, y1, xmin, xmax, S=S, W=W, H=H):
            o = np.zeros((H, W, 4))
            for y in range(H):
                yb = y1 - (H - y) * S
                for x in range(W):
                    xl = cx + (x - W / 2) * S
                    ya, xa = int(round(yb)), int(round(xl))
                    ye, xe = int(round(yb + S)), int(round(xl + S))
                    if ye <= y0 or xa < xmin or xe > xmax or xa < 0:
                        continue
                    ya = max(ya, y0 - 2)
                    mm = m[ya:ye, xa:xe]
                    if mm.size == 0 or mm.mean() < .5:
                        continue
                    px = a[ya:ye, xa:xe][mm]
                    lum = px.mean(1)
                    dark = lum < 75
                    c = px[dark].mean(0) if .42 < dark.mean() < 1 else np.median(px, 0)
                    o[y, x] = [*c, 255]
            return o


def colors(strip):
    al = strip[..., 3] > 0
    im = Image.fromarray(strip[al][None, :, :3].astype(np.uint8), "RGB").quantize(COLORS, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert("RGB")
    res = np.zeros(strip.shape, np.uint8)
    res[al] = np.concatenate([np.asarray(im)[0], np.full((al.sum(), 1), 255, np.uint8)], 1)
    return Image.fromarray(res, "RGBA")


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    dst = FIN if "--final" in sys.argv else OUT
    sheet = Image.new("RGBA", (W * 42, H * 10), (150, 146, 140, 255))
    for i, cid in enumerate(IDS):
        s = cut(cid)
        s.save(dst / f"catw-{cid}.png")
        sit = s.crop((W * 18, 0, W * 19, H))
        sit.crop(sit.getbbox()).save(dst / f"room2-meo-{cid}.png")
        sheet.alpha_composite(s, (0, i * H))
    if (RAW / "bowl.png").exists():
        a, m = load("bowl.png")
        half = a.shape[1] // 2
        for n, x0 in (("to-meo", 0), ("to-meo-day", half)):
            mm = m.copy(); mm[:, :x0] = False; mm[:, x0 + half:] = False; mm[-160:, -160:] = False
            xs, ys = np.where(mm.sum(0) > 3)[0], np.where(mm.sum(1) > 3)[0]
            bs = (xs[-1] - xs[0] + 1) / 13   # tô rộng 13 điểm
            im = colors(shrink(a, mm, (xs[0] + xs[-1] + 1) / 2, ys[0], ys[-1] + 1, 0, a.shape[1], bs, 14, 14))
            im.crop(im.getbbox()).save(dst / f"room2-{n}.png")
    v = Image.new("RGBA", (W * 12, H * 16), (150, 146, 140, 255))
    for i in range(4):   # 4 con, mỗi con 3 hàng x 12 khung
        for h in range(4):
            v.alpha_composite(sheet.crop((h * 12 * W, [0, 4, 5, 8][i] * H, (h + 1) * 12 * W, ([0, 4, 5, 8][i] + 1) * H)), (0, (i * 4 + h) * H))
    v.resize((v.width * 4, v.height * 4), 0).convert("RGB").save(OUT / "preview.png")
    s = sheet.crop((0, 0, W * 24, H * 10))
    s.resize((s.width * 2, s.height * 2), 0).convert("RGB").save(OUT / "all.png")


main()

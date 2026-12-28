"""Cắt ảnh Gemini đợt 5 (2026-12-12): shipper đi xuống / đi ngang, leo thang đổi chân, quầy pizza nhìn từ trên.

Chạy:  python art/src/make_gemini_batch5.py [--final]   (xem trước ở art/work/batch5/)
- raw/people/shipper-walk-dirs_v1.png (4 x 2) -> anim/shipper-walk-{down,side}/f0-3 (hướng lên: anim/shipper-walk-cycle có sẵn)
- raw/people/stair-climber_v2.png (2 x 2)     -> anim/stair-steps/f0-3 (0 chân gần ở trên, 2 chân xa ở trên, 1 và 3 lướt qua nhau)
- raw/props/pizza-stall_v1.png (2 x 2)        -> props/mini/{pizza-many,pizza-few,pizza-tarp,sign-board,pizza-stack}.png
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).parent))
import make_gemini_batch3 as b3  # noqa: E402
from process_ai_sprite import ROOT, subject_mask  # noqa: E402

RAW, OUT, F = ROOT / "art/raw", ROOT / "art/work/batch5", ROOT / "art/final"
b3.OUT = OUT


def cells(im, nx, ny):
    w, h = im.width / nx, im.height / ny
    return [im.crop((round(i * w), round(j * h), round((i + 1) * w), round((j + 1) * h))) for j in range(ny) for i in range(nx)]


def frames(cs, s, name):
    """Cắt từng ô cùng tỉ lệ s (px đích / px nguồn), giữ vị trí tương đối trong ô để các khung không bị giật."""
    parts = []
    for i, c in enumerate(cs):
        m = subject_mask(np.asarray(c).astype(float), np.array(b3.MAG), False)
        ys, xs = np.where(m)
        p = b3.fit(c, (0, 0) + c.size, 0, f"{name}{i}", keep=False, scale=s * b3.K)
        parts.append((round(xs.min() * s), round(ys.min() * s), p))
    x0, y0 = min(p[0] for p in parts), min(p[1] for p in parts)
    W, H = max(x + p.width for x, _, p in parts) - x0, max(y + p.height for _, y, p in parts) - y0
    out = []
    for x, y, p in parts:
        f = Image.new("RGBA", (W, H))
        f.alpha_composite(p, (x - x0, y - y0))
        out.append(f)
    return out


def main(final):
    OUT.mkdir(parents=True, exist_ok=True)
    done = {}
    cs = cells(Image.open(RAW / "people/shipper-walk-dirs_v1.png").convert("RGB"), 4, 2)
    down, side = frames(cs[:4], 23 / 325, "down"), frames(cs[4:7], 23 / 315, "side")
    for f in side[1:]:  # cùng một cái mũ cho mọi khung, khỏi nhấp nháy viền
        f.paste(side[0].crop((0, 0, f.width, 10)), (0, 0))
    side.append(side[1])  # khung 4 giống khung 2 (khung 4 của Gemini dính dấu sao)
    climb = frames(cells(Image.open(RAW / "people/stair-climber_v2.png").convert("RGB"), 2, 2), 52 / 465, "climb")
    for n, fs in (("shipper-walk-down", down), ("shipper-walk-side", side), ("stair-steps", climb)):
        for i, f in enumerate(fs):
            done[f"anim/{n}/f{i}"] = f
    cs = cells(Image.open(RAW / "props/pizza-stall_v1.png").convert("RGB"), 2, 2)
    for c, n, s in zip(cs, ("pizza-many", "pizza-few", "pizza-tarp", "sign-board"), (46 / 412,) * 3 + (35 / 245,)):
        done[f"props/mini/{n}"] = b3.fit(c, (0, 0) + c.size, 0, n, keep=False, scale=s * b3.K)
    # cọc hộp để dưới đất (minigame năn nỉ): cọc bên trái của bàn nhiều hộp, chân cọc có nền bàn xám nên tô lại nền
    st = np.asarray(cs[0].crop((68, 130, 194, 348))).astype(int).copy()
    r, g, b = st[..., 0], st[..., 1], st[..., 2]
    st[(abs(r - g) < 40) & (b > r - 12) & (r > 45)] = b3.MAG
    st = Image.fromarray(st.astype(np.uint8))
    done["props/mini/pizza-stack"] = b3.fit(st, (0, 0) + st.size, 0, "pizza-stack", keep=False, scale=24 / 125 * b3.K)
    ref = [Image.open(F / f"anim/shipper-walk-cycle/f{i}.png").convert("RGBA") for i in range(4)]
    rows = [ref + down + side, climb, [done[f"props/mini/{n}"] for n in ("pizza-many", "pizza-few", "pizza-tarp", "sign-board", "pizza-stack")]]
    sh = Image.new("RGBA", (max(sum(i.width + 4 for i in r) for r in rows) + 4, sum(max(i.height for i in r) + 4 for r in rows) + 4), (150, 152, 160, 255))
    y = 4
    for r in rows:
        x, h = 4, max(i.height for i in r)
        for i in r:
            sh.alpha_composite(i, (x, y + h - i.height)); x += i.width + 4
        y += h + 4
    sh.resize((sh.width * 5, sh.height * 5), Image.NEAREST).save(OUT / "preview_x5.png")
    print({k: v.size for k, v in done.items()})
    if final:
        for k, v in done.items():
            (F / k).parent.mkdir(parents=True, exist_ok=True)
            v.save(F / f"{k}.png")


if __name__ == "__main__":
    main("--final" in sys.argv)

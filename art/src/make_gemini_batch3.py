"""Cắt ảnh Gemini đợt 3 (2026-12-12): đồ vật minigame, chân dung quay lưng, người đi ngang.

Chạy:  python art/src/make_gemini_batch3.py          -> art/work/batch3/ (xem trước)
       python art/src/make_gemini_batch3.py --final  -> chép sang art/final/
- raw/props/minigame-props_v1.png      -> props/mini/<tên>.png (cao theo PROPS; ghế và bàn cắt bỏ chân để ra hình nhìn từ trên)
- raw/people/portraits-back_v1.png     -> people/portraits/portrait-{co-gai,khach-nam}-back.png (80 x 80)
- raw/people/ped-{man,nonla}-walk-side.png -> chỉ xem trước: thu về 20 px thì gầy và rối mặt hơn bản code, không dùng
- raw/people/icons/upgrade-icons_v1.png -> không dùng: chỉ ~17 px, kém rõ hơn bộ 32 px vẽ bằng code
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).parent))
from make_gemini_batch2 import MAG, canvas, grid  # noqa: E402
from process_ai_sprite import PAL, ROOT, process, subject_mask  # noqa: E402

RAW, OUT, F = ROOT / "art/raw", ROOT / "art/work/batch3", ROOT / "art/final"
EXCL = [n for n, h in PAL.items() if int(h[1:3], 16) > int(h[3:5], 16) + 15 and int(h[5:7], 16) > int(h[3:5], 16) + 15 and max(int(h[1:3], 16), int(h[5:7], 16)) > 70]  # tím/hồng: nền lem vào nét mảnh
K = 8  # phóng mỗi vật để 1 px đích = 8 px nguồn, rồi process lấy màu chiếm đa số
# tên: (ô cắt trên ảnh 1024, chiều cao đích)
PROPS = {
    "tray": ((30, 30, 320, 310), 35), "stool-top": ((400, 60, 625, 238), 18), "table-top": ((715, 60, 990, 228), 20),
    "bag": ((40, 380, 300, 650), 36), "bicycle": ((335, 395, 690, 650), 42), "plant": ((730, 365, 975, 660), 46),
    "sandals": ((15, 775, 325, 955), 18), "box": ((380, 745, 645, 975), 32), "coffee": ((780, 715, 925, 990), 24),
}


def fit(im, box, h, name, keep=True, scale=None):
    a = np.asarray(im.crop(box).convert("RGB")).copy()
    m = subject_mask(a.astype(float), np.array(MAG), keep)
    ys, xs = np.where(m)
    a[~m] = MAG
    c = Image.fromarray(a).crop((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1))
    s = scale or h * K / c.height
    c = c.resize((max(1, round(c.width * s / K)) * K, max(1, round(c.height * s / K)) * K), Image.NEAREST)
    big = Image.new("RGB", (c.width + 4 * K, c.height + 4 * K), MAG)
    big.paste(c, (2 * K, 2 * K))
    OUT.mkdir(parents=True, exist_ok=True)
    t = OUT / f"_{name}.png"
    big.save(t)
    process(t, OUT / f"{name}.png", block=K, keep_parts=keep, exclude=EXCL)
    t.unlink()
    return Image.open(OUT / f"{name}.png").convert("RGBA")


def main(final):
    im = Image.open(RAW / "props/minigame-props_v1.png")
    props = {n: fit(im, b, h, n) for n, (b, h) in PROPS.items()}
    im = Image.open(RAW / "people/portraits-back_v1.png")
    W, H = im.size
    back = {}
    for n, b in (("co-gai", (0, 0, W // 2, H)), ("khach-nam", (W // 2, 0, W, H))):
        p = fit(im, b, 0, f"back-{n}", keep=False, scale=76 * K / 576)
        c = Image.new("RGBA", (80, 80))
        c.alpha_composite(p, ((80 - p.width) // 2, 80 - p.height))
        back[n] = c
    peds = {}
    for k in ("man", "nonla"):
        im = Image.open(RAW / f"people/ped-{k}-walk-side.png")
        peds[k] = canvas([fit(im, b, 20, f"{k}{i}", keep=False) for i, b in enumerate(grid(im, 2, 2))], "bottom")
    rows = [list(props.values()), list(back.values()) + [Image.open(F / f"people/portraits/portrait-{n}-back.png").convert("RGBA") for n in back]]
    for k in peds:
        rows.append(peds[k] + [Image.open(F / f"anim/ped-{k}-walk-side/f{i}.png").convert("RGBA") for i in range(4)])
    W = max(sum(i.width + 4 for i in r) for r in rows) + 4
    sh = Image.new("RGBA", (W, sum(max(i.height for i in r) + 4 for r in rows) + 4), (150, 152, 160, 255))
    y = 4
    for r in rows:
        x = 4
        for i in r:
            sh.alpha_composite(i, (x, y)); x += i.width + 4
        y += max(i.height for i in r) + 4
    sh.resize((sh.width * 4, sh.height * 4), Image.NEAREST).save(OUT / "preview_x4.png")
    print({n: p.size for n, p in props.items()}, {k: v[0].size for k, v in peds.items()})
    if final:
        (F / "props/mini").mkdir(parents=True, exist_ok=True)
        for n, p in props.items():
            p.save(F / f"props/mini/{n}.png")
        for n, p in back.items():
            p.save(F / f"people/portraits/portrait-{n}-back.png")


if __name__ == "__main__":
    main("--final" in sys.argv)

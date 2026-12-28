"""Cắt ảnh Gemini đợt 8 (2026-12-13): chốt CSGT kiểu dù vàng và công trường đào đường (RoadShows.cs).

Chạy:  python -X utf8 art/src/make_gemini_batch8.py [--final]   (xem trước ở art/work/batch8/)
- raw/props/police-checkpoint_v1.png (3 x 2) -> props/police-{umbrella,chair,bike}, people/cop-{desk,baton,stop}
- raw/props/roadwork_v1.png (2 x 2)          -> props/{trench,excavator}, people/worker-{stop,go}
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).parent))
import make_gemini_batch3 as b3  # noqa: E402
import make_gemini_batch5 as b5  # noqa: E402
import make_gemini_batch6 as b6  # noqa: E402
from process_ai_sprite import ROOT  # noqa: E402

RAW, OUT, F = ROOT / "art/raw", ROOT / "art/work/batch8", ROOT / "art/final"


def height(c):
    ys = np.where(b3.subject_mask(np.asarray(c).astype(float), np.array(b3.MAG), False))[0]
    return np.ptp(ys) + 1


def center(im, ax):
    """Đệm ngang để cột ax (chân người) nằm giữa ảnh: lật gương hay đổi tư thế không bị xê dịch."""
    half = max(ax, im.width - ax)
    out = Image.new("RGBA", (half * 2, im.height))
    out.alpha_composite(im, (half - ax, 0))
    return out


def feet(im):
    xs = np.where(np.asarray(im)[-4:, :, 3] > 0)[1]
    return round((xs.min() + xs.max() + 1) / 2)


def tan_trousers(im):
    """Gemini vẽ quần xanh lá: đổi sang màu áo (quần CSGT cùng màu áo)."""
    a = np.asarray(im).astype(int).copy()
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    m = (g > r + 12) & (g > b + 12)
    lit = np.clip((g - 60) / 50, 0, 1)[..., None]  # nếp tối -> nâu vàng đậm, chỗ sáng -> màu áo
    a[m] = (np.array((196, 150, 84)) * (1 - lit) + np.array((246, 223, 146)) * lit)[m]
    return Image.fromarray(a.astype(np.uint8))


def baton(im):
    """Gậy thu nhỏ còn toàn nét tối, chìm vào mặt đường: kẻ lại sọc trắng đen."""
    a = np.asarray(im).copy()
    c = a.shape[1] // 2
    cols = [x for x in range(c + 9, a.shape[1]) if a[:, x, 3].any()]
    for x in cols:
        ys = np.where(a[:, x, 3] > 0)[0]
        if a[ys, x, :3].max() < 110:
            a[ys[0], x, :3] = (0xf7, 0xf4, 0xee) if (x - cols[0]) // 2 % 2 == 0 else (0x1f, 0x1a, 0x24)
    return Image.fromarray(a)


def blend_road(im):
    """Hố đào: bỏ viền khung, đổi nhựa đường quanh hố về đúng màu mặt đường trong game."""
    a = np.asarray(im.crop((2, 2, im.width - 2, im.height - 2))).copy()
    a[(a[..., :3] == (0x5e, 0x5c, 0x66)).all(-1)] = (0x45, 0x43, 0x4d, 255)
    return Image.fromarray(a)


def main(final):
    b3.OUT = b5.b3.OUT = OUT
    OUT.mkdir(parents=True, exist_ok=True)
    done = {}
    cs = b5.cells(b6.load("props/police-checkpoint_v1.png"), 3, 2)
    cs[4], cs[5] = tan_trousers(cs[4]), tan_trousers(cs[5])
    for i, n, h in ((0, "props/police-umbrella", 44), (1, "people/cop-desk", 27), (2, "props/police-chair", 15), (3, "props/police-bike", 24)):
        done[n] = b3.fit(cs[i], (0, 0) + cs[i].size, h, n.split("/")[1], keep=False)
    s = 23 / height(cs[5])  # hai tư thế đứng cùng tỉ lệ
    for i, n in ((4, "cop-baton"), (5, "cop-stop")):
        p = b3.fit(cs[i], (0, 0) + cs[i].size, 0, n, keep=False, scale=s * b3.K)
        done[f"people/{n}"] = center(p, feet(p))
    cs = b5.cells(b6.load("props/roadwork_v1.png"), 2, 2)
    for i, n, h in ((0, "trench", 40), (1, "excavator", 42)):
        done[f"props/{n}"] = b3.fit(cs[i], (0, 0) + cs[i].size, h, n, keep=False)
    s = 23 / height(cs[3])
    for i, n in ((2, "worker-stop"), (3, "worker-go")):
        p = b3.fit(cs[i], (0, 0) + cs[i].size, 0, n, keep=False, scale=s * b3.K)
        done[f"people/{n}"] = center(p, feet(p))

    done["people/cop-baton"] = baton(done["people/cop-baton"])
    done["props/trench"] = blend_road(done["props/trench"])
    print({k: v.size for k, v in done.items()})
    pv = Image.new("RGBA", (330, 110), (69, 67, 77, 255))
    x, y = 6, 6
    for im in list(done.values()) + [Image.open(F / p).convert("RGBA") for p in ("people/police-stand.png", "anim/ped-man-walk-down/f1.png", "vehicles/shipper-bike.png")]:
        if x + im.width > 324:
            x, y = 6, y + 50
        pv.alpha_composite(im, (x, y))
        x += im.width + 5
    pv.resize((1320, 440), Image.NEAREST).save(OUT / "preview_x4.png")
    if final:
        for k, v in done.items():
            (F / k).parent.mkdir(parents=True, exist_ok=True)
            v.save(F / f"{k}.png")


if __name__ == "__main__":
    main("--final" in sys.argv)

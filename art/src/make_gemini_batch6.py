"""Cắt ảnh Gemini đợt 6 (2026-12-12): sự cố trên đường (Incidents.cs).

Chạy:  python art/src/make_gemini_batch6.py [--final]   (xem trước ở art/work/batch6/)
- raw/vehicles/road-bikes_v1.png (3 xe)     -> vehicles/{thief-bike,thief-bike-bag,rival-push}.png
- raw/people/beer-uncle_v1.png (4 x 2)      -> anim/ped-uncle-walk-down, anim/ped-uncle-walk (đi lên): f0-3 + sheet
- raw/props/wedding-tent_v1.png             -> props/wedding-tent.png
- raw/people/thieves-fallen_v1.png (3 hình) -> vehicles/thief-bike-fallen, people/thief-{a,b}-fallen
- raw/people/thieves-run_v1.png (4 x 3)     -> anim/thief-{a,b}-run/{side,down,up}{0,1}
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).parent))
import make_gemini_batch3 as b3  # noqa: E402
import make_gemini_batch5 as b5  # noqa: E402
from process_ai_sprite import ROOT  # noqa: E402

RAW, OUT, F = ROOT / "art/raw", ROOT / "art/work/batch6", ROOT / "art/final"


def load(p):
    """Mở ảnh, xoá bóng đổ (hồng đậm) và dấu sao Gemini trên nền hồng."""
    a = np.asarray(Image.open(RAW / p).convert("RGB")).astype(int).copy()
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    a[(abs(r - b) < 40) & (r > 120) & (g < r * .45) & (g < b * .45)] = b3.MAG
    return Image.fromarray(a.astype(np.uint8))


def main(final):
    b3.OUT = b5.b3.OUT = OUT
    OUT.mkdir(parents=True, exist_ok=True)
    done = {}
    im = load("vehicles/road-bikes_v1.png")
    for n, box, s in (("thief-bike", (60, 80, 380, 750), 37 / 622), ("thief-bike-bag", (425, 80, 825, 750), 37 / 622), ("rival-push", (850, 110, 1210, 710), 34 / 560)):
        ex, b3.EXCL = b3.EXCL, [c for c in b3.EXCL if 'purple' not in c]  # áo hãng đối thủ màu tím
        p = b3.fit(im, box, 0, n, keep=False, scale=s * b3.K)
        b3.EXCL = ex
        if n == "thief-bike-bag":  # đệm bên trái cho tâm xe trùng với ảnh không cầm túi
            w = done["vehicles/thief-bike"].width
            q = Image.new("RGBA", (p.width * 2 - w, p.height))
            q.alpha_composite(p, (p.width - w, 0))
            p = q
        done[f"vehicles/{n}"] = p
    cs = b5.cells(load("people/beer-uncle_v1.png"), 4, 2)
    s = 23 / 325
    # Gemini chỉ vẽ 2 tư thế chân khác nhau; nhịp: chân này, chân kia, mỗi tư thế 2 khung
    down, up = b5.frames([cs[3], cs[1]], s, "uncle-down"), b5.frames([cs[4], cs[5]], s, "uncle-up")
    for n, fs in (("ped-uncle-walk-down", down), ("ped-uncle-walk", up)):
        fs = [fs[0], fs[0], fs[1], fs[1]]
        sh = Image.new("RGBA", (fs[0].width * 4, fs[0].height))
        for i, f in enumerate(fs):
            done[f"anim/{n}/f{i}"] = f
            sh.alpha_composite(f, (i * f.width, 0))
        done[f"anim/{n}/sheet"] = sh
    im = load("props/wedding-tent_v1.png")
    done["props/wedding-tent"] = b3.fit(im, (0, 0) + im.size, 0, "wedding-tent", keep=True, scale=210 / 1206 * b3.K)

    im = load("people/thieves-fallen_v1.png")
    w, h = im.size
    boxes = [(round(w * a), 0, round(w * b), h) for a, b in ((0, .36), (.36, .65), (.65, 1))]
    for n, b, t in zip(("vehicles/thief-bike-fallen", "people/thief-a-fallen", "people/thief-b-fallen"), boxes, (36, 22, 0)):
        if t:
            p = b3.fit(im, b, t, n.split("/")[1], keep=False)
            s = t / np.ptp(np.where(b3.subject_mask(np.asarray(im.crop(b)).astype(float), np.array(b3.MAG), False))[0])
        else:  # cùng tỉ lệ với tên lái
            p = b3.fit(im, b, 0, n.split("/")[1], keep=False, scale=s * b3.K)
        done[n] = p
    cs = b5.cells(load("people/thieves-run_v1.png"), 4, 3)
    for j, d in enumerate(("side", "down", "up")):
        for i, n in enumerate(("thief-a", "thief-b")):
            for q in (0, 1):
                c = cs[j * 4 + i * 2 + q]
                ys = np.where(b3.subject_mask(np.asarray(c).astype(float), np.array(b3.MAG), False))[0]
                done[f"anim/{n}-run/{d}{q}"] = b3.fit(c, (0, 0) + c.size, 23 if j else 22, f"{n}-{d}{q}", keep=False)

    # khung lưng thứ hai của tên áo đỏ dính dấu sao Gemini: lật gương khung thứ nhất (cũng là đổi chân)
    done["anim/thief-b-run/up1"] = done["anim/thief-b-run/up0"].transpose(Image.FLIP_LEFT_RIGHT)

    print({k: v.size for k, v in done.items() if "/f" not in k})
    # xem trước trên mặt đường đúng cỡ trong game
    pv = Image.new("RGBA", (330, 150), (69, 67, 77, 255))
    tent = done["props/wedding-tent"]
    pv.alpha_composite(tent, (6, 8))
    man = Image.open(F / "anim/ped-man-walk-down/f1.png").convert("RGBA")
    x = 6
    for i in (man, done["anim/ped-uncle-walk-down/sheet"], done["anim/ped-uncle-walk/sheet"]):
        pv.alpha_composite(i, (x, 70)); x += i.width + 6
    for p in ("vehicles/thief-bike", "vehicles/thief-bike-bag", "vehicles/rival-push"):
        pv.alpha_composite(done[p], (x, 66)); x += done[p].width + 5
    for p in ("vehicles/rival-bike", "vehicles/npc-bike", "vehicles/shipper-bike"):
        i = Image.open(F / f"{p}.png").convert("RGBA"); pv.alpha_composite(i, (x, 66)); x += i.width + 5
    x = 6
    for k in done:
        if "thief-a" in k or "thief-b" in k or "fallen" in k:
            pv.alpha_composite(done[k], (x, 110)); x += done[k].width + 4
    pv.resize((1320, 600), Image.NEAREST).save(OUT / "preview_x4.png")
    if final:
        for k, v in done.items():
            (F / k).parent.mkdir(parents=True, exist_ok=True)
            v.save(F / f"{k}.png")


if __name__ == "__main__":
    main("--final" in sys.argv)

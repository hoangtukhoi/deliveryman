"""Cắt 4 ảnh Gemini đợt 2 (2026-12-12) thành sprite game.

Chạy:  python art/src/make_gemini_batch2.py        Ra: thẳng vào art/final/ (ô trung gian ở art/work/batch2/)
- raw/people/rooster-anim.png            -> anim/rooster/f0..f7 (0-3 chạy, 4-5 vỗ cánh, 6 cúi mổ, 7 đứng)
- raw/people/stair-climber_v1.png        -> anim/stair-climber/f0..f3 (0-1 leo, 2 thở dốc, 3 ăn mừng), neo giữa đáy
- raw/people/portrait-ba-tu-phone_v1.png -> people/portraits/ba-tu-phone-*.png; tấm cry Gemini vẽ màn hình quay ra
  ngoài (cầm ngược) nên sơn màn hình thành lưng máy + camera như 3 tấm kia.
- raw/vehicles/shipper-bike-raincoat_v1.png -> vehicles/shipper-bike-raincoat.png + anim/shipper-bike-raincoat-*
  (thay bản vẽ tay của make_raincoat.py; ĐỪNG chạy thẳng make_raincoat.py nữa, nó vẽ lại bản cũ vào art/work)
"""
import json
import shutil
import sys
from pathlib import Path

import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).parent))
from process_ai_sprite import ROOT, process  # noqa: E402

RAW, OUT = ROOT / "art/raw", ROOT / "art/work/batch2"
MAG = (255, 0, 255)


def cell(src, box, name, block):
    """Cắt 1 ô, xoá logo (chỉ giữ mảng lớn nhất do process lo), thu về lưới block."""
    OUT.mkdir(parents=True, exist_ok=True)
    tmp = OUT / f"_{name}.png"
    src.crop(box).save(tmp)
    dst = OUT / f"{name}.png"
    r = process(tmp, dst, block=block)
    tmp.unlink()
    print(name, r)
    return Image.open(dst).convert("RGBA")


def grid(im, c, r):
    W, H = im.size
    return [(W * i // c, H * j // r, W * (i + 1) // c, H * (j + 1) // r) for j in range(r) for i in range(c)]


def canvas(ims, anchor):
    w, h = max(i.width for i in ims), max(i.height for i in ims)
    out = []
    for i in ims:
        c = Image.new("RGBA", (w, h))
        c.alpha_composite(i, ((w - i.width) // 2, h - i.height if anchor == "bottom" else (h - i.height) // 2))
        out.append(c)
    return out


def phone_back(im):
    """Tấm cry: màn hình sáng -> lưng máy tối, thêm camera ở góc trên trái."""
    a = np.asarray(im).copy()
    x0, x1, y0, y1 = 1875, 2045, 1318, 1462
    r = a[y0:y1, x0:x1].astype(int)
    scr = (r[..., 2] > 120) & (r[..., 2] >= r[..., 0]) & (r[..., 1] > r[..., 0] - 10) & ~((r[..., 0] > 230) & (r[..., 1] < 60))
    a[y0:y1, x0:x1][scr] = (52, 56, 72)
    a[1342:1366, 1934:1958] = (28, 26, 38)
    a[1342:1350, 1942:1950] = (112, 116, 132)
    return Image.fromarray(a)


def save_sheet(ims, d, meta):
    d.mkdir(parents=True, exist_ok=True)
    w, h = ims[0].size
    sh = Image.new("RGBA", (w * len(ims), h))
    for i, f in enumerate(ims):
        f.save(d / f"f{i}.png")
        sh.alpha_composite(f, (i * w, 0))
    sh.save(d / "sheet.png")
    meta = {"frames": len(ims), "frame_size": [w, h], "_doc": "Nguồn Gemini 2026-12-12, src/make_gemini_batch2.py", **meta}
    (d / "sheet.json").write_text(json.dumps(meta, ensure_ascii=False, indent=2), encoding="utf-8")


def peck(im):
    """Gemini vẽ frame mổ như đang đứng: rút bớt 5 hàng cổ để đầu chúi xuống phía trước."""
    o = Image.new("RGBA", im.size)
    o.alpha_composite(im.crop((0, 11, im.width, im.height)), (0, 11))
    o.alpha_composite(im.crop((0, 0, im.width, 6)), (0, 5))
    return o


def fix_coat_anims(coat, F):
    """Script phanh/ngã viết cho xe không áo mưa: nó hở yên đen giữa lưng. Vá lại bằng màu áo, thêm đèn phanh,
    và dùng xe trống thường cho 2 frame cuối của cảnh ngã (người văng ra thì áo mưa đi theo người)."""
    d = F / "anim/shipper-bike-raincoat-brake"
    fr = [Image.open(d / f"f{i}.png").convert("RGBA") for i in range(4)]
    for k, f in enumerate(fr):
        for y in range(17, 25):
            xs = [x for x in range(f.width) if f.getpixel((x, y))[3]]
            ox = (f.width - coat.width) // 2
            for x in range(min(xs) + 1, max(xs)):
                r, g, b, _ = f.getpixel((x, y))
                q = coat.getpixel((min(max(x - ox, 0), coat.width - 1), y))
                if max(r, g, b) < 90 and q[3] and max(q[:3]) >= 90:
                    f.putpixel((x, y), q)
        if k:
            cols = [x for x in range(f.width) if f.getpixel((x, 31))[3]]
            m = (min(cols) + max(cols) + 1) // 2
            for x in (m - 2, m - 1, m, m + 1):
                f.putpixel((x, 31), (236, 106, 80, 255))
    rewrite(fr, d)
    c, n = F / "anim/shipper-bike-raincoat-crash", F / "anim/shipper-bike-crash"
    fr = [Image.open((c if i < 2 else n) / f"f{i}.png").convert("RGBA") for i in range(4)]
    assert len({i.size for i in fr}) == 1
    rewrite(fr, c)
    shutil.copy2(n / "bike-empty.png", c / "bike-empty.png")


def rewrite(fr, d):
    sh = Image.new("RGBA", (fr[0].width * len(fr), fr[0].height))
    for i, f in enumerate(fr):
        f.save(d / f"f{i}.png")
        sh.alpha_composite(f, (i * f.width, 0))
    sh.save(d / "sheet.png")
    g = []
    for f in fr:
        b = Image.new("RGBA", f.size, (90, 94, 104, 255)); b.alpha_composite(f)
        g.append(b.resize((f.width * 8, f.height * 8), Image.NEAREST).convert("P"))
    g[0].save(d / "preview.gif", save_all=True, append_images=g[1:], duration=120, loop=0)


def main():
    F = ROOT / "art/final"
    im = Image.open(RAW / "people/rooster-anim.png").convert("RGB")
    r = [cell(im, bx, f"rooster{i}", 18) for i, bx in enumerate(grid(im, 4, 2))]
    r[6] = peck(r[6])
    save_sheet(canvas(r, "bottom"), F / "anim/rooster", {"clips": {"run": [0, 1, 2, 3], "flap": [4, 5], "peck": [6], "stand": [7]}})

    im = Image.open(RAW / "people/stair-climber_v1.png").convert("RGB")
    c = [cell(im, bx, f"climb{i}", 16) for i, bx in enumerate(grid(im, 2, 2))]
    save_sheet(canvas(c, "bottom"), F / "anim/stair-climber", {"clips": {"climb": [0, 1], "rest": [2], "win": [3]}})

    im = phone_back(Image.open(RAW / "people/portrait-ba-tu-phone_v1.png").convert("RGB"))
    names = ("focus", "confused", "grumble", "cry")
    b = canvas([cell(im, bx, f"batu-{n}", 8) for n, bx in zip(names, grid(im, 2, 2))], "bottom")
    for n, i in zip(names, b):
        i.save(F / f"people/portraits/ba-tu-phone-{n}.png")

    # xe áo mưa: cắt sát rồi đặt vào khung 20 x 36 trùng xe đã duyệt, chạy lại 4 animation
    im = Image.open(RAW / "vehicles/shipper-bike-raincoat_v1.png").convert("RGB").crop((760, 570, 1290, 1480))
    coat = Image.new("RGBA", (20, 36))
    coat.alpha_composite(cell(im, (0, 0, *im.size), "coat", 24), (1, 0))
    import make_raincoat as mr
    mr.OUT.parent.mkdir(parents=True, exist_ok=True)
    coat.save(mr.OUT)
    coat.save(F / "vehicles/shipper-bike-raincoat.png")
    mr.anims()
    for n in ("lean", "brake", "idle", "crash"):
        shutil.copytree(ROOT / f"art/work/anim/shipper-bike-raincoat-{n}", F / f"anim/shipper-bike-raincoat-{n}", dirs_exist_ok=True)
    fix_coat_anims(coat, F)


if __name__ == "__main__":
    main()

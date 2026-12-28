"""Cắt ảnh Gemini đợt 7 (2026-12-13): sự cố trên đường đợt 2 (RoadShows.cs).

Chạy:  python -X utf8 art/src/make_gemini_batch7.py [--final]   (xem trước ở art/work/batch7/)
- raw/people/cattle-walk_v1.png (4 x 2) -> anim/buffalo-walk/f0-3, anim/cow-walk/f0-3 (nhìn sang phải)
- raw/props/road-props_v1.png (3 x 2)   -> props/{melon-cart,melon,melon-smashed,barrier,cone,ringlight}
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw

sys.path.insert(0, str(Path(__file__).parent))
import make_gemini_batch3 as b3  # noqa: E402
import make_gemini_batch5 as b5  # noqa: E402
import make_gemini_batch6 as b6  # noqa: E402
from process_ai_sprite import ROOT  # noqa: E402

RAW, OUT, F = ROOT / "art/raw", ROOT / "art/work/batch7", ROOT / "art/final"
# tên: chiều cao đích (px)
PROPS = (("melon-cart", 34), ("melon", 10), ("melon-smashed", 11), ("barrier", 26), ("cone", 12), ("ringlight", 25))


def lighter(im):
    """Thân trâu trùng màu nhựa đường: đẩy các tông xám lên một bậc (viền giữ nguyên)."""
    up = {(0x2e, 0x2c, 0x35): (0x45, 0x43, 0x4d), (0x45, 0x43, 0x4d): (0x5e, 0x5c, 0x66), (0x5e, 0x5c, 0x66): (0x7d, 0x7b, 0x84), (0x7d, 0x7b, 0x84): (0xa3, 0xa1, 0xa8)}
    im = im.copy()
    im.putdata([up.get(q[:3], q[:3]) + (q[3],) for q in im.getdata()])
    return im


def ring(im):
    """Vòng đèn thu nhỏ bị viền tối nuốt mất: vẽ lại vòng trắng dày 2 px, giữ điện thoại và chân máy."""
    out = Image.new("RGBA", (14, im.height + 1))
    out.alpha_composite(im, ((14 - im.width) // 2, 1))
    d = ImageDraw.Draw(out)
    d.ellipse((0, 0, 13, 13), fill=(0x1f, 0x1a, 0x24, 255))
    d.ellipse((1, 1, 12, 12), fill=(0xf7, 0xf4, 0xee, 255))
    d.ellipse((3, 3, 10, 10), fill=(0x1f, 0x1a, 0x24, 255))
    d.rectangle((5, 4, 8, 9), fill=(0x54, 0x60, 0x6b, 255))
    return out


def main(final):
    b3.OUT = b5.b3.OUT = OUT
    OUT.mkdir(parents=True, exist_ok=True)
    done = {}
    cs = b5.cells(b6.load("people/cattle-walk_v1.png"), 4, 2)
    s = 28 / 232
    for n, row in (("buffalo", 0), ("cow", 4)):
        # khung 1 và 2 gần như giống nhau; khung cuối của bò dính dấu sao Gemini nên mượn lại khung 1
        pick = [0, 1, 2, 3] if n == "buffalo" else [0, 1, 2, 1]
        for i, f in enumerate(b5.frames([cs[row + k] for k in pick], s, n)):
            done[f"anim/{n}-walk/f{i}"] = lighter(f) if n == "buffalo" else f
    if (RAW / "props/road-props_v1.png").exists():
        cs = b5.cells(b6.load("props/road-props_v1.png"), 3, 2)
        for c, (n, h) in zip(cs, PROPS):
            done[f"props/{n}"] = b3.fit(c, (0, 0) + c.size, h, n, keep=n in ("melon-cart", "melon-smashed"))
        done["props/ringlight"] = ring(done["props/ringlight"])
    else:
        print("THIẾU raw/props/road-props_v1.png")

    print({k: v.size for k, v in done.items()})
    pv = Image.new("RGBA", (330, 110), (69, 67, 77, 255))
    x, y = 6, 6
    refs = [Image.open(F / p).convert("RGBA") for p in ("anim/ped-man-walk-down/f1.png", "vehicles/shipper-bike.png", "vehicles/car.png")]
    for im in list(done.values()) + refs:
        if x + im.width > 324:
            x, y = 6, y + 40
        pv.alpha_composite(im, (x, y))
        x += im.width + 5
    pv.resize((1320, 440), Image.NEAREST).save(OUT / "preview_x4.png")
    if final:
        for k, v in done.items():
            (F / k).parent.mkdir(parents=True, exist_ok=True)
            v.save(F / f"{k}.png")


if __name__ == "__main__":
    main("--final" in sys.argv)

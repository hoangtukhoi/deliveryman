"""Bản 2.1 đợt 2: sỏi ô ăn quan và 5 kỷ vật mới. Tất cả cắt từ LimeZu (đã mua, bắt buộc credit).
Ra:
  props/soi21.png        6 ô 12x12: sỏi xám 1, xám 2, nâu 1, nâu 2 (đá trong vườn đá Nhật; nâu = đổi tông màu của chính viên đó), quan (cục đá vàng), quan nhỏ để trống
  props/room2-kv-*.png   thammeo (thảm tròn), cuccu (đồng hồ cúc cu), tranhbien, hopnhac (hộp nhạc xoay), husoi (hũ gốm)
  anim/toy/kv-cuccu.png, kv-hopnhac.png   dải khung của món động
Chạy: python -X utf8 art/src/make_oquan_v21.py   rồi  python -X utf8 art/work/v21/sync.py
"""
import re
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
P = ROOT / "art/final/props"; TOY = ROOT / "art/final/anim/toy"; TOY.mkdir(parents=True, exist_ok=True)
SG = Path("F:/moderninteriors-win/1_Interiors/16x16/Theme_Sorter_Shadowless_Singles")
AN = Path("F:/moderninteriors-win/3_Animated_objects/16x16/spritesheets")
LINE = (0x3a, 0x3a, 0x50, 255)


def one(theme, n):
    d = [x for x in SG.iterdir() if x.name.startswith(theme)][0]
    p = [p for p in d.glob("*.png") if int(re.findall(r"(\d+)$", p.stem)[0]) == n][0]
    im = Image.open(p).convert("RGBA")
    return im.crop(im.getbbox())


ZEN = one("20_Jap", 115)


def stone(box, cols):
    """nhặt đúng mấy điểm màu của viên đá trong ô vườn đá, rồi viền lại bằng màu viền LimeZu (chỗ chôn dưới cát vốn không có viền)"""
    x0, y0, x1, y1 = box
    pts = {(x, y): ZEN.getpixel((x, y)) for y in range(y0, y1 + 1) for x in range(x0, x1 + 1) if "%02x%02x%02x" % ZEN.getpixel((x, y))[:3] in cols}
    o = Image.new("RGBA", (x1 - x0 + 3, y1 - y0 + 3), (0, 0, 0, 0))
    for (x, y) in pts:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            if (x + dx, y + dy) not in pts: o.putpixel((x + dx - x0 + 1, y + dy - y0 + 1), LINE)
    for (x, y), c in pts.items(): o.putpixel((x - x0 + 1, y - y0 + 1), c)
    return o.crop(o.getbbox())


GOLD = ["5c4a44", "ac7949", "b48f54", "bda766", "c8c27e"]
quan = stone((1, 6, 9, 15), GOLD)
s1 = stone((1, 30, 6, 33), ["b8b5cb", "cac3d5", "a2a6be", "d8d0e0", "8b8bab"])
s2 = stone((7, 21, 12, 25), ["d4dee6", "9da3b7", "8b8bab", "b1bac8"])


def warm(im):
    """cùng viên đá, đổi sang tông nâu vàng của cục đá lớn"""
    o = im.copy(); ramp = [tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) for h in ("8a5f3c", "ac7949", "b48f54", "bda766", "d8d09a")]
    px = sorted({p for p in im.getdata() if p[3] and p != LINE}, key=lambda p: sum(p[:3]))
    for y in range(im.height):
        for x in range(im.width):
            p = im.getpixel((x, y))
            if p[3] and p != LINE: o.putpixel((x, y), ramp[min(4, px.index(p) * 5 // len(px))] + (255,))
    return o


sheet = Image.new("RGBA", (12 * 6, 12), (0, 0, 0, 0))
for i, im in enumerate((s1, s2, warm(s1), warm(s2), quan)):
    print("soi", i, im.size); sheet.paste(im, (i * 12 + (12 - im.width) // 2, 12 - im.height), im)
sheet.save(P / "soi21.png")


def strip(name, n):
    im = Image.open(AN / name).convert("RGBA"); w = im.width // n; fr = [im.crop((i * w, 0, i * w + w, im.height)) for i in range(n)]
    bb = [f.getbbox() for f in fr]; b = (min(x[0] for x in bb), min(x[1] for x in bb), max(x[2] for x in bb), max(x[3] for x in bb)); fr = [f.crop(b) for f in fr]
    o = Image.new("RGBA", (fr[0].width * n, fr[0].height)); [o.paste(f, (i * fr[0].width, 0)) for i, f in enumerate(fr)]
    return fr[0], o


one("4_Bed", 386).save(P / "room2-kv-thammeo.png"); one("9_Fish", 50).save(P / "room2-kv-tranhbien.png"); one("7_Art", 3).save(P / "room2-kv-husoi.png")
for k, f, n in (("cuccu", "animated_cuckoo_clock.png", 10), ("hopnhac", "animated_Christmas_carousel.png", 16)):
    a, s = strip(f, n); a.save(P / f"room2-kv-{k}.png"); s.save(TOY / f"kv-{k}.png"); print(k, a.size, s.size)

L = [Image.open(P / f"room2-kv-{k}.png") for k in ("thammeo", "cuccu", "tranhbien", "hopnhac", "husoi")] + [sheet, Image.open(TOY / "kv-cuccu.png"), Image.open(TOY / "kv-hopnhac.png")]
W = 1300; pg = Image.new("RGB", (W, 420), (150, 140, 128)); x = y = 6; rh = 0
for im in L:
    q = im.resize((im.width * 5, im.height * 5), 0)
    if x + q.width > W: x = 6; y += rh + 8; rh = 0
    pg.paste(q, (x, y), q); x += q.width + 12; rh = max(rh, q.height)
pg.save(ROOT / "art/work/v21/xem/oquan21.png")

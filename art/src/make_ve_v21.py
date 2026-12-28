"""Bản 2.1 "Vẽ tranh": khung tranh, giá vẽ trống, bảng màu, hai bức đang vẽ dở và mấy mẫu nét để tô (Ve.cs). CẮT / GHÉP từ LimeZu và hình có sẵn của game, không vẽ tay.

Ra art/final/props:
  mau21.png      32x1, bảng 32 màu (Ve.cs đọc màu từ đây)
  khung21.png    4 kiểu khung, mỗi ô 40x36, lòng khung 24x16 để trong suốt, góc trên trái của lòng ở (IN_X, IN_Y) của từng ô (in ra màn, chép qua Ve.cs)
  gia-ve21.png   giá vẽ LimeZu kẹp khung vải trống 26x18 (lòng 24x16)
  phac21.png     mẫu nét: mỗi ô 24x16, chỉ có nét đậm, chỗ tô để trong suốt
  ve-goc21.png   24x32: hai bức vẽ dở của Nhật (đồi, cô bán bông), đã đưa về đúng 32 màu; chỗ chưa vẽ trong suốt
Chạy:  python -X utf8 art/src/make_ve_v21.py   rồi  python -X utf8 art/work/v21/sync.py
"""
import re
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
FIN = ROOT / "art/final"
OUT = FIN / "props"
SG = Path("F:/moderninteriors-win/1_Interiors/16x16/Theme_Sorter_Shadowless_Singles")
W, H = 24, 16


def one(theme, n):
    d = [x for x in SG.iterdir() if x.name.startswith(theme)][0]
    p = [q for q in d.glob("*.png") if re.findall(r"(\d+)$", q.stem) == [str(n)]][0]
    im = Image.open(p).convert("RGBA")
    return im.crop(im.getbbox())


HEX = """f7f4ee c3ccd3 a3a1a8 7d7b84 45434d 1f1a24 ffd9b3 e0a070
f2a7a0 ec6a50 c23b3b 7c2430 f6ab48 df7a2c a8562a 6b3a22
f6df92 e8c25a c8dc6a 8dc65c 4c9649 24602f 62d0b7 0f5a58
a3d6e6 5fa8e0 2f62b0 1b2a5c f29ac0 d0558f a985d6 5a3a8a""".split()
PAL = [tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) for h in HEX]


def near(p):
    """màu gần nhất trong bảng (tính theo mắt: xanh lá nặng hơn)"""
    return min(PAL, key=lambda q: 2 * (p[0] - q[0]) ** 2 + 4 * (p[1] - q[1]) ** 2 + 3 * (p[2] - q[2]) ** 2)


def quant(im):
    o = Image.new("RGBA", im.size)
    for y in range(im.height):
        for x in range(im.width):
            p = im.getpixel((x, y))
            if p[3] > 128:
                o.putpixel((x, y), near(p) + (255,))
    return o


def frame(src, x0, y0, x1, y1):
    """khung LimeZu có lòng (x0..x1, y0..y1): giữ bốn góc, bốn cạnh lặp lại cho vừa lòng 24x16"""
    iw, ih = x1 - x0 + 1, y1 - y0 + 1
    o = Image.new("RGBA", (src.width - iw + W, src.height - ih + H))
    for y in range(o.height):
        for x in range(o.width):
            ix, iy = x0 <= x < x0 + W, y0 <= y < y0 + H
            if ix and iy:
                continue
            sx = x if x < x0 else x0 + (x - x0) % iw if ix else x - W + iw
            sy = y if y < y0 else y0 + (y - y0) % ih if iy else y - H + ih
            o.putpixel((x, y), src.getpixel((sx, sy)))
    return o, x0, y0


def ink(im, dark=92):
    """chỉ giữ nét: viền ngoài và mấy nét đậm bên trong"""
    o = Image.new("RGBA", im.size)
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            p = px[x, y]
            if p[3] < 128:
                continue
            edge = any(not (0 <= x + a < im.width and 0 <= y + b < im.height) or px[x + a, y + b][3] < 128 for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            if edge or (p[0] * 3 + p[1] * 6 + p[2]) / 10 < dark:
                o.putpixel((x, y), PAL[4] + (255,))
    return o


def cell(im):
    im = im.crop(im.getbbox())
    if im.width > W or im.height > H:
        x = max(0, (im.width - W) // 2)
        im = im.crop((x, 0, x + min(W, im.width), min(H, im.height)))
    o = Image.new("RGBA", (W, H))
    o.alpha_composite(im, ((W - im.width) // 2, (H - im.height + 1) // 2))
    return o


if __name__ == "__main__":
    m = Image.new("RGBA", (32, 1))
    for i, p in enumerate(PAL):
        m.putpixel((i, 0), p + (255,))
    m.save(OUT / "mau21.png")

    thin = Image.open(OUT / "room2-tranh.png").convert("RGBA")
    fr = [frame(thin, 2, 2, 18, 10), frame(one("22_Mus", 91), 4, 6, 25, 17), frame(one("22_Mus", 92), 4, 6, 25, 17), frame(one("22_Mus", 93), 4, 5, 25, 16)]
    sh = Image.new("RGBA", (40 * len(fr), 36))
    for i, (im, x, y) in enumerate(fr):
        sh.alpha_composite(im, (i * 40, 0))
        print("khung", i, im.size, "long", (x, y))
    sh.save(OUT / "khung21.png")

    e = Image.open(OUT / "room2-ve-gia.png").convert("RGBA")
    top, leg = e.crop((0, 0, 15, 6)), e.crop((0, 18, 15, 28))
    line, side = (0x46, 0x46, 0x5e, 255), (0x3a, 0x3a, 0x50, 255)
    g = Image.new("RGBA", (W + 2, 6 + H + 2 + leg.height))
    g.alpha_composite(top, ((g.width - 15) // 2 + 1, 0))
    for y in range(H + 2):
        for x in range(W + 2):
            if x in (0, W + 1) or y in (0, H + 1):
                g.putpixel((x, 6 + y), line if x == 0 or y == 0 else side)
            else:
                g.putpixel((x, 6 + y), e.getpixel((4 + (x + y) % 2, 7)))
    g.alpha_composite(leg, ((g.width - 15) // 2 + 1, 6 + H + 2))
    g.save(OUT / "gia-ve21.png")
    print("gia ve", g.size, "long (1, 7)")

    ic = Image.open(FIN / "icons/cargo-icons-16.png").convert("RGBA")
    icon = lambda k: ic.crop((k * 16, 0, k * 16 + 16, 16))
    cat = Image.open(OUT / "catw-muop.png").convert("RGBA")
    cw = lambda r, f: cat.crop(((r * 6 + f) * 26, 0, (r * 6 + f) * 26 + 26, 26))
    fish = lambda n: Image.open(FIN / f"fish/{n}.png").convert("RGBA")
    bf = one("22_Mus", 164)
    b2 = Image.new("RGBA", bf.size)
    for y in range(4, bf.height - 7):
        for x in range(4, bf.width - 4):
            p = bf.getpixel((x, y))
            if not (p[0] > 200 and p[1] > 180 and p[2] > 130):
                b2.putpixel((x, y), p)
    src = [(fish("ca-ro"), 40), (fish("chep-rau"), 70), (fish("rua-bien"), 62), (fish("cua-bien"), 66), (cw(3, 0).crop((0, 0, 17, 26)), 80), (cw(5, 0), 80), (icon(4), 60), (icon(6), 45), (icon(3), 60),
           (icon(0), 60), (icon(2), 60), (b2, 74)]
    ph = Image.new("RGBA", (W * len(src), H))
    for i, (im, dk) in enumerate(src):
        ph.alpha_composite(ink(cell(im), dk), (i * W, 0))
    ph.save(OUT / "phac21.png")

    # hai bức vẽ dở của Nhật
    e = Image.open(OUT / "room2-ve-gia.png").convert("RGBA")  # đồi: đúng miếng tranh nhỏ LimeZu vẽ trên giá, chung quanh chừa vải
    hill = Image.new("RGBA", (W, H))
    for y in range(8, 18):
        for x in range(4, 11):
            p = e.getpixel((x, y))
            if p[:3] not in ((0xfd, 0xfc, 0xfd), (0xeb, 0xe4, 0xf2)):
                hill.putpixel((x - 1, y - 5), near(p) + (255,))
    vase = Image.open(OUT / "room2-binh-bong.png").convert("RGBA").crop((0, 0, 14, 12))
    lady = Image.open(FIN / "people/ped-nonla.png").convert("RGBA")
    print("ped-nonla", lady.size)
    lady = lady.crop(lady.getbbox())
    lady = lady.crop((0, 0, min(lady.width, 16), 16))
    sk = ink(lady, 60)
    flow = Image.new("RGBA", (W, H))
    for y in range(sk.height):
        for x in range(sk.width):
            if sk.getpixel((x, y))[3]:
                flow.putpixel((x + 7, y), PAL[2] + (255,))
    flow.alpha_composite(quant(vase), (0, H - vase.height))
    o = Image.new("RGBA", (W, H * 2))
    o.alpha_composite(hill, (0, 0))
    o.alpha_composite(flow, (0, H))
    o.save(OUT / "ve-goc21.png")

    # bảng xem
    Z = 6
    pg = Image.new("RGB", (1500, 760), (150, 140, 128))
    y = 6
    for im in (sh, g, ph.crop((0, 0, W * 6, H)), ph.crop((W * 6, 0, W * 12, H)), o, m.resize((160, 5), Image.NEAREST)):
        t = im.resize((im.width * Z, im.height * Z), Image.NEAREST)
        x = 6
        if im is g:
            x, y0 = 1000, 6
            pg.paste(t, (x, y0), t)
            continue
        pg.paste(t, (x, y), t)
        y += t.height + 8 if im is not o else 0
        if im is o:
            y += t.height + 8
    pg.save(ROOT / "art/work/v21/xem/ve21.png")

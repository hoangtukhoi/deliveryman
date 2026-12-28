"""Hồ cá trong phòng (bản 2.1, HoCa.cs). Cắt hết từ LimeZu Modern Exteriors / Interiors (bắt buộc ghi credit), không vẽ thêm.
props/hc-<tên>.png : đồ dưới đáy hồ: đá biển (bỏ viền nước), vòm đá, lâu đài cát, vỏ ốc, sao biển, rong (bụi cây cắt tỉa của LimeZu bóp hẹp lại)
props/ca-nho21.png : cá nhỏ 9x6 mỗi ô, 2 khung một loài (đuôi quẫy), quay đầu qua TRÁI như cá trong sổ câu; 13 loài nước ngọt theo thứ tự KIND rồi 3 con cá vàng của bể LimeZu
chạy: python -X utf8 art/src/make_hoca_v21.py  (xem: art/work/v21/xem/hoca21.png)
"""
from pathlib import Path
from collections import Counter
from PIL import Image, ImageDraw

ROOT = Path("F:/game/art")
OUT = ROOT / "final" / "props"
FISH = ROOT / "final" / "fish"
EX = Path("F:/modernexteriors-win/Modern_Exteriors_16x16/ME_Theme_Sorter_16x16")
KIND = ["ca-ro", "ca-tra", "ca-tre", "ca-loc", "tom-cang", "ca-bong", "luon", "chep-vang", "ca-diec", "ca-me", "ca-lang", "ca-tram", "chep-rau"]
INK = (0x3a, 0x3a, 0x50)


def load(p):
    im = Image.open(p).convert("RGBA")
    b = im.getbbox()
    return im.crop(b)


def dry(im, cut=0):
    """bỏ viền nước xanh quanh chân đá, cắt bớt cut hàng dưới cho vùi vô cát"""
    im = im.copy()
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a and b > r + 24 and b > g - 40 and not (r < 80 and g < 80 and b < 100):
                px[x, y] = (0, 0, 0, 0)
    im = im.crop(im.getbbox())
    return im.crop((0, 0, im.width, im.height - cut)) if cut else im


def main():
    beach = EX / "21_Beach_Singles_16x16"
    g = lambda n: load(beach / f"21_Beach_16x16_{n}.png")
    things = {
        "da1": dry(g("Medium_Sea_Rock_1_Vers_2"), 1), "da2": dry(g("Medium_Sea_Rock_3_Vers_2"), 2), "da3": dry(g("Medium_Sea_Rock_4_Vers_1"), 1), "da4": dry(g("Small_Broken_Arch_Sea_Rock_1_Vers_2"), 1),
        "vom": dry(g("Broken_Arch_Sea_Rock_1_Vers_2"), 2), "laudai": g("Sand_Castle_1_Vers_2"), "laudai2": g("Sand_Castle_Red_Flag_Vers_1"),
        "oc1": g("Pink_Shell_2_Vers_1"), "oc2": g("Gold_Shell_2_Vers_2"), "oc3": g("White_Shell_3"), "oc4": g("Ice_White_Shell_1_Vers_1"), "sao1": g("Purple_Big_Starfish"), "sao2": g("Yellow_Big_Starfish"),
    }
    # rong đuôi chó: thân bụi cây cao, lấy ba cột mép trái với ba cột mép phải ghép lại
    bush = load(EX / "17_Garden_Singles_16x16" / "ME_Singles_Garden_16x16_Bush_16.png")
    for i, (hh, w) in enumerate(((42, 7), (30, 7), (20, 5))):
        s = Image.new("RGBA", (w, hh))
        half = w // 2 + 1
        top = bush.crop((0, 0, bush.width, hh))
        s.paste(top.crop((0, 0, half, hh)), (0, 0))
        s.paste(top.crop((bush.width - (w - half), 0, bush.width, hh)), (half, 0))
        things[f"rong{i + 1}"] = s.crop(s.getbbox())
    for n, im in things.items():
        im.save(OUT / f"hc-{n}.png")

    # cá nhỏ: thu cá 24x14 trong sổ câu xuống ba lần, mỗi ô 3x3 lấy màu nhiều nhất (viền đậm chỉ lấy khi chiếm gần hết ô)
    CW, CH = 9, 6
    sheet = Image.new("RGBA", (CW * 2, CH * (len(KIND) + 3)))

    def small(im):
        o = Image.new("RGBA", (CW, CH))
        ox, oy = 0, -2
        for y in range(CH):
            for x in range(CW):
                c = Counter()
                for j in range(3):
                    for i in range(3):
                        xx, yy = x * 3 + i + ox, y * 3 + j + oy
                        if 0 <= xx < im.width and 0 <= yy < im.height:
                            p = im.getpixel((xx, yy))
                            if p[3]:
                                c[p[:3]] += 1
                n = sum(c.values())
                if n < 4:
                    continue
                ink = [k for k in c if sum(abs(a - b) for a, b in zip(k, INK)) < 30]
                body = [(v, k) for k, v in c.items() if k not in ink]
                if body and sum(v for v, k in body) >= 3:
                    o.putpixel((x, y), max(body)[1] + (255,))
        return o

    def wag(im):
        """khung hai: đuôi (hai cột ngoài cùng bên phải) thụt vô một điểm"""
        b = im.getbbox()
        o = im.copy()
        for y in range(im.height):
            o.putpixel((b[2] - 1, y), (0, 0, 0, 0))
        return o

    for i, k in enumerate(KIND):
        s = small(Image.open(FISH / f"{k}.png").convert("RGBA"))
        sheet.paste(s, (0, i * CH)); sheet.paste(wag(s), (CW, i * CH))
    tank = Image.open(OUT / "room2-be-ca.png").convert("RGBA")
    empty = Image.open(OUT / "be-ca-trong.png").convert("RGBA")
    for i, box in enumerate(((7, 9, 16, 14), (18, 12, 27, 17), (26, 8, 35, 13))):  # cam, vàng, đỏ: chỗ nào khác bể trống là cá
        s = Image.new("RGBA", (CW, CH))
        for y in range(box[1], min(box[3], 16)):
            for x in range(box[0], box[2]):
                p = tank.getpixel((x, y))
                if p != empty.getpixel((x, y)) and x - box[0] < CW:
                    s.putpixel((x - box[0], y - box[1]), p)
        s = s.transpose(Image.FLIP_LEFT_RIGHT)
        b = s.getbbox()
        t = Image.new("RGBA", (CW, CH)); t.paste(s.crop(b), (0, 1)); s = t
        sheet.paste(s, (0, (len(KIND) + i) * CH)); sheet.paste(wag(s), (CW, (len(KIND) + i) * CH))
    sheet.save(OUT / "ca-nho21.png")

    Z = 6
    pg = Image.new("RGB", (1400, 760), (0x4a, 0xa8, 0xe8))
    d = ImageDraw.Draw(pg)
    x = 6
    for n, im in things.items():
        pg.paste(im.resize((im.width * Z // 2, im.height * Z // 2), 0), (x, 20), im.resize((im.width * Z // 2, im.height * Z // 2), 0))
        d.text((x, 4), f"{n} {im.width}x{im.height}", fill=(0, 0, 0))
        x += max(im.width * Z // 2, 70) + 8
    for i in range(len(KIND) + 3):
        for f in range(2):
            c = sheet.crop((f * CW, i * CH, (f + 1) * CW, (i + 1) * CH)).resize((CW * 10, CH * 10), 0)
            pg.paste(c, (10 + i % 8 * 170 + f * 80, 300 + i // 8 * 90), c)
        d.text((10 + i % 8 * 170, 290 + i // 8 * 90), KIND[i] if i < len(KIND) else "vang", fill=(0, 0, 0))
    pg.save(ROOT / "work/v21/xem/hoca21.png")


main()

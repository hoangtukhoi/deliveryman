"""Vỏ nhà ghép thêm cho mấy map thành phố bản 2.1 (chỉ bản giờ thật): nhà phố hai tầng (tiệm dưới, nhà trên) rộng 80, chung cư rộng 112.
Khối nhà, cửa kính, mái: LimeZu Modern Exteriors (5_Floor_Modular, 9_Shopping_Center). Bảng hiệu: tấm bảng của make_lz_shops_v12 + món đồ nhỏ LimeZu Modern Interiors.
Tường xám đen của tầng trên quét lại màu vôi sáng. Dùng: import từ map21_phuong.py; chạy thẳng thì vẽ tờ xem thử."""
import random
import re
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
ME = Path("F:/modernexteriors-win/Modern_Exteriors_16x16/ME_Theme_Sorter_16x16")
FM = ME / "5_Floor_Modular_Building_Singles_16x16/ME_Singles_Floor_Modular_Building_16x16_"
MK = ME / "9_Shopping_Center_and_Markets_Singles_16x16/ME_Singles_Shopping_Center_and_Markets_16x16_"
SING = Path("F:/moderninteriors-win/1_Interiors/16x16/Theme_Sorter_Shadowless_Singles")
OUTS = (ROOT / "art/final/buildings", ROOT / "unity/ShipperSaiGon/Assets/Resources/Art/buildings")
INK = (58, 58, 80, 255)

SANG = {"trang": (232, 232, 238), "kem": (240, 226, 196), "troi": (172, 202, 230), "bacha": (176, 218, 200), "dao": (244, 204, 178), "tim": (204, 196, 228), "vang": (244, 214, 142), "xam": (196, 204, 216)}


def fm(n):
    im = Image.open(f"{FM}{n}.png").convert("RGBA"); return im.crop(im.getbbox())


def mk(i):
    im = Image.open(f"{MK}Market_Small_{i}.png").convert("RGBA"); return im.crop(im.getbbox())


def mon(theme, n):
    """một món đồ nhỏ LimeZu Interiors làm hình trên bảng hiệu"""
    d = next(p for p in SING.iterdir() if p.name.startswith(f"{theme}_"))
    im = Image.open(next(p for p in d.glob("*.png") if re.search(rf"(?<!\d){n}\.png$", p.name))).convert("RGBA"); return im.crop(im.getbbox())


def bang(icon, nen):
    """bảng hiệu (cùng kiểu mấy quán trong game: khung tối, mép sáng, nền một màu, món đồ ở giữa)"""
    im = Image.new("RGBA", (44, 22)); d = ImageDraw.Draw(im); nen = tuple(nen) + (255,)
    d.rectangle((0, 2, 43, 21), fill=INK); d.rectangle((4, 0, 7, 2), fill=INK); d.rectangle((36, 0, 39, 2), fill=INK)
    d.rectangle((1, 3, 42, 20), fill=(202, 206, 224, 255)); d.rectangle((2, 4, 41, 19), fill=nen)
    d.line((2, 4, 41, 4), fill=tuple(min(255, c + 30) for c in nen[:3]) + (255,)); d.line((2, 19, 41, 19), fill=tuple(int(c * .78) for c in nen[:3]) + (255,))
    x = (44 - sum(i.width for i in icon) - 3 * (len(icon) - 1)) // 2
    for i in icon:
        im.alpha_composite(i, (x, 3 + (18 - i.height) // 2)); x += i.width + 3
    return im


def quet(im, mau):
    """tường xám đen -> màu vôi; cửa, kính, viền, gờ giữ nguyên"""
    a = np.asarray(im).astype(float).copy(); rgb = a[..., :3]; al = a[..., 3] > 200; lum = rgb.mean(-1)
    m = al & (rgb.max(-1) - rgb.min(-1) < 24) & (lum > 60) & (lum < 142) & (rgb[..., 0] >= rgb[..., 2] - 20)
    k = np.clip(lum[m] / 116.0, .5, 1.25)[:, None]
    a[m, :3] = np.clip(np.array(mau, float) * k ** .8 + (1 - k) * np.array([0, -4, 26]), 0, 255)
    return Image.fromarray(a.astype(np.uint8))


# tầng trên cắt từ 112 xuống 80: chọn cột để cửa sổ còn nguyên, đều nhau
COT = {1: [(0, 24), (24, 32), (35, 51), (24, 32), (88, 112)], 4: [(0, 26), (27, 32), (34, 52), (27, 32), (86, 112)], 5: [(0, 39), (40, 42), (73, 112)],
       2: [(0, 16), (35, 39), (35, 39), (39, 73), (35, 39), (35, 37), (96, 112)], 3: [(0, 8), (24, 88), (104, 112)], 6: [(0, 6), (22, 90), (106, 112)]}


def tang(n, w=112):
    """tầng giữa Middle_Floor_n (1..18; 1-6 gạch đỏ, 7-12 xanh, 13-18 xám)"""
    im = fm(f"Middle_Floor_{n}")
    if w == 112:
        return im
    ks = COT[(n - 1) % 6 + 1]; ra = Image.new("RGBA", (sum(b - a for a, b in ks), im.height)); x = 0
    for a, b in ks:
        ra.paste(im.crop((a, 0, b, im.height)), (x, 0)); x += b - a
    assert ra.width == 80, (n, ra.width)
    return ra


def mai(n, w=112):
    r = fm(f"Roof_{n}").crop((0, 0, 112, 12))
    if w == 112:
        return r
    ra = Image.new("RGBA", (80, 12)); ra.paste(r.crop((0, 0, 40, 12)), (0, 0)); ra.paste(r.crop((72, 0, 112, 12)), (40, 0)); return ra


def bot_hang(im, n):
    """rút bớt n hàng tường trơn cho nhà khỏi cao quá"""
    a = np.asarray(im).astype(int)
    for _ in range(n):
        d = np.abs(a[1:] - a[:-1]).sum((1, 2)).astype(float); d[:8] = 1e9; d[-9:] = 1e9
        a = np.delete(a, int(d.argmin()) + 1, 0)
    return Image.fromarray(a.astype(np.uint8))


def luu(ten, im):
    for d in OUTS:
        im.save(d / f"{ten}.png")
    return ten


BIEN = [("den", lambda: [mon(2, 72)], (159, 211, 230)), ("non", lambda: [mon(21, 234), mon(21, 233)], (150, 200, 226)), ("giay", lambda: [mon(21, 150)], (244, 196, 120)),
        ("gau", lambda: [mon(21, 9)], (248, 190, 200)), ("bong", lambda: [mon(6, 79), mon(6, 77)], (150, 206, 150)), ("qua", lambda: [mon(10, 3), mon(10, 4)], (246, 228, 170)),
        ("mau", lambda: [mon(7, 13), mon(7, 16)], (232, 232, 240)), ("sach", lambda: [mon(19, 36), mon(19, 43)], (208, 150, 110))]


def nha_pho(ten, tret, giua, noc, mau=None, bien=None):
    """nhà phố rộng 80: tầng trệt là tiệm Market_Small_<tret>, tầng trên Middle_Floor_<giua>"""
    g = mk(tret); g = g.crop((0, g.height - 54, 80, g.height)); m = bot_hang(tang(giua, 80), 6); r = mai(noc, 80)
    if mau:
        m = quet(m, mau)
    im = Image.new("RGBA", (80, r.height + m.height + g.height)); im.alpha_composite(r, (0, 0)); im.alpha_composite(m, (0, r.height)); im.alpha_composite(g, (0, r.height + m.height))
    if bien is not None:
        im.alpha_composite(bang(bien[1](), bien[2]), (2, im.height - 58))
    return luu(ten, im)


def chung_cu(ten, tret, giua, noc, mau=None):
    g = fm(f"Ground_Floor_Condo_{tret}"); m = tang(giua); r = mai(noc)
    if mau:
        m = quet(m, mau)
    im = Image.new("RGBA", (112, r.height + m.height + g.height)); im.alpha_composite(r, (0, 0)); im.alpha_composite(m, (0, r.height)); im.alpha_composite(g, (0, r.height + m.height))
    return luu(ten, im)


def nang_tang(ten, goc, giua, noc, mau=None, cat=70, bien=(33, 81, 57)):
    """quán trong game (rộng 112, mái phẳng to đùng) -> hai tầng: giữ nguyên tầng trệt với bảng hiệu, mái thay bằng tầng nhà. cat: hàng bắt đầu tầng trệt"""
    q = Image.open(OUTS[0] / f"{goc}.png").convert("RGBA"); w = q.width; m = bot_hang(tang(giua, w), 6); r = mai(noc, w)
    if mau:
        m = quet(m, mau)
    im = Image.new("RGBA", (w, r.height + m.height + q.height - cat)); im.alpha_composite(r, (0, 0)); im.alpha_composite(m, (0, r.height)); y = r.height + m.height
    im.alpha_composite(q.crop((0, cat, w, q.height)), (0, y))
    if bien:
        x0, x1, y0 = bien; im.alpha_composite(q.crop((x0, y0, x1, cat)), (x0, y - (cat - y0)))
    return luu(ten, im)


def mai_ngoi(n, w, h):
    """mái ngói dốc Roof_2 (đỏ), Roof_4 (xanh), Roof_6 (xám) thu về bề ngang w, cao h"""
    r = fm(f"Roof_{n}"); q = Image.new("RGBA", (w, 96)); q.paste(r.crop((0, 0, w // 2, 96)), (0, 0)); q.paste(r.crop((112 - w + w // 2, 0, 112, 96)), (w // 2, 0))
    im = Image.new("RGBA", (w, h)); a = 96 - 58
    im.paste(q.crop((0, 0, w, h - 58)), (0, 0)); im.paste(q.crop((0, a, w, 96)), (0, h - 58)); return im


def doi_mai(ten, goc, cat, mau=None, ngoi=None, giua=None, noc=10, cao=62):
    """nhà LimeZu mái bằng của map 1: giữ mặt tiền từ hàng cat trở xuống, mái thay bằng mái ngói dốc (ngoi) hay thêm một tầng (giua)"""
    q = Image.open(OUTS[0] / f"{goc}.png").convert("RGBA"); w = q.width; m = q.crop((0, cat, w, q.height))
    if mau and goc.startswith("lz-house"):
        m = quet(m, mau)
    if ngoi:
        t = mai_ngoi(ngoi, w, cao)
    else:
        g = bot_hang(tang(giua, 80), 6); r = mai(noc, 80); g = quet(g, mau) if mau else g; t = Image.new("RGBA", (80, r.height + g.height)); t.paste(r, (0, 0)); t.paste(g, (0, r.height))
    im = Image.new("RGBA", (w, t.height + m.height)); im.alpha_composite(t, (0, 0)); im.alpha_composite(m, (0, t.height)); return luu(ten, im)


if __name__ == "__main__":
    OUTS = (ROOT / "art/work/map21/vo",); OUTS[0].mkdir(parents=True, exist_ok=True); r = random.Random(4); it = []
    for i in range(1, 13):
        g = [13, 14, 16, 17, 15, 18][i % 6]; it.append(nha_pho(f"p{i}", i, g, [1, 3, 5, 7, 10][i % 5], list(SANG.values())[i % 8], BIEN[i % 9] if i % 4 else None))
    for i in range(1, 13):
        it.append(chung_cu(f"c{i}", i, 12 + (i - 1) % 6 + 1, [1, 3, 5, 7, 10][i % 5], list(SANG.values())[(i * 3) % 8]))
    OUTS = (ROOT / "art/final/buildings", OUTS[0]); luu0 = luu
    def luu(ten, im): im.save(OUTS[1] / f"{ten}.png"); return ten
    for i, g in enumerate(("com", "med", "tea", "pho", "pizza", "flower", "parcel")):
        it.append(nang_tang(f"q-{g}", f"m5-q-{g}", [16, 13, 14, 17, 15, 18, 13][i], [10, 7, 1, 3, 5, 10, 7][i], list(SANG.values())[i]))
    for i in range(8):
        it.append(nha_pho(f"b{i}", i + 1, 13 + i % 6, 7, list(SANG.values())[(i * 3 + 1) % 8], BIEN[i]))
    OUTS = OUTS[::-1]
    x = y = h = 0; pg = Image.new("RGB", (960, 700), (150, 150, 158))
    for n in it:
        im = Image.open(OUTS[0] / f"{n}.png")
        if x + im.width > 940:
            x = 0; y += h + 8; h = 0
        pg.paste(im, (x, y), im); x += im.width + 4; h = max(h, im.height)
    pg.resize((1920, 1400), 0).save(ROOT / "art/work/map21/sheet/vo.png")

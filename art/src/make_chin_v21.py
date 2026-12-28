"""Anh Chín Chắn (bản 2.1): người đứng đường và màn Góc Phố Live.
  people/portraits/portrait-chin{,-noi,-cuoi,-ngo}.png  80x80, cắt từ ảnh Gemini vẽ (raw/gemini-chin-v21/chin-4-ve-mat.png)
  anim/ped-chin-*, people/ped-chin.png                  GHÉP từ Character Generator của LimeZu (đã mua): áo thun, nón, kính, ria; áo với nón đổi màu sang đen, tròng kính sang tối
  props/live-khan.png                                   khăn bàn ca rô, lấy từ bàn quán cà phê LimeZu (room2-caphe-ban)
  props/live-trada.png                                  ly trà đá: đổi màu từ ly nước mía có sẵn
Chạy:  python -X utf8 art/src/make_chin_v21.py [--final]   rồi  python -X utf8 art/work/v21/sync.py"""
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).parent))
import make_gemini_batch3 as b3  # noqa: E402

ROOT = Path(__file__).resolve().parents[2]
F, OUT = ROOT / "art/final", ROOT / "art/work/v21/chin/ra"
CG = Path("F:/moderninteriors-win/2_Characters/Character_Generator")
NAMES = ["chin", "chin-noi", "chin-cuoi", "chin-ngo"]
FINAL = "--final" in sys.argv
OUT.mkdir(parents=True, exist_ok=True)
b3.OUT = OUT


def star(im):
    """xoá dấu ✦ của Gemini đè lên tay áo phải tấm cuối: lấy đúng chỗ đó bên tay áo trái lật qua"""
    a = np.asarray(im).copy()
    v = a[1880:1992]
    v[:, 1880:1992] = v[:, 3095 - np.arange(1880, 1992)]
    return Image.fromarray(a)


def portraits():
    im = star(Image.open(ROOT / "art/raw/gemini-chin-v21/chin-4-ve-mat.png").convert("RGB"))
    W, H = im.size
    done = {}
    for i, n in enumerate(NAMES):
        x, y = i % 2 * W // 2, i // 2 * H // 2
        cell = im.crop((x, y, x + W // 2, y + H // 2))
        p = b3.fit(cell, (0, 0) + cell.size, 0, f"p-{n}", keep=False, scale=76 * b3.K / 850)
        if p.width > 80:
            d = (p.width - 80) // 2
            p = p.crop((d, 0, d + 80, p.height))
        c = Image.new("RGBA", (80, 80))
        c.alpha_composite(p, ((80 - p.width) // 2, 80 - p.height))
        done[n] = c
        print(n, p.size)
    return done


def L(p):
    return Image.open(CG / p).convert("RGBA")


def remap(im, m):
    out = im.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            p = px[x, y]
            if p[3] > 0 and p[:3] in m:
                px[x, y] = m[p[:3]] + (p[3],)
    return out


def body():
    b = L("Bodies/16x16/Body_03.png")
    tee = remap(L("Outfits/16x16/Outfit_01_05.png"), {(62, 109, 94): (70, 70, 94), (81, 120, 103): (86, 89, 114)})
    cap = remap(L("Accessories/16x16/Accessory_04_Snapback_04.png"), {(157, 163, 183): (70, 70, 94), (177, 186, 200): (86, 89, 114), (139, 139, 171): (64, 64, 88), (108, 110, 133): (58, 58, 80),
                (235, 228, 242): (108, 110, 133), (216, 208, 224): (86, 89, 114), (152, 158, 190): (81, 80, 111), (198, 189, 213): (86, 89, 114)})
    shade = remap(L("Accessories/16x16/Accessory_15_Glasses_01.png"), {(198, 236, 255): (40, 38, 54), (248, 248, 248): (40, 38, 54), (88, 97, 111): (40, 38, 54)})
    must = remap(L("Accessories/16x16/Accessory_12_Mustache_01.png"), {(111, 84, 73): (66, 48, 52), (138, 101, 82): (84, 60, 60)})
    for im in (L("Eyes/16x16/Eyes_01.png"), tee, L("Hairstyles/16x16/Hairstyle_01_07.png"), must, shade, cap):
        b.alpha_composite(im.crop((0, 0) + b.size) if im.size != b.size else im)
    return b


def ped(sh, dst):
    R, U, _, D = 0, 1, 2, 3
    def cell(row, i):
        return sh.crop((i * 16, row * 32, i * 16 + 16, row * 32 + 32))
    def walk(dn):
        w = [cell(2, dn * 6 + i) for i in range(6)]
        return [w[1], cell(1, dn * 6), w[4], w[3]]
    def idle(dn):
        return [cell(1, dn * 6 + i) for i in range(6)]
    sets = {"walk": walk(U), "walk-down": walk(D), "walk-side": walk(R), "idle": idle(U), "idle-down": idle(D), "idle-side": idle(R)}
    bs = [f.getbbox() for v in sets.values() for f in v]
    top, bot = min(b[1] for b in bs), max(b[3] for b in bs)
    for suf, v in sets.items():
        d = dst / f"anim/ped-chin-{suf}"
        d.mkdir(parents=True, exist_ok=True)
        for i, f in enumerate(v):
            f.crop((0, top, 16, bot)).save(d / f"f{i}.png")
    (dst / "people").mkdir(parents=True, exist_ok=True)
    sets["idle-down"][0].crop((0, top, 16, bot)).save(dst / "people/ped-chin.png")
    return sets


def cloth():
    im = Image.open(F / "props/room2-caphe-ban.png").convert("RGBA")
    return im.crop((14, 0, 34, im.height))  # 20 px: đúng một nhịp ca rô và một nhịp tua khăn


def tea():
    d = json.load(open(F / "icons/items-32.json", encoding="utf8"))["icons"]["nuoc-mia"]
    im = Image.open(F / "icons/items-32.png").convert("RGBA").crop((d[0], d[1], d[0] + 32, d[1] + 32))
    im = remap(im, {(198, 195, 75): (192, 108, 44), (208, 210, 122): (214, 142, 72), (185, 184, 71): (172, 92, 38), (170, 170, 80): (154, 80, 36), (152, 155, 80): (134, 68, 34),
                    (194, 200, 150): (206, 176, 146), (231, 234, 198): (226, 236, 242), (224, 229, 185): (214, 226, 236), (218, 223, 185): (206, 218, 230)})
    return im.crop(im.getbbox())


p = portraits()
sh = body()
dst = F if FINAL else OUT
sets = ped(sh, dst)
(dst / "props").mkdir(exist_ok=True)
(dst / "people/portraits").mkdir(parents=True, exist_ok=True)
k, t = cloth(), tea()
k.save(dst / "props/live-khan.png")
t.save(dst / "props/live-trada.png")
for n, im in p.items():
    im.save(dst / f"people/portraits/portrait-{n}.png")
S = Image.new("RGBA", (6 * 84 + 90, 84 * 2), (235, 230, 220, 255))
for i, im in enumerate(list(p.values()) + [Image.open(F / f"people/portraits/portrait-{n}.png").convert("RGBA") for n in ("anh-hai", "tu-rau")]):
    S.alpha_composite(im, (i * 84 + 2, 2))
for i in range(6):
    S.alpha_composite(sets["idle-down"][i].resize((32, 64), 0), (4 + i * 34, 90))
    S.alpha_composite(sets["idle-side"][i].resize((32, 64), 0), (214 + i * 34, 90))
S.alpha_composite(t, (430, 100))
for i in range(5):
    S.alpha_composite(k, (470 + i * k.width, 100))
S.resize((S.width * 3, S.height * 3), 0).convert("RGB").save(OUT / "xem_x3.png")
print("xong", "final" if FINAL else "xem truoc", k.size, t.size)

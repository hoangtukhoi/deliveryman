"""Hình cho bản 1.2, lấy từ hai bộ LimeZu đã mua (credit LimeZu ở màn hình chính).
Ra:  art/final/icons/items-32.png + .json   nối thêm icon (giữ 1x, không phóng: cùng cỡ điểm với game)
     art/final/props/room2-<id>.png          đồ khách quen tặng, kệ đồ chơi
     art/final/props/loa-keo.png             loa kẹo kéo ngoài đường
     anim/ped-{boss,dinga}-*, people/ped-*   nhân vật mới (Character Generator)
     people/portraits/portrait-{di-nga,anh-hai,sau-ky,ong-bau,be-tit}*.png   đổi màu, vẽ thêm từ chân dung có sẵn
Chạy sau make_item_icons.py:  python -X utf8 art/src/make_v12_limezu.py
"""
import json
import re
import sys
from pathlib import Path

from PIL import Image, ImageDraw

sys.path.insert(0, str(Path(__file__).parent))
import make_npcs_limezu as N  # noqa: E402  (chạy lại bộ NPC cũ, kết quả không đổi)

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "art/final"
SING = Path("F:/moderninteriors-win/1_Interiors/16x16/Theme_Sorter_Singles")
INK = (31, 26, 36, 255)


def single(theme, n):
    d = next(p for p in SING.iterdir() if p.name.startswith(f"{theme}_"))
    f = next(p for p in d.glob("*.png") if re.search(rf"(?<!\d){n}\.png$", p.name))
    im = Image.open(f).convert("RGBA")
    return im.crop(im.getbbox())


def stack(base, items):
    """đặt vài món nhỏ đứng trên mặt tủ; items: (ảnh, x giữa, y đáy)"""
    up = max(0, max(i.height - y for i, x, y in items))
    im = Image.new("RGBA", (base.width, base.height + up))
    im.alpha_composite(base, (0, up))
    for i, x, y in items:
        im.alpha_composite(i, (max(0, x - i.width // 2), up + y - i.height))
    return im


def child_drawing():
    """tranh bé Na vẽ: người đội mũ xanh cầm bánh kem, nét sáp"""
    im = Image.new("RGBA", (24, 20), (250, 246, 232, 255))
    d = ImageDraw.Draw(im)
    d.rectangle((0, 0, 23, 19), outline=(150, 96, 58, 255))
    d.line((2, 16, 21, 16), fill=(98, 176, 92, 255))
    d.ellipse((17, 2, 21, 6), fill=(246, 201, 74, 255))
    d.rectangle((8, 9, 12, 13), fill=(42, 157, 143, 255))
    d.ellipse((8, 4, 12, 8), fill=(244, 200, 160, 255)); d.rectangle((8, 3, 12, 5), fill=(42, 157, 143, 255))
    d.line((9, 14, 9, 15), fill=(60, 60, 80, 255)); d.line((11, 14, 11, 15), fill=(60, 60, 80, 255))
    d.rectangle((14, 9, 17, 11), fill=(238, 134, 168, 255)); d.point((15, 8), fill=(208, 58, 58, 255))
    d.point((4, 5), fill=(208, 58, 58, 255)); d.point((6, 5), fill=(208, 58, 58, 255)); d.line((4, 6, 6, 6), fill=(208, 58, 58, 255)); d.point((5, 7), fill=(208, 58, 58, 255))
    return im


TOYS = {"tm-ech": (19, 462), "tm-truc": (19, 463), "tm-cam": (19, 464), "tm-heo": (19, 465), "tm-tuoc": (19, 408), "tm-map": (4, 391), "tm-robot": (19, 417), "tm-vang": (6, 138)}
easel = single(7, 34)
pic = child_drawing()
be_na = Image.new("RGBA", (max(24, easel.width), easel.height + 4)); be_na.alpha_composite(easel, ((be_na.width - easel.width) // 2, 4)); be_na.alpha_composite(pic, ((be_na.width - 24) // 2, 2))
shelf = stack(single(2, 51), [(single(19, 462), 5, 5), (single(19, 465), 13, 5), (single(6, 138), 20, 5)])
FURN = {"dong-ho": single(2, 90), "tranh-be-na": be_na, "ke-sach": single(5, 62), "cup-dai-ca": single(6, 155), "cay-sanh": single(2, 13),
        "guitar": single(6, 45), "loa-keo": single(6, 44), "ke-do-choi": shelf}
for k, im in FURN.items():
    im.save(OUT / f"props/room2-{k}.png")
    print(k, im.size)
FURN["loa-keo"].save(OUT / "props/loa-keo.png")

ICONS = {"kem-oc-que": (24, 16), "kem-dau": (24, 17), "kem-dac-biet": (24, 19), "tra-gung": (19, 200), "cao-dan": (19, 242), "thuoc-thang": (19, 203),
         "hoa-bo": (16, 476), "hop-qua": (10, 1), "tui-mu": (10, 6), "thu": (2, 28), "bang-vang": (6, 129), "sach": (5, 25), "gach": (19, 53), "binh-chua-chay": (19, 52),
         "mic": (6, 62), "do-nghe": (19, 270), "den-pin": (4, 433)}
src = {k: single(*v) for k, v in {**ICONS, **TOYS}.items()}
src.update(FURN)
# icon tự vẽ nhỏ: tim đầy / rỗng
P = OUT / "icons/items-32.png"
meta = json.loads((OUT / "icons/items-32.json").read_text(encoding="utf8"))
sheet = Image.open(P).convert("RGBA")
old = {k: v for k, v in meta["icons"].items() if k not in src}
cols = sheet.width // 32
first = max(v[1] // 32 * cols + v[0] // 32 for v in old.values()) + 1
rows = (first + len(src) + cols - 1) // cols
new = Image.new("RGBA", (sheet.width, rows * 32))
new.alpha_composite(sheet.crop((0, 0, sheet.width, min(sheet.height, rows * 32))))
for i in range(first, rows * cols):
    new.paste((0, 0, 0, 0), (i % cols * 32, i // cols * 32, i % cols * 32 + 32, i // cols * 32 + 32))
for i, (k, im) in enumerate(src.items()):
    n = first + i
    if im.height > 32 or im.width > 32:   # đồ cao hơn ô thì lấy phần trên, không thu nhỏ (giữ cỡ điểm)
        im = im.crop(((im.width - min(32, im.width)) // 2, 0, (im.width + min(32, im.width)) // 2, min(32, im.height)))
    x, y = n % cols * 32, n // cols * 32
    new.alpha_composite(im, (x + (32 - im.width) // 2, y + (32 - im.height) // 2))
    old[k] = [x, y, 32, 32]
new.save(P)
meta["icons"] = old
(OUT / "icons/items-32.json").write_text(json.dumps(meta, ensure_ascii=False, indent=1), encoding="utf8")


# ---------- nhân vật mới ----------
def shades(f):
    """kính đen: hai chấm mắt thành một dải"""
    cx, top = N.head(f)
    px = f.load()
    for x in range(cx - 5, cx + 5):
        for y in range(top + 8, top + 11):
            if px[x, y][3] and sum(px[x, y][:3]) < 330 and px[x, y] != N.OUTL:
                px[x, y] = INK
    return f


for kind, (b, e, o, h, acc, deco) in {"boss": (3, 1, "06_03", "01_07", ("15_Glasses_01",), (shades,)), "dinga": (2, 1, "10_01", "20_05", (), ())}.items():
    sh = N.sheet(b, e, o, h, acc)
    sets = {"walk": N.walk_frames(sh, N.U, ()), "walk-down": N.walk_frames(sh, N.D, deco), "walk-side": N.walk_frames(sh, N.R, ()),
            "idle": N.idle_frames(sh, N.U, ()), "idle-down": N.idle_frames(sh, N.D, deco), "idle-side": N.idle_frames(sh, N.R, ())}
    allf = N.trim([f for v in sets.values() for f in v])
    k = 0
    for suf, v in sets.items():
        N.save_set(OUT / f"anim/ped-{kind}-{suf}", allf[k:k + len(v)]); k += len(v)
    allf[5].save(OUT / f"people/ped-{kind}.png")

# ---------- chân dung: đổi màu áo, tóc, thêm kính / dây chuyền ----------
PD = OUT / "people/portraits"


def recolor(im, fn):
    im = im.copy(); px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a:
                c = fn(x, y, r, g, b)
                if c: px[x, y] = tuple(int(max(0, min(255, v))) for v in c) + (a,)
    return im


def glasses(im, y):
    d = ImageDraw.Draw(im)
    for x0 in (30, 42):
        d.rectangle((x0, y, x0 + 9, y + 6), fill=INK); d.point((x0, y + 6), fill=(200, 150, 110, 255)); d.point((x0 + 9, y + 6), fill=(200, 150, 110, 255))
        d.line((x0 + 2, y + 1, x0 + 4, y + 1), fill=(120, 130, 160, 255))
    d.line((39, y + 1, 42, y + 1), fill=INK)
    return im


def chain(im, y):
    d = ImageDraw.Draw(im)
    for k in range(9):
        for s in (-1, 1):
            d.point((40 + s * (9 - k), y + k), fill=(246, 201, 74, 255)); d.point((40 + s * (9 - k), y + k + 1), fill=(190, 130, 40, 255))
    d.rectangle((38, y + 9, 42, y + 12), fill=(246, 201, 74, 255), outline=(150, 96, 30, 255))
    return im


lum = lambda r, g, b: (r * 3 + g * 6 + b) / 2550
for suf in ("", "-sad"):
    def src_(n):
        p = PD / f"portrait-{n}{suf}.png"
        return Image.open(p if p.exists() else PD / f"portrait-{n}.png").convert("RGBA")
    # Dì Nga: chủ trọ, áo bông đỏ, tóc nâu
    src_("me-ngoc")
    recolor(src_("me-ngoc"), lambda x, y, r, g, b: (b * 1.15, g * .8 + 20, r * .35) if y > 48 and b > g * 1.25 and b > 60 else (r * 1.5 + 18, g * 1.1, b * .8) if y < 46 and abs(r - b) < 28 and lum(r, g, b) < .45 else None).save(PD / f"portrait-di-nga{suf}.png")
    # Anh Hai Hoa Giấy: đại gia mạng (nhân vật hư cấu), áo hồng, kính đen, dây chuyền
    a = recolor(src_("con-trai"), lambda x, y, r, g, b: (r * .95, g * .5, b * .68) if y > 48 and min(r, g, b) > 95 and max(r, g, b) - min(r, g, b) < 45 else None)
    chain(glasses(a, 29), 50).save(PD / f"portrait-anh-hai{suf}.png")
    # Sáu Ký: đại ca xóm (hư cấu), áo đen, kính đen
    a = recolor(src_("khach-nam"), lambda x, y, r, g, b: (r * .28 + 12, r * .27 + 12, r * .32 + 18) if y > 50 and not (30 < x < 50 and y < 58) else None)
    chain(glasses(a, 29), 52).save(PD / f"portrait-sau-ky{suf}.png")
    # Tít: cậu nhỏ quay clip, áo vàng
    recolor(src_("minh"), lambda x, y, r, g, b: (b * 1.02, g * .78, r * .35) if y > 50 and b > r + 15 else None).save(PD / f"portrait-tit{suf}.png")
print("xong")

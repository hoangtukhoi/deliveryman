"""Vẽ bằng code: icon nâng cấp 32px, icon chè 32px, và bộ icon hàng 16px (thu nhỏ từ bộ 32px rồi làm sạch).

Chạy:  python art/src/make_icons.py
Xuất (art/work/icons/):
  upgrade-icons.png + .json      5 icon nâng cấp 32x32: thermal_box, spill_rack, gps, raincoat, helmet
  cargo-icons-32.png + .json     bộ 32px đã duyệt + thêm `che` (vẽ bằng code) ở cột cuối
  cargo-icons-16.png + .json     bộ 16px: thu nhỏ 2x bằng màu chiếm đa số, vẽ lại viền; `che` lấy icon biển đã duyệt
  preview_x6.png                 ảnh xem chung

Cách vẽ: mỗi icon là các lớp hình (chữ nhật, elip, đa giác). Mỗi lớp có 3 tông: mép trên-trái sáng,
mép dưới-phải tối, giữa là màu gốc. Cuối cùng viền 1px màu outline quanh cả icon (STYLE: sáng từ trên-trái).
"""
import json
from collections import Counter
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "art/work/icons"
FINAL = ROOT / "art/final"
PAL = json.loads((ROOT / "art/palette.json").read_text(encoding="utf-8"))["colors"]


def C(name):
    h = PAL[name]
    return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)) + (255,)


OUTLINE = C("outline")
CLEAR = (0, 0, 0, 0)


class Icon:
    def __init__(self, size=32):
        self.im = Image.new("RGBA", (size, size), CLEAR)

    def _mask(self, kind, args):
        m = Image.new("1", self.im.size, 0)
        d = ImageDraw.Draw(m)
        getattr(d, kind)(args, fill=1)
        return m

    def layer(self, kind, args, base, light=None, dark=None, shade=True):
        """Tô một hình có bóng 3 tông. kind: rectangle | ellipse | polygon."""
        m = self._mask(kind, args)
        mp = m.load()
        p = self.im.load()
        W, H = self.im.size

        def inside(x, y):
            return 0 <= x < W and 0 <= y < H and mp[x, y]

        for y in range(H):
            for x in range(W):
                if not mp[x, y]:
                    continue
                c = C(base)
                if shade:
                    if dark and (not inside(x + 1, y) or not inside(x, y + 1)):
                        c = C(dark)
                    elif light and (not inside(x - 1, y) or not inside(x, y - 1)):
                        c = C(light)
                p[x, y] = c

    def px(self, pts, col):
        p = self.im.load()
        for x, y in pts:
            p[x, y] = C(col)

    def line(self, xy, col, width=1):
        m = Image.new("1", self.im.size, 0)
        ImageDraw.Draw(m).line(xy, fill=1, width=width)
        p = self.im.load()
        for y in range(self.im.height):
            for x in range(self.im.width):
                if m.getpixel((x, y)):
                    p[x, y] = C(col)

    def done(self):
        return outline(self.im)


def outline(im):
    im = im.copy()
    p = im.load()
    W, H = im.size
    add = []
    for y in range(H):
        for x in range(W):
            if p[x, y][3]:
                continue
            for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if 0 <= nx < W and 0 <= ny < H and p[nx, ny][3] and p[nx, ny] != OUTLINE:
                    add.append((x, y))
                    break
    for x, y in add:
        p[x, y] = OUTLINE
    return im


# ---------- icon nâng cấp ----------
def thermal_box():
    ic = Icon()
    ic.layer("polygon", [(5, 11), (11, 5), (27, 5), (21, 11)], "teal-light", "white", "teal")          # nắp trên
    ic.layer("polygon", [(21, 11), (27, 5), (27, 23), (21, 29)], "teal-dark", None, "teal-dark")        # mặt bên
    ic.layer("rectangle", [5, 11, 21, 29], "teal", "teal-light", "teal-dark")                          # mặt trước
    ic.layer("rectangle", [5, 11, 21, 13], "orange", "orange-light", "orange")                          # viền nắp cam như thùng xe
    ic.layer("polygon", [(21, 11), (27, 5), (27, 7), (21, 13)], "orange", None, "orange", shade=False)
    ic.layer("rectangle", [6, 14, 20, 15], "metal-light", None, None, shade=False)                     # lớp bạc cách nhiệt
    # nhiệt kế
    ic.layer("rectangle", [12, 17, 14, 25], "white", None, "concrete-light")
    ic.layer("rectangle", [13, 20, 13, 25], "red", None, None, shade=False)
    ic.layer("ellipse", [11, 24, 15, 28], "red", "red-light", "red-dark")
    # bông tuyết nhỏ
    ic.px([(17, 18), (18, 19), (19, 18), (17, 20), (19, 20), (18, 17), (18, 21), (16, 19), (20, 19)], "glass")
    return ic.done()


def spill_rack():
    ic = Icon()
    # ly trà sữa
    ic.layer("polygon", [(10, 8), (22, 8), (20, 27), (12, 27)], "wall-yellow-dark", "wall-yellow", "skin-mid")
    ic.layer("rectangle", [9, 6, 23, 8], "white", "white", "concrete-light")                         # nắp
    ic.line([(18, 6), (22, 1)], "red", 2)                                                              # ống hút
    ic.px([(13, 22), (15, 24), (18, 23), (14, 25), (17, 25), (19, 21)], "hair")                        # trân châu
    ic.px([(11, 10), (11, 11), (11, 12), (12, 13)], "wall-yellow-light")
    # giá kim loại ôm ly + tay đỡ
    ic.layer("rectangle", [7, 15, 25, 17], "metal", "metal-light", "metal-dark")
    ic.layer("rectangle", [7, 15, 8, 28], "metal", "metal-light", "metal-dark")
    ic.layer("rectangle", [24, 15, 25, 28], "metal", "metal-light", "metal-dark")
    ic.layer("rectangle", [7, 27, 25, 29], "metal", "metal-light", "metal-dark")
    ic.layer("rectangle", [25, 21, 30, 23], "metal-dark", "metal", "asphalt")                         # kẹp vào xe
    # lò xo giảm sóc
    ic.px([(10, 29), (12, 29), (14, 29), (16, 29), (18, 29), (20, 29), (22, 29)], "metal-light")
    return ic.done()


def gps():
    ic = Icon()
    ic.layer("rectangle", [8, 2, 23, 29], "asphalt", "asphalt-light", "asphalt-deep")                 # thân điện thoại
    ic.layer("rectangle", [10, 5, 21, 25], "leaf-light", None, None, shade=False)                       # màn hình bản đồ
    for y in range(5, 26):
        for x in range(10, 22):
            if (x - 10) % 6 in (3, 4) or (y - 5) % 7 in (4, 5):
                ic.px([(x, y)], "paint-line")
    ic.px([(x, 10) for x in range(10, 22)], "wall-yellow")                                             # đường chính
    ic.line([(12, 22), (12, 16), (19, 16), (19, 10)], "teal", 1)                                       # tuyến đường
    ic.layer("ellipse", [16, 5, 22, 11], "red", "red-light", "red-dark")                               # ghim điểm đến
    ic.layer("polygon", [(17, 9), (21, 9), (19, 13)], "red", None, "red-dark")
    ic.px([(19, 7), (19, 8), (18, 8)], "white")
    ic.px([(14, 27), (15, 27), (16, 27), (17, 27)], "asphalt-light")                                   # nút home
    ic.px([(15, 3), (16, 3)], "asphalt-deep")
    return ic.done()


def raincoat():
    ic = Icon()
    ic.layer("polygon", [(16, 2), (22, 5), (23, 10), (29, 26), (25, 29), (7, 29), (3, 26), (9, 10), (10, 5)],
             "blue", "glass", "blue-dark")                                                             # áo mưa cánh dơi
    ic.layer("ellipse", [11, 4, 21, 13], "blue-dark", None, "blue-deep")                               # mũ trùm (lòng mũ)
    ic.layer("ellipse", [13, 6, 19, 12], "blue-deep", None, None, shade=False)
    ic.layer("rectangle", [15, 13, 16, 28], "blue-dark", None, None, shade=False)                       # đường giữa
    ic.px([(14, 16), (14, 20), (14, 24)], "white")                                                     # cúc
    ic.px([(6, 25), (7, 25), (25, 25), (26, 25)], "blue-dark")                                         # nếp gấp
    ic.px([(10, 14), (10, 15), (9, 17), (9, 18), (8, 20)], "glass")
    return ic.done()


def helmet():
    ic = Icon()
    ic.layer("ellipse", [4, 6, 28, 30], "red", "red-light", "red-dark")                               # vỏ nón
    ic.layer("rectangle", [3, 19, 29, 30], "", None, None, shade=False) if False else None
    p = ic.im.load()
    for y in range(20, 32):                                                                            # cắt nửa dưới
        for x in range(32):
            p[x, y] = CLEAR
    ic.layer("rectangle", [3, 18, 29, 20], "red-dark", "red", "red-dark")                             # vành nón
    ic.layer("polygon", [(17, 13), (29, 15), (29, 19), (17, 18)], "glass", "white", "blue")           # kính chắn
    ic.px([(8, 9), (9, 8), (10, 8), (11, 7), (12, 7)], "white")                                       # bóng sáng
    ic.layer("rectangle", [6, 21, 7, 27], "asphalt", None, "asphalt-deep")                            # quai
    ic.layer("rectangle", [6, 26, 11, 27], "asphalt", None, "asphalt-deep")
    ic.px([(10, 25), (11, 25), (10, 28), (11, 28)], "metal")                                          # khoá quai
    ic.px([(13, 11), (14, 11), (15, 11), (16, 11)], "wall-yellow")                                    # sọc phản quang
    return ic.done()


def che32():
    ic = Icon()
    ic.layer("polygon", [(9, 7), (23, 7), (21, 29), (11, 29)], "glass", "white", "blue")              # ly nhựa
    layers = [(8, 11, "white"), (12, 16, "leaf-light"), (17, 21, "brick"), (22, 25, "wall-yellow"), (26, 28, "glass")]
    for y0, y1, col in layers:
        for y in range(y0, y1 + 1):
            x0 = 9 + (y - 7) * 2 // 22 + 1
            x1 = 23 - (y - 7) * 2 // 22 - 2
            ic.px([(x, y) for x in range(x0, x1 + 1)], col)
    ic.px([(12, 13), (16, 14), (19, 12), (14, 15)], "leaf")                                            # thạch
    ic.px([(12, 18), (15, 19), (18, 18), (13, 20), (17, 20), (19, 21)], "brick-dark")                  # đậu đỏ
    ic.px([(13, 23), (17, 24), (19, 22)], "wall-yellow-dark")
    ic.px([(10, 8 + k) for k in range(18)], "white")                                                   # bóng ly
    ic.layer("rectangle", [8, 5, 24, 7], "white", "white", "concrete-light")                           # nắp
    ic.line([(17, 5), (22, 0)], "leaf", 2)                                                             # ống hút
    return ic.done()


# ---------- trà sữa 16px vẽ tay (bản thu nhỏ bị lem nắp) ----------
TEA16 = [
    "..........r.....",
    ".........r......",
    "...######r###...",
    "...#wwwwwwwww#..",
    "...#lllllllll#..",
    "....#gYyyyyyd#..",
    "....#gyyyyyyd#..",
    "....#Yyyyyyyd#..",
    ".....#yyyyyd#...",
    ".....#ypyypd#...",
    ".....#pyypyd#...",
    ".....#ypypyd#...",
    "......#pyyp#....",
    "......######....",
    "................",
    "................",
]
TEA_COL = {"#": "outline", "r": "red", "w": "white", "l": "concrete-light", "g": "wall-yellow-light",
           "Y": "wall-yellow", "y": "wall-yellow-dark", "d": "skin-mid", "p": "hair"}


def tea16():
    im = Image.new("RGBA", (16, 16), CLEAR)
    for y, row in enumerate(TEA16):
        for x, ch in enumerate(row):
            if ch in TEA_COL:
                im.putpixel((x, y), C(TEA_COL[ch]))
    return outline(im)


# ---------- 32 -> 16 ----------
def shrink(im):
    src = im.load()
    out = Image.new("RGBA", (16, 16), CLEAR)
    p = out.load()
    for y in range(16):
        for x in range(16):
            cols = [src[2 * x + i, 2 * y + j] for i in range(2) for j in range(2)]
            solid = [c for c in cols if c[3]]
            if len(solid) < 2:
                continue
            inner = [c for c in solid if c != OUTLINE]
            p[x, y] = Counter(inner or solid).most_common(1)[0][0]
    # bỏ viền cũ ở mép, vẽ lại viền mới
    q = out.load()
    for y in range(16):
        for x in range(16):
            if q[x, y] == OUTLINE:
                nb = [q[nx, ny] for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)) if 0 <= nx < 16 and 0 <= ny < 16]
                if any(c[3] == 0 for c in nb) or len(nb) < 4:
                    q[x, y] = CLEAR
    return outline(out)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    pal = {tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)) for h in PAL.values()}

    def check(im, name):
        bad = sum(1 for c in im.getdata() if c[3] not in (0, 255) or (c[3] and c[:3] not in pal))
        assert bad == 0, (name, bad)

    ups = {"thermal_box": thermal_box(), "spill_rack": spill_rack(), "gps": gps(), "raincoat": raincoat(), "helmet": helmet()}
    sheet = Image.new("RGBA", (32 * len(ups), 32), CLEAR)
    meta = {}
    for i, (n, im) in enumerate(ups.items()):
        check(im, n)
        sheet.alpha_composite(im, (i * 32, 0))
        meta[n] = [i * 32, 0, 32, 32]
    sheet.save(OUT / "upgrade-icons.png")
    (OUT / "upgrade-icons.json").write_text(json.dumps(
        {"size": 32, "icons": meta, "_doc": "Icon shop nâng cấp (PLAN: thùng giữ nhiệt, giá chống đổ, GPS xịn, áo mưa, nón). Vẽ bằng code: src/make_icons.py."},
        ensure_ascii=False, indent=2), encoding="utf-8")

    # bộ 32 px: bản đã duyệt + che
    c32 = Image.open(FINAL / "icons/cargo-icons-32.png").convert("RGBA")
    m32 = json.loads((FINAL / "icons/cargo-icons-32.json").read_text(encoding="utf-8"))
    names = [n for n in m32["icons"] if n != "che"]
    che = che32()
    check(che, "che32")
    new32 = Image.new("RGBA", (32 * (len(names) + 1), 32), CLEAR)
    new32.alpha_composite(c32.crop((0, 0, 32 * len(names), 32)))
    new32.alpha_composite(che, (32 * len(names), 0))
    m32["icons"] = {n: [i * 32, 0, 32, 32] for i, n in enumerate(names + ["che"])}
    m32["_doc"] = m32["_doc"].replace(" Chưa có icon 'che'.", "") + " `che` vẽ bằng code (src/make_icons.py)."
    new32.save(OUT / "cargo-icons-32.png")
    (OUT / "cargo-icons-32.json").write_text(json.dumps(m32, ensure_ascii=False, indent=2), encoding="utf-8")

    # bộ 16 px
    sign = Image.open(FINAL / "ui/sign-icons.png").convert("RGBA")
    s16 = Image.new("RGBA", (16 * (len(names) + 1), 16), CLEAR)
    # món nào đã có icon biển 16px (vẽ tay, đã duyệt) thì dùng lại; còn lại thu nhỏ từ bản 32px
    SIGN_COL = {"com_tam": 0, "soup": 1, "che": 2, "cake": 3, "pizza_stack": 4, "medicine": 5, "sealed_box": 6, "flowers": 7}
    for i, n in enumerate(names + ["che"]):
        if n == "bubble_tea":
            small = tea16()
        elif n in SIGN_COL:
            small = sign.crop((SIGN_COL[n] * 16, 0, SIGN_COL[n] * 16 + 16, 16))
        else:
            small = shrink(new32.crop((i * 32, 0, i * 32 + 32, 32)))
        check(small, n + "16")
        s16.alpha_composite(small, (i * 16, 0))
    s16.save(OUT / "cargo-icons-16.png")
    (OUT / "cargo-icons-16.json").write_text(json.dumps(
        {"size": 16, "icons": {n: [i * 16, 0, 16, 16] for i, n in enumerate(names + ["che"])},
         "_doc": "Icon hàng 16x16 cho HUD và thẻ đơn nhỏ. 8 món dùng lại icon biển đã duyệt (ui/sign-icons.png); bubble_tea và live_chicken thu nhỏ từ bộ 32px (src/make_icons.py)."},
        ensure_ascii=False, indent=2), encoding="utf-8")

    pv = Image.new("RGBA", (max(sheet.width, new32.width) + 8, 32 * 2 + 16 * 2 + 20), (69, 67, 77, 255))
    pv.alpha_composite(sheet, (4, 4))
    pv.alpha_composite(new32, (4, 40))
    pv.alpha_composite(s16, (4, 76))
    pv.alpha_composite(s16.resize((s16.width * 2, 32), Image.NEAREST), (4, 96)) if False else None
    pv.resize((pv.width * 6, pv.height * 6), Image.NEAREST).save(OUT / "preview_x6.png")
    print("ok", sheet.size, new32.size, s16.size)


if __name__ == "__main__":
    main()

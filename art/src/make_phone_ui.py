"""Vẽ bằng code: khung điện thoại, bộ giao diện app "Giao Lẹ" và màn tổng kết cuối ngày (giai đoạn 2).

Chạy:  python art/src/make_phone_ui.py
Xuất (art/work/ui/):
  phone-frame.png + .json   khung điện thoại 160 x 272, màn hình để trống (engine vẽ giao diện vào ô `screen`)
  ui-kit.png + ui-kit.json  các mảnh 9-slice: thẻ, thẻ đơn (sọc cam / teal), nút, huy hiệu phím, nhãn, tab,
                            bong bóng tin nhắn, khung tổng kết. json ghi vùng cắt và lề 9-slice của từng mảnh.
  mock-phone-offers.png, mock-phone-chat.png, mock-day-summary.png, mock-screen.png   ảnh ghép xem thử (KHÔNG dùng trong game)

Chữ: font Fusion Pixel 10px (chữ thường) và 12px (tiêu đề) ở art/fonts/ (OFL, đủ dấu tiếng Việt).
Engine vẽ chữ lúc chạy, ảnh trong ui-kit không có chữ. Ảnh mock chỉ để duyệt bố cục.
"""
import json
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "art/work/ui"
PAL = json.loads((ROOT / "art/palette.json").read_text(encoding="utf-8"))["colors"]
F10 = ImageFont.truetype(str(ROOT / "art/fonts/fusion-pixel-10px-proportional-latin.ttf"), 10)
F12 = ImageFont.truetype(str(ROOT / "art/fonts/fusion-pixel-12px-proportional-latin.ttf"), 12)


def C(name):
    h = PAL[name]
    return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)) + (255,)


# màu giao diện
SCREEN = C("paint-line")      # nền màn hình
CARD = C("white")
CARD_EDGE = C("concrete-light")
INK = C("outline")
MUTED = C("concrete")
TEAL, TEAL_D, TEAL_L = C("teal"), C("teal-dark"), C("teal-light")
ORANGE = C("orange")


# ---------- công cụ ----------
def rrect(im, x, y, w, h, r, fill, edge=None, shadow=None):
    """Hình chữ nhật bo góc kiểu pixel (góc cắt theo bậc), viền 1px, bóng 1px phía dưới."""
    p = im.load()
    cut = {0: 0, 1: 1, 2: 1, 3: 2, 4: 2}.get(r, r // 2)
    steps = [r - int((r * r - (r - k - 0.5) ** 2) ** 0.5 + 0.5) if r else 0 for k in range(r)] if r > 2 else [cut] * r

    def inside(xx, yy):
        for k, s in enumerate(steps):
            if yy == k or yy == h - 1 - k:
                return s <= xx <= w - 1 - s
        return 0 <= xx < w and 0 <= yy < h

    for yy in range(h + (1 if shadow else 0)):
        for xx in range(w):
            X, Y = x + xx, y + yy
            if not (0 <= X < im.width and 0 <= Y < im.height):
                continue
            if inside(xx, yy):
                border = edge and not (inside(xx - 1, yy) and inside(xx + 1, yy) and inside(xx, yy - 1) and inside(xx, yy + 1))
                p[X, Y] = edge if border else fill
            elif shadow and inside(xx, yy - 1):
                p[X, Y] = shadow


def text(im, xy, s, font, col, anchor="la"):
    """Vẽ chữ pixel sắc nét: render đen trắng rồi tô đúng một màu palette."""
    mask = Image.new("L", im.size, 0)
    ImageDraw.Draw(mask).text(xy, s, font=font, fill=255, anchor=anchor)
    mask = mask.point(lambda v: 255 if v > 127 else 0)
    im.paste(Image.new("RGBA", im.size, col), (0, 0), mask)
    return ImageDraw.Draw(mask).textlength(s, font=font)


def tw(s, font):
    return int(ImageDraw.Draw(Image.new("L", (1, 1))).textlength(s, font=font))


# ---------- khung điện thoại ----------
PW, PH = 160, 272
SCR = (8, 18, 144, 236)  # x, y, w, h của màn hình trong khung


def phone_frame():
    im = Image.new("RGBA", (PW, PH), (0, 0, 0, 0))
    rrect(im, 0, 0, PW, PH, 12, C("asphalt-deep"), INK)
    rrect(im, 2, 2, PW - 4, PH - 4, 10, C("asphalt"), None)
    rrect(im, 3, 3, PW - 6, PH - 6, 9, C("asphalt-deep"), None)
    p = im.load()
    for y in range(4, PH // 2):  # mép sáng bên trái (ánh sáng trên-trái)
        p[3, y] = C("asphalt-light")
    for x in range(14, PW // 2):
        p[x, 3] = C("asphalt-light")
    x, y, w, h = SCR
    rrect(im, x - 1, y - 1, w + 2, h + 2, 3, INK, None)
    for yy in range(y, y + h):
        for xx in range(x, x + w):
            p[xx, yy] = (0, 0, 0, 0)
    rrect(im, PW // 2 - 12, 8, 24, 4, 2, INK, None)                # loa
    p[PW // 2 + 18, 9] = C("metal"); p[PW // 2 + 18, 10] = C("asphalt-light")  # camera
    rrect(im, PW // 2 - 18, PH - 11, 36, 4, 2, C("asphalt-light"), None)  # thanh home
    for yy in (60, 84):  # nút cạnh
        for k in range(14):
            p[PW - 1, yy + k] = C("asphalt-light")
    return im


# ---------- bộ giao diện 9-slice ----------
def ui_kit():
    pieces = {}
    kit = Image.new("RGBA", (128, 96), (0, 0, 0, 0))
    cur = [0, 0, 0]  # x, y, chiều cao hàng

    def add(name, w, h, draw, margins, doc):
        if cur[0] + w > kit.width:
            cur[0], cur[1], cur[2] = 0, cur[1] + cur[2] + 2, 0
        x, y = cur[0], cur[1]
        tile = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        draw(tile)
        kit.alpha_composite(tile, (x, y))
        pieces[name] = {"rect": [x, y, w, h], "nine_slice": margins, "_doc": doc}
        cur[0] += w + 2
        cur[2] = max(cur[2], h)

    add("card", 16, 16, lambda t: rrect(t, 0, 0, 16, 15, 3, CARD, CARD_EDGE, CARD_EDGE), [4, 4, 4, 5],
        "Thẻ trắng: đơn, mục cài đặt. Bóng 1px dưới đáy.")
    for nm, col in (("order-pickup", ORANGE), ("order-deliver", TEAL)):
        def d(t, col=col):
            rrect(t, 0, 0, 16, 15, 3, CARD, CARD_EDGE, CARD_EDGE)
            for yy in range(2, 12):
                t.putpixel((1, yy), col); t.putpixel((2, yy), col)
        add(nm, 16, 16, d, [5, 4, 4, 5], "Thẻ đơn đang chạy. Sọc cam = đang tới quán lấy, sọc teal = đang đi giao.")
    for nm, f, e, sh in (("button", TEAL, TEAL_D, TEAL_D), ("button-pressed", TEAL_D, TEAL_D, None),
                         ("button-off", CARD_EDGE, MUTED, MUTED), ("button-alt", CARD, CARD_EDGE, CARD_EDGE)):
        def d(t, f=f, e=e, sh=sh):
            rrect(t, 0, 1 if sh is None else 0, 16, 15, 3, f, e, sh)
            if f == TEAL:
                for xx in range(3, 13):
                    t.putpixel((xx, 1), TEAL_L)
        add(nm, 16, 16, d, [4, 4, 4, 5], "Nút. Chữ trắng trên nút teal; nút nhấn tụt 1px, không bóng.")
    add("key-badge", 14, 14, lambda t: rrect(t, 0, 0, 14, 13, 3, TEAL, TEAL_D, TEAL_D), [4, 4, 4, 5],
        "Ô số phím tắt 1/2/3 ở đầu thẻ đơn mới. Chữ số trắng 10px.")
    add("tag", 10, 10, lambda t: rrect(t, 0, 0, 10, 10, 2, ORANGE, C("brick"), None), [3, 3, 3, 3],
        "Nhãn nhỏ: 'giờ cao điểm', 'dễ đổ'. Chữ trắng.")
    add("header", 16, 18, lambda t: rrect(t, 0, 0, 16, 18, 3, TEAL, TEAL_D, None), [4, 4, 4, 4],
        "Thanh đầu app Giao Lẹ (teal: chỉ dùng cho app của người chơi).")
    add("tab-on", 12, 12, lambda t: rrect(t, 0, 0, 12, 12, 2, TEAL, TEAL_D, None), [3, 3, 3, 3], "Tab đang chọn.")
    add("tab-off", 12, 12, lambda t: rrect(t, 0, 0, 12, 12, 2, SCREEN, CARD_EDGE, None), [3, 3, 3, 3], "Tab thường.")

    def bubble(t, fill, edge, left):
        rrect(t, 0, 0, 16, 14, 4, fill, edge, None)
        tx = 2 if left else 12
        for k, row in enumerate(((tx, tx + 2), (tx + (0 if left else 1), tx + (1 if left else 2)))):
            for xx in range(row[0], row[1] + 1):
                t.putpixel((xx, 13 + k), edge if k == 1 or xx in row else fill)
    add("bubble-in", 16, 16, lambda t: bubble(t, CARD, CARD_EDGE, True), [5, 5, 5, 6],
        "Tin nhắn khách gửi tới (trái). Đuôi ở góc dưới trái.")
    add("bubble-out", 16, 16, lambda t: bubble(t, TEAL, TEAL_D, False), [5, 5, 5, 6],
        "Tin nhắn shipper gửi (phải), chữ trắng.")
    add("panel", 24, 24, lambda t: rrect(t, 0, 0, 24, 22, 5, C("white"), INK, C("asphalt")), [7, 7, 7, 8],
        "Bảng lớn giữa màn hình: tổng kết ngày, hội thoại, tạm dừng. Viền đen, bóng 2px.")
    add("row-line", 8, 1, lambda t: [t.putpixel((xx, 0), CARD_EDGE) for xx in range(8)], [0, 0, 0, 0],
        "Đường kẻ giữa các dòng bảng, kéo dài theo chiều ngang.")
    used_h = cur[1] + cur[2]
    return kit.crop((0, 0, kit.width, used_h)), pieces


# ---------- vẽ 9-slice lúc ghép mock (engine làm y như vậy) ----------
def nine(kit, piece, w, h):
    x0, y0, pw, ph = piece["rect"]
    l, t, r, b = piece["nine_slice"]
    src = kit.crop((x0, y0, x0 + pw, y0 + ph))
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    xs = [(0, l, 0, l), (l, pw - r, l, w - r), (pw - r, pw, w - r, w)]
    ys = [(0, t, 0, t), (t, ph - b, t, h - b), (ph - b, ph, h - b, h)]
    for sx0, sx1, dx0, dx1 in xs:
        for sy0, sy1, dy0, dy1 in ys:
            if sx1 > sx0 and sy1 > sy0 and dx1 > dx0 and dy1 > dy0:
                part = src.crop((sx0, sy0, sx1, sy1)).resize((dx1 - dx0, dy1 - dy0), Image.NEAREST)
                out.alpha_composite(part, (dx0, dy0))
    return out


def mock_offers(kit, P, frame, icons):
    x0, y0, w, h = SCR
    scr = Image.new("RGBA", (w, h), SCREEN)
    text(scr, (4, 1), "08:15", F10, INK)
    text(scr, (w - 4, 1), "82%", F10, INK, "ra")
    scr.alpha_composite(nine(kit, P["header"], w - 6, 18), (3, 12))
    text(scr, (8, 15), "Giao Lẹ", F12, CARD)
    text(scr, (w - 9, 16), "1.250k", F10, C("wall-yellow-light"), "ra")
    y = 33
    text(scr, (4, y), "Đơn mới", F10, MUTED); y += 12
    offers = [("Trà sữa Mây", "1,2 km · 35k", "dễ đổ"), ("Cơm tấm Cô Sáu", "2,5 km · 48k", "cao điểm"),
              ("Hoa tươi Lan", "0,8 km · 30k", None)]
    for i, (name, sub, tag) in enumerate(offers):
        scr.alpha_composite(nine(kit, P["card"], w - 6, 30), (3, y))
        scr.alpha_composite(nine(kit, P["key-badge"], 14, 14), (7, y + 7))
        text(scr, (14, y + 8), str(i + 1), F10, CARD, "ma")
        text(scr, (26, y + 3), name, F10, INK)
        text(scr, (26, y + 15), sub, F10, MUTED)
        if tag:
            tg = tw(tag, F10) + 6
            scr.alpha_composite(nine(kit, P["tag"], tg, 13), (w - 7 - tg, y + 14))
            text(scr, (w - 7 - tg + 3, y + 14), tag, F10, CARD)
        y += 32
    y += 2
    text(scr, (4, y), "Đang chạy (1/2)", F10, MUTED); y += 12
    scr.alpha_composite(nine(kit, P["order-deliver"], w - 6, 40), (3, y))
    text(scr, (9, y + 3), "Pizza Xóm · 52k", F10, INK)
    text(scr, (w - 8, y + 3), "3:40", F10, TEAL_D, "ra")
    text(scr, (9, y + 15), "Giao tới: Hẻm 42 Trần Huy", F10, MUTED)
    bar = nine(kit, {"rect": icons["bar"], "nine_slice": [3, 3, 3, 3]}, w - 18, 6)
    scr.alpha_composite(bar, (9, y + 29))
    fill = int((w - 24) * 0.62)
    for xx in range(fill):
        for yy in range(2):
            scr.putpixel((12 + xx, y + 31 + yy), TEAL)
    y += 44
    for i, (lab, on) in enumerate((("Đơn", True), ("Nhắn", False), ("Ví", False))):
        tx = 3 + i * ((w - 6) // 3)
        tws = (w - 6) // 3 - 2
        scr.alpha_composite(nine(kit, P["tab-on" if on else "tab-off"], tws, 16), (tx, h - 19))
        text(scr, (tx + tws // 2, h - 17), lab, F10, CARD if on else MUTED, "ma")
    full = Image.new("RGBA", (PW, PH), (0, 0, 0, 0))
    full.alpha_composite(scr, (x0, y0))
    full.alpha_composite(frame)
    return full


def wrap(s, font, width):
    lines, cur = [], ""
    for wd in s.split():
        t = (cur + " " + wd).strip()
        if tw(t, font) <= width:
            cur = t
        else:
            lines.append(cur)
            cur = wd
    return lines + [cur]


def mock_chat(kit, P, frame):
    x0, y0, w, h = SCR
    scr = Image.new("RGBA", (w, h), SCREEN)
    text(scr, (4, 1), "08:21", F10, INK)
    scr.alpha_composite(nine(kit, P["header"], w - 6, 18), (3, 12))
    text(scr, (8, 15), "Chị Thảo · Q.3", F12, CARD)
    msgs = [(True, "Em ơi tới đâu rồi? Chị đói quá trời luôn á"),
            (False, "Dạ em tới đầu hẻm rồi chị"),
            (True, "Nhà chị cổng xanh, có con chó, đừng sợ nó hiền lắm"),
            (False, "Dạ ok chị")]
    y = 36
    for inc, m in msgs:
        lines = wrap(m, F10, 92)
        bw = max(tw(l, F10) for l in lines) + 12
        bh = len(lines) * 11 + 7
        bx = 4 if inc else w - 4 - bw
        scr.alpha_composite(nine(kit, P["bubble-in" if inc else "bubble-out"], bw, bh + 2), (bx, y))
        for k, l in enumerate(lines):
            text(scr, (bx + 6, y + 3 + k * 11), l, F10, INK if inc else CARD)
        y += bh + 6
    scr.alpha_composite(nine(kit, P["card"], w - 6, 18), (3, h - 21))
    text(scr, (9, h - 18), "Nhắn tin…", F10, CARD_EDGE)
    full = Image.new("RGBA", (PW, PH), (0, 0, 0, 0))
    full.alpha_composite(scr, (x0, y0))
    full.alpha_composite(frame)
    return full


def mock_summary(kit, P, icons_img):
    W, H = 224, 200
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    im.alpha_composite(nine(kit, P["panel"], W, H))
    text(im, (W // 2, 8), "Hết ca · Ngày 3", F12, INK, "ma")
    text(im, (W // 2, 23), "Bến Mới · 14 đơn · 4,5 ★", F10, MUTED, "ma")
    rows = [("Tiền đơn", "+612k", INK), ("Tiền tip", "+85k", INK), ("Tiền xăng", "-74k", C("red")),
            ("Phạt vượt đèn đỏ", "-200k", C("red")), ("Hàng hỏng đền", "-30k", C("red"))]
    y = 42
    line = P["row-line"]
    for lab, val, col in rows:
        text(im, (14, y), lab, F10, INK)
        text(im, (W - 14, y), val, F10, col, "ra")
        im.alpha_composite(nine(kit, line, W - 28, 1), (14, y + 13))
        y += 17
    y += 2
    note = icons_img.crop((0, 0, 8, 8))
    im.alpha_composite(note, (14, y + 2))
    text(im, (26, y), "Còn lại", F12, INK)
    text(im, (W - 14, y), "393k", F12, TEAL_D, "ra")
    y += 22
    bw = 96
    im.alpha_composite(nine(kit, P["button-alt"], bw, 20), (14, H - 32))
    text(im, (14 + bw // 2, H - 28), "Nâng cấp", F10, INK, "ma")
    im.alpha_composite(nine(kit, P["button"], bw, 20), (W - 14 - bw, H - 32))
    text(im, (W - 14 - bw // 2, H - 28), "Ngày mới", F10, CARD, "ma")
    return im


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    pal = {tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)) for h in PAL.values()}
    frame = phone_frame()
    frame.save(OUT / "phone-frame.png")
    (OUT / "phone-frame.json").write_text(json.dumps(
        {"size": [PW, PH], "screen": list(SCR),
         "_doc": "Khung điện thoại. Màn hình (x, y, w, h) trong suốt: engine tô nền paint-line rồi vẽ giao diện vào đó. "
                 "Mở bằng Tab, trượt lên từ đáy màn hình, nằm sát phải (màn 640x360)."}, ensure_ascii=False, indent=2),
        encoding="utf-8")
    kit, pieces = ui_kit()
    kit.save(OUT / "ui-kit.png")
    (OUT / "ui-kit.json").write_text(json.dumps(
        {"pieces": pieces, "fonts": {"body": "art/fonts/fusion-pixel-10px-proportional-latin.ttf (10px)",
                                     "title": "art/fonts/fusion-pixel-12px-proportional-latin.ttf (12px)"},
         "colors": {"screen": "paint-line", "ink": "outline", "muted": "concrete", "money": "teal-dark",
                    "minus": "red", "on-teal": "white"},
         "_doc": "nine_slice = [trái, trên, phải, dưới] px giữ nguyên khi kéo giãn. Chữ do engine vẽ."},
        ensure_ascii=False, indent=2), encoding="utf-8")
    for im in (frame, kit):
        assert all(p[3] in (0, 255) and (not p[3] or p[:3] in pal) for p in im.getdata())
    hud = Image.open(ROOT / "art/final/ui/hud-icons.png").convert("RGBA")
    bar_img = Image.open(ROOT / "art/final/ui/bar-frame.png").convert("RGBA")
    big = Image.new("RGBA", (kit.width + bar_img.width + 2, max(kit.height, bar_img.height)), (0, 0, 0, 0))
    big.alpha_composite(kit)
    big.alpha_composite(bar_img, (kit.width + 2, 0))
    icons = {"bar": [kit.width + 2, 0, bar_img.width, bar_img.height]}
    m1 = mock_offers(big, pieces, frame, icons)
    m2 = mock_chat(big, pieces, frame)
    m3 = mock_summary(big, pieces, hud)
    for nm, im in (("mock-phone-offers", m1), ("mock-phone-chat", m2), ("mock-day-summary", m3)):
        im.save(OUT / f"{nm}.png")
    # ghép trên cảnh mẫu 640x360 để xem tỉ lệ thật
    scene = Image.open(ROOT / "art/work/scene-sample.png").convert("RGBA")
    a = scene.copy()
    a.alpha_composite(m1, (640 - PW - 8, 360 - PH + 0))
    b = scene.copy()
    dim = Image.new("RGBA", scene.size, (31, 26, 36, 0))
    b.alpha_composite(m3, ((640 - m3.width) // 2, (360 - m3.height) // 2))
    sheet = Image.new("RGBA", (640 * 2 + 8, 360), (0, 0, 0, 255))
    sheet.alpha_composite(a, (0, 0)); sheet.alpha_composite(b, (648, 0))
    sheet.save(OUT / "mock-screen.png")
    z = Image.new("RGBA", (PW * 2 + m3.width + 24, PH + 8), (69, 67, 77, 255))
    z.alpha_composite(m1, (4, 4)); z.alpha_composite(m2, (PW + 12, 4)); z.alpha_composite(m3, (PW * 2 + 20, 4))
    z.resize((z.width * 3, z.height * 3), Image.NEAREST).save(OUT / "mock-zoom_x3.png")
    print("ok", kit.size, len(pieces))


if __name__ == "__main__":
    main()

"""Phòng trọ v4: dựng bằng bộ LimeZu Modern Interiors (F:/moderninteriors-win, đã mua; credit LimeZu ở màn hình chính).
Phòng nhìn từ trên kiểu LimeZu: tường sau thẳng (Room_Builder_Walls), sàn gạch bông (Room_Builder_Floors),
viền tường hai bên / phía trước là mép tường trắng, lối ra là khe cửa giữa tường trước có thảm chùi chân.
Ảnh 1x 213x120 (HomeScene phóng 2 lần). Toạ độ logic 640x360 = 1x * 3: giữ khớp với Home.cs và Town.Furn.
Ra:  art/final/props/home-room2.png              nền phòng (chiếu, bếp, cửa sổ nướng sẵn; kính cửa sổ tô màu Night để game đổi màu trời)
     art/final/props/room2-<id>.png               đồ mua thêm (Town.DrawRoom2 dán đáy-giữa tại (x/3, y/3))
Chạy: python -X utf8 art/src/make_home_room_limezu.py"""
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
LZ = Path("F:/moderninteriors-win/1_Interiors/16x16")
SING = LZ / "Theme_Sorter_Singles"
OUT = ROOT / "art/final/props"
AW, AH = 213, 120
X0, X1 = 10, 202          # sàn: trái, phải
TOP, WB, FB = 5, 40, 112  # mép trên tường, chân tường (= mép trên sàn), mép dưới sàn
GAP = (96, 128)           # khe cửa ở tường trước
NIGHT = (15, 20, 55, 255)  # Pal.Night: kính cửa sổ
INK = (58, 58, 80, 255)    # nét viền LimeZu
CAP = (247, 247, 247, 255)

DIRS = {"bed": "4_Bedroom_Singles/Bedroom_Singles_%d.png", "kit": "12_Kitchen_Singles/Kitchen_Singles_%d.png",
        "liv": "2_Living_Room_Singles/Living_Room_Singles_%d.png", "jp": "20_Japanese_Interiors_Singles/Japanese_Interiors_Singles_%d.png",
        "base": "14_Basement_Singles/Basement_Singles_%d.png"}


def single(kind, n):
    im = Image.open(SING / (DIRS[kind] % n)).convert("RGBA")
    return im.crop(im.getbbox())


GEN = Image.open(LZ / "Theme_Sorter/1_Generic_16x16.png").convert("RGBA")


def gen(box):
    im = GEN.crop(box)
    return im.crop(im.getbbox())


room = Image.new("RGBA", (AW, AH), (31, 26, 36, 255))

# ---------- tường sau: Room_Builder_Walls hàng 9 (vàng kem, chân tường nâu), kéo cao thêm cho vừa cửa sổ ----------
walls = Image.open(LZ / "Room_Builder_subfiles/Room_Builder_Walls_16x16.png").convert("RGBA")
strip = walls.crop((8, 9 * 32, 24, 10 * 32))  # 16x32: nét + mép trắng + thân tường + chân tường
H = WB - TOP
extra = H - 32
rows = [strip.crop((0, y, 16, y + 1)) for y in range(32)]
seq = list(range(0, 18)) + [17] * extra + list(range(18, 32))  # nhân hàng 17 (thân tường trơn)
col = Image.new("RGBA", (16, H))
for j, y in enumerate(seq):
    col.paste(rows[y], (0, j))
wall = Image.new("RGBA", (X1 - X0 + 32, H))
for x in range(0, wall.width, 16):
    wall.paste(col, (x, 0))
room.alpha_composite(wall.crop((10, 0, 10 + X1 - X0 + 12, H)), (X0 - 6, TOP))

# ---------- sàn gạch bông: Room_Builder_Floors cột 1 hàng 3 (khối 48x32 lặp) ----------
floors = Image.open(LZ / "Room_Builder_subfiles/Room_Builder_Floors_16x16.png").convert("RGBA")
tile = floors.crop((64, 32 + 1 * 32, 112, 32 + 2 * 32))  # gạch men kem (phòng trọ SG)
for y in range(WB, FB, 32):
    for x in range(X0, X1, 48):
        room.paste(tile, (x, y))
d = ImageDraw.Draw(room)
d.rectangle((0, FB, AW - 1, AH - 1), fill=(31, 26, 36, 255))  # khối gạch lặp tràn quá mép dưới
# bóng chân tường
px = room.load()
for y in range(WB, WB + 3):
    for x in range(X0, X1):
        r, g, b, a = px[x, y]
        k = (.72, .82, .9)[y - WB]
        px[x, y] = (int(r * k), int(g * k), int(b * k), 255)

# ---------- mép tường hai bên và phía trước (kiểu LimeZu: dải trắng viền tối) ----------
d.rectangle((X0 - 6, TOP, X0 - 1, FB + 6), fill=CAP, outline=INK)
d.rectangle((X1, TOP, X1 + 5, FB + 6), fill=CAP, outline=INK)
d.rectangle((X0 - 6, FB, GAP[0] - 1, FB + 6), fill=CAP, outline=INK)
d.rectangle((GAP[1], FB, X1 + 5, FB + 6), fill=CAP, outline=INK)
d.rectangle((GAP[0], FB, GAP[1] - 1, AH - 1), fill=(31, 26, 36, 255))  # khe cửa ra hẻm tối
d.line((X0 - 6, TOP, X1 + 5, TOP), fill=INK)


def put(im, cx, bottom, dst=room):
    dst.alpha_composite(im, (int(round(cx - im.width / 2)), int(bottom - im.height)))


# thảm chùi chân ở cửa
mat = gen((148, 169, 172, 187))
put(mat, (GAP[0] + GAP[1]) / 2, FB + 3)

# ---------- cửa sổ: Bedroom 421, kính tô Night ----------
win = Image.new("RGBA", (48, 48))  # Bedroom 421 (rèm trái + kính) + 422 (rèm phải) ghép lại
win.alpha_composite(Image.open(SING / (DIRS["bed"] % 425)).convert("RGBA"), (0, 0))
win.alpha_composite(Image.open(SING / (DIRS["bed"] % 426)).convert("RGBA"), (32, 0))
win = win.crop(win.getbbox())
wp = win.load()
for y in range(win.height):
    for x in range(win.width):
        r, g, b, a = wp[x, y]
        if a and b > r + 25 and b > 150:
            wp[x, y] = NIGHT
WIN_CX, WIN_B = 110, 35
put(win, WIN_CX, WIN_B)
print("Win rect logic:", [(WIN_CX - win.width // 2) * 3, (WIN_B - win.height) * 3, win.width * 3, win.height * 3])

# ---------- chiếu (tatami) + gối, mặc định ----------
BED_CX, BED_B = 31, 78
chieu = single("jp", 2)
pil = Image.new("RGBA", (14, 8))
pd = ImageDraw.Draw(pil)
pd.rounded_rectangle((0, 0, 13, 7), 3, fill=(236, 236, 244, 255), outline=INK)
pd.line((2, 5, 11, 5), fill=(196, 198, 214, 255))
chieu.alpha_composite(pil, (9, 3))
put(chieu, BED_CX, BED_B - 2)

# ---------- góc bếp: tủ bếp gỗ + bếp ga ----------
KB = 52  # đáy tủ bếp
for i, n in enumerate((99, 94)):
    c = single("kit", n)
    room.alpha_composite(c, (154 + i * 16, KB - c.height))
stove = single("kit", 148)
room.alpha_composite(stove, (186, KB + 1 - stove.height))
print("Stove rect logic:", [154 * 3, (KB + 1 - stove.height) * 3, 48 * 3, (stove.height) * 3])

room.convert("RGB").save(OUT / "home-room2.png")


# ---------- đồ mua thêm ----------
def save(name, im):
    im.save(OUT / f"room2-{name}.png")


save("giuong", single("bed", 233))
save("nem", single("jp", 77))
fr = single("kit", 158)
save("fridge", fr)
save("bep-doi", single("kit", 150))
save("tham", single("bed", 386))
save("cay-canh", single("liv", 13))
save("den", single("liv", 46))
# lồng đèn đỏ treo (vẽ code): dây, chóp vàng, thân đỏ bầu, tua vàng
ld_ = Image.new("RGBA", (11, 20))
dd = ImageDraw.Draw(ld_)
dd.line((5, 0, 5, 3), fill=INK)
dd.rectangle((3, 3, 7, 4), fill=(236, 188, 70, 255), outline=INK)
dd.ellipse((0, 4, 10, 14), fill=(214, 60, 52, 255), outline=INK)
dd.line((2, 9, 8, 9), fill=(170, 40, 44, 255))
dd.line((3, 6, 3, 7), fill=(246, 120, 96, 255))
dd.rectangle((3, 14, 7, 15), fill=(236, 188, 70, 255), outline=INK)
dd.line((5, 16, 5, 19), fill=(236, 188, 70, 255))
dd.line((4, 18, 6, 18), fill=(236, 188, 70, 255))
save("long-den", ld_)
save("tranh", gen((5, 218, 26, 231)))
save("poster", gen((34, 219, 62, 232)))

# bàn xếp + 2 ghế đẩu nhựa (đỏ, xanh)
tb = single("kit", 290)
def stool(n):  # ảnh single chỉ là nửa trái ghế đẩu: ghép thêm nửa lật cho đủ 2 chân
    h = single("base", n)
    st = Image.new("RGBA", (h.width * 2, h.height))
    st.alpha_composite(h, (0, 0))
    st.alpha_composite(h.transpose(Image.FLIP_LEFT_RIGHT), (h.width, 0))
    return st


s1, s2 = stool(146), stool(150)
bg = Image.new("RGBA", (tb.width + s1.width + s2.width + 2, max(tb.height, s1.height) + 2))
bg.alpha_composite(s1, (0, bg.height - s1.height))
bg.alpha_composite(s2, (bg.width - s2.width, bg.height - s2.height))
bg.alpha_composite(tb, (s1.width + 1, bg.height - tb.height - 2))
save("ban-ghe", bg)

# quạt đứng (vẽ code theo nét LimeZu)
q = Image.new("RGBA", (13, 25))
qd = ImageDraw.Draw(q)
qd.ellipse((2, 21, 10, 24), fill=(120, 124, 146, 255), outline=INK)
qd.rectangle((5, 10, 7, 22), fill=(176, 182, 200, 255), outline=INK)
qd.ellipse((0, 0, 12, 12), fill=(214, 222, 236, 255), outline=INK)
qd.ellipse((2, 2, 10, 10), fill=(110, 170, 214, 255))
for a, b in (((6, 2), (6, 10)), ((2, 6), (10, 6))):
    qd.line((a, b), fill=(214, 222, 236, 255))
qd.ellipse((5, 5, 7, 7), fill=INK)
save("quat", q)

# thùng xốp đá
bx = Image.new("RGBA", (16, 14))
bd = ImageDraw.Draw(bx)
bd.rectangle((0, 3, 15, 13), fill=(232, 236, 240, 255), outline=INK)
bd.rectangle((0, 0, 15, 4), fill=(250, 250, 252, 255), outline=INK)
bd.line((1, 8, 14, 8), fill=(206, 212, 222, 255))
bd.rectangle((5, 9, 10, 11), fill=(110, 170, 214, 255))
save("box", bx)

# lịch treo tường
lc = Image.new("RGBA", (10, 13))
ld = ImageDraw.Draw(lc)
ld.rectangle((0, 1, 9, 12), fill=(250, 250, 252, 255), outline=INK)
ld.rectangle((0, 1, 9, 4), fill=(214, 70, 70, 255), outline=INK)
ld.point((4, 0), fill=INK)
for yy in (6, 8, 10):
    for xx in (2, 4, 6):
        ld.point((xx, yy), fill=(140, 140, 160, 255))
ld.point((7, 10), fill=(214, 70, 70, 255))
save("lich", lc)

# bản x4 để xem
prev = room.copy()
for name, cx, b in (("giuong", BED_CX, BED_B), ("fridge", 146, KB), ("ban-ghe", 118, 86), ("quat", 82, 56), ("cay-canh", 194, 110),
                    ("den", 54, 64), ("tranh", 36, 30), ("poster", 62, 32), ("lich", 82, 30), ("long-den", 17, 26), ("bep-doi", 194, KB + 1)):
    put(Image.open(OUT / f"room2-{name}.png"), cx, b, prev)
prev.resize((AW * 4, AH * 4), Image.NEAREST).save(ROOT / "art/work/home-room4_x4.png")
print("ok")

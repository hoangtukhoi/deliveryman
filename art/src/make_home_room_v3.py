"""Phòng trọ v3: dựng hẳn bằng code + sprite (không còn dùng ảnh phòng AI cũ).
Tường, sàn gạch bông vẽ theo bảng màu ở px art 1x (213x120, HomeScene phóng 2 lần); chiếu, kệ bếp, móc treo,
cửa sổ, cửa sắt kéo là sprite từ art/raw/props/room-kit_v1.png (art/src/process_items.py -> art/final/props/room3/).
Hình học giữ đúng toạ độ logic HomeScene (640x360) chia 3, nên đi lại / bấm đồ vẫn khớp.
Ra: art/final/props/home-room2.png.  Chạy: python -X utf8 art/src/make_home_room_v3.py"""
import json
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
PAL = json.loads((ROOT / "art/palette.json").read_text(encoding="utf-8"))["colors"]
C = {k: tuple(int(v[i:i + 2], 16) for i in (1, 3, 5)) + (255,) for k, v in PAL.items()}
K = 3
AW, AH = 640 // K, 360 // K
FT, FB, LT, LB, RT, RB = 150 / K, 336 / K, 92 / K, 33 / K, 550 / K, 607 / K
TOP = 4  # mép trên tường

im = Image.new("RGBA", (AW, AH), C["outline"])
d = ImageDraw.Draw(im)

# tường sau: vàng nhạt, vài vệt ố, chân tường sẫm
d.rectangle((LT, TOP, RT, FT), fill=C["wall-yellow-light"])
px = im.load()
for y in range(TOP, int(FT)):
    for x in range(int(LT), int(RT) + 1):
        h = (x * 73856093 ^ y * 19349663) & 0xffff
        if h % 97 == 0 or (y > FT - 10 and h % 23 == 0):
            px[x, y] = C["wall-yellow"]
d.rectangle((LT, FT - 3, RT, FT), fill=C["wall-yellow-dark"])
d.line((LT, TOP, RT, TOP), fill=C["concrete-light"])

# tường hai bên (nhìn xiên): tấm nâu, mép sáng
for side in (-1, 1):
    if side < 0:
        poly = [(LT - 7, TOP), (LT, TOP), (LT, FT), (LB, FB), (LB - 7, FB)]
    else:
        poly = [(RT + 7, TOP), (RT, TOP), (RT, FT), (RB, FB), (RB + 7, FB)]
    d.polygon(poly, fill=C["skin-mid"])
    d.line(poly[1:4], fill=C["skin-dark"])
    d.line((poly[0], poly[1]), fill=C["concrete-light"])

# sàn gạch bông 8x8
TILE = 8


def tile_px(tx, ty):
    if tx == 0 or ty == 0:
        return C["concrete"]
    cx, cy = abs(tx - 4), abs(ty - 4)
    if cx + cy <= 1:
        return C["brick-light"]
    if cx + cy == 2:
        return C["metal"]
    if (tx in (1, 7) and ty in (1, 7)) or (cx + cy == 6 and (tx in (1, 7) or ty in (1, 7))):
        return C["brick-light"]
    return C["concrete-light"] if (tx + ty) % 2 == 0 and cx + cy == 3 else C["paint-line"]


for y in range(int(FT) + 1, int(FB)):
    k = (y - FT) / (FB - FT)
    x0, x1 = LT + (LB - LT) * k, RT + (RB - RT) * k
    for x in range(int(x0) + 1, int(x1)):
        col = tile_px((x - 11) % TILE, (y - int(FT)) % TILE)
        if y - FT < 4:  # bóng chân tường
            col = tuple(int(v * .8) for v in col[:3]) + (255,)
        px[x, y] = col
# mép trước sàn (tường trước nhìn từ trên)
d.rectangle((LB - 7, FB, RB + 7, FB + 3), fill=C["skin-dark"])
d.line((LB - 7, FB, RB + 7, FB), fill=C["skin-mid"])


def paste(name, cx, bottom):
    s = Image.open(ROOT / f"art/final/props/room3/{name}.png").convert("RGBA")
    im.alpha_composite(s, (int(cx - s.width / 2), int(bottom - s.height)))
    return s


# cửa sổ (bỏ khung tường vàng của sprite: chỉ lấy phần trong viền tối)
win = Image.open(ROOT / "art/final/props/room3/window.png").convert("RGBA")
wa = win.load()
for y in range(win.height):
    for x in range(win.width):
        r, g, b, a = wa[x, y]
        if a and (r, g, b, 255) in (C["wall-yellow"], C["wall-yellow-light"], C["wall-yellow-dark"], C["orange-light"], C["orange"]):
            wa[x, y] = (0, 0, 0, 0)
im.alpha_composite(win, (int((281 + 39) / K - win.width / 2), 9))
paste("hooks", 55, 42)                       # móc treo mũ, áo
paste("stove", (462 + 43) / K, (92 + 88) / K)  # kệ bếp: đáy chạm chân tường phải
paste("mat", (58 + 75) / K, (160 + 126) / K)   # chiếu
paste("door", 320 / K, AH)                     # cửa sắt kéo ở tường trước

out = ROOT / "art/final/props/home-room2.png"
im.convert("RGB").save(out)
im.resize((AW * 4, AH * 4), Image.NEAREST).save(ROOT / "art/work/home-room3_x4.png")
print("ok", out)

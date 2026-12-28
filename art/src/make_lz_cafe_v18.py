"""Bản 1.8: nền quán cà phê cho minigame Chụp lén (StealthPhoto), toàn bộ cắt từ LimeZu Modern Interiors (không vẽ tay).
Ra: art/final/props/mini/cafe-room.png (320x180, vẽ phóng x2).  Chạy: python -X utf8 art/src/make_lz_cafe_v18.py"""
import re
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "art/final/props/mini"
MI = Path("F:/moderninteriors-win/1_Interiors/16x16")
RB = MI / "Room_Builder_subfiles"
TS = MI / "Theme_Sorter_Shadowless_Singles"   # bản không bóng: bóng có sẵn vẽ cho sàn sáng, lệch màu với sàn gỗ tối


def load(p):
    return Image.open(p).convert("RGBA")


def crop(im):
    return im.crop(im.getbbox())


def single(theme, prefix, n):
    return crop(load(TS / theme / f"{prefix}_{n}.png"))


def kit(n): return single("12_Kitchen_Singles_Shadowless", "Kitchen_Singles_Shadowless", n)
def liv(n): return single("2_Living_Room_Singles_Shadowless", "Living_Room_Singles_Shadowless", n)


W, H = 320, 180
WALL_ROW, FLOOR = 256, (192, 416)
GAME = ROOT / "art/final"
walls, floors = load(RB / "Room_Builder_Walls_16x16.png"), load(RB / "Room_Builder_Floors_16x16.png")
img = Image.new("RGBA", (W, H), (58, 58, 80, 255))      # trần: màu viền tối của bộ Room Builder
floor = floors.crop((FLOOR[0], FLOOR[1], FLOOR[0] + 48, FLOOR[1] + 32))
for y in range(66, H, 32):
    for x in range(0, W, 48):
        img.alpha_composite(floor, (x, y))
wall = walls.crop((16, WALL_ROW, 32, WALL_ROW + 32))
body = wall.crop((0, 8, 16, 24))                         # thân gạch (bỏ mép trắng đỉnh và chân tường)
for x in range(0, W, 16):
    for y in range(10, 50, 16):
        img.alpha_composite(body, (x, y))
    img.alpha_composite(wall.crop((0, 24, 16, 32)), (x, 58))   # chân tường
    img.paste((58, 58, 80, 255), (x, 8, x + 16, 10))


def put(im, x, bottom, shadow=True):  # đặt theo chân (đáy) như trong game; bóng tự đổ màu nâu tối hợp sàn gỗ
    x0, y0 = int(x - im.width / 2), int(bottom - im.height)
    if shadow:
        sh = Image.new("RGBA", (im.width - 2, 4), (24, 14, 8, 80))
        img.alpha_composite(sh, (x0 + 2, int(bottom) - 2))
    img.alpha_composite(im, (x0, y0))


def game(path):
    return crop(load(GAME / path))


# tường: tranh, đồng hồ, kệ
put(game("props/room-tranh.png"), 150, 46, False)
put(game("props/room2-dong-ho.png"), 246, 80)   # đồng hồ đứng sát tường
put(game("props/room2-tranh.png"), 200, 46, False)
put(game("props/room-tranh.png"), 296, 46, False)
# quầy pha chế bên trái: tủ bếp gỗ + máy pha cà phê
for x in (20, 52, 84):
    put(kit(121 if x != 52 else 122), x, 78)
put(kit(185), 30, 66)
put(kit(186), 76, 66)
put(liv(13), 118, 78)          # cây cao cạnh quầy
put(liv(14), 302, 80)          # cây cau góc phải
put(liv(80), 274, 80)          # đèn cây
# bàn cặp đôi (giữa) và bàn khách bên phải
put(kit(311), 200, 120)
put(kit(309), 282, 140)
put(kit(292), 262, 150); put(kit(292), 302, 150)
# bàn của mình ở tiền cảnh (mép dưới)
put(kit(310), 78, 184)
put(kit(309), 60, 136)
put(kit(292), 40, 146); put(kit(292), 80, 146)
OUT.mkdir(parents=True, exist_ok=True)
img.save(OUT / "cafe-room.png")
print("ok", img.size)

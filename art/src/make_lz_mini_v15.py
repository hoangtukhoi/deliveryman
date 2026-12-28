"""Bản 1.5: hình cho 2 minigame map 5, toàn bộ cắt từ LimeZu (không vẽ tay).
  Thang máy giờ trưa: hành lang mỗi tầng = tường + sàn Room_Builder, cửa thang máy động (3_Animated_objects),
                      đồ văn phòng bộ Conference Hall. Người chờ cơm dùng sẵn sprite người đi đường (anim/ped-*).
  Ném rổ: sân bóng rổ trường học (School Singles, Court_7: rổ ở đầu sân), trái bóng.
Ra: art/final/props/mini/lift-*.png, hoop-*.png.  Chạy: python -X utf8 art/src/make_lz_mini_v15.py"""
import re
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "art/final/props/mini"
ME = Path("F:/modernexteriors-win/Modern_Exteriors_16x16/ME_Theme_Sorter_16x16")
MI = Path("F:/moderninteriors-win")
RB = MI / "1_Interiors/16x16/Room_Builder_subfiles"
CONF = MI / "1_Interiors/16x16/Theme_Sorter_Singles/13_Conference_Hall_Singles"
SCH = ME / "13_School_Singles_16x16"


def load(p):
    return Image.open(p).convert("RGBA")


def crop(im):
    return im.crop(im.getbbox())


def conf(n):
    return crop(load(next(p for p in CONF.glob("*.png") if re.search(rf"_{n}\.png$", p.name))))


# ---------- thang máy ----------
walls, floors = load(RB / "Room_Builder_Walls_16x16.png"), load(RB / "Room_Builder_Floors_16x16.png")
wall = walls.crop((16, 2 * 32, 32, 3 * 32))      # tường xám nhạt văn phòng, cao 2 ô
# mép đỉnh tường (5 hàng trắng) đổi sang màu viền tối của bộ: xếp các tầng chồng lên nhau thì thành sàn bê tông cắt ngang
wall.paste((58, 58, 80, 255), (0, 0, 16, 5))
floor = floors.crop((0, 3 * 32, 48, 4 * 32))      # sàn gạch be
W, H = 304, 56
strip = Image.new("RGBA", (W, H))
for x in range(0, W, 16):
    strip.alpha_composite(wall, (x, 0))
for x in range(0, W, 48):
    strip.alpha_composite(floor.crop((0, 0, 48, H - 32)), (x, 32))
# đồ bày dọc hành lang (cửa thang để trống ở x = 24..56, người đứng chờ ở 64..160)
atm, cooler, ext = conf(41), conf(43), conf(59)
strip.alpha_composite(cooler, (192, 40 - cooler.height + 6))
strip.alpha_composite(atm, (226, 40 - atm.height + 6))
strip.alpha_composite(ext, (282, 34 - ext.height + 8))
strip.save(OUT / "lift-floor.png")
door = load(MI / "3_Animated_objects/16x16/spritesheets/animated_elevator_door_entrance_1.png")
door.save(OUT / "lift-door.png")                 # 14 khung 32x32: đóng -> mở -> đóng
print("lift-floor", strip.size, "lift-door", door.size)
for n in ("Green_Button", "Red_Button"):
    crop(load(ME / f"20_Subway_and_Train_Station_Singles_16x16/ME_Singles_Subway_and_Train_Station_16x16_Elevator_{n}.png")).save(OUT / f"lift-{n.split('_')[0].lower()}.png")

# ---------- ném rổ ----------
court = load(SCH / "ME_Singles_School_16x16_Basketball_Court_7.png")
crop(court).crop((0, 0, court.width, 150)).save(OUT / "hoop-court.png")   # nửa sân có rổ
crop(load(SCH / "ME_Singles_School_16x16_Basketball_Ball_1.png")).save(OUT / "hoop-ball.png")
crop(load(SCH / "ME_Singles_School_16x16_Basketball_Net_1.png")).save(OUT / "hoop-net.png")
print("hoop-court", Image.open(OUT / "hoop-court.png").size)

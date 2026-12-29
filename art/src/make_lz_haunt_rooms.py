"""Bản 1.7: 5 phòng trong Biệt thự ma (Đồi Sương Mù), ghép toàn bộ từ LimeZu Modern Interiors, không vẽ tay.
  tường, sàn: Room_Builder_subfiles (Walls, Floors), vòm cửa: Room_Builder_Arched_Entryways
  đồ đạc: bộ 11_Halloween (quan tài, vạc, kệ sách, nến, mạng nhện, bí ngô, tranh, gương, ma trùm khăn); mèo đen lấy từ meo_moi.py cho giống mèo ngoài phố
  cửa hầm: Haunted_House_Basement_Door (Modern Exteriors, Animated_sheets)
Viền phòng là màu mực tối của bộ LimeZu (58,58,80) tô trơn: chỗ ngoài phòng là bóng tối.
Mỗi phòng 288x152 px (1x), game phóng 2 lần. Ra: art/final/props/haunt/room-<id>.png + rooms.json (khung từng món đồ để bấm, chỗ chặn đi)
Chạy: python -X utf8 art/src/make_lz_haunt_rooms.py"""
import json
from pathlib import Path

from PIL import Image

from meo_moi import khung as meo

ROOT = Path(__file__).resolve().parents[2]
MI = Path("F:/moderninteriors-win/1_Interiors/16x16")
RB = MI / "Room_Builder_subfiles"
HW = Image.open(MI / "Theme_Sorter/11_Halloween_16x16.png").convert("RGBA")
OUT = ROOT / "art/final/props/haunt"
OUT.mkdir(parents=True, exist_ok=True)
INK = (58, 58, 80, 255)
W, H, WT, FT, FB = 288, 152, 8, 40, 144   # tường từ y 8 tới 40, sàn 40..144

walls = Image.open(RB / "Room_Builder_Walls_16x16.png").convert("RGBA")
floors = Image.open(RB / "Room_Builder_Floors_16x16.png").convert("RGBA")
arches = Image.open(RB / "Room_Builder_Arched_Entryways_16x16.png").convert("RGBA")
bdoor = Image.open("F:/modernexteriors-win/Modern_Exteriors_16x16/Animated_16x16/Animated_sheets_16x16/Haunted_House_Basement_Door_16x16.png").convert("RGBA")

P = {
    "coffin-grey": (192, 64, 224, 112), "coffin-white": (224, 64, 256, 112), "cauldron": (32, 96, 64, 128), "cauldron-green": (32, 128, 64, 160),
    "slab": (64, 128, 112, 192), "window": (112, 128, 144, 160), "shelf-jar": (176, 120, 208, 160), "shelf-jar2": (212, 120, 240, 160),
    "sheet-ghost": (224, 164, 240, 196), "sheet-ghost2": (240, 164, 256, 196), "table-long": (0, 208, 56, 248), "mirror": (160, 200, 176, 224),
    "coffin-bed": (228, 212, 256, 252), "tv": (116, 166, 140, 190), "candy": (140, 166, 160, 192),
    "bed": (228, 268, 256, 318), "candles2": (230, 360, 250, 378), "crosses": (192, 438, 240, 456), "rug": (178, 462, 224, 498),
    "skel-coffin": (36, 496, 60, 540), "pumpkin-big": (144, 496, 176, 524), "rug2": (176, 496, 226, 528),
    "paint1": (192, 532, 208, 556), "paint2": (208, 532, 222, 556), "paint3": (224, 532, 242, 556), "shelf-a": (0, 544, 48, 588),
    "shelf-wide": (48, 694, 112, 750), "ladder": (142, 910, 160, 966), "web": (0, 32, 64, 56), "pumpkins": (100, 40, 140, 60),
    "spider": (0, 64, 24, 96), "skull-bones": (0, 96, 32, 128), "garland": (64, 96, 112, 120), "witch-hat": (204, 168, 224, 190),
    "books": (228, 810, 250, 845),
}


def hw(k):
    im = HW.crop(P[k])
    return im.crop(im.getbbox())


def tile_wall(im, wx, wy, x0=WT, x1=W - WT):
    w = walls.crop((wx, wy, wx + 16, wy + 32))
    for x in range(x0, x1, 16):
        im.alpha_composite(w.crop((0, 0, min(16, x1 - x), 32)), (x, WT))


def tile_floor(im, fx, fy):
    f = floors.crop((fx, fy, fx + 48, fy + 32))
    for y in range(FT, FB, 32):
        for x in range(WT, W - WT, 48):
            im.alpha_composite(f.crop((0, 0, min(48, W - WT - x), min(32, FB - y))), (x, y))


def room(wall, floor):
    im = Image.new("RGBA", (W, H), INK)
    tile_floor(im, *floor)
    tile_wall(im, *wall)
    # bóng chân tường: hàng sàn sát tường tối đi
    px = im.load()
    for y in range(FT, FT + 4):
        for x in range(WT, W - WT):
            r, g, b, a = px[x, y]
            k = .72 + (y - FT) * .07
            px[x, y] = (int(r * k), int(g * k), int(b * k), a)
    return im


def gap(im, side, floor):
    """lỗ cửa ở mép phòng: trái / phải (sàn kéo ra tới mép ảnh) hoặc dưới (ra khỏi nhà / lên cầu thang)"""
    f = floors.crop((floor[0], floor[1], floor[0] + 16, floor[1] + 32))
    if side in ("left", "right"):
        x = 0 if side == "left" else W - WT
        im.alpha_composite(f.crop((0, 0, WT, 32)), (x, 96))
    else:
        for x in (128, 144):
            im.alpha_composite(f.crop((0, 0, 16, H - FB)), (x, FB))


def arch(im, k):
    """vòm cửa trên tường sau (khung vòm k = 0..4), trong vòm là bóng tối"""
    a = arches.crop((k * 32, 0, k * 32 + 32, 56))
    a = a.crop(a.getbbox())
    x = W // 2 - a.width // 2
    y = FT - a.height + 2
    for yy in range(max(WT, y + 6), FT):
        for xx in range(x + 5, x + a.width - 5):
            im.putpixel((xx, yy), INK)
    im.alpha_composite(a, (x, max(0, y)))
    return [x, max(0, y), a.width, a.height]


rooms = {}


def put(r, im, key, img, x, bottom, solid=False, name=None):
    """đặt đồ: (x giữa, đáy). Ghi khung để bấm; solid = chặn đi ở phần chân (6 px dưới)"""
    x0, y0 = int(x - img.width / 2), int(bottom - img.height)
    im.alpha_composite(img, (x0, y0))
    r["things"].append({"id": key, "x": x0, "y": y0, "w": img.width, "h": img.height, "solid": 1 if solid else 0})


def save(rid, im, r):
    im.save(OUT / f"room-{rid}.png")
    rooms[rid] = r
    im.resize((W * 2, H * 2), Image.NEAREST).save(ROOT / f"art/work/v17/room-{rid}_x2.png")


# ---------- Sảnh ----------
WALL_PURPLE, WALL_WOOD, WALL_RED, WALL_STONE, WALL_SLATE = (352, 64), (176, 96), (352, 32), (0, 480), (0, 544)
FL_CHECK, FL_WOOD, FL_BRICK, FL_DARK, FL_STONE = (64, 320), (64, 352), (128, 224), (64, 256), (192, 256)

r = {"things": [], "exits": {}}
im = room(WALL_PURPLE, FL_CHECK)
gap(im, "left", FL_CHECK); gap(im, "right", FL_CHECK); gap(im, "down", FL_CHECK)
r["exits"] = {"left": "lib", "right": "kitchen", "down": "out", "up": "bed"}
r["arch"] = arch(im, 0)
put(r, im, "rug", hw("rug2"), 144, 110)
put(r, im, "paint1", hw("paint1"), 60, 32); put(r, im, "paint2", hw("paint2"), 84, 32); put(r, im, "paint3", hw("paint3"), 216, 32)
put(r, im, "web", hw("web"), 40, 24)
put(r, im, "pumpkin", hw("pumpkin-big"), 240, 62, True)
put(r, im, "candles", hw("candles2"), 100, 46)
put(r, im, "candles", hw("candles2"), 188, 46)
put(r, im, "sheet-ghost", hw("sheet-ghost"), 40, 70, True)
put(r, im, "candy", hw("candy"), 254, 136, True)
save("hall", im, r)

# ---------- Thư viện ----------
r = {"things": [], "exits": {"right": "hall"}}
im = room(WALL_WOOD, FL_WOOD)
gap(im, "right", FL_WOOD)
put(r, im, "shelf-1", hw("shelf-wide"), 52, 66, True)
put(r, im, "shelf-2", hw("shelf-a"), 120, 62, True)
put(r, im, "shelf-3", hw("shelf-wide"), 190, 66, True)
put(r, im, "window", hw("window"), 250, 30)
put(r, im, "rug", hw("rug"), 140, 128)
put(r, im, "books", hw("books"), 238, 100, True)
put(r, im, "cat", meo("ma", "ngoi")[0], 100, 122)
put(r, im, "candles", hw("candles2"), 262, 60)
put(r, im, "web", hw("web"), 248, 18)
save("lib", im, r)

# ---------- Bếp ----------
r = {"things": [], "exits": {"left": "hall", "down": "cellar"}}
im = room(WALL_STONE, FL_BRICK)
gap(im, "left", FL_BRICK)
put(r, im, "shelf-jar", hw("shelf-jar"), 60, 52, True)
put(r, im, "shelf-jar2", hw("shelf-jar2"), 96, 52, True)
put(r, im, "window", hw("window"), 150, 30)
put(r, im, "cauldron", hw("cauldron-green"), 200, 84, True)
put(r, im, "cauldron2", hw("cauldron"), 248, 70, True)
put(r, im, "table", hw("table-long"), 90, 120, True)
put(r, im, "skull", hw("skull-bones"), 90, 96)
put(r, im, "pumpkins", hw("pumpkins"), 160, 50)
d = bdoor.crop((0, 0, 48, 61)); d = d.crop(d.getbbox())
put(r, im, "trapdoor", d, 236, 140)
save("kitchen", im, r)
bdoor.save(OUT / "trapdoor.png")   # 15 khung 48x61: cửa hầm mở ra

# ---------- Phòng ngủ ----------
r = {"things": [], "exits": {"down": "hall"}}
im = room(WALL_RED, FL_DARK)
gap(im, "down", FL_DARK)
put(r, im, "bed", hw("bed"), 60, 92, True)
put(r, im, "coffin-1", hw("coffin-grey"), 150, 58, True)
put(r, im, "coffin-2", hw("coffin-white"), 176, 58, True)
put(r, im, "mirror", hw("mirror"), 228, 30)
put(r, im, "tv", hw("tv"), 248, 96, True)
put(r, im, "witch-hat", hw("witch-hat"), 112, 130)
put(r, im, "spider", hw("spider"), 30, 30)
put(r, im, "web", hw("web"), 248, 18)
put(r, im, "sheet-ghost2", hw("sheet-ghost2"), 200, 124, True)
save("bed", im, r)

# ---------- Hầm ----------
r = {"things": [], "exits": {"up": "kitchen"}}
im = room(WALL_SLATE, FL_STONE)
put(r, im, "ladder", hw("ladder"), 236, 66, True)
put(r, im, "skel-coffin", hw("skel-coffin"), 40, 66, True)
put(r, im, "coffin-bed", hw("coffin-bed"), 70, 70, True)
put(r, im, "crosses", hw("crosses"), 150, 30)
put(r, im, "slab", hw("slab"), 140, 128, True)
put(r, im, "candles", hw("candles2"), 196, 52)
put(r, im, "skull", hw("skull-bones"), 260, 130)
put(r, im, "web", hw("web"), 40, 18)
save("cellar", im, r)

# ---------- Nhà nguyện trên đồi (vào từ cửa nhà nguyện ngoài phố, không nối với biệt thự) ----------
TS = MI / "Theme_Sorter"
CONF = Image.open(TS / "13_Conference_Hall_16x16.png").convert("RGBA")
MUSIC = Image.open(TS / "6_Music_and_sport_16x16.png").convert("RGBA")
MUSEUM = Image.open(TS / "22_Museum.png").convert("RGBA")


def cut(sheet, box):
    im = sheet.crop(box)
    return im.crop(im.getbbox())


r = {"things": [], "exits": {"down": "out"}}
im = room(WALL_STONE, FL_WOOD)
gap(im, "down", FL_WOOD)
runner = cut(CONF, (80, 64, 96, 96))                     # thảm đỏ viền vàng làm lối đi giữa
rh = runner.height
top, mid = runner.crop((0, 0, runner.width, 6)), runner.crop((0, 6, runner.width, rh - 6))
rx = 144 - runner.width // 2
im.alpha_composite(top, (rx, 66))
for yy in range(72, FB, mid.height):
    im.alpha_composite(mid.crop((0, 0, mid.width, min(mid.height, FB - yy))), (rx, yy))
put(r, im, "window", hw("window"), 70, 32); put(r, im, "window2", hw("window"), 218, 32)
put(r, im, "altar", cut(CONF, (136, 72, 200, 96)), 144, 64, True)
put(r, im, "candles", hw("candles2"), 112, 50); put(r, im, "candles2", hw("candles2"), 176, 50)
put(r, im, "organ", cut(MUSIC, (32, 16, 64, 58)), 34, 70, True)
put(r, im, "harp", cut(MUSIC, (208, 92, 240, 124)), 256, 66, True)
bench = cut(MUSEUM, (0, 136, 32, 162))
for i, by in enumerate((92, 114, 136)):
    for j, bx in enumerate((84, 114, 174, 204)):
        put(r, im, f"pew-{i}{j}", bench, bx, by, True)
put(r, im, "web", hw("web"), 248, 18)
save("chapel", im, r)

# đồ trang trí mang về phòng trọ (Town.Furn, vẽ ở 1x như room2-*)
PROPS = ROOT / "art/final/props"
hw("pumpkin-big").save(PROPS / "room2-den-bi-ngo-lon.png")
hw("cauldron-green").save(PROPS / "room2-vac-xanh.png")
w = hw("web"); w.crop((w.width - 32, 0, w.width, w.height)).save(PROPS / "room2-mang-nhen.png")

(OUT / "rooms.json").write_text(json.dumps(rooms, ensure_ascii=False), encoding="utf-8")
print("ok", list(rooms))

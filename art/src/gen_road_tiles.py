"""Vẽ bộ tile đường 16x16 bằng code (STYLE.md mục 9: tile mặt đất là code-drawn).

Chạy:  python art/src/gen_road_tiles.py [thư_mục_xuất]
Mặc định xuất ra art/work/tiles/:
  tiles-road.png   lưới 8 x 2 tile, 16 px, không viền
  decals-road.png  ổ gà, vết vá, vũng nước (nền trong suốt, đè lên đường)
  tiles-road.json  tên và tọa độ từng tile
  preview.png      cảnh ngã tư mẫu có xe shipper để so tỉ lệ (x3)

Chỉ vẽ MỘT hướng. Hướng khác dùng flip / transpose của TileMap trong Godot.
Muốn đổi hình thì sửa ở đây rồi chạy lại, không sửa tay file PNG.
"""
import json
import random
import sys
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
PAL = json.loads((ROOT / "art/palette.json").read_text(encoding="utf-8"))["colors"]
T = 16


def rgb(name):
    h = PAL[name]
    return (int(h[1:3], 16), int(h[3:5], 16), int(h[5:7], 16), 255)


def new_tile():
    return Image.new("RGBA", (T, T), (0, 0, 0, 0))


# ---------- mặt đường ----------
def road(seed):
    """Đường nhựa: nền asphalt, đốm sáng và tối li ti. Đốm rải theo từng pixel nên tile nào ghép cạnh nhau cũng liền."""
    rnd = random.Random(seed)
    im = Image.new("RGBA", (T, T), rgb("asphalt"))
    px = im.load()
    for _ in range(14):
        px[rnd.randrange(T), rnd.randrange(T)] = rgb("asphalt-light")
    for _ in range(10):
        px[rnd.randrange(T), rnd.randrange(T)] = rgb("asphalt-deep")
    return im


def center_line(on_bottom):
    """Vạch giữa đường đứt khúc, dày 2 px nằm trên ranh giới 2 làn: tile A giữ 1 px dưới cùng, tile B giữ 1 px trên cùng.
    Nhịp 16 px: 10 px vạch, 6 px trống (khớp với nhịp của tile)."""
    im = road(101)
    px = im.load()
    y = T - 1 if on_bottom else 0
    for x in range(3, 13):
        px[x, y] = rgb("paint-line")
    return im


def crosswalk():
    """Vạch qua đường (cho đường chạy ngang): 2 thanh ngang dày 4 px, cách 4 px, chạy hết bề ngang tile.
    Xếp tile chồng theo chiều dọc qua hết bề rộng đường thì thành vạch ngựa vằn; đặt 1 hoặc 2 cột tile tùy độ rộng muốn."""
    im = road(102)
    px = im.load()
    for y0 in (2, 10):
        for y in range(y0, y0 + 4):
            for x in range(T):
                px[x, y] = rgb("paint-line")
    return im


def stop_line():
    """Vạch dừng: dải trắng 2 px ở mép dưới tile."""
    im = road(103)
    px = im.load()
    for x in range(T):
        for y in (13, 14):
            px[x, y] = rgb("paint-line")
    return im


# ---------- vỉa hè ----------
def brick(seed):
    """Gạch vỉa hè đỏ 8x8, xây so le. Mạch vữa brick-dark; chỉ góc trên-trái mỗi viên có 2 px sáng (ánh sáng trên-trái),
    để vỉa hè không rối mắt hơn mặt đường."""
    rnd = random.Random(seed)
    im = Image.new("RGBA", (T, T), rgb("brick"))
    px = im.load()
    for y in range(T):
        row_off = 0 if y < 8 else 4
        for x in range(T):
            lx, ly = (x - row_off) % 8, y % 8
            if ly == 0 or lx == 0:
                px[x, y] = rgb("brick-dark")
            elif ly == 1 and lx in (1, 2):
                px[x, y] = rgb("brick-light")
    for _ in range(4):
        x, y = rnd.randrange(T), rnd.randrange(T)
        if px[x, y] == rgb("brick"):
            px[x, y] = rgb("brick-dark")
    return im


def tile_grey(seed):
    """Vỉa hè lát gạch xám 8x8 thẳng hàng."""
    rnd = random.Random(seed)
    im = Image.new("RGBA", (T, T), rgb("concrete"))
    px = im.load()
    for y in range(T):
        for x in range(T):
            if x % 8 == 0 or y % 8 == 0:
                px[x, y] = rgb("asphalt-light")
            elif x % 8 == 1 or y % 8 == 1:
                px[x, y] = rgb("concrete-light")
    for _ in range(3):
        x, y = rnd.randrange(T), rnd.randrange(T)
        if px[x, y] == rgb("concrete"):
            px[x, y] = rgb("asphalt-light")
    return im


CURB = 13  # bó vỉa chiếm 3 px cuối (13, 14, 15)


def curb_edge():
    """Vỉa hè ở trên, bó vỉa ở 3 hàng dưới: mặt trên sáng, cạnh tối. Đường nằm ở tile kế bên phía dưới."""
    im = brick(201)
    px = im.load()
    for x in range(T):
        px[x, CURB] = rgb("concrete-light")
        px[x, CURB + 1] = rgb("concrete")
        px[x, CURB + 2] = rgb("asphalt-light")
    return im


def curb_outer():
    """Góc lồi: góc dưới-phải của một khối vỉa hè, bó vỉa chạy dọc mép dưới và mép phải, bo góc 2 px."""
    im = curb_edge()
    px = im.load()
    for y in range(T):
        for x in range(T):
            if x < CURB and y < CURB:
                continue
            d = max(x, y) - CURB  # 0 = mặt trên, 1 = cạnh, 2 = chân
            px[x, y] = rgb(("concrete-light", "concrete", "asphalt-light")[d])
    for x, y in ((15, 15), (14, 15), (15, 14)):
        px[x, y] = rgb("asphalt")  # bo góc: lộ mặt đường
    px[14, 14] = rgb("asphalt-light")
    return im


def curb_inner():
    """Góc lõm: tile toàn vỉa hè, chỉ có đoạn bó vỉa nhỏ ở góc dưới-phải nơi 2 cạnh bó vỉa gặp nhau."""
    im = brick(202)
    px = im.load()
    for y in range(CURB, T):
        for x in range(CURB, T):
            d = min(x, y) - CURB
            px[x, y] = rgb(("concrete-light", "concrete", "asphalt-light")[d])
    return im


# ---------- hẻm ----------
def alley(seed, crack):
    """Hẻm xi măng sáng, có vài đốm và (tùy chọn) một vết nứt."""
    rnd = random.Random(seed)
    im = Image.new("RGBA", (T, T), rgb("concrete-light"))
    px = im.load()
    for _ in range(6):
        px[rnd.randrange(T), rnd.randrange(T)] = rgb("concrete")
    if crack:
        x, y = 3, 4
        for _ in range(9):
            px[x, y] = rgb("concrete")
            x += 1
            y += rnd.choice((0, 1, 1))
            if y >= T:
                break
    return im


# ---------- decal (nền trong suốt) ----------
def pothole():
    """Ổ gà: lòng tối, thành trên-trái chìm trong bóng, mép dưới-phải bắt sáng."""
    im = new_tile()
    px = im.load()
    shape = [
        "................",
        "................",
        "................",
        ".....aaaaa......",
        "....addddda.....",
        "...adDDDDDdaa...",
        "...dDDDDDDDdla..",
        "..adDDDDDDDDla..",
        "..adDDDDDDDdla..",
        "...dDDDDDDdlla..",
        "...aalllllllaa..",
        ".....aaaaaaa....",
        "................",
        "................",
        "................",
        "................",
    ]
    cols = {"a": "asphalt-light", "d": "asphalt-deep", "D": "outline", "l": "concrete"}
    for y, row in enumerate(shape):
        for x, ch in enumerate(row):
            if ch != ".":
                px[x, y] = rgb(cols[ch])
    return im


def patch():
    """Vết vá: mảng nhựa mới tối hơn, hình méo (không vuông, không viền) để không bị nhầm với nắp cống.
    Vài đốm asphalt trong lòng và một vệt nứt sáng nhỏ ở mép."""
    im = new_tile()
    px = im.load()
    shape = [
        "................",
        "................",
        "...dddddd.......",
        "..ddddddddd.....",
        "..dddddddddddd..",
        "...ddddddddddd..",
        "...dddddddddddd.",
        "..ddddddddddddd.",
        "..dddddddddddd..",
        "...ddddddddddd..",
        "....dddddddddd..",
        ".....ddddddd....",
        "................",
        "................",
        "................",
        "................",
    ]
    for y, row in enumerate(shape):
        for x, ch in enumerate(row):
            if ch == "d":
                px[x, y] = rgb("asphalt-deep")
    rnd = random.Random(301)
    for _ in range(7):
        x, y = rnd.randrange(3, 13), rnd.randrange(3, 11)
        if px[x, y][3]:
            px[x, y] = rgb("asphalt")
    for x, y in ((9, 2), (11, 3), (14, 6)):
        px[x, y] = rgb("asphalt-light")  # mép vá hơi gồ, chỉ vài chấm
    return im


def puddle():
    """Vũng nước: mép blue-dark, lòng blue, vệt phản chiếu glass ở góc trên-trái."""
    im = new_tile()
    px = im.load()
    cx, cy, rx, ry = 7.5, 8.0, 7.0, 4.5
    for y in range(T):
        for x in range(T):
            v = ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2
            if v <= 1.0:
                px[x, y] = rgb("blue-dark" if v > 0.62 else "blue")
    for x, y in ((4, 6), (5, 6), (6, 6), (3, 7), (9, 9), (10, 9)):
        px[x, y] = rgb("glass")
    return im


TILES = [
    # hàng 0: mặt đường
    ("road-0", road(1)), ("road-1", road(2)), ("road-2", road(3)), ("road-3", road(4)),
    ("road-center-a", center_line(True)), ("road-center-b", center_line(False)),
    ("road-crosswalk", crosswalk()), ("road-stop-line", stop_line()),
    # hàng 1: vỉa hè, bó vỉa, hẻm
    ("sidewalk-brick-0", brick(11)), ("sidewalk-brick-1", brick(12)),
    ("curb-edge", curb_edge()), ("curb-outer", curb_outer()), ("curb-inner", curb_inner()),
    ("sidewalk-grey", tile_grey(21)), ("alley-0", alley(31, False)), ("alley-1", alley(32, True)),
]
DECALS = [("pothole", pothole()), ("patch", patch()), ("puddle", puddle())]
COLS = 8


def build(out):
    out.mkdir(parents=True, exist_ok=True)
    rows = (len(TILES) + COLS - 1) // COLS
    sheet = Image.new("RGBA", (COLS * T, rows * T), (0, 0, 0, 0))
    index = {"tile_size": T, "tiles": {}, "decals": {},
             "_doc": "Tọa độ tính bằng ô (col, row). Hướng khác dùng flip/transpose của TileMap. "
                     "road-center-a đặt ở hàng tile trên ranh giới làn, road-center-b ở hàng dưới."}
    for i, (name, im) in enumerate(TILES):
        c, r = i % COLS, i // COLS
        sheet.paste(im, (c * T, r * T))
        index["tiles"][name] = [c, r]
    sheet.save(out / "tiles-road.png")

    dsheet = Image.new("RGBA", (len(DECALS) * T, T), (0, 0, 0, 0))
    for i, (name, im) in enumerate(DECALS):
        dsheet.paste(im, (i * T, 0))
        index["decals"][name] = [i, 0]
    dsheet.save(out / "decals-road.png")
    (out / "tiles-road.json").write_text(json.dumps(index, ensure_ascii=False, indent=2), encoding="utf-8")
    preview(out)


def preview(out):
    """Cảnh mẫu 10 x 9 tile: vỉa hè trên và dưới, đường 4 tile (2 làn), vạch giữa, vạch qua đường, 1 hẻm, xe shipper."""
    t = dict(TILES)
    W, H = 10, 9
    im = Image.new("RGBA", (W * T, H * T))

    def put(name, c, r, flip_v=False):
        tile = t[name].transpose(Image.FLIP_TOP_BOTTOM) if flip_v else t[name]
        im.paste(tile, (c * T, r * T))

    for c in range(W):
        put("sidewalk-brick-%d" % (c % 2), c, 0)
        put("curb-edge", c, 1)
        for r in (2, 3, 4, 5):
            put("road-%d" % ((c + r) % 4), c, r)
        put("road-center-a", c, 3)
        put("road-center-b", c, 4)
        put("curb-edge", c, 6, flip_v=True)
        put("sidewalk-brick-%d" % ((c + 1) % 2), c, 7)
        put("sidewalk-grey", c, 8)
    for r in (2, 3, 4, 5):
        put("road-crosswalk", 7, r)
        put("road-crosswalk", 8, r)
    for r in (6, 7, 8):  # hẻm cắt qua vỉa hè dưới
        put("alley-%d" % (r % 2), 2, r)
        put("alley-%d" % ((r + 1) % 2), 3, r)
    d = dict(DECALS)
    im.alpha_composite(d["pothole"], (5 * T, 2 * T))
    im.alpha_composite(d["puddle"], (1 * T, 5 * T))
    im.alpha_composite(d["patch"], (9 * T, 4 * T))
    bike = ROOT / "art/final/vehicles/shipper-bike.png"
    if bike.exists():
        b = Image.open(bike).convert("RGBA").rotate(-90, expand=True)  # chạy sang phải
        im.alpha_composite(b, (4 * T, 4 * T + 6))
    im.resize((im.width * 3, im.height * 3), Image.NEAREST).save(out / "preview.png")


if __name__ == "__main__":
    build(Path(sys.argv[1]) if len(sys.argv) > 1 else ROOT / "art/work/tiles")

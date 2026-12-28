"""Ghép cảnh mẫu 640 x 360 (đúng 1 màn hình game ở x1) từ các asset trong art/final/, để kiểm tra mọi thứ có khớp nhau.

Chạy:  python art/src/compose_sample_scene.py
Xuất:  art/work/scene-sample.png (x1) và art/work/scene-sample_x2.png

Bó vỉa tự chọn tile (autotile) theo ô đường xung quanh, dùng lật / xoay giống TileMap của Godot.
"""
import json
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
F = ROOT / "art/final"
T = 16
W, H = 40, 23  # 640 x 368, cắt còn 360

ts = Image.open(F / "tiles/tiles-road.png").convert("RGBA")
idx = json.loads((F / "tiles/tiles-road.json").read_text(encoding="utf-8"))["tiles"]
decals = Image.open(F / "tiles/decals-road.png").convert("RGBA")
didx = json.loads((F / "tiles/tiles-road.json").read_text(encoding="utf-8"))["decals"]


def tile(name):
    c, r = idx[name]
    return ts.crop((c * T, r * T, c * T + T, r * T + T))


def decal(name):
    c, r = didx[name]
    return decals.crop((c * T, r * T, c * T + T, r * T + T))


def xf(im, op):
    """Biến đổi kiểu TileMap: h = lật ngang, v = lật dọc, t = transpose (đổi trục x/y)."""
    for o in op:
        im = im.transpose({"h": Image.FLIP_LEFT_RIGHT, "v": Image.FLIP_TOP_BOTTOM, "t": Image.TRANSPOSE}[o])
    return im


ROAD_ROWS = range(11, 15)   # đường ngang: 4 tile = 2 làn
ROAD_COLS = range(26, 30)   # đường dọc


def is_road(x, y):
    return y in ROAD_ROWS or x in ROAD_COLS


def ground(x, y):
    if is_road(x, y):
        inter = y in ROAD_ROWS and x in ROAD_COLS
        if y in ROAD_ROWS and not inter:
            if x in (24, 25):
                return tile("road-crosswalk")
            if y == 12:
                return tile("road-center-a")
            if y == 13:
                return tile("road-center-b")
        if x in ROAD_COLS and not inter:
            if y in (9, 10):
                return xf(tile("road-crosswalk"), "t")
            if x == 27:
                return xf(tile("road-center-a"), "t")
            if x == 28:
                return xf(tile("road-center-b"), "t")
        return tile("road-%d" % ((x * 7 + y * 3) % 4))
    n, s, w, e = is_road(x, y - 1), is_road(x, y + 1), is_road(x - 1, y), is_road(x + 1, y)
    if s and e:
        return tile("curb-outer")
    if s and w:
        return xf(tile("curb-outer"), "h")
    if n and e:
        return xf(tile("curb-outer"), "v")
    if n and w:
        return xf(tile("curb-outer"), "hv")
    if s:
        return tile("curb-edge")
    if n:
        return xf(tile("curb-edge"), "v")
    if e:
        return xf(tile("curb-edge"), "t")
    if w:
        return xf(tile("curb-edge"), "th")
    if is_road(x + 1, y + 1):
        return tile("curb-inner")
    if is_road(x - 1, y + 1):
        return xf(tile("curb-inner"), "h")
    if is_road(x + 1, y - 1):
        return xf(tile("curb-inner"), "v")
    if is_road(x - 1, y - 1):
        return xf(tile("curb-inner"), "hv")
    if y >= 17:
        return tile("sidewalk-grey")
    return tile("sidewalk-brick-%d" % ((x + y) % 2))


def load(p):
    return Image.open(F / p).convert("RGBA")


def build():
    im = Image.new("RGBA", (W * T, H * T))
    for y in range(H):
        for x in range(W):
            im.paste(ground(x, y), (x * T, y * T))

    # decal trên mặt đường
    im.alpha_composite(decal("pothole"), (9 * T, 11 * T + 2))
    im.alpha_composite(decal("puddle"), (17 * T, 13 * T + 4))
    im.alpha_composite(decal("patch"), (33 * T, 13 * T))

    # dãy nhà phía trên, mặt tiền chạm vỉa hè (hàng 8)
    ha, hb, shop = load("buildings/tube-house-a.png"), load("buildings/tube-house-b.png"), load("buildings/shop-milktea.png")
    front = 8 * T + 2
    x = 2
    for b in (ha, hb, shop, ha, hb):
        im.alpha_composite(b, (x, front - b.height))
        x += b.width + 1
    shop_x = 2 + ha.width + 1 + hb.width + 1
    x = 31 * T
    for b in (hb, ha):
        im.alpha_composite(b, (x, front - b.height))
        x += b.width + 1

    # cây trên vỉa hè dưới (hàng 15-16) và góc ngã tư
    trees = {n: load("props/%s.png" % n) for n in ("tree-round", "tree-yellow", "tree-young", "tree-flame")}
    for n, (cx, cy) in zip(trees, ((4 * T, 16 * T), (12 * T, 16 * T), (20 * T, 16 * T + 4), (34 * T, 16 * T))):
        t = trees[n]
        im.alpha_composite(t, (cx - t.width // 2 + 8, cy - t.height // 2 + 6))

    # xe shipper chạy sang phải ở làn dưới
    bike = load("vehicles/shipper-bike.png").rotate(-90, expand=True)
    im.alpha_composite(bike, (14 * T, 13 * T + 6))

    # xe NPC (nếu đã có trong final): làn trên chạy sang trái, đường dọc chạy lên/xuống
    def npc(name, angle, x, y):
        p = F / "vehicles" / f"{name}.png"
        if p.exists():
            im.alpha_composite(Image.open(p).convert("RGBA").rotate(angle, expand=True), (x, y))
    npc("bus", 90, 1 * T, 11 * T + 1)
    npc("npc-bike", 90, 10 * T, 11 * T + 8)
    npc("car", -90, 19 * T, 13 * T + 2)
    npc("rival-bike", -90, 6 * T, 13 * T + 8)
    npc("truck", 0, 28 * T, 1 * T)      # chạy bên phải: đi lên = làn phía đông
    npc("car", 180, 26 * T + 2, 16 * T)      # đi xuống = làn phía tây
    npc("npc-bike", -90, 33 * T, 13 * T + 8)

    # marker: lấy hàng trước quán, giao hàng ở nhà bên phải ngã tư
    im.alpha_composite(load("ui/marker-pickup.png"), (shop_x + shop.width // 2 - 8, front - 6))
    im.alpha_composite(load("ui/marker-dropoff.png"), (31 * T + hb.width // 2 - 8, front - 6))

    # HUD góc trên trái: tiền, sao, đồng hồ; thanh đổ và thanh xăng
    icons = load("ui/hud-icons.png")
    frame = load("ui/bar-frame.png")
    hud = Image.new("RGBA", (112, 30), (0, 0, 0, 0))
    for i in range(5):
        hud.alpha_composite(icons.crop((i * 8, 0, i * 8 + 8, 8)), (2 + (i // 3) * 56, 2 + (i % 3) * 9 if i < 3 else 2 + (i - 3) * 9))
    for row, (fill, frac) in enumerate((("#4e93c2", 0.7), ("#c23b3b", 0.45))):
        bx, by, bw = 68, 2 + row * 9, 40
        bar = Image.new("RGBA", (bw, 8))
        # 9-slice: lề 2 px
        for (sx, sy, sw, sh, dx, dy, dw, dh) in (
            (0, 0, 2, 2, 0, 0, 2, 2), (6, 0, 2, 2, bw - 2, 0, 2, 2), (0, 6, 2, 2, 0, 6, 2, 2), (6, 6, 2, 2, bw - 2, 6, 2, 2),
            (2, 0, 4, 2, 2, 0, bw - 4, 2), (2, 6, 4, 2, 2, 6, bw - 4, 2), (0, 2, 2, 4, 0, 2, 2, 4), (6, 2, 2, 4, bw - 2, 2, 2, 4),
            (2, 2, 4, 4, 2, 2, bw - 4, 4)):
            bar.alpha_composite(frame.crop((sx, sy, sx + sw, sy + sh)).resize((dw, dh), Image.NEAREST), (dx, dy))
        fill_rgb = tuple(int(fill[i:i + 2], 16) for i in (1, 3, 5)) + (255,)
        bar.paste(Image.new("RGBA", (int((bw - 4) * frac), 4), fill_rgb), (2, 2))
        hud.alpha_composite(bar, (bx, by))
    im.alpha_composite(hud, (6, 4))

    # mũi tên chỉ hướng ở mép phải (đích ngoài màn hình)
    im.alpha_composite(load("ui/arrow-guide.png").rotate(-90), (W * T - 22, 11 * T + 24))

    im = im.crop((0, 0, 640, 360))
    out = ROOT / "art/work"
    im.save(out / "scene-sample.png")
    im.resize((1280, 720), Image.NEAREST).save(out / "scene-sample_x2.png")


if __name__ == "__main__":
    build()

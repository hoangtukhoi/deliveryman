"""Bộ ô đường cho map 2 / map 3 ghép từ LimeZu Modern Exteriors (2_City_Terrains, đã mua; credit LimeZu).

Cùng tên ô như tiles-road.json của map 1 để World.Ground dùng chung, thêm các ô bó vỉa đủ 4 hướng
(LimeZu nhìn 3/4: mặt bó vỉa chỉ lộ ở cạnh dưới vỉa hè, các cạnh khác chỉ có nét viền):
  edge-s/n/e/w   : vỉa hè, đường ở phía nam / bắc / đông / tây
  outer-se/sw/ne/nw : góc ngoài (đường ở 2 phía)
  inner-se/sw/ne/nw : góc trong (đường chỉ ở ô chéo)
Ra: art/final/tiles/tiles-road-<map>.png + .json   (<map> = hoi_pho, hem_roi, nuoc_len)
Chạy: python -X utf8 art/src/make_lz_road_tiles.py"""
import json
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
CT = Path("F:/modernexteriors-win/Modern_Exteriors_16x16/ME_Theme_Sorter_16x16/2_City_Terrains_Singles_16x16")
OUT = ROOT / "art/final/tiles"
T = 16


def sw(s, n):
    return Image.open(CT / f"ME_Singles_City_Terrains_16x16_Sidewalk_{s}_{n}.png").convert("RGBA")


def asphalt(n):
    return Image.open(CT / f"ME_Singles_City_Terrains_16x16_Asphalt_1_Variation_{n}.png").convert("RGBA")


def build(mapid, s, ten="tiles-road-"):
    tiles = {}
    plain = sw(s, 25)                       # 32x32 gạch vỉa hè trơn
    walk = [plain.crop((x, y, x + T, y + T)) for y in (0, 16) for x in (0, 16)]
    road = sw(s, 10)
    roads = [road] + [Image.alpha_composite(road, asphalt(n)) for n in (16, 17, 18)]
    t6, t8, t2 = sw(s, 6), sw(s, 8), sw(s, 2)
    curb = [t6.getpixel((8, y)) for y in range(1, 6)]      # 5 hàng: mép, mặt bó vỉa, nét
    lip_e = (t8.getpixel((14, 8)), t8.getpixel((13, 8)))  # (mép sáng, nét)
    lip_n = [t2.getpixel((8, y)) for y in (14, 15)]
    ink = t6.getpixel((8, 5))
    line = (226, 222, 214, 255)

    for i in range(4):
        tiles[f"road-{i}"] = roads[i]
    for name, y in (("road-center-a", 15), ("road-center-b", 0)):
        im = road.copy()
        for x in range(2, 14):
            im.putpixel((x, y), line)
        tiles[name] = im
    cw = sw(s, 30).crop((0, 0, T, T))
    tiles["road-crosswalk"] = cw
    tiles["road-stop-line"] = road.copy()
    tiles["sidewalk-brick-0"], tiles["sidewalk-brick-1"] = walk[0], walk[3]
    tiles["sidewalk-grey"], tiles["alley-0"], tiles["alley-1"] = walk[1], walk[2], walk[1]

    def edge(sides, corner=None):
        im = walk[0].copy()
        p = im.load()
        if "s" in sides:
            for k, c in enumerate(curb):
                for x in range(T):
                    p[x, 11 + k] = c
        if "n" in sides:
            for x in range(T):
                p[x, 0], p[x, 1] = lip_n[1], lip_n[0]
        for side, xs in (("e", (14, 15)), ("w", (1, 0))):
            if side in sides:
                for y in range(T):
                    if "s" in sides and y >= 11:
                        continue
                    p[xs[0], y], p[xs[1], y] = lip_e
        if corner:  # góc trong: chỉ một mẩu ở góc
            cx = (14, 15) if "e" in corner else (0, 1)
            if "s" in corner:
                for k, c in enumerate(curb):
                    for x in cx:
                        p[x, 11 + k] = c
            else:
                for x in cx:
                    p[x, 0] = ink
        return im

    for d in "snew":
        tiles[f"edge-{d}"] = edge(d)
    for c in ("se", "sw", "ne", "nw"):
        tiles[f"outer-{c}"] = edge(c)
        tiles[f"inner-{c}"] = edge("", corner=c)

    names = list(tiles)
    cols = 8
    rows = (len(names) + cols - 1) // cols
    atlas = Image.new("RGBA", (cols * T, rows * T))
    idx = {}
    for i, n in enumerate(names):
        atlas.alpha_composite(tiles[n], ((i % cols) * T, (i // cols) * T))
        idx[n] = [i % cols, i // cols]
    atlas.save(OUT / f"{ten}{mapid}.png")
    (OUT / f"{ten}{mapid}.json").write_text(json.dumps({"tile_size": T, "tiles": idx}, ensure_ascii=False, indent=1), encoding="utf-8")
    print(mapid, atlas.size, len(names), "ô")


build("hem_roi", 4)   # vỉa hè xám nhạt
build("nuoc_len", 2)  # vỉa hè màu cát (phố biển)
build("hoi_pho", 6)   # thị trấn: vỉa hè xám ấm
# bản 2.1, chỉ bản giờ thật (World.LoadTiles): map 4 trước đây dùng đường tự vẽ, nay thay bằng LimeZu cho cùng nét
build("ben_moi", 2, "tiles-road21-"); build("sao_mai", 5, "tiles-road21-")  # khu trung tâm: vỉa hè xám xanh


# ổ gà, miếng vá, vũng nước: tô lại màu tờ decals-road.png cho hợp mặt đường mới (0 ổ gà, 1 miếng vá, 2 vũng nước; mỗi hình 16x16)
def decals(ten, ho, va):
    """ho, va: bảng màu cũ -> mới cho ổ gà, miếng vá; None = bỏ hình đó. Vũng nước giữ nguyên"""
    from pathlib import Path
    import numpy as np
    from PIL import Image
    R = Path(__file__).resolve().parents[2]
    a = np.asarray(Image.open(R / "art/final/tiles/decals-road.png").convert("RGBA")).copy(); goc = a.copy()
    for i, bang in ((0, ho), (1, va)):
        o = a[:, i * 16:i * 16 + 16]; g = goc[:, i * 16:i * 16 + 16]
        if bang is None:
            o[..., 3] = 0; continue
        for cu, m in bang.items():
            o[(g[..., :3] == np.array(cu)).all(-1), :3] = m
    for d in ("art/final/tiles", "unity/ShipperSaiGon/Assets/Resources/Art/tiles"):
        Image.fromarray(a).save(R / d / (ten + ".png"))


D, X, M, S, L = (31, 26, 36), (94, 92, 102), (46, 44, 53), (125, 123, 132), (69, 67, 77)
decals("decals-road21", {}, {M: (66, 61, 68), L: (72, 67, 74), X: (88, 83, 90)})
decals("decals-road21-ho_trang_ram", {D: (107, 80, 82), M: (126, 92, 80), X: (147, 107, 76), S: (192, 166, 112)}, None)
decals("decals-road21-doi_suong_mu", {D: (98, 82, 80), M: (122, 105, 94), X: (143, 126, 106), S: (190, 175, 148)}, None)

"""Phòng trọ v2 theo Art Bible: px art 1x hiển thị x2 (cùng cỡ điểm với người), phòng nhỏ lại còn 2/3 màn cho đúng tỉ lệ người.
Lấy phòng cũ (art/final/props/home-room.png, 640x360, toạ độ logic HomeScene) thu về 213x120 bằng màu trội từng khối 3x3,
ép bảng màu palette.json, vẽ lại sàn gạch bông bằng code (ô 8 px sắc nét), tường phẳng 2 tông.
Đồ đạc mua thêm (props/room-*.png) cũng thu 1/3 như vậy: art/final/props/room2-<mã>.png.
Ra: art/final/props/home-room2.png (213x120).  Chạy: python -X utf8 art/src/make_home_room_v2.py"""
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

sys.path.insert(0, str(Path(__file__).parent))
from pixelize import block_mode  # noqa: E402

ROOT = Path(__file__).resolve().parents[2]
PAL = json.loads((ROOT / "art/palette.json").read_text(encoding="utf-8"))["colors"]
C = {k: tuple(int(v[i:i + 2], 16) for i in (1, 3, 5)) for k, v in PAL.items()}
P = np.array(list(C.values()), dtype=float)
NAMES = list(C)
K = 3
AW, AH = 640 // K, 360 // K   # 213 x 120


def to_pal(im, exclude=("teal-dark", "teal", "teal-light", "neon-pink", "purple", "purple-dark")):
    a = np.asarray(im.convert("RGBA")).astype(float)
    rgb = a[..., :3]
    ok = np.array([n not in exclude for n in NAMES])
    d = ((rgb[..., None, :] - P[None, None, :, :]) ** 2).sum(-1)
    d[..., ~ok] = 1e9
    idx = d.argmin(-1)
    out = np.zeros_like(a)
    out[..., :3] = P[idx]
    out[..., 3] = a[..., 3]
    return Image.fromarray(out.astype(np.uint8))


# ---------- nền phòng ----------
src = Image.open(ROOT / "art/final/props/home-room.png").convert("RGB")
art = to_pal(block_mode(src, AW, AH)).convert("RGB")
px = art.load()

# sàn hình thang (toạ độ cũ /3): mép trên y 50 (x 31..183), mép dưới y 112 (x 11..202)
FT, FB, LT, LB, RT, RB = 150 / K, 336 / K, 92 / K, 33 / K, 550 / K, 607 / K
skip = [(462, 92, 86, 90), (260, 272, 118, 88)]   # kệ bếp, cửa kéo (toạ độ cũ); chiếu nằm xéo: MAT bên dưới
skip = [(x / K - 1, y / K - 1, w / K + 2, h / K + 2) for x, y, w, h in skip]
TILE = 8
MAT = [(31, 51), (70, 51), (63, 97), (19, 97)]   # chiếu (px art), hình thang
mat_mask = Image.new("L", (AW, AH), 0)
ImageDraw.Draw(mat_mask).polygon(MAT, fill=255)
mat_px = mat_mask.load()


def tile_px(tx, ty):
    """gạch bông 8x8: nền kem, hoa thoi xanh-xám giữa, bốn góc đỏ gạch, đường ron sáng"""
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
    for x in range(int(x0) + 2, int(x1) - 1):
        if mat_px[x, y] or any(sx <= x < sx + sw and sy <= y < sy + sh for sx, sy, sw, sh in skip):
            continue
        col = tile_px((x - 11) % TILE, (y - int(FT)) % TILE)
        if y - FT < 3:  # bóng chân tường
            col = tuple(int(v * .78) for v in col)
        px[x, y] = col

# tường sau: phẳng 2 tông (vàng sáng, vệt vàng), giữ đồ treo tường
for y in range(0, int(FT)):
    for x in range(AW):
        c = px[x, y]
        if c in (C["wall-yellow-light"], C["skin-light"], C["pink-light"], C["white"]):
            px[x, y] = C["wall-yellow-light"]
        elif c in (C["wall-yellow"], C["skin"], C["orange-light"]):
            px[x, y] = C["wall-yellow-light"]

out = ROOT / "art/final/props"
art.save(out / "home-room2.png")
art.resize((AW * 4, AH * 4), Image.NEAREST).save(ROOT / "art/work/home-room2_x4.png")

# ---------- đồ đạc ----------
for p in sorted(out.glob("room-*.png")):
    im = Image.open(p).convert("RGBA")
    w, h = max(1, round(im.width / K)), max(1, round(im.height / K))
    a = np.asarray(im)
    # màu trội từng khối, chỉ lấy khối đặc quá nửa
    o = np.zeros((h, w, 4), dtype=np.uint8)
    for j in range(h):
        for i in range(w):
            blk = a[int(j * im.height / h):int((j + 1) * im.height / h), int(i * im.width / w):int((i + 1) * im.width / w)].reshape(-1, 4)
            sol = blk[blk[:, 3] > 128]
            if len(sol) * 2 < len(blk):
                continue
            q = (sol[:, :3] // 8).astype(int)
            keys, cnt = np.unique(q[:, 0] * 1024 + q[:, 1] * 32 + q[:, 2], return_counts=True)
            kk = keys[cnt.argmax()]
            m = (q[:, 0] * 1024 + q[:, 1] * 32 + q[:, 2]) == kk
            o[j, i, :3] = sol[m, :3].mean(0)
            o[j, i, 3] = 255
    oi = to_pal(Image.fromarray(o))
    oa = np.asarray(oi).copy()
    solid = oa[..., 3] > 0
    pad = np.pad(solid, 1)
    edge = solid & ~(pad[:-2, 1:-1] & pad[2:, 1:-1] & pad[1:-1, :-2] & pad[1:-1, 2:])
    oa[edge, :3] = C["outline"]
    Image.fromarray(oa).save(out / p.name.replace("room-", "room2-"))
print("ok", art.size)

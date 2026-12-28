"""Shipper đi bộ theo dáng nhân vật LimeZu (Modern Exteriors, 16x32, đầu to).

Gốc: nhân vật Postman_1 trong bộ asset đã mua (F:/modernexteriors-win, giấy phép cho sửa và dùng thương mại,
bắt buộc ghi credit LimeZu). Đổi màu: mũ -> mũ bảo hiểm xanh ngọc (dấu MŨ, kênh B +1), áo -> áo khoác xanh ngọc
(3 màu gốc để shop quần áo đổi màu, xem mark_outfit_slots.py), quần jean -> quần sẫm. Giữ nguyên túi và hộp quà.

KHÔNG chạy mark_outfit_slots.py sau script này: ở đây đã đánh dấu sẵn.

Ra: art/final/anim/shipper-walk-{down,side,cycle}/f0..3, shipper-idle-{down,side,cycle}/f0..5 (đứng nhún), shipper-handover/f0..3,
    shipper-act/{pick,harvest,fish}-0..3.
Chạy:  python -X utf8 art/src/make_shipper_limezu.py
"""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SRC = Path("F:/modernexteriors-win/Modern_Exteriors_16x16/Character_Generator_Addons_16x16/Characters_16x16/"
           "Modern_Exteriors_Characters_Postman_16x16_1.png")
OUT = ROOT / "art/final/anim"

H = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))
DK, MD, LT = H("0f5a58"), H("1b9a8a"), H("62d0b7")          # áo (3 màu gốc của outfit)
HELM = {k: (v[0], v[1], v[2] + 1) for k, v in (("d", DK), ("m", MD), ("l", LT))}
PANTS = {"d": H("2f3146"), "m": H("3d4058"), "l": H("4f5370")}
OUTL = H("3a3a50")

CAP = {"416095": "d", "5085b4": "m", "6499ba": "m", "74aabf": "l", "73b8c6": "l", "89bcc6": "l", "65c6f5": "l", "cce6ec": "l"}
SHIRT = {"416095": "d", "5085b4": "d", "6499ba": "d", "7d7f99": "d", "9da3b7": "d", "74aabf": "m", "89bcc6": "m",
         "a4bbd5": "m", "b1bac8": "m", "bad2e0": "l", "cce6ec": "l", "ebe4f2": "l", "e2f2f3": "l", "65c6f5": "l"}
JEANS = {"416095": "d", "5085b4": "m", "6499ba": "m", "565972": "d", "74aabf": "l", "89bcc6": "l"}

sheet = Image.open(SRC).convert("RGBA")


def raw(row, i):
    return sheet.crop((i * 16, row * 32, i * 16 + 16, row * 32 + 32))


def recolor(f):
    f = f.copy()
    px = f.load()
    # vùng: mũ tới hết dòng 17; quần từ dòng thắt lưng (dòng đầu tiên có màu quần 46465e ở thân) trở xuống
    for y in range(32):
        for x in range(16):
            p = px[x, y]
            if p[3] == 0:
                continue
            k = "%02x%02x%02x" % p[:3]
            if y <= 17 and k in CAP:
                c = HELM[CAP[k]]
            elif y >= 28 and k in JEANS:
                c = PANTS[JEANS[k]]
            elif 18 <= y <= 27 and k in SHIRT:
                c = (DK, MD, LT)["dml".index(SHIRT[k])]
            else:
                continue
            px[x, y] = c + (p[3],)
    return f


def trim(frames):
    """Cắt chung một khung (đáy = chân), giữ tâm ngang ở giữa khung 16 px."""
    boxes = [f.getbbox() for f in frames]
    top = min(b[1] for b in boxes)
    bot = max(b[3] for b in boxes)
    l = min(b[0] for b in boxes)
    r = max(b[2] for b in boxes)
    half = max(8 - l, r - 8)
    return [f.crop((8 - half, top, 8 + half, bot)) for f in frames]


def save(name, frames):
    d = OUT / name
    d.mkdir(parents=True, exist_ok=True)
    for i, f in enumerate(frames):
        f.save(d / f"f{i}.png")
    # sheet + preview cho đồng bộ với các bộ khác
    w, h = frames[0].size
    s = Image.new("RGBA", (w * len(frames), h))
    for i, f in enumerate(frames):
        s.alpha_composite(f, (i * w, 0))
    s.save(d / "sheet.png")
    (d / "sheet.json").write_text('{"w": %d, "h": %d, "n": %d}' % (w, h, len(frames)))
    big = [f.resize((w * 4, h * 4), Image.NEAREST) for f in frames]
    big[0].save(d / "preview.gif", save_all=True, append_images=big[1:], duration=150, loop=0, disposal=2)


# LimeZu: mỗi hàng 4 hướng theo thứ tự phải, lên, trái, xuống
IDLE, WALK, PICK, GIFT = 1, 2, 9, 10
R, U, L, D = 0, 1, 2, 3


def walk(dirn):
    """4 khung đi (f1 = đứng yên) + 6 khung đứng thở nhún của LimeZu, cắt chung một khung cho khỏi lệch chân."""
    w = [recolor(raw(WALK, dirn * 6 + i)) for i in range(6)]
    idle = [recolor(raw(IDLE, dirn * 6 + i)) for i in range(6)]
    allf = trim([w[1], idle[0], w[4], w[3]] + idle)
    return allf[:4], allf[4:]


for d, n in ((D, "down"), (R, "side"), (U, "cycle")):  # side = hướng phải (game tự lật); cycle = quay lưng
    wk, idl = walk(d)
    save(f"shipper-walk-{n}", wk)
    save(f"shipper-idle-{n}", idl)
save("shipper-handover", trim([recolor(raw(GIFT, D * 10 + i)) for i in (0, 3, 5, 7)]))

act = OUT / "shipper-act"
act.mkdir(exist_ok=True)
for name, dirn, picks in (("pick", D, (0, 3, 6, 9)), ("harvest", R, (0, 3, 6, 9))):
    fr = trim([recolor(raw(PICK, dirn * 12 + i)) for i in picks])
    for i, f in enumerate(fr):
        f.save(act / f"{name}-{i}.png")

# câu cá: đứng nghiêng phải cầm cần. Ngọn cần ở (+9, -20) so với giữa chân (SongLau vẽ dây từ đó).
side = trim([recolor(raw(IDLE, R * 6 + i)) for i in range(6)])
ROD, ROD2 = H("6b4a2e"), H("a8784a")
for i, (tx, ty) in enumerate(((9, -20), (9, -19), (9, -21), (6, -24))):
    base = side[i % len(side)]
    W, Hh = 28, max(base.height, -ty + 1)
    f = Image.new("RGBA", (W, Hh))
    f.alpha_composite(base, (W // 2 - base.width // 2, Hh - base.height))
    px = f.load()
    hx, hy = W // 2 + 3, Hh - 9            # tay
    ex, ey = W // 2 + tx, Hh + ty           # ngọn cần
    n = max(abs(ex - hx), abs(ey - hy))
    for k in range(n + 1):
        x = round(hx + (ex - hx) * k / n)
        y = round(hy + (ey - hy) * k / n)
        if 0 <= x < W and 0 <= y < Hh:
            px[x, y] = (ROD2 if k > n // 2 else ROD) + (255,)
    # tay nắm cán (màu da) đè lên gốc cần
    px[hx, hy] = H("ffcbb0") + (255,)
    f.save(act / f"fish-{i}.png")

print("ok")

"""Xe máy góc nhìn 3/4 kiểu LimeZu, 8 hướng (bộ LimeZu không có xe máy nên tự dựng).

Cách làm: xe dựng bằng khối 3D nhỏ (ô 0.5 px), xoay 8 hướng rồi chiếu xiên đúng góc của xe hơi LimeZu
(dọc nén 0.6, cao 1:1). Mỗi chất liệu 3 tông sáng/vừa/tối như LimeZu, viền ngoài màu mực LimeZu.
Người lái là nhân vật LimeZu đã làm (shipper, NPC: cắt ngang hông), dán như tấm phẳng tại yên xe có
chiều sâu, nên tay lái / thùng hàng che người đúng theo hướng. Chân người lái dựng bằng khối màu quần.

Hướng d = 0..7: góc d*45 độ, 0 = đông (phải), 2 = nam (xuống), 4 = tây, 6 = bắc (cùng quy ước góc trong game).
Khung 56x48, gốc (tâm xe trên mặt đất) tại (28, 34).

Ra:
  anim/<xe>-moto.png        8 khung chạy         <xe> = shipper-bike, shipper-bike-wave, shipper-bike-exciter, shipper-bike-dien
  anim/<xe>-moto-idle.png   48 khung (hướng*6 + nhịp thở) dừng xe
  anim/<xe>-moto-coat.png, -coat-idle.png   mặc áo mưa
  anim/<xe>-moto-bn.png, -bn-idle.png       đội mặt nạ bí ngô (bản 1.7)
  anim/<xe>-moto-empty.png  8 khung xe dựng không người
  anim/<xe>-moto-crash.png  32 khung (hướng*4 + k) xe đổ nghiêng
  anim/<xe>-moto-view.png   1 ảnh xem ở gara
  anim/shipper-fallen/sheet.png   4 khung shipper nằm (28x28)
  vehicles/moto/npc-1..8.png, rival-1..2.png, thief.png, thief-bag.png, thief-fallen.png   8 khung
Chạy: python -X utf8 art/src/make_moto_limezu.py"""
import json
import math
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
ANIM = ROOT / "art/final/anim"
OUTV = ROOT / "art/final/vehicles/moto"
OUTV.mkdir(parents=True, exist_ok=True)

FW, FH, OX, OY = 56, 48, 28, 34
KY = 0.6                 # nén chiều sâu (khớp xe hơi LimeZu)
RES = 0.5                # cỡ ô khối
INK = (58, 58, 80, 255)
H = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))


def ramp(l, m, d):
    return (H(l), H(m), H(d))


MAT = {
    "tire": ramp("4a4a5a", "38384a", "2a2a38"),
    "chrome": ramp("e4e8f0", "aab0c0", "7a8090"),
    "seat": ramp("5a5262", "3e3846", "2e2a34"),
    "frame": ramp("7a7c8e", "5a5c6e", "42445a"),
    "lamp": ramp("fff6be", "ffe890", "e0c060"),
    "tail": ramp("ff7a6a", "e03c3c", "a02828"),
    "box": ((0x62, 0xd0, 0xb9), (0x1b, 0x9a, 0x8c), (0x0f, 0x5a, 0x5a)),   # thùng shipper: dấu màu +2 để shop đổi màu
    "pants": ramp("4f5370", "3d4058", "2f3146"),
    "jeans": ramp("5a6e98", "45577e", "33405e"),
    "skinleg": ramp("ffcbb0", "f6ae9f", "d88a80"),
    "rbox": ramp("6ee08a", "34b45a", "1e7a3c"),   # thùng đối thủ (xanh lá)
    "bag": ramp("e8c070", "c08a3a", "8a5a24"),
}
BODY = {
    "red": ramp("ff7a64", "d8463a", "98282a"), "blue": ramp("7ab4ff", "3f78d8", "2a4c98"),
    "black": ramp("6a6a7c", "44445a", "2c2c3c"), "white": ramp("ffffff", "dfe2ea", "a8acbc"),
    "pink": ramp("ffb0c8", "e87aa0", "a84a70"), "green": ramp("8ae08a", "4aa85a", "2c6e3a"),
    "yellow": ramp("ffe27a", "f0b43a", "b07820"), "brown": ramp("d8a070", "a86a40", "6e4426"),
    "silver": ramp("eef0f6", "b8bccc", "80869a"),
}


# ---------- mô hình khối ----------
class Model:
    def __init__(self):
        self.cells = {}  # (i, j, k) -> mat

    def put(self, x, y, z, mat):
        self.cells[(round(x / RES), round(y / RES), round(z / RES))] = mat

    def box(self, x0, x1, y0, y1, z0, z1, mat):
        x = x0
        while x <= x1:
            y = y0
            while y <= y1:
                z = z0
                while z <= z1:
                    self.put(x, y, z, mat)
                    z += RES
                y += RES
            x += RES

    def wheel(self, cx, cz, r, t, mat="tire", hub="chrome"):
        x = cx - r
        while x <= cx + r:
            z = cz - r
            while z <= cz + r:
                d = (x - cx) ** 2 + (z - cz) ** 2
                if d <= r * r:
                    y = -t
                    while y <= t:
                        self.put(x, y, z, hub if d <= (r * .45) ** 2 else mat)
                        y += RES
                z += RES
            x += RES

    def rod(self, p0, p1, rad, mat):
        n = int(max(abs(p1[i] - p0[i]) for i in range(3)) / RES) + 1
        for s in range(n + 1):
            t = s / n
            c = [p0[i] + (p1[i] - p0[i]) * t for i in range(3)]
            self.box(c[0] - rad, c[0] + rad, c[1] - rad, c[1] + rad, c[2] - rad, c[2] + rad, mat)


def bike(kind, body, box=None, riders=1, bag=False, legs="pants"):
    """kind: cub (xe số cũ), wave (xe số), exciter (côn tay thể thao), dien (xe điện)."""
    m = Model()
    m.wheel(9, 4, 4, 1)
    m.wheel(-9, 4, 4, 1)
    sport = kind == "exciter"
    # càng trước + tay lái + đèn pha
    m.rod((9, 0, 4), (6, 0, 13), .5, "frame")
    m.box(5.5, 6.5, -4.5, 4.5, 13, 13.5, "frame")
    m.box(6, 8, -1.5, 1.5, 11, 13, body)
    m.box(8, 8.5, -1, 1, 11.5, 12.5, "lamp")
    if sport:
        m.box(-2, 5, -2.5, 2.5, 8, 12, body)            # bình xăng
        m.box(-3, 3, -1.5, 1.5, 4, 8, "frame")           # khung, máy
        m.box(-10, -1, -2, 2, 10, 11.5, "seat")
        m.box(-13, -6, -2, 2, 8, 10, body)               # đuôi xe vểnh
        m.box(-14, -13, -1, 1, 9, 10, "tail")
    else:
        m.box(3, 6, -3, 3, 4, 12, body)                  # yếm che chân
        m.box(-2, 3, -3, 3, 4, 5, "frame")               # sàn để chân
        m.box(-12, -1, -2.5, 2.5, 7.5, 10, body)         # thân sau (cao hơn bánh cho thấy bánh)
        m.box(-3, -1, -2.5, 2.5, 4, 7.5, body)
        m.box(-10, -1, -2.5, 2.5, 10, 11.5, "seat")
        m.box(-13, -12, -1.5, 1.5, 7, 9, "tail")
        if kind == "cub":
            m.box(-2, 3, -1.5, 1.5, 5, 9, body)          # sống xe cub
    if kind != "dien":
        m.box(-13, -4, 3, 4, 3, 4.5, "chrome")           # ống xả
    for i in range(riders):
        hx = -3 - i * 6
        for s in (-2, 2):                                # đùi, cẳng chân
            m.box(hx, hx + 4, s - .75, s + .75, 9.5, 11.5, legs)
            m.box(hx + 3, hx + 4.5, s - .75, s + .75, 5, 10.5, legs)
    if box:
        m.box(-15, -9, -4, 4, 11.5, 18.5, box)
    if bag:
        m.box(-11, -7, 3.5, 6, 9, 13, "bag")
    return m


# ---------- render ----------
NB = ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))
LIGHT = (-.3, .25, .92)


def surface(m, roll=0.0):
    cells = m.cells
    out = []
    cr, sr = math.cos(roll), math.sin(roll)
    for (i, j, k), mat in cells.items():
        n = [0, 0, 0]
        for d in NB:
            if (i + d[0], j + d[1], k + d[2]) not in cells:
                n[0] += d[0]; n[1] += d[1]; n[2] += d[2]
        if n == [0, 0, 0]:
            continue
        x, y, z = i * RES, j * RES, k * RES
        if roll:
            y, z = y * cr - z * sr, y * sr + z * cr
            n = [n[0], n[1] * cr - n[2] * sr, n[1] * sr + n[2] * cr]
        out.append((x, y, z, n, mat))
    if roll:  # đổ nghiêng: hạ xuống cho chạm đất
        zmin = min(p[2] for p in out)
        out = [(x, y, z - zmin, n, mat) for x, y, z, n, mat in out]
    return out


def project(x, y, z, th):
    c, s = math.cos(th), math.sin(th)
    X, Y = x * c - y * s, x * s + y * c
    return OX + X, OY + KY * Y - z, Y + .6 * z


def render(surf, th, riders=(), pal=MAT):
    col = {}
    dep = {}
    L = LIGHT
    ln = math.sqrt(sum(v * v for v in L))
    c, s = math.cos(th), math.sin(th)
    for x, y, z, n, mat in surf:
        sx, sy, d = project(x, y, z, th)
        p = (int(math.floor(sx)), int(math.floor(sy)))
        if p in dep and dep[p] >= d:
            continue
        nx, ny, nz = n[0] * c - n[1] * s, n[0] * s + n[1] * c, n[2]
        nl = math.sqrt(nx * nx + ny * ny + nz * nz) or 1
        lam = (nx * L[0] + ny * L[1] + nz * L[2]) / (nl * ln)
        tones = pal[mat] if isinstance(mat, str) else mat
        tone = tones[0] if lam > .7 else tones[1] if lam > 0 else tones[2]
        dep[p] = d
        col[p] = tone + (255,)
    bikepx = set(col)
    # người lái: tấm phẳng, đáy giữa tại hông, sâu bằng hông
    for img, hip in riders:
        sx, sy, d = project(*hip, th)
        x0, y0 = int(round(sx - img.width / 2)), int(round(sy - img.height))
        px = img.load()
        for yy in range(img.height):
            for xx in range(img.width):
                a = px[xx, yy]
                if a[3] < 128:
                    continue
                p = (x0 + xx, y0 + yy)
                if p in dep and dep[p] > d + .4:
                    continue
                dep[p] = d + .4
                col[p] = a
                bikepx.discard(p)
    im = Image.new("RGBA", (FW, FH))
    for (x, y), v in col.items():
        if 0 <= x < FW and 0 <= y < FH:
            im.putpixel((x, y), v)
    # nét: viền ngoài quanh xe; nét trong ở chỗ chiều sâu nhảy (chi tiết đè nhau)
    out = im.copy()
    for (x, y) in bikepx:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            q = (x + dx, y + dy)
            if q not in col and 0 <= q[0] < FW and 0 <= q[1] < FH:
                out.putpixel(q, INK)
            elif q in dep and q in bikepx and dep[q] < dep[(x, y)] - 2.5:
                out.putpixel(q, INK)
    return out


# ---------- người lái ----------
def load(p):
    return Image.open(ANIM / p).convert("RGBA")


def upper(img, cut=5):
    """cắt bỏ chân (cut hàng dưới)."""
    return img.crop((0, 0, img.width, img.height - cut))


def head_top(img):
    a = img.getchannel("A").load()
    top = next(y for y in range(img.height) if any(a[x, y] for x in range(img.width)))
    xs = [x for y in range(top, top + 5) for x in range(img.width) if a[x, y]]
    return top, min(xs), max(xs)


def helmet(img, color):
    """mũ bảo hiểm nửa đầu vẽ đè lên tóc."""
    img = img.copy()
    top, x0, x1 = head_top(img)
    lt, md, dk = color
    for y in range(top - 1, top + 4):
        k = y - (top - 1)
        ins = max(0, 2 - k)
        for x in range(x0 + ins, x1 + 1 - ins):
            edge = x in (x0 + ins, x1 - ins) or y == top - 1
            img.putpixel((x, y), INK if edge else (lt if x < (x0 + x1) // 2 - 1 and y < top + 2 else md) + (255,))
    for x in range(x0, x1 + 1):
        img.putpixel((x, top + 4), dk + (255,))
    return img


def rider_frames(prefix, fi=0, deco=None):
    """ảnh thân trên cho 8 hướng: nam = mặt trước, bắc = lưng, còn lại = nghiêng (lật cho hướng tây)."""
    down, side, up = (load(f"{prefix}-down/f{fi}.png"), load(f"{prefix}-side/f{fi}.png"), load(f"{prefix}{'-cycle' if prefix.startswith('shipper-') else ''}/f{fi}.png"))
    if deco:
        down, side, up = deco(down), deco(side), deco(up)
    down, side, up = upper(down), upper(side), upper(up)
    flip = side.transpose(Image.FLIP_LEFT_RIGHT)
    return [side, side, down, flip, flip, flip, up, side]


TH = [d * math.pi / 4 for d in range(8)]


def strip(frames, path):
    st = Image.new("RGBA", (FW * len(frames), FH))
    for i, f in enumerate(frames):
        st.alpha_composite(f, (i * FW, 0))
    st.save(path)


def hips(n):
    return [(-3 - i * 6 + .5, 0, 10.5) for i in range(n)]


# ---------- shipper: 4 đời xe ----------
SHIP = {"shipper-bike": ("cub", "red"), "shipper-bike-wave": ("wave", "blue"),
        "shipper-bike-exciter": ("exciter", "black"), "shipper-bike-dien": ("dien", "white")}
COAT = (H("8ec8f0"), H("5a9ad8"), H("3a6aa8"))
TEAL = [(0x0f, 0x5a, 0x58), (0x1b, 0x9a, 0x8a), (0x62, 0xd0, 0xb7)]


def raincoat(img):
    """áo mưa xanh trùm áo khoác (giữ mũ bảo hiểm có dấu để shop đổi màu)."""
    img = img.copy()
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = px[x, y]
            for k, t in enumerate(TEAL):
                if (r, g, b) == t:
                    px[x, y] = COAT[2 - k] + (a,)
    return img


SHIP_PRE = "shipper-idle"
for name, (kind, colr) in SHIP.items():
    m = bike(kind, BODY[colr], box="box")
    surf = surface(m)
    for coat in (False, True):
        deco = raincoat if coat else None
        r0 = rider_frames(SHIP_PRE, 0, deco)
        ride = [render(surf, TH[d], [(r0[d], hips(1)[0])]) for d in range(8)]
        idle = []
        for d in range(8):
            for fi in range(6):
                rf = rider_frames(SHIP_PRE, fi, deco)
                idle.append(render(surf, TH[d], [(rf[d], hips(1)[0])]))
        suf = "-coat" if coat else ""
        strip(ride, ANIM / f"{name}-moto{suf}.png")
        strip(idle, ANIM / f"{name}-moto{suf}-idle.png")
        if not coat and (ANIM / "shipperbn-idle-down/f0.png").exists():  # bản 1.7: đội mặt nạ bí ngô (make_lz_pumpkin_mask.py) chạy xe trên Đồi Sương Mù
            rb = rider_frames("shipperbn-idle", 0)
            strip([render(surf, TH[d], [(rb[d], hips(1)[0])]) for d in range(8)], ANIM / f"{name}-moto-bn.png")
            strip([render(surf, TH[d], [(rider_frames("shipperbn-idle", fi)[d], hips(1)[0])]) for d in range(8) for fi in range(6)], ANIM / f"{name}-moto-bn-idle.png")
        if not coat:
            ride[1].crop(ride[1].getbbox()).save(ANIM / f"{name}-moto-view.png")
    mt = bike(kind, BODY[colr], box="box", riders=0)
    st = surface(mt)
    strip([render(st, TH[d]) for d in range(8)], ANIM / f"{name}-moto-empty.png")
    crash = []
    rolls = [surface(mt, r) for r in (.45, 1.0, 1.45)]
    for d in range(8):
        crash.append(render(surf, TH[d], [(r0[d], hips(1)[0])]))
        for rs in rolls:
            crash.append(render(rs, TH[d]))
    strip(crash, ANIM / f"{name}-moto-crash.png")
    print(name)

# shipper ngã nằm ra đường (mặt trước xoay ngang)
lie = load("shipper-idle-down/f0.png").rotate(90, expand=True)
fr = Image.new("RGBA", (28 * 4, 28))
for i in range(4):
    fr.alpha_composite(lie, (i * 28 + (28 - lie.width) // 2, (28 - lie.height) // 2 + (1 if i == 3 else 0)))
(ANIM / "shipper-fallen").mkdir(exist_ok=True)
fr.save(ANIM / "shipper-fallen/sheet.png")

# ---------- NPC ----------
HELM = [BODY["red"], BODY["white"], BODY["yellow"], BODY["blue"], BODY["pink"], BODY["black"]]
NPCS = [  # (người, mũ, đời xe, màu xe, quần)
    ("man", 0, "wave", "red", "jeans"), ("girl", 4, "dien", "pink", "pants"), ("uncle", 1, "cub", "brown", "pants"),
    ("nonla", None, "cub", "blue", "pants"), ("man", 5, "exciter", "black", "jeans"), ("girl", 1, "wave", "white", "jeans"),
    ("uncle", 2, "wave", "silver", "pants"), ("man", 3, "dien", "green", "pants"),
]
for i, (who, hm, kind, colr, legs) in enumerate(NPCS, 1):
    deco = (lambda im, c=HELM[hm]: helmet(im, c)) if hm is not None else None
    rf = rider_frames(f"ped-{who}-idle", 0, deco)
    s = surface(bike(kind, BODY[colr], legs=legs))
    strip([render(s, TH[d], [(rf[d], hips(1)[0])]) for d in range(8)], OUTV / f"npc-{i}.png")


# đối thủ: shipper áo xanh lá, thùng xanh lá
def green(img):
    img = img.copy()
    px = img.load()
    G = [H("1e7a3c"), H("34b45a"), H("6ee08a")]
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = px[x, y]
            for k, t in enumerate(TEAL):
                if r == t[0] and g == t[1] and b - t[2] in (0, 1):
                    px[x, y] = G[k] + (a,)
    return img


for i, kind in enumerate(("wave", "exciter"), 1):
    rf = rider_frames(SHIP_PRE, 0, green)
    s = surface(bike(kind, BODY["green" if i == 1 else "black"], box="rbox"))
    strip([render(s, TH[d], [(rf[d], hips(1)[0])]) for d in range(8)], OUTV / f"rival-{i}.png")

# cướp: hai đứa một xe (đứa sau ôm túi giật được)
ta = rider_frames("ped-man-idle", 0, lambda im: helmet(im, BODY["black"]))
tb = rider_frames("ped-uncle-idle", 0, lambda im: helmet(im, BODY["red"]))
for name, bag in (("thief", False), ("thief-bag", True)):
    s = surface(bike("exciter", BODY["black"], riders=2, bag=bag, legs="jeans"))
    hp = hips(2)
    strip([render(s, TH[d], [(tb[d], hp[1]), (ta[d], hp[0])]) for d in range(8)], OUTV / f"{name}.png")
s = surface(bike("exciter", BODY["black"], riders=0), 1.45)
strip([render(s, TH[d]) for d in range(8)], OUTV / "thief-fallen.png")

(OUTV / "moto.json").write_text(json.dumps({"frame": [FW, FH], "origin": [OX, OY], "dirs": "d*45 độ, 0 = đông, 2 = nam"}, ensure_ascii=False), encoding="utf-8")
print("ok")

# ---------- thay ảnh cũ cùng tên trong art/final/vehicles (nhìn từ sau, xe đi lên) ----------
# các mini-game và chỗ còn gọi tên cũ sẽ ra hình mới; game chính dùng dải 8 hướng ở trên.
V = ROOT / "art/final/vehicles"
UP = 6  # hướng bắc


def frame_of(path, d):
    im = Image.open(path).convert("RGBA").crop((d * FW, 0, d * FW + FW, FH))
    return im.crop(im.getbbox())


OLD = {
    "npc-bike": OUTV / "npc-1.png", "bike-electric": OUTV / "npc-2.png", "rival-bike": OUTV / "rival-1.png", "rival-push": OUTV / "rival-1.png", "bike-sport": ANIM / "shipper-bike-exciter-moto.png",
    "thief-bike": OUTV / "thief.png", "thief-bike-bag": OUTV / "thief-bag.png", "thief-bike-fallen": OUTV / "thief-fallen.png",
    "shipper-bike": ANIM / "shipper-bike-moto.png", }
for name, src in OLD.items():
    frame_of(src, UP).save(V / f"{name}.png")
print("final cũ đã thay:", len(OLD))

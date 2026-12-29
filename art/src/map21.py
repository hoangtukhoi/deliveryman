"""Khung dựng cảnh vật cho các map thành phố (bản 2.1, chỉ bản giờ thật). Bố cục từng map nằm trong map21_phuong.py; chạy: python -X utf8 art/src/make_map21.py [số map...]

Đầu vào: art/work/map21/goc/m<k>.json (bố cục thật của map cũ, do ShipperSaiGon.exe -shot toancanh<k> ghi ra): đường, nhà, cây, chỗ bấm được. Mấy thứ đó giữ nguyên.
Đầu ra:  art/final/map21/<mã map>.json, -o.png (ô nền không trùng nhau), -d.png (đồ vật); game đọc bằng Canh.cs.
Hình: LimeZu Modern Exteriors (credit bắt buộc), lau sậy với sen Gemini có sẵn của Bãi Sông Lau. Không vẽ thêm hình nào bằng code.
"""
import json
import math
import random
import shutil
import sys
from pathlib import Path

import numpy as np
from PIL import Image

import make_song21 as M
import song21_layout as SL

ROOT = M.ROOT
TS, ME, T = M.TS, M.ME, 16
AN = ME / "Animated_16x16/Animated_sheets_16x16"
GOC = ROOT / "art/work/map21/goc"
OUT = ROOT / "art/final/map21"
RES = ROOT / "unity/ShipperSaiGon/Assets/Resources/Art/map21"
BLD = ROOT / "art/final/buildings"
S7 = 7                                     # dải sông mỗi bên 7 ô
AB = "#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[]^_`abcdefghijklmnopqrstuvwxyz{|}~"

THEME = {"tp": ("3_City_Props_Singles_16x16", "ME_Singles_City_Props_16x16_"), "vu": ("17_Garden_Singles_16x16", "ME_Singles_Garden_16x16_"),
         "tr": ("11_Camping_Singles_16x16", "ME_Singles_Camping_16x16_"), "bi": ("21_Beach_Singles_16x16", ""), "ho": ("14_Swimming_Pool_Singles_16x16", "ME_Singles_Swimming_Pool_16x16_"),
         "vi": ("7_Villas_Singles_16x16", "ME_Singles_Villas_16x16_"), "xe": ("10_Vehicles_Singles_16x16", "ME_Singles_Vehicles_16x16_"), "sc": ("13_School_Singles_16x16", "ME_Singles_School_16x16_"),
         "gs": ("6_Garage_Sales_Singles_16x16", "ME_Singles_Garage_Sales_16x16_"), "wo": ("8_Worksite_Singles_16x16", "ME_Singles_Worksite_16x16_"), "te": ("1_Terrains_and_Fences_Singles_16x16", "ME_Singles_Terrains_and_Fences_16x16_"),
         "nh": ("24_Additional_Houses_Singles_16x16", "24_Additional_Houses_"), "ma": ("19_Graveyard_Singles_16x16", "ME_Singles_Graveyard_16x16_"), "of": ("16_Office_Singles_16x16", "ME_Singles_Office_16x16_")}
_files, _pic = {}, {}


def pic(key):
    """'vu:Bush_18' -> ảnh LimeZu đã cắt sát hình; 'an:Tên@khung' tờ khung ngang; 'f:đường dẫn' ảnh trong art/final"""
    if key in _pic:
        return _pic[key]
    th, n = key.split(":", 1)
    if th == "f":
        im = Image.open(ROOT / "art/final" / (n + ".png")).convert("RGBA")
    else:
        d, pre = THEME[th]
        if th not in _files:
            _files[th] = {p.stem: p for p in (TS / d).glob("*.png")}
        F = _files[th]
        for c in (pre + n, pre + n + "_16x16", n, "ME_Singles_" + n, f"{d.split('_Singles')[0]}_16x16_{n}", f"24_Additional_Houses_{n}_16x16"):
            if c in F:
                im = Image.open(F[c]).convert("RGBA"); break
        else:
            raise SystemExit(f"không có hình {key}; gần giống: " + ", ".join(k for k in F if n.split("_")[0].lower() in k.lower())[:600])
    b = im.getbbox()
    _pic[key] = im.crop(b)
    return _pic[key]


def anim(name, fw, sel=None):
    im = Image.open(AN / name).convert("RGBA")
    n = im.width // fw
    fr = [im.crop((i * fw, 0, i * fw + fw, im.height)) for i in (sel or range(n))]
    bb = [f.getbbox() for f in fr if f.getbbox()]
    b = (min(x[0] for x in bb), min(x[1] for x in bb), max(x[2] for x in bb), max(x[3] for x in bb))
    return [f.crop(b) for f in fr]


def tile(x, y, w=1, h=1, sheet="1_Terrains_and_Fences_16x16"):
    im = _pic.setdefault("sheet:" + sheet, None) or Image.open(TS / (sheet + ".png")).convert("RGBA")
    _pic["sheet:" + sheet] = im
    return im.crop((x * 16, y * 16, (x + w) * 16, (y + h) * 16))


GRASS = M.DIRT[2]["N"].getpixel((0, 0))
FULL = Image.new("RGBA", (16, 16), GRASS)


def _kit(x, y, dx, dy):
    b = M.block_set(x, y); b["full"] = FULL
    return (None, M.diag_set(dx, dy), b, False)


LAWN = _kit(0, 256, 80, 256)      # cỏ viền đá
TURF = _kit(0, 176, 80, 176)      # cỏ viền xanh sậm, nền trong suốt
# đường đất: tờ Terrains có bộ "cỏ trên đất cam" (0,6); đổi bảng màu sang đất nâu (0,30) hay đất xám với cỏ úa (0,50), lấy đúng màu của hai bộ đó
_NAU = {(202, 136, 84): (170, 143, 90), (199, 140, 89): (170, 143, 90), (193, 132, 85): (170, 143, 90), (187, 124, 81): (161, 125, 80), (126, 72, 66): (107, 80, 82), (154, 86, 73): (139, 100, 82), (181, 117, 77): (161, 125, 80), (168, 95, 70): (147, 107, 76)}
_XAM = {(202, 136, 84): (162, 145, 119), (199, 140, 89): (162, 145, 119), (193, 132, 85): (162, 145, 119), (187, 124, 81): (143, 129, 112), (126, 72, 66): (97, 80, 80), (154, 86, 73): (118, 101, 94), (181, 117, 77): (143, 129, 112), (168, 95, 70): (133, 111, 94),
        (71, 151, 87): (96, 125, 101), (83, 166, 93): (119, 141, 121), (55, 133, 78): (74, 115, 86), (121, 161, 92): (129, 151, 114), (52, 85, 93): (56, 80, 86), (57, 102, 89): (62, 92, 84), (45, 114, 86): (66, 102, 86)}


def doi_mau(im, bang):
    a = np.asarray(im.convert("RGBA")).copy(); g = a.copy()
    for cu, moi in bang.items():
        a[(g[..., :3] == np.array(cu)).all(-1), :3] = moi
    return Image.fromarray(a)


def suong(im):
    """màu của hình rời sao cho sau khi game nhân (.78, .8, .92) thì khớp nền đã pha sương trong World.cs"""
    a = np.asarray(im.convert("RGBA")).astype(int).copy(); r, g, b = a[..., 0], a[..., 1], a[..., 2]; l = (r * 3 + g * 5 + b * 2) // 10
    q = np.stack([(r + l) * 36 // 100 + 18, (g + l) * 36 // 100 + 18, (b + l) * 40 // 100 + 30], -1) / np.array([.78, .8, .92])
    a[..., :3] = np.clip(np.rint(q), 0, 255); return Image.fromarray(a.astype(np.uint8))


def _co_dat(bang):
    f = lambda q: doi_mau(q, bang)
    b = {k: f(v) for k, v in M.block_set(0, 96).items()}; b["full"] = f(FULL)
    return (None, {k: tuple(f(q) for q in v) for k, v in M.diag_set(80, 96).items()}, b, False)


CO_DAT = {"nau": _co_dat(_NAU), "xam": _co_dat(_XAM)}
DAT_DAC = {"nau": Image.new("RGBA", (16, 16), (170, 143, 90, 255)), "xam": Image.new("RGBA", (16, 16), (162, 145, 119, 255))}
STONE = [tile(25 + i, 9 + j) for j in range(2) for i in range(2)]      # đá lát lớn
BRICK = [tile(27 + i, 9 + j) for j in range(2) for i in range(2)]      # gạch xương cá


class City:
    def __init__(self, k):
        self.k = k
        d = json.loads((GOC / f"m{k}.json").read_text(encoding="utf-8"))
        self.id, self.W, self.H, self.grid = d["id"], d["W"], d["H"], d["grid"]
        self.lots, self.trees, self.stops, self.solids, self.blocks, self.carts = d["lots"], d["trees"], d["stops"], d["solids"], d["blocks"], d["carts"]
        self.NX, self.NY = self.W + S7 * 2, self.H
        self.PW, self.PH = self.NX * 16, self.NY * 16
        z = lambda: [[False] * self.NX for _ in range(self.NY)]
        self.pave, self.pave2 = {}, {}       # gạch nằm dưới cát; gạch, ván nằm trên cát
        self.lawn, self.turf, self.dirt, self.water, self.deep, self.soil = z(), z(), z(), z(), z(), z()
        self.cat, self.bien = z(), z()
        self.nen_cat = set()                 # ô cát đặc (bãi biển), lót dưới mép sóng
        self.flat = []                       # (ảnh, x, y góc trên trái) nướng vào nền sau cùng
        self.do, self.chan, self.den, self.con, self.nguoi, self.vo, self.bo, self.cua = [], [], [], [], [], [], [], []
        self.an = set()
        self.sp = {}
        self.rnd = random.Random(900 + k)
        self.notuft = z()
        self.kieu_dat = None                 # "nau" | "xam": map đường đất, không vỉa hè (nen_dat)
        self.occ = np.zeros((self.PH, self.PW), bool)
        self._song = {}
        self.shells = [l[0] for l in self.lots]
        for l in self.lots:
            self.stampocc(l[0], l[1], l[3])

    def stampocc(self, shell, left, bottom):
        a = np.asarray(Image.open(BLD / (shell + ".png")).convert("RGBA"))[..., 3] > 0
        x0, y0 = int(round(left)) + S7 * 16, int(round(bottom)) - a.shape[0]
        a = a[max(0, -y0):]; y0 = max(0, y0)
        self.occ[y0:y0 + a.shape[0], x0:x0 + a.shape[1]] |= a[:self.PH - y0, :self.PW - x0]

    # ---- ô: (bx, by) là khối, lx, ly là ô trong khối (0..17)
    def cells(self, bx, by, x0, y0, x1, y1):
        for ly in range(y0, y1):
            for lx in range(x0, x1):
                yield S7 + bx * 22 + 4 + lx, by * 22 + 4 + ly

    def fill(self, m, bx, by, x0, y0, x1, y1, v=True):
        for x, y in self.cells(bx, by, x0, y0, x1, y1):
            m[y][x] = v

    def paving(self, tiles, bx, by, x0, y0, x1, y1, tren=False):
        n = int(math.sqrt(len(tiles)))
        for x, y in self.cells(bx, by, x0, y0, x1, y1):
            (self.pave2 if tren else self.pave)[(x, y)] = tiles[(y % n) * n + x % n]

    def do_gach(self, bx, by, x0, y0, x1, y1, x=304, y=672):
        """lối lát gạch tàu đỏ (bộ ô viền của tờ Terrains), nằm trên lớp gạch nền"""
        blk = M.block_set(x, y)
        for X, Y in self.cells(bx, by, x0, y0, x1, y1):
            lx, ly = X - S7 - bx * 22 - 4, Y - by * 22 - 4
            v = "N" if ly == y0 else "S" if ly == y1 - 1 else ""; h = "W" if lx == x0 else "E" if lx == x1 - 1 else ""
            self.pave2[(X, Y)] = blk[v + h or "full"]

    def nen_dat(self, mau="nau", seed=1, lom=2):
        """đường nhựa, vỉa hè -> đường đất mép cỏ. Lưới đường của game giữ nguyên, chỉ đổi hình. lom: mỗi cạnh khối bị đất lẹm vô mấy chỗ"""
        self.kieu_dat = mau; r = random.Random(seed)
        for y in range(self.NY):
            for x in range(self.W):
                if self.grid[y][x] != "1":
                    self.lawn[y][x + S7] = True
        ne = [(s[1], s[2]) for s in self.stops] + [(l[9], l[10]) for l in self.lots]
        for bx, by, _ in self.blocks:
            for lx, ly in ((0, 0), (17, 0), (0, 17), (17, 17)):      # góc khối vát tròn
                self.fill(self.lawn, bx, by, lx, ly, lx + 1, ly + 1, False)
            for canh in range(4):
                for _ in range(lom):
                    n = r.randrange(3, 6); u = r.randrange(2, 16 - n)
                    box = (u, 0, u + n, 1) if canh == 0 else (u, 17, u + n, 18) if canh == 1 else (0, u, 1, u + n) if canh == 2 else (17, u, 18, u + n)
                    mx, my = self.P(bx, by, (box[0] + box[2]) / 2, (box[1] + box[3]) / 2)
                    if any(abs(a - mx) < n * 8 + 10 and abs(b - my) < n * 8 + 10 for a, b in ne) or r.random() < .35:
                        continue
                    self.fill(self.lawn, bx, by, *box, False)

        # dải cỏ giữa hai vệt bánh xe, chừa ngã tư
        for q0 in range(0, max(self.W, self.H), 22):
            for t0 in range(4, max(self.W, self.H), 22):
                for doc in (0, 1):
                    dai, rong = (self.H, self.W) if doc else (self.W, self.H)
                    if q0 + 3 >= rong or t0 >= dai:
                        continue
                    t = t0 + r.randrange(1, 4)
                    while t < t0 + 15:
                        n = r.randrange(4, 11); e = min(t + n, t0 + 17); a = q0 + 1 + r.randrange(2); b = q0 + 3 - (a - q0)
                        # một dải mảnh, có đoạn phình thêm một ô: đầu này lệch bên này, đầu kia lệch bên kia
                        g0, g1 = (t + r.randrange(1, 3), e - r.randrange(1, 3)) if r.random() < .6 else (e, e)
                        for u in range(t, e):
                            for q in (a, b):
                                if q == b and not g0 <= u < g1:
                                    continue
                                x, y = (q, u) if doc else (u, q)
                                if self.grid[y][x] == "1":
                                    self.lawn[y][x + S7] = True
                        t += n + r.randrange(2, 6)

    def P(self, bx, by, lx, ly):
        """ô trong khối (lẻ được) -> px của map"""
        return round((bx * 22 + 4 + lx) * 16), round((by * 22 + 4 + ly) * 16)

    # ---- đồ vật
    def add(self, name, im, fps=0):
        if name not in self.sp:
            self.sp[name] = (im if isinstance(im, list) else [im], fps)
        return name

    def put(self, key, x, y, solid=None, kind=0, so=0, flip=False, fr=None, fps=0):
        """key: tên hình (xem pic) hoặc tên đã add; (x, y) giữa chân, px map. solid: bề dày chân (px) chặn đường, hoặc (rộng, dày)"""
        if key not in self.sp:
            self.add(key, fr if fr else pic(key), fps)
        w = self.sp[key][0][0].width
        self.do.append([key, int(x), int(y), kind | (4 if flip else 0), so])
        if solid:
            sw, sd = solid if isinstance(solid, tuple) else (w - 4, solid)
            self.solid(x - sw / 2, y - sd, sw, sd)

    def solid(self, x, y, w, h):
        self.chan.append([int(round(x)), int(round(y)), int(round(w)), int(round(h))])

    def ground(self, key, x, y):
        """hình thấp nằm sát đất: nướng vào nền, (x, y) giữa đáy, px map"""
        im = pic(key) if isinstance(key, str) else key
        self.flat.append((im, int(x - im.width / 2) + S7 * 16, int(y - im.height)))

    def light(self, x, y, r, off=0):
        self.den.append([int(x), int(y), int(r), off])

    def folk(self, kind, x, y, d=0, h0=7, h1=18, rain=0, so=0):
        """d: 0 nhìn ra trước, 1 quay lưng, 2 phải, 3 trái; cộng 4 là đang ngồi. so: xếp lớp cộng thêm"""
        self.nguoi.append([kind, int(x), int(y), d, h0, h1, rain, so])

    # ---- ai đứng ngay ghế thì cho ngồi xuống ghế đó
    GHE = {"tp:Bench_1": ("truoc", 2), "tp:Bench_7": ("truoc", 2), "tp:Bench_2": ("truoc", 3), "tp:Bench_3": ("trai", 1), "tp:Bench_4": ("phai", 1), "tp:Bench_5": ("trai", 2), "tp:Bench_6": ("phai", 2),
           "tr:Chair_9": ("phai", 1), "tr:Chair_10": ("phai", 1), "tr:Chair_12": ("phai", 1), "tr:Chair_13": ("trai", 1), "tr:Chair_14": ("trai", 1), **{f"tr:Chair_{i}": ("truoc", 1) for i in (1, 2, 3, 5, 7)},
           "tr:Cut_Wood_Bench_1": ("goc", 1), "tr:Cut_Wood_Bench_2": ("goc", 2), "xe:Street_Food_Chair_1": ("dau", 1)}

    def cho_ngoi(self, q, i, d):
        """chỗ thứ i của ghế q -> (x, y gót chân, hướng ngồi, xếp lớp cộng thêm)"""
        key, sx, sy, k, _ = q; kieu, n = self.GHE[key]; bang = key.startswith("tp:Bench"); lech = [0] if n == 1 else [-7, 7] if n == 2 else [-13, 0, 13]
        if kieu in ("goc", "dau"):                              # khúc gỗ, ghế đẩu: quay về đống lửa, cái bàn gần nhất
            gan = [(abs(a[1] - sx) + abs(a[2] - sy), a[1] - sx) for a in self.do if (a[0].startswith("lua") if kieu == "goc" else "Food_Table" in a[0]) and abs(a[1] - sx) < 60 and abs(a[2] - sy) < 44]
            ben = min(gan)[1] if gan else {2: 9, 3: -9}.get(d, 0)
            return (sx, sy - 2, 6 if ben > 0 else 7, 4) if abs(ben) > 5 else (sx + (lech[i] if n > 1 else 0), sy + 1, 4, 1)
        if kieu == "truoc":
            return (sx + lech[i], sy + 2, 4, 0) if bang else (sx, sy - 1, 4, 3)
        phai = (kieu == "phai") != bool(k & 4); s = 1 if phai else -1
        return (sx + 2 * s, sy - 13 - 14 * i, 6 if phai else 7, 15 + 13 * i) if bang else (sx + s, sy - 3, 6 if phai else 7, 5)

    def che(self, x, y, so):
        """có món nào đứng trước che mất chân người ngồi ở đây không"""
        for n, a, b, k, s in self.do:
            q = self.sp[n][0][0]
            if k & 3 or b + s <= y + so or abs(a - x) > q.width / 2 + 7 or b - q.height > y:
                continue
            m = np.asarray(q)[..., 3] > 0; m = m[:, ::-1] if k & 4 else m; X, Y = int(x - a + q.width / 2), int(y - b + q.height); o = m[max(0, Y - 6):max(0, Y), max(0, X - 6):max(0, X + 7)]
            if o.sum() > 6:
                return n
        return None

    def ngoi_ghe(self):
        dung, sua, bo = set(), 0, []
        ghe = [q for q in self.do if q[0] in self.GHE]
        def lay(q, d):
            for i in sorted(range(self.GHE[q[0]][1]), key=lambda i: abs(i - .4)):
                t = self.cho_ngoi(q, i, d)
                if (id(q), i) not in dung and not self.che(t[0], t[1], t[3]):
                    return i, t
        for p in list(self.nguoi):
            if p[3] >= 4 or any(v in p[0] for v in ("ghost", "pumpkin", "masheet")):
                continue
            gan = [q for q in ghe if abs(q[1] - p[1]) <= self.sp[q[0]][0][0].width / 2 + 5 and (-40 if q[0][-1] in "3456" and "tp:Bench" in q[0] else -11) <= p[2] - q[2] <= 13]
            if not gan:
                continue
            q = min(gan, key=lambda q: abs(q[1] - p[1]) + abs(q[2] - p[2])); c = lay(q, p[3])
            if not c:                                            # ghế này bị bồn hoa, xe đẩy che mất chân: qua băng ghế khác còn trống
                for q in sorted((v for v in ghe if self.GHE[v[0]][0] == "truoc" and "Bench" in v[0]), key=lambda v: abs(v[1] - p[1]) + abs(v[2] - p[2])):
                    c = lay(q, 0)
                    if c:
                        break
            if not c:
                if self.che(p[1], p[2], 0):                      # đứng cũng bị che chân thì thôi khỏi đặt người
                    bo.append(p[0]); self.nguoi.remove(p)
                continue
            i, (x, y, h, so) = c; dung.add((id(q), i)); p[1], p[2], p[3], p[7] = int(x), int(y), h, so; sua += 1
        print(f"  ngồi ghế: {sua} người" + (f", bớt {len(bo)} (ghế nào cũng bị che)" if bo else ""))

    def mob(self, name, x, y, w, h, v, swim=0, h0=6, h1=18):
        self.con.append([name, int(x), int(y), int(w), int(h), v, swim, h0, h1])

    # ---- cây
    def hide_trees(self, bx, by, keep_ring=True):
        x0, y0 = (bx * 22 + 4) * 16, (by * 22 + 4) * 16
        for i, (n, x, y) in enumerate(self.trees):
            lx, ly = (x - x0) / 16, (y - y0) / 16
            if 0 <= lx <= 18 and 0 <= ly <= 18:
                ring = ly < 1.05 or lx < 1 or lx > 17
                if not (keep_ring and ring):
                    self.an.add(i)

    # ---- sông hai bên
    def strip_x(self, side, c):
        return S7 - 1 - c if side < 0 else self.W + S7 + c

    def river(self, side, near, far):
        """near[y], far[y]: bề rộng bờ gần / bờ xa tính bằng ô"""
        for y in range(self.NY):
            for c in range(S7):
                x = self.strip_x(side, c)
                self.lawn[y][x] = True
                self.water[y][x] = near[y] <= c < S7 - far[y]

    # ---- dựng nền
    def bake(self):
        M.NX, M.NY = self.NX, self.NY
        img = Image.new("RGBA", (self.PW, self.PH))
        if self.kieu_dat:
            for y in range(self.NY):
                for x in range(self.NX):
                    img.paste(DAT_DAC[self.kieu_dat], (x * 16, y * 16))
            self.vet_duong(img)
        for (x, y), t in self.pave.items():
            img.paste(t, (x * 16, y * 16))
        for x, y in self.nen_cat:
            img.paste(CAT_DAC, (x * 16, y * 16))
        if any(any(r) for r in self.cat):
            M.compose(img, self.cat, CAT)
        for (x, y), t in self.pave2.items():
            img.alpha_composite(t, (x * 16, y * 16))
        M.compose(img, self.lawn, CO_DAT[self.kieu_dat] if self.kieu_dat else LAWN)
        M.compose(img, self.turf, TURF)
        g = [[self.lawn[y][x] or self.turf[y][x] for x in range(self.NX)] for y in range(self.NY)]
        self.decor(img, g)
        shore = M.compose(img, self.water, M.BANK)
        for (x, y), n in sorted(shore.items()):
            if n in M.PIECES and not self.bridge(x, y):
                self.bo.append([x - S7, y, M.PIECES.index(n)])
        M.compose(img, self.deep, M.DEEP)
        if any(any(r) for r in self.bien):
            for (x, y), n in sorted(M.compose(img, self.bien, SEA).items()):
                if n in M.PIECES and not self.bridge(x, y):
                    self.bo.append([x - S7, y, 20 + M.PIECES.index(n)])
                elif n is None:
                    img.paste(SEA_FULL[(y % 2) * 2 + x % 2], (x * 16, y * 16))
        M.compose(img, self.dirt, M.DIRT)
        self.pebbles(img)
        if any(any(r) for r in self.soil):
            bed = Image.new("RGBA", img.size); M.compose(bed, self.soil, M.CLAY)
            img.alpha_composite(SL.tone(bed, lambda c: np.where((c[..., 0:1] > c[..., 1:2]), c * np.array([.72, .70, .74]) + np.array([6, 4, 6]), c)))
        for im, x, y in self.flat:
            bx = (max(0, -x), max(0, -y), min(im.width, self.PW - x), min(im.height, self.PH - y))
            if bx[2] > bx[0] and bx[3] > bx[1]:
                img.alpha_composite(im.crop(bx), (max(0, x), max(0, y)))
        self.img = img

    def co_cau(self, side):
        """dải bên này có cầu sang map bên cạnh không"""
        return (self.k > 0 if self.k < 5 else False) if side < 0 else self.k < 4

    def bridge(self, x, y):
        return (x < S7 and self.co_cau(-1) or x >= self.W + S7 and self.co_cau(1)) and 43 <= y <= 48

    def decor(self, img, g):
        """mảng cỏ sáng, túm cỏ: rải theo cụm"""
        rnd = self.rnd
        big = [M.sheet.crop((400, 16, 432, 32)), M.sheet.crop((432, 16, 464, 32))]
        small = [M.sheet.crop((x, 32, x + 16, 48)) for x in (400, 416, 432)]
        if not hasattr(City, "_tuft"):
            tu = []
            for p in sorted((TS / "1_Terrains_and_Fences_Singles_16x16").glob("*Grass*.png")):
                im = Image.open(p).convert("RGBA")
                if im.size != (16, 16) or im.getextrema()[3][0] < 255:
                    continue
                px = list(im.getdata()); same = sum(1 for q in px if q == GRASS) / 256
                if .8 < same < .985 and all(q[1] > q[0] + 20 and q[1] > q[2] for q in px):
                    a = np.asarray(im).copy(); a[(a[..., :3] == np.array(GRASS[:3])).all(-1), 3] = 0
                    tu.append(Image.fromarray(a))
            City._tuft = tu
        bad = lambda x, y: self.water[y][x] or self.dirt[y][x] or self.soil[y][x] or self.notuft[y][x]
        free = lambda x, y: 0 <= x < self.NX and 0 <= y < self.NY and g[y][x] and not bad(x, y)
        clear = lambda x, y: all(free(x + i, y + j) for i in (-1, 0, 1) for j in (-1, 0, 1))
        noise = lambda x, y: math.sin(x * .55 + 1.3 + self.k) + math.sin(y * .7 + .4) + math.sin((x + y) * .33 + self.k * 2)
        for y in range(1, self.NY - 1):
            for x in range(1, self.NX - 1):
                if not clear(x, y):
                    continue
                if noise(x, y) > .3:
                    r = rnd.random(); jx, jy = rnd.randrange(-6, 7), rnd.randrange(-6, 7)
                    if r < .15 and clear(x + 1, y):
                        img.alpha_composite(rnd.choice(big), (x * 16 + jx, y * 16 + jy))
                    elif r < .32:
                        img.alpha_composite(rnd.choice(small), (x * 16 + jx, y * 16 + jy))
                if rnd.random() < (.34 if noise(x * 1.7, y * 1.3 + 2) > .2 else .1):
                    img.alpha_composite(rnd.choice(City._tuft), (x * 16 + rnd.randrange(-5, 6), y * 16 + rnd.randrange(-5, 6)))

    def vet_duong(self, img):
        """đường đất: vết bánh xe, sỏi, cỏ dại giữa đường (hình rải đất của tờ Terrains, đổi màu theo nền)"""
        b = _NAU if self.kieu_dat == "nau" else _XAM; f = lambda q: doi_mau(q, b)
        vet = [f(M.sheet.crop((x, 48, x + 16, 64))) for x in (464, 480, 496)]
        soi = [f(SL.crop(Image.open(TS / f"1_Terrains_and_Fences_Singles_16x16/ME_Singles_Terrains_and_Fences_16x16_Props_Dirt_{i}.png").convert("RGBA"))) for i in range(1, 11)]
        r = random.Random(self.k * 13 + 5)
        for y in range(self.NY):
            for x in range(self.W):
                if self.grid[y][x] != "1":
                    continue
                u = r.random()
                if u < .07:
                    img.alpha_composite(r.choice(vet), ((x + S7) * 16, y * 16))
                elif u < .15:
                    d = r.choice(soi); img.alpha_composite(d, ((x + S7) * 16 + r.randrange(0, max(1, 17 - d.width)), y * 16 + r.randrange(0, max(1, 17 - d.height))))

    def pebbles(self, img):
        D = [SL.crop(Image.open(TS / f"1_Terrains_and_Fences_Singles_16x16/ME_Singles_Terrains_and_Fences_16x16_Props_Dirt_{i}.png").convert("RGBA")) for i in range(1, 11)]
        for y in range(1, self.NY - 1):
            for x in range(1, self.NX - 1):
                if self.dirt[y][x] and all(self.dirt[y + j][x + i] for i in (-1, 0, 1) for j in (-1, 0, 1)) and self.rnd.random() < .16:
                    d = self.rnd.choice(D); img.alpha_composite(d, (x * 16 + self.rnd.randrange(0, max(1, 17 - d.width)), y * 16 + self.rnd.randrange(0, max(1, 17 - d.height))))

    # ---- cửa sổ sáng đèn ban đêm: lấy đúng mấy ô kính của vỏ nhà, đổi sang màu đèn
    _win = {}

    def windows(self, hours=(22, 22.6, 23.2, 24.5, 21.4)):
        for i, l in enumerate(self.lots):
            sh = self.shells[i]; key = (sh, self.k == 5)
            if key not in City._win:
                w = lit(sh, .72 if self.k == 5 else .34); cum = list(range(len(w)))      # mấy ô kính của cùng một khung cửa thì sáng tắt cùng nhau
                goc = lambda q: q if cum[q] == q else goc(cum[q])
                for a in range(len(w)):
                    for b in range(a):
                        (m, x, y), (n, u, v) = w[a], w[b]
                        if max(x - u - n.width, u - x - m.width) <= 4 and max(y - v - n.height, v - y - m.height) <= 4:
                            cum[goc(a)] = goc(b)
                City._win[key] = [(*w[a], goc(a)) for a in range(len(w))]
            for j, (im, dx, dy, c) in enumerate(City._win[key]):
                r = random.Random(i * 77 + c)
                if r.random() < .28:
                    continue
                n = self.add(f"den-{sh}-{j}", im)
                x, y = round(l[1]) + dx + im.width // 2, round(l[3]) - dy
                self.cua.append([n, int(x), int(y), round(r.choice(hours), 1), int(round(l[3]))])
                if im.width * im.height > 90:
                    self.den.append([int(x), int(y - im.height // 2), min(30, 10 + max(im.width, im.height) // 2), 22])

    # ---- xuất
    def got_chan(self):
        """vật chặn chỉ được nằm trong lòng khối: phần lấn ra đường, vỉa hè, hẻm thì gọt bớt"""
        cam = "12" if self.k in (0, 5, 6, 7) else "123"; ra = []
        def xau(x, y, w, h):
            for ty in range(max(0, y // 16), min(self.H - 1, (y + h) // 16) + 1):
                for tx in range(max(0, x // 16), min(self.W - 1, (x + w) // 16) + 1):
                    if self.grid[ty][tx] in cam:
                        yield tx, ty
        for x, y, w, h in self.chan:
            for _ in range(12):
                if x + w <= 0 or x >= self.W * 16 or w < 3 or h < 3:
                    break
                q = next(xau(x, y, w, h), None)
                if q is None:
                    break
                tx, ty = q; L, R, T, D = (tx + 1) * 16 - x, x + w - tx * 16 + 1, (ty + 1) * 16 - y, y + h - ty * 16 + 1; m = min(L, R, T, D)      # gọt phía nào mất ít nhất
                if m == L: x += L; w -= L
                elif m == R: w -= R
                elif m == T: y += T; h -= T
                else: h -= D
            if w >= 3 and h >= 3:
                ra.append([x, y, w, h])
        n = len(self.chan) - len(ra); self.chan = ra
        return n

    def save(self):
        self.ngoi_ghe(); self.got_chan()
        a = np.asarray(self.img); H, W = self.NY, self.NX
        seen, tiles, idx = {}, [Image.new("RGBA", (16, 16))], np.zeros((H, W), int)
        for y in range(H):
            for x in range(W):
                t = a[y * 16:y * 16 + 16, x * 16:x * 16 + 16]
                if not t[..., 3].any():
                    continue
                b = t.tobytes()
                if b not in seen:
                    seen[b] = len(tiles); tiles.append(Image.fromarray(t))
                idx[y, x] = seen[b]
        cols = 64; rows = (len(tiles) + cols - 1) // cols
        at = Image.new("RGBA", (cols * 16, rows * 16))
        for i, t in enumerate(tiles):
            at.paste(t, (i % cols * 16, i // cols * 16))
        # đồ vật: xếp kệ theo chiều cao
        if self.bo:
            at0 = M.shore_atlas(); q = Image.new("RGBA", (at0.width, at0.height * 2)); q.paste(at0, (0, 0)); q.paste(SEA_AT, (0, at0.height)); self.sp["bo"] = ([suong(q) if self.k == 5 else q], 0)
        used = {d[0] for d in self.do} | {c[0] for c in self.cua} | ({"bo"} if self.bo else set()) | {c[0] + s for c in self.con for s in ("-dung", "-di")}
        items = sorted(((n, fr, fps) for n, (fr, fps) in self.sp.items() if n in used), key=lambda q: (-q[1][0].height, q[0]))
        AW = 1024; x = y = sh = 0; place = {}
        for n, fr, fps in items:
            w, h = fr[0].width, fr[0].height; tw = w * len(fr)
            if tw > AW:
                raise SystemExit(f"{n} rộng quá {tw}")
            if x + tw > AW:
                x, y, sh = 0, y + sh + 1, 0
            place[n] = (x, y, w, h, len(fr), round(fps * 10)); x += tw + 1; sh = max(sh, h)
        da = Image.new("RGBA", (AW, max(16, y + sh + 1)))
        for n, fr, fps in items:
            px, py, w, h, f, _ = place[n]
            for i, im in enumerate(fr):
                da.paste(im, (px + i * w, py))
        e = lambda v: AB[v // len(AB)] + AB[v % len(AB)]
        o = {"w": W, "h": H, "o": ["".join(e(int(v)) for v in idx[r]) for r in range(H)], "hinh": place, "do": self.do, "chan": self.chan, "den": self.den, "an": sorted(self.an),
             "vo": self.vo, "bo": self.bo, "cua": self.cua, "con": self.con, "nguoi": self.nguoi}
        for d in (OUT, RES):
            d.mkdir(parents=True, exist_ok=True)
            (d / f"{self.id}.json").write_text(json.dumps(o, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
            at.save(d / f"{self.id}-o.png", optimize=True); da.save(d / f"{self.id}-d.png", optimize=True)
        print(f"{self.id}: ô {len(tiles)} ({at.size[0]}x{at.size[1]}), hình {len(items)} ({da.size[0]}x{da.size[1]}), đồ {len(self.do)}, chặn {len(self.chan)}, đèn {len(self.den)}, cửa sổ {len(self.cua)}, sóng {len(self.bo)}, vật {len(self.con)}, người {len(self.nguoi)}, giấu {len(self.an)} cây")
        self.check()

    def xem(self, path, box=None, z=1, solid=False):
        """ghép xem thử trên ảnh map cũ: nền mới, nhà, đồ vật xếp theo y (người, xe cũ còn dính trong ảnh nền)"""
        g21 = GOC.parent / "goc21" / f"m{self.k}.png"          # map thay mặt đường mới thì xem trên ảnh có đường mới
        im = Image.open(g21 if g21.exists() else GOC / f"m{self.k}.png").convert("RGBA"); im.alpha_composite(self.img); L = []
        for i, l in enumerate(self.lots):
            sh = Image.open(BLD / (self.shells[i] + ".png")).convert("RGBA"); L.append((l[3], 0, sh, int(round(l[1])), int(round(l[3])) - sh.height))
        for t in [t for i, t in enumerate(self.trees) if i not in self.an]:
            q = Image.open(ROOT / f"art/final/props/{t[0]}.png").convert("RGBA"); L.append((t[2], 0, q, int(t[1] - q.width / 2), int(t[2] - q.height)))
        for n, x, y, k, so in self.do:
            q = self.sp[n][0][0]; q = q.transpose(Image.FLIP_LEFT_RIGHT) if k & 4 else q
            L.append((-99999 + y if k & 3 == 1 else 99999 if k & 3 == 2 else y + so, 1, q, int(x - q.width / 2), int(y - q.height)))
        for n, x, y, d, *_, so in self.nguoi:
            p = ROOT / ("art/final/anim/" + n + ("-sit-down" if d == 4 else "-sit-side" if d > 4 else "-idle" if d == 1 else "-idle-down" if d == 0 else "-idle-side") + "/f0.png")
            q = Image.open(p).convert("RGBA"); q = q.transpose(Image.FLIP_LEFT_RIGHT) if d & 3 == 3 else q; L.append((y + so, 1, q, int(x - q.width / 2), int(y - q.height)))
        for y, _, q, x, y0 in sorted(L, key=lambda e: (e[0], e[1])):
            x += S7 * 16; sx, sy = max(0, -x), max(0, -y0)
            q = q.crop((sx, sy, min(q.width, im.width - x), min(q.height, im.height - y0)))
            if q.width > 0 and q.height > 0:
                im.alpha_composite(q, (x + sx, y0 + sy))
        if solid:
            from PIL import ImageDraw
            d = ImageDraw.Draw(im)
            for x, y, w, h in self.chan: d.rectangle((x + S7 * 16, y, x + S7 * 16 + w, y + h), outline=(255, 0, 0, 255))
        if box:
            im = im.crop(box)
        if z != 1:
            im = im.resize((im.width * z, im.height * z), Image.NEAREST)
        im.convert("RGB").save(path)

    def check(self):
        """đồ chặn đường không được đè lên chỗ bấm được, cửa nhà, vỉa hè"""
        for x, y, w, h in self.chan:
            for s, sx, sy in self.stops:
                if x - 5 < sx < x + w + 5 and y - 4 < sy < y + h + 6:
                    print("  ! chặn chỗ", s, (x, y, w, h))
            for l in self.lots:
                if x - 4 < l[9] < x + w + 4 and y < l[10] + 10 and y + h > l[3]:
                    print("  ! chặn cửa", l[0], (x, y, w, h))
            bx, by = (x + w / 2) / 16 % 22 - 4, (y + h / 2) / 16 % 22 - 4
            if not (0 <= bx <= 18 and 0 <= by <= 18):
                print("  ! nằm ngoài đường", (x, y, w, h))


def lit(shell, day=.34):
    """ô kính của vỏ nhà -> [(hình sáng đèn, dx từ mép trái, dy từ đáy nhà)]. day: ô kính phải lấp chừng này khung bao mới tính"""
    from scipy import ndimage
    im = Image.open(BLD / (shell + ".png")).convert("RGBA"); a = np.asarray(im).astype(int)
    r, g, b, al = a[..., 0], a[..., 1], a[..., 2], a[..., 3]
    glass = (al == 255) & (b > 120) & (b >= g - 2) & (g > r + 4) & (b - r > 18) & (b - r < 110) & (r + g + b > 330)
    lab, n = ndimage.label(ndimage.binary_closing(glass, np.ones((3, 3))))
    out = []
    for i in range(1, n + 1):
        ys, xs = np.where((lab == i) & glass)
        if len(ys) < 14 or len(ys) > 900:
            continue
        x0, x1, y0, y1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1
        if x1 - x0 < 3 or y1 - y0 < 4 or len(ys) < day * (x1 - x0) * (y1 - y0):
            continue
        q = np.zeros((y1 - y0, x1 - x0, 4), np.uint8)
        lum = (r + g + b)[ys, xs] / 765
        q[ys - y0, xs - x0] = np.stack([np.clip(214 + 60 * lum, 0, 255), np.clip(150 + 90 * lum, 0, 255), np.clip(60 + 110 * lum, 0, 255), np.full(len(ys), 235)], -1)
        out.append((Image.fromarray(q), int(x0), int(im.height - y1)))
    return out


# ---------------- hàng rào, giậu cây ----------------
RAO = {"trang": (22, 60), "trang2": (27, 60), "xam": (22, 65), "xam2": (27, 65), "go": (22, 70), "go2": (27, 70), "sat": (16, 16)}
GD = "17_Garden_16x16"


def ghep(cells):
    """nhiều ô 16 px xếp ngang thành một hình"""
    im = Image.new("RGBA", (16 * len(cells), 16))
    for i, t in enumerate(cells):
        im.paste(t, (i * 16, 0))
    return im


def rao_ngang(style, n, a="goc", b="goc"):
    """hàng rào ngang n ô. a, b: đầu trái, đầu phải: goc = cọc góc, cong = cọc cổng, nối = cắt ngang"""
    x, y = RAO[style]
    c = [tile(x + 1, y + 2)] * n
    c[0] = {"goc": tile(x, y + 2), "cong": tile(x + 2, y + 3), "noi": c[0]}[a]
    c[-1] = {"goc": tile(x + 2, y + 2), "cong": tile(x, y + 3), "noi": c[-1]}[b] if n > 1 else c[0]
    return ghep(c)


def giau_ngang(n, hoa=False):
    y = 4 if hoa else 0
    return ghep([tile(1, y, sheet=GD)] + [tile(2, y, sheet=GD)] * (n - 2) + [tile(3, y, sheet=GD)]) if n > 1 else pic("vu:Bush_1")


class Khoi:
    """một khối nhà: toạ độ (lx, ly) tính bằng ô trong khối, chân đồ ở (lx, ly)"""
    def __init__(self, c, bx, by, clear=True):
        self.c, self.bx, self.by = c, bx, by
        if clear:
            c.hide_trees(bx, by)

    def P(self, lx, ly):
        return self.c.P(self.bx, self.by, lx, ly)

    def fill(self, m, x0, y0, x1, y1, v=True):
        self.c.fill(m, self.bx, self.by, x0, y0, x1, y1, v)

    def co(self, x0=1, y0=1, x1=17, y1=17):
        self.fill(self.c.lawn, x0, y0, x1, y1)

    def lat(self, tiles, x0, y0, x1, y1):
        """lát gạch: khoét cỏ, đặt gạch"""
        self.fill(self.c.lawn, x0, y0, x1, y1, False)
        self.c.paving(tiles, self.bx, self.by, x0, y0, x1, y1)

    def dat(self, x0, y0, x1, y1):
        self.fill(self.c.dirt, x0, y0, x1, y1)

    def p(self, key, lx, ly, solid=None, **kw):
        x, y = self.P(lx, ly)
        self.c.put(key, x, y, solid, **kw)
        return self

    def g(self, key, lx, ly):
        x, y = self.P(lx, ly)
        self.c.ground(key, x, y)
        return self

    def cay(self, key, lx, ly):
        return self.p(key, lx, ly, (10, 6))

    def den(self, lx, ly, key="tp:Street_Lamp_5", r=46):
        self.p(key, lx, ly, (6, 5))
        x, y = self.P(lx, ly)
        im = self.c.sp[key][0][0]
        dx = {"tp:Street_Lamp_1": 8, "tp:Street_Lamp_2": -8, "tp:Street_Lamp_3": 12, "tp:Street_Lamp_4": -12}.get(key, 0)
        self.c.light(x + dx, y - im.height + 12, 24); self.c.light(x + dx // 2, y - 6, r)
        return self

    def giau(self, x0, x1, y, hoa=False, chan=True):
        """giậu cây ngang, từ ô x0 tới trước ô x1, hàng y"""
        n = x1 - x0; name = f"giau{'h' if hoa else ''}{n}"
        if name not in self.c.sp:
            self.c.add(name, giau_ngang(n, hoa))
        x, yy = self.P((x0 + x1) / 2, y + 1)
        self.c.put(name, x, yy, (n * 16 - 2, 9) if chan else None)
        return self

    def giaud(self, x, y0, y1, hoa=False, chan=True):
        """giậu cây dọc: thấp, nướng luôn vào nền"""
        r = 4 if hoa else 0; n = y1 - y0
        for i in range(n):
            self.c.ground(tile(0, r + (1 if i == 0 else 3 if i == n - 1 else 2), sheet=GD), *self.P(x + .5, y0 + i + 1))
        if chan:
            a, b = self.P(x, y0); self.c.solid(a + 3, b + 2, 10, n * 16 - 4)
        return self

    def rao(self, x0, y0, x1, y1, style="trang", canh="TDLR", cong=None, chan=True):
        """hàng rào quanh ô (x0,y0)..(x1,y1). canh: cạnh nào có rào (T trên, D dưới, L trái, R phải). cong: {cạnh: (ô đầu, số ô chừa)}"""
        cong = cong or {}; a, b = RAO[style]; c = self.c

        def ngang(y, side):
            g = cong.get(side); segs = [(x0, x1, "goc", "goc")] if not g else [(x0, g[0], "goc", "cong"), (g[0] + g[1], x1, "cong", "goc")]
            for s0, s1, k0, k1 in segs:
                if s1 - s0 < 1:
                    continue
                name = f"rao-{style}-{s1 - s0}-{k0[0]}{k1[0]}"
                if name not in c.sp:
                    c.add(name, rao_ngang(style, s1 - s0, k0, k1))
                x, yy = self.P((s0 + s1) / 2, y + 1); c.put(name, x, yy, ((s1 - s0) * 16 - 2, 7) if chan else None)

        def doc(x, side, col):
            g = cong.get(side); t0 = y0 + ("T" in canh); t1 = y1 - ("D" in canh)
            for y in range(t0, t1):
                if g and g[0] <= y < g[0] + g[1]:
                    continue
                c.ground(tile(a + col, b + 1), *self.P(x + .5, y + 1))
            for s0, s1 in ([(t0, t1)] if not g else [(t0, g[0]), (g[0] + g[1], t1)]):
                if chan and s1 > s0:
                    q, r = self.P(x, s0); c.solid(q + (1 if col == 0 else 10), r, 5, (s1 - s0) * 16)
        if "T" in canh: ngang(y0, "T")
        if "D" in canh: ngang(y1 - 1, "D")
        if "L" in canh: doc(x0, "L", 0)
        if "R" in canh: doc(x1 - 1, "R", 2)
        return self

    def hoa(self, lx, ly, n=5, rx=1.4, ry=.8, loai=(4, 5, 6, 7, 8, 9)):
        """đám hoa dại nướng vào cỏ"""
        r = self.c.rnd
        for _ in range(n):
            self.g(f"vi:Villa_Yard_Flowers_{r.choice(loai)}" if n > 2 else f"vi:Villa_Yard_Flowers_{r.choice(loai)}", lx + r.uniform(-rx, rx), ly + r.uniform(-ry, ry))
        return self

    def luong(self, x0, y0, w, h, rau, lon=(2, 1, 2, 0)):
        """luống rau: đất + cây trồng (hình rau của Bãi Sông Lau)"""
        self.fill(self.c.soil, x0, y0, x0 + w, y0 + h)
        i = 0
        for j in range(h):
            for u in range(w):
                self.p(f"f:props/song21/crop-{rau[j % len(rau)]}-{lon[(u + j * 2 + i) % len(lon)]}", x0 + u + .5, y0 + j + .92)
        return self


def rung(c, side, y, key, cc, solid=False):
    """đặt đồ trên dải sông: cc là số ô tính từ mép đường ra"""
    x = (-cc * 16) if side < 0 else (c.W * 16 + cc * 16)
    c.put(key, x, y)


def bo_song(c, side, seed, ke="giau", near=2, far=1, cau=True):
    """một dải sông: bờ gần có giậu cây (hay lan can), nước uốn lượn, bờ xa có cây, lau sậy, sen, đèn"""
    r = random.Random(seed); n, f = [], []
    ph1, ph2 = r.uniform(0, 6), r.uniform(0, 6)
    for y in range(c.NY):
        a = near + (.9 * math.sin(y * .23 + ph1) + .6 * math.sin(y * .61 + ph2) > .75)
        b = far + (.8 * math.sin(y * .19 + ph2 + 1) + .7 * math.sin(y * .47 + ph1) > .45)
        if 41 <= y <= 50:
            a, b = near, far
        n.append(a); f.append(b)
    for arr in (n, f):                      # không cho gợn lẻ một hai ô
        for y in range(1, c.NY - 3):
            if arr[y] != arr[y - 1] and not (arr[y] == arr[y + 1] == arr[y + 2]):
                arr[y] = arr[y - 1]
    c.river(side, n, f)
    # lòng sông sâu: từng vệt dài ngắn khác nhau giữa dòng, đầu vệt thuôn lại
    rong = lambda q: S7 - f[q] - n[q]
    y = 2
    while y < c.NY - 6:
        L = r.randrange(5, 13); ys = range(y, min(c.NY - 2, y + L))
        if all(rong(q) >= 3 for q in ys) and not (c.co_cau(side) and any(42 <= q <= 49 for q in ys)):
            lech = r.random() < .5
            for i, q in enumerate(ys):
                a, b = n[q] + 1, S7 - f[q] - 1          # mép trong
                if b - a >= 2 and (i < 2 or i >= len(ys) - 2):
                    a, b = (a + 1, b) if lech else (a, b - 1)
                for cc in range(a, b):
                    c.deep[q][c.strip_x(side, cc)] = True
        y += L + r.randrange(3, 8)
    X = (lambda cc: -cc * 16) if side < 0 else (lambda cc: c.W * 16 + cc * 16)
    nobr = lambda y: not (c.co_cau(side) and 42 <= y / 16 <= 49.5)
    # giậu hoặc lan can sát đường, chừa chỗ cầu
    y = 0
    while y < c.NY and ke:
        if c.co_cau(side) and 43 <= y < 49:
            y += 1; continue
        top = y == 0 or (c.co_cau(side) and y == 49); bot = y == c.NY - 1 or (c.co_cau(side) and y == 42)
        if ke == "giau":
            row = (y // 9 % 3 == 1) * 4
            im = tile(0, row + (1 if top else 3 if bot else 2), sheet=GD)
        else:
            a, b = RAO[ke]; im = tile(a + (0 if side > 0 else 2), b + 1)
        c.ground(im, X(.5), y * 16 + 16)
        y += 1
    c._song[side] = (n, f, X, nobr)
    return n, f, X, nobr


def bay_song(c, side, seed, cay, den=11, sen=True, ghe=(), gocs=("f:props/song21/say", 6), la=True, gan=("tp:Tree_1", "tp:Tree_9", "tp:Tree_3", "tp:Tree_5"), bui=("vu:Bush_18", "vu:Bush_20", "vu:Bush_19", "vu:Bush_21"), cot="tp:Street_Lamp_5"):
    """cây, đèn, lau sậy, sen dọc sông. cay: danh sách hình cây bờ xa"""
    r = random.Random(seed + 7)
    n, f, X, nobr = c._song[side]
    y = r.randrange(20, 50)
    while y < c.PH:                      # bờ xa: hàng cây
        if nobr(y) and nobr(y - 40):
            c.put(r.choice(cay), X(S7 - .35 - r.random() * .5), y)
        y += r.randrange(30, 62)
    k = 0; y = 60
    while y < c.PH - 10:                 # bờ gần: đèn, bụi hoa, ghế nhìn ra sông
        if nobr(y) and nobr(y + 20):
            if k % den == 0:
                lx = MOC.get(cot, 0); c.put(cot, X(1.45), y); c.light(X(1.45) + lx, y - 50, 24); c.light(X(1.3) + lx, y - 6, 46)
            elif k % den in (3, 8):
                c.put(r.choice(list(bui)), X(1.55), y)
            elif k % den in (5,):
                c.put(r.choice(list(gan)), X(1.5), y)
            else:
                c.ground(f"vi:Villa_Yard_Flowers_{r.randrange(4, 10)}", X(1.5), y)
        k += 1; y += 24
    for y in range(1, c.NY - 1):          # lau sậy dọc mép nước hai bờ
        yy = y * 16 + r.randrange(4, 16)
        if not nobr(yy):
            continue
        if math.sin(y * .35 + seed) > .15 and r.random() < .6:
            c.put(gocs[0] + str(r.randrange(1, gocs[1] + 1)), X(S7 - f[y] - .15) , yy)
        if math.sin(y * .29 + seed * 2) > .5 and r.random() < .5:
            c.put(gocs[0] + str(r.randrange(1, gocs[1] + 1)), X(n[y] + .2), yy)
        w0, w1 = n[y] + 1, S7 - f[y] - 1
        if sen and math.sin(y * .21 + seed * .7) > .55 and w1 > w0:
            c.put(("f:props/song21/sen" if r.random() < .3 else f"f:props/song21/la{r.randrange(1, 5)}"), X(r.uniform(w0, w1)), yy, kind=1)
        elif la and r.random() < .07 and w1 > w0:
            c.put(f"f:props/song21/beo{r.randrange(1, 4)}", X(r.uniform(w0, w1)), yy, kind=1)
    for y, key, frames, fps in ghe:
        x = X((n[int(y // 16)] + S7 - f[int(y // 16)]) / 2)
        c.put(key, x, y, kind=1, fr=frames, fps=fps)


MOC = {"tp:Street_Lamp_1": 8, "tp:Street_Lamp_2": -8}      # đèn móc: tay chìa phải, chìa trái; chân cột lệch chừng này so với giữa hình


def moc_truoc(c):
    """đèn móc nhìn thẳng (tay chìa về phía mình): thân Street_Lamp_1, chụp đèn đặt trước thân. LimeZu chỉ có hình nhìn ngang"""
    if "den-moc-truoc" not in c.sp:
        a = pic("tp:Street_Lamp_1"); chup = a.crop((17, 8, 28, 21)); than = a.crop((0, 0, 9, a.height)); im = Image.new("RGBA", (13, a.height)); im.alpha_composite(than, (1, 0)); im.alpha_composite(chup, (0, 10)); c.add("den-moc-truoc", im)
    return "den-moc-truoc"


def den_duong(c, key="tp:Street_Lamp_5", r=60, bo=(), cach=(2.8, 9.0, 15.2), doc=(5.2, 12.6), cong_vien=None):
    """đèn đường: chân cột nằm gọn trong vỉa hè, đèn quay ra đường. Né cây, xe đẩy, cửa nhà, chỗ bấm được. Cột mảnh, không chặn đường.
    Mép dưới khối: hình nhìn thẳng (đường nằm phía trước). Mép trái, mép phải: đèn móc thì tay chìa ra đường.
    Mép trên khối không đặt đèn: cột cao gần bốn ô, đứng đó thì thân cột vẽ đè lên mặt đường phía sau."""
    cay = [(t[1], t[2]) for i, t in enumerate(c.trees) if i not in c.an]      # đèn không núp sau tán cây, cũng không che gốc cây
    ne = [(q[1], q[2]) for q in c.carts] + [(q[1], q[2]) for q in c.stops] + [(l[9], l[10]) for l in c.lots]
    n = 0; moc = key in MOC
    for bx, by, loai in c.blocks:
        if (bx, by) in bo:
            continue
        # mép dưới, mép trái, mép phải của vòng vỉa hè. Vướng thì nhích sang một chút
        # công viên thì chừa lối vào ở giữa: sạp lễ và hai món trang trí đứng ngay đó, cột đèn giữa là che mất sạp
        for lx, ly, ngang in [(u, 17.8, 1) for u in (cong_vien if loai == 2 and cong_vien else cach)] + [(.5, v, 0) for v in doc] + [(17.5, v, 0) for v in doc]:
            k = key if not moc else moc_truoc(c) if ngang else "tp:Street_Lamp_2" if lx < 1 else "tp:Street_Lamp_1"; u = MOC.get(k, 0); cao = (c.sp[k][0][0] if k in c.sp else pic(k)).height
            for d in (0, -1.2, 1.2, -2.2, 2.2):
                x, y = c.P(bx, by, lx + d * ngang, ly + d * (1 - ngang))
                if any(abs(a - x) < (36 if ly > 17 else 24) and -26 < b - y < 34 for a, b in ne) or any(abs(a - x) < 26 and -44 < b - y < 60 for a, b in cay):
                    continue
                c.put(k, x + u, y); c.light(x + u * 2, y - cao + (18 if u or k == "den-moc-truoc" else 12), 22); c.light(x + u * 2, y + (8 if ngang and moc else -5), r); ne.append((x, y)); n += 1
                break
    return n


# ---------------- xếp cụm đồ vào chỗ trống ----------------
def o_trong(k, nguong=.06, hem=False):
    """lưới 18x18 ô còn trống trong khối: không nhà, không vỉa hè, không hẻm, không chắn cửa, không đè chỗ bấm được"""
    c = k.c; g = np.zeros((18, 18), bool)
    for ly in range(1, 17):
        for lx in range(1, 17):
            v = c.grid[k.by * 22 + 4 + ly][k.bx * 22 + 4 + lx]
            if v == "3" and not hem or v in "45":
                continue
            X, Y = (k.bx * 22 + 4 + lx + S7) * 16, (k.by * 22 + 4 + ly) * 16
            g[ly, lx] = c.occ[Y:Y + 16, X:X + 16].mean() < nguong
    if any(b[:2] == [k.bx, k.by] and b[2] == 1 for b in c.blocks):
        g[1:10] = False                   # sân cây xăng: trụ bơm với mái che nằm giữa, đồ thì bày tay
    ox, oy = (k.bx * 22 + 4) * 16, (k.by * 22 + 4) * 16
    for l in c.lots:                      # chừa lối ra cửa
        if (l[7], l[8]) == (k.bx, k.by):
            dx, dy = (l[9] - ox) / 16, (l[10] - oy) / 16
            for ly in range(int(dy - 1.2), int(dy) + 2):
                for lx in range(int(dx - 1.1), int(dx + 1.1) + 1):
                    if 0 <= lx < 18 and 0 <= ly < 18:
                        g[ly, lx] = False
    for s, sx, sy in c.stops:
        dx, dy = (sx - ox) / 16, (sy - oy) / 16
        for ly in range(int(dy - 1.1), int(dy + 1.1) + 1):
            for lx in range(int(dx - 1.1), int(dx + 1.1) + 1):
                if 0 <= lx < 18 and 0 <= ly < 18:
                    g[ly, lx] = False
    return g


def xep(k, bo, seed, toida=99, giu=.0, g=None):
    """bo: [(rộng, sâu, cao thêm, trọng số, tối đa mỗi khối, hàm(k, x, y, rnd)[, tối đa cả map])]. Cụm to đặt trước, ưu tiên chỗ tựa tường, tựa rào.
    cao thêm: số hàng mà đồ nhô lên phía sau; mấy ô đó không được là mặt tiền nhà."""
    r = random.Random(seed * 1009 + k.bx * 31 + k.by * 7 + k.c.k); c = k.c
    g = o_trong(k) if g is None else g; nha = np.zeros((18, 18), bool)
    for ly in range(18):
        for lx in range(18):
            X, Y = (k.bx * 22 + 4 + lx + S7) * 16, (k.by * 22 + 4 + ly) * 16; nha[ly, lx] = c.occ[Y:Y + 16, X:X + 16].mean() > .25 or c.grid[k.by * 22 + 4 + ly][k.bx * 22 + 4 + lx] == "3"      # đồ cao cũng không đứng chắn hẻm
    dem, n = {}, 0; chung = c.__dict__.setdefault("dem_bo", {}); co = np.zeros((18, 18), bool); che = np.zeros((18, 18), bool)       # co: ô có cụm khác đứng; che: ô bị ngọn cây, mái xe đẩy che
    lop = sorted({b[0] * b[1] for b in bo}, reverse=True)
    for dt in lop:
        for _ in range(12):
            cand = [b for b in bo if b[0] * b[1] == dt and dem.get(id(b[5]), 0) < b[4] and (len(b) < 7 or chung.get(b[5].__name__, 0) < b[6])]
            if not cand or n >= toida:
                break
            b = r.choices(cand, [q[3] / (1 + chung.get(q[5].__name__, 0)) for q in cand])[0]; w, h, cao = b[:3]; best = []
            for y in range(1, 18 - h):
                for x in range(1, 18 - w):
                    if not g[y:y + h, x:x + w].all():
                        continue
                    if cao and (nha | co)[max(0, y - cao):y, x:x + w].any() or che[y:y + h, x:x + w].any():
                        continue
                    around = 0
                    for i in range(w):
                        around += (not g[y - 1, x + i]) + (not g[y + h, x + i] if y + h < 18 else 1)
                    for j in range(h):
                        around += (not g[y + j, x - 1]) + (not g[y + j, x + w] if x + w < 18 else 1)
                    best.append((around / (2 * (w + h)) + r.random() * .5, x, y))
            if not best or r.random() < giu:
                continue
            _, x, y = max(best); b[5](k, x, y, r); g[y:y + h, x:x + w] = False; co[y:y + h, x:x + w] = True; che[max(0, y - cao):y, x:x + w] = True; dem[id(b[5])] = dem.get(id(b[5]), 0) + 1; chung[b[5].__name__] = chung.get(b[5].__name__, 0) + 1; n += 1
    return n


# ---------------- biển ----------------
def _sea():
    A = M.ME / "Animated_16x16/Animated_Terrains_16x16"
    w, d, o = [Image.open(A / f"Sea_Water_Tileset{n}_16x16.png").convert("RGBA") for n in ("_Basic", "_Diagonals", "_Outer_Corners")]
    pos = {"NW": (w, 64, 0, 0), "N": (w, 64, 1, 0), "NE": (w, 64, 3, 0), "W": (w, 64, 0, 1), "E": (w, 64, 3, 1), "SW": (w, 64, 0, 3), "S": (w, 64, 1, 3), "SE": (w, 64, 3, 3),
           "se": (o, 32, 0, 0), "sw": (o, 32, 1, 0), "ne": (o, 32, 0, 1), "nw": (o, 32, 1, 1),
           "TL0": (d, 32, 0, 0), "TL1": (d, 32, 0, 1), "TR0": (d, 32, 1, 0), "TR1": (d, 32, 1, 1), "BL0": (d, 32, 0, 2), "BL1": (d, 32, 0, 3), "BR0": (d, 32, 1, 2), "BR1": (d, 32, 1, 3)}
    at = Image.new("RGBA", (128, 16 * len(M.PIECES)))
    for r, n in enumerate(M.PIECES):
        im, fw, i, j = pos[n]
        for f in range(8):
            at.paste(im.crop((f * fw + i * 16, j * 16, f * fw + i * 16 + 16, j * 16 + 16)), (f * 16, r * 16))
    c = lambda n: at.crop((0, M.PIECES.index(n) * 16, 16, M.PIECES.index(n) * 16 + 16))
    full = [w.crop((16 + i * 16, 16 + j * 16, 32 + i * 16, 32 + j * 16)) for j in range(2) for i in range(2)]
    blk = {n: c(n) for n in M.PIECES if len(n) <= 2}; blk["full"] = full[0]
    diag = {k: (c(k + "0"), c(k + "1")) for k in ("TL", "TR", "BL", "BR")}
    return (None, diag, blk, True), at, full        # True: hình thoi của tờ biển là cát nằm giữa nước


def nhat(im):
    """cát LimeZu ngả cam gắt, cả khu phố lát cát thì chói: kéo về màu kem"""
    def f(c):
        m = (c[..., 0:1] > c[..., 2:3] + 40) & (c[..., 0:1] > 150) & (c[..., 1:2] > 100)
        return np.where(m, c * .56 + np.array([240, 216, 172]) * .44, c)
    return SL.tone(im, f)


def nhat_bo(kit):
    t, d, b, i = kit
    return (t, {k: tuple(nhat(q) for q in v) for k, v in d.items()}, {k: nhat(v) for k, v in b.items()}, i)


SEA, SEA_AT, SEA_FULL = _sea()
SEA, SEA_AT = nhat_bo(SEA), nhat(SEA_AT)
CAT_DAC = nhat(M.block_set(0, 880)["full"])
CAT = nhat_bo((None, M.diag_set(336, 800), M.block_set(256, 800), False))          # cát, mép lởm chởm nằm đè lên nền khác
CAT_CO = nhat_bo((None, M.diag_set(80, 880), M.block_set(0, 880), False))          # cát giữa cỏ

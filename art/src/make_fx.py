"""Vẽ bằng code toàn bộ hiệu ứng (ANIM E1-E6), không dùng ảnh AI.

Chạy:  python art/src/make_fx.py
Xuất:  art/work/fx/<tên>/f0..f3.png, sheet.png, sheet.json, preview.gif  (+ art/work/fx/all_x6.png để xem chung)

Quy tắc (STYLE §8): 4 frame, chỉ màu palette, không bán trong suốt; mờ dần = vỡ thành mảnh nhỏ, chấm thưa.
Khói và nước dùng viền MÀU (xám, xanh, nâu) thay vì viền đen để nhìn nhẹ; tia va chạm không viền.
Gốc toạ độ (anchor) của mỗi hiệu ứng ghi trong sheet.json: engine đặt anchor vào đúng điểm phát ra.
"""
import json
import math
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "art/work/fx"
PAL = json.loads((ROOT / "art/palette.json").read_text(encoding="utf-8"))["colors"]


def C(name):
    h = PAL[name]
    return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)) + (255,)


# ---------- công cụ vẽ ----------
class Canvas:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.px = {}

    def put(self, x, y, c):
        x, y = int(round(x)), int(round(y))
        if 0 <= x < self.w and 0 <= y < self.h:
            self.px[(x, y)] = c

    def blobs(self, discs, light, mid, dark, edge):
        """Vẽ một cụm đốm tròn có bóng (sáng trên-trái, tối dưới-phải) và viền màu `edge`."""
        own = {}
        for cx, cy, r in discs:
            for y in range(int(cy - r - 1), int(cy + r + 2)):
                for x in range(int(cx - r - 1), int(cx + r + 2)):
                    dx, dy = x - cx, y - cy
                    d = (dx * dx + dy * dy) / max(r * r, 0.01)
                    if d <= 1.0 and (d < own.get((x, y), (9,))[0]):
                        own[(x, y)] = (d, dx, dy, r)
        for (x, y), (d, dx, dy, r) in own.items():
            s = (dx + dy) / max(r, 0.5)
            self.put(x, y, light if s < -0.5 else dark if s > 0.6 else mid)
        if edge:
            for (x, y) in list(own):
                for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                    if (nx, ny) not in own:
                        self.put(nx, ny, edge)

    def plus(self, x, y, arm, centre, tip):
        self.put(x, y, centre)
        for k in range(1, arm + 1):
            for dx, dy in ((k, 0), (-k, 0), (0, k), (0, -k)):
                self.put(x + dx, y + dy, tip if k == arm else centre)

    def image(self):
        im = Image.new("RGBA", (self.w, self.h), (0, 0, 0, 0))
        p = im.load()
        for (x, y), c in self.px.items():
            p[x, y] = c
        return im


def ring(n, r, a0=0.0, cx=0, cy=0, sx=1.0, sy=1.0):
    return [(cx + math.cos(a0 + 2 * math.pi * i / n) * r * sx, cy + math.sin(a0 + 2 * math.pi * i / n) * r * sy)
            for i in range(n)]


# ---------- E1 khói ống xả ----------
def fx_exhaust():
    W = H = 16
    c0, c1, c2 = C("concrete-light"), C("concrete"), C("asphalt-light")
    out = []
    for discs in ([(8, 8, 1.6)],
                  [(8, 8, 3.2)],
                  [(6, 7, 2.2), (10, 7, 2.0), (8, 10.5, 2.0)],
                  None):
        cv = Canvas(W, H)
        if discs:
            cv.blobs(discs, c0, c1, c2, c2)
        else:
            for x, y in ((4, 5), (11, 6), (9, 11), (5, 10)):
                cv.put(x, y, c1)
            cv.put(12, 10, c0)
        out.append(cv.image())
    return out, {"fps": 8, "anchor": [8, 8], "_doc": "Phả ra ở ống xả (đuôi xe, lệch phải). Sinh mỗi ~0,4 s khi tăng ga."}


# ---------- E2 khói lốp phanh gấp ----------
def fx_skid():
    W, H = 32, 20
    c0, c1, c2, e = C("white"), C("concrete-light"), C("concrete"), C("concrete")
    frames = [
        [(12, 14, 2.7), (20, 14, 2.7)],
        [(9, 13, 3.2), (23, 13, 3.2), (13, 17, 1.6), (19, 17, 1.6)],
        [(6, 12, 3.6), (12, 10, 3.0), (20, 10, 3.0), (26, 12, 3.6), (16, 15, 2.6)],
        None,
    ]
    out = []
    for discs in frames:
        cv = Canvas(W, H)
        if discs:
            cv.blobs(discs, c0, c1, c2, e)
        else:
            for (x, y, r) in ((4, 11, 1.7), (28, 12, 1.7)):
                cv.blobs([(x, y, r)], c0, c1, c2, e)
            for x, y in ((11, 7), (21, 8), (16, 16), (8, 16), (24, 16)):
                cv.put(x, y, c1)
        out.append(cv.image())
    return out, {"fps": 8, "anchor": [16, 14], "_doc": "Đặt anchor ở bánh sau khi phanh gấp (đi cùng shipper-bike-brake f1)."}


# ---------- E3 nước bắn ----------
def drop(cv, x, y, big=True):
    cv.put(x, y, C("glass"))
    if big:
        cv.put(x + 1, y, C("blue"))
        cv.put(x, y - 1, C("white"))


def fx_splash():
    W = H = 24
    out = []
    cv = Canvas(W, H)
    for x, y in ring(8, 4, 0.2, 12, 12):
        drop(cv, x, y)
    out.append(cv.image())
    for r, big in ((7, True), (10, True), (11, False)):
        cv = Canvas(W, H)
        for side in (-1, 1):
            for i, a in enumerate((-0.55, -0.2, 0.15, 0.5)):
                rr = r - (i % 2) * 2
                x = 12 + side * math.cos(a) * rr
                y = 12 + math.sin(a) * rr * 0.8
                if big or i % 2 == 0:
                    drop(cv, x, y, big)
        if r == 7:
            cv.put(11, 12, C("skin-mid"))  # chút bùn
            cv.put(13, 13, C("skin-mid"))
        out.append(cv.image())
    return out, {"fps": 12, "anchor": [12, 12], "_doc": "Bánh xe chạy qua vũng nước (decals puddle)."}


# ---------- E4 va chạm ----------
def fx_impact():
    W = H = 24
    cx = cy = 12
    out = []
    cv = Canvas(W, H)
    cv.plus(cx, cy, 3, C("white"), C("wall-yellow-light"))
    cv.put(cx + 1, cy + 1, C("white")); cv.put(cx - 1, cy - 1, C("white"))
    cv.put(cx + 1, cy - 1, C("white")); cv.put(cx - 1, cy + 1, C("white"))
    out.append(cv.image())
    # sao 8 cánh
    cv = Canvas(W, H)
    for y in range(H):
        for x in range(W):
            dx, dy = x - cx, y - cy
            d = math.hypot(dx, dy)
            a = math.atan2(dy, dx)
            spike = 0.5 + 0.5 * math.cos(8 * a)
            rmax = 4.2 + 6.3 * spike ** 3
            if d <= rmax:
                k = d / rmax
                cv.put(x, y, C("white") if d < 3 else C("wall-yellow") if k < 0.72 else C("orange"))
    out.append(cv.image())
    # vòng tia lửa + 3 sao trắng
    cv = Canvas(W, H)
    for i, (x, y) in enumerate(ring(10, 8, 0.3, cx, cy)):
        cv.put(x, y, C("wall-yellow"))
        if i % 2 == 0:
            cv.put(x + (1 if x > cx else -1), y, C("orange-light"))
    for x, y in ring(3, 10.5, -1.2, cx, cy):
        cv.plus(x, y, 1, C("white"), C("wall-yellow-light"))
    out.append(cv.image())
    cv = Canvas(W, H)
    for x, y in ring(6, 11, 0.7, cx, cy):
        cv.put(x, y, C("wall-yellow"))
    cv.put(cx + 9, cy - 8, C("white"))
    out.append(cv.image())
    return out, {"fps": 12, "anchor": [12, 12], "_doc": "Điểm va chạm (đầu xe chạm xe khác / tường). Dùng cho cả va chạm thường và mạnh."}


# ---------- E5 trà sữa đổ ----------
def fx_spill():
    W = H = 20
    cx = cy = 10
    L, M, D, E = C("wall-yellow"), C("wall-yellow-dark"), C("skin-mid"), C("skin-dark")

    def pearl(cv, x, y):
        cv.put(x, y, C("hair")); cv.put(x + 1, y, C("hair")); cv.put(x, y + 1, C("hair")); cv.put(x + 1, y + 1, C("hair"))
        cv.put(x, y, C("asphalt-light"))

    out = []
    cv = Canvas(W, H)
    cv.blobs([(cx, cy, 1.4)] + [(x, y, 0.8) for x, y in ring(3, 3.2, -1.57, cx, cy)], L, M, D, E)
    out.append(cv.image())
    cv = Canvas(W, H)
    cv.blobs([(x, y, 1.0) for x, y in ring(7, 5, -1.3, cx, cy)], L, M, D, E)
    pearl(cv, cx - 7, cy - 4); pearl(cv, cx + 6, cy - 6); pearl(cv, cx + 1, cy + 6)
    out.append(cv.image())
    cv = Canvas(W, H)
    cv.blobs([(cx, cy, 2.0)] + [(x, y, 1.3) for x, y in ring(6, 6, -0.9, cx, cy, 1.0, 0.75)], L, M, D, E)
    pearl(cv, cx - 7, cy - 1); pearl(cv, cx + 6, cy + 2)
    out.append(cv.image())
    cv = Canvas(W, H)
    cv.blobs([(cx, cy + 1, 3.2), (cx - 3, cy + 1.5, 2.4), (cx + 3.5, cy + 0.5, 2.2)], L, M, D, E)
    pearl(cv, cx - 2, cy); pearl(cv, cx + 2, cy + 2)
    out.append(cv.image())
    return out, {"fps": 8, "anchor": [10, 10], "_doc": "Trà sữa trong thùng bị sóng ra (phanh gấp, ổ gà, va chạm). Đặt ở thùng hàng; f3 là vũng, engine có thể giữ f3 ~1 s rồi xoá."}


# ---------- E6 giao hàng thành công ----------
def fx_delivered():
    W, H = 24, 32
    note = Image.open(ROOT / "art/final/ui/hud-icons.png").convert("RGBA").crop((0, 0, 8, 8))
    out = []
    plans = [  # (y tờ tiền, cỡ, các sao (x,y,cánh))
        (20, 8, [(17, 19, 1)]),
        (12, 8, [(4, 12, 1), (20, 10, 1), (12, 4, 1)]),
        (6, 8, [(2, 8, 1), (21, 5, 1), (5, 1, 0), (19, 14, 0), (3, 15, 0)]),
        (6, 4, [(1, 6, 0), (22, 3, 0), (7, 0, 0), (20, 16, 0)]),
    ]
    for y, size, stars in plans:
        cv = Canvas(W, H)
        for sx, sy, arm in stars:
            cv.plus(sx, sy, arm, C("white"), C("wall-yellow"))
        im = cv.image()
        n = note if size == 8 else note.crop((1, 1, 7, 7)).resize((4, 4), Image.NEAREST)
        im.alpha_composite(n, ((W - n.width) // 2, y + (8 - n.height) // 2))
        out.append(im)
    return out, {"fps": 10, "anchor": [12, 24], "_doc": "Nổ ở vị trí khách khi giao xong: tờ tiền xanh (cùng icon HUD) bật lên rồi thu nhỏ. Engine bay số tiền '+35k' bằng pixel font cạnh đó."}


FX = {"fx-exhaust": fx_exhaust, "fx-skid": fx_skid, "fx-splash": fx_splash,
      "fx-impact": fx_impact, "fx-spill": fx_spill, "fx-delivered": fx_delivered}


def main():
    pal = {tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)) for h in PAL.values()}
    allrow = []
    for name, fn in FX.items():
        frames, meta = fn()
        d = OUT / name
        d.mkdir(parents=True, exist_ok=True)
        w, h = frames[0].size
        sheet = Image.new("RGBA", (w * 4, h), (0, 0, 0, 0))
        for i, f in enumerate(frames):
            f.save(d / f"f{i}.png")
            sheet.paste(f, (i * w, 0))
            bad = sum(1 for p in f.getdata() if p[3] not in (0, 255) or (p[3] and p[:3] not in pal))
            assert bad == 0, (name, i, bad)
        sheet.save(d / "sheet.png")
        meta = {"frames": 4, "frame_size": [w, h], "loop": False, **meta}
        (d / "sheet.json").write_text(json.dumps(meta, ensure_ascii=False, indent=2), encoding="utf-8")
        gif = []
        for f in frames + [Image.new("RGBA", (w, h))]:
            g = Image.new("RGBA", (w * 6, h * 6), (69, 67, 77, 255))
            g.alpha_composite(f.resize((w * 6, h * 6), Image.NEAREST))
            gif.append(g.convert("P"))
        gif[0].save(d / "preview.gif", save_all=True, append_images=gif[1:], duration=1000 // meta["fps"], loop=0)
        allrow.append(sheet)
    W = max(s.width for s in allrow) + 8
    H = sum(s.height + 4 for s in allrow) + 4
    big = Image.new("RGBA", (W, H), (69, 67, 77, 255))
    y = 4
    for s in allrow:
        big.alpha_composite(s, (4, y))
        y += s.height + 4
    big.resize((W * 6, H * 6), Image.NEAREST).save(OUT / "all_x6.png")
    print("ok", list(FX))


if __name__ == "__main__":
    main()

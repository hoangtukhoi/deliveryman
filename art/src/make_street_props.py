"""Vẽ bằng code: đèn giao thông (3 trạng thái) và dây điện trong hẻm (giai đoạn 3A).

Chạy:  python art/src/make_street_props.py
Xuất (art/work/props/):
  traffic-light.png + .json   4 frame 12x25: tắt, đỏ, vàng, xanh. Engine chọn frame theo lightAt() và
                              thêm quầng sáng bằng lớp đèn (ban đêm). Đặt ở góc vỉa hè ngay trước vạch dừng.
  wires.png + .json           dây điện: đoạn võng 64x20 nối liền ngang, nút rối 32x24, cột điện 18x52.
                              Vẽ ở lớp trên cùng (trên xe, dưới HUD), bắc ngang hẻm giữa 2 cột.
  preview_x6.png
"""
import json
import math
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "art/work/props"
PAL = json.loads((ROOT / "art/palette.json").read_text(encoding="utf-8"))["colors"]


def C(n):
    h = PAL[n]
    return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)) + (255,)


OUTLINE = C("outline")


def outline(im):
    p = im.load()
    W, H = im.size
    add = [(x, y) for y in range(H) for x in range(W) if not p[x, y][3] and any(
        0 <= nx < W and 0 <= ny < H and p[nx, ny][3] and p[nx, ny] != OUTLINE
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)))]
    for x, y in add:
        p[x, y] = OUTLINE
    return im


# ---------- đèn giao thông ----------
# Tương phản cao vì đèn rất nhỏ trên màn hình: đèn tắt gần như đen, đèn bật to 4x4, lõi trắng,
# và quầng màu đèn tràn ra vỏ hộp xung quanh.
# Đèn tắt cùng màu viền (gần đen): bản trước dùng đỏ sẫm, thu nhỏ trong game vẫn trông như đèn đỏ.
LAMPS = [("outline", "red-light", "red"), ("outline", "wall-yellow-light", "orange"), ("outline", "leaf-light", "leaf")]
TW, TH = 12, 24


def traffic_light(on):
    im = Image.new("RGBA", (TW, TH), (0, 0, 0, 0))
    p = im.load()
    for y in range(0, 17):                                    # vỏ hộp đèn
        for x in range(1, 11):
            p[x, y] = C("asphalt-deep")
    for y in range(0, 17):
        p[1, y] = C("asphalt")
    for x in range(1, 11):
        p[x, 0] = C("asphalt")
    for i, (off, lit, glow) in enumerate(LAMPS):
        y0 = 1 + i * 5
        if on == i:
            for yy in range(y0, y0 + 6):                      # quầng sáng trên vỏ
                for xx in range(2, 10):
                    if (xx in (2, 9) or yy in (y0, y0 + 5)) and not (xx in (2, 9) and yy in (y0, y0 + 5)):
                        p[xx, yy] = C(glow)
            for yy in range(y0 + 1, y0 + 5):
                for xx in range(3, 9):
                    if not (xx in (3, 8) and yy in (y0 + 1, y0 + 4)):
                        p[xx, yy] = C(lit)
            p[4, y0 + 2] = C("white"); p[5, y0 + 2] = C("white"); p[4, y0 + 3] = C("white")
        else:
            for yy in range(y0 + 2, y0 + 4):
                for xx in range(4, 8):
                    p[xx, yy] = C(off)
    for y in range(17, 22):                                   # cột
        p[5, y] = C("metal"); p[6, y] = C("metal-dark")
    for x in range(3, 9):
        p[x, 22] = C("metal") if x < 6 else C("metal-dark")
    return outline(im)


# ---------- dây điện ----------
WIRE = C("asphalt-deep")


def catenary(im, x0, x1, y_end, sag, col, phase=0.0):
    p = im.load()
    for x in range(x0, x1):
        t = (x - x0) / max(x1 - x0 - 1, 1)
        y = y_end + sag * 4 * t * (1 - t) + math.sin(t * math.pi * 2 + phase) * 0.4
        yi = int(round(y))
        if 0 <= yi < im.height:
            p[x, yi] = col


def wires_span():
    """Đoạn dây 64 px, hai đầu cùng độ cao nên nối liền khi lặp ngang."""
    im = Image.new("RGBA", (64, 20), (0, 0, 0, 0))
    for k, (y, sag) in enumerate(((3, 6), (5, 8), (8, 7), (10, 10))):
        catenary(im, 0, 64, y, sag, WIRE, k)
    return im


def wires_knot():
    """Nút dây rối (đặc sản Sài Gòn), đặt ở giữa nhịp."""
    im = Image.new("RGBA", (32, 24), (0, 0, 0, 0))
    p = im.load()
    for k, (y, sag) in enumerate(((3, 6), (5, 8), (8, 7), (10, 10))):
        catenary(im, 0, 32, y, sag * 0.5, WIRE, k)
    cx, cy = 16, 12
    for a in range(0, 360, 12):
        for r in (3, 4.5, 6):
            x = int(round(cx + math.cos(math.radians(a * 1.7 + r * 40)) * r))
            y = int(round(cy + math.sin(math.radians(a)) * r * 0.7))
            if 0 <= x < 32 and 0 <= y < 24:
                p[x, y] = WIRE if (a // 12) % 3 else C("asphalt")
    for y in range(cy + 5, cy + 11):              # dây thòng xuống
        p[cx - 2 + (y % 2), y] = WIRE
    p[cx + 3, cy + 6] = WIRE; p[cx + 3, cy + 7] = WIRE
    return im


def pole():
    """Cột điện bê tông đứng thẳng (cùng kiểu nhìn với đèn giao thông): xà ngang + sứ ở đỉnh,
    bình biến áp, chùm công tơ, chân cột. Dây 'span' móc vào xà ở y = 3..10."""
    W, H = 18, 52
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    p = im.load()
    for y in range(2, H - 2):                                   # thân cột thuôn dần
        half = 1 if y < 16 else 2
        for x in range(9 - half, 9 + half):
            p[x, y] = C("concrete-light") if x == 9 - half else C("asphalt-light") if x == 8 + half else C("concrete")
    for y in (20, 31, 42):                                       # vết nối khuôn đúc
        p[8, y] = C("concrete-light"); p[9, y] = C("concrete")
    for x in range(1, 17):                                       # xà ngang
        p[x, 4] = C("metal"); p[x, 5] = C("metal-dark")
    for x in (2, 6, 11, 15):                                     # sứ cách điện
        p[x, 2] = C("white"); p[x, 3] = C("white")
    for y in range(9, 18):                                       # bình biến áp bên phải
        for x in range(11, 16):
            p[x, y] = C("metal-light") if x == 11 else C("metal-dark") if x == 15 else C("metal")
    for x in range(11, 16):
        p[x, 9] = C("metal-light")
    p[13, 8] = C("white")
    for y in (11, 14):                                           # gân tản nhiệt
        for x in range(12, 15):
            p[x, y] = C("metal-dark")
    for bx, by in ((3, 24), (3, 29), (12, 26)):                  # chùm công tơ điện
        for y in range(by, by + 4):
            for x in range(bx, bx + 3):
                p[x, y] = C("white") if y == by else C("concrete-light")
        p[bx + 1, by + 2] = C("asphalt-deep")
    for y in range(27, 33):                                      # dây từ công tơ xuống
        p[6, y] = C("asphalt-deep")
    p[11, 30] = C("asphalt-deep"); p[11, 31] = C("asphalt-deep")
    for y in range(36, 40):                                      # tờ quảng cáo dán cột
        for x in range(7, 11):
            p[x, y] = C("wall-yellow-light") if (x + y) % 3 else C("paint-line")
    for x in range(5, 13):                                       # chân cột
        p[x, H - 3] = C("concrete") if x < 9 else C("asphalt-light")
        p[x, H - 2] = C("asphalt-light")
    return outline(im)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    pal = {tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)) for h in PAL.values()}
    frames = [traffic_light(s) for s in (None, 0, 1, 2)]
    tl = Image.new("RGBA", (TW * 4, TH + 1), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        tl.alpha_composite(f, (i * TW, 0))
    tl.save(OUT / "traffic-light.png")
    (OUT / "traffic-light.json").write_text(json.dumps(
        {"frames": ["off", "red", "yellow", "green"], "frame_size": [TW, TH + 1], "anchor": [6, 23],
         "_doc": "Chọn frame theo lightAt(): 'r' -> red, 'y' -> yellow, 'g' -> green; 'off' khi mất điện (sự kiện). "
                 "Đặt ở góc vỉa hè, xoay theo hướng làn đường. Ban đêm engine thêm quầng sáng màu đèn."},
        ensure_ascii=False, indent=2), encoding="utf-8")
    span, knot, pl = wires_span(), wires_knot(), pole()
    w = Image.new("RGBA", (64 + 2 + 32 + 2 + 18, 52), (0, 0, 0, 0))
    w.alpha_composite(span, (0, 0)); w.alpha_composite(knot, (66, 0)); w.alpha_composite(pl, (100, 0))
    w.save(OUT / "wires.png")
    (OUT / "wires.json").write_text(json.dumps(
        {"pieces": {"span": [0, 0, 64, 20], "knot": [66, 0, 32, 24], "pole": [100, 0, 18, 52]},
         "_doc": "Dây điện bắc ngang hẻm: lặp 'span' theo chiều ngang (2 đầu khớp nhau), thỉnh thoảng chèn 'knot', "
                 "đặt 'pole' (cột đứng, anchor ở chân cột [9, 50]) trên vỉa hè hai đầu, dây móc vào xà ở y 3-10. Vẽ ở lớp trên xe và người. Dây dọc thì xoay 90 độ."},
        ensure_ascii=False, indent=2), encoding="utf-8")
    for im in (tl, w):
        assert all(c[3] in (0, 255) and (not c[3] or c[:3] in pal) for c in im.getdata())
    # xem thử trên cảnh mẫu: 2 cột hai bên đường dọc, dây bắc ngang
    scene = Image.open(ROOT / "art/work/scene-sample.png").convert("RGBA").crop((300, 100, 520, 260))
    for k in range(4):
        scene.alpha_composite(frames[k], (20 + k * 16, 98))
    scene.alpha_composite(pl, (100, 2))
    scene.alpha_composite(pl, (200, 2))
    for x in range(0, 100, 64):
        scene.alpha_composite(span.crop((0, 0, min(64, 109 - x), 20)), (x, 3))
    scene.alpha_composite(span.crop((0, 0, 32, 20)), (109, 3)); scene.alpha_composite(knot, (141, 1))
    scene.alpha_composite(span.crop((32, 0, 64, 20)), (173, 3))
    scene.resize((scene.width * 4, scene.height * 4), Image.NEAREST).save(OUT / "preview_x4.png")
    print("ok")


if __name__ == "__main__":
    main()

"""Bà Tư cầm điện thoại, 4 biểu cảm cho minigame "Bà ơi bấm nút xanh!", sửa bằng code từ chân dung bà cụ đã duyệt.

Chạy:  python art/src/make_ba_tu_phone.py
Vào:   art/final/people/portraits/portrait-ba-cu.png (80 × 80)
Ra:    art/work/portraits/ba-tu-phone-{focus,confused,grumble,cry}.png + preview_ba_tu_phone_x4.png
Prompt Gemini tương ứng (khi có API trả phí): art/prompts/portrait-ba-tu-phone_v1.txt

Cách làm: xoá mắt / lông mày / môi về màu da rồi vẽ lại theo biểu cảm; thêm điện thoại đen có 2 bàn tay cầm trước ngực.
Toạ độ đo trên ảnh gốc: lông mày hàng 26-29, mắt hàng 32-33 (trái x 30-35, phải x 44-49), miệng hàng 43-45 (x 33-45).
"""
import json
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
PAL = json.loads((ROOT / "art/palette.json").read_text(encoding="utf-8"))["colors"]
C = {k: tuple(int(v[i:i + 2], 16) for i in (1, 3, 5)) + (255,) for k, v in PAL.items()}
SRC = ROOT / "art/final/people/portraits/portrait-ba-cu.png"
OUT = ROOT / "art/work/portraits"

SKIN, HAIR, BROW, LIP = C["skin"], C["hair"], C["concrete"], C["brick"]


def fill(px, x0, y0, x1, y1, col):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            px[x, y] = col


def dots(px, pts, col):
    for x, y in pts:
        px[x, y] = col


def clear_face(px):
    fill(px, 29, 26, 35, 29, SKIN)   # mày trái
    fill(px, 44, 26, 50, 29, SKIN)   # mày phải
    fill(px, 29, 31, 36, 34, SKIN)   # mắt trái
    fill(px, 43, 31, 50, 34, SKIN)   # mắt phải
    fill(px, 32, 42, 46, 46, SKIN)   # miệng (nụ cười gốc ở hàng 43-45)


def brows(px, left, right):
    dots(px, left, BROW)
    dots(px, right, BROW)


def phone(px, x, y, w=12, h=17, screen="dark"):
    """Điện thoại đứng, 2 bàn tay ôm hai bên (da), viền đen."""
    fill(px, x, y, x + w - 1, y + h - 1, C["outline"])
    sc = {"dark": C["blue-deep"], "bright": C["glass"]}[screen]
    fill(px, x + 1, y + 2, x + w - 2, y + h - 3, sc)
    if screen == "dark":
        dots(px, [(x + 2, y + 3), (x + 3, y + 3), (x + 2, y + 4)], C["blue-dark"])  # loá sáng góc trên-trái
    else:
        fill(px, x + 3, y + 5, x + w - 4, y + h - 6, C["white"])
    for hx in (x - 3, x + w - 1):  # bàn tay: khối da 4×6 có viền
        fill(px, hx, y + 6, hx + 3, y + 12, C["outline"])
        fill(px, hx + 1, y + 7, hx + 2, y + 11, C["skin"])
        dots(px, [(hx + 1, y + 7)], C["skin-light"])


def focus(px):
    # mày hạ thấp, mắt híp nhìn xuống (một vạch), môi mím thẳng
    brows(px, [(30, 28), (31, 28), (32, 28), (33, 29), (34, 29)], [(45, 29), (46, 29), (47, 28), (48, 28), (49, 28)])
    dots(px, [(x, 33) for x in range(30, 36)] + [(x, 33) for x in range(44, 50)], HAIR)
    dots(px, [(x, 44) for x in range(36, 43)], C["skin-dark"])
    phone(px, 34, 57)


def confused(px):
    # mày trái bình thường, mày phải nhướng cao; mắt tròn; miệng chữ o
    brows(px, [(30, 28), (31, 27), (32, 27), (33, 27), (34, 28)], [(44, 25), (45, 24), (46, 24), (47, 24), (48, 25)])
    for ex in (31, 45):
        fill(px, ex, 31, ex + 3, 33, HAIR)
        dots(px, [(ex + 1, 31)], C["white"])
    fill(px, 38, 43, 40, 45, C["outline"])
    dots(px, [(39, 44)], C["asphalt-deep"])
    phone(px, 50, 55, w=11, h=16)  # cầm xa, lệch sang phải


def grumble(px):
    # mày chau xuống phía giữa, mắt nhỏ, miệng trề (hình ∩)
    brows(px, [(29, 27), (30, 27), (31, 28), (32, 28), (33, 29), (34, 29)], [(44, 29), (45, 29), (46, 28), (47, 28), (48, 27), (49, 27)])
    fill(px, 31, 32, 34, 33, HAIR)
    fill(px, 45, 32, 48, 33, HAIR)
    dots(px, [(36, 45), (37, 44), (38, 44), (39, 44), (40, 44), (41, 44), (42, 45)], C["skin-dark"])
    phone(px, 34, 61)  # hạ thấp


def cry(px):
    # mắt nhắm cười (∩), nước mắt chảy, cười toe có răng; điện thoại giơ lên màn hình sáng
    brows(px, [(30, 27), (31, 26), (32, 26), (33, 26), (34, 27)], [(44, 27), (45, 26), (46, 26), (47, 26), (48, 27)])
    dots(px, [(31, 33), (32, 32), (33, 32), (34, 32), (35, 33)], HAIR)
    dots(px, [(44, 33), (45, 32), (46, 32), (47, 32), (48, 33)], HAIR)
    for tx in (31, 48):  # nước mắt
        dots(px, [(tx, 34), (tx, 35), (tx, 36), (tx - 1 if tx < 40 else tx + 1, 37), (tx - 1 if tx < 40 else tx + 1, 38)], C["glass"])
        dots(px, [(tx, 35)], C["blue"])
    fill(px, 35, 43, 43, 43, C["skin-dark"])
    fill(px, 36, 44, 42, 44, C["white"])
    dots(px, [(35, 43), (43, 43), (36, 45), (37, 45), (38, 45), (39, 45), (40, 45), (41, 45), (42, 45)], C["skin-dark"])
    phone(px, 34, 52, screen="bright")


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    src = Image.open(SRC).convert("RGBA")
    outs = []
    for name, fn in [("focus", focus), ("confused", confused), ("grumble", grumble), ("cry", cry)]:
        im = src.copy()
        px = im.load()
        clear_face(px)
        fn(px)
        im.save(OUT / f"ba-tu-phone-{name}.png")
        outs.append(im)
    prev = Image.new("RGBA", (84 * 5, 84), C["asphalt"])
    for k, im in enumerate([src] + outs):
        prev.paste(im, (k * 84 + 2, 2), im)
    prev.resize((prev.width * 4, prev.height * 4), Image.NEAREST).save(OUT / "preview_ba_tu_phone_x4.png")
    print("ok")


if __name__ == "__main__":
    main()

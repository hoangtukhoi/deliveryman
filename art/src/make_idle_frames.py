"""Tạo animation dừng xe xem điện thoại (ANIM A3) từ xe shipper đã duyệt, không dùng ảnh AI.

Chạy:  python art/src/make_idle_frames.py
Xuất:  art/work/anim/shipper-bike-idle/f0..f3.png, sheet.png, sheet.json, preview.gif

Ý tưởng lấy từ ảnh Gemini (art/raw/anim/idle-gemini.png), nhưng vẽ lại bằng code để giữ đúng xe đã duyệt:
  - chân TRÁI chống xuống đất (quần xanh đậm, giày nâu) thò ra bên trái xe;
  - tay trái rời tay lái, cầm điện thoại đen trước ngực (màn hình 1 pixel sáng);
  - vòng lặp: mũ cúi xuống 1px (lùi về phía dưới ảnh) để nhìn điện thoại, màn hình nháy khi bấm.
Toạ độ đo trên art/final/vehicles/shipper-bike.png (20 x 36). Đổi xe chuẩn thì đo lại.
"""
import json
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "art/final/vehicles/shipper-bike.png"
OUT = ROOT / "art/work/anim/shipper-bike-idle"
PAL = json.loads((ROOT / "art/palette.json").read_text(encoding="utf-8"))["colors"]


def rgb(name):
    h = PAL[name]
    return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)) + (255,)


OUTLINE = rgb("outline")
PAD = 2
HELMET = {13: (7, 12), 14: (7, 12), 15: (7, 12)}  # hàng: (cột đầu, cột cuối) của vùng mũ
BODY_FILL = rgb("asphalt")
# chân trái chống đất: (x, y, màu) theo toạ độ xe gốc (x âm là ra ngoài xe, đã có PAD bù)
LEG = [(3, 17, "blue-deep"), (3, 18, "blue-deep"), (2, 19, "blue-deep"), (3, 19, "blue-dark"),
       (2, 20, "blue-deep"), (1, 21, "skin-dark"), (2, 21, "skin-dark")]
GRIP_L = (4, 10)  # tay trái trên tay lái -> thành tay nắm (metal-dark)
PHONE = [(7, 16, "hair"), (8, 16, "hair"), (6, 16, "skin")]  # điện thoại + tay cầm, trước ngực
SCREEN = (8, 16)

FRAMES = [  # (mũ cúi, màn hình)
    (0, "glass"),
    (1, "glass"),
    (1, "white"),
    (1, "glass"),
]


def make(src, bow, screen):
    W, H = src.size
    out = Image.new("RGBA", (W + 2 * PAD, H), (0, 0, 0, 0))
    out.paste(src, (PAD, 0))
    op = out.load()
    sp = src.load()
    if bow:
        for y, (x0, x1) in HELMET.items():
            for x in range(x0, x1 + 1):
                op[x + PAD, y] = BODY_FILL
        for y, (x0, x1) in HELMET.items():
            for x in range(x0, x1 + 1):
                if sp[x, y] != BODY_FILL or y + bow > 15:
                    op[x + PAD, y + bow] = sp[x, y]
    gx, gy = GRIP_L
    op[gx + PAD, gy] = rgb("metal-dark")
    for x, y, c in PHONE:
        op[x + PAD, y] = rgb(c)
    op[SCREEN[0] + PAD, SCREEN[1]] = rgb(screen)
    for x, y, c in LEG:
        op[x + PAD, y] = rgb(c)
    fix = []
    for y in range(H):
        for x in range(out.width):
            if op[x, y][3]:
                continue
            for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if 0 <= nx < out.width and 0 <= ny < H and op[nx, ny][3] and op[nx, ny] != OUTLINE:
                    fix.append((x, y))
                    break
    for x, y in fix:
        op[x, y] = OUTLINE
    return out


def main():
    src = Image.open(SRC).convert("RGBA")
    OUT.mkdir(parents=True, exist_ok=True)
    frames = [make(src, *f) for f in FRAMES]
    for i, f in enumerate(frames):
        f.save(OUT / f"f{i}.png")
    w, h = frames[0].size
    sheet = Image.new("RGBA", (w * len(frames), h), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        sheet.paste(f, (i * w, 0))
    sheet.save(OUT / "sheet.png")
    meta = {"frames": len(frames), "frame_size": [w, h], "fps": 3, "loop": True, "anchor": [w // 2, h // 2],
            "_doc": "Shipper dừng xe chờ: chân trái chống đất, tay trái cầm điện thoại. f0 ngẩng -> f1 cúi nhìn "
                    "-> f2 bấm (màn hình sáng) -> f3 cúi. Lặp khi xe đứng yên quá ~1 giây."}
    (OUT / "sheet.json").write_text(json.dumps(meta, ensure_ascii=False, indent=2), encoding="utf-8")
    gif = []
    for k in [0, 0, 1, 2, 1, 2, 3, 3]:
        f = Image.new("RGBA", (w * 6, h * 6), (69, 67, 77, 255))
        f.alpha_composite(frames[k].resize((w * 6, h * 6), Image.NEAREST))
        gif.append(f.convert("P"))
    gif[0].save(OUT / "preview.gif", save_all=True, append_images=gif[1:], duration=330, loop=0)
    print("ok", w, h)


if __name__ == "__main__":
    main()

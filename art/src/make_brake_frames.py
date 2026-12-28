"""Tạo animation phanh gấp (ANIM A2) trực tiếp từ xe shipper đã duyệt, không dùng ảnh AI.

Chạy:  python art/src/make_brake_frames.py
Xuất:  art/work/anim/shipper-bike-brake/f0..f3.png, sheet.png, sheet.json, preview.gif

Mỗi frame = (CHÚI, ĐÈN, VĂNG):
  CHÚI: người lái (mũ hàng 13-15, lưng hàng 16-21) dịch lên trên k px, như bị quán tính đẩy về trước.
        Chỗ trống phía sau lưng thành yên xe (asphalt-deep).
  ĐÈN : 2 pixel đèn hậu (hàng 31) đổi từ đỏ sẫm sang đỏ sáng.
  VĂNG: phần đuôi (từ hàng 22 trở xuống: yên sau, thùng hàng) dịch sang PHẢI s px, như bánh sau bị trượt.
Sau khi biến đổi, chỗ hở viền được vá bằng màu outline (giống make_lean_frames.py).
Toạ độ đo trên art/final/vehicles/shipper-bike.png (20 x 36). Đổi xe chuẩn thì đo lại.
"""
import json
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "art/final/vehicles/shipper-bike.png"
OUT = ROOT / "art/work/anim/shipper-bike-brake"
PAL = json.loads((ROOT / "art/palette.json").read_text(encoding="utf-8"))["colors"]


def rgb(name):
    h = PAL[name]
    return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)) + (255,)


OUTLINE, SEAT = rgb("outline"), rgb("asphalt-deep")
LIGHT_OFF, LIGHT_ON = rgb("brick-dark"), rgb("red-light")
RIDER = {13: (7, 12), 14: (7, 12), 15: (7, 12)} | {y: (5, 14) for y in range(16, 22)}  # hàng: (cột đầu, cột cuối)
LIGHT_ROW = 31
TAIL_FROM = 22
PAD = 2

FRAMES = [  # (chúi, đèn, văng)
    (0, False, 0),
    (1, True, 0),
    (2, True, 1),
    (0, True, 0),
]


def make(src, lean, light, skid):
    W, H = src.size
    base = src.copy()
    bp = base.load()
    sp = src.load()
    if lean:
        # xoá chỗ người lái cũ thành yên, rồi vẽ người lái ở vị trí mới (cao hơn k px)
        for y, (x0, x1) in RIDER.items():
            for x in range(x0, x1 + 1):
                bp[x, y] = SEAT
        for y, (x0, x1) in RIDER.items():
            for x in range(x0, x1 + 1):
                bp[x, y - lean] = sp[x, y]
    if light:
        for x in range(W):
            if bp[x, LIGHT_ROW] == LIGHT_OFF:
                bp[x, LIGHT_ROW] = LIGHT_ON
    out = Image.new("RGBA", (W + 2 * PAD, H), (0, 0, 0, 0))
    op = out.load()
    for y in range(H):
        dx = skid if y >= TAIL_FROM else 0
        for x in range(W):
            if bp[x, y][3]:
                op[x + PAD + dx, y] = bp[x, y]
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
    meta = {"frames": len(frames), "frame_size": [w, h], "fps": 8, "loop": False, "anchor": [w // 2, h // 2],
            "_doc": "f0 bình thường (đèn tắt) -> f1 bóp phanh, đèn đỏ, người chúi -> f2 mạnh nhất, đuôi văng phải -> "
                    "f3 xe thẳng lại, đèn vẫn đỏ. Giữ f3 khi còn giữ phanh; nhả phanh thì về sprite thường."}
    (OUT / "sheet.json").write_text(json.dumps(meta, ensure_ascii=False, indent=2), encoding="utf-8")
    # gif xem thử
    gif = []
    for k in [0, 0, 1, 2, 2, 3, 3, 3]:
        f = Image.new("RGBA", (w * 6, h * 6), (69, 67, 77, 255))
        f.alpha_composite(frames[k].resize((w * 6, h * 6), Image.NEAREST))
        gif.append(f.convert("P"))
    gif[0].save(OUT / "preview.gif", save_all=True, append_images=gif[1:], duration=125, loop=0)
    print("ok", w, h)


if __name__ == "__main__":
    main()

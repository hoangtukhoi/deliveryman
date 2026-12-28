"""Tạo animation nghiêng xe khi vào cua (ANIM A1) trực tiếp từ xe shipper đã duyệt, không dùng ảnh AI.

Chạy:  python art/src/make_lean_frames.py
Xuất:  art/work/anim/shipper-bike-lean/f0.png .. f2.png  (rẽ TRÁI; rẽ phải = engine lật gương)
       art/work/anim/shipper-bike-lean/sheet.png          (3 frame xếp ngang)

Cách làm: nhìn từ trên xuống, xe nghiêng thì người lái và đầu xe dạt sang bên, đuôi xe và thùng hàng đứng yên.
Mỗi hàng pixel phía trên mốc PIVOT dịch sang trái một đoạn tăng dần về phía đầu xe (tối đa LEAN[i] px).
Sau khi dịch, chỗ các hàng lệch nhau có thể hở viền: pixel nền giáp pixel màu (không phải viền) được tô màu viền.
"""
import json
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "art/final/vehicles/shipper-bike.png"
OUT = ROOT / "art/work/anim/shipper-bike-lean"
PAL = json.loads((ROOT / "art/palette.json").read_text(encoding="utf-8"))["colors"]
OUTLINE = tuple(int(PAL["outline"][i:i + 2], 16) for i in (1, 3, 5)) + (255,)

LEAN = [0, 1, 2]   # độ dạt tối đa của đầu xe (px) cho f0, f1, f2
PIVOT = 24         # hàng bắt đầu thùng hàng (thùng: hàng 25-30): từ đây trở xuống không dịch
PAD = 2            # nới canvas mỗi bên để phần dạt không bị cắt


def lean(src, amount):
    W, H = src.size
    out = Image.new("RGBA", (W + 2 * PAD, H), (0, 0, 0, 0))
    sp, op = src.load(), out.load()
    top = next(y for y in range(H) if any(sp[x, y][3] for x in range(W)))
    for y in range(H):
        if y >= PIVOT or amount == 0:
            dx = 0
        else:
            # 0 ở PIVOT, tăng đều tới `amount` ở đầu xe
            dx = round(amount * (PIVOT - y) / (PIVOT - top))
        for x in range(W):
            if sp[x, y][3]:
                op[x + PAD - dx, y] = sp[x, y]
    # vá viền chỗ hàng lệch nhau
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
    frames = [lean(src, a) for a in LEAN]
    for i, f in enumerate(frames):
        f.save(OUT / f"f{i}.png")
    w, h = frames[0].size
    sheet = Image.new("RGBA", (w * len(frames), h), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        sheet.paste(f, (i * w, 0))
    sheet.save(OUT / "sheet.png")
    meta = {"frames": len(frames), "frame_size": [w, h], "fps": 8, "loop": False,
            "anchor": [w // 2, h // 2], "direction": "left (mirror for right)",
            "_doc": "f0 = thẳng (giống hệt shipper-bike.png, nới canvas 2 px mỗi bên); f1 nghiêng nhẹ; f2 nghiêng mạnh. "
                    "Vào cua: f0->f1->f2 rồi giữ f2; ra cua: f2->f1->f0."}
    (OUT / "sheet.json").write_text(json.dumps(meta, ensure_ascii=False, indent=2), encoding="utf-8")
    print("ok", w, h)


if __name__ == "__main__":
    main()

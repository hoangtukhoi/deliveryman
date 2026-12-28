"""Gom frame con chó (Gemini, ANIM C2) thành sheet cho engine.

Nguồn: art/work/people/dog-anim/f0..f7.png (từ process_sheet.py, khối 14, cao 22).
Bỏ f7 (gãi tai): logo Gemini đè lên, frame bị cắt mất đuôi. Còn 7 frame:
  0-3 chạy (lặp), 4 đứng, 5 sủa, 6 ngồi.
Ra: art/final/anim/dog-anim/ (f0..f6, sheet.png, sheet.json, preview.gif). Ô 11 x 22, neo giữa ô.
"""
import json
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "art/work/people/dog-anim"
OUT = ROOT / "art/final/anim/dog-anim"
CW, CH = 11, 22


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    frames = [Image.open(SRC / f"f{i}.png").convert("RGBA") for i in range(7)]
    sheet = Image.new("RGBA", (CW * len(frames), CH), (0, 0, 0, 0))
    gif = []
    for i, f in enumerate(frames):
        c = Image.new("RGBA", (CW, CH), (0, 0, 0, 0))
        c.alpha_composite(f, ((CW - f.width) // 2, (CH - f.height) // 2))
        c.save(OUT / f"f{i}.png")
        sheet.alpha_composite(c, (i * CW, 0))
        bg = Image.new("RGBA", (CW, CH), (160, 160, 168, 255))
        bg.alpha_composite(c)
        gif.append(bg.resize((CW * 8, CH * 8), Image.NEAREST).convert("P"))
    sheet.save(OUT / "sheet.png")
    gif[0].save(OUT / "preview.gif", save_all=True, append_images=gif[1:], duration=150, loop=0)
    (OUT / "sheet.json").write_text(json.dumps({
        "frames": len(frames), "frame_size": [CW, CH], "fps": 10, "loop": False, "anchor": [CW // 2, CH // 2],
        "clips": {"run": [0, 1, 2, 3], "stand": [4], "bark": [5], "sit": [6]},
        "_doc": "Chó nhìn từ trên xuống, đầu hướng lên trên ảnh (engine xoay theo hướng chạy). run lặp 10 fps; "
                "bark khi vừa phát hiện xe; sit khi nằm giữ nhà trong hẻm. Nguồn Gemini ANIM C2, src/make_dog_anim.py.",
    }, ensure_ascii=False, indent=2), encoding="utf8")
    print("dog-anim:", len(frames), "frame")


if __name__ == "__main__":
    main()

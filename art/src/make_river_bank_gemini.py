"""Nền Bãi Sông Lau bản Gemini (vẽ lại từ bản code make_river_bank.py, giữ bố cục).

Chạy:  python art/src/make_river_bank_gemini.py
Vào:   art/raw/props/river-bank_gemini_v1.png (683x384, chép từ Gemini web)
Ra:    art/final/props/river-bank.png (640x360, khối pixel 2x2 như phòng trọ)
Vá logo Gemini ở bờ sông bên phải bằng mảng cùng hàng lệch trái 80 px.
"""
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
im = Image.open(ROOT / "art/raw/props/river-bank_gemini_v1.png").convert("RGB")
x0, y0, x1, y1 = 540, 240, 590, 290      # logo
patch = im.crop((x0 - 80, y0, x1 - 80, y1))
im.paste(patch, (x0, y0))
small = im.resize((320, 180), Image.BOX)
small.resize((640, 360), Image.NEAREST).save(ROOT / "art/final/props/river-bank.png")
print("ok")

"""Hình cho minigame chữa cháy (FireHose.cs), lấy từ LimeZu Modern Exteriors: lửa 2 cỡ, lính cứu hỏa cầm vòi.
python -X utf8 art/src/make_v12_fire.py
"""
from pathlib import Path
from PIL import Image
A = Path("F:/modernexteriors-win/Modern_Exteriors_16x16/Animated_16x16/Animated_sheets_16x16")
OUT = Path(__file__).resolve().parents[2] / "art/final"
def cut(name, fw, dst):
    im = Image.open(A / f"{name}_16x16.png").convert("RGBA")
    d = OUT / dst; d.mkdir(parents=True, exist_ok=True)
    for i in range(im.width // fw): im.crop((i * fw, 0, i * fw + fw, im.height)).save(d / f"f{i}.png")
    print(dst, im.width // fw, (fw, im.height))
cut("Flame_5", 32, "anim/flame-s")
cut("Flame_6", 48, "anim/flame-l")
cut("Firefighter_Holding_Water_Hose_1", 32, "anim/firefighter")

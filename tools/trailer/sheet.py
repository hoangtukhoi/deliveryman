# Tờ ảnh xem nhanh: mỗi cảnh một hàng 5 khung. python sheet.py vi out.png [cảnh...]
import subprocess, sys, pathlib
from PIL import Image, ImageDraw
from shots import SHOTS
d = pathlib.Path(__file__).resolve().parents[2] / 'art/work/film' / sys.argv[1]
L = [s for s in SHOTS if len(sys.argv) < 4 or s.name in sys.argv[3:]]
W, H = 384, 216
im = Image.new('RGB', (W * 5, H * len(L))); dr = ImageDraw.Draw(im)
for r, s in enumerate(L):
    vf = f'crop=960:540:{max(0,min(960,s.zoom[0]-480))}:{max(0,min(540,s.zoom[1]-270))},' if s.zoom else ''
    for c in range(5):
        t = s.start + s.sec * (c + .05) / 4.15
        raw = subprocess.run(['ffmpeg', '-loglevel', 'error', '-ss', str(t), '-i', str(d / ((s.src or s.name) + '.mkv')), '-frames:v', '1', '-vf', vf + f'scale={W}:{H}', '-pix_fmt', 'rgb24', '-f', 'rawvideo', '-'], capture_output=True).stdout
        if len(raw) == W * H * 3: im.paste(Image.frombytes('RGB', (W, H), raw), (c * W, r * H))
    dr.text((4, r * H + 4), s.name, fill='red')
im.save(sys.argv[2])

# Dựng trailer: ghép cảnh (shoot.py quay sẵn), chữ, nhạc, tiếng động theo nhật ký của game.
# python -X utf8 make_trailer.py vi|en   ->  build/intro/
import subprocess, sys, pathlib, wave
import numpy as np
from PIL import Image, ImageDraw, ImageFont
import importlib
SET = importlib.import_module(sys.argv[2] if len(sys.argv) > 2 else 'shots'); SHOTS = SET.SHOTS  # tham số thứ hai: bộ cảnh khác, vd shots_poki
import music
ROOT = pathlib.Path(__file__).resolve().parents[2]; F = ROOT / 'art/work/film'; lang = sys.argv[1]
OUT = ROOT / 'build/intro'; OUT.mkdir(parents=True, exist_ok=True)
SR = music.SR; at = {}; t = 0
for s in SHOTS: at[s.name] = t; t += s.sec
TOTAL = t
# (cảnh bắt đầu, lệch, cảnh kết thúc, tiếng Việt, tiếng Anh, cao độ tâm chữ)
CAPS = [
    ('leave', .05, 'city', 'Một phòng trọ nhỏ', 'One small rented room', 170),
    ('city', .05, 'storm', 'Một thành phố lạ', 'A city you don\'t know', 900),
    ('storm', .05, 'night', 'Nắng mưa gì cũng chạy', 'Rain or shine, you ride', 900),
    ('night', .05, 'title', '30 ngày. Bạn sẽ thành ai?', '30 days. Who will you become?', 900),
]
CAPS = getattr(SET, 'CAPS', CAPS)
def cap_img(txt, path):
    f = ImageFont.truetype(str(ROOT / 'art/fonts/BeVietnamPro-Bold.ttf'), 72); pad = 22
    b = ImageDraw.Draw(Image.new('L', (1, 1))).textbbox((0, 0), txt, font=f, stroke_width=9)
    w, h = b[2] - b[0] + pad * 2, 130
    im = Image.new('RGBA', (w, h)); d = ImageDraw.Draw(im); xy = (pad - b[0], 8)
    d.text((xy[0], xy[1] + 7), txt, font=f, fill='#1c1a26', stroke_width=9, stroke_fill='#1c1a26')
    d.text(xy, txt, font=f, fill='#ffe08a', stroke_width=9, stroke_fill='#1c1a26')
    im.save(path)

def rd(p):
    with wave.open(str(p)) as w: return np.frombuffer(w.readframes(w.getnframes()), np.int16) / 32768., w.getframerate()
def pitch(x, sr, p): n = int(len(x) / p * SR / sr); return np.interp(np.arange(n) * p * sr / SR, np.arange(len(x)), x)
def sound():
    clips = {p.stem: rd(p) for p in (F / 'wav').glob('*.wav')}
    n = TOTAL * SR; mus = music.build(); L4 = 4 * SR; L10 = 10 * SR; k = getattr(SET, 'LOOPS', 0)
    if k: mus = np.concatenate([mus[L4:L10]] * k + [mus[L10:]])
    mus = mus[:n]; fx = np.zeros(n + SR * 4)
    for s in SHOTS:
        a = at[s.name]; L = []
        for ln in (F / lang / ((s.src or s.name) + '.txt')).read_text().splitlines():
            q = ln.split(); t0 = float(q[1]) - s.start
            if t0 < 0 or t0 >= s.sec: continue
            if q[0] == 'S' and q[2] in clips:
                x = pitch(*clips[q[2]], float(q[4])) * float(q[3]) * .5; i = int((a + t0) * SR)
                x = x[:int((s.sec - t0 + .25) * SR)].copy(); k = min(len(x), 2000); x[-k:] *= np.linspace(1, 0, k)
                fx[i:i + len(x)] += x
            elif q[0] == 'L': L.append([t0] + [float(v) for v in q[2:]])
        if not L: continue
        L = np.array(L); m = s.sec * SR; tt = np.arange(m) / SR; i = int(a * SR)
        ed = np.minimum(1, np.minimum(tt, s.sec - tt) * 40)
        for name, vol, rate, g in (('engine', L[:, 1], L[:, 2], .9), ('rain', L[:, 3], np.ones(len(L)), 1.1)):
            x, sr = clips[name]; ph = np.cumsum(np.interp(tt, L[:, 0], rate)) * sr / SR
            fx[i:i + m] += np.interp(ph % len(x), np.arange(len(x)), x) * np.interp(tt, L[:, 0], vol) * ed * g
    y = mus * .95 + fx[:n, None] * .55
    y = np.tanh(y / np.abs(y).max() * 1.7) * .84
    k = int(.8 * SR); y[-k:] *= np.linspace(1, 0, k)[:, None] ** 1.5
    with wave.open(str(F / f'{lang}.wav'), 'wb') as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((y * 32767).astype(np.int16).tobytes())

def crop(s): return f'crop=960:540:{max(0,min(960,s.zoom[0]-480))}:{max(0,min(540,s.zoom[1]-270))},scale=1920:1080:flags=neighbor,' if s.zoom else ''
def main():
    sound()
    cmd = ['ffmpeg', '-y', '-loglevel', 'error']; fc = ''
    for i, s in enumerate(SHOTS):
        cmd += ['-i', str(F / lang / ((s.src or s.name) + '.mkv'))]
        fc += f'[{i}:v]trim=start_frame={round(s.start*60)}:end_frame={round((s.start+s.sec)*60)},setpts=PTS-STARTPTS,{crop(s)}format=gbrp[v{i}];'
    fc += ''.join(f'[v{i}]' for i in range(len(SHOTS))) + f'concat=n={len(SHOTS)}:v=1[c];'
    cur = 'c'
    for k, (a, off, b, vi, en, y) in enumerate(CAPS):
        p = F / f'cap-{lang}-{k}.png'; cap_img(vi if lang == 'vi' else en, p)
        t0, t1 = at[a] + off, at[b] - .12; d = t1 - t0
        cmd += ['-loop', '1', '-framerate', '60', '-t', f'{d:.3f}', '-i', str(p)]
        n = len(SHOTS) + k
        fc += f'[{n}:v]format=rgba,fade=in:st=0:d=0.18:alpha=1,fade=out:st={d-0.15:.3f}:d=0.15:alpha=1,setpts=PTS+{t0}/TB[t{k}];'
        fc += f"[{cur}][t{k}]overlay=x=(W-w)/2:y='{y}-h/2+40*pow(max(0,1-(t-{t0})/.22),2)':eof_action=pass:format=gbrp[o{k}];"; cur = f'o{k}'
    fc += f"[{cur}]fade=in:st=0:d=0.3,fade=out:st={TOTAL-.4}:d=0.4,scale=out_color_matrix=bt709:out_range=tv,format=yuv420p[v]"
    cmd += ['-i', str(F / f'{lang}.wav')]
    out = OUT / SET.OUT[lang] if hasattr(SET, 'OUT') else OUT / ('AnhShipper-intro.mp4' if lang == 'vi' else 'DeliveryMan-intro.mp4')
    cmd += ['-filter_complex', fc, '-map', '[v]', '-map', f'{len(SHOTS)+len(CAPS)}:a', '-c:v', 'libx264', '-preset', 'slow', '-crf', '17', '-colorspace', 'bt709', '-color_primaries', 'bt709', '-color_trc', 'bt709',
            '-c:a', 'aac', '-b:a', '256k', '-movflags', '+faststart', '-t', str(TOTAL), str(out)]
    subprocess.run(cmd, check=True); print(out, out.stat().st_size / 1e6, 'MB')
main()

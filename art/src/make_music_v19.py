# Nhạc nền bản giờ thật: art/music/nghe-thu/*.mp3 -> Assets/Resources/Music/*.ogg
# Cắt khoảng lặng đầu/cuối, cân độ to về LUFS, nhỏ dần 4 giây cuối bài. Nguồn, giấy phép: art/music/nghe-thu/NGUON.txt
import re, subprocess, os
from concurrent.futures import ThreadPoolExecutor
R = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
SRC, OUT = os.path.join(R, 'art/music/nghe-thu'), os.path.join(R, 'unity/ShipperSaiGon/Assets/Resources/Music')
LUFS, PEAK = -20.0, -1.0
SONGS = ['purrple-saturday-morning', 'purrple-cloud-watching', 'purrple-this-feeling', 'purrple-park-3am', 'purrple-opening-the-window',
         'purrple-im-lost', 'purrple-indigo-dreams', 'tad-countryside', 'tad-rainy-forest', 'tad-morning-rain', 'tad-a-cup-of-tea', 'tad-oceanside']

def ff(*a): return subprocess.run(['ffmpeg', '-nostdin', '-hide_banner', '-y', *a], capture_output=True, text=True, encoding='utf-8', errors='ignore', check=True).stderr

def one(n):
    src, out = f'{SRC}/{n}.mp3', f'{OUT}/{n}.ogg'
    e = ff('-i', src, '-af', 'silencedetect=n=-45dB:d=0.5,ebur128=peak=true', '-f', 'null', '-')
    h, m, s = re.search(r'Duration: (\d+):(\d+):([\d.]+)', e).groups()
    end = dur = int(h) * 3600 + int(m) * 60 + float(s); start = 0
    for a, b in re.findall(r'silence_start: ([-\d.]+)[\s\S]*?silence_end: ([\d.]+)', e):
        if float(a) <= .05: start = max(0, float(b) - .05)
        elif float(b) >= dur - .2: end = float(a) + .4
    tail = e[e.rfind('Summary:'):]
    gain = min(LUFS - float(re.search(r'I:\s+(-?[\d.]+) LUFS', tail)[1]), PEAK - float(re.search(r'Peak:\s+(-?[\d.]+)', tail)[1]))
    ff('-ss', str(start), '-to', str(end), '-i', src, '-map', '0:a', '-map_metadata', '-1', '-af',
       f'volume={gain:.2f}dB,afade=t=out:st={end - start - 4:.2f}:d=4', '-ar', '44100', '-ac', '2', '-c:a', 'libvorbis', '-q:a', '6', out)
    r = ff('-i', out, '-af', 'ebur128', '-f', 'null', '-')
    got = re.findall(r'I:\s+(-?[\d.]+) LUFS', r)[-1]
    return f"{n}: {end - start:.1f}s gain {gain:.1f} -> {got} LUFS, {os.path.getsize(out) // 1024} KB"

os.makedirs(OUT, exist_ok=True)
with ThreadPoolExecutor(4) as ex:
    for l in ex.map(one, SONGS): print(l)

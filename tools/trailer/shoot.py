# Quay các cảnh cho trailer bằng chế độ -film của game (Film.cs).
# python -X utf8 shoot.py vi|en [cảnh...]      (không ghi cảnh nào = quay hết)
import subprocess, sys, shutil, pathlib, time
import importlib, os
SHOTS = importlib.import_module(os.environ.get('SHOTS', 'shots')).SHOTS
ROOT = pathlib.Path(__file__).resolve().parents[2]
APP = ROOT / 'art/work/film/app/AnhShipper.exe'
lang, only = sys.argv[1], sys.argv[2:]
out = ROOT / 'art/work/film' / lang
out.mkdir(parents=True, exist_ok=True)
FF = shutil.which('ffmpeg')
jobs = [s._replace(sec=s.sec + s.start) for s in SHOTS if not only or s.name in only]
def start(s):
    pre = out / s.name
    return subprocess.Popen([str(APP), '-film', s.scene, str(pre), str(s.sec + .1), '-seed', str(s.seed), '-ffmpeg', FF, '-lang', lang,
        '-screen-width', '1920', '-screen-height', '1080', '-screen-fullscreen', '0', '-popupwindow', '-logFile', str(pre) + '.log'])
run = []
while jobs or run:
    while jobs and len(run) < 3:
        s = jobs.pop(0); run.append((s, start(s), time.time()))
    for r in run[:]:
        s, p, t0 = r
        if p.poll() is None and time.time() - t0 < 240: continue
        if p.poll() is None: p.kill(); print(s.name, 'TREO')
        run.remove(r)
        log = pathlib.Path(str(out / s.name) + '.log').read_text('utf-8', 'ignore')
        bad = [l for l in log.splitlines() if 'Exception' in l or 'Film:' in l]
        print(s.name, f'{time.time()-t0:.0f}s', 'rc', p.returncode, bad[:3], flush=True)
    time.sleep(.3)

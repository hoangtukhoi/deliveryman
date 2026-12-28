# Từ build/web-poki dựng bản chơi thử trên máy (build/web-local) và nén build/poki/DeliveryMan-web.zip để nộp Poki.
# Chạy: python -X utf8 tools/web/local.py   (sau khi build web trong Unity)
import json, os, shutil, zipfile

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '../..'))
SRC, DST = ROOT + '/build/web-poki', ROOT + '/build/web-local'
cfg = json.load(open(SRC + '/index.json', encoding='utf8'))
if os.path.isdir(DST): shutil.rmtree(DST)
os.makedirs(DST)
shutil.copytree(SRC + '/Build', DST + '/Build')
page = open(os.path.dirname(__file__) + '/page.html', encoding='utf8').read()
for k in ('loader', 'data', 'framework', 'code'): page = page.replace('{%s}' % k, cfg[k + '_filename'])
page = page.replace('{version}', cfg['product_version'])
open(DST + '/index.html', 'w', encoding='utf8').write(page)
shutil.copy(os.path.dirname(__file__) + '/serve.py', DST)
open(DST + '/choi-thu.bat', 'w').write('@echo off\r\ncd /d "%~dp0"\r\nstart "" http://localhost:8123/\r\npython serve.py 8123\r\n')
out = ROOT + '/build/poki/DeliveryMan-web.zip'
with zipfile.ZipFile(out, 'w', zipfile.ZIP_DEFLATED, compresslevel=9) as z:
    for d, _, fs in os.walk(SRC):
        for f in fs: z.write(os.path.join(d, f), os.path.relpath(os.path.join(d, f), SRC))
print('zip %.2f MB' % (os.path.getsize(out) / 1e6))
for f in sorted(os.listdir(DST + '/Build')): print('%9.2f MB  %s' % (os.path.getsize(DST + '/Build/' + f) / 1e6, f))

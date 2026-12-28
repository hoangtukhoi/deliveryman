# Bìa game, ghép hoàn toàn từ sprite trong game (cùng một cỡ điểm ảnh, màu lấy ở palette.json), phóng to số nguyên lần.
# python -X utf8 art/src/make_cover.py  ->  build/cover/
import json, pathlib, random
from PIL import Image, ImageDraw, ImageFont
ROOT = pathlib.Path(__file__).resolve().parents[2]; FIN = ROOT / 'art/final'; OUT = ROOT / 'build/cover'; OUT.mkdir(parents=True, exist_ok=True)
PAL = {k: tuple(int(v[i:i + 2], 16) for i in (1, 3, 5)) for k, v in json.load(open(ROOT / 'art/palette.json', encoding='utf-8'))['colors'].items()}
def spr(p): return Image.open(FIN / (p + '.png')).convert('RGBA')
def trim(a): return a.crop(a.getbbox())
road = spr('tiles/tiles-road'); TJ = json.load(open(FIN / 'tiles/tiles-road.json'))['tiles']
def tile(n): x, y = TJ[n]; return road.crop((x * 16, y * 16, x * 16 + 16, y * 16 + 16))
def moto(i, p='anim/shipper-bike-moto'):
    a = spr(p); w = a.width // 8; return trim(a.crop((i * w, 0, i * w + w, a.height)))
def mix(a, b, t): return tuple(round(x + (y - x) * t) for x, y in zip(a, b))
def tint(a, c, t):
    o = a.copy(); px = o.load()
    for y in range(o.height):
        for x in range(o.width):
            r, g, b, al = px[x, y]
            if al: px[x, y] = mix((r, g, b), c, t) + (al,)
    return o

def sky(im, hz, sun):
    d = ImageDraw.Draw(im)
    bands = ['purple-dark', 'purple', 'pink-dark', 'red-light', 'orange', 'orange-light', 'wall-yellow-light']
    edge = [0, .16, .34, .52, .68, .83, .94, 1]
    for i, c in enumerate(bands):
        y0, y1 = round(edge[i] * hz), round(edge[i + 1] * hz)
        d.rectangle((0, y0, im.width, y1), fill=PAL[c])
        if i:                                             # mép răng cưa kiểu pixel: một hàng xen kẽ
            for x in range(0, im.width, 2): im.putpixel((x, max(0, y0 - 1)), PAL[c] + (255,))
            for x in range(1, im.width, 4): im.putpixel((x, max(0, y0 - 2)), PAL[c] + (255,))
    x, y, r = sun
    d.ellipse((x - r, y - r, x + r, y + r), fill=PAL['wall-yellow-light']); d.ellipse((x - r + 3, y - r + 3, x + r - 3, y + r - 3), fill=PAL['white'])

def skyline(im, base, seed, col, lo, hi, lit):
    R = random.Random(seed); d = ImageDraw.Draw(im); x = -4
    while x < im.width:
        w, h = R.randint(11, 22), R.randint(lo, hi)
        d.rectangle((x, base - h, x + w - 1, base), fill=col)
        if R.random() < .6: d.rectangle((x + 3, base - h - 4, x + 7, base - h), fill=col); d.line((x + 5, base - h - 8, x + 5, base - h), fill=col)
        for wy in range(base - h + 4, base - 3, 5):
            for wx in range(x + 3, x + w - 3, 4):
                if R.random() < lit: d.rectangle((wx, wy, wx + 1, wy + 1), fill=PAL['orange-light'])
        x += w + R.randint(-1, 2)

def facade(s, keep=54):
    # chỉ lấy mặt tiền và mép mái dưới, bỏ phần mái nhìn từ trên để chừa trời hoàng hôn
    a = trim(spr('buildings/' + s))
    if a.height <= keep: return a
    a = a.crop((0, a.height - keep, a.width, a.height)); px = a.load()
    for x in range(a.width):
        if px[x, 1][3]: px[x, 0] = PAL['outline'] + (255,)
        if px[x, 2][3] and 0 < x < a.width - 1 and px[x, 1] != PAL['outline'] + (255,): px[x, 1] = PAL['brick-light'] + (255,)
    return a

def street(im, shops, foot, x0):
    """dãy tiệm, vỉa hè, lòng đường; foot: hàng chân nhà"""
    walk = foot - 7; b = tile('sidewalk-brick-0'); b2 = tile('sidewalk-brick-1'); W, H = im.size
    for y in range(walk, foot + 12, 16):
        for x in range(0, W, 16): im.paste(b if (x // 16) % 3 else b2, (x, y))
    top = foot + 12; d = ImageDraw.Draw(im)
    for y in range(top, H, 16):
        for x in range(0, W, 16): im.paste(tile(f'road-{(x // 16 * 5 + y // 16 * 3) % 4}'), (x, y))
    d.rectangle((0, top, W, top + 1), fill=PAL['concrete-light']); d.rectangle((0, top + 2, W, top + 2), fill=PAL['outline'])
    x = x0
    for s in shops:
        a = facade(s); im.alpha_composite(a, (max(0, x), foot - a.height), (max(0, -x), 0)) if x < W else None
        x += a.width - 1
    return top

def shadow(im, cx, y, w):
    s = Image.new('RGBA', im.size); ImageDraw.Draw(s).ellipse((cx - w // 2, y - 3, cx + w // 2, y + 3), fill=PAL['outline'] + (110,)); im.alpha_composite(s)

def dash(im, y, x0=0):
    d = ImageDraw.Draw(im)
    for x in range(x0, im.width, 18): d.rectangle((x, y, x + 9, y + 1), fill=PAL['paint-line'])

def logo(lines, sc):
    f = ImageFont.truetype(str(ROOT / 'art/fonts/fusion-pixel-12px-proportional-latin.ttf'), 12); b = 2; ims = []
    for s in lines:
        m = Image.new('1', (200, 16)); ImageDraw.Draw(m).text((2, 1), s, font=f, fill=1); m = m.crop(m.getbbox())
        g = m.resize((m.width * sc, m.height * sc), 0).convert('L'); o = Image.new('RGBA', (g.width + b * 2, g.height + b * 2 + 2)); px = o.load(); q = g.load()
        for y in range(g.height):
            for x in range(g.width):
                if q[x, y]:
                    for j in range(-b, b + 3):
                        for i in range(-b, b + 1): px[x + b + i, y + b + j] = PAL['outline'] + (255,)
        for y in range(g.height):
            for x in range(g.width):
                if q[x, y]:
                    c = PAL['wall-yellow-light'] if y < g.height * .5 else PAL['wall-yellow']
                    if y < sc // 2: c = PAL['white']
                    if y >= g.height - sc: c = PAL['orange-light']
                    px[x + b, y + b] = c + (255,)
        ims.append(o)
    W = max(i.width for i in ims); H = sum(i.height for i in ims) - (len(ims) - 1) * 1
    r = Image.new('RGBA', (W, H)); y = 0
    for i in ims: r.alpha_composite(i, ((W - i.width) // 2, y)); y += i.height - 1
    return r

def speed(im, x, y):
    d = ImageDraw.Draw(im)
    for i, (dy, L) in enumerate(((2, 12), (10, 18), (19, 10), (27, 15))): d.rectangle((x - L - 3 - i % 2 * 3, y + dy, x - 4 - i % 2 * 3, y + dy), fill=PAL['white'])

def hero(im, x, y):
    a = trim(spr('people/portraits/portrait-shipper')); o = Image.new('RGBA', (a.width + 4, a.height + 2)); m = a.split()[3].point(lambda v: 255 if v else 0)
    for i in (0, 1, 2, 3, 4):                              # viền sáng để tách khỏi phố
        for j in (0, 1, 2):
            o.paste(PAL['wall-yellow-light'] + (255,), (i, j), m)
    o.alpha_composite(a, (2, 2)); y = max(y, im.height - o.height + 2); im.alpha_composite(o, (max(0, x), y), (max(0, -x), 0))

SHOPS = ['shop-grocery-tile', 'shop-flower-tile', 'shop-eatery', 'shop-milktea-tile', 'shop-pharmacy-tile', 'shop-household', 'shop-cafe']
def cover(size, sc, title, name, lay):
    W, H = size; im = Image.new('RGBA', size, PAL['purple-dark'] + (255,)); foot = lay['foot']
    sky(im, foot - 34, lay['sun'])
    skyline(im, foot - 30, 4, PAL['purple'], lay['far'][0], lay['far'][1], 0); skyline(im, foot - 30, 9, PAL['purple-dark'], lay['near'][0], lay['near'][1], .35)
    top = street(im, lay['shops'], foot, lay['x0']); dash(im, top + lay['dash'], 5)
    for k, (kind, x, dy) in enumerate(lay['peds']):
        a = trim(spr(kind)); shadow(im, x + a.width // 2, foot + dy, a.width); im.alpha_composite(a, (x, foot + dy - a.height))
    b = moto(0); bx, by = lay['bike']; shadow(im, bx + b.width // 2, by + b.height - 1, b.width); im.alpha_composite(b, (bx, by)); speed(im, bx, by)
    hero(im, *lay['hero'])
    l = logo(title, lay['lsc']); cx, y = lay['logo']; im.alpha_composite(l, (max(1, min(W - l.width - 1, cx - l.width // 2)), y))
    im.convert('RGB').resize((W * sc, H * sc), 0).save(OUT / f'{name}.png'); print(name, W * sc, H * sc, 'logo', l.size)

for lang, t in (('AnhShipper', ['ANH', 'SHIPPER']), ('DeliveryMan', ['DELIVERY', 'MAN'])):
    cover((240, 135), 8, t, f'{lang}-cover-1920x1080', dict(foot=105, sun=(46, 46, 24), far=(16, 34), near=(8, 26), shops=SHOPS[:5], x0=-26, dash=13, peds=[], bike=(168, 95), hero=(6, 56), lsc=3, logo=(156, 2)))
    cover((126, 100), 5, t, f'{lang}-cover-630x500', dict(foot=79, sun=(109, 26, 9), far=(10, 20), near=(5, 13), shops=SHOPS[1:4], x0=-12, dash=99, peds=[], bike=(84, 62), hero=(0, 42), lsc=2, logo=(63, 1)))
    cover((120, 180), 5, t, f'{lang}-cover-600x900', dict(foot=132, sun=(60, 76, 20), far=(8, 22), near=(4, 14), shops=SHOPS[1:4], x0=-20, dash=20, peds=[], bike=(80, 137), hero=(-4, 101), lsc=2, logo=(60, 8)))

"""Mẫu thiết kế khung hội thoại mới (chưa vào game). Ra: art/work/mockups/dialogue_*.png
Phần hình vẽ ở 640x360 rồi phóng 3x như game, chữ vẽ ở 1920x1080.
Chạy: python -X utf8 art/src/mock_dialogue.py <ảnh nền 640x360>"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
R = Path(__file__).resolve().parents[2]; S = 3
INK, CREAM, WHITE, GREY = '#1f1a24', '#f7f4ee', '#ffffff', '#7d7b84'
TEAL, TEALD, ORANGE, YEL, LINE = '#1b9a8a', '#0f5a58', '#df7a2c', '#f6df92', '#d9d3c6'
font = lambda b, px: ImageFont.truetype(str(R / f"art/fonts/BeVietnamPro-{'Bold' if b else 'Medium'}.ttf"), round(px * S))

def box(d, x, y, w, h, fill, line=INK, cut=2):
    """khối pixel có góc khuyết"""
    for k in range(cut + 1):
        d.rectangle([x + cut - k, y + k, x + w - 1 - cut + k, y + h - 1 - k], fill=line)
    for k in range(cut + 1):
        d.rectangle([x + 1 + cut - k, y + 1 + k, x + w - 2 - cut + k, y + h - 2 - k], fill=fill)

def wrap(t, f, w):
    out, cur = [], ''
    for q in t.split():
        n = (cur + ' ' + q).strip()
        if f.getlength(n) <= w * S or not cur: cur = n
        else: out.append(cur); cur = q
    return out + [cur]

def scene(bg, out, face, name, tag, col, text, choices=(), sel=0):
    im = Image.open(bg).convert('RGBA')
    shade = Image.new('RGBA', im.size)
    sd = ImageDraw.Draw(shade)
    for y in range(360):                       # tối dần xuống đáy theo bậc, phố vẫn thấy rõ phía trên
        sd.line([0, y, 640, y], fill=(31, 26, 36, 50 + int(150 * max(0, (y // 12 * 12 - 120) / 240))))
    im = Image.alpha_composite(im, shade)
    d = ImageDraw.Draw(im); T = []
    p = Image.open(R / f'art/final/people/portraits/portrait-{face}.png').convert('RGBA').resize((160, 160), 0)
    X, Y, W, H = 168, 262, 460, 84
    # bóng đổ + chân dung đứng sát đáy màn hình
    sh = Image.new('RGBA', p.size, (31, 26, 36, 130)); sh.putalpha(p.getchannel('A').point(lambda a: 130 if a else 0))
    im.alpha_composite(sh, (10, 200 + 4 - 4)); im.alpha_composite(p, (4, 202))
    # hộp lời
    box(d, X + 3, Y + 4, W, H, '#15111a', '#15111a', 3)
    box(d, X, Y, W, H, CREAM, INK, 3)
    d.rectangle([X + 4, Y + H - 4, X + W - 5, Y + H - 3], fill=LINE)
    for k in range(9):                         # đuôi hộp chỉ về người nói
        d.line([X - 8 + k, Y + 38 - k // 2, X - 8 + k, Y + 38 + k // 2 + 1], fill=CREAM)
        d.point([X - 8 + k, Y + 38 - k // 2 - 1], fill=INK); d.point([X - 8 + k, Y + 38 + k // 2 + 2], fill=INK)
    d.line([X, Y + 35, X, Y + 42], fill=CREAM)
    # bảng tên
    fn = font(1, 12); nw = int(fn.getlength(name) / S) + 20
    box(d, X + 12, Y - 12, nw, 21, col, INK, 2)
    d.line([X + 15, Y - 10, X + 12 + nw - 4, Y - 10], fill=YEL)
    T.append((X + 22, Y - 10, name, fn, WHITE))
    if tag:
        T.append((X + 12 + nw + 7, Y - 12 - 1, tag, font(0, 9.5), CREAM))
    ft = font(0, 12.5)
    for i, l in enumerate(wrap(text, ft, W - 40)): T.append((X + 18, Y + 14 + i * 19, l, ft, INK))
    # nút chọn hoặc dấu "bấm tiếp"
    if choices:
        cw, n = 250, len(choices)
        for i, (t, hint, hc) in enumerate(choices):
            on = i == sel; x = 628 - cw - (12 if on else 0); y = Y - 24 - (n - i) * 29; w = cw + (12 if on else 0)
            box(d, x + 2, y + 3, w, 25, '#15111a', '#15111a')
            box(d, x, y, w, 25, TEAL if on else CREAM)
            box(d, x + 5, y + 5, 15, 15, YEL if on else INK, INK, 1)
            fk = font(1, 10)
            T.append((x + 12.5 - fk.getlength(str(i + 1)) / S / 2, y + 5.5, str(i + 1), fk, INK if on else CREAM))
            T.append((x + 27, y + 4.5, t, font(1 if on else 0, 11), WHITE if on else INK))
            if hint:
                fh = font(1, 9.5); T.append((x + w - 9 - fh.getlength(hint) / S, y + 5.5, hint, fh, YEL if on else hc))
    else:
        for k in range(5): d.line([X + W - 22 + k, Y + H - 17 + k, X + W - 14 - k, Y + H - 17 + k], fill=ORANGE)
        T.append((X + W - 62, Y + H - 21.5, 'Space', font(0, 9), GREY))
    im = im.resize((640 * S, 360 * S), 0); d = ImageDraw.Draw(im)
    for x, y, t, f, c in T: d.text((round(x * S), round(y * S)), t, font=f, fill=c)
    im.convert('RGB').save(R / f'art/work/mockups/{out}.png')

bg = sys.argv[1]
scene(bg, 'dialogue_1', 'khach-nu', 'Mẹ bé Na', 'nhắn tin cho bạn', TEAL,
      'Chào em, chị là mẹ bé Na. Hôm đó chị đi làm về muộn, bé kể có chú shipper bù tiền mua bánh cho bé.')
scene(bg, 'dialogue_2', 'be-na', 'Bé Na', '', ORANGE,
      'Chú ơi con đếm được 200 nghìn à... Bánh là để sinh nhật mẹ con. Chú bán cho con được không?',
      [('Bù tiền túi cho bé', '-50k', ORANGE), ('Gọi shop xin giảm giá', '', GREY), ('Xin lỗi bé, mang bánh về shop', '', GREY)])

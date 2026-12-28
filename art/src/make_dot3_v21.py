"""Bản 2.1 đợt 3: đài khuya, hộp vòng cổ mèo, đèn quay. Mấy món này cắt từ LimeZu (đã mua, bắt buộc credit).
Ra:
  props/room2-kv-dai.png      radio có cần ăng-ten (8_Gym 101)
  props/room2-kv-vongco.png   hộp gỗ mở nắp, trong có đồ màu (21_Clothing 199)
  props/room2-kv-denquay.png  đèn quay phim có chân (23_Television 8)
  props/veke21.png            6 hình 9x9 để tụi nhỏ vẽ ké lên bảng phấn: tim, nốt nhạc, mặt trời, trăng, giọt nước, chữ Z (tách nét từ bong bóng cảm xúc LimeZu props/emo21)
  props/vong21.png            lớp vòng cổ đặt chồng lên catw-<mã> (42 khung 26x26, lấy từ chỗ khác nhau giữa catc và catw của bản 2.0):
                              đỏ (226,50,56) = vòng, game đổi màu này theo màu mình chọn; chuông vàng để nguyên
Chạy: python -X utf8 art/src/make_dot3_v21.py   rồi  python -X utf8 art/work/v21/sync.py
"""
import re
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
P = ROOT / "art/final/props"
SG = Path("F:/moderninteriors-win/1_Interiors/16x16/Theme_Sorter_Shadowless_Singles")


def one(theme, n):
    d = [x for x in SG.iterdir() if x.name.startswith(theme)][0]
    p = [p for p in d.glob("*.png") if int(re.findall(r"(\d+)$", p.stem)[0]) == n][0]
    im = Image.open(p).convert("RGBA")
    return im.crop(im.getbbox())


one("8_Gym", 101).save(P / "room2-kv-dai.png"); one("21_Cloth", 199).save(P / "room2-kv-vongco.png"); one("23_Tele", 8).save(P / "room2-kv-denquay.png")

# lớp vòng cổ = chỗ khác nhau giữa catc-<mã> (đeo vòng) và catw-<mã> (không đeo) của bản 2.0; 10 con cùng dáng nên cùng một lớp
RED, GOLD = (226, 50, 56, 255), (255, 214, 82, 255); lop = None
for f in sorted(P.glob("catw-*.png")):
    a, c = Image.open(f).convert("RGBA"), Image.open(P / f.name.replace("catw-", "catc-")).convert("RGBA")
    d = {(x, y): c.getpixel((x, y)) for y in range(a.height) for x in range(a.width) if a.getpixel((x, y)) != c.getpixel((x, y))}
    assert set(d.values()) <= {RED, GOLD}, (f.stem, set(d.values()))
    if f.stem == "catw-sushi": continue  # con Sushi vốn có sẵn vòng của nó, chuông trùng màu nên không thấy khác
    assert lop in (None, d), f.stem; lop = d
o = Image.new("RGBA", (42 * 26, 26), (0, 0, 0, 0)); [o.putpixel(p, q) for p, q in lop.items()]
o.save(P / "vong21.png"); print("vong", len(lop), "diem; theo hang:", [sum(1 for (x, y) in lop if x // 26 // 6 == r) for r in range(7)])
# tụi nhỏ vẽ ké: nhặt đúng nét màu của sáu hình trong bong bóng cảm xúc, bỏ nền trắng và viền bong bóng
em = Image.open(P / "emo21.png").convert("RGBA"); vk = Image.new("RGBA", (9 * 6, 9), (0, 0, 0, 0))
NET = ((1, "af4040 ffa0a0 881616 d93232 fc5454 ff8575 e63f38 a82b2d"), (9, "353556 404064 4f5379 8e97c7"), (15, "f8d239 f2b22b ed931e fff59a ffe57b"), (17, "f8d239 ffe57b ffcc00 fcc500 f2b22b ed931e"), (21, "50a7e8 4995e3 4280dd b7ffee 1652b9"), (7, "defff7 b7ffee 95e3e3 5ec8fc 4995e3 4280dd 406ac5"))
for n, (f, cols) in enumerate(NET):
    pts = [(x, y) for y in range(4, 13) for x in range(4 if n != 1 else 5, 12 if n != 1 else 11) if em.getpixel((f * 16 + x, y))[3] and "%02x%02x%02x" % em.getpixel((f * 16 + x, y))[:3] in cols.split()]
    x0, y0 = min(p[0] for p in pts), min(p[1] for p in pts); w, h = max(p[0] for p in pts) - x0 + 1, max(p[1] for p in pts) - y0 + 1; print("ve ke", n, w, h, len(pts)); assert w <= 9 and h <= 9
    for x, y in pts: vk.putpixel((n * 9 + x - x0, y - y0), (255, 255, 255, 255))
    print("\n".join("".join("#" if vk.getpixel((n * 9 + i, j))[3] else "." for i in range(9)) for j in range(h)))
vk.save(P / "veke21.png")

L = [Image.open(P / "room2-kv-dai.png"), Image.open(P / "room2-kv-vongco.png"), o.crop((0, 0, 26 * 26, 26)), vk]
pg = Image.new("RGB", (1300, 300), (150, 140, 128)); y = 6
for im, z in zip(L, (6, 6, 1, 8)):
    q = im.resize((im.width * z, im.height * z), 0); pg.paste(q, (6, y), q); y += q.height + 8
pg.save(ROOT / "art/work/v21/xem/dot3.png")

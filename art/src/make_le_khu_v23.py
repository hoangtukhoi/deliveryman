"""Khu chơi riêng của mỗi lễ (LeKhu.cs, chỉ bản giờ thật): ô trong sổ lễ (props/so/<lễ>-<số>), món thưởng đủ sổ (props/room2-le-so-<lễ>), đồ dựng ngoài khu lễ (fest/kl-*).
Ghép từ LimeZu Modern Interiors / Exteriors (bắt buộc credit), không vẽ tay.
Chạy:  python -X utf8 art/src/make_le_khu_v23.py [trai ...] [xem]   rồi  python -X utf8 art/work/v21/sync.py"""
import sys

from PIL import Image, ImageDraw

from make_le_bo_v23 import FEST, PHONG, gon, khong_bong, nen, xep
from make_mg_v22 import ROOT, hinh

SO = PHONG / "so"
RA = {}


def o_so(le, *ds):
    """icon ô sổ lễ, lọt trong 34 x 34: mỗi món một mã hình, hoặc ảnh"""
    SO.mkdir(exist_ok=True)
    for i, k in enumerate(ds):
        im = khong_bong((hinh(k) if isinstance(k, str) else k).convert("RGBA"))
        assert im.width <= 34 and im.height <= 34, (le, i, im.size)
        im.save(SO / f"{le}-{i}.png"); RA[f"so-{le}-{i}"] = im


def nguoi(ten, dang="idle-down", lat=False):
    im = Image.open(ROOT / f"art/final/anim/{ten if ten == 'shipper' else 'ped-' + ten}-{dang}/f0.png").convert("RGBA"); im = im.crop(im.getbbox())
    return im.transpose(Image.FLIP_LEFT_RIGHT) if lat else im


def dat(nen, h, x, y, lat=False):
    """dán hình h, giữa đáy ở (x, y); lọt ra ngoài thì cắt"""
    im = (hinh(h) if isinstance(h, str) else Image.open(h) if hasattr(h, "exists") else h).convert("RGBA"); im = im.transpose(Image.FLIP_LEFT_RIGHT) if lat else im
    a, b = round(x - im.width / 2), y - im.height; q = Image.new("RGBA", nen.size); q.paste(im, (a, b)); nen.alpha_composite(q)


def co(im, y0=0):
    """lát cỏ công viên từ hàng y0 trở xuống"""
    o = Image.open(ROOT / "art/final/tiles/tiles-park.png").convert("RGBA")
    for y in range(y0, im.height, 16):
        for x in range(0, im.width, 16):
            k = (x * 3 + y * 5) // 16 % 4 * 16; im.paste(o.crop((k, 0, k + 16, 16)), (x, y))


# khung gỗ như mấy tấm hình đang treo trong phòng (room2-poster): viền đậm, gỗ cam sáng trên tối dưới
V, G1, G2, G3 = (60, 48, 74, 255), (232, 168, 92, 255), (214, 140, 78, 255), (150, 84, 62, 255)
def khung(im):
    w, h = im.width + 6, im.height + 6; o = Image.new("RGBA", (w, h), V); d = ImageDraw.Draw(o)
    d.rectangle((1, 1, w - 2, h - 2), fill=G2); d.line((1, 1, w - 2, 1), fill=G1); d.line((1, h - 2, w - 2, h - 2), fill=G3); d.rectangle((2, 2, w - 3, h - 3), fill=V); o.paste(im, (3, 3)); return o


def thuong(le, ve):
    """tấm hình chụp chung, thưởng khi đủ sổ. Vẽ trên lòng 40 x 28 rồi bỏ 5 hàng trên: cả khung 46 x 29, vách phòng mới thuê chỉ vừa cỡ đó"""
    im = Image.new("RGBA", (40, 28), (110, 170, 90, 255)); ve(im); im = khung(im.convert("RGB").convert("RGBA").crop((0, 5, 40, 28))); im.save(PHONG / f"room2-le-so-{le}.png"); RA["thuong-" + le] = im


def ngoai(ten, im):
    im = khong_bong(im.convert("RGBA")); im.save(FEST / f"kl-{ten}.png"); RA["kl-" + ten] = im


def trai():
    T = "e:tr:"
    can = T + "Fish_Bucket_3"
    o_so("trai", T + "Campfire_Marshmallow_1", "ms:209", T + "Campfire_3", T + "Life_Buoy_1", can, T + "Cut_Wood_2", T + "Lantern_4", T + "Sign_4")

    def hinh_chung(im):                                      # Tít với mình ngồi cạnh đống lửa, sau lưng là hồ, bên kia hồ là rừng thông
        ho = Image.open(PHONG / "m7-lake.png").convert("RGBA"); co(im)
        for x, y in ((10, 11), (30, 11), (0, 14), (20, 14), (40, 14)):
            dat(im, PHONG / "m2-tree-4.png", x, y)
        im.paste(ho.crop((86, 40, 126, 47)), (0, 9)); im.alpha_composite(ho.crop((38, 82, 78, 98)), (0, 11))
        dat(im, T + "Campfire_3", 32, 27); dat(im, nguoi("tit", "sit-down"), 7, 29); dat(im, nguoi("shipper", "sit-down"), 20, 31)
    thuong("trai", hinh_chung)
    ngoai("trai-noi", hinh("kt:196"))


def xem():
    W, x, y, h = 1400, 6, 6, 0; o = Image.new("RGBA", (W, 1400), (120, 150, 110, 255)); d = ImageDraw.Draw(o)
    for n, im in RA.items():
        im = im.resize((im.width * 2, im.height * 2), 0)
        if x + max(im.width, 60) > W:
            x, y, h = 6, y + h + 18, 0
        o.alpha_composite(im, (x, y)); d.text((x, y + im.height + 2), f"{n} {im.width // 2}x{im.height // 2}", fill="white"); x += max(im.width, 7 * len(n) + 36) + 10; h = max(h, im.height)
    o.crop((0, 0, W, y + h + 22)).save(ROOT / "art/work/v23/tam/khu.png")


if __name__ == "__main__":
    for f in sys.argv[1:] or ["trai"]:
        globals()[f]() if f != "xem" else None
    xem()

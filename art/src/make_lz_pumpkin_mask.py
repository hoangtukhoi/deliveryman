"""Bản 1.7: shipper đội mặt nạ bí ngô (mua ở Tiệm Bí Ngô, Đồi Sương Mù). Không vẽ tay:
  thân = Modern_Exteriors_Characters_Postman_16x16_1 (giống make_shipper_limezu.py, cùng đổi màu áo/quần)
  đầu  = Accessory_24_Pumpkin_Head_16x16 của Character_Generator_Addons, cùng lưới 16x32 nên dán thẳng lên từng khung.
Ra: art/final/anim/shipperbn-walk{,-down,-side}/f0..3, shipperbn-idle{,-down,-side}/f0..5 (quy ước tên như ped-*: "walk" = quay lưng)
Chạy: python -X utf8 art/src/make_lz_pumpkin_mask.py"""
import sys
from pathlib import Path

from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parent))
import make_shipper_limezu as sh  # noqa: E402  (import là chạy lại bộ shipper: cùng kết quả)

ADD = Path("F:/modernexteriors-win/Modern_Exteriors_16x16/Character_Generator_Addons_16x16")
head = Image.open(ADD / "Accessory_24_Pumpkin_Head_16x16.png").convert("RGBA")
def raw(row, i):
    """khung thân + đầu bí: trong mấy hàng có bí ngô, bỏ phần mũ bảo hiểm thò ra ngoài quả bí"""
    box = (i * 16, row * 32, i * 16 + 16, row * 32 + 32)
    body, pk = sh.sheet.crop(box), head.crop(box)
    bb = pk.getbbox()
    if bb:
        bp, hp = body.load(), pk.load()
        for y in range(bb[1], bb[3] - 2):  # chừa 2 hàng đáy quả bí cho cổ áo
            for x in range(16):
                if hp[x, y][3] == 0:
                    bp[x, y] = (0, 0, 0, 0)
    body.alpha_composite(pk)
    return body


def walk(dirn):
    w = [sh.recolor(raw(sh.WALK, dirn * 6 + i)) for i in range(6)]
    idle = [sh.recolor(raw(sh.IDLE, dirn * 6 + i)) for i in range(6)]
    allf = sh.trim([w[1], idle[0], w[4], w[3]] + idle)
    return allf[:4], allf[4:]


for d, n in ((sh.D, "-down"), (sh.R, "-side"), (sh.U, "")):
    wk, idl = walk(d)
    sh.save(f"shipperbn-walk{n}", wk)
    sh.save(f"shipperbn-idle{n}", idl)
prev = [Image.open(sh.OUT / f"shipperbn-walk{n}/f1.png") for n in ("-down", "-side", "")]
W = sum(p.width for p in prev) + 8
im = Image.new("RGBA", (W, max(p.height for p in prev)), (60, 60, 80, 255))
x = 0
for p in prev:
    im.alpha_composite(p, (x, 0)); x += p.width + 4
im.resize((im.width * 6, im.height * 6), Image.NEAREST).save(sh.ROOT / "art/work/v17/shipper-pumpkin.png")
print("ok shipperbn")

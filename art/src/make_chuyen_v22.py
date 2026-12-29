"""Bản 2.1.1: đồ dàn cảnh cho mấy chuyện vỉa hè (Happenings.cs, bảng Stage): lời kể có món gì thì ngoài phố thấy món đó.
Tất cả cắt từ LimeZu (bắt buộc credit), xoài là táo LimeZu đổi màu. Ra: art/final/props/hap/<tên>.png
Chạy:  python -X utf8 art/src/make_chuyen_v22.py   rồi  python -X utf8 art/work/v21/sync.py
"""
from pathlib import Path

from PIL import Image

import map21 as Q
import map21_phuong as F

OUT = Q.ROOT / "art/final/props/hap"; OUT.mkdir(parents=True, exist_ok=True)
MI = Path("F:/moderninteriors-win/1_Interiors/16x16/Theme_Sorter_Shadowless_Singles")
XOAI = {(214, 54, 54): (244, 176, 56), (171, 44, 52): (226, 142, 44), (232, 88, 72): (250, 206, 92)}


def nha(chu_de, so):
    for p in (MI / chu_de).glob("*.png"):
        if p.stem.split("_")[-1] == str(so):
            im = Image.open(p).convert("RGBA"); return im.crop(im.getbbox())
    raise SystemExit(f"không có {chu_de} {so}")


def bo_bong(im):
    """bỏ bóng xám dưới chân của hình LimeZu"""
    im = im.copy(); px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            if 0 < px[x, y][3] < 200:
                px[x, y] = (0, 0, 0, 0)
    return im.crop(im.getbbox())


def xoai(im):
    """táo đỏ -> xoài vàng: đổi mọi điểm ngả đỏ, giữ lá với rổ"""
    im = im.copy(); px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a and r > 140 and g < 110 and b < 110 and r - g > 80:
                k = (r + g + b) / 330; px[x, y] = (min(255, int(238 * k)), min(255, int(168 * k)), min(255, int(58 * k)), a)
    return im


def luu(ten, im):
    im.save(OUT / (ten + ".png")); print(ten, im.size, end="  ")


if __name__ == "__main__":
    luu("bong-bong", nha("10_Birthday_Party_Singles_Shadowless", 21)); luu("may-anh", nha("23_Television_and_Film_Studio_Singles_Shadowless", 1))
    luu("thang", Q.pic("vi:Tree_House_Ladder_1")); luu("ro-xoai", xoai(Q.pic("tr:Basket_2"))); luu("xoai-roi", xoai(Q.pic("tr:Apples_2")))
    luu("thung-ca", Q.pic("tr:Fish_Crate_8")); luu("xo-ca", Q.pic("tr:Fish_Bucket_2")); luu("ghe-xep", Q.pic("tr:Chair_9")); luu("thung-go", Q.pic("tr:Pier_Crates_5"))
    ban = Q.pic("xe:Street_Food_Table_5").copy(); giay = nha("2_Living_Room_Singles_Shadowless", 28); ban.alpha_composite(giay, ((ban.width - giay.width) // 2, 2)); luu("ban-boi", ban)
    # đống đồ bỏ, cái ví, đôi dép trôi: thay cho hình cỡ lớn của minigame (props/mini/*) vốn to gấp đôi người
    for ten, k in (("thung-giay", "gs:Box_10"), ("thung-do", "gs:Box_5"), ("thung-sach", "gs:Box_8"), ("tui-rac", "tp:Trash_2"), ("tui-rac-2", "tp:Trash_1"), ("vo-xe", "tr:Tire_1"), ("vi", "tp:Cardboard_Trash_2")):
        luu(ten, Q.pic(k))
    luu("dep", nha("20_Japanese_Interiors_Singles_Shadowless", 114))
    cay = Image.open(Q.ROOT / "art/final/props/tree-round.png").convert("RGBA"); trai = xoai(Q.pic("tr:Apples_1"))      # cây xoài: cây tròn của phố, treo thêm trái
    for x, y in ((8, 10), (20, 6), (31, 12), (13, 20), (26, 21), (35, 22), (5, 22)):
        cay.alpha_composite(trai, (x - trai.width // 2, y))
    luu("cay-xoai", cay); luu("can-cau", nha("9_Fishing_Singles_Shadowless", 13))
    # tia nước vọt lên
    fr = Q.anim("Fire_Hydrant_Water_Jet_16x16.png", 48); w, h = fr[0].size; st = Image.new("RGBA", (w * len(fr), h - 18))      # rút ngắn thân tia cho vừa ống nước vỉa hè
    for i, f in enumerate(fr):
        st.alpha_composite(f.crop((0, 0, w, 38)), (i * w, 0)); st.alpha_composite(f.crop((0, 56, w, h)), (i * w, 38))
    luu("tia-nuoc", st); print("khung", w)
    # chim: tờ bồ câu 6 khung
    fr = Q.anim("Pigeon_16x16.png", 16); st = Image.new("RGBA", (fr[0].width * len(fr), fr[0].height))
    for i, f in enumerate(fr):
        st.alpha_composite(f, (i * fr[0].width, 0))
    luu("chim", st); print("khung chim", fr[0].width)
    c = Q.City(1); n = F.xe_may(c, F.XE_MAU[0], 0) if hasattr(F, "XE_MAU") else None
    if n:
        luu("xe-dung", c.sp[n][0][0])

"""Bố cục cảnh vật từng map thành phố (gọi từ make_map21.py). Mỗi map một hàm nhận City c; toạ độ trong khối tính bằng ô (0..17), chân đồ ở (lx, ly)."""
import math
import random
from pathlib import Path

import numpy as np
from PIL import Image

import map21 as Q
import map21_vo as V
from map21 import Khoi, STONE, BRICK, anim, tile, pic, S7

CT = "2_City_Terrains_16x16"
LAT_BE = [tile(9 + i, 23 + j, sheet=CT) for j in range(4) for i in range(4)]        # gạch vuông màu kem
LAT_TRANG = [tile(9 + i, j, sheet=CT) for j in range(4) for i in range(4)]
NHUA = [tile(i, 4 + j, sheet=CT) for j in range(4) for i in range(4)]                # mặt nhựa

LAT_XAM = [tile(39 + i, j, sheet=CT) for j in range(4) for i in range(4)]            # gạch vuông xám

PHOI = [("Clothes_Hanging_1_16x16.png", 64), ("Clothes_Hanging_2_16x16.png", 64), ("Clothes_Hanging_3_16x16.png", 64)]


def phoi(k, i, lx, ly):
    """dây phơi đồ bay nhẹ theo gió"""
    n = f"phoi{i}"
    if n not in k.c.sp:
        k.c.add(n, anim(*PHOI[i]), 5)
    k.p(n, lx, ly, (60, 4))


def bo_cau(c, x, y, w, h):
    """đàn bồ câu trên sân"""
    for n, f in (("bocau-dung", "Pigeon_16x16.png"), ("bocau-di", "Pigeon_2_16x16.png")):
        if n not in c.sp:
            c.add(n, anim(f, 16), 6)
    c.mob("bocau", x, y, w, h, 12)


def ga(c, x, y, w, h):
    from PIL import Image as I
    A = Q.ROOT / "art/final/anim"
    if "ga-dung" not in c.sp:
        fr = [I.open(A / f"ga-nho/f{i}.png").convert("RGBA") for i in range(6)]
        c.add("ga-dung", fr[:1]); c.add("ga-di", fr)
    c.mob("ga", x, y, w, h, 14)


def nong(c, side, y0, y1):
    """hình ghe có sẵn nước nông xung quanh: chỗ ghe đậu không vẽ lòng sông sâu"""
    for y in range(max(0, y0), min(c.NY, y1)):
        for cc in range(S7):
            c.deep[y][c.strip_x(side, cc)] = False


def ghe_xuong(c, side, y, kind="Boat_1_down_1_16x16.png", fw=32):
    n = "xuong-" + kind.split("_16x16")[0]
    if n not in c.sp:
        c.add(n, anim(kind, fw), 5)
    n0, f0, X, _ = c._song[side]
    i = int(y // 16); c.put(n, X((n0[i] + S7 - f0[i]) / 2), y, kind=1); nong(c, side, i - 4, i + 2)


# ---------------------------------------------------------------- 0. Thị trấn Hội Phố
def hoi_pho(c):
    bs = {(bx, by): Khoi(c, bx, by, clear=not pk == 2) for bx, by, pk in c.blocks}
    for (bx, by), k in bs.items():
        if (bx, by) not in ((0, 2), (2, 2)):
            k.co()

    # Gara: sau nhà chất xe hư với vỏ xe cũ
    k = bs[0, 0]
    k.giau(1, 17, 1)
    k.p("tp:Car_Wreck_3", 3.4, 4.3, (56, 12)).p("tp:Barrel_12", 14.6, 4.2, 10).p("tp:Tire_1", 5.9, 3.4).p("tp:Tire_2", 6.5, 3.7).p("tp:Tire_1", 1.8, 5.2).p("wo:Tool_Box_2", 12.6, 3.9, 8)
    k.cay("tp:Tree_5", 16.3, 4.4).cay("tp:Tree_3", 16.2, 7.4)
    k.p("tp:Tire_1", 16.5, 8.9).p("tp:Tire_2", 16.5, 9.6)
    k.den(1.4, 5.0)

    # Áo Mới: sân phơi đồ
    k = bs[1, 0]
    k.rao(1, 1, 17, 17, "trang", "TLRD", cong={"D": (3, 11)})
    k.lat(STONE, 2, 6, 4, 17)
    phoi(k, 0, 5.6, 4.6); phoi(k, 2, 11.2, 4.3)
    k.p("vu:Flowers_Bench_Horizontal", 14.6, 6.4, 10).p("tr:Benched_Table_2", 14.7, 11.2, 14).cay("vi:Tree_1", 15.0, 15.6)
    k.cay("tp:Tree_11", 2.6, 4.9).p("vu:Bush_20", 4.6, 9.0, 8).p("vu:Bush_18", 4.5, 15.6, 8).p("vi:Villa_Yard_Flowers_10", 4.4, 12.2, 6)
    k.p("vu:Small_Wood_Cart_Full_1", 14.4, 8.6, 8)
    k.hoa(14.6, 13.2, 3, 1.0, .5).hoa(8.6, 6.0, 4, 2.6, .5)
    k.den(16.4, 5.4)

    # Nhà Vui: vườn rau, nhà kính, chòi đồ nghề
    k = bs[2, 0]
    k.rao(1, 1, 17, 9, "go", "TLRD", cong={"D": (8, 2)})
    k.luong(2, 2, 5, 2, ["cai", "ca-chua"]); k.luong(2, 5, 5, 2, ["rau-muong", "cai"])
    k.luong(8, 2, 4, 2, ["kho-qua"]); k.luong(8, 5, 4, 2, ["ca-chua", "cai"])
    k.p("vu:Small_Greenhouse_Example", 14.6, 8.0, 20)
    k.p("f:props/song21/binh-tuoi", 7.5, 4.6).p("vu:Small_Wood_Cart_Full_3", 5.6, 7.9, 8)
    k.p("vu:Blue_White_Wood_Storage", 3.6, 14.4, 20).p("vu:Big_Wood_Cart_Full_1", 2.4, 16.6, 8).p("vu:Vase_Tools_Bench_Horizontal", 3.4, 11.2, 8)
    k.cay("tp:Tree_11", 14.6, 13.0).p("vu:Bush_20", 13.2, 15.6, 8).p("vu:Bush_18", 15.8, 16.3, 8).p("vu:Red_Little_Bird_House", 16.3, 11.0)
    k.hoa(14.6, 14.6, 3, 1.4, .5)
    k.den(12.8, 11.6)

    # Tiệm Ba Tư: bãi gỗ, ống sắt sau tiệm
    k = bs[3, 0]
    k.dat(2, 2, 16, 8)
    k.rao(1, 1, 17, 9, "go2", "TLR")
    k.p("wo:Stacked_Material_1", 3.6, 5.0, 14).p("wo:Stacked_Material_1", 5.8, 5.2, 14).p("wo:Stacked_Material_3", 8.4, 5.1, 14).p("wo:Stacked_Material_2", 10.4, 5.0, 14).p("wo:Stacked_Material_5", 12.8, 5.0, 12)
    k.p("tp:Container_2", 14.2, 7.6, 22).p("gs:Box_9", 3.2, 7.6, 12).p("wo:Tool_Box_2", 11.4, 7.3, 8).p("tp:Barrel_12", 9.4, 7.5, 10).p("tr:Cut_Wood_3", 6.6, 7.4, 8)
    k.cay("tp:Tree_11", 2.8, 12.4).p("vu:Bush_18", 3.8, 14.8, 8).p("vu:Bush_19", 2.2, 16.2, 8)
    k.cay("tp:Tree_5", 14.8, 12.6).cay("tp:Tree_3", 15.9, 15.6).p("tr:Cut_Wood_3", 14.0, 15.2, 8)
    k.hoa(3.0, 13.4, 2, .8, .4)
    k.den(1.5, 10.6)

    # Cà phê Đèn Lồng: sân đá, dù với bàn ghế
    k = bs[0, 1]
    k.lat(STONE, 1, 4, 7, 9)
    k.p("ho:Umbrella_2", 3.0, 6.2, 6).p("vu:Square_Bench", 3.0, 7.4, 12).p("tr:Chair_9", 1.7, 7.2).p("tr:Chair_9", 4.3, 7.2, flip=True)
    k.p("ho:Umbrella_4", 5.7, 8.2, 6)
    k.p("vu:Bush_Potted_7", 1.5, 4.7).p("vu:Bush_Potted_3", 6.4, 4.6).p("vu:Bush_Potted_1", 1.4, 9.0)
    k.giau(1, 7, 2, hoa=True); k.giau(11, 17, 1)
    k.cay("tp:Tree_11", 14.6, 4.4).cay("vi:Tree_1", 16.0, 8.6).p("vu:Bush_18", 16.0, 11.4, 8).p("vu:Bush_20", 16.0, 14.0, 8).p("vi:Villa_Yard_Flowers_12", 16.0, 16.4, 6)
    k.den(7.1, 4.0)

    # Quán cơm Hội Phố
    k = bs[1, 1]
    k.giau(1, 17, 1)
    k.cay("tp:Tree_11", 2.8, 4.8).cay("tp:Tree_11", 15.0, 4.6).cay("tp:Tree_5", 4.9, 4.0)
    k.p("tr:Pier_Crates_4", 12.8, 4.2, 10).p("tr:Basket_2", 11.4, 3.3)
    k.den(16.4, 4.6)

    # Chợ: sân sau bày hàng
    k = bs[2, 1]
    k.lat(LAT_BE, 1, 1, 9, 6)
    k.p("xe:Fruit_Flowers_Cart_3", 2.6, 4.6, 14).p("xe:Fruit_Flowers_Cart_4", 6.2, 4.4, 14).p("tr:Fish_Crate_7", 4.5, 3.0, 8).p("tr:Fish_Crate_6", 8.0, 2.9, 8).p("tr:Basket_2", 4.3, 4.2).p("gs:Box_1", 8.0, 4.6, 8)
    k.giau(9, 17, 1)
    k.cay("tp:Tree_11", 14.9, 4.6).cay("vi:Tree_1", 16.0, 7.6).p("vu:Bush_18", 10.2, 3.6, 8)
    k.den(9.2, 4.2)
    c.folk("ped-uncle", *k.P(4.4, 5.3), 1, 5, 11)

    # Vựa ve chai Ba Đồng
    k = bs[3, 1]
    k.dat(1, 1, 17, 10)
    k.rao(1, 1, 17, 17, "sat", "TLR")
    k.p("tp:Car_Wreck_7", 3.6, 7.6, (58, 16)).p("tp:Car_Wreck_5", 8.0, 7.4, (56, 14)).p("tp:Container_2", 14.4, 5.0, 22).p("tp:Scrap_Metal_Pile_1", 13.2, 8.2, (66, 12))
    k.p("tp:Trash_Pile_2", 9.6, 4.0, (50, 10)).p("tp:Stacked_Barrels_1", 6.0, 3.9, 10).p("tp:Tire_1", 10.7, 5.4).p("tp:Tire_2", 11.3, 5.9).p("tp:Junk_7", 2.6, 3.8, 6).p("tp:Barrel_9", 10.6, 8.6, 6).p("tp:Junk_1", 5.8, 8.6).p("tp:Tire_1", 5.6, 5.0)
    k.cay("tp:Tree_5", 16.1, 13.0)
    k.den(16.4, 9.4)

    # Công viên: giữ chỗ cho đồ góp xóm, chỉ thay cỏ với lối gạch, thêm hoa sát rào
    k = bs[0, 2]
    k.co(); k.lat(BRICK, 8, 1, 10, 17); k.lat(BRICK, 1, 8, 17, 10)
    k.giau(1, 8, 1, hoa=True, chan=False); k.giau(10, 17, 1, hoa=True, chan=False)
    k.cay("tp:Tree_11", 2.0, 4.4).cay("vi:Tree_1", 15.4, 4.8).cay("tp:Tree_11", 2.2, 13.9).p("vu:Bush_20", 11.4, 12.4, 8).p("vu:Bush_18", 15.9, 11.8, 8).p("vu:Bush_19", 11.3, 3.6, 8)
    k.hoa(4.4, 15.0, 3, 1.2, .5).hoa(13.4, 3.4, 3, 1.2, .5).hoa(13.6, 11.8, 3, 1.4, .5).hoa(5.2, 13.2, 2, 1.0, .4)

    # Tháp đồng hồ: quảng trường lát gạch, bồn cây, bồ câu
    k = bs[1, 2]
    k.lat(LAT_BE, 1, 1, 17, 17)
    for x0, y0, x1, y1 in ((2, 2, 4, 5), (2, 7, 4, 10), (2, 12, 4, 15), (14, 2, 16, 5), (14, 7, 16, 10), (14, 12, 16, 15)):
        k.fill(c.lawn, x0, y0, x1, y1); k.fill(c.notuft, x0, y0, x1, y1)
        k.cay("tp:Tree_11", (x0 + x1) / 2, y0 + 2.1)
        k.p("vi:Villa_Yard_Flowers_12", (x0 + x1) / 2, y1 - .25, 5)
    k.p("tp:Bench_2", 3.0, 6.3, 8).p("tp:Bench_2", 15.0, 6.3, 8).p("tp:Bench_2", 3.0, 11.3, 8).p("tp:Bench_2", 15.0, 11.3, 8)
    k.den(1.4, 16.6).den(16.6, 16.6).den(4.7, 5.2).den(13.3, 5.2)
    bo_cau(c, *k.P(1.6, 15.6), 48, 14); bo_cau(c, *k.P(1.8, 15.8), 44, 12); bo_cau(c, *k.P(13.4, 15.6), 48, 12); bo_cau(c, *k.P(6.0, 1.6), 90, 10)
    c.folk("ped-uncle", *k.P(4.6, 11.8), 3, 5, 10); c.folk("ped-girl", *k.P(13.4, 7.0), 2, 15, 18)

    # Cây xăng
    k = bs[2, 2]
    k.c.paving(NHUA, 2, 2, 1, 1, 17, 9)
    k.p("xe:Gas_Station_Price_Signboard_1", 3.0, 8.6, (12, 6)).p("tp:Barrel_12", 12.6, 2.6, 8).p("tp:Tire_1", 13.8, 2.6).p("tp:Tire_2", 14.4, 2.8)
    k.p("tp:Flower_Bush_4", 15.2, 8.7, 6).p("tp:Shrub_11", 15.2, 4.2, 10)
    k.den(16.4, 6.4).den(1.5, 4.1)

    # Nhà thờ nhỏ: vườn hoa, cổng giậu, tượng
    k = bs[3, 2]
    k.lat(STONE, 3, 2, 5, 9)
    k.giau(1, 3, 1, hoa=True); k.giau(5, 17, 1)
    k.giaud(1, 2, 8)
    k.p("vu:Grass_Arch_1", 4.0, 3.2)
    k.p("vu:Statue_Putto_1", 6.1, 4.4, 8).p("vu:Bush_20", 2.6, 4.6, 8).p("vu:Bush_18", 2.6, 6.8, 8).p("tp:Bench_4", 5.6, 7.4, 10)
    k.cay("tp:Tree_11", 15.2, 4.6).cay("vi:Tree_1", 16.0, 8.4).p("vu:Bush_18", 16.0, 11.2, 8).p("vi:Villa_Yard_Flowers_10", 16.0, 13.2, 6).p("vu:Bush_21", 16.0, 15.8, 8)
    k.hoa(2.4, 5.6, 2, .5, .4).hoa(7.4, 3.4, 3, .8, .5)
    k.den(5.0, 4.0)

    Q.den_duong(c, doc=(8.6,), cong_vien=(3.4, 16.2))
    # sông hai bên
    for side, seed in ((-1, 3), (1, 8)):
        Q.bo_song(c, side, seed)
        Q.bay_song(c, side, seed, ["tr:Tree_145", "tr:Tree_121", "tr:Tree_97", "tp:Tree_11", "tr:Tree_133", "vi:Tree_1"])
    ghe_xuong(c, -1, 300); ghe_xuong(c, 1, 520, "Boat_1_up_1_16x16.png"); ghe_xuong(c, -1, 860, "Boat_1_up_1_16x16.png")


# ---------------------------------------------------------------- vỏ nhà sơn lại (LimeZu, chỉ đổi màu tường với mái)
def son_nha(goc, ten, tuong, mai, cat=False):
    """tường sáng màu -> tuong, mái -> mai; cửa, kính, viền, bậc gỗ giữ nguyên. Lưu thành vỏ nhà mới cùng cỡ"""
    im = Image.open(Q.BLD / (goc + ".png")).convert("RGBA"); a = np.asarray(im).astype(float).copy()
    rgb = a[..., :3]; lum = rgb @ np.array([.3, .55, .15]); mx, mn = rgb.max(-1), rgb.min(-1); al = a[..., 3] > 200
    wall = al & (lum > 176) & (mx - mn < 34)
    rows = np.where(wall.sum(1) > a.shape[1] * .18)[0]; top = rows.min() if len(rows) else a.shape[0]
    roof = al & ~wall & (lum > 62) & (lum < 160) & (rgb[..., 2] >= rgb[..., 0]) & (np.arange(a.shape[0])[:, None] < top)
    if tuong is not None:
        k = (lum[wall] / 226.0)[:, None]; t = np.array(tuong, float)
        a[wall, :3] = np.clip(t * k ** 1.15 + (1 - k) * np.array([10, 0, 26]), 0, 255)
    if mai is not None:
        k = (lum[roof] / 112.0)[:, None]; t = np.array(mai, float)
        a[roof, :3] = np.clip(t * k + (1 - k) * np.array([6, 0, 20]), 0, 255)
    if cat:                                # cỏ dính dưới gầm nhà -> bóng đổ trên cát
        co = al & (rgb[..., 1] > rgb[..., 0] + 24) & (rgb[..., 1] > rgb[..., 2] + 14) & (np.arange(a.shape[0])[:, None] > top)
        a[co, :3] = np.clip(np.array([206, 164, 112]) * (lum[co] / 105.0)[:, None] ** .5, 0, 255)
    q = Image.fromarray(a.astype(np.uint8))
    for d in (Q.BLD, Q.ROOT / "unity/ShipperSaiGon/Assets/Resources/Art/buildings"):
        q.save(d / (ten + ".png"))
    return ten


SON = {"bacha": ((196, 232, 208), (66, 132, 124)), "bo": ((250, 230, 176), (190, 98, 76)), "troi": ((186, 218, 240), (78, 100, 156)),
       "sanho": ((250, 200, 184), (150, 82, 92)), "bien": (None, (62, 134, 164)), "tim": ((218, 204, 236), (112, 92, 150))}


def son_ca_khu(c, ngoai=("mobile",), cat=False):
    """mỗi căn nhà di động một màu, hai căn cạnh nhau không trùng"""
    r = random.Random(c.k * 7 + 1); truoc = {}
    for i, l in enumerate(c.lots):
        if not any(t in l[0] for t in ngoai):
            continue
        cam = {truoc.get((l[7], l[8], q)) for q in (0, 1)} | {truoc.get((l[7] - 1, l[8], q)) for q in (0, 1)}
        mau = r.choice([m for m in SON if m not in cam] or list(SON)); truoc[(l[7], l[8], 1 if (l[7], l[8], 0) in truoc else 0)] = mau
        ten = f"{l[0]}-{mau}"
        son_nha(l[0], ten, *SON[mau], cat=cat)
        c.vo.append([i, ten]); c.shells[i] = ten


# ---------------------------------------------------------------- 3. Biển Hạnh Phúc
B = "bi:"
VAN = [tile(13 + i, 22 + j, sheet="21_Beach_16x16") for j in range(2) for i in range(8)]          # ván gỗ lát lối đi 8x2


def du_ghe(k, x, y, r):
    m = r.randrange(5, 9); g = r.choice([(10, 11), (12, 13), (14, 15)])
    k.p(f"ho:Sunbed_{g[1]}", x + .9, y + 1.8, (24, 8)); k.p(f"ho:Sunbed_{g[0]}", x + 3.1, y + 1.8, (24, 8)); k.p(f"ho:Umbrella_{m}", x + 2, y + 1.95, 5)


def khan(k, x, y, r):
    m = r.choice(["Blue", "Green", "Purple", "Grey", "Multicolor"])
    k.g(f"{B}{m}_Beach_Towel_{r.randrange(1, 3)}", x + 1, y + 1.9)
    if r.random() < .5:
        k.p(f"ho:Toy_{r.randrange(1, 4)}", x + 1.8, y + 1.9)


def lau_dai(k, x, y, r):
    k.p(f"{B}Sand_Castle_{r.choice(['Blue', 'Red'])}_Flag_Vers_1", x + 1, y + 1.8, 8); k.p(B + "Example_Bucket_With_Shovel", x + 2.4, y + 1.7)
    k.g(f"{B}{r.choice(['Blue', 'Purple', 'Green'])}_Big_Starfish", x + 2.5, y + .8)


def dua(k, x, y, r):
    k.p("ho:Palm_3" if r.random() < .5 else "ho:Palm_1", x + .7, y + .9, (10, 6)); k.hoa(x + .8, y + 1.0, 1, .4, .1)


def nguoi(k, lx, ly, d, r, p=.5, ai=("ped-man", "ped-girl", "ped-uncle", "ped-nonla", "ped-be")):
    """bà con đứng chơi trong sân, ban ngày trời tạnh"""
    if r.random() < p:
        k.c.folk(r.choice(ai), *k.P(lx, ly), d, r.choice([6, 7, 8, 14]), r.choice([12, 17, 18]) if r.random() < .5 else 18)


def ban_go(k, x, y, r):
    k.p(r.choice(["tr:Benched_Table_1", "tr:Benched_Table_2"]), x + 1, y + 1.8, 12)
    nguoi(k, x + .9, y + .75, 0, r, .4)


def thung_ca(k, x, y, r):
    k.p(f"tr:Fish_Crate_{r.randrange(5, 9)}", x + 1, y + 1.7, 10)
    nguoi(k, x + 1, y + .7, 0, r, .3, ("ped-nonla", "ped-uncle"))


def thung(k, x, y, r):
    k.p(r.choice(["tr:Pier_Barrel_1", "tr:Pier_Barrel_2"]), x + .5, y + .9, 6)


def ba_thung(k, x, y, r):
    k.p(r.choice(["tr:Pier_Barrel_3", "tr:Pier_Barrel_4", "tr:Pier_Crates_4", "tr:Pier_Crates_5"]), x + 1, y + 1.7, 10)


def bui(k, x, y, r):
    k.p(r.choice(["vu:Bush_18", "vu:Bush_19", "vu:Bush_20", "vu:Bush_21"]), x + 1, y + .95, 8)


def bon_hoa(k, x, y, r):
    k.p(f"vi:Villa_Yard_Flowers_{r.randrange(10, 14)}", x + 1, y + .95, 6)


def quay_tre(k, x, y, r):
    k.p(B + "Bamboo_Bar_Counter_2_Sand", x + 1.5, y + 1.5, 14); k.p(B + "Bamboo_Bar_Chiar_1_Sand", x + .8, y + 1.95); k.p(B + "Bamboo_Bar_Chiar_2_Sand", x + 2.2, y + 1.95)
    nguoi(k, x + 1.5, y + .55, 0, r, .7, ("ped-uncle", "ped-man", "ped-girl"))


def nuong(k, x, y, r):
    k.p(f"tr:Barbecue_{r.randrange(1, 4)}", x + .5, y + .9, 6); k.p(f"tr:Chair_{r.choice([1, 2, 3])}", x + 1.5, y + .95)


def ghe_vai(k, x, y, r):
    k.p(f"ho:Sunbed_{r.randrange(3, 7)}", x + .7, y + .95, 6)


def day_phoi(k, x, y, r):
    phoi(k, r.randrange(3), x + 2, y + .9)


def phao(k, x, y, r):
    k.g(f"ho:Toy_{r.choice([4, 12, 13])}", x + 1, y + 1.4)


def chau(k, x, y, r):
    k.p(r.choice(["vu:Bush_Potted_1", "vu:Bush_Potted_3", "vu:Bush_Potted_7", "vi:Potted_Plant_1"]), x + .5, y + .9, 5)


def picnic(k, x, y, r):
    k.g(f"vi:Picnic_{r.choice([7, 8])}", x + 1.5, y + 1.95)


BO_BIEN = [(4, 2, 2, 5, 1, du_ghe), (4, 1, 1, 3, 1, day_phoi), (3, 2, 1, 3, 1, quay_tre), (3, 2, 0, 3, 1, lau_dai), (3, 2, 0, 2, 1, picnic), (2, 2, 0, 3, 1, khan), (2, 2, 0, 3, 1, ban_go),
           (2, 2, 0, 3, 1, thung_ca), (2, 2, 0, 2, 1, ba_thung), (2, 1, 0, 3, 2, bon_hoa), (2, 1, 0, 3, 2, bui), (2, 1, 0, 2, 1, nuong), (1, 1, 3, 5, 2, dua), (1, 1, 0, 2, 2, thung), (1, 1, 1, 2, 2, chau), (1, 1, 0, 2, 1, ghe_vai)]


def bien_hanh_phuc(c):
    son_ca_khu(c, cat=True)
    for i, t in enumerate(c.trees):
        if "umbrella" in t[0]:
            c.an.add(i)
    bs = {(bx, by): Khoi(c, bx, by, clear=False) for bx, by, pk in c.blocks}
    for bx, by, pk in c.blocks:
        k = bs[bx, by]
        if pk == 0:
            k.fill(c.cat, 1, 1, 17, 17)
            for x, y in c.cells(bx, by, 1, 8, 17, 10):
                c.pave2[(x, y)] = VAN[(y - (by * 22 + 12)) * 8 + (x % 8)]
        elif pk == 1:
            k.fill(c.cat, 1, 10, 17, 17); c.paving(NHUA, bx, by, 1, 1, 17, 10)
    # mảng cỏ nhỏ dưới gốc dừa cho đỡ đơn điệu
    r = random.Random(33)
    for bx, by, pk in c.blocks:
        if pk == 0:
            k = bs[bx, by]; g = Q.o_trong(k, .2)
            for _ in range(3):
                w, h = r.choice([(4, 2), (3, 2), (5, 3), (3, 3)]); x, y = r.randrange(1, 17 - w), r.choice([1, 2, 5, 10, 11, 14])
                if y + h <= 17 and not (y < 10 and y + h > 8) and g[y:y + h, x:x + w].mean() > .4:
                    k.fill(c.turf, x, y, x + w, y + h)
            Q.xep(k, BO_BIEN, 3, toida=9)
    # cây xăng: bảng giá, bồn cây, thùng
    k = bs[1, 1]
    k.p("xe:Gas_Station_Price_Signboard_1", 3.0, 8.4, (12, 6)).p("tp:Flower_Bush_4", 15.2, 8.7, 6).p("tp:Shrub_11", 15.2, 3.2, 10).p("tr:Pier_Barrel_3", 13.0, 2.6, 8)
    # công viên biển
    k = bs[2, 3]
    k.co(); k.lat(STONE, 8, 1, 10, 17); k.lat(STONE, 1, 8, 17, 10)
    k.cay("ho:Palm_3", 2.4, 15.0).cay("ho:Palm_1", 6.6, 2.9).cay("ho:Palm_3", 15.2, 15.6).p("vu:Bush_20", 11.6, 2.4, 8).p("vu:Bush_18", 2.2, 2.6, 8).p("vu:Bush_19", 15.6, 7.6, 8)
    k.hoa(4.6, 2.6, 3, 1.2, .5).hoa(13.6, 3.0, 3, 1.4, .5).hoa(4.4, 12.6, 3, 1.4, .5)
    Q.den_duong(c, "tp:Street_Lamp_5", doc=(5.2, 12.8))

    # bên trái: sông, bờ cỏ có dừa
    Q.bo_song(c, -1, 21)
    Q.bay_song(c, -1, 21, ["ho:Palm_3", "ho:Palm_1", "tr:Tree_145", "ho:Palm_3", "tr:Tree_121"])
    ghe_xuong(c, -1, 330); ghe_xuong(c, -1, 1040, "Boat_1_up_1_16x16.png")
    # bên phải: bãi cát, biển mở
    bai_bien(c)


def bai_bien(c):
    r = random.Random(12); near = []
    for y in range(c.NY):
        near.append(3 + (math.sin(y * .21 + 1) + .7 * math.sin(y * .53) > .7))
    for y in range(1, c.NY - 3):
        if near[y] != near[y - 1] and not (near[y] == near[y + 1] == near[y + 2]):
            near[y] = near[y - 1]
    for y in range(24, 35):
        near[y] = 3                                       # chỗ câu cá: phao rơi xuống nước
    for y in range(41, 51):
        near[y] = 3
    for y in range(c.NY):
        for cc in range(S7):
            x = c.strip_x(1, cc); c.bien[y][x] = cc >= near[y]
            if cc < near[y] + 1:
                c.nen_cat.add((x, y))
    X = lambda cc: c.W * 16 + cc * 16
    ok = lambda y: not (42 <= y / 16 <= 50) and not (26 <= y / 16 <= 33)
    y = 50
    while y < c.PH - 20:
        if ok(y) and ok(y - 40):
            t = r.random()
            if t < .3:
                c.put(f"ho:Umbrella_{r.randrange(5, 9)}", X(2.5), y); c.put(f"ho:Sunbed_{r.choice([10, 12, 14])}", X(2.4), y + 10)
            elif t < .5:
                m = r.choice(["Blue", "Green", "Purple", "Grey", "Multicolor"]); c.ground(f"{B}{m}_Beach_Towel_{r.randrange(1, 3)}", X(2.3), y); c.put(f"ho:Toy_{r.randrange(1, 4)}", X(2.7), y + 14)
            elif t < .64:
                c.put(f"{B}Sand_Castle_{r.choice(['Blue', 'Red'])}_Flag_Vers_1", X(2.2), y); c.put(B + "Example_Bucket_With_Shovel", X(1.6), y + 10)
            elif t < .78:
                c.put("ho:Palm_1", X(2.2), y)
            elif t < .88:
                c.put("ho:Lifeguard_Chair_4" if r.random() < .5 else "ho:Lifeguard_Chair_3", X(2.3), y)
            else:
                c.put(f"tr:Fish_Crate_{r.randrange(5, 9)}", X(2.2), y)
        y += r.randrange(58, 96)
    # dưới nước: phao, đồ chơi nổi, đá có bọt sóng, thuyền
    def noi(n, f, fw, y, cc, fps=6):
        if n not in c.sp:
            c.add(n, anim(f, fw), fps)
        c.put(n, X(cc), y, kind=1)
    for i in range(1, 4):
        noi(f"da{i}", f"Beach_Floating_Rock_{[7, 10, 8][i - 1]}_16x16.png", 32, [180, 860, 1290][i - 1], 5.6)
    noi("phao1", "Buoy_1_16x16.png", 16, 420, 6.2); noi("phao2", "Buoy_2_16x16.png", 16, 900, 6.3); noi("phao1", "Buoy_1_16x16.png", 16, 1390, 6.2)
    noi("vit", "Floating_Flamingo_1_16x16.png", 32, 300, 5.6); noi("banh", "Floating_Donut_1_16x16.png", 32, 1010, 5.2); noi("rong", "Floating_Dragon_1_16x16.png", 48, 1180, 5.7)
    for i, (y, cc) in enumerate([(120, .9), (380, .8), (640, 1.0), (950, .8), (1240, 1.0)]):
        n = "haiau" + "abc"[i % 3]
        if n not in c.sp:
            c.add(n, anim(["Beach_Seagull_Idle_Down_16x16.png", "Beach_Seagull_Idle_Left_16x16.png", "Beach_Seagull_Idle_Right_16x16.png"][i % 3], (16, 32, 32)[i % 3]), 5)
        c.put(n, X(cc), y)


# ---------------------------------------------------------------- đồ trong hẻm, sân phố (dùng chung mấy map)
_XE = {}


def _ke(q, cheo=False):
    o = np.zeros_like(q); o[1:] |= q[:-1]; o[:-1] |= q[1:]; o[:, 1:] |= q[:, :-1]; o[:, :-1] |= q[:, 1:]
    if cheo:
        o[1:, 1:] |= q[:-1, :-1]; o[:-1, :-1] |= q[1:, 1:]; o[1:, :-1] |= q[:-1, 1:]; o[:-1, 1:] |= q[1:, :-1]
    return o


def xe_may(c, mau, h):
    """xe máy dựng: ảnh xe của mình có sẵn, bỏ thùng hàng với viền thùng. h: 0 đầu quay phải, 1 chéo phải, 2 quay ra trước, 3 chéo trái, 4 quay trái"""
    n = f"xemay{mau}-{h}"
    if n not in _XE:
        a = np.asarray(Image.open(Q.ROOT / f"art/final/anim/shipper-bike{mau}-moto-empty.png").convert("RGBA").crop((h * 56, 0, h * 56 + 56, 48))).copy(); v = a.astype(int); co = v[..., 3] > 0
        thung = co & (v[..., 1] > v[..., 0] + 50) & (v[..., 2] > v[..., 0] + 40) & (v[..., 2] < v[..., 1] + 12); toi = co & (v[..., :3].max(-1) < 90)
        a[thung | (toi & _ke(thung, True) & ~_ke(co & ~thung & ~toi, True))] = 0
        q = Image.fromarray(a); _XE[n] = q.crop(q.getbbox())
    if n not in c.sp:
        c.add(n, _XE[n])
    return n


XE_MAU = ["", "-wave", "-dien", "-exciter", "", "-wave", "-dien"]


def dung_xe(k, x, y, r):
    k.p(xe_may(k.c, r.choice(XE_MAU), r.choice([0, 1, 3, 4])), x + 1, y + .92, 6)


def dung_xe_doc(k, x, y, r):
    k.p(xe_may(k.c, r.choice(XE_MAU), 2), x + .5, y + .95, 6)


CHAU1 = ["vu:Medium_Red_Flower_Vase", "vu:Medium_Yellow_Flower_Vase", "vu:Medium_White_Flower_Vase", "vu:Medium_Pink_Flower_Vase", "vu:Medium_Sprout_Vase_2", "vu:Medium_Sprout_Vase_5", "vu:Red_Vase_1_Three_Flowers",
         "vu:Blue_Vase_1_Three_Flowers", "vu:Big_Sprout_Vase_3", "vu:Bush_Potted_1", "vu:Bush_Potted_3", "vu:Bush_Potted_2"]


def chau_cay(k, x, y, r):
    k.p(r.choice(CHAU1), x + .5, y + .9, 5)


def hang_chau(k, x, y, r):
    for i in range(3):
        k.p(r.choice(CHAU1), x + .45 + i * .62, y + .92)
    x0, y0 = k.P(x, y + .5); k.c.solid(x0 + 2, y0, 28, 6)


def cot_chau(k, x, y, r):
    for i in range(3):
        k.p(r.choice(CHAU1), x + .5, y + .8 + i * .68)
    x0, y0 = k.P(x + .2, y + .5); k.c.solid(x0, y0, 10, 26)


def thung_rac(k, x, y, r):
    k.p(f"tp:Trashbin_{r.choice([11, 12, 13, 14, 15])}", x + .55, y + .92, 5)


def thung_nuoc(k, x, y, r):
    k.p(r.choice(["tp:Barrel_1", "tp:Barrel_2", "tp:Barrel_5"]), x + .5, y + .92, 6)


def thung_giay(k, x, y, r):
    k.p(r.choice(["gs:Box_9", "gs:Box_10", "gs:Box_11"]), x + 1, y + 1.85, 10)


def hop_hoa(k, x, y, r):
    k.p(f"tp:Flower_Bush_{r.randrange(1, 4)}", x + 1, y + .95, 6)


def cay_bon(k, x, y, r):
    k.p(r.choice(["tp:Tree_10", "tp:Tree_9", "tp:Tree_7"]), x + 1, y + .98, (24, 9))


def cay_bon_to(k, x, y, r):
    k.p(r.choice(["tp:Tree_13", "tp:Tree_14"]), x + 1.5, y + .98, (28, 10))


def ghe_go(k, x, y, r):
    k.p("tp:Bench_1", x + 1, y + .95, 7)
    nguoi(k, x + 1, y + 1.02, 0, r, .3, ("ped-uncle", "ped-girl", "ped-be"))


def ban_co_tuong(k, x, y, r):
    """hai ông đánh cờ dưới gốc cây: bàn có bàn cờ, mỗi ông một ghế đẩu"""
    h0, h1 = r.choice([(6, 10), (15, 18)]); X, Y = k.P(x + 1.5, y + 1.7); k.p("f:props/co-tuong", x + 1.5, y + 1.7, 12)
    for s, ai in ((-1, "ped-uncle"), (1, "ped-chunam")):
        k.c.put("f:props/ghe-dau", X + s * 19, Y - 2); k.c.folk(ai, X + s * 19, Y - 2, 6 if s < 0 else 7, h0, h1, so=1)


def xe_do_an(k, x, y, r):
    m = r.choice([2, 4, 6]); k.p(f"xe:Street_Food_Cart_{m}", x + 1.5, y + 1.6, (40, 12)); k.p(f"xe:Street_Food_Table_{r.choice([2, 3, 4, 7, 8])}", x + 3.5, y + 1.3, 6); k.p("xe:Street_Food_Chair_1", x + 3.5, y + 1.95)
    nguoi(k, x + 1.5, y + .95, 0, r, .9, ("ped-nonla", "ped-uncle"))


def xe_trai_cay(k, x, y, r):
    k.p(f"xe:Fruit_Flowers_Cart_{r.choice([2, 3, 4])}", x + 1.5, y + 1.7, (40, 12)); nguoi(k, x + 1.5, y + .7, 0, r, .6, ("ped-nonla",))


def gach_xay(k, x, y, r):
    k.p(r.choice(["wo:Stacked_Material_5", "wo:Stacked_Material_1", "wo:Stacked_Material_3"]), x + 1, y + 1.85, 14)


def ke_hoa(k, x, y, r):
    k.p("vu:Flowers_Shelf_1", x + 1, y + 1.75, 10)


def ban_nho(k, x, y, r):
    """bàn nhựa trước hiên với hai cái ghế đẩu"""
    k.p(f"xe:Street_Food_Table_{r.choice([3, 5, 7])}", x + 1, y + 1.2, 6).p("xe:Street_Food_Chair_1", x + .35, y + 1.75).p("xe:Street_Food_Chair_1", x + 1.6, y + 1.85)
    nguoi(k, x + .1, y + 1.2, 3, r, .5, ("ped-uncle", "ped-man"))


def xe_hang(k, x, y, r):
    k.p(r.choice(["vu:Big_Wood_Cart_Full_1", "vu:Big_Wood_Cart_Full_2", "vu:Big_Wood_Cart_Full_3"]), x + 1, y + 1.75, 8)


def vuon_nho(k, x, y, r):
    k.fill(k.c.lawn, x, y, x + 4, y + 3); k.fill(k.c.notuft, x, y, x + 4, y + 3)
    k.p(r.choice(["tp:Tree_11", "vi:Tree_1"]), x + 1.2, y + 2.4, (10, 6)); k.p(r.choice(["vu:Bush_18", "vu:Bush_20"]), x + 2.9, y + 2.75, 8); k.hoa(x + 2.7, y + 1.5, 2, .6, .3)


def bai_xe(k, x, y, r):
    """bãi đậu xe hơi ba chỗ"""
    n = "bai-xe"
    if n not in Q._pic:
        Q._pic[n] = tile(0, 8, 9, 5, sheet=CT)
    X, Y = k.P(x + 4.5, y + 5); k.c.flat.append((Q._pic[n], X - 72 + S7 * 16, Y - 80))
    for i in range(3):
        if r.random() < .62:
            k.p(f"xe:Car_Down_{r.choice([1, 3, 5, 6, 8, 12, 13, 19, 21, 23, 24, 25])}", x + 1.5 + 3 * i, y + 4.55, (30, 46))


def san_choi(k, x, y, r):
    k.fill(k.c.lawn, x, y, x + 6, y + 4)
    k.p("vi:Villa_Yard_Toy_Sand_Box_3", x + 2.2, y + 1.95, (60, 26)); k.p(f"vi:Villa_Yard_Toy_Rocking_{r.choice([2, 4, 6])}", x + 4.2, y + 3.7, 12); k.p(f"vi:Villa_Yard_Toy_Rocking_{r.choice([7, 8])}", x + 1.3, y + 3.5, 6)
    k.p("vu:Bush_18", x + 5.1, y + 1.4, 8); nguoi(k, x + 5.2, y + 2.4, 0, r, .8, ("ped-be", "ped-nhoc")); nguoi(k, x + 2.6, y + 3.3, 0, r, .6, ("ped-be", "ped-nhoc"))


BO_HEM = [(4, 3, 2, 5, 1, vuon_nho), (4, 2, 2, 5, 1, xe_do_an), (4, 1, 1, 4, 1, day_phoi), (3, 2, 2, 3, 1, xe_trai_cay), (3, 2, 0, 4, 1, ban_co_tuong), (3, 1, 3, 4, 1, cay_bon_to),
          (2, 2, 0, 2, 1, thung_giay), (2, 2, 1, 1, 1, gach_xay), (2, 2, 0, 2, 1, ke_hoa), (2, 2, 0, 3, 1, ban_nho), (2, 2, 0, 2, 1, xe_hang), (2, 2, 0, 2, 1, ba_thung), (2, 1, 2, 4, 2, cay_bon), (2, 1, 0, 4, 2, dung_xe), (2, 1, 0, 3, 2, hang_chau), (2, 1, 0, 3, 1, hop_hoa), (2, 1, 0, 2, 1, ghe_go), (1, 2, 0, 3, 2, cot_chau),
          (1, 1, 0, 3, 2, chau_cay), (1, 1, 0, 2, 2, dung_xe_doc), (1, 1, 0, 2, 1, thung_rac), (1, 1, 0, 2, 1, thung_nuoc)]


# ---------------------------------------------------------------- 2. Xóm Hẻm Rối
VOI = {"vang": (240, 208, 138), "ngoc": (158, 210, 188), "hong": (238, 180, 166), "troi": (160, 196, 226), "kem": (234, 220, 192), "cam": (236, 176, 128)}


def quet_voi(goc, ten, mau):
    """nhà ống tầng trên xám đen -> quét vôi sáng màu; gờ, cửa, tầng trệt giữ nguyên"""
    im = Image.open(Q.BLD / (goc + ".png")).convert("RGBA"); a = np.asarray(im).astype(float).copy(); rgb = a[..., :3]; al = a[..., 3] > 200
    lum = rgb.mean(-1); xam = al & (rgb.max(-1) - rgb.min(-1) < 24) & (lum > 60) & (lum < 142) & (rgb[..., 0] >= rgb[..., 2] - 20) & (np.arange(a.shape[0])[:, None] < a.shape[0] * .64) & (np.arange(a.shape[0])[:, None] > 14)
    k = np.clip(lum[xam] / 116.0, .5, 1.25)[:, None]
    a[xam, :3] = np.clip(np.array(mau, float) * k ** .8 + (1 - k) * np.array([0, -4, 26]), 0, 255)
    q = Image.fromarray(a.astype(np.uint8))
    for d in (Q.BLD, Q.ROOT / "unity/ShipperSaiGon/Assets/Resources/Art/buildings"):
        q.save(d / (ten + ".png"))
    return ten


def nguoi_dung(k, ai, lx, ly, d, h0, h1, mua=0):
    k.c.folk(ai, *k.P(lx, ly), d, h0, h1, mua)
    return k


def hang_xe(k, lx, ly, n, r, h=3, buoc=1.12):
    """một hàng xe máy dựng chéo sát nhau"""
    for i in range(n):
        k.p(xe_may(k.c, r.choice(XE_MAU), h), lx + i * buoc, ly)
    x, y = k.P(lx - .6, ly - .6); k.c.solid(x, y, int(((n - 1) * buoc + 1.2) * 16), 9)


def hem_roi(c):
    r = random.Random(22); dem = {}
    quan = ["m2-shop-1", "m2-shop-9", "m2-shop-4", "m2-shop-7", "m2-shop-5", "m2-shop-10", "m2-shop-2", "m2-shop-3", "m2-shop-8", "m2-shop-6", "m2-shop-19"]
    truoc = {}
    for i, l in enumerate(c.lots):
        sh = l[0]
        if sh.startswith("m2-shop-"):                       # bảy tiệm nhạc với sáu tiệm đóng cửa y nhau: chia lại cho đủ mặt hàng
            sh = min(quan, key=lambda q: (dem.get(q, 0), quan.index(q))); dem[sh] = dem.get(sh, 0) + 1
            if sh != l[0]:
                c.vo.append([i, sh]); c.shells[i] = sh
        elif sh.startswith("m2-home-") and sh.split("-")[-1] in ("1", "3", "5", "7", "9", "11"):
            cam = {truoc.get((l[7] + a, l[8] + b, q)) for a, b in ((0, 0), (-1, 0), (0, -1)) for q in range(4)}
            m = r.choice([v for v in VOI if v not in cam] or list(VOI)); q = 0
            while (l[7], l[8], q) in truoc:
                q += 1
            truoc[(l[7], l[8], q)] = m; ten = f"{sh}-{m}"; quet_voi(sh, ten, VOI[m]); c.vo.append([i, ten]); c.shells[i] = ten
    bs = {(bx, by): Khoi(c, bx, by, clear=False) for bx, by, pk in c.blocks}
    rieng = {}                                              # khối có sân bày tay: chỗ nào bày rồi thì cụm ngẫu nhiên chừa ra

    # sau bưu điện: chợ chồm hổm buổi sáng, quán cóc dưới gốc cây to
    k = bs[4, 1]; rieng[4, 1] = [(1, 1, 17, 8)]
    k.p("xe:Fruit_Flowers_Cart_2", 2.3, 3.5, (40, 12)).p("xe:Fruit_Flowers_Cart_4", 8.7, 3.6, (40, 12))
    k.g("gs:Cloth_3", 5.4, 3.4).p("tr:Fish_Crate_3", 4.8, 3.0, 8).p("tr:Fish_Crate_1", 6.2, 2.9, 8)
    k.p("vi:Tree_3", 13.6, 4.4, (14, 8))
    k.p("xe:Street_Food_Cart_4", 11.6, 7.0, (40, 12))
    for x, y, t in ((14.3, 5.9, 3), (16.0, 6.6, 7), (14.6, 7.6, 2)):
        k.p(f"xe:Street_Food_Table_{t}", x, y, 6).p("xe:Street_Food_Chair_1", x - .95, y + .2)
        if x < 15.5:
            k.p("xe:Street_Food_Chair_1", x + .95, y + .2)
    nguoi_dung(k, "ped-nonla", 2.3, 2.3, 0, 5, 11); nguoi_dung(k, "ped-nonla", 5.4, 2.1, 0, 5, 11); nguoi_dung(k, "ped-uncle", 5.6, 4.3, 1, 6, 10); nguoi_dung(k, "ped-girl", 8.4, 4.4, 1, 6, 10)
    nguoi_dung(k, "ped-uncle", 11.6, 6.3, 0, 5, 21); nguoi_dung(k, "ped-man", 13.5, 5.8, 3, 6, 9); nguoi_dung(k, "ped-uncle", 15.2, 6.5, 3, 16, 20); nguoi_dung(k, "ped-man", 13.7, 7.4, 3, 17, 21)
    k.den(10.4, 4.0); bo_cau(c, *k.P(10.6, 1.4), 60, 10)

    # sau công an phường: bãi giữ xe máy, hai ô xe hơi
    k = bs[2, 2]; rieng[2, 2] = [(1, 1, 17, 8)]
    c.paving(NHUA, 2, 2, 9, 1, 17, 8)
    Q._pic["bai-xe-2"] = tile(0, 8, 6, 5, sheet=CT); X, Y = k.P(1, 1); c.flat.append((Q._pic["bai-xe-2"].crop((0, 0, 96, 48)), X + S7 * 16, Y))
    hang_xe(k, 9.8, 3.0, 6, r); hang_xe(k, 10.2, 7.0, 6, r, 1)
    k.p("tp:Pedestrian_Barrier_Post_1", 9.2, 4.6, 4).p("tp:Pedestrian_Barrier_Post_1", 16.6, 4.6, 4)
    k.p("xe:Car_Down_12", 2.5, 3.55, (30, 40)).p("xe:Car_Down_3", 5.5, 3.55, (30, 40))
    k.cay("tp:Tree_9", 7.9, 3.6)
    nguoi_dung(k, "ped-uncle", 14.6, 4.7, 2, 6, 21)
    k.den(16.5, 4.0)

    # sau Chung cư Cũ: sân chơi bãi cỏ, dây phơi của bà con
    k = bs[1, 4]; rieng[1, 4] = [(1, 1, 17, 8)]
    k.co(4, 1, 17, 6); k.co(10, 6, 17, 8)
    k.p("sc:School_Yard_Toy_13", 7.4, 5.2, (74, 14)).p("sc:School_Yard_Toy_3", 11.4, 3.6, (26, 6)).p("vi:Villa_Yard_Toy_Sand_Box_3", 14.6, 3.0, (60, 26))
    k.p("sc:School_Yard_Toy_1", 12.6, 7.4, (40, 12)).p("vi:Villa_Yard_Toy_Rocking_2", 15.6, 5.0, 12).p("tp:Bench_1", 15.6, 7.4, 7)
    k.cay("tp:Tree_11", 5.2, 3.0).cay("vi:Tree_1", 16.2, 6.4)
    phoi(k, 1, 2.2, 3.2); phoi(k, 2, 2.2, 5.0)
    k.hoa(9.8, 2.4, 3, .8, .5).hoa(10.0, 5.5, 2, .4, .3)
    for ai, x, y, d, h0, h1 in (("ped-be", 9.9, 4.6, 3, 8, 11), ("ped-nhoc", 10.2, 6.4, 0, 14, 18), ("ped-be", 14.4, 3.9, 1, 15, 18), ("ped-nhoc", 10.8, 5.0, 2, 8, 11), ("ped-uncle", 14.6, 6.4, 2, 14, 18), ("ped-girl", 2.6, 4.1, 1, 6, 9)):
        nguoi_dung(k, ai, x, y, d, h0, h1)
    k.den(9.9, 4.0)

    # sau Chợ Hẻm Rối: hàng về buổi sớm, vườn rau của mấy nhà quanh đó
    k = bs[3, 4]; rieng[3, 4] = [(1, 1, 17, 8)]
    k.rao(9, 1, 17, 8, "go", "TLRD", cong={"L": (4, 2)})
    k.co(9, 1, 17, 8)
    k.luong(10, 2, 3, 2, ["cai", "rau-muong"]); k.luong(14, 2, 2, 2, ["ca-chua", "ca-chua"]); k.luong(11, 5, 5, 2, ["kho-qua", "cai"])
    k.p("f:props/song21/binh-tuoi", 13.4, 4.7).p("vu:Small_Wood_Cart_Full_3", 9.9, 7.0, 6)
    k.p("vu:Big_Wood_Cart_Full_4", 2.3, 2.8, 8).p("tr:Fish_Crate_7", 4.6, 2.6, 8).p("gs:Box_10", 6.7, 2.9, 12).p("tr:Fish_Crate_6", 3.2, 4.4, 8).p("tr:Pier_Crates_4", 5.4, 4.3, 10).p("tp:Barrel_12", 7.5, 4.3, 8)
    nguoi_dung(k, "ped-nonla", 13.2, 4.9, 1, 5, 9); nguoi_dung(k, "ped-uncle", 10.4, 4.9, 3, 16, 18); nguoi_dung(k, "ped-man", 4.4, 3.4, 2, 5, 10)
    k.den(8.4, 4.0)

    for bx, by, pk in c.blocks:
        k = bs[bx, by]
        if pk == 0:
            c.paving(LAT_BE, bx, by, 1, 1, 17, 17); c.do_gach(bx, by, 1, 8, 17, 10)
            if (bx, by) == (2, 2):
                c.paving(NHUA, 2, 2, 9, 1, 17, 8)
            g = Q.o_trong(k)
            for x0, y0, x1, y1 in rieng.get((bx, by), []):
                g[y0:y1, x0:x1] = False
            Q.xep(k, BO_HEM, 5, toida=16, g=g)
            for x in (3 + r.randrange(4), 10 + r.randrange(5)):
                k.g(f"tp:Manhole_{r.randrange(1, 6)}", x + .5, 9 + .5 * r.randrange(0, 2))
        elif pk == 1:
            c.paving(LAT_BE, bx, by, 1, 10, 17, 17); c.paving(NHUA, bx, by, 1, 1, 17, 10)
            k.p("xe:Gas_Station_Price_Signboard_1", 3.0, 8.4, (12, 6)).p("tp:Flower_Bush_4", 15.2, 8.7, 6).p("tp:Shrub_11", 15.2, 3.2, 10).p("tp:Barrel_12", 12.8, 2.6, 8)
            Q.xep(k, [b for b in BO_HEM if b[0] < 5], 5, toida=6)
        else:
            k.co(); k.lat(BRICK, 8, 1, 10, 17); k.lat(BRICK, 1, 8, 17, 10)
            k.cay("tp:Tree_11", 15.6, 4.4).cay("vi:Tree_1", 2.2, 13.8).p("vu:Bush_20", 11.6, 2.4, 8).p("vu:Bush_18", 2.2, 2.4, 8).p("vu:Bush_19", 15.6, 7.6, 8).p("vu:Bush_18", 11.2, 12.2, 8)
            k.hoa(4.8, 2.4, 3, 1.2, .4).hoa(13.6, 2.8, 3, 1.2, .5).hoa(5.0, 12.6, 3, 1.4, .5)
    Q.den_duong(c, "tp:Street_Lamp_5", doc=(5.2, 12.8))
    for side, seed in ((-1, 31), (1, 38)):                 # kênh: lan can sắt, bèo, thuyền
        Q.bo_song(c, side, seed, ke="sat")
        Q.bay_song(c, side, seed, ["tp:Tree_11", "tr:Tree_145", "tp:Tree_1", "tr:Tree_121", "vi:Tree_1", "tr:Tree_170"])
    ghe_xuong(c, -1, 420); ghe_xuong(c, 1, 300, "Boat_1_up_1_16x16.png"); ghe_xuong(c, -1, 1500, "Boat_1_up_1_16x16.png"); ghe_xuong(c, 1, 1240)


# ---------------------------------------------------------------- đồ hè phố khu trung tâm
TIA = ["vu:Bush_Potted_4", "vu:Bush_Potted_5", "vu:Bush_Potted_6", "vu:Bush_Potted_7", "vu:Bush_Potted_8", "vu:Bush_Potted_9"]


def chau_tia(k, x, y, r):
    k.p(r.choice(TIA), x + .5, y + .92, 5)


def du_ca_phe(k, x, y, r):
    """bàn nhỏ dưới dù với hai ghế"""
    k.p(f"ho:Umbrella_{r.randrange(1, 5)}", x + 1.5, y + 1.25, 5); k.p(f"xe:Street_Food_Table_{r.choice([3, 5, 7])}", x + 1.5, y + 1.85, 6); k.p("tr:Chair_9", x + .45, y + 1.9); k.p("tr:Chair_9", x + 2.55, y + 1.9, flip=True)
    nguoi(k, x + .5, y + 1.95, 2, r, .4, ("ped-girl", "ped-man"))


def ba_xe(k, x, y, r):
    hang_xe(k, x + .75, y + .95, 3, r, r.choice([1, 3]), .85)


def bon_dai(k, x, y, r):
    k.p(f"tp:Flower_Bush_{r.randrange(4, 7)}", x + 1.5, y + .92, 6)


def ghe_doc(k, x, y, r):
    k.p(r.choice(["tp:Bench_5", "tp:Bench_6"]), x + .5, y + 1.95, 24)


def thung_rac_pho(k, x, y, r):
    k.p(f"tp:Trashbin_{r.choice([7, 8, 9, 10])}", x + .5, y + .9, 5)


def bang_tin(k, x, y, r):
    k.p(f"tp:Info_Sign_{r.randrange(1, 4)}", x + .5, y + .9, 4)


def dien_thoai(k, x, y, r):
    k.p("xe:Public_Phone_2", x + .8, y + .95, 6)


def tram_sac(k, x, y, r):
    k.p("tp:EV_Charging_Station_2", x + .7, y + .95, 6); k.p(xe_may(k.c, "-dien", 3), x + 1.9, y + .98, 6)


def thung_to(k, x, y, r):
    k.p(r.choice(["tp:Dumpster_1", "tp:Dumpster_2"]), x + 1, y + 1.0, 12)


def tu_dien(k, x, y, r):
    k.p("tp:Electric_Box_1", x + 1, y + .98, 10)


def bon_co(k, x, y, r):
    """bồn cỏ bó đá: một cây với bụi tỉa"""
    k.fill(k.c.lawn, x, y, x + 3, y + 3); k.fill(k.c.notuft, x, y, x + 3, y + 3); k.p(r.choice(["tp:Tree_11", "vi:Tree_1", "tp:Tree_1"]), x + 1.5, y + 2.0, (10, 6)); k.p(f"vi:Villa_Yard_Flowers_{r.randrange(10, 14)}", x + 1.5, y + 2.75, 5)


def bon_co_dai(k, x, y, r):
    """dải cỏ dọc: hai cây tỉa hình tháp"""
    k.fill(k.c.lawn, x, y, x + 2, y + 4); k.fill(k.c.notuft, x, y, x + 2, y + 4); k.p("vu:Bush_16" if r.random() < .5 else "vu:Bush_17", x + 1, y + 1.9, 8); k.p(r.choice(["vu:Bush_12", "vu:Bush_13", "vu:Bush_11"]), x + 1, y + 3.6, 8)


BO_PHO = [(3, 3, 2, 4, 1, bon_co), (2, 4, 1, 4, 1, bon_co_dai), (3, 2, 3, 5, 1, du_ca_phe), (3, 1, 1, 4, 1, ba_xe), (3, 1, 0, 3, 2, bon_dai), (2, 1, 1, 4, 2, dung_xe), (2, 1, 0, 3, 2, hop_hoa), (2, 1, 0, 3, 1, ghe_go), (2, 1, 1, 2, 1, tram_sac, 4),
          (2, 1, 1, 2, 1, thung_to, 6), (2, 1, 2, 1, 1, tu_dien, 3), (2, 1, 2, 3, 1, cay_bon), (1, 2, 1, 3, 1, ghe_doc), (1, 2, 0, 2, 1, cot_chau), (1, 1, 1, 5, 3, chau_tia), (1, 1, 0, 2, 1, thung_rac_pho, 12), (1, 1, 0, 1, 1, bang_tin, 6), (1, 1, 2, 1, 1, dien_thoai, 3), (1, 1, 0, 2, 1, dung_xe_doc)]


# ---------------------------------------------------------------- 4. Khu Sao Mai
def sao_mai(c):
    r = random.Random(44); mau = list(V.SANG); truoc = {}
    # 27 căn STORE mái phẳng với chung cư xám giống nhau: thay bằng nhà phố hai tầng, mỗi căn một kiểu
    it, ic = 0, 0; tret80 = [1, 9, 5, 3, 11, 7, 2, 10, 6, 4, 12, 8]; giua = [13, 16, 14, 17, 15, 18]; noc = [10, 7, 1, 10, 5, 7, 3]
    for i, l in enumerate(c.lots):
        sh = l[0]; b = (l[7], l[8]); ke = {truoc.get((b[0] + a, b[1] + d)) for a, d in ((0, 0), (-1, 0), (0, -1))}
        m = r.choice([v for v in mau if v not in ke and v not in {q for x in ke if isinstance(x, tuple) for q in x}] or mau); ten = None
        if sh.startswith("m5-store-"):
            bien = V.BIEN[(it * 5 + 1) % len(V.BIEN)] if it % 5 != 3 else None
            ten = V.nha_pho(f"m5-pho-{it}", tret80[it % 12], giua[it % 6] if it % 7 != 5 else r.choice([7, 10, 11]), noc[it % 7], V.SANG[m] if it % 7 != 5 else None, bien); it += 1
        elif sh.startswith("m5-condo-") and "thuê" not in l[5]:
            g = giua[(ic * 5 + 2) % 6] if ic % 5 != 4 else r.choice([1, 4, 5, 9, 11]); ten = V.chung_cu(f"m5-cu-{ic}", ic * 5 % 12 + 1, g, noc[(ic + 3) % 7], V.SANG[m] if g > 12 else None); ic += 1
        elif sh.startswith("m5-q-") and sh != "m5-q-cake":
            n = sh[5:]; g = {"com": 16, "med": 13, "tea": 14, "pho": 17, "pizza": 15, "flower": 18, "parcel": 13}[n]; ten = V.nang_tang(f"m5-q2-{n}", sh, g, 10, V.SANG[m])
        if ten:
            c.vo.append([i, ten]); c.shells[i] = ten; truoc[b] = (truoc.get(b) or ()) + (m,)
    bs = {(bx, by): Khoi(c, bx, by, clear=False) for bx, by, pk in c.blocks}; rieng = {}

    # Siêu thị Sao Mai: bãi xe trước mặt phố trên
    k = bs[0, 0]; rieng[0, 0] = [(1, 1, 17, 5)]
    c.paving(NHUA, 0, 0, 1, 1, 17, 5)
    vach = tile(0, 8, 9, 5, sheet=CT); X, Y = k.P(1, 1); X += S7 * 16
    q = Image.new("RGBA", (256, 64)); q.paste(vach.crop((0, 0, 144, 64)), (0, 0)); q.paste(vach.crop((48, 0, 144, 64)), (144, 0)); c.flat.append((q, X, Y))
    for i, m in enumerate((12, 0, 5, 21, 8)):
        if m:
            k.p(f"xe:Car_Down_{m}", 2.5 + 3 * i, 4.45, (30, 40))
    k.p("st:Shopping_Carts_1", 5.4, 3.3, 10) if False else None
    k.p("tp:Parking_Meter_1", 16.6, 2.2, 5); nguoi_dung(k, "ped-uncle", 5.5, 3.4, 0, 7, 21)

    # Cao ốc: thảm cỏ, cây tỉa, ghế
    k = bs[3, 0]; rieng[3, 0] = [(1, 1, 3, 8), (15, 1, 17, 8), (1, 10, 3, 17), (15, 10, 17, 17), (1, 1, 17, 2)]
    for x0, y0, x1, y1 in ((1, 1, 3, 8), (15, 1, 17, 8), (1, 10, 3, 17), (15, 10, 17, 17)):
        k.fill(c.lawn, x0, y0, x1, y1); k.fill(c.notuft, x0, y0, x1, y1)
    for x, y in ((2, 3.0), (16, 3.0), (2, 12.0), (16, 12.0)):
        k.p("vu:Bush_16", x, y, 8)
    for x, y in ((2, 5.0), (16, 5.0), (2, 14.0), (16, 14.0)):
        k.p("vu:Bush_13", x, y, 8)
    for x, y in ((2, 7.2), (16, 7.2), (2, 16.2), (16, 16.2)):
        k.p("vi:Villa_Yard_Flowers_12", x, y, 5)

    # Trường Sao Mai: sân trường có cột cờ, bóng rổ, cây to với ghế đá
    k = bs[2, 3]; rieng[2, 3] = [(1, 1, 17, 8), (1, 8, 2, 17)]
    k.rao(1, 1, 17, 8, "xam", "TR", cong={"T": (12, 2)})
    c.paving(LAT_XAM, 2, 3, 10, 2, 16, 8)
    k.p("sc:Flag_1", 11.6, 6.4, (44, 14)).p("vi:Villa_Yard_Basketball_Net_1", 15.3, 4.0, 6).p("tp:Bench_1", 14.0, 7.6, 7)
    k.fill(c.lawn, 1, 2, 3, 8); k.p("tp:Tree_11", 2.0, 5.0, (10, 6)).p("vu:Bush_18", 2.0, 7.2, 8)
    for ai, x, y, d, h0, h1 in (("ped-be", 14.2, 4.6, 2, 15, 18), ("ped-nhoc", 15.6, 5.4, 1, 15, 18), ("ped-be", 13.4, 5.8, 0, 6, 7), ("ped-nhoc", 9.6, 7.4, 0, 6, 7), ("ped-girl", 13.0, 3.2, 0, 11, 12)):
        nguoi_dung(k, ai, x, y, d, h0, h1)

    # Ga tàu điện: sân ga thoáng, bồn hoa hai bên, bảng chỉ dẫn, ghế chờ
    k = bs[0, 3]; rieng[0, 3] = [(6, 10, 12, 17)]
    k.p("vu:Bush_13", 6.6, 11.4, 6).p("vu:Bush_13", 11.4, 11.4, 6).p("tp:Info_Sign_2", 10.9, 13.0, 4).p("tp:Bench_4", 6.5, 14.2, 20).p("tp:Bench_3", 11.5, 15.4, 20).p("tp:Trashbin_7", 6.5, 15.4, 5)
    nguoi_dung(k, "ped-girl", 7.6, 13.2, 0, 6, 9); nguoi_dung(k, "ped-man", 10.7, 14.6, 3, 16, 19)

    for bx, by, pk in c.blocks:
        k = bs[bx, by]
        if pk == 0:
            c.paving(LAT_TRANG, bx, by, 1, 1, 17, 17); c.paving(LAT_XAM, bx, by, 1, 8, 17, 10)
            if (bx, by) == (0, 0): c.paving(NHUA, 0, 0, 1, 1, 17, 5)
            if (bx, by) == (2, 3): c.paving(LAT_XAM, 2, 3, 10, 2, 16, 8)
            g = Q.o_trong(k)
            for x0, y0, x1, y1 in rieng.get((bx, by), []):
                g[y0:y1, x0:x1] = False
            Q.xep(k, BO_PHO, 9, toida=12, g=g)
        elif pk == 1:
            c.paving(LAT_TRANG, bx, by, 1, 10, 17, 17); c.paving(NHUA, bx, by, 1, 1, 17, 10)
            k.p("xe:Gas_Station_Price_Signboard_1", 3.0, 8.4, (12, 6)).p("tp:Flower_Bush_4", 15.2, 8.7, 6).p("tp:Shrub_11", 15.2, 3.2, 10).p("tp:EV_Charging_Station_2", 12.4, 2.4, 6).p(xe_may(c, "-dien", 3), 13.8, 2.6, 6)
            Q.xep(k, [b for b in BO_PHO if b[0] < 4], 9, toida=5)
        else:
            k.co(); k.lat(LAT_TRANG, 8, 1, 10, 17); k.lat(LAT_TRANG, 1, 8, 17, 10)
            k.giau(1, 8, 1, hoa=True, chan=False); k.giau(10, 17, 1, chan=False)
            k.cay("tp:Tree_11", 2.0, 14.0).p("vu:Bush_16", 11.0, 12.6, 8).p("vu:Bush_16", 15.9, 12.6, 8).p("vu:Bush_19", 15.6, 7.4, 8).p("vu:Bush_13", 7.2, 11.8, 6).p("vu:Bush_13", 10.8, 7.4, 6)
            k.hoa(4.8, 2.9, 3, 1.4, .3).hoa(13.4, 11.4, 4, 1.8, .5).hoa(5.0, 12.2, 3, 1.4, .5); bo_cau(c, *k.P(2.0, 15.4), 70, 14)
    Q.den_duong(c, "tp:Street_Lamp_1", doc=(5.2, 12.8))
    for side, seed in ((-1, 51), (1, 57)):
        Q.bo_song(c, side, seed, ke="xam")
        Q.bay_song(c, side, seed, ["tp:Tree_11", "tr:Tree_145", "vi:Tree_1", "tr:Tree_133", "tp:Tree_1"])
    ghe_xuong(c, -1, 420); ghe_xuong(c, 1, 900, "Boat_1_up_1_16x16.png")


# ---------------------------------------------------------------- 1. Khu Bến Mới
# tường nhà ống (vốn vàng cam cả xóm): ba sắc sáng, tối, gờ
TUONG = {"ngoc": ((150, 206, 182), (98, 154, 138), (208, 238, 220)), "troi": ((146, 186, 224), (96, 132, 180), (206, 226, 244)), "hong": ((240, 166, 152), (188, 112, 108), (250, 212, 198)),
         "kem": ((238, 218, 178), (188, 162, 120), (250, 240, 216)), "la": ((184, 206, 126), (130, 156, 84), (224, 236, 174))}


def quet_ong(goc, ten, mau):
    im = Image.open(Q.BLD / f"{goc}.png").convert("RGBA"); a = np.asarray(im).copy(); d = np.arange(a.shape[0])[:, None] > a.shape[0] * .5; g = a.copy()
    for cu, moi in (((246, 171, 72), mau[0]), ((184, 138, 53), mau[1]), ((246, 223, 146), mau[2]), ((232, 194, 90), mau[0])):
        a[(g[..., :3] == np.array(cu)).all(-1) & d, :3] = moi
    return V.luu(ten, Image.fromarray(a))


def quet_hai_tang(ten, goc, mau):
    """lz-house-2: quét vôi hai tầng, chừa gờ mái phía trên"""
    q = Image.open(Q.BLD / f"{goc}.png").convert("RGBA"); im = q.copy(); d = q.crop((0, 30, q.width, q.height)); im.paste(V.quet(d, mau), (0, 30)); return V.luu(ten, im)


def san_cau(c, side, y0, rong=48, hang=4, tru=True):
    """sàn gỗ nhô ra sông, ghép từ ván LimeZu (Camping Pier). y0: mép trên (px map). Trả về hàm đổi (u: px tính từ mép bờ ra, v: px từ mép trên) -> px map"""
    a, b = pic("tr:Pier_19"), pic("tr:Pier_18"); n = rong // 2
    im = Image.new("RGBA", (rong, hang * 16 + 16))
    dau = Image.new("RGBA", (rong, 32)); dau.paste(a.crop((0, 0, n, 32)), (0, 0)); dau.paste(b.crop((48 - n, 0, 48, 32)), (n, 0))
    im.paste(dau, (0, 0))
    for i in range(2, hang):
        im.paste(dau.crop((0, 16, rong, 32)), (0, i * 16))
    m = pic("tr:Pier_15"); mep = Image.new("RGBA", (rong, 16))
    for x in range(0, rong, 32):
        mep.paste(m, (x, 0))
    n0, f0, X, _ = c._song[side]; bo = X(n0[int(y0 // 16) + 1]); goc = int(bo + 10 - rong) if side < 0 else int(bo - 10)
    # phần nằm trên bờ thì mép dưới là đất, chỉ kẻ viền
    v = np.asarray(mep).copy(); cot = slice(rong - 10, rong) if side < 0 else slice(0, 10); v[3:, cot] = 0; im.paste(Image.fromarray(v), (0, hang * 16))
    c.flat.append((im, goc + S7 * 16, int(y0)))
    if tru:
        for v0 in (6, hang * 16 - 2):
            c.put("tr:Pier_Bridge_3" if False else "coc-neo", goc + (3 if side < 0 else rong - 3), y0 + v0 + 8)
    return lambda u, v: ((goc + rong - u) if side < 0 else (goc + u), y0 + v)


def ben_tau(c, side, y0, r, kieu=0):
    """một bến ghe: sàn gỗ, thùng cá, giỏ, người, ghe đậu hai bên"""
    if "coc-neo" not in c.sp:
        q = pic("tr:Pier_24"); c.add("coc-neo", q.crop((13, 0, 22, 14)).crop(q.crop((13, 0, 22, 14)).getbbox()) if False else pic("tr:Pier_Bridge_3"))
    f = san_cau(c, side, y0, 48, 5)
    do = [[("tr:Pier_Crates_4", 14, 26), ("tr:Fish_Bucket_1", 34, 22), ("tr:Pier_Barrel_3", 14, 70), ("tr:Fish_Bucket_2", 30, 74)],
          [("tr:Fish_Crate_3", 14, 24), ("tr:Fish_Crate_5", 31, 24), ("tr:Pier_Crates_5", 16, 72), ("tr:Fish_Bucket_4", 38, 70)],
          [("tr:Pier_Barrel_4", 16, 24), ("tr:Pier_Clothes_4", 36, 24), ("tr:Pier_Crates_3", 12, 66), ("tr:Fish_Bucket_3", 30, 74)]][kieu % 3]
    for key, u, v in do:
        c.put(key, *f(u, v))
    ai = [("ped-uncle", 34, 44, 2 if side < 0 else 3, 5, 19), ("ped-nonla", 16, 46, 0, 5, 11), ("ped-man", 20, 48, 1, 15, 21)]
    for kind, u, v, d, h0, h1 in ai[:2 + kieu % 2]:
        c.folk(kind, *f(u, v), d, h0, h1)
    x, y = f(40, 14); c.put("tp:Street_Lamp_5", *f(5, 14)); c.light(f(5, 14)[0], y0 + 14 - 48, 24); c.light(f(18, 40)[0], y0 + 40, 48)


# sơn xuồng: gỗ mộc -> xanh, đỏ nâu (lấy màu có sẵn trong bảng màu LimeZu)
SON_GHE = {"xanh": {(218, 164, 99): (116, 170, 191), (224, 184, 112): (137, 188, 198), (199, 140, 89): (100, 153, 186), (193, 132, 82): (100, 153, 186), (181, 117, 77): (80, 133, 180), (168, 95, 70): (65, 96, 149)},
           "do": {(218, 164, 99): (199, 86, 73), (224, 184, 112): (216, 112, 88), (199, 140, 89): (180, 72, 68), (193, 132, 82): (180, 72, 68), (181, 117, 77): (152, 56, 62), (168, 95, 70): (126, 50, 60)}}


def ghe_neo(c, side, y, len=True, son=None, hang=(), lech=0):
    """xuồng nằm xuôi theo dòng, cột dây vô cọc. len: mũi quay lên. hang: [(hình, dx, dy tính từ đáy khung)] đồ chở trên xuồng, nhấp nhô theo xuồng.
    Ghe đánh cá của LimeZu chỉ có hình nhìn ngang nên không dùng ở sông chảy dọc."""
    n = f"xuong-neo-{'len' if len else 'xuong'}{'-' + son if son else ''}{'-hang' + str(sum(map(ord, ''.join(h[0] for h in hang)))) if hang else ''}"
    if n not in c.sp:
        fr = []
        for i, q in enumerate(anim(f"Boat_1_{'up' if len else 'down'}_2_16x16.png", 32)):
            m = Q.doi_mau(q, SON_GHE[son]) if son else q.copy()
            m.paste(q.crop((21, 0, 32, 14)), (21, 0)) if len else m.paste(q.crop((23, 43, 32, 64)), (23, 43)); q = m       # cọc với dây giữ màu gỗ
            for key, dx, dy in hang:
                h = pic(key); q.alpha_composite(h, (16 + dx - h.width // 2, q.height - dy - h.height + (3 <= i <= 6)))      # khung 3..6 xuồng chìm xuống 1 điểm
            fr.append(q)
        c.add(n, fr, 5)
    n0, f0, X, _ = c._song[side]; i = int(y // 16); c.put(n, X((n0[i] + S7 - f0[i]) / 2) + lech, y, kind=1); nong(c, side, i - 4, i + 2)


NHO = ["vu:Medium_Red_Flower_Vase", "vu:Medium_Yellow_Flower_Vase", "vu:Medium_White_Flower_Vase", "vu:Medium_Pink_Flower_Vase", "vu:Medium_Sprout_Vase_2", "vu:Medium_Sprout_Vase_5", "vu:Red_Vase_1_Three_Flowers", "vu:Blue_Vase_1_Three_Flowers", "vu:Bush_Potted_1", "vu:Bush_Potted_2"]


def truoc_nha(c, r, bo=("shop-", "market", "apartment", "m5-")):
    """chậu cây sát chân tường hai bên cửa, nhỏ nên không chặn đường"""
    ne = [(q[1], q[2]) for q in c.stops] + [(q[1], q[2]) for q in c.carts] + [(t[1], t[2]) for t in c.trees]
    for i, l in enumerate(c.lots):
        if l[0].startswith(bo):
            continue
        w = Image.open(Q.BLD / f"{c.shells[i]}.png").width; ong = l[0].startswith("tube")
        for x in ((l[1] + 4, l[1] + w - 4) if ong else (l[1] + 7, l[1] + w - 9)):
            if r.random() < (.42 if ong else .6) and all(abs(a - x) > 13 or abs(b - l[3] - 4) > 20 for a, b in ne):
                c.put(r.choice(NHO), x, l[3] + 4); ne.append((x, l[3] + 4))


def ben_moi(c):
    r = random.Random(11); truoc = {}; it, ih, ik, io = 0, 0, 0, 0; sang = ["kem", "bacha", "troi", "dao", "vang", "tim"]
    for i, l in enumerate(c.lots):
        sh, b, bac = l[0], (l[7], l[8]), l[4]; ke = {truoc.get((b[0], b[1], bac)), truoc.get((b[0], b[1], 1 - bac))}; m = ten = None
        if l[5] == "Nhà mình":
            continue
        if sh.startswith("tube-house-"):
            m = r.choice([None, *[v for v in TUONG if v not in ke]])
            if m:
                ten = f"{sh}-{m}"; quet_ong(sh, ten, TUONG[m])
        else:
            m = r.choice([v for v in sang if v not in ke])
            if sh == "lz-house-1":
                ten = V.doi_mai(f"m1-nha-{it}", sh, 70, V.SANG[m], ngoi=(2, 4, 2, 6, 2)[it % 5], cao=70); it += 1
            elif sh == "lz-house-2":
                ten = quet_hai_tang(f"m1-hai-{ih}", sh, V.SANG[m]); ih += 1
            elif sh.startswith("lz-home-"):
                if bac and ik % 4 != 3:
                    ten = V.doi_mai(f"m1-lau-{ik}", sh, 65, V.SANG[m], giua=(16, 13, 14, 17, 15, 18)[ik % 6], noc=(10, 7, 1, 5)[ik % 4])
                else:
                    ten = V.doi_mai(f"m1-lau-{ik}", sh, 65, None, ngoi=(4, 2, 6, 2)[io % 4], cao=66); io += 1
                ik += 1
        if ten:
            c.vo.append([i, ten]); c.shells[i] = ten
        truoc[(b[0], b[1], bac)] = m
    bs = {(bx, by): Khoi(c, bx, by, clear=False) for bx, by, pk in c.blocks}
    for bx, by, pk in c.blocks:
        k = bs[bx, by]
        if pk == 0:
            c.paving(LAT_BE, bx, by, 1, 1, 17, 17); c.do_gach(bx, by, 1, 8, 17, 10)
            Q.xep(k, BO_HEM, 3, toida=16)
            for x in (3 + r.randrange(4), 10 + r.randrange(5)):
                k.g(f"tp:Manhole_{r.randrange(1, 6)}", x + .5, 9 + .5 * r.randrange(0, 2))
        elif pk == 1:
            c.paving(LAT_BE, bx, by, 1, 10, 17, 17); c.paving(NHUA, bx, by, 1, 1, 17, 10)
            k.p("xe:Gas_Station_Price_Signboard_1", 3.0, 8.4, (12, 6)).p("tp:Flower_Bush_4", 15.2, 8.7, 6).p("tp:Shrub_11", 15.2, 3.2, 10).p("tp:Barrel_12", 12.8, 2.6, 8)
            Q.xep(k, [b for b in BO_HEM if b[0] < 5], 5, toida=8)
        else:
            k.co(); k.lat(STONE, 8, 1, 10, 17); k.lat(STONE, 1, 8, 17, 10)
            k.giau(1, 8, 1, hoa=True, chan=False); k.giau(10, 17, 1, hoa=True, chan=False)
            k.cay("tp:Tree_11", 2.0, 6.4).p("vu:Bush_18", 15.6, 7.6, 8).p("vu:Bush_19", 11.2, 12.4, 8).p("vu:Bush_20", 2.2, 15.6, 8).p("vu:Bush_13", 7.2, 11.8, 6)
            k.hoa(5.0, 5.8, 3, 1.4, .4).hoa(12.4, 6.4, 4, 1.4, .5).hoa(4.6, 15.4, 3, 1.4, .4); bo_cau(c, *k.P(10.6, 10.6), 70, 10)
    truoc_nha(c, r)
    Q.den_duong(c, "tp:Street_Lamp_5", doc=(5.2, 12.8))
    for side, seed in ((-1, 61), (1, 66)):
        Q.bo_song(c, side, seed, ke="go")
    ben_tau(c, -1, 300, r, 0); ben_tau(c, -1, 1180, r, 1); ben_tau(c, 1, 500, r, 2); ben_tau(c, 1, 1420, r, 0)
    for side, seed in ((-1, 61), (1, 66)):
        Q.bay_song(c, side, seed, ["tr:Tree_145", "tp:Tree_11", "tr:Tree_121", "vi:Tree_1", "tr:Tree_133", "tr:Tree_170"])
    ghe_xuong(c, -1, 440); ghe_xuong(c, 1, 640, "Boat_1_up_1_16x16.png"); ghe_xuong(c, 1, 1570); ghe_neo(c, -1, 1150, True, "xanh", [("tr:Fish_Bucket_1", 0, 14)]); ghe_neo(c, 1, 260, False, "do", [("tr:Pier_Barrel_1", 0, 34)]); ghe_neo(c, -1, 1500, False, None, [("tr:Fish_Bucket_2", 0, 30)])


# ---------------------------------------------------------------- 6. Hồ Trăng Rằm
THONG = [f"tr:Tree_{i}" for i in (182, 183, 185, 206, 207, 209, 212, 213, 215)]                 # thông xanh
THONG_L = [f"tr:Tree_{i}" for i in (194, 195, 197, 230, 231, 233, 236, 237, 239)]               # thông xanh lam
THONG_D = [f"tr:Tree_{i}" for i in (188, 189, 191, 218, 219, 224, 225)]                         # thông đỏ mùa thu
TAN = ["tr:Tree_1", "tr:Tree_4", "tr:Tree_49", "tr:Tree_73", "tr:Tree_97", "tr:Tree_133", "tr:Tree_157"]


def rung(k, x0, y0, x1, y1, n, r, loai=None, gx=1.55, gy=1.1, ne=()):
    """rải cây trong khung ô, không dính nhau, né chỗ đã có đồ; cây vẽ theo y nên cây sau khuất sau cây trước"""
    loai = loai or [(THONG, 6), (THONG_L, 3), (THONG_D, 2)]; ds = []; o = Q.o_trong(k, .5)
    for _ in range(n * 40):
        if len(ds) >= n:
            break
        x, y = r.uniform(x0, x1), r.uniform(y0, y1)
        if any(abs(a - x) < gx and abs(b - y) < gy for a, b in ds) or any(abs(a - x) < c and abs(b - y) < d for a, b, c, d in ne) or not (1 <= x < 17 and 1.3 <= y < 17) or not o[int(y - .2), int(x)]:
            continue
        ds.append((x, y))
    for x, y in sorted(ds, key=lambda q: q[1]):
        bo = r.choices([b[0] for b in loai], [b[1] for b in loai])[0]; k.p(r.choice(bo), x, y, (12, 6))
    return ds


def cot_go():
    """cột gỗ cắt từ chân bảng Camping"""
    if "cot-go" not in Q._pic:
        im = pic("tr:Signboard_1"); a = np.asarray(im); h = im.height; cot = a[h - 26:h - 6, :im.width // 2, 3].sum(0); x = np.where(cot > 0)[0]; q = im.crop((x.min(), h - 36, x.max() + 1, h - 3)); Q._pic["cot-go"] = q.crop(q.getbbox())
    return Q._pic["cot-go"]


def day_long_den(c, w, i=0):
    """dây lồng đèn: dây kẽ bằng mã, đèn ông sao của game với đèn bão LimeZu treo xen kẽ"""
    n = f"longden{w}-{i}"
    if n in c.sp:
        return n
    im = Image.new("RGBA", (w, 46)); sao = pic("f:props/room2-den-ong-sao"); do = [sao, pic("tr:Lantern_2"), sao, pic("tr:Lantern_4")]; m = max(2, w // 26)
    y = lambda x: 2 + 11 * (1 - (2 * x / (w - 1) - 1) ** 2)
    for x in range(w):
        im.putpixel((x, int(y(x))), (58, 58, 80, 255))
    for j in range(m):
        x = (j + .5) * w / m; q = do[(j + i) % 4]; im.alpha_composite(q, (int(x - q.width / 2), int(y(x))))
    c.add(n, im); return n


def treo_den(k, x0, x1, y, i=0, cot=True):
    """hai cột gỗ với dây lồng đèn giăng ngang; chân cột ở hàng y"""
    c = k.c; c.add("cot-go", cot_go()); w = int((x1 - x0) * 16)
    if cot:
        k.p("cot-go", x0, y, 5).p("cot-go", x1, y, 5)
    n = day_long_den(c, w, i); X, Y = k.P((x0 + x1) / 2, y); c.put(n, X, Y + 14, kind=0, so=3)
    m = max(2, w // 26)
    for j in range(m):
        a, b = k.P(x0 + (j + .5) * (x1 - x0) / m, y); c.light(a, b - 14, 24)
    c.light(X, Y, 40)


def den_bao(k, x, y, goc=True, r=30):
    """đèn bão đặt trên gốc cây (hay dưới cỏ)"""
    if goc:
        k.p("tr:Stump_1", x, y, 7); X, Y = k.P(x, y); k.c.put("tr:Lantern_4", X, Y - 7, so=8); k.c.light(X, Y - 14, r)
    else:
        k.p("tr:Lantern_2" if (int(x * 7 + y * 3) % 2) else "tr:Lantern_4", x, y); X, Y = k.P(x, y); k.c.light(X, Y - 7, r)


def lua(k, x, y, noi=False, r=50):
    c = k.c; n = "lua-noi" if noi else "lua"
    if n not in c.sp:
        c.add(n, anim("Campfire_2_16x16.png", 48) if noi else anim("Campfire_16x16.png", 16), 8)
    k.p(n, x, y, 9); X, Y = k.P(x, y); c.light(X, Y - 8, r)


def buom(k, x, y, w=60, h=30, i=1):
    """bướm bay trên đám hoa (ban ngày, chiều)"""
    I = Path("F:/moderninteriors-win/3_Animated_objects/16x16/spritesheets"); n = f"buom{i}"; c = k.c
    if n + "-di" not in c.sp:
        im = Image.open(I / f"animated_butterfly{'' if i == 1 else '_' + str(i)}.png").convert("RGBA"); fr = [im.crop((j * 16, 0, j * 16 + 16, 16)) for j in range(im.width // 16)]; c.add(n + "-di", fr); c.add(n + "-dung", fr)
    c.mob(n, *k.P(x, y), w, h, 16, 1, 6, 19)


SON_TRAI = {"rung": ((228, 226, 200), (74, 116, 96)), "go": ((236, 214, 178), (142, 92, 74)), "ho": ((206, 224, 236), (76, 104, 150)), "bi": ((248, 222, 170), (176, 104, 66)), "reu": ((206, 220, 184), (92, 104, 76))}


def bo_ho(c, side, seed, near=1):
    """hồ rộng: nước tràn ra khỏi mép map, lác đác cù lao thông; bờ gần có lau sậy, đèn, ghế"""
    r = random.Random(seed); Q.bo_song(c, side, seed, ke=None, near=near, far=0); n, f, X, _ = c._song[side]
    for y in range(c.NY):
        f[y] = 0
        for cc in range(S7):
            c.water[y][c.strip_x(side, cc)] = cc >= n[y]
    y = r.randrange(5, 11); lao = []
    while y < c.NY - 8:                       # cù lao: vài ô cỏ giữa hồ
        h = r.randrange(3, 6); cc = S7 - 2 - r.randrange(0, 2)
        for q in range(y, y + h):
            a = cc - (1 if y < q < y + h - 1 and r.random() < .6 else 0)
            for u in range(a, S7):
                xx = c.strip_x(side, u); c.water[q][xx] = False; c.deep[q][xx] = False
            for u in (a - 1,):
                c.deep[q][c.strip_x(side, u)] = False
        for q in (y - 1, y + h):
            for u in range(cc - 2, S7):
                c.deep[q][c.strip_x(side, u)] = False
        lao.append((y, h, cc)); y += h + r.randrange(9, 16)
    for y, h, cc in lao:
        ds = sorted((r.uniform(y + 1.4, y + h - .25), r.uniform(cc + .7, S7 - .1)) for _ in range(2 + h // 2))
        for b, a in ds:
            c.put(r.choice(THONG + THONG_L), X(a), b * 16)
        c.put(f"tr:Rock_{r.choice([2, 3, 8])}", X(cc + .5), (y + h) * 16 - 5)
    k = 0; y = 40
    while y < c.PH - 20:                       # bờ gần
        i = int(y // 16)
        if n[i] >= 1:
            u = k % 7
            if u in (0,):
                c.put("tr:Stump_1", X(.55), y); c.put("tr:Lantern_4", X(.55), y - 7, so=8); c.light(X(.55), y - 14, 30)
            elif u in (2, 5):
                c.put(f"tr:Rock_{r.randrange(1, 10)}", X(.6), y)
            elif u == 3:
                c.put(r.choice(["vu:Bush_18", "vu:Bush_20", "tr:Moss_2"]), X(.6), y)
            else:
                c.ground(f"vi:Villa_Yard_Flowers_{r.randrange(4, 10)}", X(.55), y)
        k += 1; y += 30
    for q in range(1, c.NY - 1):
        yy = q * 16 + r.randrange(4, 16)
        if math.sin(q * .31 + seed) > .1 and r.random() < .62:
            c.put(f"f:props/song21/say{r.randrange(1, 7)}", X(n[q] + .2), yy)
        w = [u for u in range(n[q] + 1, S7) if c.water[q][c.strip_x(side, u)]]
        if w and math.sin(q * .23 + seed * .7) > .5:
            c.put("f:props/song21/sen" if r.random() < .3 else f"f:props/song21/la{r.randrange(1, 5)}", X(r.choice(w) + r.random() * .8), yy, kind=1)
        elif w and r.random() < .07:
            c.put(r.choice(["f:props/song21/beo1", "f:props/song21/beo2", "tr:Floating_Wood_1", "tr:Floating_Wood_2"]), X(r.choice(w) + .4), yy, kind=1)
    return lao


def ho_trang(c):
    r = random.Random(66); c.nen_dat("nau", 6); c.an = set(range(len(c.trees))); ma = list(SON_TRAI); truoc = None
    for i, l in enumerate(c.lots):
        if "trailer" in l[0] or "mobile" in l[0] or "leader" in l[0]:
            m = "rung" if "leader" in l[0] else r.choice([v for v in ma if v != truoc]); truoc = m; ten = f"{l[0]}-{m}"; son_nha(l[0], ten, *SON_TRAI[m]); c.vo.append([i, ten]); c.shells[i] = ten
    B = {(bx, by): Khoi(c, bx, by, clear=False) for bx, by, pk in c.blocks}
    dem = lambda k, ds: [nguoi_dung(k, *q) for q in ds]

    # (0,0) chỗ nhặt củi: rừng thông chừa một khoảnh trống
    k = B[0, 0]; ne = [(8.8, 5.6, 3.2, 2.4)]
    rung(k, 1, 1.6, 17, 10.4, 17, r, ne=ne)
    k.p("tr:Stump_2", 8.4, 5.4, 8).p("tr:Cut_Wood_2", 10.0, 4.6, 10).p("tr:Cut_Wood_3", 11.0, 5.9, 10).p("tr:Cut_Wood_1", 7.0, 6.4, 6).p("tr:Stump_1", 9.6, 6.9, 8).g("tr:Mushrooms_1", 6.6, 4.3).g("tr:Tree_Dead_Stick_3", 8.6, 7.4).g("tr:Tree_Dead_Stick_5", 11.0, 7.3)
    dem(k, [("ped-man", 9.0, 5.0, 3, 17, 20)]); den_bao(k, 7.2, 5.0)
    k.p("tr:Tiny_Table_2", 15.4, 14.0, 6).p("tr:Chair_7", 14.9, 15.4, 6).p("tr:Chair_5", 16.1, 15.3, 6); den_bao(k, 2.4, 16.2)
    dem(k, [("ped-uncle", 15.0, 15.5, 0, 17, 22)])

    # (1,0) sân chung trước nhà trưởng trại
    k = B[1, 0]; rung(k, 1, 1.6, 4.4, 8, 4, r); rung(k, 14, 1.6, 17, 9, 4, r)
    k.dat(5, 2, 13, 7)
    lua(k, 9.0, 4.9, noi=True)
    for x, y, t in ((6.4, 4.6, "tr:Cut_Wood_Bench_1"), (11.6, 4.6, "tr:Cut_Wood_Bench_2"), (6.5, 6.4, "tr:Cut_Wood_Bench_2"), (11.6, 6.4, "tr:Cut_Wood_Bench_1")):
        k.p(t, x, y, 7)
    k.p("tr:Wood_Board_3", 5.6, 2.9, 8).p("tr:Sign_7", 12.6, 2.8, 5).p("tr:Backpack_9", 12.7, 6.9, 5)
    dem(k, [("ped-girl", 6.4, 4.7, 2, 17, 23), ("ped-uncle", 11.6, 4.7, 3, 17, 23), ("ped-be", 6.5, 6.5, 2, 17, 21), ("ped-nhoc", 11.6, 6.5, 3, 17, 21)])
    den_bao(k, 2.6, 13.4); den_bao(k, 15.4, 13.6); k.p("tr:Cut_Wood_3", 2.6, 11.4, 10).p("tr:Barbecue_1", 15.6, 11.6, 6).hoa(2.6, 15.6, 2, .5, .4)

    # (2,0) ao nhỏ, cầu ván ngồi câu
    k = B[2, 0]; hinh = {2: (6, 12), 3: (4, 14), 4: (3, 14), 5: (3, 14), 6: (4, 13), 7: (6, 12)}
    for y, (a, b) in hinh.items():
        k.fill(c.water, a, y, b, y + 1)
        for x0, x1 in ((a, min(b, 8)), (max(a, 10), b)) if y >= 5 else ((a, b),):
            X, Y = k.P(x0, y); c.solid(X + 3, Y + (3 if y == 2 else 0), (x1 - x0) * 16 - 6, 13 if y in (2, 7) else 16)
    k.fill(c.deep, 5, 4, 12, 5); k.fill(c.deep, 6, 3, 11, 4)
    cau = Image.new("RGBA", (32, 48))                 # cầu ván từ bờ nam nhô ra ao
    for i, (d, m) in enumerate(((4, 7), (3, 8))):
        cau.paste(pic(f"tr:Pier_{m}"), (i * 16, 32)); cau.paste(pic(f"tr:Pier_{m}"), (i * 16, 20)); cau.paste(pic(f"tr:Pier_{d}").crop((0, 0, 16, 26)), (i * 16, 0))
    c.add("cau-vang", cau); k.p("cau-vang", 9.0, 8.4, kind=1)
    for x, y, t in ((5.0, 3.9, "sen"), (5.9, 5.0, "la1"), (4.4, 5.3, "la3"), (12.2, 4.1, "la2"), (11.6, 6.2, "sen"), (12.9, 5.4, "la4"), (7.0, 3.1, "beo1"), (10.9, 3.2, "la1")):
        k.p(f"f:props/song21/{t}", x, y, kind=1)
    for x, y in ((3.2, 4.0), (3.7, 6.9), (14.0, 4.2), (13.2, 7.2), (6.2, 2.3), (12.1, 2.4), (5.4, 7.9), (12.6, 7.9)):
        k.p(f"f:props/song21/say{r.randrange(1, 7)}", x, y)
    k.p("tr:Rock_8", 14.7, 6.2, 9).p("tr:Rock_2", 3.0, 7.6, 7).p("tr:Chair_9", 7.4, 8.6, 5).p("tr:Fish_Bucket_1", 10.9, 8.5, 5)
    dem(k, [("ped-uncle", 9.0, 6.9, 1, 17, 24), ("ped-be", 10.9, 8.9, 3, 17, 21)]); den_bao(k, 11.8, 8.9)
    rung(k, 1, 1.6, 17, 3.2, 5, r, ne=[(9, 3, 5.2, 2)]); rung(k, 14.8, 7, 17, 13, 3, r); rung(k, 1, 9.4, 3.4, 11, 2, r); buom(k, 4, 9.2, 120, 20, 3)

    # (3,0) bãi dã ngoại
    k = B[3, 0]; rung(k, 1, 1.6, 4, 10, 4, r); rung(k, 13.8, 1.6, 17, 8, 4, r)
    k.p("tr:Benched_Table_1", 6.6, 4.0, 14).p("tr:Benched_Table_2", 11.0, 4.6, 14).p("tr:Benched_Table_3", 7.2, 7.6, 14).p("tr:Barbecue_2", 9.0, 5.4, 6).p("tr:Barbecue_3", 13.0, 7.2, 6).p("tr:Basket_1", 8.6, 7.9, 4).p("tr:Ball_2", 11.4, 7.6)
    treo_den(k, 5.0, 12.4, 2.6, 1); den_bao(k, 12.4, 9.2); den_bao(k, 4.6, 12.0)
    dem(k, [("ped-girl", 5.2, 3.7, 2, 17, 22), ("ped-man", 8.0, 3.8, 3, 17, 22), ("ped-uncle", 9.0, 4.6, 0, 17, 22), ("ped-nonla", 8.7, 7.3, 3, 17, 21), ("ped-nhoc", 11.9, 8.0, 3, 17, 20), ("ped-be", 10.4, 8.4, 2, 17, 20)])
    k.p("tr:Chair_3", 3.0, 12.9, 6).p("tr:Backpack_1", 1.6, 13.4, 4)

    # (0,1) vòng lửa trại lớn
    k = B[0, 1]; rung(k, 1, 1.6, 4.4, 8.6, 4, r); rung(k, 13.8, 1.6, 17, 11, 5, r)
    lua(k, 9.0, 5.3, r=58)
    for x, y, t in ((6.5, 5.3, 1), (11.5, 5.3, 2), (7.4, 3.5, 2), (10.6, 3.5, 1), (7.4, 7.2, 1), (10.6, 7.2, 2)):
        k.p(f"tr:Cut_Wood_Bench_{t}", x, y, 7)
    dem(k, [("ped-girl", 6.5, 5.4, 2, 17, 24), ("ped-man", 11.5, 5.4, 3, 17, 24), ("ped-uncle", 7.4, 3.6, 0, 17, 23), ("ped-nonla", 10.6, 3.6, 0, 17, 23), ("ped-be", 7.4, 7.3, 1, 17, 21), ("ped-nhoc", 10.6, 7.3, 1, 17, 21)])
    k.p("tr:Campfire_Marshmallow_1", 9.8, 5.7).p("tr:Backpack_5", 12.6, 8.2, 5).p("tr:Cut_Wood_2", 13.0, 3.4, 10).p("tr:Sleeping_Bag_2", 5.2, 8.3); den_bao(k, 11.0, 11.4); den_bao(k, 15.6, 12.4)

    # (1,1) khu sinh hoạt: xích đu, dây phơi, bếp
    k = B[1, 1]; rung(k, 1, 1.6, 3.4, 9, 3, r); rung(k, 14.6, 1.6, 17, 9.6, 4, r)
    c.add("xich-du", anim("Park_Swing_1.png", 48), 6); k.p("xich-du", 6.0, 4.4, (40, 8)); k.p("vi:Villa_Yard_Toy_Rocking_4", 9.2, 4.2, 10)
    phoi(k, 0, 12.0, 3.4); phoi(k, 1, 12.0, 5.2)
    k.p("tr:Table_6", 6.4, 8.0, 10).p("tr:Chair_10", 4.4, 8.1, 5).p("tr:Chair_12", 8.6, 8.1, 5, flip=True).p("tr:Barbecue_1", 10.4, 7.8, 6).p("tp:Barrel_1", 12.8, 8.2, 6).p("tp:Barrel_2", 13.7, 8.4, 6); den_bao(k, 11.6, 9.4); den_bao(k, 3.4, 9.6)
    dem(k, [("ped-nonla", 10.4, 7.0, 0, 17, 20), ("ped-be", 7.6, 5.2, 3, 17, 20), ("ped-girl", 6.4, 7.0, 0, 17, 21), ("ped-uncle", 4.0, 5.0, 2, 17, 20)])

    # (2,1) bãi cỏ nằm ngắm sao
    k = B[2, 1]; rung(k, 1, 1.6, 3.2, 8, 3, r); rung(k, 15, 1.6, 17, 11, 4, r)
    for x, y, t in ((5.4, 4.4, 1), (7.2, 4.6, 3), (10.8, 4.4, 4), (12.6, 4.8, 5)):
        k.p(f"tr:Sleeping_Bag_{t}", x, y)
    k.p("tr:Armchair_5", 6.0, 8.0, (12, 14)).p("tr:Armchair_3", 7.6, 8.0, (12, 14)).p("tr:Binoculars_1", 9.2, 5.6, 5).p("tr:Tiny_Table_3", 9.0, 7.7, 6).p("tr:Armchair_7", 11.2, 8.0, (12, 14))
    k.hoa(4.6, 6.4, 4, 1.2, .5).hoa(12.8, 6.8, 4, 1.4, .6).hoa(9.2, 2.6, 5, 3.4, .5); den_bao(k, 9.2, 9.4, goc=False); den_bao(k, 3.6, 11.6)
    dem(k, [("ped-girl", 9.8, 6.1, 1, 17, 24), ("ped-man", 8.4, 6.2, 1, 17, 24), ("ped-be", 13.4, 7.6, 1, 17, 21)]); buom(k, 8, 3, 90, 40, 1); buom(k, 4, 7, 60, 30, 5)

    # (3,1) rừng sâu, cây cổ thụ, vòng nấm
    k = B[3, 1]; k.p("tr:Tree_157", 9.0, 5.6, (26, 10)); rung(k, 1, 1.6, 17, 10.2, 18, r, ne=[(9, 5, 3.4, 2.9), (9, 8.4, 2.6, 1.4)])
    for i in range(8):
        a = i * math.pi / 4; k.g(f"tr:Mushrooms_{1 + i % 6}", 9 + 1.9 * math.cos(a), 8.2 + .95 * math.sin(a))
    den_bao(k, 9.0, 8.3, goc=False); k.p("tr:Moss_2", 6.6, 6.0).p("tr:Rock_3", 11.6, 6.2, 7).p("tr:Sign_3", 5.0, 10.4, 4); k.p("tr:Tire_1", 2.4, 12.4, 6).p("tr:Cut_Wood_3", 2.6, 14.6, 10)
    dem(k, [("ped-girl", 9.8, 6.6, 0, 17, 21)]); k.p("xe:Car_Down_12", 15.6, 16.2, (30, 40))

    # (0,2) bãi trại chính: hồ, lửa trại, ga đều do game dựng; ở đây chỉ lối đất với cây quanh rìa
    k = B[0, 2]; k.dat(1, 8, 17, 10); k.dat(8, 10, 10, 17)
    for x, y, t in ((1.6, 1.9, "tr:Tree_212"), (15.9, 1.8, "tr:Tree_236"), (3.0, 1.5, "tr:Tree_195"), (14.6, 1.4, "tr:Tree_207"), (15.8, 8.0, "tr:Tree_218")):
        k.p(t, x, y, (12, 6))
    k.hoa(2.6, 12.0, 2, .6, .3).hoa(6.8, 11.4, 2, .5, .3); den_bao(k, 7.3, 11.0); den_bao(k, 10.7, 10.9); den_bao(k, 7.2, 7.6, goc=False)

    # (1,2) vườn thả đèn trời
    k = B[1, 2]; rung(k, 1, 1.6, 3.6, 12, 5, r); rung(k, 14.6, 1.6, 17, 13, 5, r)
    treo_den(k, 4.4, 13.6, 3.4, 0); treo_den(k, 4.4, 9.0, 6.6, 1); treo_den(k, 9.0, 13.6, 6.6, 2, cot=False); k.p("cot-go", 13.6, 6.6, 5)
    k.p("tr:Benched_Table_4", 6.6, 9.4, 14).p("tr:Table_7", 11.2, 9.4, 10); X, Y = k.P(10.6, 9.4); c.put("tr:Lantern_4", X, Y - 9, so=10); X, Y = k.P(11.8, 9.4); c.put("tr:Lantern_2", X, Y - 9, so=10); c.light(*k.P(11.2, 8.9), 34)
    dem(k, [("ped-girl", 10.4, 8.4, 0, 17, 24), ("ped-nonla", 12.0, 8.4, 0, 17, 23), ("ped-be", 7.0, 5.2, 1, 17, 22), ("ped-nhoc", 8.2, 5.5, 1, 17, 22), ("ped-man", 11.4, 5.4, 1, 17, 24), ("ped-uncle", 5.2, 9.2, 2, 17, 22)])

    # (2,2) tụi nhỏ chơi lồng đèn dưới gốc cây to
    k = B[2, 2]; k.p("tr:Tree_97", 5.0, 6.8, (18, 8)).p("tr:Tree_73", 13.6, 5.2, (18, 8)); rung(k, 1, 1.6, 17, 10.4, 9, r, ne=[(9, 6.4, 4.6, 3.4)])
    treo_den(k, 6.4, 12.0, 4.4, 2); lua(k, 9.2, 7.4, r=46); k.p("tr:Cut_Wood_Bench_1", 7.2, 7.4, 7).p("tr:Cut_Wood_Bench_2", 11.2, 7.4, 7).p("tr:Stump_1", 8.4, 9.0, 7).p("tr:Apples_2", 6.0, 8.8)
    dem(k, [("ped-be", 7.2, 7.5, 2, 17, 22), ("ped-nhoc", 11.2, 7.5, 3, 17, 22), ("ped-be", 10.2, 9.0, 1, 17, 21), ("ped-uncle", 8.4, 5.9, 0, 17, 23)]); den_bao(k, 15.4, 14.6); k.p("xe:Car_Down_21", 2.4, 16.2, (30, 40))

    # (3,2) cây xăng, dãy lều bên dưới
    k = B[3, 2]; k.lat(NHUA, 4, 1, 14, 9); k.fill(c.lawn, 4, 0, 14, 9, False)
    k.p("tr:Tree_212", 2.2, 3.4, (12, 6)).p("tr:Tree_194", 15.6, 2.8, (12, 6)).p("tr:Tree_207", 16.0, 6.4, (12, 6)).p("tr:Tree_188", 2.0, 7.8, (12, 6)).p("tr:Tree_231", 3.2, 5.6, (12, 6))
    k.p("xe:Gas_Station_Price_Signboard_1", 5.0, 8.4, (12, 6)).p("tr:Tire_1", 13.0, 2.6, 6).p("tr:Tire_2", 13.0, 3.5, 6).p("tp:Barrel_1", 12.6, 8.4, 6); den_bao(k, 14.9, 9.2)
    lua(k, 8.6, 12.0, r=44); k.p("tr:Chair_13", 7.0, 12.3, 5, flip=True).p("tr:Chair_14", 10.2, 12.3, 5).p("tr:Backpack_11", 11.6, 11.9, 4).p("tr:Cut_Wood_1", 5.6, 11.8, 6); dem(k, [("ped-man", 7.0, 12.4, 2, 17, 23), ("ped-girl", 10.2, 12.4, 3, 17, 23)]); den_bao(k, 14.6, 12.4)

    # ven đường: đá, cỏ hoa, đèn bão, biển gỗ
    for bx, by, pk in c.blocks:
        k = B[bx, by]
        for lx, ly in ((.55, 4.6), (.55, 11.6), (17.5, 6.4), (17.5, 13.4), (5.2, .95), (12.6, .95), (3.4, 17.75), (14.4, 17.75)):
            x, y = k.P(lx, ly)
            if any(abs(a - x) < 26 and abs(b - y) < 26 for a, b in [(q[1], q[2]) for q in c.stops] + [(l[9], l[10]) for l in c.lots]) or not c.lawn[int(y // 16) - (1 if y % 16 < 3 else 0)][int(x // 16) + S7]:
                continue
            u = r.random()
            if u < .5:
                c.put("tr:Lantern_4", x, y); c.light(x, y - 7, 34)
            elif u < .75:
                k.g(f"tr:Rock_{r.choice([1, 5, 6, 7, 9])}", lx, ly)
            else:
                k.g(f"vi:Villa_Yard_Flowers_{r.randrange(4, 10)}", lx, ly)
    bo_ho(c, -1, 71); bo_ho(c, 1, 76)
    ghe_xuong(c, -1, 330); ghe_xuong(c, 1, 560, "Boat_1_up_1_16x16.png"); ghe_neo(c, 1, 250, True, "do"); ghe_neo(c, -1, 860, False, "xanh", [("tr:Fish_Bucket_1", 0, 32)])


# ---------------------------------------------------------------- 7. Phố Noel (Noel Sài Gòn: không tuyết, đèn giăng khắp xóm)
NOEL_AN = Path("F:/moderninteriors-win/3_Animated_objects/16x16/spritesheets")
NOEL_TO = Path("F:/moderninteriors-win/1_Interiors/16x16/Theme_Sorter/15_Christmas_16x16.png")


BONG = {"vang": ((255, 214, 92), (255, 246, 190)), "do": ((236, 84, 78), (255, 176, 150)), "xanh": ((92, 190, 236), (206, 240, 255)), "la": ((112, 208, 112), (214, 250, 190))}


def _bong():
    """bóng đèn dây 3x4 px (vẽ bằng mã, màu lấy theo lớp đèn cây thông LimeZu): đui tối ở trên, một chấm sáng"""
    if "bong-noel" not in Q._pic:
        ra = {}
        for m, (a, b) in BONG.items():
            q = Image.new("RGBA", (3, 4)); q.putpixel((1, 0), (58, 58, 80, 255))
            for y in (1, 2):
                for x in range(3):
                    q.putpixel((x, y), a + (255,))
            q.putpixel((1, 3), a + (255,)); q.putpixel((0, 1), b + (255,)); ra[m] = q
        Q._pic["bong-noel"] = ra
    return Q._pic["bong-noel"]


def day_noel(c, w, vong=7, cao=34, i=0):
    """dây đèn Noel giăng giữa hai cột, bóng chớp luân phiên. Hình chừa trống phía dưới để xếp theo chân cột"""
    n = f"daynoel{w}-{i}"
    if n in c.sp:
        return n
    b = _bong(); ten = ("vang", "do", "xanh", "la"); fr = []; m = max(3, w // 9); y = lambda x: 1 + vong * (1 - (2 * x / (w - 1) - 1) ** 2)
    for f in range(4):
        im = Image.new("RGBA", (w, cao + 8))
        for x in range(w):
            im.putpixel((x, int(y(x))), (58, 58, 80, 255))
        for j in range(m):
            x = (j + .5) * w / m; q = b[ten[(j + i) % len(ten)]]
            if (j + f // 2) % 2:
                a = np.asarray(q).astype(int).copy(); a[..., :3] = a[..., :3] * 6 // 10; q = Image.fromarray(a.astype(np.uint8))
            im.alpha_composite(q, (max(0, min(w - q.width, int(x - q.width / 2))), int(y(x))))
        fr.append(im)
    c.add(n, fr, 3); return n


def giang_den(c, cot, dx=(56, 96), doc=(110, 190), cao=34):
    """nối đèn giữa các cột cùng hàng: băng ngang đường (dx) và dọc vỉa hè (doc)"""
    ds = sorted({(d[1], d[2]) for d in c.do if d[0] == cot}); n = 0; h = pic(cot).height
    for i, (x, y) in enumerate(ds):
        q = sorted((a - x, a, b) for a, b in ds if a > x and abs(b - y) <= 4)
        if not q:
            continue
        d, a, b = q[0]
        if not (dx[0] <= d <= dx[1] or doc[0] <= d <= doc[1]) or not 0 <= x or a > c.W * 16:
            continue
        t = day_noel(c, int(d), 6 if d < 100 else 9, h - 8, n % 3); c.put(t, (x + a) / 2, max(y, b), so=1); m = max(2, int(d // 40)); n += 1
        for j in range(m):
            c.light(x + (j + .5) * d / m, y - h + 16, 24)
    return n


def thong_den(c, i=0, to=True):
    """thông LimeZu đeo bóng đèn, đầu cây có sao (lớp đèn với sao cũng của LimeZu, bộ Christmas)"""
    g = (("tr:Tree_206", "tr:Tree_212", "tr:Tree_236") if to else ("tr:Tree_182", "tr:Tree_194", "tr:Tree_185"))[i % 3]; n = f"thongden{int(to)}{i % 3}"
    if n in c.sp:
        return n
    im = pic(g); sheet = Image.open(NOEL_TO).convert("RGBA"); sao = sheet.crop((0, 96, 32, 112)); sao = sao.crop(sao.getbbox()); den = Image.open(NOEL_AN / "animated_Christmas_tree_lights.png").convert("RGBA"); fr = []
    al = np.asarray(im)[..., 3] > 200; top = np.where(al.any(1))[0].min()
    for f in range(6):
        q = Image.new("RGBA", (im.width, im.height + 6)); q.alpha_composite(im, (0, 6)); lop = Image.new("RGBA", q.size); d = den.crop((f * 32, 0, f * 32 + 32, 48)); d = d.crop(d.getbbox() or (0, 0, 32, 48))
        ys = (9, 24) if to else (8,)
        for v in ys:
            lop.alpha_composite(d, ((im.width - d.width) // 2, 6 + v)) if v + d.height + 6 <= q.height + 2 else None
        a = np.asarray(lop).copy(); m = np.zeros(a.shape[:2], bool); m[6:] = al; m[-8:] = False; e = m.copy()
        for _ in range(2):
            e &= np.roll(e, 1, 1) & np.roll(e, -1, 1)
        a[~e] = 0; q.alpha_composite(Image.fromarray(a)); q.alpha_composite(sao, ((im.width - sao.width) // 2, max(0, 6 + top - sao.height // 2))); fr.append(q)
    c.add(n, fr, 5); return n


def cay_den(k, x, y, i=0, to=True):
    k.p(thong_den(k.c, i, to), x, y, (12, 6)); X, Y = k.P(x, y); k.c.light(X, Y - 26, 30); k.c.light(X, Y - 4, 34)


def cot_sao(k, x, y):
    """cột treo đèn ông sao"""
    c = k.c
    if "cot-sao" not in c.sp:
        cot = cot_go(); sao = pic("f:props/room2-den-ong-sao"); im = Image.new("RGBA", (sao.width + 4, cot.height + 8)); im.alpha_composite(cot, ((im.width - cot.width) // 2, im.height - cot.height)); im.alpha_composite(sao, (2, 0)); c.add("cot-sao", im)
    k.p("cot-sao", x, y, 5); X, Y = k.P(x, y); c.light(X, Y - 28, 26); c.light(X, Y - 4, 30)


def pho_noel(c):
    r = random.Random(77); bs = {(bx, by): Khoi(c, bx, by) for bx, by, pk in c.blocks}; m8 = lambda n: f"f:props/m8/{n}"
    for i, l in enumerate(c.lots):
        if l[0].startswith("town-home-"):
            m = ("kem", "bacha", "dao")[i % 3]; ten = V.doi_mai(f"m8-lau-{i}", l[0], 65, V.SANG[m], giua=(16, 14, 17)[i % 3], noc=(10, 7, 1)[i % 3]); c.vo.append([i, ten]); c.shells[i] = ten
    ds = lambda k, q: [nguoi_dung(k, *a) for a in q]

    def san(k, kieu, x0, x1):
        """vườn hai bên nhà: hàng rào hay giậu, cây thông đèn, bụi, quà. x0, x1: cột đầu và cột cuối của nhà"""
        k.co()
        if kieu == "rao":
            k.rao(1, 1, 17, 17, "trang", "TLR")
        elif kieu == "sat":
            k.rao(1, 1, 17, 17, "sat", "TLR")
        else:
            k.giau(1, 17, 1, hoa=True); k.giaud(1, 2, 16, hoa=False); k.giaud(16, 2, 16)

    # hai nhà mái xéo phố trên, nhà mái xéo góc trái, nhà mái xéo góc phải
    for (bx, by), kieu in (((0, 0), "giau"), ((1, 0), "rao"), ((3, 0), "giau"), ((0, 1), "rao")):
        k = bs[bx, by]; san(k, kieu, 3, 13); i = bx + by * 2
        cay_den(k, 15.0, 5.6, i); cay_den(k, 15.2, 10.2, i + 1, False); cay_den(k, 2.6, 16.2, i + 2, False)
        k.p(m8("gifts-1"), 14.8, 11.6, 6).p(m8("deer-1"), 15.2, 7.4, 4).p("vu:Bush_18", 14.9, 13.8, 8).p(m8("gifts-2"), 14.6, 16.4, 6).p("vu:Bush_20", 4.4, 3.6, 8); cot_sao(k, 2.6, 12.6)
        k.hoa(4.0, 2.9, 3, 1.6, .3).hoa(15.0, 15.0, 2, .4, .3)
    ds(bs[0, 0], [("ped-be", 14.0, 7.8, 2, 16, 21)]); ds(bs[3, 0], [("ped-nhoc", 14.1, 12.2, 2, 16, 21), ("ped-girl", 15.4, 12.6, 3, 17, 22)]); ds(bs[0, 1], [("ped-girl", 14.2, 8.0, 2, 17, 22)])

    # nhà thờ: vườn thông đèn phía sau, hai sân đá trước: ca đoàn nhí bên trái, ghế ngồi nghe bên phải
    k = bs[2, 0]; k.co(); k.lat(STONE, 1, 12, 6, 17); k.lat(STONE, 12, 12, 17, 17); k.giau(1, 17, 1, hoa=True)
    for i, (x, y, to) in enumerate(((9.0, 4.4, 1), (5.4, 5.0, 1), (12.6, 5.0, 1), (2.6, 6.6, 1), (15.4, 6.6, 1), (4.6, 9.4, 0), (13.4, 9.4, 0), (7.2, 6.6, 0), (10.8, 6.6, 0))):
        cay_den(k, x, y, i, bool(to))
    k.p("vu:Statue_Putto_1", 2.0, 11.4, 8).p("vu:Statue_Putto_1", 16.0, 11.4, 8, flip=True).p("tp:Bench_2", 14.4, 14.4, 8).p("tp:Bench_2", 14.4, 16.0, 8); cot_sao(k, 1.6, 16.6); cot_sao(k, 16.5, 16.6); cot_sao(k, 5.5, 12.9); cot_sao(k, 12.5, 12.9)
    k.hoa(9.0, 6.4, 3, 1.0, .3).hoa(3.8, 8.0, 2, .8, .3).hoa(14.4, 8.0, 2, .8, .3)
    for i, x in enumerate((2.6, 3.5, 4.4)):
        k.p(m8("candle"), x, 15.35); c.light(*k.P(x, 15.0), 16)
    ds(k, [("ped-be", 2.6, 14.6, 0, 17, 21), ("ped-nhoc", 3.5, 14.7, 0, 17, 21), ("ped-be", 4.4, 14.6, 0, 17, 21), ("ped-uncle", 3.5, 16.2, 1, 17, 21), ("ped-nonla", 14.0, 14.5, 0, 16, 22), ("ped-girl", 14.9, 16.1, 0, 16, 22), ("ped-man", 13.2, 16.4, 3, 17, 21)])

    # quảng trường: game dựng cây thông, ông Noel; ở đây lát nền, giậu viền
    k = bs[1, 1]; k.co(); k.lat(LAT_BE, 8, 1, 10, 17); k.lat(LAT_BE, 1, 8, 17, 10); k.lat(LAT_BE, 6, 6, 12, 12)
    k.giau(1, 8, 1, chan=False); k.giau(10, 17, 1, chan=False); k.hoa(3.0, 7.0, 3, 1.2, .4).hoa(14.8, 11.0, 2, .8, .3).hoa(13.4, 7.2, 3, 1.2, .3)
    cot_sao(k, 1.7, 10.9); cot_sao(k, 16.3, 7.4)

    # nhà gỗ mái cam, mái xanh
    for (bx, by), i in (((2, 1), 0), ((3, 1), 1), ((1, 2), 2)):
        k = bs[bx, by]; k.co(); k.rao(1, 1, 17, 17, "go" if i != 1 else "trang", "TLR")
        cay_den(k, 2.6, 7.6, i); cay_den(k, 14.9, 6.0, i + 1); cay_den(k, 15.2, 14.8, i, False); cot_sao(k, 2.4, 12.4); k.p("vu:Bush_18", 14.8, 9.4, 8).p("vu:Bush_19", 2.6, 15.4, 8).p(m8("gifts-2"), 14.4, 16.2, 6).p(m8("deer-2"), 14.4, 11.4, 4).p(m8("deer-1"), 15.6, 11.6, 4)
        k.hoa(8.0, 2.9, 5, 4.0, .4).hoa(2.8, 9.6, 2, .6, .3)
    ds(bs[2, 1], [("ped-be", 13.7, 7.4, 0, 16, 21), ("ped-uncle", 13.6, 12.4, 2, 16, 22)]); ds(bs[1, 2], [("ped-nhoc", 13.7, 7.6, 0, 16, 21)])

    # quán cacao: chợ Giáng Sinh
    k = bs[0, 2]; k.lat(LAT_BE, 1, 1, 17, 17); k.fill(c.lawn, 1, 9, 5, 17); k.fill(c.lawn, 13, 9, 17, 17)
    treo_den(k, 1.8, 7.0, 2.4, 0); treo_den(k, 11.0, 16.2, 2.4, 1)
    k.p("xe:Street_Food_Cart_2", 3.4, 4.4, (40, 12)).p("xe:Fruit_Flowers_Cart_3", 14.4, 4.6, (40, 12)).p("xe:Street_Food_Cart_6", 9.0, 3.6, (40, 12))
    for x, y, t in ((3.2, 7.4, 5), (7.0, 6.6, 7), (11.4, 6.8, 3), (14.8, 7.6, 5)):
        k.p(f"xe:Street_Food_Table_{t}", x, y, 6).p("xe:Street_Food_Chair_1", x - .9, y + .4).p("xe:Street_Food_Chair_1", x + .9, y + .4)
    cay_den(k, 5.4, 10.8, 0); cay_den(k, 13.0, 11.4, 1); cay_den(k, 2.4, 15.2, 2, False); cay_den(k, 15.6, 15.4, 1, False); k.p("tp:Bench_1", 3.6, 12.6, 7).p("tp:Bench_1", 14.8, 13.4, 7); cot_sao(k, 4.6, 16.2); cot_sao(k, 13.2, 16.2)
    ds(k, [("ped-nonla", 3.4, 3.6, 0, 16, 23), ("ped-uncle", 9.0, 2.8, 0, 16, 23), ("ped-nonla", 14.4, 3.6, 0, 16, 22), ("ped-girl", 2.2, 7.3, 2, 17, 22), ("ped-man", 4.2, 7.3, 3, 17, 22), ("ped-be", 6.0, 6.6, 2, 17, 21), ("ped-uncle", 12.4, 6.8, 3, 17, 22), ("ped-girl", 9.4, 5.0, 1, 17, 21)])

    # tiệm gói quà: sân đồ chơi, núi quà
    k = bs[2, 2]; k.co(); k.lat(LAT_BE, 5, 2, 13, 8); k.giau(1, 17, 1, hoa=True)
    cay_den(k, 9.0, 5.2, 1); cay_den(k, 6.4, 3.8, 0, False); cay_den(k, 11.6, 3.8, 2, False)
    for x, y, t in ((7.4, 5.6, "gifts-1"), (10.6, 5.6, "gifts-2"), (8.2, 6.2, "gift-1"), (9.0, 6.4, "gift-3"), (9.8, 6.2, "gift-4"), (6.4, 6.4, "gifts-2"), (11.6, 6.4, "gifts-1")):
        k.p(m8(t), x, y, 6)
    c.add("hop-lo-xo", anim_noel("animated_Christmas_jack_in_the_box.png", 16), 6); c.add("vong-xoay", anim_noel("animated_Christmas_carousel.png", 16), 8); k.p("hop-lo-xo", 6.0, 7.7, 6).p("vong-xoay", 12.0, 7.7, 6)
    for i, x in enumerate((3.0, 15.0)):
        cay_den(k, x, 7.4, i); cay_den(k, x, 12.6, i + 1, False); cot_sao(k, x - .8 + 1.6 * i, 15.8); k.p(f"f:props/m8/nut-{1 + i * 3}", 5.4 + 7.2 * i, 16.6, 6, flip=bool(i)); k.p("vu:Bush_18", x, 14.6, 8)
    ds(k, [("ped-be", 7.2, 7.6, 2, 16, 21), ("ped-nhoc", 10.8, 7.7, 3, 16, 21), ("ped-be", 13.4, 9.6, 1, 16, 21), ("ped-girl", 4.6, 9.4, 2, 17, 22)])

    # cây xăng với ba tiệm
    k = bs[3, 2]; c.paving(LAT_XAM, 3, 2, 1, 9, 17, 17); c.paving(NHUA, 3, 2, 1, 1, 17, 9); k.p("xe:Gas_Station_Price_Signboard_1", 3.0, 8.4, (12, 6)).p("tp:Flower_Bush_4", 15.2, 8.7, 6); cay_den(k, 15.4, 3.8, 0, False); cay_den(k, 15.4, 6.4, 1, False); cot_sao(k, 12.8, 8.6)
    truoc_nha(c, r, bo=("town-house", "town-chapel", "town-cafe"))
    Q.den_duong(c, "tp:Street_Lamp_5", doc=(4.4, 9.2, 14.2)); giang_den(c, "tp:Street_Lamp_5", doc=(90, 190))
    for side, seed in ((-1, 81), (1, 88)):
        Q.bo_song(c, side, seed); Q.bay_song(c, side, seed, ["tr:Tree_206", "tr:Tree_212", "tr:Tree_145", "tr:Tree_236", "tp:Tree_11", "tr:Tree_230"])
        n0, f0, X, _ = c._song[side]
        for y in range(90, c.PH - 20, 128):
            c.put(thong_den(c, y // 128, False), X(1.4), y); c.light(X(1.4), y - 22, 28)
    ghe_xuong(c, -1, 330); ghe_xuong(c, 1, 620, "Boat_1_up_1_16x16.png")


def anim_noel(f, fw):
    im = Image.open(NOEL_AN / f).convert("RGBA"); fr = [im.crop((i * fw, 0, i * fw + fw, im.height)) for i in range(im.width // fw)]; bb = [q.getbbox() for q in fr if q.getbbox()]
    b = (min(q[0] for q in bb), min(q[1] for q in bb), max(q[2] for q in bb), max(q[3] for q in bb)); return [q.crop(b) for q in fr]


# ---------------------------------------------------------------- 5. Đồi Sương Mù (khu nhà cổ, nghĩa trang rào sắt, vườn bí)
HALO = Path("F:/moderninteriors-win/1_Interiors/16x16/Theme_Sorter/11_Halloween_16x16.png")
KHO = [f"tr:Tree_Dead_{i}" for i in range(13, 25)]                                       # cây khô nâu sẫm
KHO_NHO = ["ma:Medium_Tree_1", "ma:Medium_Tree_2", "ma:Medium_Tree_3", "tr:Tree_Dead_27", "tr:Tree_Dead_28"]
THONG_K = [f"tr:Tree_{i}" for i in (200, 201, 203, 204, 205, 242, 244, 245, 247, 251)]   # thông úa
CUM_MA = [(KHO, 4), (KHO_NHO, 4), (THONG_K, 5)]
BIA = [f"ma:Small_Grey_Tombstone_{i}" for i in range(2, 7)] + [f"ma:Small_Brown_Tombstone_{i}" for i in range(1, 7)] + ["ma:Marble_Grey_Tombstone_1", "ma:Marble_Grey_Tombstone_2", "ma:Black_Cross_3", "ma:Black_Cross_4", "ma:Long_Tombstone_1", "ma:Long_Tombstone_2"]


def halo(c, ten, x0, y0, x1, y1, f=None, fw=0, fps=0):
    """hình trong bộ Halloween của LimeZu (đồ trong nhà): bóng đổ màu sàn đổi thành bóng mờ cho đặt ngoài cỏ"""
    if ten in c.sp:
        return ten
    im = Image.open(HALO if f is None else NOEL_AN / f).convert("RGBA"); fr = [im.crop((x0, y0, x1, y1))] if not fw else [im.crop((i * fw, 0, i * fw + fw, im.height)) for i in range(im.width // fw)]; ra = []
    for q in fr:
        a = np.asarray(q).copy(); a[(a[..., :3] == (167, 151, 150)).all(-1)] = (30, 38, 50, 80); ra.append(Image.fromarray(a))
    bb = [q.getbbox() for q in ra]; b = (min(q[0] for q in bb), min(q[1] for q in bb), max(q[2] for q in bb), max(q[3] for q in bb)); ra = [q.crop(b) for q in ra]
    c.add(ten, ra if fw else ra[0], fps) if fw else c.add(ten, ra[0]); return ten


def bi(k, x, y, i=0, sang=False, chan=None):
    """trái bí ngô; sang: khoét mặt, có đèn"""
    c = k.c; i %= 6
    if sang:
        n = "bi-sang"
        if n not in c.sp:
            halo(c, n, 0, 0, 0, 0, "animated_glowing_pumpkin.png", 16, 5)
        k.p(n, x, y, chan); X, Y = k.P(x, y); c.light(X, Y - 5, 24)
    else:
        n = halo(c, f"bi-{i}", 64 + i * 16, 0, 80 + i * 16, 32); k.p(n, x, y, chan)


def nen_ma(k, x, y, r=18):
    """cụm nến trắng trên đất"""
    halo(k.c, "nen", 0, 0, 0, 0, "animated_candle.png", 16, 5); k.p("nen", x, y); X, Y = k.P(x, y); k.c.light(X, Y - 6, r)


def ma_len(k, x, y, i=2, h0=19, h1=4):
    """ma bốc lên khỏi mộ (tờ Graveyard_Ghosts của LimeZu), chỉ có ban đêm"""
    c = k.c; n = f"malen{i}"; fw = {1: 16, 2: 32, 3: 32, 4: 64}[i]
    if n + "-di" not in c.sp:
        fr = anim(f"Graveyard_Ghosts_{i}_16x16.png", fw); trong = Image.new("RGBA", fr[0].size); m = max(2, min(9, 1020 // fr[0].width - len(fr))); fr = [trong] * (m - m // 2) + fr + [trong] * (m // 2); c.add(n + "-di", fr); c.add(n + "-dung", fr)
    X, Y = k.P(x, y); c.mob(n, X, Y, 1, 1, 1, 0, h0, h1)


def qua(k, x, y, w=60, h=24, n=1):
    """quạ nhảy lò cò, bay chuyền"""
    c = k.c
    if "qua-dung" not in c.sp:
        a = Image.open(Q.AN / "Crow_idle_16x16.png").convert("RGBA"); c.add("qua-dung", [a.crop((i * 32, 0, i * 32 + 32, 32)) for i in range(6)]); b = Image.open(Q.AN / "Crow_Flap_Right_16x16.png").convert("RGBA"); c.add("qua-di", [b.crop((i * 32, 0, i * 32 + 32, 32)) for i in range(b.width // 32)])
    for _ in range(n):
        c.mob("qua", *k.P(x, y), w, h, 34, 0, 5, 19)


def bu_nhin(c):
    """bù nhìn đầu bí: thập gỗ + trái bí + nón phù thuỷ, đều cắt từ LimeZu"""
    if "bu-nhin" not in c.sp:
        halo(c, "bi-4", 128, 0, 144, 32); halo(c, "non-pt", 208, 168, 224, 190); t = pic("ma:Wood_Large_Cross_2"); b = c.sp["bi-1"][0][0] if "bi-1" in c.sp else c.sp[halo(c, "bi-1", 80, 0, 96, 32)][0][0]; n = c.sp["non-pt"][0][0]
        im = Image.new("RGBA", (max(t.width, b.width, n.width) + 4, t.height + 16)); m = im.width // 2
        im.alpha_composite(t, (m - t.width // 2, im.height - t.height)); im.alpha_composite(b, (m - b.width // 2, im.height - t.height - 5)); im.alpha_composite(n, (m - n.width // 2, max(0, im.height - t.height - 5 - n.height + 5))); im = im.crop(im.getbbox()); c.add("bu-nhin", im)
    return "bu-nhin"


def day_ma(k, x0, x1, y, h=30):
    """dây cờ Halloween của LimeZu (dơi, ma, bí) giăng giữa hai cột gỗ"""
    c = k.c; c.add("cot-go", cot_go()); w = int((x1 - x0) * 16); n = f"dayma{w}"
    if n not in c.sp:
        o = Image.open(HALO).convert("RGBA").crop((16, 0, 64, 24)); o = o.crop((0, o.getbbox()[1], 48, 24)); im = Image.new("RGBA", (w, o.height + 18))
        for x in range(0, w, 48):
            im.alpha_composite(o.crop((0, 0, min(48, w - x), o.height)), (x, 0))
        c.add(n, im)
    k.p("cot-go", x0, y, 5).p("cot-go", x1, y, 5); X, Y = k.P((x0 + x1) / 2, y); c.put(n, X, Y + 2, so=3)


def mo(k, x, y, r, den=.25):
    """một ngôi mộ: bia, gò đất hay hoa, thỉnh thoảng có nến"""
    k.p(r.choice(BIA), x, y, 9); u = r.random()
    if u < den:
        nen_ma(k, x + .75, y + .25)
    elif u < den + .2:
        k.g("ma:Pile_Of_Dirt", x, y + 1.25)
    elif u < den + .45:
        k.g(r.choice(["ma:White_Group_Flowers", "ma:Red_Group_Flowers", "ma:Grass_Tufts", "ma:Red_Mushrooms", "ma:Brown_3_Mushrooms"]), x + r.uniform(-.2, .2), y + 1.1)


def doi_suong_mu(c):
    r = random.Random(53); c.nen_dat("xam", 9); c.an = set(range(len(c.trees)))
    B = {(bx, by): Khoi(c, bx, by, clear=False) for bx, by, pk in c.blocks}
    dem = lambda k, ds: [nguoi_dung(k, *q) for q in ds]
    MA = "ped-ghost"; MX = "ped-ghostg"; NB = "ped-pumpkin"
    bon = lambda k, ds: [k.p(t, x, y, (18, 8) if "Big_Tree" in t else (12, 6)) for x, y, t in ds]

    # (0,0) nhà có cái xích đu tự đung đưa
    k = B[0, 0]; k.rao(1, 1, 17, 17, "sat", "TLR"); k.rao(1, 16, 5, 17, "sat", "D"); k.rao(12, 16, 17, 17, "sat", "D")
    c.add("xich-du", anim("Park_Swing_1.png", 48), 4); k.p("xich-du", 3.5, 8.4, (40, 8)); dem(k, [(MA, 4.6, 9.6, 0, 19, 24)])
    bon(k, [(3.2, 4.6, "ma:Big_Tree_"), (14.7, 5.2, KHO[2]), (13.2, 3.0, THONG_K[6]), (15.4, 8.8, KHO_NHO[0]), (3.0, 13.6, KHO_NHO[2])])
    k.p("tp:Bench_7", 14.4, 11.6, 7).p("vu:Statue_Putto_6", 15.4, 15.0, 8).g("ma:Red_Group_Flowers", 13.4, 13.6).g("ma:Red_Mushrooms", 2.4, 10.8).g("ma:Red_Group_Flowers", 4.6, 11.8); bi(k, 13.0, 15.7, 0, True); qua(k, 12.6, 9.6, 30, 30); nen_ma(k, 14.4, 15.2)

    # (1,0) toà nhà ma: hai bên bia mộ, tượng thiên thần, bí đèn
    k = B[1, 0]; k.rao(1, 1, 17, 17, "sat", "TLR"); bon(k, [(1.9, 5.4, "ma:Big_Tree_Pumpkins_"), (15.9, 4.2, KHO[5]), (15.9, 9.6, KHO_NHO[1])])
    for x, y, t in ((2.4, 9.8, 0), (2.4, 12.2, 11), (2.4, 14.4, 7), (15.6, 12.4, 3), (15.6, 14.6, 13)):
        k.p(BIA[t], x, y, 9)
    nen_ma(k, 2.9, 12.6); nen_ma(k, 15.2, 14.9); bi(k, 2.2, 16.6, 1, True); bi(k, 15.8, 16.6, 1, True); ma_len(k, 2.6, 11.2, 3); ma_len(k, 15.5, 13.4, 2, 20, 4)

    # (2,0) dinh thự: hàng cây úa sau mái
    k = B[2, 0]; bon(k, [(x, y, t) for x, y, t in ((2.0, 2.8, THONG_K[5]), (4.4, 2.3, KHO[1]), (7.2, 2.7, THONG_K[0]), (9.8, 2.2, THONG_K[7]), (12.6, 2.7, KHO[7]), (15.4, 2.4, THONG_K[3]))])

    # (3,0) tiệm bí ngô: ruộng bí sau tiệm, bù nhìn, dây cờ
    k = B[3, 0]; k.rao(1, 1, 17, 8, "go", "TLR"); k.fill(c.soil, 3, 3, 15, 4); k.fill(c.soil, 3, 5, 15, 6); k.fill(c.soil, 3, 7, 12, 8)
    for j, (yy, xs) in enumerate(((3.85, range(3, 15)), (5.85, range(3, 15)), (7.85, range(3, 12)))):
        for i, x in enumerate(xs):
            u = r.random()
            if u < .62:
                k.p(f"f:props/song21/crop-kho-qua-{0 if u < .3 else 1}", x + .5, yy - .1)
            if u > .3:
                bi(k, x + .5 + r.uniform(-.1, .1), yy + .12, r.randrange(4) if u < .86 else 4 + r.randrange(2))
    k.p(bu_nhin(c), 9.0, 5.0, 6).p(bu_nhin(c), 4.4, 7.0, 6); day_ma(k, 2.6, 8.6, 2.2); day_ma(k, 9.4, 15.4, 2.2); bi(k, 13.2, 7.7, 0, True); bi(k, 14.2, 7.9, 0, True); bi(k, 2.2, 5.0, 0, True); bi(k, 15.9, 5.1, 0, True)
    dem(k, [(NB, 6.2, 4.9, 2, 16, 24), (NB, 12.4, 5.0, 3, 16, 23), ("ped-uncle", 13.2, 6.6, 0, 6, 19), ("ped-nonla", 7.0, 7.0, 2, 6, 17)]); qua(k, 5, 4.4, 130, 40, 2)
    bon(k, [(1.4, 11.4, KHO_NHO[1]), (16.2, 9.4, KHO[8])])

    # (0,1) góc nấu thuốc của bà phù thuỷ
    k = B[0, 1]; k.rao(1, 1, 17, 17, "sat", "TLR"); k.rao(1, 16, 5, 17, "sat", "D"); bon(k, [(2.4, 3.8, KHO[3]), (4.8, 3.0, THONG_K[1]), (15.2, 3.6, THONG_K[4]), (13.4, 4.4, KHO_NHO[3]), (15.4, 8.0, "ma:Big_Tree_")])
    k.dat(2, 6, 6, 10); halo(c, "vac", 0, 0, 0, 0, "animated_cauldron.png", 32, 7); k.p("vac", 3.9, 8.6, (24, 10)); X, Y = k.P(3.9, 8.2); c.light(X, Y - 8, 40)
    halo(c, "sach-chu", 228, 808, 256, 848); k.p("sach-chu", 5.4, 8.0, 6); nen_ma(k, 2.4, 7.0); nen_ma(k, 5.5, 9.6); dem(k, [("ped-nonla", 3.9, 7.0, 0, 17, 24), (MX, 2.2, 9.6, 2, 18, 24)])
    for i in range(7):
        a = i * math.pi * 2 / 7; k.g("ma:Red_Mushrooms" if i % 2 else "ma:Brown_3_Mushrooms", 3.6 + 1.7 * math.cos(a), 13.0 + 1.1 * math.sin(a))
    k.luong(12, 10, 4, 1, ["cai"]).luong(12, 12, 4, 1, ["ca-chua"], (0, 1, 0, 2)).luong(12, 14, 4, 1, ["kho-qua"]); bi(k, 12.6, 16.6, 1, True); k.p("tp:Barrel_9", 2.0, 11.0, 6)

    # (1,1) sân tượng, đài phun nước cạn: ma ngồi hẹn hò
    k = B[1, 1]; k.rao(1, 1, 17, 17, "sat", "TLR"); k.rao(1, 16, 5, 17, "sat", "D"); k.rao(12, 16, 17, 17, "sat", "D"); k.lat(STONE, 2, 7, 6, 13); k.p("vu:Fountain_2_2", 4.0, 10.8, (40, 16))
    bon(k, [(2.6, 4.6, KHO[10]), (5.0, 3.0, KHO_NHO[2]), (13.4, 3.2, THONG_K[2]), (15.6, 4.6, KHO[0]), (3.0, 15.4, THONG_K[8])]); nen_ma(k, 2.4, 11.9); nen_ma(k, 5.6, 11.9); nen_ma(k, 2.4, 8.4); nen_ma(k, 5.6, 8.4)
    k.p("tp:Bench_7", 14.3, 9.0, 7); dem(k, [(MA, 13.8, 9.1, 0, 19, 24), (MX, 14.9, 9.1, 0, 19, 24), ("ped-uncle", 14.4, 9.1, 0, 7, 11)]); k.p("vu:Statue_Putto_6", 15.6, 12.6, 8).p("vu:Statue_Putto_6", 13.0, 12.6, 8, flip=True).g("ma:White_Group_Flowers", 14.4, 13.8); bi(k, 13.2, 15.6, 0, True); bi(k, 14.0, 15.8, 0, True)

    # (2,1) biệt thự lớn
    k = B[2, 1]; k.rao(1, 1, 17, 17, "sat", "TLR"); bon(k, [(2.0, 6.0, KHO[6]), (15.8, 5.0, THONG_K[9]), (15.9, 11.0, KHO_NHO[0]), (5.0, 1.95, KHO_NHO[2]), (12.6, 1.95, KHO_NHO[1])])
    k.p("vu:Statue_Putto_6", 2.2, 9.6, 8).p("vu:Statue_Putto_6", 15.8, 15.4, 8, flip=True); nen_ma(k, 2.8, 9.9); bi(k, 2.3, 12.6, 0, True); bi(k, 2.4, 16.4, 0, True); bi(k, 15.6, 16.5, 0, True); k.g("ma:Red_Group_Flowers", 2.3, 14.2); ma_len(k, 15.6, 13.2, 3, 21, 4)

    # (3,1) đốt lửa kể chuyện ma
    k = B[3, 1]; k.rao(1, 1, 17, 17, "sat", "TLR"); k.rao(12, 16, 17, 17, "sat", "D"); bon(k, [(2.4, 4.4, "ma:Big_Tree_Pumpkins_"), (5.0, 2.6, KHO_NHO[1]), (13.2, 3.2, KHO[9]), (15.6, 4.0, THONG_K[0]), (15.8, 9.4, KHO[4])]); lua(k, 3.8, 9.8, r=54)
    for x, y, t in ((2.2, 9.9, 1), (5.4, 9.9, 2), (3.0, 11.8, 2), (4.7, 11.9, 1)):
        k.p(f"tr:Cut_Wood_Bench_{t}", x, y, 7)
    dem(k, [(NB, 2.2, 10.0, 2, 18, 24), (NB, 5.4, 10.0, 3, 18, 24), ("ped-be", 3.0, 11.9, 1, 18, 21), (MA, 4.7, 12.0, 1, 18, 24), ("ped-uncle", 3.8, 8.3, 0, 18, 22)])
    for x, y in ((13.0, 7.0), (14.0, 9.6), (13.0, 12.0), (14.8, 12.6)):
        mo(k, x, y, r, .5)
    bi(k, 13.0, 15.6, 0, True); bi(k, 15.6, 15.7, 0, True); ma_len(k, 14.8, 11.6, 4, 20, 4)

    # (0,2) nghĩa trang: mộ do game dựng; ở đây là lối đá, rào sắt, hàng cây cuối vườn, ma đêm
    k = B[0, 2]; k.lat(STONE, 8, 1, 10, 17); k.lat(STONE, 1, 8, 17, 10); k.rao(1, 1, 17, 17, "sat", "TLR"); k.rao(1, 16, 7, 17, "sat", "D")
    bon(k, [(3.6, 1.95, THONG_K[5]), (6.4, 1.95, KHO_NHO[1]), (12.0, 1.95, THONG_K[2]), (13.8, 1.95, THONG_K[8])]); k.p("vu:Angel_Statue_1", 9.0, 8.0, (40, 12)); nen_ma(k, 7.6, 7.4); nen_ma(k, 10.4, 7.4)
    ma_len(k, 5.2, 6.8, 2); ma_len(k, 13.0, 5.4, 3, 20, 4); ma_len(k, 3.2, 14.0, 4, 21, 4); ma_len(k, 12.6, 12.4, 1, 18, 5); dem(k, [(MA, 7.4, 12.0, 0, 19, 24)]); qua(k, 3, 9, 160, 20, 2)

    # (1,2) nhà nguyện: sân mộ đá
    k = B[1, 2]; k.rao(1, 1, 17, 17, "sat", "TLR"); k.rao(14, 16, 17, 17, "sat", "D"); k.lat(STONE, 4, 5, 6, 8); k.p("ma:Grave_Cage", 3.0, 4.8, (50, 40)); X, Y = k.P(3.0, 3.6); c.put("ma:Marble_Grey_Tombstone_1", X, Y, so=0)
    k.p("vu:Angel_Statue_2", 7.0, 6.2, (40, 12)); bon(k, [(5.2, 1.95, THONG_K[1]), (9.4, 2.6, THONG_K[7]), (12.6, 2.6, KHO[11]), (15.4, 3.4, THONG_K[3]), (15.6, 7.0, KHO_NHO[2])])
    for x, y in ((1.9, 7.4), (15.3, 9.4), (15.3, 11.8), (15.3, 14.2)):
        mo(k, x, y, r, .55)
    nen_ma(k, 3.6, 5.6); nen_ma(k, 6.2, 6.8); nen_ma(k, 7.9, 6.8); ma_len(k, 15.4, 10.8, 2, 19, 4); bi(k, 14.6, 15.8, 0, True); dem(k, [(MX, 4.9, 7.0, 0, 20, 24)])

    # (2,2) chòi tôn: phơi ga trắng, đồng nát, thùng lửa
    k = B[2, 2]; k.p("tp:Hanging_Clothes_2", 4.0, 3.8, (60, 5)).p("tp:Hanging_Clothes_2", 7.8, 5.6, (60, 5)).p("tp:Hanging_Clothes_1", 12.2, 3.6, (60, 5))
    for i, x in enumerate((11.3, 12.2, 13.1)):
        halo(c, f"ma-vai{i % 2}", 224 + 16 * (i % 2), 160, 240 + 16 * (i % 2), 192); X, Y = k.P(x, 3.6); c.put(f"ma-vai{i % 2}", X, Y - 5, so=8)
    k.p("tp:Car_Wreck_2", 14.2, 7.0, (56, 20)).p("tp:Scrap_Metal_Pile_1", 2.8, 7.4, (60, 16)).p("tp:Barrel_12", 11.2, 6.8, 10).p("tp:Junk_7", 9.7, 7.6).p("tr:Tire_1", 12.1, 7.7, 6); bon(k, [(1.8, 2.8, KHO[2]), (9.8, 2.4, KHO_NHO[0]), (15.8, 3.6, THONG_K[6])])
    lua(k, 10.2, 5.6, r=46); dem(k, [("ped-man", 9.4, 6.0, 2, 18, 24), (MA, 5.8, 6.4, 0, 20, 24)]); qua(k, 4, 6.8, 80, 10); bon(k, [(15.9, 13.0, KHO_NHO[1])])

    # (3,2) cây xăng cũ
    k = B[3, 2]; k.lat(LAT_XAM, 3, 1, 15, 9); k.p("tp:Car_Wreck_8", 3.4, 3.6, (56, 20)).p("tr:Tire_1", 5.4, 3.4, 6).p("tr:Tire_2", 5.3, 4.5, 6).p("tp:Barrel_4", 14.2, 3.0, 12).p("tp:Barrel_9", 13.2, 8.4, 6).p("xe:Gas_Station_Price_Signboard_1", 4.2, 8.4, (12, 6))
    bon(k, [(1.8, 5.4, KHO[7]), (15.9, 5.6, KHO_NHO[2]), (16.0, 12.6, KHO[1]), (1.6, 12.4, THONG_K[4])]); bi(k, 13.6, 4.6, 0, True); dem(k, [(NB, 12.6, 7.6, 3, 18, 24)])

    # ven đường: nến, bí đèn, nấm, đá, xương
    for bx, by, pk in c.blocks:
        k = B[bx, by]
        for lx, ly in ((.55, 3.6), (.55, 8.0), (.55, 12.6), (17.5, 5.4), (17.5, 9.8), (17.5, 14.0), (3.6, .95), (9.2, .95), (13.8, .95), (2.8, 17.75), (13.6, 17.75)):
            x, y = k.P(lx, ly); lx += r.uniform(-.12, .12)
            if any(abs(a - x) < 30 and abs(b - y) < 30 for a, b in [(q[1], q[2]) for q in c.stops] + [(l[9], l[10]) for l in c.lots]) or not c.lawn[int(y // 16) - (1 if y % 16 < 3 else 0)][int(x // 16) + S7]:
                continue
            u = r.random()
            if u < .2:
                bi(k, lx, ly, 0, True)
            elif u < .38:
                nen_ma(k, lx, ly, 22)
            elif u < .6:
                k.g(r.choice(["ma:Red_Mushrooms", "ma:Brown_3_Mushrooms", "ma:Skull", "ma:Bones", "ma:Grass_Tufts"]), lx, ly)
            elif u < .86:
                k.g(f"ma:Stone_{r.choice([1, 2, 3, 4, 6, 7, 8])}", lx, ly)
            else:
                k.p(r.choice(["ma:Wood_Cross_1", "ma:Wood_Cross_2", "ma:Small_Brown_Tombstone_5"]), lx, ly)
    Q.den_duong(c, "tp:Street_Lamp_1", r=54, cach=(4.0, 14.0), doc=(6.8,))
    for side, seed in ((-1, 58), (1, 63)):
        Q.bo_song(c, side, seed, ke=None)
        Q.bay_song(c, side, seed, KHO + THONG_K, den=9, sen=False, gan=KHO_NHO, bui=("ma:Stone_2", "ma:Stone_8", "ma:Wood_Large_Cross_1", "ma:Tree_Trunk_Pumpkin"), cot="tp:Street_Lamp_2" if side > 0 else "tp:Street_Lamp_1")
    co = set(c.sp); ghe_xuong(c, -1, 420); ghe_xuong(c, 1, 700, "Boat_1_up_1_16x16.png")
    for n in set(c.sp) - co:                                   # hình ghe có sẵn mảng nước quanh thân: pha sương cho khớp mặt sông
        fr, fps = c.sp[n]; c.sp[n] = ([Q.suong(q) for q in fr], fps)


MAPS = [hoi_pho, ben_moi, hem_roi, bien_hanh_phuc, sao_mai, doi_suong_mu, ho_trang, pho_noel]

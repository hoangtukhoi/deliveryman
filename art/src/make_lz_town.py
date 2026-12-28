"""Nhà cửa thị trấn Hội Phố (map 0) từ LimeZu Modern Exteriors (đã mua; credit LimeZu ở màn hình chính).

Thị trấn mỗi khối chỉ một dãy nhà to (không hẻm giữa): nhà cao tới ~250 px, rộng <= 256 px.
  town-house-*  : nhà phố liền kề, villa gỗ, nhà Victoria hẹp
  town-small-*  : nhà thấp (<= 128 px) cho khối có cây xăng
  town-<tiệm>   : vỏ ngoài các tiệm của thị trấn (gara, quần áo, gia dụng, quán cơm, cà phê, chợ, dụng cụ, vựa)
  town-clock, town-chapel : công trình trang trí
Ra: art/final/buildings/town-*.png
Chạy: python -X utf8 art/src/make_lz_town.py"""

from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
ME = Path("F:/modernexteriors-win/Modern_Exteriors_16x16/ME_Theme_Sorter_16x16")
OUTB = ROOT / "art/final/buildings"
AH = ME / "24_Additional_Houses_Singles_16x16"
VI = ME / "7_Villas_Singles_16x16"
MK = ME / "9_Shopping_Center_and_Markets_Singles_16x16"


def img(p):
    im = Image.open(p).convert("RGBA")
    return im.crop(im.getbbox())


def ah(name):
    return img(AH / f"24_Additional_Houses_{name}_16x16.png")


def save(name, im):
    im.save(OUTB / f"{name}.png")
    print(name, im.size)
    return name


# dùng lại hàm ghép tiệm kiểu Floor-Modular của map 2/3 (không chạy phần còn lại của script đó)
src = (ROOT / "art/src/make_lz_maps23.py").read_text(encoding="utf-8").split("FLAT = [")[0]
lz = {"__file__": str(ROOT / "art/src/make_lz_maps23.py")}
exec(compile(src, "make_lz_maps23", "exec"), lz)
shop = lz["shop"]

houses = []
for i in range(1, 7):
    houses.append(save(f"town-house-{i}", ah(f"Terraced_House_{i}")))
for n, i in enumerate((1, 3, 4, 5), start=7):
    houses.append(save(f"town-house-{n}", img(VI / f"ME_Singles_Villas_16x16_Villa_{i}.png")))
houses.append(save("town-house-11", ah("Victorian_House_7")))
houses.append(save("town-house-12", ah("Victorian_House_7")))  # nhà hẹp hay ra hơn để lấp chỗ trống

small = []
for n, i in enumerate((1, 4, 6, 9, 11), start=1):
    small.append(save(f"town-small-{n}", img(MK / f"ME_Singles_Shopping_Center_and_Markets_16x16_Market_Small_{i}.png")))

save("town-garage", ah("One_Story_House"))                      # nhà trệt có cửa cuốn đôi
save("town-clothes", shop("Ground_Floor_Shop_7", 4, h=40, middle="Middle_Floor_5", props=False))
save("town-household", img(MK / "ME_Singles_Shopping_Center_and_Markets_16x16_Market_Small_3.png"))
save("town-eatery", ah("Japanese_House"))                        # mái hiên gỗ như quán cơm
save("town-cafe", shop("Ground_Floor_Bakery_3", 2, h=56))
save("town-market", img(MK / "ME_Singles_Shopping_Center_and_Markets_16x16_Market_Big_1.png"))
save("town-tools", img(ME / "4_Generic_Building_Singles_16x16/ME_Singles_Generic_Building_16x16_Condo_6_Example.png"))
save("town-scrap", ah("Post_Apocalyptic_House_1"))
save("town-clock", img(ME / "13_School_Singles_16x16/ME_Singles_School_16x16_Clock_Tower_1.png"))
save("town-chapel", img(ME / "19_Graveyard_Singles_16x16/ME_Singles_Graveyard_16x16_Grace_Chapel_With_Gate.png"))

print('TownHouses = { ' + ", ".join(f'"{x}"' for x in houses) + " }")
print('TownSmall = { ' + ", ".join(f'"{x}"' for x in small) + " }")

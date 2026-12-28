"""Bản 1.8: đổi hình ga tàu điện Sao Mai (user: khối "Stairs_Structure" nhìn từ trên xuống không ra cái ga).
Dùng đúng bộ lối xuống tàu như các map khác: cầu thang có lan can + biển mũi tên xanh chỉ xuống.
CẮT TỪ LimeZu Modern Exteriors bộ Subway and Train Station (không vẽ tay).
Khung rộng 96: cầu thang ở giữa (48), hai bên để trống cho máy gacha (trái) và máy bán nước (phải) đứng dưới đất.
Ra: art/final/buildings/m5-station.png (ghi đè bản trong make_lz_map5.py).  Chạy: python -X utf8 art/src/make_lz_station_v18.py"""
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SUB = Path("F:/modernexteriors-win/Modern_Exteriors_16x16/ME_Theme_Sorter_16x16/20_Subway_and_Train_Station_Singles_16x16")
P = "ME_Singles_Subway_and_Train_Station_16x16_"
down = Image.open(SUB / (P + "Stairs_Complete_1.png")).convert("RGBA")
arrow = Image.open(SUB / (P + "Arrow_Down_Green_Sign.png")).convert("RGBA")
arrow = arrow.crop(arrow.getbbox())
W = 96
im = Image.new("RGBA", (W, down.height + 12))
im.alpha_composite(down, ((W - down.width) // 2, 12))
im.alpha_composite(arrow, ((W - arrow.width) // 2, 0))
im.save(ROOT / "art/final/buildings/m5-station.png")
print("ok", im.size)
